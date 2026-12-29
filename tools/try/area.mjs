// Chapter 6, "How much area?": does everything that its text asks for, and looks whether it happens.
//
//   node tools/try/area.mjs http://localhost:5495/LinearAlgebra

import { F, moved, plus, REST, SQUARE, times, way, written, ZERO } from './matrices.mjs';
import { tryPage } from './try.mjs';

const COLOURS = ['first', 'second'];
/** The area inside of these corners, less than 0 if they go round to the right. Measured, and not calculated with the rule of the chapter. */
const areaOf = corners => corners.reduce((sum, [x, y], i) => {
    const [nextX, nextY] = corners[(i + 1) % corners.length];
    return sum + (x * nextY - nextX * y) / 2;
}, 0);
const squareOf = pair => SQUARE.map(corner => moved(pair, corner));
/** Whether the shape between two arrows is so narrow, or so small, that its sides and its F cannot be told apart. */
const isThin = pair => Math.abs(areaOf(squareOf(pair))) < 0.4 * Math.max(...pair.map(arrow => Math.hypot(...arrow)));

/** What the first and the last experiment say about a matrix. */
const whatHappened = (page, pair) => {
    if (pair.flat().join() === REST.flat().join()) {
        return page.pick('The plane is at rest, and every area is as large as at the beginning.', 'Die Ebene ist in Ruhe, und jede Fläche ist so groß wie am Anfang.');
    }
    const area = areaOf(squareOf(pair));
    if (area === 0) {
        return page.pick('Nothing is left of any area: the plane is flat.', 'Von keiner Fläche ist etwas übrig: Die Ebene ist flach.');
    }
    const size = Math.abs(area);
    return (size === 1
        ? page.pick('Every area is as large as before', 'Jede Fläche ist so groß wie vorher')
        : page.pick(`Every area is now ${written(page, size)} times as large as before`, `Jede Fläche ist jetzt ${written(page, size)}-mal so groß wie vorher`))
        + (area < 0 ? page.pick(', and the plane has been turned over.', ', und die Ebene ist umgeklappt.') : '.');
};

/** The arrows with their names, the grid, the square and the F, all where this matrix takes them. */
async function expectPlane(demo, pair) {
    const isFlat = areaOf(squareOf(pair)) === 0;
    if (!isThin(pair)) {
        const [, a, corner, b] = squareOf(pair); // the arrows lie on the other two sides
        await demo.expectLine('result', a, corner);
        await demo.expectLine('result', b, corner);
        await demo.expectShape('chalk', F.map(corner => moved(pair, corner)));
    }
    if (isFlat || !isThin(pair)) {
        await demo.expectStreets(...pair);
    }
    const isSame = pair[0].join() === pair[1].join();
    for (const [i, colour] of COLOURS.entries()) {
        const isOver = pair.some(arrow => Math.hypot(...arrow) === 0) // a dot, which lies on the beginning of the other one
            || pair[0][0] * pair[1][0] + pair[0][1] * pair[1][1] > 0.8 * Math.hypot(...pair[0]) * Math.hypot(...pair[1]);
        if (!isOver) {
            await demo.expectArrow(colour, ZERO, pair[i]);
        }
        if (!isSame) {
            await demo.expectName('ab'[i], colour, pair[i]);
        }
    }
    if (isSame) {
        await demo.expectName('a = b', 'second', pair[1]);
    }
}

await tryPage('area', async page => {
    await largerTurnedOverGone(page);
    await slideTheCards(page);
    await sayItBefore(page);

    // In the middle of a movement
    const predict = page.experiment('predict');
    await predict.type(page.pick('Its determinant', 'Ihre Determinante'), '3');
    await predict.press(page.pick('Move', 'Bewegen'));
    await page.leave();
});

