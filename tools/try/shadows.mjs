// Chapter 3, "Shadows": does everything that its text asks for, and looks whether it happens.
//
//   node tools/try/shadows.mjs http://localhost:5495/LinearAlgebra

import { tryPage } from './try.mjs';

const ZERO = [0, 0];
const plus = ([x1, y1], [x2, y2]) => [x1 + x2, y1 + y2];
const times = (factor, [x, y]) => [factor * x, factor * y];
const dot = ([x1, y1], [x2, y2]) => x1 * x2 + y1 * y2;
/** An arrow of this length in this direction. */
const at = (degrees, length) => [length * Math.cos(degrees * Math.PI / 180), length * Math.sin(degrees * Math.PI / 180)];
/** A number as it is written on the page, with at most two decimals. */
const written = (page, number) => String(Math.round(100 * number) / 100 + 0).replace('-', '\u2212').replace('.', page.pick('.', ','));
/** The same as a factor that is not the first one. */
const factor = (page, number) => number < 0 ? `(${written(page, number)})` : written(page, number);
/** An arrow as a screen reader says it: "2 to the right, 1 down". */
const way = (page, [x, y]) => {
    const size = value => written(page, Math.abs(value));
    return `${size(x)} ${x < 0 ? page.pick('to the left', 'nach links') : page.pick('to the right', 'nach rechts')}, ${size(y)} ${y < 0 ? page.pick('down', 'nach unten') : page.pick('up', 'nach oben')}`;
};
/** "2 · 0.8 + 1 · (−0.6) = 1" */
const products = (page, a, b) => `${written(page, a[0])} · ${factor(page, b[0])} + ${factor(page, a[1])} · ${factor(page, b[1])} = ${written(page, dot(a, b))}`;

await tryPage('shadows', async page => {
    await theShadow(page);
    await twoPartsTwoShadows(page);
    await findTheRightAngle(page);

    // In the middle of a movement
    await page.experiment('parts').choose(page.pick('downhill', 'bergab'));
    await page.leave();
});

