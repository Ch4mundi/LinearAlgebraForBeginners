// Chapter 5, "One move after the other": does everything that its text asks for, and looks whether it happens.
//
//   node tools/try/in-a-row.mjs http://localhost:5495/LinearAlgebra

import { F, moved, placeOf, REST, times, way, written, ZERO } from './matrices.mjs';
import { tryPage } from './try.mjs';

const [TURN, SLANT, MIRROR, WIDEN, TURN_AND_ENLARGE] = [[[0, 1], [-1, 0]], [[1, 0], [1, 1]], [[-1, 0], [0, 1]], [[2, 0], [0, 1]], [[1, 1], [-1, 1]]];
/** Both moves as one: the second one takes the two arrows from where the first one has left them. */
const both = (then, first) => first.map(arrow => moved(then, arrow));
const isSamePlace = (one, other) => one.every((number, i) => number === other[i]);
/** Whether two arrows run so close to each other that one of them hides parts of the other. */
const isOver = (one, other) => one[0] * other[0] + one[1] * other[1] > 0.8 * Math.hypot(...one) * Math.hypot(...other);
/** Whether an arrow ends in the square between two others, so that it lies on the F. */
const isInside = ([x, y], [a, b]) => {
    const area = a[0] * b[1] - a[1] * b[0];
    return [(x * b[1] - y * b[0]) / area, (a[0] * y - a[1] * x) / area].every(share => share > -0.1 && share < 1.1);
};

await tryPage('in-a-row', async page => {
    const names = new Map([
        [TURN, page.pick('turn', 'drehen')],
        [SLANT, page.pick('slant', 'schräg ziehen')],
        [MIRROR, page.pick('mirror', 'spiegeln')],
        [WIDEN, page.pick('widen', 'breiter machen')],
        [TURN_AND_ENLARGE, page.pick('turn and enlarge', 'drehen und vergrößern')],
    ]);
    await whichOneFirst(page, names);
    await twoBecomeOne(page, names);
    await fillIn(page);

    // In the middle of a movement
    await page.experiment('order').press(page.pick('Go', 'Los'));
    await page.leave();
});

