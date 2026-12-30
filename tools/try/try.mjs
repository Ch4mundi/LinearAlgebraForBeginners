// What a test of an experiment needs: a visitor with a mouse, a finger and a keyboard, and a pair of eyes.
//
//   import { tryPage } from './try.mjs';
//
//   await tryPage('arrows', async page => {
//       const demo = page.experiment('walk');
//       await demo.drag(page.pick('end of b', 'Ende von b'), [-1, 3]);
//       await page.expect('the sentence at the goal', demo.sentence(), page.pick('...', '...'));
//       await demo.expectArrow('second', [2, 1], [-1, 3]);
//   });
//
//   node tools/try/arrows.mjs http://localhost:5495/LinearAlgebra            both languages, 1280 and 375 px
//   node tools/try/arrows.mjs http://localhost:5495/LinearAlgebra de 375     only this window
//
// Places are places in the plane, never pixels. Every action waits until the page has drawn what follows from it, so its result can
// be read at once. Only for something that takes its time, such as a movement, give "expect" a function: it is asked again and again
// for some seconds. In the narrow window a finger does what the mouse does in the wide one.
//
// Without being asked, tryPage also reports: errors in scripts, missing files, requests to other servers, a page that scrolls
// sideways, an experiment that changes its height, and on a phone a plane (or another picture) that does not stay in view
// while its controls are used and its sentence is read, or a plane that keeps a finger from scrolling, or a picture in space that is
// tilted by it. And a page that loads three.js without a picture in space, or more than once.
//
// Places in space have three numbers: to the right, up, and forward, away from the viewer. A test that asks the app where they are on the
// canvas cannot find out that the app looks at them the wrong way round. At least one test of every experiment should know it by itself.

import { sleep, startChrome, stopChrome, watchForErrors } from '../probe/chrome.mjs';

const OPEN_LIMIT = 30_000;
const PATIENCE = 15_000; // for movements. A busy computer may need several times as long as they last, and nobody waits longer than necessary
const IMPATIENCE = 4_000; // once something is wrong, much of what follows is wrong as well. But no movement lasts longer
const CLOSE_ENOUGH = 0.03; // of a square

// Each language once in both schemes. 553 is what remains of a small phone between the bars of its browser.
export const WINDOWS = [
    { language: 'en', width: 1280, height: 800, scheme: 'light' },
    { language: 'en', width: 375, height: 553, scheme: 'dark' },
    { language: 'de', width: 1280, height: 800, scheme: 'dark' },
    { language: 'de', width: 375, height: 553, scheme: 'light' },
];

/** Opens a page in every window and calls the test for each. Ends the script: exit code 0 if nothing was wrong, otherwise 1. */
export async function tryPage(slug, test) {
    const [base, ...only] = process.argv.slice(2);
    const windows = WINDOWS.filter(({ language, width }) => only.every(word => word === language || word === String(width)));
    if (!URL.canParse(base ?? '') || windows.length === 0) {
        console.error('Usage: node <test>.mjs <address of the app, such as http://localhost:5495/LinearAlgebra> [en|de] [1280|375]');
        process.exit(1);
    }

    let failures = 0;
    try {
        const send = await startChrome();
        const watched = await watchForErrors(send, new URL(base).origin);
        await send('Page.addScriptToEvaluateOnNewDocument', { source: `globalThis.visitor = (${eyes})();` });
        for (const window of windows) {
            const start = Date.now();
            const page = new Page(send, window, watched.requests);
            try {
                await page.open(`${base.replace(/\/$/, '')}/${window.language}/${slug}`);
                await page.lookAround();
                await test(page);
                await page.lookBack();
            } catch (error) {
                page.report(`${error.message}, so the rest was not tried`);
            }
            const problems = [...page.problems, ...watched.found.splice(0)];
            failures += problems.length > 0 ? 1 : 0;
            console.log([
                `${problems.length === 0 ? 'PASSED' : 'FAILED'} ${slug}, ${window.language}, ${window.width} px, ${((Date.now() - start) / 1000).toFixed(0)} s`,
                ...problems.map(problem => `  - ${problem}`),
            ].join('\n'));
        }
    } catch (error) {
        console.log(`FAILED ${slug}\n  - ${error.message}`);
        failures++;
    }
    await stopChrome();
    process.exit(failures === 0 ? 0 : 1);
}

class Page {
    problems = [];
    #send;
    #window;
    #requests;
    #url;

    constructor(send, window, requests) {
        this.#send = send;
        this.#window = window;
        this.#requests = requests;
    }

    get language() {
        return this.#window.language;
    }

    /** True in the narrow window, where a finger does what the mouse does elsewhere. */
    get isPhone() {
        return this.#window.width < 720;
    }

    /** The text or number that belongs to the language of the page. */
    pick = (english, german) => this.language === 'de' ? german : english;

    experiment(name) {
        return new Experiment(this, name);
    }

    report(problem) {
        this.problems.push(problem);
    }

    /** Asks again and again until the answer is the right one, or until it takes too long. Returns the last answer. */
    async wait(ask, isRight, limit = this.problems.length === 0 ? PATIENCE : IMPATIENCE) {
        for (const start = Date.now(); ; await sleep(20)) {
            const answer = await ask();
            if (isRight(answer) || Date.now() - start > limit) {
                return answer;
            }
        }
    }

    /**
     * Compares and reports. "actual" is a value, or a function that is asked again until it returns the right one. Numbers may differ
     * by a hair, texts may not.
     */
    async expect(what, actual, expected) {
        const value = await (typeof actual === 'function' ? this.wait(actual, answer => isSame(answer, expected)) : actual);
        if (!isSame(value, expected)) {
            this.report(`${what}: ${JSON.stringify(value)} instead of ${JSON.stringify(expected)}`);
        }
    }

    async open(url) {
        const { width, height, scheme } = this.#window;
        await this.#send('Emulation.setDeviceMetricsOverride', { width, height, deviceScaleFactor: this.isPhone ? 2 : 1, mobile: this.isPhone });
        await this.#send('Emulation.setTouchEmulationEnabled', { enabled: this.isPhone, maxTouchPoints: 5 });
        await this.#send('Emulation.setEmulatedMedia', { features: [{ name: 'prefers-color-scheme', value: scheme }] });
        this.#requests.clear();
        this.#url = url;
        const { errorText } = await this.#send('Page.navigate', { url });
        if (errorText) {
            throw new Error(`${url} cannot be opened (${errorText})`);
        }
        if (!await this.wait(() => this.ask('isReady'), isReady => isReady, OPEN_LIMIT)) {
            throw new Error(`the experiments of ${url} were not ready after ${OPEN_LIMIT / 1000} seconds`);
        }
        await this.settle();
    }

    /** Opens the page once more, in a browser that cannot draw in space. */
    async openWithoutWebGl() {
        const { identifier } = await this.#send('Page.addScriptToEvaluateOnNewDocument', { source: `(${blind})();` });
        await this.open(this.#url);
        await this.#send('Page.removeScriptToEvaluateOnNewDocument', { identifier });
    }

    /** Before the test: what has to be right for every experiment. */
    async lookAround() {
        const sideways = await this.ask('sideways');
        if (sideways > 0) {
            this.report(`the page is ${sideways} px wider than the window`);
        }
        if (this.isPhone) {
            for (const name of await this.ask('pictures')) {
                for (const problem of await this.ask('hiddenPictures', name)) {
                    this.report(problem);
                }
            }
            for (const name of await this.ask('planes')) {
                await this.#scrollBesideTheRings(name, 'plane');
            }
            for (const name of await this.ask('spaces')) {
                const before = await this.ask('direction', name);
                await this.#scrollBesideTheRings(name, 'space');
                await this.expect(`${name}: from where the picture is seen after a finger has scrolled over it`, await this.ask('direction', name), before);
            }
        }
        const isInSpace = (await this.ask('spaces')).length > 0;
        const loaded = [...this.#requests.values()].filter(url => /\/three\.bundle[^/]*\.js$/.test(url)).length;
        if (loaded !== (isInSpace ? 1 : 0)) {
            this.report(`a page ${isInSpace ? 'with' : 'without'} a picture in space loads three.js ${loaded} times`);
        }
    }

    /** After the test, and before the page is left: whether anything has jumped meanwhile. */
    async lookBack() {
        for (const problem of await this.ask('jumps')) {
            this.report(problem);
        }
    }

    /** Asks the script in the page, see "eyes" below. */
    async ask(question, ...details) {
        const { result, exceptionDetails } = await this.#send('Runtime.evaluate', {
            returnByValue: true,
            awaitPromise: true,
            expression: `globalThis.visitor?.${question}(${details.map(detail => JSON.stringify(detail)).join(', ')})`,
        });
        if (exceptionDetails) {
            throw new Error(exceptionDetails.exception?.description?.match(/^Error: (.*)/)?.[1] ?? exceptionDetails.exception?.description ?? exceptionDetails.text);
        }
        return result.value;
    }

    /** Waits until the page has drawn what follows from the last action: an event asks for a frame, and that frame is over after the next one. */
    async settle() {
        await this.ask('frames', 2);
    }

