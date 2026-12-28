// Chapter 2, "Mixing two arrows": does everything that its text asks for, and looks whether it happens.
//
//   node tools/try/mixing.mjs http://localhost:5495/LinearAlgebra

import { numberOf, tryPage } from './try.mjs';

const ZERO = [0, 0];
const A = [2, 1];
const plus = ([x1, y1], [x2, y2]) => [x1 + x2, y1 + y2];
const times = (factor, [x, y]) => [factor * x, factor * y];
/** A number as it is written on the page. */
const written = (page, number) => String(number).replace('-', '\u2212').replace('.', page.pick('.', ','));
/** An arrow as a screen reader says it: "2 to the right, 1 down". */
const way = (page, [x, y]) => {
    const size = value => written(page, Math.abs(value));
    return `${size(x)} ${x < 0 ? page.pick('to the left', 'nach links') : page.pick('to the right', 'nach rechts')}, ${size(y)} ${y < 0 ? page.pick('down', 'nach unten') : page.pick('up', 'nach oben')}`;
};
/** "1 · a + (−2) · b" */
const mix = (page, ofA, ofB) => `${written(page, ofA)} · a + ${ofB < 0 ? `(${written(page, ofB)})` : written(page, ofB)} · b`;

await tryPage('mixing', async page => {
    await twoKnobs(page);
    await whenItFails(page);
    await onePlaceThreeAddresses(page);

    // In the middle of a movement
    await page.experiment('address').choose(page.pick('usual', 'üblich'));
    await page.leave();
});

