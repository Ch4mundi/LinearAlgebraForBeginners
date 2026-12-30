// The stage for everything in space, with the sample on the self-check page: whether things are where they belong, seen from every side.
//
//   node tools/try/space-stage.mjs http://localhost:5495/LinearAlgebra
//
// What is to the right, up and forward has been worked out here by hand, and not with the numbers of the app. Otherwise nobody would notice if the
// whole picture were mirrored.

import { tryPage } from './try.mjs';

const NAMES_NEED = 24; // pixels around the picture
const REACH = 2; // the sample shows a ball with this radius

// How far one step to the right, one up and one forward lead in the picture: to the right and up.
const VIEWS = [
    { names: ['Slanted', 'Schräg'], from: [-3, 3, -4], right: [0.8, 0.3087], up: [0, 0.8575], forward: [-0.6, 0.4116] },
    { names: ['From the front', 'Von vorn'], from: [0, 0, -1], right: [1, 0], up: [0, 1], forward: [0, 0] },
    { names: ['From the left', 'Von links'], from: [-1, 0, 0], right: [0, 0], up: [0, 1], forward: [-1, 0] },
    { names: ['From above', 'Von oben'], from: [0, 1, 0], right: [1, 0], up: [0, 0], forward: [0, 1] },
];
const ARROWS = [['a', 'first', [2, 0, 0]], ['b', 'second', [0, 2, 0]], ['c', 'chalk', [0, 0, 2]]];
const DOTS = [['#ff8000', [-1.5, 0.5, 0]], ['#00cc33', [-1.2, 1, 0.5]], ['#b366ff', [-0.9, 1.5, 1]]];
const P = [1, 1.4, -0.5];
const CHALK = '#f6f8fd';