async function whichOneFirst(page, names) {
    const { pick } = page;
    const demo = page.experiment('order');
    const [go, exchange, showOther] = [pick('Go', 'Los'), pick('Exchange', 'Tauschen'), pick('Show the other order as well', 'Zeig auch die andere Reihenfolge')];
    let [first, then, isOtherShown] = [TURN, MIRROR, false];

    /** The arrows with their names, the grid and the F where they belong, and the dashed F of the other order, or none. */
    const expectPlane = async (when, pair) => {
        const other = both(first, then);
        await demo.expectShape('chalk', F.map(corner => moved(pair, corner)));
        for (const [i, colour] of ['first', 'second'].entries()) {
            await demo.expectArrow(colour, ZERO, pair[i]);
            await demo.expectName('ab'[i], colour, pair[i]);
        }
        await demo.expectStreets(...pair);
        const outline = F.map(corner => moved(other, corner));
        if (isOtherShown && !other.every((arrow, i) => isSamePlace(arrow, pair[i]))) {
            await demo.expectOutline('chalk-soft', outline);
        } else {
            await page.expect(`${when}: there is no dashed F`, demo.hasOutline('chalk-soft', outline), false);
        }
    };
    const isChosen = async when => {
        for (const [question, move] of [[pick('First', 'Erst'), first], [pick('Then', 'Dann'), then]]) {
            for (const other of [TURN, SLANT, MIRROR, WIDEN]) {
                await page.expect(`${when}: "${question}: ${names.get(other)}" is chosen`, demo.isChosen(`${question}: ${names.get(other)}`), other === move);
            }
        }
    };
    const order = () => {
        const second = first === then ? pick(`${names.get(then)} again`, 'noch einmal') : names.get(then);
        return pick(`First ${names.get(first)}, then ${second}`, `Erst ${names.get(first)}, dann ${second}`);
    };
    const expectAtRest = async when => {
        await page.expect(`${when}: the plane is at rest at once and stays there`, demo.isAtRest(), true);
        await expectPlane(when, REST);
        await isChosen(when);
        const other = !isOtherShown ? '' : first === then
            ? pick(' Both moves are the same, so there is only one order.', ' Beide Bewegungen sind gleich, also gibt es nur eine Reihenfolge.')
            : pick(' The dashed F shows where the other order ends.', ' Das gestrichelte F zeigt, wo die andere Reihenfolge endet.');
        await page.expect(`${when}: the sentence`, demo.sentence(), `${order()}. ${pick('Press “Go”, and watch the F.', 'Drück auf „Los“ und achte auf das F.')}${other}`);
    };
    const expectEnd = async (when, end, aboutTheOther = '') => {
        await expectPlane(when, end);
        await page.expect(`${when}: the sentence`, demo.sentence(), pick(
            `${order()}: the arrow a ends at ${placeOf(page, end[0])}, and the arrow b at ${placeOf(page, end[1])}.`,
            `${order()}: Der Pfeil a endet bei ${placeOf(page, end[0])}, der Pfeil b bei ${placeOf(page, end[1])}.`) + aboutTheOther);
        await page.expect(`${when}: it stays there`, () => demo.isAtRest(), true);
    };
    /** Between the two moves, the plane stops for a moment where the first one has taken it. */
    const expectStop = async () => {
        await demo.expectShape('chalk', F.map(corner => moved(first, corner)));
        await page.expect('the plane is still on its way', demo.hasShape('chalk', F.map(corner => moved(both(then, first), corner))), false);
    };
    const choose = async (question, move) => {
        await demo.choose(`${question === 0 ? pick('First', 'Erst') : pick('Then', 'Dann')}: ${names.get(move)}`);
        [first, then] = question === 0 ? [move, then] : [first, move];
    };
    const elsewhere = pick(' The other order ends elsewhere, where the dashed F is.', ' Die andere Reihenfolge endet woanders, beim gestrichelten F.');
    const same = pick(' The other order ends there, too. For these two, the order does not matter.',
        ' Andersherum enden sie genau dort. Bei diesen beiden ist die Reihenfolge egal.');
    const noOther = pick(' Both moves are the same, so there is only one order.', ' Beide Bewegungen sind gleich, also gibt es nur eine Reihenfolge.');

    // The sheet of paper: the corners of its F were worked out by hand
    await expectAtRest('at the beginning');
    await demo.press(go);
    await expectStop();
    await expectEnd('first turn, then mirror', [[0, 1], [1, 0]]);
    await demo.choose(showOther);
    isOtherShown = true;
    await expectEnd('with the other order', [[0, 1], [1, 0]], elsewhere);
    await demo.press(exchange);
    [first, then] = [then, first];
    await expectAtRest('exchanged');
    await demo.press(go);
    await expectStop();
    await expectEnd('first mirror, then turn', [[0, -1], [-1, 0]], elsewhere);

    // The only pair for which the order does not matter, in both orders
    await choose(1, WIDEN);
    await expectAtRest('mirror and widen');
    await demo.press(go);
    await expectEnd('first mirror, then widen', [[-2, 0], [0, 1]], same);
    await demo.press(exchange);
    [first, then] = [then, first];
    await demo.press(go);
    await expectStop();
    await expectEnd('first widen, then mirror', [[-2, 0], [0, 1]], same);

    // Twice the same, with the largest number of all
    await choose(1, WIDEN);
    await expectAtRest('twice the same');
    await demo.press(go);
    await expectEnd('widen twice', [[4, 0], [0, 1]], noOther);
    await demo.choose(showOther);
    isOtherShown = false;
    await expectEnd('widen twice, without the other order', [[4, 0], [0, 1]], noOther);

    // The example of the text. "Go" begins again from rest, and another choice during a movement puts the plane back to rest at once.
    await choose(0, SLANT);
    await choose(1, TURN);
    await demo.press(go);
    await expectEnd('first slant, then turn', [[0, 1], [-1, 1]]);
    await demo.press(go);
    await expectStop();
    await choose(1, MIRROR);
    await expectAtRest('another choice during the movement');
    await choose(0, TURN);
    await choose(1, SLANT);
    await demo.choose(showOther);
    isOtherShown = true;
    await expectAtRest('turn and slant, with the other order');
    await demo.press(go);
    await expectEnd('first turn, then slant', [[1, 1], [-1, 0]], elsewhere);
}

