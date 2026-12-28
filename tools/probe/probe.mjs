// Opens a page in a headless Chrome and reports whether everything on it works.
//
//   node tools/probe/probe.mjs http://localhost:5495/LinearAlgebra/en/check
//   node tools/probe/probe.mjs http://localhost:5495/LinearAlgebra/en/moving
//
// On the self-check page it waits for the result of the checks, on a chapter until every demo is ready.
//
// Exit code 0: everything works. 1: a check, a request or a script has failed, the page asked another
// server for something, there was no result or a demo was not ready within 30 seconds, or the page has
// neither a self-check nor a demo.
//
// Needs Node 22 and Chrome, no packages. If Chrome is somewhere unusual, set CHROME to its full path.
// Several probes can run at the same time: each one starts its own Chrome with an empty profile, and
// stops only that one. Chrome draws in software, as on a computer without a graphics card.

import { spawn } from 'node:child_process';
import { existsSync, mkdtempSync, readFileSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';

const START_LIMIT = 20_000;
const RESULT_LIMIT = 30_000;
const SETTLE_TIME = 1_000; // demos keep running after the result; give them time to fail

const [url, ...others] = process.argv.slice(2);
if (!URL.canParse(url ?? '') || others.length > 0) {
    console.error('Usage: node probe.mjs <address of the self-check page or of a chapter>');
    process.exit(1);
}

const profile = mkdtempSync(join(tmpdir(), 'linear-algebra-probe-'));
const chrome = spawn(findChrome(), [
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
const chromeHasStopped = new Promise(resolve => {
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

let problems;
try {
    problems = await probe();
} catch (error) {
    problems = [error.message];
}
await stopChrome();

console.log(problems.length === 0 ? `PASSED ${url}` : `FAILED ${url}\n${problems.map(problem => `  - ${problem}`).join('\n')}`);
process.exit(problems.length === 0 ? 0 : 1);

async function probe() {
    const send = await connect();
    const found = [];
    const requests = new Map(); // id -> address
    const { origin } = new URL(url);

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
        if (type === 'error' || type === 'assert') {
            found.push(`console error: ${args.map(arg => arg.value ?? arg.description).join(' ')}`);
        }
    });
    send.on('Log.entryAdded', ({ entry }) => {
        // Failed requests are reported above, with more detail.
        if (entry.level === 'error' && entry.source !== 'network') {
            found.push(`browser error: ${entry.text}`);
        }
    });
    for (const domain of ['Network', 'Runtime', 'Log', 'Page']) {
        await send(`${domain}.enable`);
    }
    // While the screen is dark, Chrome takes the page for hidden, and nothing on it moves any more. This makes it count as visible.
    await send('Emulation.setFocusEmulationEnabled', { enabled: true });

    const start = Date.now();
    const { errorText } = await send('Page.navigate', { url });
    if (errorText) {
        return [`the page cannot be opened (${errorText})`];
    }

    let page;
    do {
        await sleep(250);
        page = await read(send);
    } while (!isFinished(page) && Date.now() - start < RESULT_LIMIT);

    if (!page || (page.result === undefined && page.demos.length === 0)) {
        return [...found, 'there is neither a self-check nor a demo on this page'];
    }
    console.log([
        `${page.heading} (${page.language}), ${((Date.now() - start) / 1000).toFixed(1)} s, ${requests.size} requests`,
        ...page.checks.map(check => `  ${check.state.padEnd(8)}${check.text}`),
        ...page.demos.map(demo => `  ${(demo.isReady ? 'ready' : 'waiting').padEnd(8)}demo "${demo.name}"`),
    ].join('\n'));

    if (page.result === 'running') {
        found.push(`no result after ${RESULT_LIMIT / 1000} seconds`);
    }
    for (const demo of page.demos.filter(demo => !demo.isReady)) {
        found.push(`demo "${demo.name}" was not ready after ${RESULT_LIMIT / 1000} seconds`);
    }
    for (const check of page.checks.filter(check => check.state === 'failed')) {
        found.push(`check "${check.id}" has failed`);
    }
    await sleep(SETTLE_TIME);
    return found;
}

/** A page with neither a self-check nor a demo is finished as soon as it has loaded: nothing more will come. */
function isFinished(page) {
    if (!page) {
        return false;
    }
    return page.result === undefined
        ? page.isLoaded && page.demos.every(demo => demo.isReady)
        : page.result !== 'running';
}

async function read(send) {
    const { result } = await send('Runtime.evaluate', {
        returnByValue: true,
        expression: `(() => {
            const root = document.querySelector('[data-result]');
            return {
                result: root?.dataset.result,
                isLoaded: document.readyState === 'complete' && location.href !== 'about:blank',
                heading: document.querySelector('h1')?.textContent,
                language: document.documentElement.lang,
                checks: [...root?.querySelectorAll('[data-check]') ?? []].map(item => ({
                    id: item.dataset.check,
                    state: item.dataset.state,
                    text: item.innerText.replace(/\\s+/g, ' '),
                })),
                demos: [...document.querySelectorAll('[data-demo]')].map(item => ({
                    name: item.dataset.demo,
                    isReady: item.dataset.ready === 'true',
                })),
            };
        })()`,
    });
    return result.value;
}

/** Connects to the first tab. Returns a function that sends commands; its "on" listens to events. */
async function connect() {
    const portFile = join(profile, 'DevToolsActivePort');
    let tab;
    for (const start = Date.now(); !tab; await sleep(100)) {
        if (chrome.exitCode !== null || Date.now() - start > START_LIMIT) {
            throw new Error('Chrome does not start');
        }
        try {
            const port = readFileSync(portFile, 'utf8').split('\n')[0];
            const tabs = await (await fetch(`http://127.0.0.1:${port}/json`)).json();
            tab = tabs.find(({ type }) => type === 'page');
        } catch {
            // not ready yet
        }
    }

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

async function stopChrome() {
    chrome.kill();
    const hasStopped = await Promise.race([chromeHasStopped.then(() => true), sleep(5_000)]);
    if (!hasStopped) {
        chrome.kill('SIGKILL');
        await chromeHasStopped;
    }
    // Helper processes may still be writing for a moment.
    rmSync(profile, { recursive: true, force: true, maxRetries: 10, retryDelay: 200 });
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

function sleep(milliseconds) {
    return new Promise(resolve => setTimeout(resolve, milliseconds));
}