async function twoKnobs(page) {
    const { pick } = page;
    const demo = page.experiment('mix');
    const B = [-1, 1];
    const [sliderOfA, sliderOfB] = [pick('How much of a?', 'Wie viel von a?'), pick('How much of b?', 'Wie viel von b?')];
    const [streets, back] = [pick('Show the streets', 'Straßen anzeigen'), pick('Back to goal 1', 'Zurück zu Ziel 1')];
    const goals = [[4, -1], [-3, 0], [0.5, 2.5]];
    const nameOf = goal => `${pick('goal', 'Ziel')} ${goal + 1}`;

    const expectMix = async (when, ofA, ofB, reached, sentence) => {
        const corner = times(ofA, A);
        const end = plus(corner, times(ofB, B));
        await page.expect(`${when}: the sliders`, [numberOf(await demo.slider(sliderOfA)), numberOf(await demo.slider(sliderOfB))], [ofA, ofB]);
        await page.expect(`${when}: the pen is at the end`, () => demo.has('result', end), true);
        for (const [name, colour, amount, one, from, to] of [['a', 'first', ofA, A, ZERO, corner], ['b', 'second', ofB, B, corner, end]]) {
            await demo.expectName(name, colour, ZERO, one);
            if (amount !== 0) {
                await demo.expectLine(colour, from, to);
                await demo.expectName(`${written(page, amount)} · ${name}`, colour, from, to);
            }
        }
        for (const [i, goal] of goals.entries()) {
            await page.expect(`${when}: ${nameOf(i)} can be seen`, () => demo.hasName(nameOf(i), 'chalk', goal), i <= reached);
            await page.expect(`${when}: ${nameOf(i)} looks reached`, () => demo.isGoalReached(goal), i < reached);
        }
        await page.expect(`${when}: the sentence`, demo.sentence(), sentence);
    };

    await page.expect('the arrow a', demo.box('a'), `a: ${way(page, A)}.`);
    await page.expect('the arrow b', demo.box('b'), `b: ${way(page, B)}.`);
    await expectMix('at the beginning', 1.5, 1, 0, pick(
        '1.5 · 2 + 1 · (−1) = 2, so 2 to the right. 1.5 · 1 + 1 · 1 = 2.5, so 2.5 up. You arrive at (2, 2.5).',
        '1,5 · 2 + 1 · (−1) = 2, also 2 nach rechts. 1,5 · 1 + 1 · 1 = 2,5, also 2,5 nach oben. Du kommst bei (2 | 2,5) an.'));
    await page.expect('the streets are hidden at first', demo.hasStreets(A, B), false);

    // On the way to the goals, there is little room for the names on a phone.
    await demo.slide(sliderOfB, -0.5);
    await expectMix('on the way to goal 1', 1.5, -0.5, 0, pick(
        '1.5 · 2 + (−0.5) · (−1) = 3.5, so 3.5 to the right. 1.5 · 1 + (−0.5) · 1 = 1, so 1 up. You arrive at (3.5, 1).',
        '1,5 · 2 + (−0,5) · (−1) = 3,5, also 3,5 nach rechts. 1,5 · 1 + (−0,5) · 1 = 1, also 1 nach oben. Du kommst bei (3,5 | 1) an.'));

    // All three goals, one after the other
    await demo.slide(sliderOfA, 1);
    await demo.slide(sliderOfB, -2);
    await expectMix('at goal 1', 1, -2, 1, pick(
        '1 · 2 + (−2) · (−1) = 4, so 4 to the right. 1 · 1 + (−2) · 1 = −1, so 1 down. You have reached goal 1. Now you can see goal 2.',
        '1 · 2 + (−2) · (−1) = 4, also 4 nach rechts. 1 · 1 + (−2) · 1 = −1, also 1 nach unten. Du bist bei Ziel 1. Jetzt siehst du Ziel 2.'));
    await demo.slide(sliderOfA, -1);
    await expectMix('on the way to goal 2', -1, -2, 1, pick(
        '−1 · 2 + (−2) · (−1) = 0, so neither to the right nor to the left. −1 · 1 + (−2) · 1 = −3, so 3 down. You arrive at (0, −3).',
        '−1 · 2 + (−2) · (−1) = 0, also weder nach rechts noch nach links. −1 · 1 + (−2) · 1 = −3, also 3 nach unten. Du kommst bei (0 | −3) an.'));
    await demo.slide(sliderOfB, 1);
    await expectMix('at goal 2', -1, 1, 2, pick(
        '−1 · 2 + 1 · (−1) = −3, so 3 to the left. −1 · 1 + 1 · 1 = 0, so neither up nor down. You have reached goal 2. Now you can see goal 3.',
        '−1 · 2 + 1 · (−1) = −3, also 3 nach links. −1 · 1 + 1 · 1 = 0, also weder nach oben noch nach unten. Du bist bei Ziel 2. Jetzt siehst du Ziel 3.'));
    await demo.slide(sliderOfA, 1);
    await demo.slide(sliderOfB, 1.5);
    await expectMix('at goal 3', 1, 1.5, 3, pick(
        '1 · 2 + 1.5 · (−1) = 0.5, so 0.5 to the right. 1 · 1 + 1.5 · 1 = 2.5, so 2.5 up. You have reached all three goals.',
        '1 · 2 + 1,5 · (−1) = 0,5, also 0,5 nach rechts. 1 · 1 + 1,5 · 1 = 2,5, also 2,5 nach oben. Du hast alle drei Ziele erreicht.'));

    // Now with the streets, and from the beginning
    await demo.choose(streets);
    await page.expect('the switch is on', demo.isChosen(streets), true);
    await demo.expectStreets(A, B);
    await demo.press(back);
    await expectMix(`after "${back}"`, 1.5, 1, 0, pick(
        '1.5 · 2 + 1 · (−1) = 2, so 2 to the right. 1.5 · 1 + 1 · 1 = 2.5, so 2.5 up. You arrive at (2, 2.5).',
        '1,5 · 2 + 1 · (−1) = 2, also 2 nach rechts. 1,5 · 1 + 1 · 1 = 2,5, also 2,5 nach oben. Du kommst bei (2 | 2,5) an.'));
    await demo.expectStreets(A, B);

    // Its longest sentences. Whether there is room for them is seen at the end, by the height of the experiment.
    await demo.slide(sliderOfA, -1.5);
    await demo.slide(sliderOfB, -1.5);
    await expectMix('backwards along both arrows', -1.5, -1.5, 0, pick(
        '−1.5 · 2 + (−1.5) · (−1) = −1.5, so 1.5 to the left. −1.5 · 1 + (−1.5) · 1 = −3, so 3 down. You arrive at (−1.5, −3).',
        '−1,5 · 2 + (−1,5) · (−1) = −1,5, also 1,5 nach links. −1,5 · 1 + (−1,5) · 1 = −3, also 3 nach unten. Du kommst bei (−1,5 | −3) an.'));
    await demo.slide(sliderOfA, 0);
    await demo.slide(sliderOfB, 0);
    await expectMix('with nothing of both', 0, 0, 0, pick(
        '0 · 2 + 0 · (−1) = 0, so neither to the right nor to the left. 0 · 1 + 0 · 1 = 0, so neither up nor down. You arrive at 0.',
        '0 · 2 + 0 · (−1) = 0, also weder nach rechts noch nach links. 0 · 1 + 0 · 1 = 0, also weder nach oben noch nach unten. Du kommst bei 0 an.'));
    await demo.choose(streets);
    await page.expect('the streets are gone', () => demo.hasStreets(A, B), false);
}