async function twoBecomeOne(page, names) {
    const { pick } = page;
    const demo = page.experiment('both-in-one');
    const tips = [pick('tip of a', 'Spitze von a'), pick('tip of b', 'Spitze von b')];
    const show = pick('Show both moves', 'Beide Bewegungen zeigen');
    const box = name => `${name}. ${pick('first column', 'erste Spalte')}`;
    const factor = number => number < 0 ? `(${written(page, number)})` : written(page, number);
    let [first, then, column] = [SLANT, TURN, 1];

    const expectBoth = async (when, isBack = false) => {
        const end = both(then, first);
        await demo.expectStreets(...end);
        if (first.every(arrow => !isInside(arrow, end) || end.some(other => isSamePlace(other, arrow)))) {
            await demo.expectShape('chalk', F.map(corner => moved(end, corner)));
        }
        const arrows = [...end.entries(), ...first.entries()].map(([i, place], k) => ({ name: `${k < 2 ? 'B·' : ''}${'ab'[i]}`, place, colour: ['first', 'second'][i], isFaint: k >= 2 }));
        for (const arrow of arrows) {
            const { name, place, colour, isFaint } = arrow;
            const same = arrows.filter(other => isSamePlace(other.place, place)); // they share one name: "B·a = b"
            await demo.expectName(same.map(other => other.name).join(' = '), same.at(-1).colour, place);
            if (!arrows.some(other => other !== arrow && isOver(other.place, place))) {
                if (!arrows.some(other => other !== arrow && other.colour === colour && isOver(other.place, times(-1, place)))) { // there, one arrow ends where the other one begins
                    await demo.expectArrow(colour, ZERO, place);
                }
                await page.expect(`${when}: the arrow ${name} is dashed`, demo.isDashed(colour, ZERO, place), isFaint);
            }
        }
        for (const [i, colour] of ['first', 'second'].entries()) {
            await page.expect(`${when}: the ring "${tips[i]}"`, () => demo.ring(tips[i]), { place: first[i], says: way(page, first[i]), colour });
        }
        for (const [name, pair] of [['B', then], ['A', first], ['B · A', end]]) {
            await page.expect(`${when}: the numbers of ${name}`, demo.numbersIn(box(name)), pair.flat().map(number => written(page, number)));
            await page.expect(`${when}: ${name} for a screen reader`, demo.box(box(name)),
                `${box(name)}: ${way(page, pair[0])}. ${pick('second column', 'zweite Spalte')}: ${way(page, pair[1])}.`);
        }
        const [x, y] = first[column];
        const line = i => `${written(page, x)} · ${factor(then[0][i])} + ${factor(y)} · ${factor(then[1][i])} = ${written(page, end[column][i])}`;
        await page.expect(`${when}: the sentence`, demo.sentence(), pick(
            `B takes ${'ab'[column]} to ${written(page, x)} · first column + ${factor(y)} · second column. To the right: ${line(0)}. Up: ${line(1)}.`,
            `B bringt ${'ab'[column]} zu ${written(page, x)} · erste Spalte + ${factor(y)} · zweite Spalte. Nach rechts: ${line(0)}. Nach oben: ${line(1)}.`)
            + (isBack ? pick(' Everything is back at rest: B has undone A.', ' Alles ist wieder in Ruhe: B hat A rückgängig gemacht.') : ''));
        for (const i of [0, 1]) {
            await page.expect(`${when}: the calculation for ${'ab'[i]} is chosen`, demo.isChosen('ab'[i]), i === column);
        }
        for (const [move, name] of names) {
            await page.expect(`${when}: "${name}" is chosen`, demo.isChosen(name), move === then);
        }
    };
    const drag = async (i, place) => {
        await demo.drag(tips[i], place);
        first = first.map((arrow, k) => k === i ? place : arrow);
        column = i;
    };
    const choose = async move => {
        await demo.choose(names.get(move));
        then = move;
    };

    // The example of the text
    await expectBoth('at the beginning');
    await page.expect('the example of the text', demo.numbersIn(box('B · A')), ['0', '1', '−1', '1']);

    // From rest over the dashed arrows to where everything was already
    await demo.press(show);
    await demo.expectShape('chalk', F.map(corner => moved(first, corner)));
    await page.expect('the solid arrows are still on their way', demo.hasShape('chalk', F.map(corner => moved(both(then, first), corner))), false);
    await expectBoth('after both moves');
    await page.expect('after both moves: it stays there', () => demo.isAtRest(), true);

    // Another b, the calculation for a, and a move that takes one of the arrows nowhere else
    await drag(1, [0.5, 1]);
    await expectBoth('with another b');
    await demo.choose('a');
    column = 0;
    await expectBoth('the calculation for a');
    await choose(SLANT);
    await expectBoth('with a slant, a stays');
    await choose(TURN_AND_ENLARGE);
    await expectBoth('with turn and enlarge');

    // Each second move has exactly one first move that it undoes. One step before, nothing is said about it.
    await drag(0, [0.5, -0.5]);
    await expectBoth('one arrow of two is back at rest');
    await demo.keys(tips[1], 'ArrowDown');
    first = [[0.5, -0.5], [0.5, 0.5]];
    column = 1;
    await expectBoth('turn and enlarge undone', true);
    await demo.press(show);
    await demo.expectShape('chalk', F.map(corner => moved(first, corner)));
    await expectBoth('turn and enlarge undone, after both moves', true);
    await choose(TURN);
    await drag(0, [0, -1]);
    await drag(1, [1, 0]);
    await expectBoth('the turn undone', true);
    await choose(MIRROR);
    await drag(1, [0, 1]);
    await drag(0, [-1, 0]);
    await expectBoth('the mirror undoes itself', true);
    await choose(WIDEN);
    await expectBoth('widened, and mirrored before');
    await drag(0, [0.5, 0]);
    await expectBoth('widening undone', true);

    // In the middle of a movement, another arrow: everything is at its end at once and stays there.
    await demo.press(show);
    await demo.keys(tips[0], 'ArrowDown', 2);
    first = [[0.5, -1], [0, 1]];
    column = 0;
    await page.expect('another arrow during the movement: it is at its end at once', demo.isAtRest(), true);
    await expectBoth('another arrow during the movement');

    // Its longest calculations
    await choose(TURN_AND_ENLARGE);
    await drag(0, [-1.5, -1.5]);
    await expectBoth('with many minus signs');
}

