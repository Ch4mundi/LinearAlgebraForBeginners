// Opens a page in a headless Chrome and reports whether everything on it works.
//
//   node tools/probe/probe.mjs http://localhost:5495/LinearAlgebra/en/check
//   node tools/probe/probe.mjs http://localhost:5495/LinearAlgebra/en/moving
//
// On the self-check page it waits for the result of the checks, on a chapter until every demo is ready.
// Whether a demo also does what the text says is tried by tools/try.
//
// Exit code 0: everything works. 1: a check, a request or a script has failed, the page asked another
// server for something, there was no result or a demo was not ready within 30 seconds, or the page has
// neither a self-check nor a demo.
//
// What it needs is written in chrome.mjs.

import { sleep, startChrome, stopChrome, watchForErrors } from './chrome.mjs';

const RESULT_LIMIT = 30_000;
const SETTLE_TIME = 1_000; // demos keep running after the result; give them time to fail

const [url, ...others] = process.argv.slice(2);
if (!URL.canParse(url ?? '') || others.length > 0) {
    console.error('Usage: node probe.mjs <address of the self-check page or of a chapter>');
    process.exit(1);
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
    const send = await startChrome();
    const { found, requests } = await watchForErrors(send, new URL(url).origin);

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