async function whenItFails(page) {
    const { pick } = page;
    const demo = page.experiment('fail');
    const tip = pick('tip of b', 'Spitze von b');
    const [right, up] = [pick('b, to the right', 'b, nach rechts'), pick('b, up', 'b, nach oben')];
    const [P, Q] = [[1, 2], [3, 1.5]];
    const progress = [
        pick('You have not found an arrow b that fails yet.', 'Du hast noch keinen Pfeil b gefunden, mit dem es nicht klappt.'),
        pick('You have found one arrow b that fails. Look for two others.', 'Du hast einen Pfeil b gefunden, mit dem es nicht klappt. Such noch zwei andere.'),
        pick('You have found two different ones. One is still missing.', 'Du hast zwei verschiedene gefunden. Einer fehlt noch.'),
        pick('You have found 3 different ones. The red dots show where they end.', 'Du hast 3 verschiedene gefunden. Die roten Punkte zeigen, wo sie enden.'),
    ];

    /** "toP" is the mix for P as it is written on the page, and null if the pair fails. */
    const expectPair = async (when, b, toP, found) => {
        await page.expect(`${when}: the ring`, () => demo.ring(tip), { place: b, says: way(page, b), colour: 'second' });
        await page.expect(`${when}: the numbers of b`, demo.numbers(right, up), b);
        await page.expect(`${when}: the sentence`, demo.sentence(), toP
            ? pick(
                `Exactly one mix leads to P: ${toP}. Exactly one mix leads to Q: ${mix(page, 1.5, 0)}. With this pair, you can get everywhere.`,
                `Zu P führt genau eine Mischung: ${toP}. Zu Q führt genau eine Mischung: ${mix(page, 1.5, 0)}. Mit diesem Paar kommst du überallhin.`)
            : pick(
                `No mix leads to P. Endlessly many mixes lead to Q, such as ${mix(page, 1.5, 0)} or ${mix(page, 1.5 - b[0] / 2, 1)}. With this pair, you cannot get everywhere.`,
                `Zu P führt keine Mischung. Zu Q führen unendlich viele Mischungen, zum Beispiel ${mix(page, 1.5, 0)} oder ${mix(page, 1.5 - b[0] / 2, 1)}. Mit diesem Paar kommst du nicht überallhin.`));
        await page.expect(`${when}: how many have been found`, demo.text('.refused'), progress[found.length]);
        await demo.expectStreets(A, b);
        for (const place of found) {
            await page.expect(`${when}: there is a red dot at ${place.join(' | ')}`, () => demo.has('second', place), true);
        }
        await demo.expectName('P', 'chalk', P);
        await demo.expectName('Q', 'chalk', Q);
        if (toP) {
            await demo.expectArrow('first', ZERO, A);
            await demo.expectArrow('second', ZERO, b);
            await demo.expectName('a', 'first', A);
            await demo.expectName('b', 'second', b);
        }
    };

    await page.expect('the arrow a', demo.box('a'), `a: ${way(page, A)}.`);
    await expectPair('at the beginning', [-1, 2], mix(page, 0.8, 0.6), []);

    // The mix for P changes, that for Q does not.
    await demo.drag(tip, [1, 2]);
    await expectPair('with b at P', [1, 2], mix(page, 0, 1), []);
    await demo.drag(tip, [2, 2]);
    await demo.expectName('b', 'second', [2, 2]); // on a phone, there is little room for it beside P
    await demo.expectName('P', 'chalk', P);
    await demo.drag(tip, [-1, 1]);
    await expectPair('with the arrows of the first experiment', [-1, 1], mix(page, 1, 1), []);
    await demo.keys(tip, 'ArrowLeft');
    await expectPair('with thirds or the like', [-1.5, 1], `≈ ${mix(page, 1.14, 0.86)}`, []);

    // Three pairs that fail. The routes there do not touch other places that fail.
    await demo.drag(tip, [-2, -1]);
    await expectPair('the first pair that fails', [-2, -1], null, [[-2, -1]]);
    await demo.drag(tip, [-1, 2]);
    await demo.drag(tip, [0, 0]);
    await expectPair('the second pair that fails', [0, 0], null, [[-2, -1], [0, 0]]);
    await demo.drag(tip, [1, 2]);
    await demo.drag(tip, [3, 1.5]);
    const all = [[-2, -1], [0, 0], [3, 1.5]];
    await expectPair('the third pair that fails', [3, 1.5], null, all);
    await demo.drag(tip, [0.5, 1.5]);
    await expectPair('after three that failed', [0.5, 1.5], mix(page, 0.2, 1.2), all);

    // One of the red dots again: it counts only once.
    await demo.drag(tip, [0, 0]);
    await expectPair('back at a red dot', [0, 0], null, all);
    await demo.type(right, '-2');
    await demo.type(up, '-1');
    await expectPair('typed again', [-2, -1], null, all);

    // As close to the line as can be typed, and the longest sentence
    await demo.type(up, pick('-1.53', '-1,53'));
    await demo.type(right, pick('-2.99', '-2,99'));
    await page.expect('nearly on one line: the sentence', demo.sentence(), pick(
        'Exactly one mix leads to P: ≈ −63.57 · a + (−42.86) · b. Exactly one mix leads to Q: 1.5 · a + 0 · b. With this pair, you can get everywhere.',
        'Zu P führt genau eine Mischung: ≈ −63,57 · a + (−42,86) · b. Zu Q führt genau eine Mischung: 1,5 · a + 0 · b. Mit diesem Paar kommst du überallhin.'));
    await demo.type(right, '4', false);
    await page.expect('what is said about a number that is too large', async () => !progress.includes(await demo.text('.refused')), true);
    await demo.type(right, '-1');
    await demo.type(up, '2');
    await expectPair('back at the beginning', [-1, 2], mix(page, 0.8, 0.6), all);
}