    /** What is on the screen in this part of the page, as the browser shows it. */
    async photograph([x, y, width, height]) {
        return (await this.#send('Page.captureScreenshot', { format: 'png', clip: { x, y, width, height, scale: 1 } })).data;
    }

    /** Lets so many milliseconds pass on the clock of the page, on which its movements run. For looking or acting in the middle of one. */
    async pause(milliseconds) {
        await this.ask('pause', milliseconds);
    }

    /** Whether the visitor prefers less motion, from now on until another page is opened. */
    async preferLessMotion(isPreferred = true) {
        const features = [{ name: 'prefers-color-scheme', value: this.#window.scheme }, { name: 'prefers-reduced-motion', value: isPreferred ? 'reduce' : 'no-preference' }];
        await this.#send('Emulation.setEmulatedMedia', { features });
    }

    /** Clicks, or taps with a finger, and waits until the page has heard of it: a phone makes a click out of a tap only a little later. */
    async click([x, y], what, event = 'click', count = 1) {
        const before = await this.ask('heard', event);
        if (this.isPhone) {
            await this.touch('touchStart', [x, y]);
            await this.touch('touchEnd');
        } else {
            await this.mouse('mouseMoved', [x, y]);
            await this.mouse('mousePressed', [x, y], true, count);
            await this.mouse('mouseReleased', [x, y], true, count);
        }
        if (await this.wait(() => this.ask('heard', event), count => count !== before) === before) {
            throw new Error(`${what} does not react to a ${this.isPhone ? 'finger' : 'click'}`);
        }
        await this.settle();
    }

    async mouse(type, [x, y], isHeld = type !== 'mouseMoved', count = 1) {
        await this.#send('Input.dispatchMouseEvent', { type, x, y, button: isHeld ? 'left' : 'none', buttons: isHeld && type !== 'mouseReleased' ? 1 : 0, clickCount: type === 'mouseMoved' ? 0 : count });
    }

    async touch(type, ...points) {
        await this.#send('Input.dispatchTouchEvent', { type, touchPoints: points.map(([x, y]) => ({ x, y })) });
    }

    /** A key such as "ArrowRight", "Tab" or "Enter", or a character. The space bar is a key: it presses a button. */
    async key(key) {
        if (key.length === 1 && key !== ' ') {
            await this.#send('Input.insertText', { text: key });
            return;
        }
        const code = { Backspace: 8, ' ': 32, Tab: 9, Enter: 13, Escape: 27, PageUp: 33, PageDown: 34, End: 35, Home: 36, ArrowLeft: 37, ArrowUp: 38, ArrowRight: 39, ArrowDown: 40 }[key];
        const commands = key === 'Backspace' ? ['deleteBackward'] : []; // on a Mac, this key does nothing by itself
        await this.#send('Input.dispatchKeyEvent', { type: 'rawKeyDown', key, code: key, windowsVirtualKeyCode: code, commands });
        await this.#send('Input.dispatchKeyEvent', { type: 'keyUp', key, code: key, windowsVirtualKeyCode: code });
    }

    /** Goes to the start page by the name of the site, for example in the middle of a movement. What fails then is reported as well. */
    async leave() {
        await this.lookBack(); // afterwards the experiments are gone
        await this.click(await this.ask('home'), 'the name of the site');
        if (!await this.wait(() => this.ask('hasLeft'), hasLeft => hasLeft)) {
            this.report('the name of the site does not lead to the start page');
        }
        await sleep(300); // whatever still wants to move would do so by now
    }

    /** A finger that touches the plane, but no ring, wants to go on reading. */
    async #scrollBesideTheRings(name, picture) {
        const { from, to, before } = await this.ask('besideTheRings', name, picture);
        await this.touch('touchStart', from);
        for (let i = 1; i <= 10; i++) {
            await this.touch('touchMove', between(from, to, i / 10));
        }
        for (let i = 0; i < 5; i++) {
            await this.touch('touchMove', to); // it stops before it lets go, or the page would go on rolling
            await this.settle();
        }
        await this.touch('touchEnd');
        const hasScrolled = place => Math.abs(place - before) > 20;
        if (!hasScrolled(await this.wait(() => this.ask('scrolled'), hasScrolled))) {
            this.report(`${name}: a finger on the ${picture}, beside its rings, does not scroll the page`);
        }
        await this.ask('stand');
    }
}

class Experiment {
    #page;
    #name;

    constructor(page, name) {
        this.#page = page;
        this.#name = name;
    }

    // ---- What the visitor does ----

    /** Drags a ring to a place, by mouse or by finger. */
    async drag(ring, place) {
        const page = this.#page;
        const { from, to, scrolled } = await this.#ask('grip', ring, place);
        if (page.isPhone) {
            await page.touch('touchStart', from);
        } else {
            await page.mouse('mouseMoved', from);
            await page.mouse('mousePressed', from);
        }
        for (let i = 1; i <= 8; i++) {
            const point = between(from, to, i / 8);
            await (page.isPhone ? page.touch('touchMove', point) : page.mouse('mouseMoved', point, true));
        }
        await page.settle();
        await (page.isPhone ? page.touch('touchEnd') : page.mouse('mouseReleased', to));
        await page.settle();
        if (Math.abs(await page.ask('scrolled') - scrolled) > 1) {
            page.report(`${this.#name}: dragging the ring "${ring}" scrolls the page`);
        }
    }

    /** Presses a key on a ring, for example "ArrowRight". */
    async keys(ring, key, times = 1) {
        await this.#ask('focus', 'ring', ring);
        for (let i = 0; i < times; i++) {
            await this.#page.key(key);
        }
        await this.#page.settle();
    }

    /** Types into a field instead of what stands there, letter by letter, and leaves it unless "isLeft" is false. Without a text, it empties the field. */
    async type(field, text, isLeft = true) {
        await this.#page.click(await this.#ask('spot', 'field', field), `the field "${field}"`);
        await this.#ask('select', field);
        for (const letter of text || ['Backspace']) {
            await this.#page.key(letter);
        }
        if (isLeft) {
            await this.#page.ask('leave');
        }
        await this.#page.settle();
    }

    /** Clicks the slider where this value is, and corrects the last steps with the arrow keys, as one does. */
    async slide(slider, value) {
        await this.#page.click(await this.#ask('spot', 'slider', slider, value), `the slider "${slider}"`, 'pointerup'); // a finger on a slider makes no click
        await this.#ask('focus', 'slider', slider);
        const steps = await this.#ask('stepsTo', slider, value);
        for (let i = 0; i < Math.abs(steps); i++) {
            await this.#page.key(steps > 0 ? 'ArrowRight' : 'ArrowLeft');
        }
        await this.#page.settle();
    }

    async press(button) {
        await this.#page.click(await this.#ask('spot', 'button', button), `the button "${button}"`);
    }

    /** As people do who are used to double clicks: twice at the same place, as fast as a hand can. What the button is called after the first time does not matter. */
    async pressTwice(button) {
        const spot = await this.#ask('spot', 'button', button);
        await this.#page.click(spot, `the button "${button}"`, 'click', 1);
        await this.#page.click(spot, `the button "${button}" the second time`, 'click', 2);
    }

    /** One of several choices, by its name. If two questions have the same answers, by both: "First: turn". */
    async choose(choice) {
        await this.#page.click(await this.#ask('spot', 'choice', choice), `the choice "${choice}"`);
    }

    /**
     * Waits until a ring has stopped moving. Needed before looking at the end of a way back: a movement that begins where it should end
     * looks right for its first moments.
     */
    async standStill(ring) {
        await this.#ask('standStill', ring);
    }

    /**
     * Whether nothing on the board moves for half a second from now on, neither the drawing nor a ring. It does not wait for that: give
     * "expect" this function if a movement may still be on its last steps.
     */
    isAtRest() {
        return this.#ask('isAtRest');
    }

    // ---- What the visitor reads ----

    /** Where a ring is: { place: [2, 1], says: "2 to the right, 1 up", colour: "first" }. */
    ring(name) {
        return this.#ask('ring', name);
    }

    /** What stands in a field. */
    field(name) {
        return this.#ask('field', name);
    }

    /** The numbers in several fields, whatever the language. */
    async numbers(...fields) {
        return (await Promise.all(fields.map(field => this.field(field)))).map(numberOf);
    }

    /** What stands beside the name of a slider. */
    slider(name) {
        return this.#ask('slider', name);
    }

    /** The sign beside the number in a field: "✓", "✗" or nothing. */
    sign(field) {
        return this.#ask('sign', field);
    }

    /** The numbers in a box that lie inside a dashed frame, from the left to the right and from the top to the bottom. */
    framed(box) {
        return this.#ask('framed', box);
    }

    /** What stands in a box that can only be read, column by column, without the words above it. */
    numbersIn(box) {
        return this.#ask('numbersIn', box);
    }

    /** What a box says that can only be read: "a + b: 1 to the left, 3 up." */
    box(word) {
        return this.#ask('box', word);
    }

    /** True for the choice that is chosen. */
    isChosen(choice) {
        return this.#ask('isChosen', choice);
    }

    /** The sentence below the experiment. */
    sentence() {
        return this.#ask('sentence');
    }

    /**
     * What the squares of a raster look like that is drawn as an SVG, row by row from the top: "#b9a9e4" for one that is filled with this colour, "hatched"
     * for one that is not filled but has a line through its middle, and "" for an empty one.
     */
    squares(picture) {
        return this.#ask('squares', picture);
    }

    /** The colour with which an element of the experiment is filled: "#ff8000". */
    squareOf(selector) {
        return this.#ask('squareOf', selector);
    }

    /** What stands in any other element of the experiment. */
    text(selector) {
        return this.#ask('text', selector);
    }

    /** How far to the right and down a choice stands in the experiment, in pixels. */
    whereIs(choice) {
        return this.#ask('whereIs', choice);
    }

    /** What stands in the table of the experiment, row by row, without its head. */
    table() {
        return this.#ask('table');
    }

    /** Whether a button cannot be pressed at the moment. */
    isOff(button) {
        return this.#ask('isOff', button);
    }

    // ---- What the visitor sees on the board. Colours are named as in app.css: first, second, result, chalk, chalk-soft ----

    /** Whether there is this colour at a place, or closer than some pixels to it. */
    has(colour, place, reach = 2) {
        return this.#ask('has', colour, place, reach);
    }

    /** Whether an arrow leads from one place to another: it is there all along, begins there, and has its point there. */
    hasArrow(colour, from, to) {
        return this.#ask('hasArrow', colour, from, to);
    }

    /** Whether an arrow is dashed, and not drawn in one piece. That it is there at all is what hasArrow says. */
    isDashed(colour, from, to) {
        return this.#ask('isDashed', colour, from, to);
    }

    /** Whether a shadow leads from one place to another. It is broader than an arrow, so thin ones may lie on it, and another shadow may go on. */
    hasShadow(from, to) {
        return this.#ask('hasShadow', from, to);
    }

    /** Whether a line, perhaps a dashed one, leads from one place to another. */
    hasLine(colour, from, to) {
        return this.#ask('hasLine', colour, from, to);
    }

    /** Whether all sides of a shape can be seen, as far as they are on the board, and are drawn without gaps. */
    hasShape(colour, corners) {
        return this.#ask('hasSides', colour, corners, false);
    }

    /** The same for an outline: its sides are dashed, so that it can be told apart from a shape without looking at the colour. */
    hasOutline(colour, corners) {
        return this.#ask('hasSides', colour, corners, true);
    }

    /** Whether a shape in this colour is filled at this place, and not only drawn as an outline. Lines and other shapes there are in the way. */
    hasFilling(colour, place) {
        return this.#ask('hasFilling', colour, place);
    }

    /** Whether a name in this colour stands beside the arrow between two places, or beside a single place, and no other name lies on it. */
    hasName(label, colour, from, to = from) {
        return this.#ask('hasName', label, colour, from, to);
    }

    /**
     * On which side of the line from one place to another a name stands: "left" or "right", as seen along the line. Undefined if there is no such name.
     * hasName only says that it is close to the line.
     */
    sideOfName(label, colour, from, to) {
        return this.#ask('sideOfName', label, colour, from, to);
    }

    /** The names on the board that can hardly be read, because a ring, another name or one of these arrows lies on them. Each arrow is a pair of places. */
    crossedOut(...arrows) {
        return this.#ask('crossedOut', arrows);
    }

    /** All dots on the board as they are drawn now: { place: [0.5, 0.5], colour: "chalk" }. */
    dots() {
        return this.#ask('dots');
    }

    /** How long one step on the plane is on the screen. */
    pixelsPerStep() {
        return this.#ask('pixelsPerStep');
    }

    /** Remembers what is drawn on the board now, for changedPixels. */
    rememberDrawing() {
        return this.#ask('rememberDrawing');
    }

    /** How many pixels look different now. Tiny differences do not count: the browser may change its way of drawing lines at any time. */
    changedPixels() {
        return this.#ask('changedPixels');
    }

    /** How large the part of the plane is that looks different now, in squares of the grid. Here, a paler shade counts as well. */
    changedArea() {
        return this.#ask('changedArea');
    }

    /**
     * All that is drawn on the board now: { lines: [{ corners, colour }], shapes: [{ corners, colour }], dots: [{ place, colour }], rings: [{ name, place }] }. A line
     * has two corners, its ends. That it can be seen is what hasLine and hasShape say.
     */
    drawing() {
        return this.#ask('drawing');
    }

    /** Presses a button or makes a choice ("button" or "choice"), and returns the drawing of every frame until nothing moves any more. The first one is that before it. */
    courseOfDrawing(kind, name) {
        return this.#ask('courseOfDrawing', kind, name);
    }

    /** Makes a choice, and says where the dot of this colour is in every frame until it stands still. The first place is that before the choice. */
    courseOfDot(colour, choice) {
        return this.#ask('courseOfDot', colour, choice);
    }

    /** Whether there is this colour so many pixels to the right of a place and below it, and exactly there. For what is drawn around a dot. */
    hasBeside(colour, place, [right, down]) {
        return this.#ask('hasBeside', colour, place, [right, down]);
    }

    /** Whether the goal at this place looks as if it had been reached: then its ring is filled with a paler shade of its colour. */
    isGoalReached(place, colour = 'chalk') {
        return this.#ask('isGoalReached', place, colour);
    }

    /**
     * Whether the streets of these two arrows can be seen, and no others: lines along both of them, one arrow apart, and nothing in the
     * middle between them. If the arrows lie on one line, only this line is there. For pairs whose streets are not too close together.
     */
    hasStreets(first, second) {
        return this.#ask('hasStreets', first, second);
    }

    /** Waits for an arrow and reports if it does not come. */
    async expectArrow(colour, from, to) {
        await this.#expectOnBoard(() => this.hasArrow(colour, from, to), `there is no arrow in the colour "${colour}" from ${from.join(' | ')} to ${to.join(' | ')}`);
    }

    /** Waits for a shadow and reports if it does not come. */
    async expectShadow(from, to) {
        await this.#expectOnBoard(() => this.hasShadow(from, to), `there is no shadow from ${from.join(' | ')} to ${to.join(' | ')}`);
    }

    /** Waits for a line and reports if it does not come. */
    async expectLine(colour, from, to) {
        await this.#expectOnBoard(() => this.hasLine(colour, from, to), `there is no line in the colour "${colour}" from ${from.join(' | ')} to ${to.join(' | ')}`);
    }

    /** Waits for a shape and reports if it does not come. */
    async expectShape(colour, corners) {
        await this.#expectOnBoard(() => this.hasShape(colour, corners), `there is no shape in the colour "${colour}" with the corners ${listed(corners)}`);
    }

    /** Waits for a dashed outline and reports if it does not come. */
    async expectOutline(colour, corners) {
        await this.#expectOnBoard(() => this.hasOutline(colour, corners), `there is no dashed outline in the colour "${colour}" with the corners ${listed(corners)}`);
    }

    /** Waits for a name and reports if it does not come. */
    async expectName(label, colour, from, to = from) {
        const where = from === to ? from.join(' | ') : `the way from ${from.join(' | ')} to ${to.join(' | ')}`;
        await this.#expectOnBoard(() => this.hasName(label, colour, from, to), `there is no name "${label}" in the colour "${colour}" beside ${where}`);
    }

    /** Waits for the streets of two arrows and reports if they do not come. */
    async expectStreets(first, second) {
        await this.#expectOnBoard(() => this.hasStreets(first, second), `the streets on the plane are not those of the arrows ${first.join(' | ')} and ${second.join(' | ')}`);
    }

    // ---- What the visitor does and sees in space. Places have three numbers. "isBeside" means the second picture on the same canvas ----

    /** Drags the picture so many pixels to the right and down, by mouse or by finger. */
    async turn([right, down]) {
        const page = this.#page;
        const { from, scrolled } = await this.#ask('gripOfSpace', [right, down]);
        const to = [from[0] + right, from[1] + down];
        await (page.isPhone ? page.touch('touchStart', from) : page.mouse('mouseMoved', from).then(() => page.mouse('mousePressed', from)));
        for (let i = 1; i <= 8; i++) {
            const point = between(from, to, i / 8);
            await (page.isPhone ? page.touch('touchMove', point) : page.mouse('mouseMoved', point, true));
        }
        await (page.isPhone ? page.touch('touchEnd') : page.mouse('mouseReleased', to));
        await page.settle();
        if (Math.abs(await page.ask('scrolled') - scrolled) > 1) {
            page.report(`${this.#name}: turning the picture scrolls the page`);
        }
    }

    /** Presses a key while the picture has the focus. */
    async keysInSpace(key, times = 1) {
        await this.#ask('focusSpace');
        for (let i = 0; i < times; i++) {
            await this.#page.key(key);
        }
        await this.#page.settle();
    }

    /** From where the picture is seen, for example [0, 0, -1] from the front. */
    direction() {
        return this.#ask('direction');
    }

    /** Waits until the picture is seen exactly from there, because on the last bit of its way it is still a few pixels off. */
    async expectDirection(when, direction) {
        const wanted = direction.map(value => value / Math.hypot(...direction));
        const isThere = ([x, y, z]) => Math.hypot(x - wanted[0], y - wanted[1], z - wanted[2]) < 0.001;
        const seen = await this.#page.wait(() => this.direction(), isThere);
        if (!isThere(seen)) {
            this.#page.report(`${this.#name}: ${when}, the picture is seen from ${listed([seen])} instead of ${listed([wanted])}`);
        }
    }

    /** The width and the height of the canvas in pixels. */
    sizeOfSpace() {
        return this.#ask('sizeOfSpace');
    }

    /** Where the app says that these places are on the canvas, in pixels from its upper left corner. */
    pixelsOf(places, isBeside = false) {
        return this.#ask('pixelsOf', places, isBeside);
    }

    /** What the picture shows at these pixels: "#46659f", or "" where nothing has been drawn. Names lie on another canvas and are not in the way. */
    coloursAt(pixels) {
        return this.#ask('coloursAt', pixels);
    }

    /** Where the middle of all points of this colour is that are closer than "reach" to a pixel, or null if there are none. For dots. */
    middleOfColour(colour, pixel, reach = 14) {
        return this.#ask('middleOfColour', colour, pixel, reach);
    }

    /** All names on the canvas: { text, colour: "first", at: [x, y], reach: [half its width, half its height] }, in pixels. */
    namesInSpace() {
        return this.#ask('namesInSpace');
    }

    /** All rings on the canvas: { colour: "chalk", at: [x, y] }, in pixels. */
    ringsInSpace() {
        return this.#ask('ringsInSpace');
    }

    /** Makes a choice, and says where the only ring is in every frame until it stands still, and which colour a part of the page has: [{ at: [x, y], colour: "#ff8000" }, ...]. */
    courseOfRing(choice, selector) {
        return this.#ask('courseOfRing', choice, selector);
    }

    /**
     * Starts a movement with one button and presses another one while the picture is on its way, as soon as a name has come "distance" pixels far. Then the
     * picture has to go on from there: says something if one of the next two pictures is closer to the beginning than to the place where the name was.
     */
    async pressOnItsWay(first, second, name, distance) {
        const { began, was, next } = await this.#ask('pressOnItsWay', first, second, name, distance);
        const far = (a, b) => Math.hypot(a[0] - b[0], a[1] - b[1]);
        if (next.length === 0 || next.some(at => far(at, was) > far(at, began))) {
            this.#page.report(`${this.#name}: "${second}" in the middle of "${first}" makes the picture jump: ${name} went from ${listed([began])} to ${listed([was])}, and then it was at ${listed(next)}`);
        }
    }

    /**
     * Photographs the screen, and says whether it shows the newest picture. All other questions draw it anew before they look, so they do not notice an old one.
     * This one does the same after its photograph. So ask it directly after something has changed, before all others, and only once: the second answer is always yes.
     */
    async isUpToDate() {
        const box = await this.#ask('boxOfSpace');
        const seen = await this.#page.photograph(box);
        await this.#ask('namesInSpace'); // draws it
        await this.#page.settle();
        return seen === await this.#page.photograph(box);
    }

    /** The same as "coloursAt", but of what stands on the screen: with the names and rings, which lie on a canvas of their own above the picture. */
    async coloursOnScreen(pixels) {
        return this.#ask('coloursOfPhotograph', await this.#page.photograph(await this.#ask('boxOfSpace')), pixels);
    }

    /** Presses a button while the picture is far away from the window, waits until nothing moves any more, and scrolls back. */
    async pressFarAway(button) {
        await this.#ask('pressFarAway', button);
        await this.#page.settle();
    }

    /** Presses a view button, and says by how many degrees the picture turns until it is there. */
    degreesOfGlide(button) {
        return this.#ask('degreesOfGlide', button);
    }

    /**
     * Presses a button that moves two pictures one after the other, and says which of them is the first: "left" or "right". Before that, both have to look the
     * same, already in the very first picture. Looks at the names of their arrows.
     */
    whichMovesFirst(button) {
        return this.#ask('whichMovesFirst', button);
    }

    /** All names, as they would stand on a canvas with this width. */
    namesInWidth(width) {
        return this.#ask('namesInWidth', width);
    }

    /** The numbers beside the picture that need two lines, for example "−0.5", if the whole experiment is only as wide as this. */
    brokenNumbersInWidth(width) {
        return this.#ask('brokenNumbersInWidth', width);
    }

    /** What a screen reader says about the picture. */
    description() {
        return this.#ask('description');
    }

    /**
     * Looks at every frame while something moves. "ways" are pairs of places, and the result says on which of them the colour has been
     * seen, in this order: [0, 1] if a dot went first along the first way and then along the second. Looks until all have been seen, or
     * for some seconds.
     */
    async follow(colour, ways, action) {
        await this.#ask('follow', colour, ways);
        await action();
        return this.#page.wait(() => this.#page.ask('followed'), seen => seen.length === ways.length);
    }

    async #expectOnBoard(look, problem) {
        if (!await this.#page.wait(look, isThere => isThere)) {
            this.#page.report(`${this.#name}: ${problem}`);
        }
    }

    #ask(question, ...details) {
        return this.#page.ask(question, this.#name, ...details);
    }
}