await tryPage('check', async page => {
    const { pick } = page;
    const demo = page.experiment('space-sample');
    const [width, height] = await demo.sizeOfSpace();
    const step = (Math.min(width, height) - 2 * NAMES_NEED) / (2 * REACH); // in pixels
    const seenFrom = ({ right, up, forward }) => ([x, y, z]) => [
        width / 2 + step * (x * right[0] + y * up[0] + z * forward[0]),
        height / 2 - step * (x * right[1] + y * up[1] + z * forward[1]),
    ];
    const distance = (one, other) => Math.hypot(one[0] - other[0], one[1] - other[1]);

    for (const view of [VIEWS[0], VIEWS[1], VIEWS[2], VIEWS[3], VIEWS[0]]) {
        const name = pick(...view.names);
        await demo.press(name);
        await demo.expectDirection(`after "${name}"`, view.from);
        const place = seenFrom(view);

        for (const [colour, where] of DOTS) {
            const [wanted, seen] = [place(where), await demo.middleOfColour(colour, place(where))];
            await page.expect(`${name}: the dot ${colour} is at most 2 pixels away from ${wanted.map(Math.round)}, it is at ${seen?.map(Math.round)}`, seen !== null && distance(seen, wanted) <= 2, true);
        }

        // An arrow ends exactly at its place, unless it leads towards the viewer or away from them.
        const zero = place([0, 0, 0]);
        for (const [label, , to] of ARROWS) {
            const [tip, length] = [place(to), distance(place(to), zero)];
            if (length > 20) {
                const along = pixels => tip.map((value, i) => value + pixels * (value - zero[i]) / length);
                const [before, beyond] = await demo.coloursAt([along(-4), along(2)]);
                await page.expect(`${name}: the arrow ${label} is there just before its end`, before !== '', true);
                await page.expect(`${name}: the arrow ${label} ends there`, beyond, '');
            }
        }

        // Every name is there, beside what it belongs to, and nothing lies on it.
        const names = await demo.namesInSpace();
        await page.expect(`${name}: the names`, names.map(({ text, colour }) => `${text} ${colour}`).sort().join(', '), 'P result, a first, b second, c chalk');
        const gap = ({ at, reach }, spot) => Math.hypot(...[0, 1].map(i => Math.max(0, Math.abs(at[i] - spot[i]) - reach[i])));
        const spots = [...ARROWS.map(([label, , to]) => [label, place(to)]), ['P', place(P)]];
        for (const [i, one] of names.entries()) {
            await page.expect(`${name}: ${one.text} stands beside its place`, gap(one, spots.find(([label]) => label === one.text)[1]) < 32, true);
            await page.expect(`${name}: what the name ${one.text} covers`, spots.filter(([, spot]) => gap(one, spot) < 4).map(([label]) => label).join(), '');
            await page.expect(`${name}: the names on ${one.text}`, names.filter((other, j) => j !== i && [0, 1].every(k => Math.abs(one.at[k] - other.at[k]) < one.reach[k] + other.reach[k])).map(({ text }) => text).join(), '');
            await page.expect(`${name}: ${one.text} is not cut off`, [0, 1].every(k => one.at[k] - one.reach[k] >= 0 && one.at[k] + one.reach[k] <= [width, height][k]), true);
        }
    }

    // The F on the front of the cube at rest: its stem on the left, its bars to the right of it, the longer one on top. Not as in a mirror.
    for (const view of [VIEWS[0], VIEWS[1]]) {
        await demo.press(pick(...view.names));
        await demo.expectDirection('before reading the F', view.from);
        const onFront = ([right, up]) => seenFrom(view)([0.8 * (right - 0.5), 0.8 * (up - 0.5), -0.4]);
        const letter = await demo.coloursAt([[0.3, 0.2], [0.3, 0.5], [0.6, 0.82], [0.75, 0.82], [0.6, 0.48]].map(onFront));
        const beside = await demo.coloursAt([[0.7, 0.2], [0.8, 0.5], [0.6, 0.65], [0.1, 0.82], [0.1, 0.48]].map(onFront));
        await page.expect(`${pick(...view.names)}: the F, where its lines are`, letter, letter.map(() => CHALK));
        await page.expect(`${pick(...view.names)}: the F, where no lines are`, beside.map(colour => colour !== '' && colour !== CHALK), beside.map(() => true));
    }

    // What is in front hides what is behind it: the yellow and the red arrow begin in the middle of the cube, and from the front its side lies before them.
    const onSide = seenFrom(VIEWS[1]);
    const [overYellow, overRed, overNothing] = await demo.coloursAt([[0.3, 0, -0.4], [0, 0.37, -0.4], [0.3, -0.25, -0.4]].map(onSide));
    await page.expect('the side of the cube before the arrows in it', [overYellow, overRed], [overNothing, overNothing]);
    await page.expect('the arrows outside of the cube', (await demo.coloursAt([[1, 0, 0], [0, 1, 0]].map(onSide))).map(colour => colour !== '' && colour !== overNothing), [true, true]);

    // The side that one looks at straight on is equally bright from everywhere, because the lamp comes along.
    const sides = [];
    for (const [view, spot] of [[VIEWS[1], [0.3, -0.25, -0.4]], [VIEWS[2], [-0.4, -0.25, 0.3]], [VIEWS[3], [0.25, 0.4, -0.3]]]) {
        await demo.press(pick(...view.names));
        await demo.expectDirection('before looking at one side', view.from);
        sides.push(...await demo.coloursAt([seenFrom(view)(spot)]));
    }
    await page.expect('the sides of the cube, each seen straight on', sides, sides.map(() => overNothing));

    // The sheet lies below everything from -1 to 1. It is too pale to be read here, but its edges are not. A line may be a pixel beside its place.
    const isSomethingAt = async spot => (await demo.coloursAt([-1, 0, 1].flatMap(x => [-1, 0, 1].map(y => [spot[0] + x, spot[1] + y])))).some(colour => colour !== '');
    const fromAbove = seenFrom(VIEWS[3]);
    for (const edge of [[1, -1, 0.7], [-1, -1, -0.7], [0.7, -1, 1], [0.7, -1, -1]]) {
        await page.expect(`the edge of the sheet at ${edge}`, await isSomethingAt(fromAbove(edge)), true);
    }

    // From the front: the sign for the right angle lies to the left of the dashed line and above the sheet, and not on another side of its corner.
    await demo.press(pick(...VIEWS[1].names));
    await demo.expectDirection('before looking at the right angle', VIEWS[1].from);
    const corner = onSide([1, -1, -0.5]);
    await page.expect('the sign for the right angle', [await isSomethingAt([corner[0] - 14, corner[1] - 14]), await isSomethingAt([corner[0] + 14, corner[1] - 14])], [true, false]);
    const [top, bottom] = [onSide([1, 1.1, -0.5]), onSide([1, 0.3, -0.5])].map(([, y]) => Math.round(y));
    const alongIt = await demo.coloursAt(Array.from({ length: bottom - top }, (_, i) => [corner[0], top + i]));
    const changes = alongIt.filter((colour, i) => i > 0 && (colour === '') !== (alongIt[i - 1] === '')).length;
    await page.expect(`the line below P has gaps: ${changes} times from line to gap or back`, changes >= 4, true);

    // The view glides the shorter way round.
    await demo.press(pick(...VIEWS[0].names));
    await demo.expectDirection('before the glide', VIEWS[0].from);
    const degrees = await demo.degreesOfGlide(pick(...VIEWS[2].names));
    await page.expect(`from slanted to the left is not far, and the picture turned by ${Math.round(degrees)} degrees`, degrees > 40 && degrees < 90, true);

    // Dragging a quarter of the way round: what is in front goes with the hand, so its left side appears.
    await demo.press(pick('From the front', 'Von vorn'));
    await demo.expectDirection('before dragging', [0, 0, -1]);
    await demo.turn([height / 4, 0]);
    await demo.expectDirection('after dragging it to the right', [-1, 0, 0]);
    await demo.turn([-height / 4, 0]);
    await demo.expectDirection('after dragging it back', [0, 0, -1]);
    if (page.isPhone) {
        await demo.turn([30, 0]);
        await demo.press(pick('From the front', 'Von vorn'));
    } else {
        await demo.turn([0, height / 4]);
        await demo.expectDirection('after dragging it down', [0, 1, 0]);
    }

    // The arrow keys do the same, ten degrees at a time. Straight above, they stop.
    await demo.press(pick('From the front', 'Von vorn'));
    await demo.expectDirection('before the keys', [0, 0, -1]);
    await demo.keysInSpace('ArrowRight', 9);
    await demo.expectDirection('after nine times "right"', [-1, 0, 0]);
    await demo.keysInSpace('ArrowLeft', 9);
    await demo.keysInSpace('ArrowDown', 3);
    await demo.expectDirection('after three times "down"', [0, 1, -Math.sqrt(3)]);
    await demo.keysInSpace('ArrowDown', 9);
    await demo.expectDirection('after many times "down"', [0, 1, 0]);
    await demo.keysInSpace('ArrowUp', 9);
    await demo.expectDirection('after nine times "up"', [0, 0, -1]);

    // Whoever takes hold of the picture while it glides has it at once, and it does not go on afterwards.
    await demo.press(pick('From above', 'Von oben'));
    await page.pause(150);
    await demo.keysInSpace('ArrowRight');
    const held = await demo.direction();
    await page.pause(700);
    await page.expect('the picture after a key in the middle of its way', await demo.direction(), held);

    // Through a window pane, what is twice as far away is seen half as far from the middle.
    const { seen, left } = await page.ask('seenThroughPane', [[1, 1, 2], [1, -1, 4], [-1.6, 0.8, 2]], ['#ff8000', '#00cc33', '#b366ff']);
    await page.expect('dots seen through a window pane', seen, [[0.5, 0.5], [0.25, -0.25], [-0.8, 0.4]]);
    await page.expect('pixels that are left when there is no dot any more', left, 0);

    // Everything is given back when the visitor leaves.
    await page.expect('there are pictures in space to give back', await page.ask('rememberSpaces') > 0, true);
    await page.leave();
    await page.expect('pictures in space that are still in use on the start page', () => page.ask('keptSpaces'), 0);

    // Without WebGL there are words, and nothing that could be pressed in vain.
    await page.openWithoutWebGl();
    await page.expect('the words instead of a picture', await demo.text('.space'), pick(
        'Your browser cannot show 3D pictures here. Try another browser, or switch on hardware acceleration in its settings.',
        'Dein Browser kann hier keine 3D-Bilder zeigen. Probiere einen anderen Browser oder schalte in den Einstellungen die Hardwarebeschleunigung ein.'));
    await page.expect('the sentence without WebGL', demo.sentence(), pick(
        'This experiment needs 3D pictures, so its controls are switched off. The text explains the same without it.',
        'Dieses Experiment braucht 3D-Bilder, darum sind seine Regler und Knöpfe abgeschaltet. Der Text erklärt dasselbe auch ohne es.'));
    await page.expect('the view buttons without WebGL are switched off', await page.ask('areOff', 'space-sample'), true);
    await page.expect('the other experiment still works', await page.ask('areOff', 'two-arrows'), false);
});
