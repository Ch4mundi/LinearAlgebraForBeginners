// One command that says whether every experiment still does what its text promises.
//
//   node tools/try/all.mjs http://localhost:5495/LinearAlgebra
//
// It takes the published chapters from the start page. For each of them it runs the probe in both languages and then its own test,
// <address of the chapter>.mjs in this folder. A chapter without a test is a mistake. Exit code 0 if everything works, otherwise 1.

import { spawn } from 'node:child_process';
import { existsSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

const base = process.argv[2]?.replace(/\/$/, '');
if (!URL.canParse(base ?? '')) {
    console.error('Usage: node all.mjs <address of the app, such as http://localhost:5495/LinearAlgebra>');
    process.exit(1);
}

const chapters = await publishedChapters();
let failures = 0;
await run('two-arrows.mjs', base);
for (const chapter of chapters) {
    await run('../probe/probe.mjs', `${base}/en/${chapter}`);
    await run('../probe/probe.mjs', `${base}/de/${chapter}`);
    await run(`${chapter}.mjs`, base);
}
console.log(failures === 0
    ? `PASSED all: the self-check page and ${chapters.length} published ${chapters.length === 1 ? 'chapter' : 'chapters'}`
    : `FAILED all: ${failures} of ${1 + 3 * chapters.length} tests, see above`);
process.exit(failures === 0 ? 0 : 1);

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

async function run(script, address) {
    const file = fileURLToPath(new URL(script, import.meta.url));
    if (!existsSync(file)) {
        console.log(`FAILED ${script}\n  - this test does not exist, although the chapter is published. "How to write a chapter" in 02-01-SUMMARY.md explains how to write it`);
        failures++;
        return;
    }
    const test = spawn(process.execPath, [file, address], { stdio: 'inherit' });
    const code = await new Promise(resolve => test.on('exit', resolve));
    failures += code === 0 ? 0 : 1;
}