/** Places for a message: "0.4 | 0.1, 0.8 | 0.1". */
function listed(places) {
    return places.map(place => place.map(number => Number(number.toFixed(2))).join(' | ')).join(', ');
}

/** "−1,5" is -1.5. */
export function numberOf(text) {
    return Number(text.replace('\u2212', '-').replace(',', '.'));
}

function between(from, to, share) {
    return from.map((value, i) => value + share * (to[i] - value));
}

function isSame(actual, expected) {
    if (typeof actual === 'number' && typeof expected === 'number') {
        return Math.abs(actual - expected) < CLOSE_ENOUGH;
    }
    if (actual && expected && typeof actual === 'object' && typeof expected === 'object') {
        const names = Object.keys(expected);
        return names.length === Object.keys(actual).length && names.every(name => isSame(actual[name], expected[name]));
    }
    return actual === expected;
}

/** Runs inside the page, from its beginning: as if the browser could not draw in space. */
function blind() {
    const { getContext } = HTMLCanvasElement.prototype;
    HTMLCanvasElement.prototype.getContext = function (kind, ...options) {
        return kind.startsWith('webgl') ? null : getContext.call(this, kind, ...options);
    };
}

/** Runs inside the page, from its beginning. Whatever is thrown here ends the test of this window, so it says what a visitor would say. */
function eyes() {
    const NEARLY = 32; // so much may a colour differ: edges are soft
    const LONGEST_DASH = 11; // pixels. Those of an outline have about 6, those of an arrow about 8
    const heights = new Map(); // board -> its heights so far, each with the sentence that stood there
    const heard = { click: 0, pointerup: 0 };
    let followed = [];

    // A busy computer leaves out frames, and with them the beginning or the end of a movement. So the clock of the page stands still for
    // whatever a frame takes longer than this: then every movement is seen in as many steps, only more slowly.
    const FRAME = 34;
    const [now, nextFrame] = [performance.now.bind(performance), requestAnimationFrame];
    let late = 0;
    performance.now = () => now() - late;
    globalThis.requestAnimationFrame = pass => {
        const asked = performance.now();
        return nextFrame(time => {
            late += Math.max(0, time - late - asked - FRAME);
            pass(time - late);
        });
    };

    // On the canvas, a name is nothing but pixels. So whatever is written there is noted, until the canvas is wiped for the next picture.
    const written = new Map(); // canvas -> texts, each with its colour, the pixel in its middle, and how far it reaches from there
    const { clearRect, fillText } = CanvasRenderingContext2D.prototype;
    CanvasRenderingContext2D.prototype.clearRect = function (...box) {
        written.set(this.canvas, []);
        rounds.set(this.canvas, []);
        straight.set(this.canvas, []);
        clearRect.apply(this, box);
    };
    CanvasRenderingContext2D.prototype.fillText = function (text, x, y) {
        const { width, actualBoundingBoxAscent: up, actualBoundingBoxDescent: down } = this.measureText(text);
        written.get(this.canvas)?.push({ text: clean(text), colour: this.fillStyle, at: [x + width / 2, y + (down - up) / 2], reach: [width / 2, (up + down) / 2] });
        fillText.call(this, text, x, y);
    };

    // The same for circles: dots are filled, and rings have only an outline.
    const rounds = new Map(); // canvas -> circles, each with its colour, its middle and its radius
    const straight = new Map(); // canvas -> lines and filled shapes, each with its colour and its corners
    const { beginPath, moveTo, lineTo, arc, fill, stroke } = CanvasRenderingContext2D.prototype;
    let circle = null; // the path that is drawn at the moment, if it is one
    let corners = []; // of this path
    CanvasRenderingContext2D.prototype.beginPath = function () {
        circle = null;
        corners = [];
        beginPath.call(this);
    };
    CanvasRenderingContext2D.prototype.moveTo = function (x, y) {
        corners.push([x, y]);
        moveTo.call(this, x, y);
    };
    CanvasRenderingContext2D.prototype.lineTo = function (x, y) {
        corners.push([x, y]);
        lineTo.call(this, x, y);
    };
    CanvasRenderingContext2D.prototype.arc = function (x, y, radius, from, to, ...more) {
        circle = to - from > 6.28 ? { at: [x, y], radius } : null;
        arc.call(this, x, y, radius, from, to, ...more);
    };
    CanvasRenderingContext2D.prototype.fill = function (...how) {
        circle && rounds.get(this.canvas)?.push({ ...circle, isFilled: true, colour: this.fillStyle });
        this.globalAlpha < 1 && corners.length > 2 && straight.get(this.canvas)?.push({ corners, colour: this.fillStyle });
        fill.apply(this, how);
    };
    CanvasRenderingContext2D.prototype.stroke = function (...how) {
        circle && rounds.get(this.canvas)?.push({ ...circle, isFilled: false, colour: this.strokeStyle });
        corners.length === 2 && straight.get(this.canvas)?.push({ corners, colour: this.strokeStyle });
        stroke.apply(this, how);
    };
    let remembered = []; // what a board looked like
    const pixelsOfPlane = name => {
        const canvas = demoOf(name).querySelector('.plane canvas');
        return canvas.getContext('2d').getImageData(0, 0, canvas.width, canvas.height).data;
    };
    /** What a colour on a canvas is called in app.css. */
    const nameOfColour = (element, value) => ['first', 'second', 'result', 'chalk', 'chalk-soft', 'board'].find(colour => getComputedStyle(element).getPropertyValue(`--${colour}`).trim().toLowerCase() === value);

    const observer = new ResizeObserver(entries => {
        for (const { target } of entries) {
            const height = Math.round(target.getBoundingClientRect().height);
            if (height > 0 && target.querySelector('[data-demo]')) {
                heights.set(target, (heights.get(target) ?? new Map()).set(height, clean(target.querySelector('.reading')?.innerText)));
            }
        }
    });
    const watchBoards = () => document.querySelectorAll('.demo').forEach(board => observer.observe(board));
    addEventListener('DOMContentLoaded', watchBoards);
    Object.keys(heard).forEach(event => addEventListener(event, () => heard[event]++, { capture: true }));

    const demoOf = name => document.querySelector(`[data-demo="${name}"]`) ?? stop(`there is no experiment "${name}"`);
    const stop = problem => {
        throw new Error(problem);
    };

    /** Without the characters that only keep a line together. */
    const clean = text => (text ?? '').replace(/\u2060/g, '').replace(/\s+/g, ' ').trim();

    /** Only those that can be seen: an experiment may have more of them than it shows. */
    const ringsIn = element => [...element.querySelectorAll('.plane-handle')].filter(ring => ring.getClientRects().length > 0);

    const kinds = {
        ring: demo => ringsIn(demo).map(ring => [ring.ariaLabel, ring]),
        field: demo => [...demo.querySelectorAll('input[type="text"]')].map(field => [field.ariaLabel, field]),
        slider: demo => [...demo.querySelectorAll('input[type="range"]')].map(slider => [clean(slider.labels[0]?.textContent), slider]),
        button: demo => [...demo.querySelectorAll('button')].map(button => [clean(button.textContent), button]),
        choice: demo => {
            const all = [...demo.querySelectorAll('input[type="radio"], input[type="checkbox"]')].map(choice => [clean(choice.labels[0]?.textContent), choice]);
            const question = choice => clean(choice.closest('.choice')?.querySelector('legend')?.textContent);
            return all.map(([label, choice]) => [all.filter(([other]) => other === label).length > 1 ? `${question(choice)}: ${label}` : label, choice]);
        },
        box: demo => [...demo.querySelectorAll('.columns[role="img"]')].map(box => [clean(box.ariaLabel).split(':')[0], box]),
    };
    const find = (name, kind, wanted) => {
        const all = kinds[kind](demoOf(name));
        const found = all.filter(([label]) => label === wanted);
        return found.length === 1 ? found[0][1]
            : stop(`${name}: there ${found.length === 0 ? 'is no' : `are ${found.length} times the`} ${kind} "${wanted}", but there are: ${all.map(([label]) => `"${label}"`).join(', ')}`);
    };

    const layout = async name => {
        const plane = demoOf(name).querySelector('.plane');
        const { visible } = await import(new URL('js/plane.js', document.baseURI)); // the same module that has drawn the plane
        const [xMin, yMin, xMax, yMax] = visible(plane.id);
        const { left, top, width } = plane.querySelector('canvas').getBoundingClientRect();
        const scale = width / (xMax - xMin);
        return { scale, left: left - xMin * scale, top: top + yMax * scale, plane, area: { xMin, yMin, xMax, yMax } };
    };
    const toPixels = ([x, y], { scale, left, top }) => [left + x * scale, top - y * scale];
    const middleOf = element => {
        const { left, top, width, height } = element.getBoundingClientRect();
        return [left + width / 2, top + height / 2];
    };

    /** What a finger at this point would touch must be the element, or its name. */
    const mustBeFree = ([x, y], element, what) => {
        const above = document.elementFromPoint(x, y);
        if (!above || !(element.contains(above) || [...element.labels ?? []].some(label => label.contains(above)))) {
            stop(`${what} cannot be touched, ${above ? `because <${above.localName} class="${above.className}"> lies above it` : 'it is outside of the window'}`);
        }
        return [x, y];
    };

    /** Reads the canvas once and returns a function that looks for a colour at a place of the plane. */
    const look = async (name, colour) => {
        const { scale, left, top, plane, area } = await layout(name);
        const canvas = plane.querySelector('canvas');
        const box = canvas.getBoundingClientRect();
        const ratio = canvas.width / box.width;
        const { data, width, height } = canvas.getContext('2d').getImageData(0, 0, canvas.width, canvas.height);
        const value = getComputedStyle(plane).getPropertyValue(`--${colour}`).trim();
        const channels = [1, 3, 5].map(i => parseInt(value.slice(i, i + 2), 16));
        const isThere = (column, row) => {
            const first = 4 * (row * width + column);
            return column >= 0 && column < width && row >= 0 && row < height
                && data[first + 3] > 128 && channels.every((channel, i) => Math.abs(data[first + i] - channel) < NEARLY);
        };
        const has = (place, reach = 2, [right, down] = [0, 0]) => {
            const [x, y] = toPixels(place, { scale, left: left - box.left, top: top - box.top });
            const [column, row, far] = [(x + right) * ratio, (y + down) * ratio, Math.ceil(reach * ratio)].map(Math.floor);
            for (let i = -far; i <= far; i++) {
                for (let j = -far; j <= far; j++) {
                    if (isThere(column + i, row + j)) {
                        return true;
                    }
                }
            }
            return false;
        };
        /** Whether exactly this point shows the colour, laid on the board with this opacity. */
        const shows = (place, opacity) => {
            const [x, y] = toPixels(place, { scale, left: left - box.left, top: top - box.top });
            const first = 4 * (Math.floor(y * ratio) * width + Math.floor(x * ratio));
            const shown = data[first + 3] / 255; // the board lies below the canvas
            return Math.abs(shown - opacity) < 0.1 && channels.every((channel, i) => Math.abs(data[first + i] - channel) < NEARLY);
        };
        return { has, shows, scale, area };
    };
    const along = ([x1, y1], [x2, y2], share) => [x1 + share * (x2 - x1), y1 + share * (y2 - y1)];
    /** The longest piece of a line without a gap, in pixels, along its middle. */
    const longestPiece = ({ has, scale }, from, to) => {
        const steps = Math.ceil(2 * scale * Math.hypot(to[0] - from[0], to[1] - from[1]));
        let [longest, piece] = [0, 0];
        for (let step = 0; step <= steps; step++) {
            piece = has(along(from, to, step / steps), 0) ? piece + 0.5 : 0;
            longest = Math.max(longest, piece);
        }
        return longest;
    };
    /** What is written on the canvas now, a colour as it is noted there, and a function that says where a place of the plane is on it, in pixels. */
    const namesOn = async (name, colour) => {
        const { scale, left, top, plane } = await layout(name);
        const canvas = plane.querySelector('canvas');
        const box = canvas.getBoundingClientRect();
        return {
            canvas,
            names: written.get(canvas) ?? [],
            wanted: getComputedStyle(plane).getPropertyValue(`--${colour}`).trim().toLowerCase(),
            onCanvas: place => toPixels(place, { scale, left: left - box.left, top: top - box.top }),
        };
    };
    /** A picture in space, and the same module that has drawn it. */
    const spaceOf = async name => {
        const space = demoOf(name).querySelector('.space') ?? stop(`${name}: there is no picture in space`);
        return { space, id: space.id, canvas: space.querySelector('canvas:not(.names)'), module: await import(new URL('js/space.js', document.baseURI)) };
    };
    const contexts = []; // of pictures that should be given back

    const middleOfColour = ({ id, canvas, module }, colour, [x, y], reach) => {
        const { width, height, data } = module.picture(id);
        const ratio = width / canvas.clientWidth;
        const channels = [1, 3, 5].map(i => parseInt(colour.slice(i, i + 2), 16));
        const sum = [0, 0, 0];
        for (let row = 0; row < height; row++) {
            for (let column = 0; column < width; column++) {
                const first = 4 * (row * width + column);
                const place = [(column + 0.5) / ratio, (height - row - 0.5) / ratio];
                if (Math.hypot(place[0] - x, place[1] - y) < reach && data[first + 3] > 128 && channels.every((channel, i) => Math.abs(data[first + i] - channel) < NEARLY)) {
                    [place[0], place[1], 1].forEach((value, i) => sum[i] += value);
                }
            }
        }
        return sum[2] === 0 ? null : [sum[0] / sum[2], sum[1] / sum[2]];
    };

    /** "rgb(255, 128, 0)" is "#ff8000". */
    const hex = colour => `#${colour.match(/\d+/g).slice(0, 3).map(channel => Number(channel).toString(16).padStart(2, '0')).join('')}`;
    /** The rings on the canvas of the names, without the dark edge around each. */
    const ringsOf = space => (rounds.get(space.querySelector('.names')) ?? []).filter(({ isFilled }) => !isFilled)
        .map(({ at, colour }) => ({ at, colour: nameOfColour(space, colour) })).filter(({ colour }) => colour !== 'board');
    /** Starts something and looks once per frame until nothing has changed for ten frames. Returns everything that was seen, from before the beginning on. */
    const watchCourse = async (look, start) => {
        const seen = [look()];
        start();
        for (let quiet = 0; quiet < 10;) {
            await new Promise(resolve => requestAnimationFrame(resolve));
            const now = look();
            const isSame = JSON.stringify(now) === JSON.stringify(seen.at(-1));
            quiet = isSame ? quiet + 1 : 0;
            if (!isSame) {
                seen.push(now);
            }
            if (seen.length > 600) {
                stop('a movement does not end');
            }
        }
        return seen;
    };

    const shares = (first, last, count) => Array.from({ length: count }, (_, i) => first + (last - first) * i / (count - 1));

    /** All lines, shapes, dots and rings on a plane as they are at the moment, in places of the plane. */
    const drawingOf = (name, { plane, scale, area: { xMin, yMax } }) => {
        const canvas = plane.querySelector('canvas');
        const box = canvas.getBoundingClientRect();
        const toPlace = ([x, y]) => [xMin + x / scale, yMax - y / scale];
        const all = (straight.get(canvas) ?? []).map(({ corners, colour }) => ({ corners: corners.map(toPlace), colour: nameOfColour(plane, colour) }));
        return {
            lines: all.filter(({ corners, colour }) => corners.length === 2 && ['first', 'second', 'result', 'chalk'].includes(colour)), // not those of the grid
            shapes: all.filter(({ corners }) => corners.length > 2),
            dots: (rounds.get(canvas) ?? []).filter(({ isFilled }) => isFilled).map(({ at, colour }) => ({ place: toPlace(at), colour: nameOfColour(plane, colour) })),
            rings: kinds.ring(demoOf(name)).map(([label, ring]) => ({ name: label, place: toPlace(middleOf(ring).map((value, i) => value - [box.left, box.top][i])) })),
        };
    };

    return {
        isReady: () => {
            const demos = [...document.querySelectorAll('[data-demo]')];
            const isReady = document.readyState === 'complete' && demos.length > 0 && demos.every(demo => demo.dataset.ready === 'true')
                && document.querySelector('[data-result]')?.dataset.result !== 'running';
            if (isReady) {
                watchBoards(); // also those that did not exist at the beginning
            }
            return isReady;
        },
        frames: async count => {
            for (let i = 0; i < count; i++) {
                await new Promise(resolve => requestAnimationFrame(resolve));
            }
        },
        pause: async milliseconds => {
            for (const start = performance.now(); performance.now() - start < milliseconds;) {
                await new Promise(resolve => requestAnimationFrame(resolve));
            }
        },
        heard: event => heard[event],
        scrolled: () => scrollY,
        /** The experiments that have a plane. Not every one needs one. */
        planes: () => [...document.querySelectorAll('[data-demo]:has(.plane)')].map(demo => demo.dataset.demo),
        spaces: () => [...document.querySelectorAll('[data-demo]:has(.space canvas)')].map(demo => demo.dataset.demo),
        sideways: () => document.documentElement.scrollWidth - document.documentElement.clientWidth,

        /** The experiments that have a plane or another picture. */
        pictures: () => [...document.querySelectorAll('[data-demo]:has(.plane, .space canvas, svg)')].map(demo => demo.dataset.demo),

        /** Goes through all controls as with the Tab key, and then to the sentence, and looks whether the plane can be seen completely beside each of them. */
        hiddenPictures: name => {
            const demo = demoOf(name);
            const canvases = [...demo.querySelectorAll(':is(.plane, .space) canvas:not(.names)')];
            const all = canvases.length > 0 ? canvases : [[...demo.querySelectorAll('svg')].reduce((one, other) => other.clientHeight > one.clientHeight ? other : one)]; // the largest one
            return [...demo.querySelectorAll('button, input, .reading')].flatMap(control => all.map(canvas => [canvas, control])).flatMap(([canvas, control]) => {
                control.scrollIntoView({ block: 'nearest' });
                const [plane, own] = [canvas, control].map(element => element.getBoundingClientRect());
                const what = control.matches('.reading') ? 'the sentence' : `"${clean(control.ariaLabel ?? control.labels?.[0]?.textContent ?? control.textContent)}"`;
                return plane.top < -1 || plane.bottom > innerHeight + 1 ? [`${name}: whoever uses or reads ${what} does not see the plane completely`]
                    : own.top < plane.bottom && own.bottom > plane.top && own.left < plane.right && own.right > plane.left ? [`${name}: the plane covers ${what}`]
                    : [];
            });
        },

        /** Two points on the plane, one above the other, for a finger that touches no ring. */
        besideTheRings: async (name, picture) => {
            const plane = demoOf(name).querySelector(`.${picture}`);
            plane.scrollIntoView({ block: 'center' });
            const { left, top, right, bottom } = plane.getBoundingClientRect();
            const rings = ringsIn(plane).map(middleOf);
            const isUp = scrollY + innerHeight + 100 < document.documentElement.scrollHeight;
            for (let x = left + 10; x < right - 10; x += 10) {
                const from = [x, isUp ? bottom - 10 : top + 10];
                if (rings.every(ring => Math.hypot(ring[0] - from[0], ring[1] - from[1]) > 40)) {
                    return { from, to: [x, from[1] + (isUp ? -80 : 80)], before: scrollY };
                }
            }
            return stop(`${name}: there is no place on the plane beside its rings`);
        },
        stand: async () => {
            for (let last; last !== scrollY;) {
                last = scrollY;
                await new Promise(resolve => setTimeout(resolve, 100));
            }
        },

        jumps: () => [...heights].filter(([board, all]) => board.isConnected && all.size > 1).map(([board, all]) =>
            `${board.querySelector('[data-demo]').dataset.demo}: the experiment changes its height, so everything below it jumps: ${[...all].map(([height, sentence]) => `${height} px with "${sentence}"`).join(', ')}`),

        standStill: async (name, ring) => {
            const element = find(name, 'ring', ring);
            for (let last, frames = 0; frames < 20;) {
                await new Promise(resolve => requestAnimationFrame(resolve));
                const place = middleOf(element).join();
                frames = place === last ? frames + 1 : 0;
                last = place;
            }
        },

        isAtRest: async name => {
            const space = demoOf(name).querySelector('.space canvas') && await spaceOf(name);
            const inSpace = () => `${space.module.picture(space.id).data.reduce((sum, value) => (31 * sum + value) % 1000003, 7)}${space.space.querySelector('.names').toDataURL()}`;
            const drawn = demo => [space ? inSpace() : '', demo.querySelector('.plane canvas')?.toDataURL() ?? [...demo.querySelectorAll('svg path')].map(path => path.getAttribute('d')).join()].join();
            const picture = () => [drawn(demoOf(name)), ...kinds.ring(demoOf(name)).map(([, ring]) => ring.style.transform)].join();
            const first = picture();
            for (let frames = 0; frames < 30; frames++) {
                await new Promise(resolve => requestAnimationFrame(resolve));
                if (picture() !== first) {
                    return false;
                }
            }
            return true;
        },

        grip: async (name, ring, place) => {
            const element = find(name, 'ring', ring);
            demoOf(name).querySelector('.plane').scrollIntoView({ block: 'nearest' });
            const from = mustBeFree(middleOf(element), element, `the ring "${ring}"`);
            return { from, to: toPixels(place, await layout(name)), scrolled: scrollY };
        },
        /** Where to click a control. A slider is clicked where the thumb would be with this value. */
        spot: (name, kind, wanted, value) => {
            const element = find(name, kind, wanted);
            if (element.matches(':disabled')) {
                stop(`${name}: the ${kind} "${wanted}" is switched off`);
            }
            element.scrollIntoView({ block: 'nearest' });
            const spot = middleOf(element);
            if (kind === 'slider') {
                const { left, width } = element.getBoundingClientRect();
                const thumb = 24;
                spot[0] = left + thumb / 2 + (value - element.min) / (element.max - element.min) * (width - thumb);
            }
            return mustBeFree(spot, element, `the ${kind} "${wanted}"`);
        },
        stepsTo: (name, slider, value) => {
            const element = find(name, 'slider', slider);
            return Math.round((value - element.value) / element.step);
        },
        home: () => {
            scrollTo(0, 0);
            const link = document.querySelector('header .home') ?? stop('there is no name of the site above the page');
            return mustBeFree(middleOf(link), link, 'the name of the site');
        },
        hasLeft: () => !document.querySelector('[data-demo]') && document.querySelector('.chapters') !== null,

        focus: (name, kind, wanted) => find(name, kind, wanted).focus(),
        select: (name, field) => find(name, 'field', field).select(),
        leave: () => document.activeElement.blur(),

        ring: async (name, wanted) => {
            const element = find(name, 'ring', wanted);
            const { scale, left, top } = await layout(name);
            const [x, y] = middleOf(element);
            return {
                place: [(x - left) / scale, (top - y) / scale],
                says: clean(element.ariaValueText),
                colour: element.style.getPropertyValue('--handle').match(/--([a-z-]+)/)?.[1],
            };
        },
        field: (name, field) => find(name, 'field', field).value,
        sign: (name, field) => clean(find(name, 'field', field).parentElement.querySelector('.sign')?.innerText),
        framed: (name, wanted) => {
            const box = find(name, 'box', wanted);
            const frames = [...box.querySelectorAll('.mark')].filter(mark => getComputedStyle(mark).borderStyle === 'dashed').map(mark => mark.getBoundingClientRect());
            return [...box.querySelectorAll('.number')].map(number => [middleOf(number), clean(number.innerText)])
                .filter(([[x, y]]) => frames.some(({ left, top, right, bottom }) => x > left && x < right && y > top && y < bottom))
                .sort(([[x1, y1]], [[x2, y2]]) => Math.abs(y1 - y2) > 5 ? y1 - y2 : x1 - x2).map(([, text]) => text);
        },
        numbersIn: (name, box) => [...find(name, 'box', box).querySelectorAll('.number')].map(number => clean(number.innerText)),
        /** The name of what the next key goes to. */
        focused: () => {
            const { ariaLabel, labels, textContent } = document.activeElement;
            return clean(ariaLabel ?? labels?.[0]?.textContent ?? textContent);
        },
        slider: (name, slider) => clean(find(name, 'slider', slider).ariaValueText),
        box: (name, word) => clean(find(name, 'box', word).ariaLabel),
        table: name => [...demoOf(name).querySelectorAll('tbody tr')].map(row => [...row.cells].map(cell => clean(cell.textContent))),
        isChosen: (name, choice) => find(name, 'choice', choice).checked,
        sentence: name => clean(demoOf(name).querySelector('.reading').innerText),
        squares: (name, picture) => {
            const svg = demoOf(name).querySelector(`svg${picture}`) ?? stop(`${name}: there is no picture "${picture}"`);
            const paths = [...svg.querySelectorAll('path')].filter(path => path.getAttribute('d')).reverse().map(path => ({ path, style: getComputedStyle(path) })); // the uppermost one first
            const lookOf = middle => {
                for (const { path, style } of paths) {
                    if (style.fill !== 'none' && path.isPointInFill(middle)) {
                        return hex(style.fill);
                    }
                    if (style.stroke !== 'none' && path.isPointInStroke(middle)) {
                        return 'hatched';
                    }
                }
                return '';
            };
            const { width, height } = svg.viewBox.baseVal;
            return Array.from({ length: height }, (_, row) => Array.from({ length: width }, (_, column) => lookOf(new DOMPoint(column + 0.5, row + 0.5))));
        },
        squareOf: (name, selector) => hex(getComputedStyle(demoOf(name).querySelector(selector) ?? stop(`${name}: there is no ${selector}`)).backgroundColor),
        isOff: (name, button) => find(name, 'button', button).matches(':disabled'), // also if the whole experiment is switched off
        areOff: name => [...demoOf(name).querySelectorAll('button, input')].every(control => control.matches(':disabled')),
        whereIs: (name, choice) => {
            const [board, circle] = [demoOf(name), find(name, 'choice', choice)].map(element => element.getBoundingClientRect());
            return [circle.left - board.left, circle.top - board.top].map(Math.round);
        },
        text: (name, selector) => clean((demoOf(name).querySelector(selector) ?? stop(`${name}: there is no ${selector}`)).innerText),

        has: async (name, colour, place, reach) => (await look(name, colour)).has(place, reach),
        dots: async name => drawingOf(name, await layout(name)).dots,
        drawing: async name => drawingOf(name, await layout(name)),
        courseOfDrawing: async (name, kind, wanted) => {
            const place = await layout(name);
            return watchCourse(() => drawingOf(name, place), () => find(name, kind, wanted).click());
        },
        pixelsPerStep: async name => (await layout(name)).scale,
        rememberDrawing: name => {
            remembered = pixelsOfPlane(name);
        },
        changedPixels: name => {
            const now = pixelsOfPlane(name);
            return now.length !== remembered.length ? now.length / 4 : now.filter((value, i) => Math.abs(value - remembered[i]) > 40).length;
        },
        changedArea: async name => {
            const [now, { scale, plane }] = [pixelsOfPlane(name), await layout(name)];
            const ratio = plane.querySelector('canvas').width / plane.querySelector('canvas').clientWidth;
            let pixels = 0;
            for (let i = 0; i < now.length; i += 4) {
                pixels += [0, 1, 2, 3].some(k => Math.abs(now[i + k] - remembered[i + k]) > 10) ? 1 : 0;
            }
            return pixels / (scale * ratio) ** 2;
        },
        courseOfDot: async (name, colour, choice) => {
            const { plane, scale, area: { xMin, yMax } } = await layout(name);
            const canvas = plane.querySelector('canvas');
            const place = () => {
                const [x, y] = rounds.get(canvas).findLast(dot => dot.isFilled && nameOfColour(plane, dot.colour) === colour).at;
                return [xMin + x / scale, yMax - y / scale];
            };
            return watchCourse(place, () => find(name, 'choice', choice).click());
        },
        hasBeside: async (name, colour, place, aside) => (await look(name, colour)).has(place, 0, aside),
        hasArrow: async (name, colour, from, to) => {
            const { has, scale } = await look(name, colour);
            const length = Math.hypot(to[0] - from[0], to[1] - from[1]);
            const [right, down] = [(to[0] - from[0]) / length, (from[1] - to[1]) / length];
            const beyond = 7; // pixels. The name of the arrow is farther away, and its ring is not on the canvas
            return shares(6 / scale / length, 1 - 3 / scale / length, 12).every(share => has(along(from, to, share)))
                && !has(from, 1, [-right * beyond, -down * beyond]) && !has(to, 1, [right * beyond, down * beyond]);
        },
        hasShadow: async (name, from, to) => {
            const { has, scale } = await look(name, 'result');
            const length = Math.hypot(to[0] - from[0], to[1] - from[1]) * scale; // everything in pixels, as in plane.js
            const [right, down] = [(to[0] - from[0]) * scale / length, (from[1] - to[1]) * scale / length];
            const head = Math.min(20, 0.6 * length);
            const isBeside = (ahead, aside, reach) => [aside, -aside].some(side => has(from, reach, [ahead * right + side * down, ahead * down - side * right]));
            const shaft = shares(3, length - head, 24);
            return shaft.filter(ahead => isBeside(ahead, 3.5, 1)).length > 0.75 * shaft.length // the point of a thin arrow, or a name, may cover some of it
                && isBeside(length - head + 2, 7, 1) && !isBeside(length - head - 3, 7, 1) // here its point begins, which is broader
                && !isBeside(-4, 4, 0.5);
        },
        hasLine: async (name, colour, from, to) => {
            const { has } = await look(name, colour);
            const all = shares(0.1, 0.9, 40);
            return all.filter(share => has(along(from, to, share), 1)).length > 0.4 * all.length;
        },
        hasSides: async (name, colour, corners, isDashed) => {
            const { has, scale, area: { xMin, yMin, xMax, yMax } } = await look(name, colour);
            const sides = corners.map((corner, i) => [corner, corners[(i + 1) % corners.length]]);
            const canBeSeen = sides.every(side => {
                const all = shares(0.1, 0.9, 40).map(share => along(...side, share)).filter(([x, y]) => x > xMin && x < xMax && y > yMin && y < yMax);
                return all.filter(place => has(place, 1)).length >= 0.4 * all.length;
            });
            // One side of a shape is always longer than a dash.
            return canBeSeen && sides.every(([from, to]) => longestPiece({ has, scale }, from, to) < LONGEST_DASH) === isDashed;
        },
        isDashed: async (name, colour, from, to) => {
            const { has, scale } = await look(name, colour);
            const head = 16 / scale / Math.hypot(to[0] - from[0], to[1] - from[1]); // its point is never dashed
            return longestPiece({ has, scale }, from, along(from, to, 1 - head)) < LONGEST_DASH;
        },
        hasFilling: async (name, colour, place) => (await look(name, colour)).shows(place, 0.22),
        hasStreets: async (name, first, second) => {
            const { has, area: { xMin, yMin, xMax, yMax } } = await look(name, 'board-grid-moved');
            const isInside = ([x, y]) => x > xMin + 0.1 && x < xMax - 0.1 && y > yMin + 0.1 && y < yMax - 0.1;
            const above = await Promise.all(['first', 'second', 'result', 'chalk'].map(colour => look(name, colour)));
            const isCovered = place => above.some(({ has }) => has(place, 4));
            // How much of a line without ends can be seen, apart from what arrows, dots and names cover. Other streets cross it.
            const seen = ([x, y], [right, up]) => {
                const all = shares(-20, 20, 1601).map(way => way / Math.hypot(right, up)).map(way => [x + way * right, y + way * up]).filter(isInside).filter(place => !isCovered(place));
                return all.length < 40 ? null : all.filter(place => has(place, 1)).length / all.length;
            };
            const isStreet = (through, along) => (seen(through, along) ?? 1) > 0.6;
            const isEmpty = (through, along) => (seen(through, along) ?? 0) < 0.4;
            const times = (factor, [x, y]) => [factor * x, factor * y];
            if (Math.abs(first[0] * second[1] - first[1] * second[0]) < 1e-9) {
                const [right, up] = Math.hypot(...first) > Math.hypot(...second) ? first : second;
                return isStreet([0, 0], [right, up]) && [-1, -0.5, -0.25, 0.25, 0.5, 1].every(way => isEmpty(times(way, [-up, right]), [right, up]));
            }
            return [[first, second], [second, first]].every(([along, next]) =>
                [-2, -1, 1, 2].every(count => isStreet(times(count, next), along)) && [-1.5, -0.5, 0.5, 1.5].every(count => isEmpty(times(count, next), along)));
        },
        sideOfName: async (name, label, colour, from, to) => {
            const { names, wanted, onCanvas } = await namesOn(name, colour);
            const [[x1, y1], [x2, y2]] = [from, to].map(onCanvas);
            const sides = names.filter(one => one.text === label && one.colour === wanted).map(({ at: [x, y] }) => (x2 - x1) * (y - y1) - (y2 - y1) * (x - x1) < 0 ? 'left' : 'right');
            return sides.length === 1 ? sides[0] : undefined;
        },
        crossedOut: async (name, arrows) => {
            const { names, onCanvas, canvas } = await namesOn(name);
            const box = canvas.getBoundingClientRect();
            const ring = 11; // pixels from its middle to its edge
            const rings = kinds.ring(demoOf(name)).map(([, element]) => middleOf(element)).map(([x, y]) => [x - box.left, y - box.top]);
            const distance = ({ at, reach }, place) => Math.hypot(...[0, 1].map(k => Math.max(0, Math.abs(at[k] - place[k]) - reach[k])));
            const areNames = names.filter(({ text }) => text !== '' && !/^\u2212?[\d.,]+$/.test(text)); // the others are the numbers of the axes
            return areNames.filter((one, i) => rings.some(place => distance(one, place) < ring)
                || arrows.some(([from, to]) => shares(0, 1, 200).some(share => distance(one, onCanvas(along(from, to, share))) < 1))
                || areNames.some((other, j) => i !== j && [0, 1].every(k => Math.abs(one.at[k] - other.at[k]) < one.reach[k] + other.reach[k]))).map(({ text }) => text);
        },
        hasName: async (name, label, colour, from, to) => {
            const { names: all, wanted, onCanvas } = await namesOn(name, colour);
            const way = shares(0, 1, 40).map(share => onCanvas(along(from, to, share)));
            const near = 30; // pixels from its edge: a name has to give way to rings and to other names
            const isCovered = (one, i) => all.slice(i + 1).some(other => [0, 1].every(k => Math.abs(one.at[k] - other.at[k]) < one.reach[k] + other.reach[k]));
            return all.some((one, i) => one.text === label && one.colour === wanted && !isCovered(one, i)
                && way.some(place => Math.hypot(...[0, 1].map(k => Math.max(0, Math.abs(one.at[k] - place[k]) - one.reach[k]))) < near));
        },
        isGoalReached: async (name, place, colour) => {
            const { shows, scale } = await look(name, colour);
            const angles = Array.from({ length: 16 }, (_, i) => i / 8 * Math.PI);
            const filled = [5, 8, 10].flatMap(pixels =>
                angles.filter(angle => shows([place[0] + pixels / scale * Math.cos(angle), place[1] + pixels / scale * Math.sin(angle)], 0.4)));
            return filled.length >= 10; // much of it may lie below the points of arrows
        },
        // ---- Space ----

        /** Where to take hold of the picture, so that there is room for the way in the window. */
        gripOfSpace: async (name, way) => {
            const { space, canvas } = await spaceOf(name);
            space.scrollIntoView({ block: 'nearest' });
            const { left, top, width, height } = canvas.getBoundingClientRect();
            const from = [[left, width, way[0]], [top, height, way[1]]].map(([first, size, distance]) => first + size / 2 - distance / 2);
            return { from: mustBeFree(from, canvas, 'the picture'), scrolled: scrollY };
        },
        focusSpace: async name => (await spaceOf(name)).canvas.focus(),
        direction: async name => {
            const { id, module } = await spaceOf(name);
            return module.direction(id);
        },
        sizeOfSpace: async name => {
            const { clientWidth, clientHeight } = (await spaceOf(name)).canvas;
            return [clientWidth, clientHeight];
        },
        pixelsOf: async (name, places, isBeside) => {
            const { id, module } = await spaceOf(name);
            const all = module.whereIs(id, isBeside, places.flat());
            return places.map((_, i) => [all[2 * i], all[2 * i + 1]]);
        },
        coloursAt: async (name, pixels) => {
            const { id, canvas, module } = await spaceOf(name);
            const { width, height, data } = module.picture(id);
            const ratio = width / canvas.clientWidth;
            return pixels.map(([x, y]) => {
                const [column, row] = [Math.floor(x * ratio), height - 1 - Math.floor(y * ratio)];
                const first = 4 * (row * width + column);
                return column < 0 || column >= width || row < 0 || row >= height || data[first + 3] < 128 ? ''
                    : `#${[0, 1, 2].map(i => data[first + i].toString(16).padStart(2, '0')).join('')}`;
            });
        },
        middleOfColour: async (name, ...details) => middleOfColour(await spaceOf(name), ...details),
        /** Looks through a window pane with the corners -1 and 1 at dots with these colours, and says where on the pane they are seen. The picture is there only for that. */
        seenThroughPane: async (places, colours, size = 200) => {
            const module = await import(new URL('js/space.js', document.baseURI));
            const id = 'pane-of-the-test';
            const element = Object.assign(document.createElement('div'), { id });
            element.style.cssText = `position: fixed; inset: 0 auto auto 0; width: ${size}px; height: ${size}px`;
            document.querySelector('.space').append(element); // for its colours and the size of its canvas
            module.create(id, '', '', '', [0, 0, 0, 0, 0, 0, 1], [-1, -1, 1, 1], [0, 0, -1]);
            module.updateDots(id, false, 'dots', places.flat(), colours.flatMap(colour => [1, 3, 5].map(i => parseInt(colour.slice(i, i + 2), 16) / 255)));
            const seen = colours.map(colour => middleOfColour({ id, module, canvas: element.querySelector('canvas') }, colour, [size / 2, size / 2], size)?.map((value, i) => (i === 0 ? 1 : -1) * (value / (size / 2) - 1)));
            module.updateDots(id, false, 'dots', [], []);
            const left = module.picture(id).data.filter((value, i) => i % 4 === 3 && value > 0).length;
            module.dispose(id);
            element.remove();
            return { seen, left };
        },
        namesInSpace: async name => {
            const { space, id, module } = await spaceOf(name);
            module.picture(id); // draws what is new
            const style = getComputedStyle(space);
            const colours = ['first', 'second', 'result', 'chalk', 'chalk-soft'].map(colour => [style.getPropertyValue(`--${colour}`).trim().toLowerCase(), colour]);
            return (written.get(space.querySelector('.names')) ?? []).map(({ colour, ...one }) => ({ ...one, colour: new Map(colours).get(colour) }));
        },
        ringsInSpace: async name => {
            const { space, id, module } = await spaceOf(name);
            module.picture(id); // draws what is new
            return ringsOf(space);
        },
        courseOfRing: async (name, choice, selector) => {
            const { space } = await spaceOf(name);
            const part = demoOf(name).querySelector(selector);
            return watchCourse(() => ({ at: ringsOf(space)[0].at, colour: hex(getComputedStyle(part).backgroundColor) }), () => find(name, 'choice', choice).click());
        },
        boxOfSpace: async name => {
            const { left, top, width, height } = (await spaceOf(name)).space.getBoundingClientRect();
            return [left + scrollX, top + scrollY, width, height];
        },
        coloursOfPhotograph: async (name, photograph, pixels) => {
            const { space, canvas } = await spaceOf(name);
            const picture = await createImageBitmap(new Blob([Uint8Array.from(atob(photograph), letter => letter.charCodeAt(0))]));
            const pen = new OffscreenCanvas(picture.width, picture.height).getContext('2d');
            pen.drawImage(picture, 0, 0);
            const [whole, part] = [space, canvas].map(element => element.getBoundingClientRect());
            const ratio = picture.width / whole.width;
            return pixels.map(([x, y]) => {
                const [red, green, blue] = pen.getImageData(Math.floor((part.left - whole.left + x) * ratio), Math.floor((part.top - whole.top + y) * ratio), 1, 1).data;
                return `#${[red, green, blue].map(value => value.toString(16).padStart(2, '0')).join('')}`;
            });
        },
        pressFarAway: async (name, button) => {
            const { space } = await spaceOf(name);
            const isAbove = space.getBoundingClientRect().top + scrollY < document.documentElement.scrollHeight / 2;
            scrollTo({ top: isAbove ? document.documentElement.scrollHeight : 0, behavior: 'instant' });
            const { top, bottom } = space.getBoundingClientRect();
            if (isAbove ? bottom > -innerHeight : top < 2 * innerHeight) {
                stop(`${name}: the picture is not far enough away`);
            }
            const wait = milliseconds => new Promise(resolve => setTimeout(resolve, milliseconds));
            await wait(200); // the page notices that nobody sees it
            find(name, 'button', button).click();
            await wait(900);
            space.scrollIntoView({ block: 'start', behavior: 'instant' });
        },
        degreesOfGlide: async (name, button) => {
            const { id, module } = await spaceOf(name);
            const frame = () => new Promise(resolve => requestAnimationFrame(resolve));
            let [before, degrees, quiet] = [module.direction(id), 0, 0];
            find(name, 'button', button).click();
            while (quiet < 10) { // frames without a movement
                await frame();
                const now = module.direction(id);
                const step = Math.acos(Math.min(1, now.reduce((sum, value, i) => sum + value * before[i], 0))) * 180 / Math.PI;
                quiet = step < 0.001 ? quiet + 1 : 0;
                [before, degrees] = [now, degrees + step];
            }
            return degrees;
        },
        whichMovesFirst: async (name, button) => {
            const { space, canvas } = await spaceOf(name);
            const arrows = () => (written.get(space.querySelector('.names')) ?? []).filter(({ text }) => text.length === 1);
            const frame = () => new Promise(resolve => requestAnimationFrame(resolve));
            find(name, 'button', button).click();
            await frame();
            const before = arrows(); // first those of the left picture, then those of the right one
            const half = before.length / 2;
            const ways = before.slice(half).map(({ at }, i) => [at[0] - before[i].at[0], at[1] - before[i].at[1]]);
            if (ways.length === 0 || ways.some(way => Math.hypot(way[0] - ways[0][0], way[1] - ways[0][1]) > 25)) {
                return 'they do not begin in the same position';
            }
            for (const start = performance.now(); performance.now() - start < 3000; await frame()) {
                const moved = arrows().find(({ at }, i) => before[i] && Math.hypot(at[0] - before[i].at[0], at[1] - before[i].at[1]) > 25);
                if (moved) {
                    return moved.at[0] < canvas.clientWidth / 2 ? 'left' : 'right';
                }
            }
            return 'none';
        },
        namesInWidth: async (name, width) => {
            const { space, id, module } = await spaceOf(name);
            const frame = () => new Promise(resolve => requestAnimationFrame(resolve));
            space.style.height = `${space.getBoundingClientRect().height}px`; // or the page would jump
            space.style.width = `${width}px`;
            await frame();
            await frame();
            module.picture(id);
            const names = written.get(space.querySelector('.names'));
            space.style.width = space.style.height = '';
            await frame();
            await frame();
            return names;
        },
        brokenNumbersInWidth: async (name, width) => {
            const demo = demoOf(name);
            const frame = () => new Promise(resolve => requestAnimationFrame(resolve));
            demo.style.width = `${width}px`;
            await frame();
            const broken = [...demo.querySelectorAll('.number')].filter(number => {
                const text = document.createRange();
                text.selectNodeContents(number);
                return new Set([...text.getClientRects()].map(({ top }) => Math.round(top))).size > 1;
            }).map(({ textContent }) => textContent);
            demo.style.width = '';
            await frame();
            return broken;
        },
        pressOnItsWay: async (name, first, second, label, distance) => {
            const { space, id, module } = await spaceOf(name);
            module.picture(id); // draws what is new
            const texts = () => written.get(space.querySelector('.names'));
            const place = () => texts().find(({ text }) => text === label)?.at ?? stop(`${name}: the name "${label}" cannot be read`);
            const frame = () => new Promise(resolve => requestAnimationFrame(resolve));
            const [began, start] = [place(), performance.now()];
            find(name, 'button', first).click();
            while (Math.hypot(place()[0] - began[0], place()[1] - began[1]) < distance) {
                await frame();
                if (performance.now() - start > 3000) {
                    stop(`${name}: "${first}" does not move the name "${label}" by ${distance} pixels`);
                }
            }
            const was = place();
            find(name, 'button', second).click();
            const next = [];
            for (let i = 0, seen = texts(); i < 10 && next.length < 2; i++) {
                await frame();
                if (texts() !== seen) { // another picture
                    seen = texts();
                    next.push(place());
                }
            }
            return { began, was, next };
        },
        description: async name => clean((await spaceOf(name)).canvas.ariaLabel),
        rememberSpaces: () => {
            document.querySelectorAll('.space canvas:not(.names)').forEach(canvas => contexts.push(canvas.getContext('webgl2')));
            return contexts.length;
        },
        /** How many of them are still in use. */
        keptSpaces: () => contexts.filter(context => !context.isContextLost()).length,

        follow: (name, colour, ways) => {
            const seen = followed = [];
            const watch = async () => {
                if (seen !== followed || seen.length === ways.length) {
                    return; // something else is followed by now
                }
                const { has } = await look(name, colour);
                ways.forEach(([from, to], i) => {
                    if (!seen.includes(i) && shares(0.2, 0.8, 40).some(share => has(along(from, to, share), 1))) {
                        seen.push(i);
                    }
                });
                requestAnimationFrame(watch);
            };
            requestAnimationFrame(watch);
        },
        followed: () => followed,
    };
}