async function onePlaceThreeAddresses(page) {
    const { pick } = page;
    const demo = page.experiment('address');
    const ring = pick('place', 'Ort');
    const grids = {
        usual: { name: pick('usual', 'üblich'), a: [1, 0], b: [0, 1] },
        slanted: { name: pick('slanted', 'schräg'), a: [2, 1], b: [-1, 1] },
        stretched: { name: pick('stretched', 'gestreckt'), a: [2, 0], b: [0, 0.5] },
    };

    const expectAddress = async (when, grid, place, [ofA, ofB], isRounded = false) => {
        const { name, a, b } = grids[grid];
        for (const other of Object.values(grids)) {
            await page.expect(`${when}: "${other.name}" is chosen`, demo.isChosen(other.name), other.name === name);
        }
        await page.expect(`${when}: the ring`, () => demo.ring(ring), { place, says: way(page, place), colour: 'chalk' });
        await page.expect(`${when}: the arrow a`, demo.box('a'), `a: ${way(page, a)}.`);
        await page.expect(`${when}: the arrow b`, demo.box('b'), `b: ${way(page, b)}.`);
        await page.expect(`${when}: how much of a and b`, demo.text('.equation'),
            `${written(page, ofA)} · a ${a.map(number => written(page, number)).join(' ')} + ${ofB < 0 ? `(${written(page, ofB)})` : written(page, ofB)} · b ${b.map(number => written(page, number)).join(' ')}`);
        const sentence = pick(
            `The ring is at the place (${written(page, place[0])}, ${written(page, place[1])}). Its address in this grid: ${isRounded ? '≈ ' : ''}${mix(page, ofA, ofB)}.`,
            `Der Ring ist am Ort (${written(page, place[0])} | ${written(page, place[1])}). Seine Adresse in diesem Gitter: ${isRounded ? '≈ ' : ''}${mix(page, ofA, ofB)}.`);
        await page.expect(`${when}: the sentence`, demo.sentence(), grid !== 'usual' ? sentence
            : `${sentence} ${pick('These are the two numbers of the place itself.', 'Das sind die beiden Zahlen des Ortes selbst.')}`);
        await demo.expectStreets(a, b);
        await demo.expectName('a', 'first', a);
        await demo.expectName('b', 'second', b);
        await page.expect(`${when}: there is a dot at the place`, () => demo.has('chalk', place), true);
        // The dashed route, as far as the arrows do not cover it
        const corner = times(ofA, a);
        if (Math.abs(ofA) > 1.4 || ofA < -0.5) {
            await demo.expectLine('first', ofA > 1 ? a : ZERO, corner);
        }
        if (Math.abs(ofB) * Math.hypot(...b) > 1 && ofA !== 0) {
            await demo.expectLine('second', corner, place);
        }
    };

    await expectAddress('at the beginning', 'usual', [2.5, 2], [2.5, 2]);

    // Another grid: the place stays from the first moment on.
    for (const [grid, address] of [['slanted', [1.5, 0.5]], ['stretched', [1.25, 4]], ['usual', [2.5, 2]]]) {
        await demo.choose(grids[grid].name);
        await page.expect(`on the way to "${grids[grid].name}": the place`, (await demo.ring(ring)).place, [2.5, 2]);
        await expectAddress(`with "${grids[grid].name}"`, grid, [2.5, 2], address);
    }

    await demo.drag(ring, [3, 2]);
    await expectAddress('at the place of the text', 'usual', [3, 2], [3, 2]);
    await demo.choose(grids.slanted.name);
    await expectAddress('the same place in the slanted grid', 'slanted', [3, 2], [1.67, 0.33], true);
    await demo.drag(ring, [-3, 3]);
    await expectAddress('on the street of b', 'slanted', [-3, 3], [0, 3]);
    await demo.keys(ring, 'ArrowDown', 9);
    await demo.keys(ring, 'ArrowLeft');
    await expectAddress('after the keys', 'slanted', [-3.5, -1.5], [-1.67, 0.17], true); // also its longest sentence

    // Only 0 has the same address everywhere.
    await demo.drag(ring, ZERO);
    for (const grid of ['slanted', 'stretched', 'usual']) {
        await demo.choose(grids[grid].name);
        await expectAddress(`0 with "${grids[grid].name}"`, grid, ZERO, ZERO);
    }

    // A drag in the middle of a movement: the grid is there at once.
    await demo.choose(grids.stretched.name);
    await demo.drag(ring, [-3, -2]);
    await expectAddress('dragged while the grid slides', 'stretched', [-3, -2], [-1.5, -4]);
}
