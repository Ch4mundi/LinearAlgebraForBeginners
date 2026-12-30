// Chapter 10, "Into space": a cube on a window pane, and a cube of all colours. The first experiment, "Tip the cube over", has a test of its own: quarter-turns.mjs.
//
//   node tools/try/space.mjs http://localhost:5495/LinearAlgebra
//
// Where everything lies has been worked out here once more, and not with the numbers of the app.

import { tryPage } from './try.mjs';

const VIEWS = {
    slanted: { names: ['Slanted', 'Schräg'], from: [-3, 3, -4], right: [0.8, 0.3087], up: [0, 0.8575], forward: [-0.6, 0.4116] },
    front: { names: ['From the front', 'Von vorn'], from: [0, 0, -1], right: [1, 0], up: [0, 1], forward: [0, 0] },
    left: { names: ['From the left', 'Von links'], from: [-1, 0, 0], right: [0, 0], up: [0, 1], forward: [-1, 0] },
    above: { names: ['From above', 'Von oben'], from: [0, 1, 0], right: [1, 0], up: [0, 0], forward: [0, 1] },
};
const STEPS = [0, 0.25, 0.5, 0.75, 1]; // of the dots in the cube of colours

// The small picture of chapter 7, and what its letters mean.
const HOUSE = ['ssssssssssss', 'sssssssssmms', 'ssssrssssmms', 'sssrrrssssss', 'ssrrrrrsssts', 'srrrrrrrsttt', 'swwwwwwwsttt', 'swddwddwsttt', 'swddwddwssrs', 'swwwwddwssrs', 'gggggggggggg', 'gggggggggggg'];
const COLOURS = { s: '#b9a9e4', m: '#fdf9ee', r: '#94613f', w: '#ecdccb', d: '#7a55a8', t: '#3f9464', g: '#86bf74' };

const toHex = colour => `#${colour.map(value => Math.round(255 * value).toString(16).padStart(2, '0')).join('')}`;
const fromHex = text => [1, 3, 5].map(i => parseInt(text.slice(i, i + 2), 16) / 255);
const house = become => HOUSE.map(row => [...row].map(letter => become(fromHex(COLOURS[letter]))));
const besideTheMiddle = ([x, y]) => [x + 2.5, y + 2.5]; // of a dot: from above, the green axis is a point on the one below it
const isClose = (one, other, reach = 2) => one.every((value, i) => Math.abs(value - other[i]) <= reach);
const areAlike = (one, other) => one !== '' && fromHex(one).every((value, i) => Math.abs(value - fromHex(other)[i]) < 0.02); // the colours of the page are rounded once more
const distance = (one, other) => Math.hypot(...one.map((value, i) => value - other[i]));