async function largerTurnedOverGone(page) {
    const { pick } = page;
    const demo = page.experiment('area');
    const tips = [pick('tip of a', 'Spitze von a'), pick('tip of b', 'Spitze von b')];
    const [twoWays, secondWay, otherShape, over, flat] = [
        pick('3 times as large in two ways', '3-mal so groß auf zwei Arten'), pick('3 times as large in a second way', '3-mal so groß auf eine zweite Art'),
        pick('another shape of the same size', 'eine andere Form mit gleicher Fläche'), pick('turned over', 'umgeklappt'), pick('flat', 'flach')];
    const and = pick(' and ', ' und ');
    let pair = REST;

    const expectAll = async (when, ...missing) => {
        await expectPlane(demo, pair);
        await page.expect(`${when}: the numbers of the matrix`, demo.numbersIn(pick('The matrix. a', 'Die Matrix. a')), pair.flat().map(number => written(page, number)));
        for (const [i, colour] of COLOURS.entries()) {
            await page.expect(`${when}: the ring "${tips[i]}"`, () => demo.ring(tips[i]), { place: pair[i], says: way(page, pair[i]), colour });
        }
        await page.expect(`${when}: the sentence`, demo.sentence(), whatHappened(page, pair));
        await page.expect(`${when}: what is still to find`, demo.text('.refused'), missing.length === 0
            ? pick('You have found everything.', 'Du hast alles gefunden.')
            : `${pick('Still to find:', 'Noch zu finden:')} ${[missing.slice(0, -1).join(', '), missing.at(-1)].filter(part => part).join(and)}.`);
    };
    const set = (i, place) => {
        pair = pair.map((arrow, k) => k === i ? place : arrow);
    };
    // With a mouse, a ring passes many places on its way, and what lies there is found as well. With the keys, it goes only where the test wants it to.
    const step = async (i, key, times, place) => {
        await demo.keys(tips[i], key, times);
        set(i, place);
    };
    const drag = async (i, place) => {
        await demo.drag(tips[i], place);
        set(i, place);
    };

    await expectAll('at the beginning', twoWays, otherShape, over, flat);

    // "Turn and enlarge" from chapter 5, which has asked how much larger it makes the F
    await step(0, 'ArrowUp', 2, [1, 1]);
    await expectAll('another shape of the same size', twoWays, over, flat);
    await step(1, 'ArrowLeft', 2, [-1, 1]);
    await expectAll('turn and enlarge', twoWays, over, flat);
    await page.expect('turn and enlarge: how large', demo.sentence(), pick('Every area is now 2 times as large as before.', 'Jede Fläche ist jetzt 2-mal so groß wie vorher.'));
    await demo.press(pick('Back to rest', 'Zurück zur Ruhe'));
    pair = REST;
    await expectAll('back to rest, and nothing is forgotten', twoWays, over, flat);

    // 3 times as large. The second way is the first one, slanted: the next experiment tells why.
    await step(1, 'ArrowUp', 1, [0, 1.5]);
    await expectAll('higher', twoWays, over, flat);
    await step(0, 'ArrowRight', 2, [2, 0]);
    await expectAll('the first way', secondWay, over, flat);
    await step(0, 'ArrowRight', 1, [2, 0]);
    await expectAll('at the edge, the ring stays', secondWay, over, flat);
    await step(0, 'ArrowLeft', 1, [1.5, 0]);
    await step(0, 'ArrowRight', 1, [2, 0]);
    await expectAll('the same way again does not count twice', secondWay, over, flat);
    await step(1, 'ArrowRight', 1, [0.5, 1.5]);
    await expectAll('the second way', over, flat);

    // Turned over: the F is a mirror image
    await step(1, 'ArrowDown', 3, [0.5, 0]);
    await expectAll('flat, with a in the same direction', over);
    await step(1, 'ArrowDown', 1, [0.5, -0.5]);
    await expectAll('turned over');
    await drag(1, [0, 1]);
    await drag(0, [-1, 0]);
    await expectAll('mirrored: as large as before, and turned over');
    await drag(0, [-2, 1.5]);
    await drag(1, [-2, -1.5]);
    await expectAll('the largest of all');
    await drag(1, [2, -1.5]);
    await expectAll('flat, on both sides of 0');
    await drag(1, [2, 1.5]);
    await drag(0, [1.5, 1]);
    await expectAll('nearly flat, the smallest of all, with the longest sentence');
    await drag(0, [2, 1.5]);
    await expectAll('both arrows on top of each other');
    await drag(1, [0, 0]); // the ring of b lies on top
    await expectAll('b without a length');
}

