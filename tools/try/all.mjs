// One command that says whether every experiment still does what its text promises.
//
//   node tools/try/all.mjs http://localhost:5495/LinearAlgebra
//   node tools/try/all.mjs http://localhost:5495/LinearAlgebra 1      only one browser at a time, for a slow computer
//
// It takes the published chapters from the start page. For each of them it runs the probe in both languages and then its own test,
// <address of the chapter>.mjs in this folder. A chapter without a test is a mistake. Exit code 0 if everything works, otherwise 1.
//
// Every test has a browser of its own for every window, and several of them are at work at the same time. What they say is still printed in
// the order of the chapters, each test in one piece. What has failed is named once more at the end.

import { spawn } from 'node:child_process';
import { existsSync } from 'node:fs';
import { availableParallelism } from 'node:os';
import { fileURLToPath } from 'node:url';
import { WINDOWS } from './try.mjs';

// Chrome draws in software, and that can keep two processors busy. But the longest tests mostly wait for movements to end, so there may be more
// browsers than half of the processors.
const AT_ONCE = Math.max(1, Math.min(8, Math.floor(availableParallelism() * 0.7)));

const base = process.argv[2]?.replace(/\/$/, '');
const atOnce = Number(process.argv[3] ?? AT_ONCE);
if (!URL.canParse(base ?? '') || !Number.isInteger(atOnce) || atOnce < 1) {
    console.error('Usage: node all.mjs <address of the app, such as http://localhost:5495/LinearAlgebra> [how many browsers at a time]');
    process.exit(1);
}

const start = Date.now();
const chapters = await publishedChapters();
const tests = [
    ...inEveryWindow('two-arrows'),
    ...inEveryWindow('space-stage'),
    ...inEveryWindow('quarter-turns'),
    ...chapters.flatMap(chapter => [
        ...['en', 'de'].map(language => ({ name: `probe, ${chapter}, ${language}`, script: '../probe/probe.mjs', details: [`${base}/${language}/${chapter}`] })),
        ...inEveryWindow(chapter),
    ]),
];

const running = new Set(); // the processes that are at work
for (const signal of ['SIGINT', 'SIGTERM', 'SIGHUP']) {
    process.on(signal, () => {
        running.forEach(test => test.kill()); // each one stops its own browser
        process.exit(1);
    });
}

// Neighbours need the same things, for example four windows in which everything is drawn in space. So the tests do not begin one after the other, but far
// apart: number 0, 29, 58 and so on, and from the beginning again. 29 is a prime number, so none is left out unless their number is a multiple of it.
const APART = tests.length % 29 === 0 ? 1 : 29;
const order = tests.map((_, i) => i * APART % tests.length);

const results = tests.map(() => Promise.withResolvers());
let next = 0;
for (let i = 0; i < atOnce; i++) {
    work();
}
const failed = [];
for (const [i, { name }] of tests.entries()) {
    const { isPassed, output } = await results[i].promise;
    process.stdout.write(output);
    if (!isPassed) {
        failed.push(name);
    }
}
const took = `${Math.round((Date.now() - start) / 1000)} s`;
console.log(failed.length === 0
    ? `PASSED all: the self-check page and ${chapters.length} published ${chapters.length === 1 ? 'chapter' : 'chapters'}, ${tests.length} tests in ${took}`
    : `FAILED all: ${failed.length} of ${tests.length} tests, in ${took}. See above:\n${failed.map(name => `  - ${name}`).join('\n')}`);
process.exit(failed.length === 0 ? 0 : 1);

/** One test for each window of try.mjs. */
function inEveryWindow(slug) {
    return WINDOWS.map(({ language, width }) => ({ name: `${slug}, ${language}, ${width} px`, script: `${slug}.mjs`, details: [base, language, String(width)] }));
}

/** Takes one test after the other in this order, until none is left. */
async function work() {
    while (next < tests.length) {
        const i = order[next++];
        results[i].resolve(await run(tests[i]));
    }
}

/** Only published chapters have a link in the list of the start page. */
async function publishedChapters() {
    const response = await fetch(`${base}/en`);
    const list = (await response.text()).match(/<section class="chapters.*?<\/section>/s)?.[0];
    if (!list) {
        console.log(`FAILED all\n  - ${base}/en answers with status ${response.status} and has no list of chapters`);
        process.exit(1);
    }
    const slugs = [...list.matchAll(/href="en\/([a-z-]+)"/g)].map(([, slug]) => slug).filter(slug => slug !== 'glossary');
    if (slugs.length === 0) {
        console.log(`FAILED all\n  - ${base}/en has no link to any chapter, so there is nothing to try`);
        process.exit(1);
    }
    return slugs;
}

async function run({ name, script, details }) {
    const file = fileURLToPath(new URL(script, import.meta.url));
    if (!existsSync(file)) {
        return { isPassed: false, output: `FAILED ${name}\n  - ${script} does not exist, although the chapter is published. "How to write a chapter" in 02-01-SUMMARY.md explains how to write it\n` };
    }
    const test = spawn(process.execPath, [file, ...details], { stdio: ['ignore', 'pipe', 'pipe'] });
    running.add(test);
    let output = '';
    for (const stream of [test.stdout, test.stderr]) {
        stream.setEncoding('utf8').on('data', text => output += text);
    }
    const code = await new Promise(resolve => test.on('close', resolve)); // null if somebody has stopped it
    running.delete(test);
    return { isPassed: code === 0, output: output || `FAILED ${name}\n  - it ended without a word, with exit code ${code}\n` };
}