async function theShadow(page) {
    const { pick } = page;
    const demo = page.experiment('shadow');
    const turn = pick('Turn b', 'b drehen');
    const [tipOfA, tipOfB] = [pick('tip of a', 'Spitze von a'), pick('tip of b', 'Spitze von b')];
    const [longest, onlyADot, backwards] = [pick('the longest shadow', 'der längste Schatten'), pick('a dot', 'ein Punkt'), pick('a shadow against b', 'ein Schatten gegen b')];
    const missing = {
        all: pick(`Still to find: ${longest}, ${onlyADot} and ${backwards}.`, `Noch zu finden: ${longest}, ${onlyADot} und ${backwards}.`),
        two: pick(`Still to find: ${onlyADot} and ${backwards}.`, `Noch zu finden: ${onlyADot} und ${backwards}.`),
        one: pick(`Still to find: ${backwards}.`, `Noch zu finden: ${backwards}.`),
        none: pick('You have found all three.', 'Du hast alle drei gefunden.'),
    };
    const along = pick('It points along b.', 'Er zeigt in die Richtung von b.');
    const against = pick('It points against b.', 'Er zeigt gegen die Richtung von b.');
    const isADot = pick('It is only a dot.', 'Er ist nur ein Punkt.');
    const isLongestAlong = pick('It is as long as a itself and points along b.', 'Er ist so lang wie a selbst und zeigt in die Richtung von b.');
    const isLongestAgainst = pick('It is as long as a itself and points against b.', 'Er ist so lang wie a selbst und zeigt gegen die Richtung von b.');

    /** Where the shadow ends is calculated here once more, so the picture is not compared with the program that has drawn it. */
    const expectShadow = async (when, a, degrees, length, sentence, progress) => {
        const b = at(degrees, 2.5);
        const share = dot(a, at(degrees, 1));
        const end = Math.abs(share) < 1e-9 ? ZERO : at(degrees, share);
        await page.expect(`${when}: the ring of a`, () => demo.ring(tipOfA), { place: a, says: way(page, a), colour: 'first' });
        await page.expect(`${when}: the numbers of a`, demo.box('a'), `a: ${way(page, a)}.`);
        await page.expect(`${when}: the ring of b`, async () => (await demo.ring(tipOfB)).place, b);
        await page.expect(`${when}: the slider`, demo.slider(turn), `${degrees}°`);
        await page.expect(`${when}: the sentence`, demo.sentence(), pick(`Length of the shadow: ${length}. ${sentence}`, `Länge des Schattens: ${length.replace('.', ',')}. ${sentence}`));
        await page.expect(`${when}: what has been found`, demo.text('.refused'), progress);
        await page.expect(`${when}: the line goes on beyond 0`, () => demo.has('chalk-soft', times(-1.18, b), 1), true);
        if (end === ZERO) {
            await page.expect(`${when}: the shadow is a dot at 0`, () => demo.has('result', ZERO, 4), true);
            await page.expect(`${when}: and nothing more`, () => demo.has('result', at(degrees, 0.3), 3), false);
            await page.expect(`${when}: the name of the dot lies on a`, () => demo.hasName(pick('shadow', 'Schatten'), 'result', times(0.4, a)), false);
        } else {
            await demo.expectShadow(ZERO, end);
            // A thin line that is exactly upright or level can be half as bright and two pixels wide. On a phone, the pixels are smaller.
            if (Math.abs(share) < 0.95 * Math.hypot(...a) && (page.isPhone || degrees % 90 !== 0)) {
                await demo.expectLine('chalk-soft', a, end);
                await demo.expectLine('chalk-soft', times(0.5, a), times(0.5, end));
            }
        }
        await demo.expectName('a', 'first', a);
        await demo.expectName('b', 'second', b);
        await demo.expectName(pick('shadow', 'Schatten'), 'result', ZERO, end);
    };

    await expectShadow('at the beginning', [2, 2], 0, '2', along, missing.all);
    await demo.expectArrow('first', ZERO, [2, 2]);

    // "Leave a as it is, and turn b", and what can be seen on the way
    await demo.slide(turn, 15);
    await expectShadow('on the way to the longest shadow', [2, 2], 15, '≈ 2.45', along, missing.all);
    await demo.slide(turn, 45);
    await expectShadow('the longest shadow', [2, 2], 45, '≈ 2.83', isLongestAlong, missing.two);
    await demo.slide(turn, 75);
    await expectShadow('on the way to the dot', [2, 2], 75, '≈ 2.45', along, missing.two);
    await demo.slide(turn, 135);
    await expectShadow('the dot', [2, 2], 135, '0', isADot, missing.one);
    await demo.slide(turn, 150);
    await expectShadow('a little further', [2, 2], 150, '≈ 0.73', against, missing.none);
    await demo.slide(turn, 225);
    await expectShadow('the longest shadow backwards', [2, 2], 225, '≈ 2.83', isLongestAgainst, missing.none);

    // With a level line, the upper number is the shadow.
    await demo.slide(turn, 0);
    for (const y of [2, 1, -0.5, -2]) {
        await demo.drag(tipOfA, [2, y]);
        await expectShadow(`with a level line and a ${y} up`, [2, y], 0, '2', along, missing.none);
    }

    // The ring of b, by hand and by the keys
    await demo.drag(tipOfB, [0, 3]);
    await expectShadow('b dragged upright', [2, -2], 90, '2', against, missing.none);
    await demo.drag(tipOfB, at(30, 2));
    await expectShadow('b dragged to 30°', [2, -2], 30, '≈ 0.73', along, missing.none);
    await demo.keys(tipOfB, 'ArrowRight', 2);
    await page.expect('the keys turn b', async () => (await demo.slider(turn)) !== '30°', true);

    // Nearly the longest shadow, but not quite: the sentence must not say that it is.
    await demo.drag(tipOfA, [3, 1.5]);
    await demo.slide(turn, 30);
    await expectShadow('nearly the longest shadow', [3, 1.5], 30, '≈ 3.35', along, missing.none);

    // Without a length, there is nothing that could cast a shadow.
    await demo.drag(tipOfA, ZERO);
    await page.expect('a without a length: the sentence', demo.sentence(), pick('The arrow a has no length, so it casts no shadow.', 'Der Pfeil a hat keine Länge, also wirft er keinen Schatten.'));
    await page.expect('a without a length: no shadow', () => demo.has('result', ZERO, 8), false);
    await demo.drag(tipOfA, [-2, 1]);
    await expectShadow('a with a length again', [-2, 1], 30, '≈ 1.23', against, missing.none);
}