async function fillIn(page) {
    const { pick } = page;
    const demo = page.experiment('rows-columns');
    const fields = [pick('Upper left', 'Links oben'), pick('Lower left', 'Links unten'), pick('Upper right', 'Rechts oben'), pick('Lower right', 'Rechts unten')];
    const rows = [pick('the upper row', 'Die obere Zeile'), pick('the lower row', 'Die untere Zeile')];
    const columns = [pick('the first column', 'die erste Spalte'), pick('the second column', 'die zweite Spalte')];
    const box = name => `${name}. ${pick('first column', 'erste Spalte')}`;
    const showHow = pick('Show me how', 'Zeig mir, wie');
    const isRight = number => pick(`Your ${written(page, number)} is right.`, `Deine ${written(page, number)} stimmt.`);
    const isWrong = number => pick(`Your ${written(page, number)} is not right.`, `Deine ${written(page, number)} stimmt nicht.`);
    const allRight = pick('All four are right.', 'Alle vier stimmen.');
    const isExchanged = pick('This is A · B: first B, then A.', 'Das ist A · B: erst B, dann A.');
    // By columns, like everything here
    const tasks = [
        { B: [[1, 1], [-1, 1]], A: [[1, 0], [1, 1]] },
        { B: [[1, -1], [2, 1]], A: [[2, 0], [1, 1]] },
        { B: [[1, -1], [-2, 3]], A: [[3, 1], [2, 1]] },
    ];
    const solved = new Set();
    const nameOf = task => `${task + 1}${solved.has(task) ? ' ✓' : ''}`;
    let [task, numbers] = [0, [null, null, null, null]];

    const calculation = i => {
        const { B, A } = tasks[task];
        const [row, [x, y]] = [i % 2, A[i >> 1]];
        const [left, right] = [B[0][row], B[1][row]];
        const factor = number => number < 0 ? `(${written(page, number)})` : written(page, number);
        return `${written(page, left)} · ${factor(x)} + ${factor(right)} · ${factor(y)} = ${written(page, left * x + right * y)}.`;
    };
    /** What is marked, what stands in the fields with its signs, and the sentence. */
    const expectField = async (when, i, ...more) => {
        const { B, A } = tasks[task];
        const product = both(B, A).flat();
        await page.expect(`${when}: the numbers of B in the frame`, demo.framed(box('B')), [B[0][i % 2], B[1][i % 2]].map(number => written(page, number)));
        await page.expect(`${when}: the numbers of A in the frame`, demo.framed(box('A')), A[i >> 1].map(number => written(page, number)));
        for (const [k, field] of fields.entries()) {
            await page.expect(`${when}: the sign at "${field}"`, demo.sign(field), numbers[k] === null ? '' : numbers[k] === product[k] ? '✓' : '✗');
        }
        await page.expect(`${when}: the sentence`, demo.sentence(),
            [pick(`${fields[i]}: ${rows[i % 2]} of B meets ${columns[i >> 1]} of A.`, `${fields[i]}: ${rows[i % 2]} von B trifft auf ${columns[i >> 1]} von A.`), ...more].join(' '));
        for (const other of tasks.keys()) {
            await page.expect(`${when}: exercise ${other + 1} is chosen`, demo.isChosen(nameOf(other)), other === task);
        }
    };
    const fill = async (i, number) => {
        await demo.type(fields[i], number === null ? '' : String(number));
        numbers = numbers.map((old, k) => k === i ? number : old);
    };
    const choose = async other => {
        await demo.choose(nameOf(other));
        [task, numbers] = [other, [null, null, null, null]];
        await expectField(`exercise ${other + 1} at the beginning`, 0);
        await page.expect(`exercise ${other + 1} at the beginning: nothing is refused`, demo.text('.refused'), '');
        for (const field of fields) {
            await page.expect(`exercise ${other + 1} at the beginning: "${field}" is empty`, demo.field(field), '');
        }
    };

    // Exercise 1, with help and with a mistake
    await expectField('exercise 1 at the beginning', 0);
    await demo.press(showHow);
    await expectField('shown how', 0, calculation(0));
    await fill(0, 1);
    await expectField('upper left', 0, calculation(0), isRight(1));
    await fill(1, 1);
    await expectField('lower left', 1, isRight(1));
    await fill(2, 2);
    await expectField('upper right, wrong', 2, isWrong(2));
    await demo.press(showHow);
    await expectField('upper right, shown how', 2, calculation(2), isWrong(2));
    await fill(2, 0);
    await expectField('upper right', 2, calculation(2), isRight(0));
    await fill(3, 2);
    solved.add(0);
    await expectField('exercise 1 solved', 3, isRight(2), allRight);

    // On purpose A · B: 2, 1 and 0, 1
    for (const i of fields.keys()) {
        await fill(i, null);
    }
    await expectField('emptied', 3);
    await fill(0, 2);
    await fill(1, 1);
    await fill(2, 0);
    await expectField('almost A · B', 2, isRight(0));
    await fill(3, 1);
    await expectField('A · B', 3, isWrong(1), isExchanged);

    // Exercise 2 with the keyboard alone: from its number into the first field, and from there on with the Tab key.
    await choose(1);
    const answers = both(tasks[1].B, tasks[1].A).flat(); // 2, −2 and 3, 0
    for (const [i, number] of answers.entries()) {
        if (i === 3) {
            await expectField('exercise 2, all but one', 2, isRight(answers[2]));
        }
        await page.key('Tab');
        await page.settle();
        await page.expect('the Tab key goes from field to field', page.ask('focused'), fields[i]);
        await expectField(`in the field "${fields[i]}"`, i);
        for (const letter of String(number)) {
            await page.key(letter);
        }
        await page.settle();
        numbers = numbers.map((old, k) => k === i ? number : old);
        if (i === 3) {
            solved.add(1);
        }
        await expectField(`with the keyboard: ${fields[i]}`, i, isRight(number), ...i === 3 ? [allRight] : []);
    }
    await page.key('Tab');
    await page.settle();
    await page.expect('after the last field comes the button', page.ask('focused'), showHow);
    await page.key(' ');
    await page.settle();
    await expectField('the button with the keyboard', 3, calculation(3), isRight(0), allRight);

    // What does not count must not stay in a field of the next exercise.
    await demo.type(fields[2], '100', false);
    numbers[2] = null;
    await expectField('a number that is too large', 2);
    await page.expect('what is said about a number that is too large', demo.text('.refused'), pick('Only numbers from −99 to 99 fit here.', 'Hier passen nur Zahlen von −99 bis 99.'));

    // Exercise 3: everything is back at rest. What is not a number, or an unfinished one, is no answer.
    await choose(2);
    await demo.type(fields[0], 'x', false);
    await page.expect('what is said about a text', demo.text('.refused'), pick('“x” is not a number.', '„x“ ist keine Zahl.'));
    await expectField('a text is no answer', 0);
    await demo.type(fields[0], '-', false);
    await page.expect('nothing is said about a minus sign alone', demo.text('.refused'), '');
    const last = pick('All four are right: B brings everything back to rest.', 'Alle vier stimmen: B bringt alles wieder in Ruhe.');
    for (const [i, number] of [1, 0, 0, 1].entries()) {
        await fill(i, number);
        if (i === 3) {
            solved.add(2);
        }
        await expectField(`exercise 3: ${fields[i]}`, i, isRight(number), ...i === 3 ? [last] : []);
    }

    // A solved exercise stays solved.
    await choose(0);
}
