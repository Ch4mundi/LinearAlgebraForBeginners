// Chapter 1, "Arrows": does everything that its text asks for, and looks whether it happens.
//
//   node tools/try/arrows.mjs http://localhost:5495/LinearAlgebra

import { numberOf, tryPage } from './try.mjs';

const ZERO = [0, 0];
const plus = ([x1, y1], [x2, y2]) => [x1 + x2, y1 + y2];
const times = (factor, [x, y]) => [factor * x, factor * y];
/** A number as it is written on the page. */
const written = (page, number) => String(number).replace('-', '\u2212').replace('.', page.pick('.', ','));

await tryPage('arrows', async page => {
    await theSameArrowSomewhereElse(page);
    await oneAfterTheOther(page);
    await longerShorterTurnedAround(page);

    // In the middle of a movement
    await page.experiment('walk').press(page.pick('Walk', 'Loslaufen'));
    await page.leave();
});

async function theSameArrowSomewhereElse(page) {
    const { pick } = page;
    const demo = page.experiment('one-arrow');
    const [beginning, tip] = [pick('beginning of the arrow', 'Anfang des Pfeils'), pick('tip of the arrow', 'Spitze des Pfeils')];
    const [right, up] = [pick('arrow, to the right', 'Pfeil, nach rechts'), pick('arrow, up', 'Pfeil, nach oben')];

    const expectArrow = async (when, from, way, sentence) => {
        const to = plus(from, way);
        await page.expect(`${when}: the ring at the beginning`, async () => (await demo.ring(beginning)).place, from);
        await page.expect(`${when}: the ring at the tip`, async () => (await demo.ring(tip)).place, to);
        await page.expect(`${when}: the two numbers`, demo.numbers(right, up), way);
        if (way[0] !== 0 || way[1] !== 0) {
            await demo.expectArrow('chalk', from, to);
        }
        if (way[0] !== 0 && way[1] !== 0) {
            await demo.expectLine('chalk', from, [to[0], from[1]]);
            await demo.expectLine('chalk', [to[0], from[1]], to);
            await demo.expectName(written(page, way[0]), 'chalk', from, [to[0], from[1]]);
            await demo.expectName(written(page, way[1]), 'chalk', [to[0], from[1]], to);
        }
        if (sentence) {
            await page.expect(`${when}: the sentence`, demo.sentence(), sentence);
        }
    };

    await expectArrow('at the beginning', [-2, 1], [3, -2], pick(
        'From (−2, 1), you go 3 to the right and 2 down, and you arrive at (1, −1).',
        'Von (−2 | 1) aus gehst du 3 nach rechts und 2 nach unten und kommst bei (1 | −1) an.'));

    // Its beginning takes the whole arrow along, and the numbers stay.
    await demo.drag(beginning, [-3.5, 2.5]);
    await expectArrow('after dragging the beginning', [-3.5, 2.5], [3, -2]);
    await demo.drag(beginning, [3.9, -2.9]);
    await expectArrow('after dragging the beginning into the corner', [1, -1], [3, -2]);
    await demo.keys(beginning, 'ArrowLeft', 3);
    await demo.keys(beginning, 'ArrowUp');
    await expectArrow('after moving the beginning with the keys', [-0.5, -0.5], [3, -2]);
    for (const [button, place] of [
        [pick('Begin at (−1, 2)', 'Bei (−1 | 2) anfangen'), [-1, 2]],
        [pick('Begin at (1, −1)', 'Bei (1 | −1) anfangen'), [1, -1]],
        [pick('Begin at 0', 'Bei 0 anfangen'), ZERO],
    ]) {
        await demo.press(button);
        await expectArrow(`after "${button}"`, place, [3, -2]);
    }

    // 3 to the left and 1 up
    await demo.drag(tip, [-3, 1]);
    await expectArrow('after dragging the tip', ZERO, [-3, 1], pick(
        'From 0, you go 3 to the left and 1 up, and you arrive at (−3, 1).',
        'Von 0 aus gehst du 3 nach links und 1 nach oben und kommst bei (−3 | 1) an.'));
    await demo.keys(tip, 'ArrowRight', 2);
    await demo.keys(tip, 'ArrowDown');
    await expectArrow('after moving the tip with the keys', ZERO, [-2, 0.5]);

    // One that leads nowhere. The ring of the tip lies on top, so an arrow can be pulled out of it again.
    await demo.drag(tip, ZERO);
    await expectArrow('with the tip on the beginning', ZERO, ZERO, pick('The arrow has no length: you stay where you are.', 'Der Pfeil hat keine Länge: Du bleibst, wo du bist.'));
    await demo.drag(tip, [2, 2]);
    await expectArrow('pulled out again', ZERO, [2, 2]);

    await demo.type(right, pick('-1.5', '-1,5'));
    await demo.type(up, '-3');
    await expectArrow('after typing', ZERO, [-1.5, -3]);
    await demo.type(right, '5', false);
    await page.expect('what is said about a number that is too large', async () => (await demo.text('.refused')).length > 10, true);
    await page.expect('the sentence, which stays', demo.sentence(), pick(
        'From 0, you go 1.5 to the left and 3 down, and you arrive at (−1.5, −3).',
        'Von 0 aus gehst du 1,5 nach links und 3 nach unten und kommst bei (−1,5 | −3) an.'));
    await demo.type(right, pick('-1.5', '-1,5'));
    await page.expect('why two buttons are switched off', () => demo.text('.refused'), pick(
        'Where a button is faded, this arrow would not fit into the picture.',
        'Wo ein Knopf blass ist, passt dieser Pfeil nicht ins Bild.'));
}