async function twoPartsTwoShadows(page) {
    const { pick } = page;
    const demo = page.experiment('parts');
    const tip = pick('tip of a', 'Spitze von a');
    const slopes = {
        level: { name: pick('level', 'eben'), b: [1, 0] },
        uphill: { name: pick('uphill', 'bergauf'), b: [0.8, 0.6] },
        downhill: { name: pick('downhill', 'bergab'), b: [0.8, -0.6] },
        steep: { name: pick('steep', 'steil'), b: [0.6, 0.8] },
    };

    const expectParts = async (when, a, slope) => {
        const { name, b } = slopes[slope];
        const [side, up] = [a[0] * b[0], a[1] * b[1]];
        for (const other of Object.values(slopes)) {
            await page.expect(`${when}: "${other.name}" is chosen`, demo.isChosen(other.name), other.name === name);
        }
        await page.expect(`${when}: the ring`, () => demo.ring(tip), { place: a, says: way(page, a), colour: 'first' });
        await page.expect(`${when}: the numbers of a`, demo.box('a'), `a: ${way(page, a)}.`);
        await page.expect(`${when}: the numbers of b`, demo.box('b'), `b: ${way(page, b)}.`);
        const sentences = [
            a[0] === 0 ? '' : pick(`Shadow of ${Math.abs(a[0])} ${a[0] > 0 ? 'to the right' : 'to the left'}: ${written(page, side)}. `, `Schatten von ${Math.abs(a[0])} ${a[0] > 0 ? 'nach rechts' : 'nach links'}: ${written(page, side)}. `),
            a[1] === 0 ? '' : pick(`Shadow of ${Math.abs(a[1])} ${a[1] > 0 ? 'up' : 'down'}: ${written(page, up)}. `, `Schatten von ${Math.abs(a[1])} ${a[1] > 0 ? 'nach oben' : 'nach unten'}: ${written(page, up)}. `),
            `${pick('Together', 'Zusammen')}: ${products(page, a, b)}.`,
        ];
        await page.expect(`${when}: the sentence`, demo.sentence(), sentences.join(''));

        // The two shadows, one after the other. If the second one leads back, it lies beside the line, on the side where a is not.
        const isAbove = b[0] * a[1] - b[1] * a[0] > 0;
        const aside = side * up < 0 ? times(isAbove ? 0.4 : -0.4, [b[1], -b[0]]) : ZERO;
        if (side !== 0) {
            await demo.expectShadow(ZERO, times(side, b));
            await demo.expectName(written(page, side), 'result', ZERO, times(side, b));
        }
        if (up !== 0) {
            const [from, to] = [plus(times(side, b), aside), plus(times(side + up, b), aside)];
            await demo.expectShadow(from, to);
            await demo.expectName(written(page, up), 'result', from, to);
        }
        if (a[0] !== 0 && a[1] !== 0) {
            await demo.expectLine('chalk', ZERO, [a[0], 0]);
            await demo.expectLine('chalk', [a[0], 0], a);
            await demo.expectLine('chalk-soft', a, plus(times(side + up, b), aside));
        }
        await page.expect(`${when}: the line goes on`, () => demo.has('chalk-soft', times(2.7, b), 1), true);
        await page.expect(`${when}: the circle of all arrows with the length 1`, async () => {
            const seen = await Promise.all([160, 200, 250, 290].map(degrees => demo.has('chalk-soft', at(degrees, 1), 1)));
            return seen.filter(isThere => isThere).length >= 2; // names may cover the others
        }, true);
        await demo.expectName('a', 'first', a);
        await demo.expectName('b', 'second', b);
    };

    await expectParts('at the beginning', [2, 1], 'uphill');

    // "Make a a single step to the right", with all slopes
    await demo.drag(tip, [1, 0]);
    await expectParts('one step to the right', [1, 0], 'uphill');
    for (const slope of ['steep', 'downhill']) {
        await demo.choose(slopes[slope].name);
        await expectParts(`one step to the right, ${slope}`, [1, 0], slope);
    }

    // "Now make a a single step up"
    await demo.drag(tip, [0, 1]);
    await expectParts('one step up, downhill', [0, 1], 'downhill');
    for (const slope of ['steep', 'uphill', 'level']) {
        await demo.choose(slopes[slope].name);
        await expectParts(`one step up, ${slope}`, [0, 1], slope);
    }

    // "Choose downhill, and drag a back"
    await demo.choose(slopes.downhill.name);
    await demo.drag(tip, [2, 1]);
    await expectParts('the second shadow leads back', [2, 1], 'downhill');
    await demo.choose(slopes.steep.name);
    await expectParts('the arrow of the text, steep', [2, 1], 'steep');
    await demo.choose(slopes.level.name);
    await expectParts('the arrow of the text, level', [2, 1], 'level');

    // The longest sentence, with every sign
    await demo.choose(slopes.downhill.name);
    await demo.drag(tip, [-3, -2]);
    await expectParts('to the left and down', [-3, -2], 'downhill');
    await demo.drag(tip, ZERO);
    await page.expect('a without a length: the sentence', demo.sentence(), pick('The arrow a has no length, so it casts no shadow.', 'Der Pfeil a hat keine Länge, also wirft er keinen Schatten.'));

    // A drag in the middle of a movement: b is there at once.
    await demo.choose(slopes.uphill.name);
    await demo.drag(tip, [-2, 2]);
    await expectParts('dragged while b turns', [-2, 2], 'uphill');
}