async function slideTheCards(page) {
    const { pick } = page;
    const demo = page.experiment('cards');
    const slider = pick('Push b along a', 'b an a entlang schieben');
    const [a, upright, height, count] = [[2, 1.5], [-1.5, 2], [-0.6, 0.8], 8];

    const expectPile = async tenths => {
        const b = plus([1, 2], times(tenths / 10, a)).map(number => Number(number.toFixed(2)));
        const when = `pushed by ${tenths / 10}`;
        await page.expect(`${when}: the slider`, demo.slider(slider), `${written(page, tenths / 10)} · a`);
        for (const [name, arrow] of [['a', a], ['b', b]]) {
            await page.expect(`${when}: the numbers of ${name}`, demo.box(name), `${name}: ${way(page, arrow)}.`);
        }

        // Every card is a rectangle, and its left edge has its middle on b. There b covers it, so only the right edges can be seen.
        const aside = plus(b, times(-1, height));
        for (let i = 0; i < count; i++) {
            const [low, high] = [i, i + 1].map(edge => plus(times((i + 0.5) / count, aside), times(edge / count, height)));
            await demo.expectLine('chalk', plus(a, low), plus(a, high));
            await demo.expectLine('chalk', plus(high, times(0.2, a)), plus(high, a));
        }
        await page.expect(`${when}: the pile is filled`, () => demo.hasFilling('chalk', plus(times(0.4375, b), times(0.6, a))), true); // in the middle of a card

        await demo.expectShadow(ZERO, height);
        await demo.expectName(pick('height', 'Höhe'), 'result', ZERO, height);
        await demo.expectArrow('first', ZERO, a);
        await demo.expectName('a', 'first', ZERO, a);
        await demo.expectName('b', 'second', b);
        await demo.expectArrow('second', ZERO, b);
        await page.expect(`${when}: the dashed arrow at a right angle`, demo.has('chalk', upright, 3) , true);
        await page.expect(`${when}: it is dashed`, demo.isDashed('chalk', times(0.55, upright), upright), true);
        if (tenths > -7) {
            await demo.expectLine('chalk-soft', b, height); // the light
        }

        const factor = number => number < 0 ? `(${written(page, number)})` : written(page, number);
        const [half, two] = [pick('1.5', '1,5'), pick('2.5', '2,5')];
        await page.expect(`${when}: the sentence`, demo.sentence(), [
            pick(`The base is ${two} long and the height 1. Area: ${two} · 1 = ${two}.`, `Die Grundseite ist ${two} lang und die Höhe 1. Fläche: ${two} · 1 = ${two}.`),
            ...tenths === -8 ? [pick('Now it is a rectangle.', 'Jetzt ist es ein Rechteck.')] : [],
            `${pick('Dot product of the dashed arrow and b:', 'Skalarprodukt aus dem gestrichelten Pfeil und b:')} −${half} · ${factor(b[0])} + 2 · ${factor(b[1])} = ${two}.`].join(' '));
    };

    await expectPile(0);
    for (const tenths of [5, -10, -8, -9, -7, -3]) {
        await demo.slide(slider, tenths);
        await expectPile(tenths);
    }
}