async function oneAfterTheOther(page) {
    const { pick } = page;
    const demo = page.experiment('walk');
    const [tipOfA, tipOfB] = [pick('tip of a', 'Spitze von a'), pick('tip of b', 'Spitze von b')];
    const [right, up] = [pick('to the right', 'nach rechts'), pick('up', 'nach oben')];
    const [aFirst, bFirst, walk] = [pick('first a, then b', 'erst a, dann b'), pick('first b, then a', 'erst b, dann a'), pick('Walk', 'Loslaufen')];
    const goal = [-1, 3];
    let isBFirst = false;
    await demo.expectName(pick('goal', 'Ziel'), 'chalk', goal);

    const expectWalk = async (when, a, b, end) => {
        const [startOfA, startOfB, sum] = [isBFirst ? b : ZERO, isBFirst ? ZERO : a, plus(a, b)];
        await page.expect(`${when}: the ring of a`, () => demo.ring(tipOfA), { place: plus(startOfA, a), says: way(a), colour: 'first' });
        await page.expect(`${when}: the ring of b`, () => demo.ring(tipOfB), { place: plus(startOfB, b), says: way(b), colour: 'second' });
        await page.expect(`${when}: the numbers of a`, demo.numbers(`a, ${right}`, `a, ${up}`), a);
        await page.expect(`${when}: the numbers of b`, demo.numbers(`b, ${right}`, `b, ${up}`), b);
        await page.expect(`${when}: the numbers of a + b`, demo.box('a + b'), `a + b: ${way(sum)}.`);
        if (a[0] * b[1] !== a[1] * b[0]) { // otherwise they lie on top of each other. ArrowsTests.cs says in which order
            await demo.expectArrow('first', startOfA, plus(startOfA, a));
            await demo.expectArrow('second', startOfB, plus(startOfB, b));
            await demo.expectArrow('result', ZERO, sum);
            await demo.expectName('a', 'first', startOfA, plus(startOfA, a));
            await demo.expectName('b', 'second', startOfB, plus(startOfB, b));
            await demo.expectName('a + b', 'result', ZERO, sum);
            if (isBFirst) {
                await demo.expectLine('first', ZERO, a);
                await demo.expectLine('second', a, sum);
            }
        }
        await page.expect(`${when}: the goal looks reached`, () => demo.isGoalReached(goal), sum[0] === goal[0] && sum[1] === goal[1]);
        await page.expect(`${when}: the end of the sentence`, (await demo.sentence()).endsWith(end), true);
    };
    // As a screen reader says it: "2 to the right, 1 down"
    const way = ([x, y]) => {
        const number = value => pick(String(Math.abs(value)), String(Math.abs(value)).replace('.', ','));
        return `${number(x)} ${x < 0 ? pick('to the left', 'nach links') : right}, ${number(y)} ${y < 0 ? pick('down', 'nach unten') : up}`;
    };
    const reached = pick('You have reached the goal.', 'Du bist am Ziel.');

    await expectWalk('at the beginning', [2, 1], [1, -2], pick('You arrive at (3, −1).', 'Du kommst bei (3 | −1) an.'));

    // The dot goes along a first, and then along b.
    const seen = await demo.follow('chalk', [[ZERO, [2, 1]], [[2, 1], [3, -1]]], () => demo.press(walk));
    await page.expect('the dot goes along a and then along b', seen, [0, 1]);
    await page.expect('the dot stays at the end', () => demo.has('chalk', [3, -1]), true);

    // The goal, and what has led there
    await demo.drag(tipOfB, goal);
    await expectWalk('with b at the goal', [2, 1], [-3, 2], reached);
    await page.expect('the sums at the goal', demo.sentence(), pick(
        `To the right: 2 + (−3) = −1. Up: 1 + 2 = 3. ${reached}`,
        `Nach rechts: 2 + (−3) = −1. Nach oben: 1 + 2 = 3. ${reached}`));

    // The other order: other sides, the same end
    await demo.choose(bFirst);
    isBFirst = true;
    await page.expect('the other order is chosen', demo.isChosen(bFirst), true);
    await expectWalk('first b, then a', [2, 1], [-3, 2], reached);
    const other = await demo.follow('chalk', [[ZERO, [-3, 2]], [[-3, 2], goal]], () => demo.press(walk));
    await page.expect('the dot goes along b and then along a', other, [0, 1]);
    await demo.drag(tipOfB, [1, -2]);
    await demo.drag(tipOfA, [0, 0]);
    await expectWalk('both dragged in the other order', [-1, 2], [1, -2], pick('so you are back at 0.', 'Du bist wieder bei 0.'));
    await demo.choose(aFirst);
    isBFirst = false;

    // Whoever changes a may reach the goal as well.
    await demo.drag(tipOfA, [1, 2]);
    await demo.drag(tipOfB, goal);
    await expectWalk('another way to the goal', [1, 2], [-2, 1], reached);

    // The way home: b is a turned around.
    await demo.type(`a, ${right}`, '2');
    await demo.type(`a, ${up}`, '1');
    await demo.type(`b, ${right}`, '-2');
    await demo.type(`b, ${up}`, '-1');
    await expectWalk('the way home', [2, 1], [-2, -1], pick(
        'Arrow b is arrow a turned around, so you are back at 0.',
        'Pfeil b ist Pfeil a, nur umgedreht: Du bist wieder bei 0.'));

    await demo.keys(tipOfA, 'ArrowLeft');
    await demo.keys(tipOfB, 'ArrowDown', 2);
    await expectWalk('after the keys', [1.5, 1], [-2, -2], pick('You arrive at (−0.5, −1).', 'Du kommst bei (−0,5 | −1) an.'));
    // Its longest sentence. Whether there is room for it is seen at the end, by the height of the experiment.
    await demo.type(`a, ${right}`, pick('-1.25', '-1,25'));
    await demo.type(`b, ${right}`, pick('-2.25', '-2,25'));
    await demo.type(`a, ${up}`, pick('-1.75', '-1,75'));
    await demo.type(`b, ${up}`, pick('-1.25', '-1,25'));
    await expectWalk('with quarters', [-1.25, -1.75], [-2.25, -1.25], pick('You arrive at (−3.5, −3).', 'Du kommst bei (−3,5 | −3) an.'));

    await demo.type(`b, ${right}`, '-2');
    await demo.type(`b, ${up}`, '-2');
    await demo.drag(tipOfA, [4, -4]);
    await expectWalk('a stops at its limits', [2, -2], [-2, -2], pick('You arrive at (0, −4).', 'Du kommst bei (0 | −4) an.'));
}