async function findTheRightAngle(page) {
    const { pick } = page;
    const demo = page.experiment('right-angle');
    const tip = pick('tip of b', 'Spitze von b');
    const A = [3, 2];
    const progress = [
        pick('You have not found a right angle yet.', 'Du hast noch keinen rechten Winkel gefunden.'),
        pick('You have found one right angle. There is another one.', 'Du hast einen rechten Winkel gefunden. Es gibt noch einen.'),
        pick('You have found both. The red dots show where b ended.', 'Du hast beide gefunden. Die roten Punkte zeigen, wo b geendet hat.'),
    ];
    const says = {
        right: pick('Exactly 0: b stands at a right angle to a.', 'Genau 0: b steht im rechten Winkel zu a.'),
        along: pick('More than 0: b points rather in the direction of a.', 'Mehr als 0: b zeigt eher in die Richtung von a.'),
        against: pick('Less than 0: b points rather against a.', 'Weniger als 0: b zeigt eher gegen die Richtung von a.'),
        missing: pick(
            'This is 0 too, but it does not count: without a length, b has no direction, and so there is no angle.',
            'Das ist auch 0, zählt aber nicht: Ohne Länge hat b keine Richtung, und dann gibt es keinen Winkel.'),
    };

    /** Two sides of the small square that marks a right angle. */
    const hasMark = async right => {
        const [onA, onB] = [times(0.4 / Math.hypot(...A), A), times(0.4 / Math.hypot(...right), right)];
        return await demo.hasLine('chalk', onA, plus(onA, onB)) && await demo.hasLine('chalk', onB, plus(onA, onB));
    };
    const expectAngle = async (when, b, kind, found) => {
        await page.expect(`${when}: the ring`, () => demo.ring(tip), { place: b, says: way(page, b), colour: 'second' });
        await page.expect(`${when}: the calculation`, demo.text('.equation'), `a ${A.join(' ')} · b ${b.map(number => written(page, number)).join(' ')} = ${written(page, dot(A, b))}`);
        await page.expect(`${when}: the sentence`, demo.sentence(), `${products(page, A, b)}. ${says[kind]}`);
        await page.expect(`${when}: how many have been found`, demo.text('.refused'), progress[found.length]);
        for (const right of [[-2, 3], [2, -3]]) {
            await page.expect(`${when}: the mark towards ${right.join(' | ')}`, () => hasMark(right), kind === 'right' && right[0] === b[0]);
        }
        for (const place of found) {
            await page.expect(`${when}: there is a red dot at ${place.join(' | ')}`, () => demo.has('second', place, 3), true);
        }
        await demo.expectName('a', 'first', A);
        await demo.expectName('b', 'second', b);
        await demo.expectArrow('first', ZERO, A);
        if (kind !== 'missing') {
            await demo.expectArrow('second', ZERO, b);
        }
    };

    await page.expect('the arrow a', demo.box('a'), `a: ${way(page, A)}.`);
    await expectAngle('at the beginning', [1, 3], 'along', []);
    await demo.drag(tip, [-1, 1]);
    await expectAngle('nearly a right angle', [-1, 1], 'against', []);
    await demo.drag(tip, [-2, 3]);
    await expectAngle('the first right angle', [-2, 3], 'right', [[-2, 3]]);
    await demo.drag(tip, [-3, 3]);
    await expectAngle('after the first one', [-3, 3], 'against', [[-2, 3]]);
    await demo.drag(tip, [-2, 3]);
    await expectAngle('the first one again', [-2, 3], 'right', [[-2, 3]]);
    await demo.drag(tip, [1, -3]);
    await expectAngle('on the way to the second one', [1, -3], 'against', [[-2, 3]]);
    await demo.keys(tip, 'ArrowRight');
    const both = [[-2, 3], [2, -3]];
    await expectAngle('the second right angle', [2, -3], 'right', both);

    // "Drag the tip of b to 0"
    await demo.drag(tip, ZERO);
    await expectAngle('b without a length', ZERO, 'missing', both);
    await demo.drag(tip, [-4, -3]);
    await expectAngle('as far against a as possible', [-4, -3], 'against', both);
    await demo.drag(tip, [4, 3]);
    await expectAngle('as far along a as possible', [4, 3], 'along', both);
}
