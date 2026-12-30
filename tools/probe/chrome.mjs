// Starts a headless Chrome and speaks with it, for the probe and for the tests in tools/try.
//
// Needs Node 22 and Chrome, no packages. If Chrome is somewhere unusual, set CHROME to its full path.
// Several scripts can run at the same time: each one starts its own Chrome with an empty profile, and
// stops only that one. Chrome draws in software, as on a computer without a graphics card.

import { spawn } from 'node:child_process';
import { existsSync, mkdtempSync, readFileSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';

const START_LIMIT = 20_000;

let chrome;
let chromeHasStopped;
let profile;

/** Starts Chrome and connects to its first tab. Returns a function that sends commands; its "on" listens to events. One per script. */
export async function startChrome() {
    const path = findChrome();
    profile = mkdtempSync(join(tmpdir(), 'linear-algebra-chrome-'));
    chrome = spawn(path, [
        '--headless=new',
        '--mute-audio',
        '--no-first-run',
        '--no-default-browser-check',
        '--use-angle=swiftshader',
        '--enable-unsafe-swiftshader',
        '--remote-debugging-port=0', // Chrome picks a free port and writes it into its profile
        `--user-data-dir=${profile}`,
        'about:blank',
    ], { stdio: 'ignore' });
    chromeHasStopped = new Promise(resolve => {
        chrome.on('exit', resolve);
        chrome.on('error', resolve);
    });
    process.on('exit', () => chrome.kill('SIGKILL')); // in case of a crash; does nothing if it has stopped already
    for (const signal of ['SIGINT', 'SIGTERM', 'SIGHUP']) {
        process.on(signal, async () => {
            await stopChrome();
            process.exit(1);
        });
    }

    return connect(await findTab());
}

export async function stopChrome() {
    if (!chrome) {
        return;
    }
    chrome.kill();
    const hasStopped = await Promise.race([chromeHasStopped.then(() => true), sleep(5_000)]);
    if (!hasStopped) {
        chrome.kill('SIGKILL');
        await chromeHasStopped;
    }
    // Helper processes may still be writing for a moment. "maxRetries" does not help if they do so in a folder further inside. What cannot be deleted at all
    // stays in the folder for temporary files: that says nothing about the page, so no test may fail because of it.
    for (let i = 0; i < 20; i++) {
        try {
            rmSync(profile, { recursive: true, force: true });
            return;
        } catch {
            await sleep(200);
        }
    }
}

/**
 * Notes everything that goes wrong while a page is open: errors in scripts, missing files, and every request to another server than
 * this one. Returns two things that fill up from now on: the list of what was found, and a map of all requests.
 */
export async function watchForErrors(send, origin) {
    const found = [];
    const requests = new Map(); // id -> address
    send.on('Network.requestWillBeSent', ({ requestId, request }) => {
        requests.set(requestId, request.url);
        if (/^(https?|wss?):/.test(request.url) && new URL(request.url).origin !== origin) {
            found.push(`request to another server: ${request.url}`);
        }
    });
    send.on('Network.responseReceived', ({ response }) => {
        if (response.status >= 400) {
            found.push(`status ${response.status}: ${response.url}`);
        }
    });
    send.on('Network.loadingFailed', ({ requestId, errorText, canceled }) => {
        if (!canceled) {
            found.push(`request failed (${errorText}): ${requests.get(requestId)}`);
        }
    });
    send.on('Runtime.exceptionThrown', ({ exceptionDetails: { text, exception } }) => {
        found.push(`script error: ${exception?.description ?? text}`);
    });
    send.on('Runtime.consoleAPICalled', ({ type, args }) => {
        const text = args.map(arg => arg.value ?? arg.description).join(' ');
        if (type === 'error' || type === 'assert') {
            found.push(`console error: ${text}`);
        } else if (type === 'warning' && isAboutWebGl(text)) {
            found.push(`browser warning: ${text}`);
        }
    });
    send.on('Log.entryAdded', ({ entry }) => {
        // Failed requests are reported above, with more detail.
        if (entry.level === 'error' && entry.source !== 'network') {
            found.push(`browser error: ${entry.text}`);
        } else if (entry.level === 'warning' && isAboutWebGl(entry.text)) {
            found.push(`browser warning: ${entry.text}`);
        }
    });
    for (const domain of ['Network', 'Runtime', 'Log', 'Page']) {
        await send(`${domain}.enable`);
    }
    // While the screen is dark, Chrome takes the page for hidden, and nothing on it moves any more. This makes it count as visible.
    await send('Emulation.setFocusEmulationEnabled', { enabled: true });
    return { found, requests };
}

/** For example "Too many active WebGL contexts", if a page does not give its pictures in space back. Only the tests read pixels, and they may be slow. */
function isAboutWebGl(text) {
    return /WebGL/i.test(text) && !text.includes('ReadPixels');
}

export function sleep(milliseconds) {
    return new Promise(resolve => setTimeout(resolve, milliseconds));
}

async function findTab() {
    const portFile = join(profile, 'DevToolsActivePort');
    for (const start = Date.now(); ; await sleep(100)) {
        if (chrome.exitCode !== null || Date.now() - start > START_LIMIT) {
            throw new Error('Chrome does not start');
        }
        try {
            const port = readFileSync(portFile, 'utf8').split('\n')[0];
            const tabs = await (await fetch(`http://127.0.0.1:${port}/json`)).json();
            const tab = tabs.find(({ type }) => type === 'page');
            if (tab) {
                return tab;
            }
        } catch {
            // not ready yet
        }
    }
}

async function connect(tab) {
    const socket = new WebSocket(tab.webSocketDebuggerUrl);
    await new Promise((resolve, reject) => {
        socket.onopen = resolve;
        socket.onerror = () => reject(new Error('no connection to Chrome'));
    });

    const answers = new Map();
    const listeners = new Map();
    socket.onmessage = ({ data }) => {
        const { id, method, params, result, error } = JSON.parse(data);
        if (id) {
            const { resolve, reject } = answers.get(id);
            answers.delete(id);
            error ? reject(new Error(error.message)) : resolve(result);
        } else {
            listeners.get(method)?.(params);
        }
    };
    socket.onclose = () => {
        for (const { reject } of answers.values()) {
            reject(new Error('Chrome has stopped unexpectedly'));
        }
    };

    let lastId = 0;
    const send = (method, params = {}) => new Promise((resolve, reject) => {
        lastId++;
        answers.set(lastId, { resolve, reject });
        socket.send(JSON.stringify({ id: lastId, method, params }));
    });
    send.on = (method, listener) => listeners.set(method, listener);
    return send;
}

function findChrome() {
    const path = process.env.CHROME ?? [
        '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome',
        '/usr/bin/google-chrome',
        '/usr/bin/chromium',
        'C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe',
    ].find(existsSync);
    if (!path) {
        console.error('Chrome was not found. Set CHROME to its full path.');
        process.exit(1);
    }
    return path;
}