await tryPage('space', async page => {
    const { pick } = page;

    // ---- Draw it on the window pane ----

    const pane = page.experiment('window');
    const [leaveOut, divide] = [pick('leave it out', 'weglassen'), pick('divide by it', 'durch sie teilen')];
    const [howFar, aside] = [pick('How far away?', 'Wie weit weg?'), pick('How far to the side?', 'Wie weit zur Seite?')];
    const place = (...numbers) => `(${numbers.map(number => pick(`${number}`, `${number}`.replace('.', ','))).join(pick(', ', ' | '))})`;
    /** The near and the far corner with a dot, the far one below the near one. */
    const expectDots = async (when, near, far) => {
        await page.expect(`${when}: both dots`, async () => (await pane.dots()).map(({ place, colour }) => [...place, colour]), [[...far, 'chalk-soft'], [...near, 'chalk']]);
        await page.expect(`${when}: the near dot on the screen`, await pane.hasBeside('chalk', near, [3, -3]), true); // beyond the corner, where the wire does not go
    };
    const square = (middle, half) => [[1, 1], [-1, 1], [-1, -1], [1, -1]].map(([right, up]) => [middle + right * half, up * half]);
    /** The four edges that lead away, with the cube as close as possible: from a half to a quarter of the numbers of each corner. */
    const expectEdgesBetween = async side => {
        for (const [x, y] of [[side + 1, 1], [side - 1, 1], [side - 1, -1], [side + 1, -1]]) {
            await pane.expectLine('chalk-soft', [x / 2, y / 2], [x / 4, y / 4]);
        }
    };

    // The third number is left out: near and far are equally large, and the floor is a line.
    await page.expect('at first the third number is left out', await pane.isChosen(leaveOut), true);
    await page.expect('the first sentence', pane.sentence(), pick(
        'The near corner (1, 1, 2) and the far one, (1, 1, 4), both land at (1, 1). The slider for the distance changes nothing in the picture: its number is the one that is left out.',
        'Die nahe Ecke (1 | 1 | 2) und die ferne, (1 | 1 | 4), landen beide bei (1 | 1). Der Regler für die Entfernung ändert nichts am Bild: Genau seine Zahl wird weggelassen.'));
    await expectDots('left out', [1, 1], [1, 1]);
    await pane.expectShape('chalk', square(0, 1));
    await pane.expectLine('chalk-soft', [-1.5, -1], [-1.05, -1]);
    const isBare = async () => (await Promise.all([[0.6, -0.4], [-0.6, -0.4], [0.3, -0.7], [1.3, -0.5]].map(spot => pane.has('chalk-soft', spot, 6)))).every(isThere => !isThere);
    await page.expect('nothing else of the floor can be seen', await isBare(), true);

    await pane.rememberDrawing();
    await pane.slide(howFar, 10);
    await page.expect('the slider for the distance', pane.slider(howFar), '10');
    const changed = await pane.changedPixels();
    await page.expect(`the picture stays the same, ${changed} pixels have changed`, changed < 100, true);
    await page.expect('but the third numbers have changed', async () => (await pane.sentence()).includes(`${place(1, 1, 9)}`) && (await pane.sentence()).includes(`${place(1, 1, 11)}`), true);
    await pane.slide(aside, 0.5);
    await expectDots('left out, to the side', [1.5, 1], [1.5, 1]);
    await pane.expectShape('chalk', square(0.5, 1));
    await pane.slide(aside, 0);
    await pane.slide(howFar, 3);

    // Dividing by it. The picture goes there by itself, and every picture on the way is one that an eye farther away would see.
    const course = await pane.courseOfDot('chalk', divide);
    const sizes = course.map(([x, y]) => (Math.abs(x - y) < 0.01 ? x : NaN));
    await page.expect('the near dot begins where it was, and ends at a half', [course[0], course.at(-1)], [[1, 1], [0.5, 0.5]]);
    await page.expect(`it goes there without a jump: ${sizes.map(size => size.toFixed(2)).join(' ')}`, sizes.length > 8 && sizes.slice(1).every((size, i) => size <= sizes[i] + 0.001 && sizes[i] - size < 0.15), true);
    await page.expect('the sentence', pane.sentence(), pick(
        'The near corner with a dot is (1, 1, 2). Divided by 2, it lands at (0.5, 0.5). The far one is (1, 1, 4). Divided by 4, it lands at (0.25, 0.25).',
        'Die nahe Ecke mit Punkt ist (1 | 1 | 2). Durch 2 geteilt landet sie bei (0,5 | 0,5). Die ferne ist (1 | 1 | 4). Durch 4 geteilt landet sie bei (0,25 | 0,25).'));
    await expectDots('divided', [0.5, 0.5], [0.25, 0.25]);
    await pane.expectShape('chalk', square(0, 0.5));
    await pane.expectShape('chalk-soft', square(0, 0.25));
    await expectEdgesBetween(0);

    // Lines on the floor that never meet all run towards the middle of the picture, and the far edge of a tile is shorter than its near edge.
    for (const x of [-3, -2, 2, 3]) {
        await pane.expectLine('chalk-soft', [x / 2, -1 / 2], [x / 6, -1 / 6]);
    }
    for (const z of [1, 2, 3, 4]) {
        await pane.expectLine('chalk-soft', [-1.4, -1 / z], [-0.55, -1 / z]);
    }
    await page.expect('between the lines the floor is empty', (await Promise.all([[0.33, -0.7], [-0.33, -0.7], [0.6, -0.41]].map(spot => pane.has('chalk-soft', spot, 3)))).some(isThere => isThere), false);

    // Every distance, straight ahead and to the side, with the calculation of a visitor.
    for (const distance of [4, 5, 7, 8, 10, 6]) {
        await pane.slide(howFar, distance);
        await expectDots(`at ${distance}`, [1 / (distance - 1), 1 / (distance - 1)], [1 / (distance + 1), 1 / (distance + 1)]);
    }
    await pane.slide(aside, -0.5);
    await expectDots('at 6, to the left', [0.5 / 5, 1 / 5], [0.5 / 7, 1 / 7]);
    await page.expect('a rounded number is called so', async () => (await pane.sentence()).endsWith(pick(`Divided by 7, it lands at about ${place(0.07, 0.14)}.`, `Durch 7 geteilt landet sie etwa bei ${place(0.07, 0.14)}.`)), true);
    await pane.slide(aside, 0.5);
    await expectDots('at 6, to the right', [1.5 / 5, 1 / 5], [1.5 / 7, 1 / 7]);

    // The camera of three.js knows nothing about our rule. Both have to agree about all eight corners, to a pixel of our picture.
    await pane.slide(howFar, 3);
    await expectEdgesBetween(0.5);
    const [[first], [second]] = [[await pane.dots()], [await pane.dots()]];
    await page.expect('the dots stay where they are', first, second);
    const corners = [2, 4].flatMap(z => [[1.5, 1, z], [-0.5, 1, z], [-0.5, -1, z], [1.5, -1, z]]);
    const { seen } = await page.ask('seenThroughPane', corners, ['#ff8000', '#00cc33', '#b366ff', '#ffff00', '#0000ff', '#ff0000', '#00ffff', '#ffffff'], 400);
    const perStep = 1 / (await pane.pixelsPerStep());
    for (const [i, corner] of corners.entries()) {
        const own = [corner[0] / corner[2], corner[1] / corner[2]];
        await page.expect(`the camera sees the corner ${corner} at ${seen[i]?.map(value => value.toFixed(3)) ?? 'no place at all'}, and we draw it at ${own}`, Boolean(seen[i]) && distance(seen[i], own) <= perStep, true);
        await page.expect(`there is something of the cube at the corner ${corner}`, Boolean(seen[i]) && await pane.has(i < 4 ? 'chalk' : 'chalk-soft', seen[i], 1), true);
    }

    // Whatever is pressed in the middle of a movement: nothing jumps, and nothing goes on afterwards.
    await pane.slide(aside, 0);
    await pane.choose(leaveOut);
    await page.pause(350);
    const back = await pane.courseOfDot('chalk', divide);
    await page.expect(`back again in the middle of the way: from ${back[0][0].toFixed(2)} by ${back.slice(1, 3).map(([x]) => x.toFixed(2)).join(', ')}`,
        back[0][0] > 0.51 && back[0][0] < 0.99 && back.slice(1).every(([x], i) => Math.abs(x - back[i][0]) < 0.12 && x < back[0][0] + 0.05), true); // the page needs a frame or two to hear of it
    await expectDots('back again', [0.5, 0.5], [0.25, 0.25]);
    await pane.choose(leaveOut);
    await page.pause(200);
    await pane.slide(howFar, 5);
    await expectDots('a slider in the middle of the way ends it', [1, 1], [1, 1]);
    await page.expect('nothing goes on after that', await pane.isAtRest(), true);

    // Only with the keyboard, and then for visitors who prefer less motion.
    await page.ask('focus', 'window', 'choice', leaveOut);
    await page.key('ArrowRight');
    await page.expect('the choice with an arrow key', () => pane.isChosen(divide), true);
    await expectDots('with the keys', [0.25, 0.25], [1 / 6, 1 / 6]);
    await page.key('Tab');
    await page.expect('the next control with the Tab key', await page.ask('focused'), howFar);
    await page.key('ArrowLeft');
    await expectDots('one step closer', [1 / 3, 1 / 3], [1 / 5, 1 / 5]);
    await page.preferLessMotion();
    await page.expect('without a movement', (await pane.courseOfDot('chalk', leaveOut)).map(([x]) => x), [1 / 3, 1]);
    await page.preferLessMotion(false);

    // ---- Every colour has its place ----

    const cube = page.experiment('colour-cube');
    const [howRed, howGreen, howBlue] = [pick('How much red?', 'Wie viel Rot?'), pick('How much green?', 'Wie viel Grün?'), pick('How much blue?', 'Wie viel Blau?')];
    const moves = {
        nothing: { name: pick('nothing', 'nichts'), take: colour => colour },
        exchanged: { name: pick('red and blue change places', 'Rot und Blau tauschen'), take: ([red, green, blue]) => [blue, green, red] },
        halved: { name: pick('every number is halved', 'jede Zahl wird halbiert'), take: colour => colour.map(value => value / 2) },
        grey: { name: pick('everything becomes grey', 'alles wird grau'), take: ([red, green, blue]) => Array(3).fill((red + green + blue) / 3) },
    };
    // The app is only asked where black is on the canvas, and how long a step is.
    const look = async view => {
        const [black, ...ends] = await cube.pixelsOf([[0, 0, 0], [1, 0, 0], [0, 1, 0], [0, 0, 1]]);
        const step = Math.max(...ends.map(end => distance(end, black))) / Math.max(...[view.right, view.up, view.forward].map(way => Math.hypot(...way)));
        return ([red, green, blue]) => [0, 1].map(i => black[i] + (i === 0 ? 1 : -1) * step * (red * view.right[i] + green * view.up[i] + blue * view.forward[i]));
    };
    const lookFrom = async view => {
        await cube.press(pick(...view.names));
        await cube.expectDirection(`after "${pick(...view.names)}"`, view.from);
        return look(view);
    };
    /** Every dot that can be seen from this side, in its own colour. "layer" makes a colour of two numbers: that of the dot which lies in front. */
    const expectSide = async (when, view, layer, size = 1) => {
        const where = await lookFrom(view);
        const all = STEPS.flatMap(one => STEPS.map(other => layer(size * one, size * other)));
        const seen = await cube.coloursAt(all.map(where).map(besideTheMiddle));
        const wrong = all.filter((colour, i) => !areAlike(seen[i], toHex(colour))).map(colour => `${toHex(colour)} at ${colour}`);
        await page.expect(`${when}, "${pick(...view.names)}": the dots that are missing or have another colour`, wrong, []);
        return where;
    };
    const expectMove = async (when, { take }, mixed, view) => {
        const where = await look(view);
        const rings = async () => (await cube.ringsInSpace()).map(({ at, colour }) => `${colour} ${isClose(at, where(take(mixed))) ? 'at its place' : `at ${at.map(Math.round)}`}`);
        await page.expect(`${when}: the ring`, rings, ['chalk at its place']);
        await page.expect(`${when}: the field before`, () => cube.squareOf('.mixed.before'), toHex(mixed));
        await page.expect(`${when}: the field after`, () => cube.squareOf('.mixed.after'), toHex(take(mixed)));
        const alike = async (picture, become) => {
            const [is, wanted] = [await cube.squares(picture), house(become)];
            return is.length === 12 && is.every((row, i) => row.length === 12 && row.every((colour, j) => areAlike(colour, toHex(wanted[i][j]))));
        };
        await page.expect(`${when}: the small picture before`, () => alike('.before', colour => colour), true);
        await page.expect(`${when}: the small picture after`, () => alike('.after', take), true);
    };

    // At rest: orange, half as much green as red. The dots in front are those without blue, without red, and with all green.
    await expectMove('at rest', moves.nothing, [1, 0.5, 0], VIEWS.slanted);
    await page.expect('the first sentence', cube.sentence(), pick('Your colour is at (1, 0.5, 0).', 'Deine Farbe liegt bei (1 | 0,5 | 0).'));
    await page.expect('the names', (await cube.namesInSpace()).map(({ text }) => text).sort().join(), pick('blue,green,red', 'Blau,Grün,Rot'));
    await expectSide('at rest', VIEWS.front, (red, green) => [red, green, 0]);
    await expectSide('at rest', VIEWS.left, (green, blue) => [0, green, blue]);
    await expectSide('at rest', VIEWS.above, (red, blue) => [red, 1, blue]);
    // Each name stands beyond the end of its own axis.
    let where = await lookFrom(VIEWS.slanted);
    for (const [name, end] of [[pick('red', 'Rot'), [1.15, 0, 0]], [pick('green', 'Grün'), [0, 1.15, 0]], [pick('blue', 'Blau'), [0, 0, 1.15]]]) {
        const { at, reach } = (await cube.namesInSpace()).find(({ text }) => text === name);
        const far = Math.hypot(...[0, 1].map(i => Math.max(0, Math.abs(at[i] - where(end)[i]) - reach[i])));
        await page.expect(`the name "${name}" is ${Math.round(far)} pixels away from its axis`, far < 45, true);
    }

    // Each slider moves the ring along its own axis, and a word says what everybody can see.
    await cube.slide(howGreen, 1);
    await page.expect('the picture on the screen is the newest one', await cube.isUpToDate(), true);
    await expectMove('more green', moves.nothing, [1, 1, 0], VIEWS.slanted);
    await page.expect('red and green are yellow', cube.sentence(), pick('Your colour is at (1, 1, 0). That is yellow.', 'Deine Farbe liegt bei (1 | 1 | 0). Das ist Gelb.'));
    await cube.slide(howBlue, 0.85);
    await expectMove('more blue', moves.nothing, [1, 1, 0.85], VIEWS.slanted);
    await page.expect('almost white', cube.sentence(), pick('Your colour is at (1, 1, 0.85). That is almost white.', 'Deine Farbe liegt bei (1 | 1 | 0,85). Das ist fast Weiß.'));
    await cube.slide(howRed, 0.2);
    await expectMove('less red', moves.nothing, [0.2, 1, 0.85], VIEWS.slanted);
    await page.expect('what stands beside the sliders', await Promise.all([howRed, howGreen, howBlue].map(slider => cube.slider(slider))), pick(['0.20', '1.00', '0.85'], ['0,20', '1,00', '0,85']));

    // Red and blue change places, everywhere at once. The way there leads through colours with as much red as blue.
    const mixed = [0.2, 1, 0.85];
    const course2 = await cube.courseOfRing(moves.exchanged.name, '.mixed.after');
    where = await look(VIEWS.slanted);
    await page.expect('the ring begins where it was, and ends at its new place', isClose(course2[0].at, where(mixed)) && isClose(course2.at(-1).at, where([0.85, 1, 0.2])), true);
    await page.expect('the field beside it begins and ends with it', [course2[0].colour, course2.at(-1).colour], [toHex(mixed), toHex([0.85, 1, 0.2])]);
    const greatest = Math.max(...course2.slice(1).map(({ at }, i) => distance(at, course2[i].at)));
    await page.expect(`the ring moves in ${course2.length} pictures by at most ${greatest.toFixed(1)} pixels`, course2.length > 8 && greatest < distance(where(mixed), where([0.85, 1, 0.2])) / 4, true);
    const reds = course2.map(({ colour }) => fromHex(colour)[0]);
    await page.expect(`the field beside it changes with it, and not only at the end: ${reds.map(red => red.toFixed(2)).join(' ')}`, reds.slice(1).every((red, i) => red >= reds[i] && red - reds[i] < 0.65 / 4), true);
    await expectMove('exchanged', moves.exchanged, mixed, VIEWS.slanted);
    await page.expect('the sentence', cube.sentence(), pick(
        '(0.2, 1, 0.85) becomes (0.85, 1, 0.2). The cube looks as before, but only colours with as much red as blue are still in their place.',
        'Aus (0,2 | 1 | 0,85) wird (0,85 | 1 | 0,2). Der Würfel sieht aus wie vorher, aber nur Farben mit gleich viel Rot und Blau sind noch an ihrem Platz.'));
    await expectSide('exchanged', VIEWS.front, (red, green) => [red, green, 0]);

    // Half of every number: everything fits into one corner, and the rest is empty.
    await cube.choose(moves.halved.name);
    await page.pause(1_600); // longer than the movement
    await page.expect('the picture on the screen with half of everything', await cube.isUpToDate(), true);
    await expectMove('halved', moves.halved, mixed, VIEWS.front);
    await page.expect('half of 0.85', async () => (await cube.sentence()).startsWith(pick('(0.2, 1, 0.85) becomes (0.1, 0.5, 0.425).', 'Aus (0,2 | 1 | 0,85) wird (0,1 | 0,5 | 0,425).')), true);
    where = await expectSide('halved', VIEWS.front, (red, green) => [red, green, 0], 0.5);
    await page.expect('where the bright colours were', await cube.coloursAt([[1, 1, 0], [0.75, 0.75, 0], [1, 0.5, 0], [0.5, 1, 0]].map(where)), ['', '', '', '']);
    // From this side, the ring crosses other dots, and on the screen it lies in front of them.
    await lookFrom(VIEWS.slanted);
    const [{ at: middle }] = await cube.ringsInSpace();
    const circle = radius => Array.from({ length: 90 }, (_, i) => [middle[0] + radius * Math.cos(i * Math.PI / 45), middle[1] + radius * Math.sin(i * Math.PI / 45)]);
    const overDots = async places => {
        const below = await cube.coloursAt(places);
        return places.filter((_, i) => below[i] !== '');
    };
    const crossed = await overDots(circle(12));
    const isChalk = colour => fromHex(colour).every((value, i) => Math.abs(value - fromHex('#f6f8fd')[i]) < 0.15);
    await page.expect(`the ring crosses other dots at ${crossed.length} of 90 places`, crossed.length > 5, true);
    await page.expect('where it is hidden by them', (await cube.coloursOnScreen(crossed)).filter(colour => !isChalk(colour)), []);
    // Its dark edge keeps a white ring apart from white dots. Pixels at the border of two colours are mixed, so not every place has to be right.
    const edge = await overDots(circle(14));
    const [board, ...onEdge] = await cube.coloursOnScreen([[3, 3], ...edge]);
    const dark = onEdge.filter(colour => fromHex(colour).every((value, i) => Math.abs(value - fromHex(board)[i]) < 0.15)).length;
    await page.expect(`the ring has a dark edge at ${dark} of ${edge.length} places over other dots`, edge.length > 5 && dark > 0.7 * edge.length, true);
    await lookFrom(VIEWS.front);

    // Grey: all dots lie on one line, seen from the front and from above. What lies beside it is empty.
    await cube.choose(moves.grey.name);
    await expectMove('grey', moves.grey, mixed, VIEWS.front);
    await page.expect('the sentence', cube.sentence(), pick(
        '(0.2, 1, 0.85) becomes about (0.68, 0.68, 0.68). All colours now lie on one line, from black to white. You cannot tell from a grey which colour it was.',
        'Aus (0,2 | 1 | 0,85) wird ungefähr (0,68 | 0,68 | 0,68). Alle Farben liegen jetzt auf einer Linie von Schwarz nach Weiß. Einem Grau siehst du nicht an, welche Farbe es war.'));
    for (const view of [VIEWS.front, VIEWS.above]) {
        where = await lookFrom(view);
        const greys = Array.from({ length: 13 }, (_, i) => Array(3).fill(i / 12));
        const seen = await cube.coloursAt(greys.map(where).map(besideTheMiddle));
        await page.expect(`"${pick(...view.names)}": the greys that are missing`, greys.filter((grey, i) => !areAlike(seen[i], toHex(grey))).map(toHex), []);
        const beside = STEPS.slice(1).flatMap(one => STEPS.slice(1).filter(other => other !== one).map(other => view === VIEWS.front ? [one, other, 0] : [one, 0, other]));
        await page.expect(`"${pick(...view.names)}": what lies beside the line`, (await cube.coloursAt(beside.map(where))).filter(colour => colour !== ''), []);
    }
    await page.expect('what a screen reader says about it', cube.description(), pick(
        '125 coloured dots in a cube: red counts to the right, green up and blue forward. They all lie on the line from black to white. A ring marks your colour at (0.68, 0.68, 0.68).',
        '125 farbige Punkte in einem Würfel: Rot zählt nach rechts, Grün nach oben und Blau nach vorn. Sie liegen alle auf der Linie von Schwarz nach Weiß. Ein Ring markiert deine Farbe bei (0,68 | 0,68 | 0,68).'));

    // Another colour while everything is grey, and the example of the text. Then a slider in the middle of a movement: it ends at once.
    await cube.slide(howRed, 1);
    await cube.slide(howGreen, 0.5);
    await cube.slide(howBlue, 0);
    await lookFrom(VIEWS.slanted);
    await expectMove('grey, another colour', moves.grey, [1, 0.5, 0], VIEWS.slanted);
    await page.expect('orange becomes a grey', async () => (await cube.sentence()).startsWith(pick('(1, 0.5, 0) becomes (0.5, 0.5, 0.5).', 'Aus (1 | 0,5 | 0) wird (0,5 | 0,5 | 0,5).')), true);
    await cube.choose(moves.exchanged.name);
    await page.pause(300);
    await cube.slide(howBlue, 0.25);
    await expectMove('a slider in the middle of the way', moves.exchanged, [1, 0.5, 0.25], VIEWS.slanted);
    await page.expect('nothing goes on after that', await cube.isAtRest(), true);
    // From exchanged towards nothing, and after a small part of the way towards grey. Whoever begins at the end of the first way instead makes a great jump.
    await cube.choose(moves.nothing.name);
    await page.pause(200);
    const onward = await cube.courseOfRing(moves.grey.name, '.mixed.after');
    where = await look(VIEWS.slanted);
    const jumps = onward.slice(1).map(({ at }, i) => distance(at, onward[i].at) / distance(where([1, 0.5, 0.25]), where([0.25, 0.5, 1])));
    await page.expect(`another choice in the middle of the way goes on from there, in ${onward.length} pictures by at most ${Math.max(...jumps).toFixed(2)} of the first way`, onward.length > 8 && jumps.every(jump => jump < 0.2), true);
    await expectMove('grey after all', moves.grey, [1, 0.5, 0.25], VIEWS.slanted);
    await cube.choose(moves.nothing.name);
    await expectMove('nothing again', moves.nothing, [1, 0.5, 0.25], VIEWS.slanted);

    // Only with the keyboard, and without a movement.
    await page.ask('focus', 'colour-cube', 'choice', moves.nothing.name);
    await page.key('ArrowRight');
    await page.expect('the choice with an arrow key', () => cube.isChosen(moves.exchanged.name), true);
    await expectMove('with the keys', moves.exchanged, [1, 0.5, 0.25], VIEWS.slanted);
    await page.preferLessMotion();
    await page.expect('the ring is there without a movement', (await cube.courseOfRing(moves.grey.name, '.mixed.after')).length, 2);
    await expectMove('without a movement', moves.grey, [1, 0.5, 0.25], VIEWS.slanted);
    // The names keep away from the ring, wherever it is: here at black and near the end of each axis, seen from every side.
    await cube.choose(moves.nothing.name);
    const touched = [];
    for (const colour of [[0, 0, 0], [1, 0, 0], [0, 1, 0], [0, 0, 1]]) {
        for (const [i, slider] of [howRed, howGreen, howBlue].entries()) {
            await cube.slide(slider, colour[i]);
        }
        for (const view of Object.values(VIEWS)) {
            await lookFrom(view);
            const [ring] = await cube.ringsInSpace();
            touched.push(...(await cube.namesInSpace()).filter(({ at, reach }) => Math.hypot(...[0, 1].map(i => Math.max(0, Math.abs(at[i] - ring.at[i]) - reach[i]))) < 13)
                .map(({ text }) => `"${text}" with the ring at ${colour}, ${pick(...view.names)}`));
        }
    }
    await page.expect('the names that lie on the ring', touched, []);
    await page.preferLessMotion(false);

    // In the middle of a movement, the visitor leaves.
    await cube.choose(moves.nothing.name);
    await page.leave();

    // Without WebGL, the experiment on the pane still works, and the others say why they do not.
    await page.openWithoutWebGl();
    await page.expect('the pane needs no WebGL', await page.ask('areOff', 'window'), false);
    await page.expect('the cube of colours does', await page.ask('areOff', 'colour-cube'), true);
    await page.expect('the sentence without WebGL', cube.sentence(), pick(
        'This experiment needs 3D pictures, so its controls are switched off. The text explains the same without it.',
        'Dieses Experiment braucht 3D-Bilder, darum sind seine Regler und Knöpfe abgeschaltet. Der Text erklärt dasselbe auch ohne es.'));
});