async function sayItBefore(page) {
    const { pick } = page;
    const demo = page.experiment('predict');
    const field = pick('Its determinant', 'Ihre Determinante');
    const move = pick('Move', 'Bewegen');
    const rounds = [[[3, 0], [0, 2]], [[2, 1], [-1, 1]], [[1, 2], [2, 1]], [[2, 1], [-2, -1]]];
    const solved = new Set();
    let round = 0;

    const nameOf = i => `${i + 1}${solved.has(i) ? ' ✓' : ''}`;
    const right = i => areaOf(squareOf(rounds[i]));
    const calculation = () => {
        const [[a1, a2], [b1, b2]] = rounds[round];
        const factor = number => number < 0 ? `(${written(page, number)})` : written(page, number);
        return `${written(page, a1)} · ${factor(b2)} − ${factor(a2)} · ${factor(b1)} = ${written(page, right(round))}.`;
    };
    const expectRounds = async when => {
        for (const i of rounds.keys()) {
            await page.expect(`${when}: round ${i + 1} is chosen`, demo.isChosen(nameOf(i)), i === round);
        }
        await page.expect(`${when}: the numbers of the matrix`, demo.numbersIn(pick('The matrix. a', 'Die Matrix. a')), rounds[round].flat().map(number => written(page, number)));
    };
    const expectAtRest = async (when, said = null) => {
        await expectPlane(demo, REST);
        await expectRounds(when);
        await page.expect(`${when}: nobody is told yet`, demo.sign(field), '');
        await page.expect(`${when}: the sentence`, demo.sentence(), said === null
            ? pick('Work out the determinant, and write it into the field.', 'Rechne die Determinante aus und schreib sie in das Feld.')
            : pick(`You say ${written(page, said)}. Press “Move”, and watch the F.`, `Du sagst ${written(page, said)}. Drück auf „Bewegen“ und achte auf das F.`));
    };
    const expectMoved = async (when, answer, comment) => {
        if (answer === right(round)) {
            solved.add(round);
        }
        await expectPlane(demo, rounds[round]);
        await expectRounds(when);
        await page.expect(`${when}: the sign`, demo.sign(field), answer === right(round) ? '✓' : '✗');
        await page.expect(`${when}: the sentence`, demo.sentence(), `${whatHappened(page, rounds[round])} ${comment}`);
    };
    const isRight = answer => pick(`Your ${written(page, answer)} is right.`, `Deine ${written(page, answer)} stimmt.`);
    const isWrong = answer => pick(`Your ${written(page, answer)} is not right: ${calculation()}`, `Deine ${written(page, answer)} stimmt nicht: ${calculation()}`);
    const isSum = answer => pick(
        `Your ${written(page, answer)} is the sum of the two products. But the second one is subtracted: ${calculation()}`,
        `Deine ${written(page, answer)} ist die Summe der beiden Produkte. Das zweite wird aber abgezogen: ${calculation()}`);
    const lacksMinus = answer => pick(
        `The size of your ${written(page, answer)} is right, but look at the F: it has been turned over, so the minus sign is missing.`,
        `Bei deiner ${written(page, answer)} stimmt die Größe, aber sieh dir das F an: Es ist umgeklappt, also fehlt das Minuszeichen.`);
    const hasMinus = answer => pick(
        `The size of your ${written(page, answer)} is right, but look at the F: it has not been turned over, so there is no minus sign.`,
        `Bei deiner ${written(page, answer)} stimmt die Größe, aber sieh dir das F an: Es ist nicht umgeklappt, also gehört kein Minuszeichen davor.`);
    /** Whoever does something else during a movement finds the plane at rest at once, and nothing goes on behind their back. */
    const expectNoMovement = when => page.expect(`${when}: the plane is at rest at once and stays there`, demo.isAtRest(), true);
    const choose = async (i, isMoving = false) => {
        await demo.choose(nameOf(i));
        round = i;
        if (isMoving) {
            await expectNoMovement(`round ${i + 1} chosen during a movement`);
        }
        await expectAtRest(`round ${i + 1} at the beginning`);
        await page.expect(`round ${i + 1} at the beginning: the field is empty`, demo.field(field), '');
        await page.expect(`round ${i + 1} at the beginning: nothing is refused`, demo.text('.refused'), '');
    };
    const say = async (answer, comment, text = String(answer)) => {
        await demo.type(field, text);
        await expectAtRest(`"${text}" in round ${round + 1}`, answer);
        await demo.press(move);
        await expectMoved(`"${text}" in round ${round + 1}, moved`, answer, comment);
    };

    // Without a number, nothing moves. What is not a number is answered as in every other field.
    await expectAtRest('at the beginning');
    const missing = pick('Write a number into the field first.', 'Schreib zuerst eine Zahl in das Feld.');
    await demo.press(move);
    await expectAtRest('moved without a number');
    await page.expect('what is said without a number', demo.text('.refused'), missing);
    const noNumber = text => pick(`“${text}” is not a number.`, `„${text}“ ist keine Zahl.`);
    const outside = pick('Only numbers from −99 to 99 fit here.', 'Hier passen nur Zahlen von −99 bis 99.');
    for (const [text, answer] of [['abc', noNumber('abc')], ['1000', outside], ['1/2', noNumber('1/2')], ['-', '']]) {
        await demo.type(field, text, false);
        await page.expect(`what is said about "${text}"`, demo.text('.refused'), answer);
        await expectAtRest(`"${text}" in the field`);
        await demo.press(move);
        await page.expect(`"${text}" cannot be tried, and the hint still fits`, demo.text('.refused'), answer || missing);
        await expectAtRest(`"${text}" tried`);
    }

    // Round 1. Whoever is right hears nothing about the calculation: with the wrong rule, 6 comes out as well.
    await say(5, isWrong(5));
    await page.expect('a number clears what was said before', demo.text('.refused'), '');
    await say(-6, hasMinus(-6), '\u22126');
    await say(6, isRight(6));

    // Again: from rest, and to the same end. Halfway, it is neither here nor there.
    await demo.press(move);
    await page.expect('the plane is on its way again', demo.hasShape('chalk', F.map(corner => moved(rounds[0], corner))), false);
    await expectMoved('round 1 for the second time', 6, isRight(6));
    await page.expect('round 1 for the second time: it stays there', () => demo.isAtRest(), true);

    // Another number in the middle of a movement: at rest at once, and nothing goes on behind the visitor's back.
    await demo.press(move);
    await demo.type(field, '1.5');
    await expectNoMovement('another number during the movement');
    await expectAtRest('another number during the movement', 1.5);
    await demo.press(move);
    await expectMoved('one and a half', 1.5, isWrong(1.5));
    await demo.type(field, '-2,5');
    await expectAtRest('with a comma', -2.5);
    await demo.press(move);
    await choose(1, true);

    // Round 2: plus instead of minus, the wrong sign, and then right, with the keyboard alone
    await say(1, isSum(1));
    await say(-3, hasMinus(-3));
    await demo.type(field, '3', false);
    await page.key('Enter');
    await page.settle();
    await expectMoved('round 2 with the Enter key', 3, isRight(3));
    await page.key('Tab');
    await page.settle();
    await page.expect('after the field comes the button', page.ask('focused'), move);

    // Round 3: the plane is turned over, with the longest sentences
    await choose(2);
    await say(3, lacksMinus(3));
    await say(5, isSum(5));
    await say(-3, isRight(-3));

    // Round 4: nothing is left
    await choose(3);
    await say(-4, isSum(-4));
    await say(4, isWrong(4));
    await say(0, isRight(0));

    // A solved round stays solved, and can be tried again.
    await choose(2);
    await say(-3, isRight(-3), '\u22123');
    await choose(1);

    // What was said about an empty field does not belong to the next round.
    await demo.press(move);
    await page.expect('round 2 moved without a number', demo.text('.refused'), missing);
    await choose(0);
}