async function longerShorterTurnedAround(page) {
    const { pick } = page;
    const demo = page.experiment('stretch');
    const [tip, slider] = [pick('tip of a', 'Spitze von a'), pick('Multiply a by', 'Nimm a mal')];
    const [reachable, unreachable] = [[-3, -1.5], [1, 2]];

    const expectStretched = async (when, a, factor, sentence) => {
        const result = times(factor, a);
        await page.expect(`${when}: the ring`, async () => (await demo.ring(tip)).place, a);
        await page.expect(`${when}: the slider`, async () => numberOf(await demo.slider(slider)), factor);
        // The shorter one lies on top. Of the longer one, only the rest can be seen.
        await demo.expectArrow('result', factor > 1 ? a : ZERO, result);
        await demo.expectArrow('first', factor > 0 && factor < 1 ? result : ZERO, a);
        const far = times(3.8 / Math.max(Math.abs(a[0]), Math.abs(a[1]) * 4 / 3), a); // near the edge of the picture
        await demo.expectLine('chalk-soft', ...factor > 0 ? [ZERO, times(-1, far)] : [a, far]); // the side without an arrow
        await demo.expectName('a', 'first', ZERO, a);
        await demo.expectName(`${written(page, factor)} · a`, 'result', ZERO, result);
        for (const goal of [reachable, unreachable]) {
            await page.expect(`${when}: the goal at ${goal.join(' | ')} looks reached`, () => demo.isGoalReached(goal), result[0] === goal[0] && result[1] === goal[1]);
        }
        if (sentence) {
            await page.expect(`${when}: the sentence`, demo.sentence(), sentence);
        }
    };

    await expectStretched('at the beginning', [2, 1], 1.5);
    await demo.expectName(pick('goal 1', 'Ziel 1'), 'chalk', reachable);
    await demo.expectName(pick('goal 2', 'Ziel 2'), 'chalk', unreachable);
    for (const [button, factor] of [[pick('times 2', 'mal 2'), 2], [pick('times ½', 'mal ½'), 0.5], [pick('times −1', 'mal −1'), -1]]) {
        await demo.press(button);
        await expectStretched(`after "${button}"`, [2, 1], factor);
    }

    // Quicker than the movement
    await demo.slide(slider, 1);
    for (let i = 0; i < 10; i++) {
        await demo.press(pick('times −1', 'mal −1'));
    }
    await expectStretched('after ten quick clicks on "times −1"', [2, 1], -1);

    // In the middle of a movement, the slider decides.
    await demo.press(pick('times 2', 'mal 2'));
    await demo.slide(slider, -1.5);
    await expectStretched('at the first goal', [2, 1], -1.5, pick(
        '−1.5 times 2 is −3, and −1.5 times 1 is −1.5. The arrow is one and a half times as long and points the other way.',
        '−1,5 mal 2 ist −3, und −1,5 mal 1 ist −1,5. Der Pfeil ist eineinhalbmal so lang und zeigt in die andere Richtung.'));

    // The second goal is not on the line of this arrow, but on the line of another one.
    for (const factor of [2, 1.5, 0.5, 0.25, -2]) {
        await demo.slide(slider, factor);
        await page.expect(`times ${factor}: the second goal looks reached`, demo.isGoalReached(unreachable), false);
    }
    await demo.drag(tip, [0.5, 1]);
    await demo.slide(slider, 2);
    await expectStretched('with another arrow at the second goal', [0.5, 1], 2);

    await demo.keys(tip, 'ArrowRight');
    await demo.keys(tip, 'ArrowDown', 4);
    await expectStretched('after the keys', [1, -1], 2);

    // Its longest sentence, for which there has to be room
    await demo.drag(tip, [-1.5, -1.5]);
    await demo.slide(slider, -1.75);
    await page.expect('eighths are written out', demo.box(pick('−1.75 · a', '−1,75 · a')), pick('−1.75 · a: 2.625 to the right, 2.625 up.', '−1,75 · a: 2,625 nach rechts, 2,625 nach oben.'));
    await demo.slide(slider, 2);

    // An arrow without length stays one.
    await demo.drag(tip, ZERO);
    await page.expect('the sentence for an arrow without length', demo.sentence(), pick(
        'This arrow has no length. No number makes it longer, and you stay at 0.',
        'Dieser Pfeil hat keine Länge. Keine Zahl macht ihn länger, und du bleibst bei 0.'));
    await demo.drag(tip, [2, 1]);
    await expectStretched('pulled out again', [2, 1], 2);
}
