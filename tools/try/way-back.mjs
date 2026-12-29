// Chapter 7, "The way back": does everything that its text asks for, and looks whether it happens.
//
//   node tools/try/way-back.mjs http://localhost:5495/LinearAlgebra

import { F, moved, placeOf, REST, times, way, written, ZERO } from './matrices.mjs';
import { tryPage } from './try.mjs';

const [TURN_BACK, SLANT_BACK, NARROW, MIRROR] = [[[0, -1], [1, 0]], [[1, 0], [-1, 1]], [[0.5, 0], [0, 1]], [[-1, 0], [0, 1]]];
/** Both moves as one: the second one takes the two arrows from where the first one has left them. */
const both = (then, first) => first.map(arrow => moved(then, arrow));

await tryPage('way-back', async page => {
    await bringItHome(page);
    await whereFrom(page);
    await whoAsksWhom(page);

    // In the middle of a movement
    await page.experiment('came-from').press(page.pick('Back', 'Zurück'));
    await page.leave();
});

async function bringItHome(page) {
    const { pick } = page;
    const demo = page.experiment('undo');
    const [first, then, go] = [pick('First', 'Erst'), pick('Then', 'Dann'), pick('Go', 'Los')];
    const names = new Map([
        [TURN_BACK, pick('turn back', 'zurückdrehen')],
        [SLANT_BACK, pick('slant back', 'gerade ziehen')],
        [NARROW, pick('narrow', 'schmaler machen')],
        [MIRROR, pick('mirror', 'spiegeln')],
        [REST, pick('nothing', 'nichts')],
    ]);
    // Where the moves have taken a and b, worked out by hand
    const tasks = [
        { away: [[0, 1], [-1, 0]], story: pick('turn', 'drehen') },
        { away: [[2, 0], [2, 1]], story: pick('first slant, then widen', 'erst schräg ziehen, dann breiter machen') },
        { away: [[1, 1], [-1, 0]], story: pick('first turn, then slant', 'erst drehen, dann schräg ziehen') },
        { away: [[0, -1], [-1, 0]], story: pick('first mirror, then turn', 'erst spiegeln, dann drehen') },
    ];
    const solved = new Set();
    const taskName = task => `${task + 1}${solved.has(task) ? ' ✓' : ''}`;
    let [task, chosen] = [0, [REST, REST]];

    const expectPlane = async (when, pair) => {
        await demo.expectShape('chalk', F.map(corner => moved(pair, corner)));
        for (const [i, colour] of ['first', 'second'].entries()) {
            await demo.expectArrow(colour, ZERO, pair[i]);
            await demo.expectName('ab'[i], colour, pair[i]);
        }
        await demo.expectStreets(...pair);
    };
    /** The home can only be seen where nothing lies on it. */
    const expectHome = async () => {
        await demo.expectOutline('chalk-soft', F);
        await demo.expectLine('chalk-soft', [1, 0], [1, 1]);
        await demo.expectLine('chalk-soft', [0, 1], [1, 1]);
    };
    const expectChoices = async when => {
        for (const [i, question] of [first, then].entries()) {
            for (const [move, name] of names) {
                await page.expect(`${when}: "${question}: ${name}" is chosen`, demo.isChosen(`${question}: ${name}`), move === chosen[i]);
            }
        }
        for (const i of tasks.keys()) {
            await page.expect(`${when}: task ${taskName(i)} is chosen`, demo.isChosen(taskName(i)), i === task);
        }
        await page.expect(`${when}: what has happened`, demo.text('.caption'), pick(`This is what happened: ${tasks[task].story}.`, `Das ist passiert: ${tasks[task].story}.`));
    };
    const inARow = () => {
        const moves = chosen.filter(move => move !== REST).map(move => names.get(move));
        const text = moves.length === 1 ? moves[0]
            : pick(`first ${moves[0]}, then ${moves[0] === moves[1] ? `${moves[1]} again` : moves[1]}`, `erst ${moves[0]}, dann ${moves[0] === moves[1] ? 'noch einmal' : moves[1]}`);
        return text[0].toUpperCase() + text.slice(1);
    };
    /** The F is where the task has left it, at once and without anything that still moves. */
    const expectAway = async when => {
        await page.expect(`${when}: the F is back where it was at once and stays there`, demo.isAtRest(), true);
        await expectPlane(when, tasks[task].away);
        await expectChoices(when);
        await page.expect(`${when}: the sentence`, demo.sentence(), chosen.every(move => move === REST)
            ? pick('The dashed F is at home. Which moves bring the other one there?', 'Das gestrichelte F ist zu Hause. Welche Bewegungen bringen das andere dorthin?')
            : `${inARow()}. ${pick('Press “Go”, and watch the F.', 'Drück auf „Los“ und achte auf das F.')}`);
        await page.expect(`${when}: there is no hint`, demo.text('.refused'), '');
    };
    const expectEnd = async (when, end, result) => {
        await expectPlane(when, end);
        await page.expect(`${when}: it stays there`, () => demo.isAtRest(), true);
        await page.expect(`${when}: the sentence`, demo.sentence(), `${inARow()}: ${result}`);
        await expectChoices(when);
    };
    const choose = async (i, move) => {
        await demo.choose(`${[first, then][i]}: ${names.get(move)}`);
        chosen = chosen.map((other, k) => k === i ? move : other);
    };
    const chooseTask = async next => {
        await demo.choose(taskName(next));
        [task, chosen] = [next, [REST, REST]];
    };
    /** Between the two moves, the plane stops for a moment where the first one has taken it. */
    const expectStop = async () => {
        await demo.expectShape('chalk', F.map(corner => moved(both(chosen[0], tasks[task].away), corner)));
    };
    const home = pick('the F is home.', 'Das F ist zu Hause.');
    const wrongOrder = pick('both moves are right, but their order is not.', 'Beide Bewegungen stimmen, aber ihre Reihenfolge nicht.');
    const notYet = pick('the F is not home yet.', 'Das F ist noch nicht zu Hause.');
    const missing = pick('Choose a move first.', 'Wähl zuerst eine Bewegung.');

    // Without a move, nothing happens. The hint goes with the next choice, also with another task.
    await expectAway('at the beginning');
    await expectHome();
    await demo.press(go);
    await page.expect('without a move: the hint', demo.text('.refused'), missing);
    await page.expect('without a move: nothing moves', demo.isAtRest(), true);
    await expectPlane('without a move', tasks[0].away);
    await chooseTask(3);
    await expectAway('task 4');
    await expectHome();
    await demo.press(go);
    await page.expect('without a move in task 4: the hint', demo.text('.refused'), missing);
    await choose(0, NARROW);
    await expectAway('with a move after the hint');
    await chooseTask(0);
    await expectAway('back in task 1');

    // Task 1: one move is enough, first or second
    await choose(1, MIRROR);
    await demo.press(go);
    await expectEnd('only the square', [[0, 1], [1, 0]], pick('the square lies right, but the F does not.', 'Das Quadrat liegt richtig, das F aber nicht.'));
    await choose(1, TURN_BACK);
    await expectAway('another move after the end');
    await demo.press(go);
    solved.add(0);
    await expectEnd('task 1', REST, home);

    // Tasks 2 to 4: the right moves in the order in which the F was moved, and then the other way round
    for (const [next, one, other, wrongEnd] of [[1, NARROW, SLANT_BACK, [[1, 0], [0.5, 1]]], [2, SLANT_BACK, TURN_BACK, [[2, -1], [-1, 1]]], [3, TURN_BACK, MIRROR, [[-1, 0], [0, -1]]]]) {
        await chooseTask(next);
        await expectAway(`task ${next + 1}`);
        await choose(0, other);
        await choose(1, one);
        await expectAway(`task ${next + 1}, in the wrong order`);
        await demo.press(go);
        await expectStop();
        await expectEnd(`task ${next + 1}, in the wrong order`, wrongEnd, wrongOrder);
        await choose(0, one);
        await choose(1, other);
        await demo.press(go);
        await expectStop();
        solved.add(next);
        await expectEnd(`task ${next + 1}`, REST, home + (solved.size === 4 ? pick(' All four tasks are solved.', ' Alle vier Aufgaben sind gelöst.') : ''));
    }

    // Whatever is chosen in the middle of a movement: it stops at once. "Go" begins again from where the task has left the F.
    await chooseTask(1);
    await choose(0, TURN_BACK);
    await choose(1, TURN_BACK);
    await demo.press(go);
    await expectStop();
    await choose(1, MIRROR);
    await expectAway('another move during the movement');
    await demo.press(go);
    await chooseTask(2);
    await expectAway('another task during the movement');
    await choose(0, TURN_BACK);
    await choose(1, TURN_BACK);
    await demo.press(go);
    await expectStop();
    await demo.press(go);
    await expectStop();
    await expectEnd('pressed twice', [[-1, -1], [1, 0]], notYet);
}

async function whereFrom(page) {
    const { pick } = page;
    const demo = page.experiment('came-from');
    const ring = pick('place', 'Ort');
    const [back, move] = [pick('Back', 'Zurück'), pick('Move', 'Bewegen')];
    const [slanted, flat] = [pick('slanted', 'schräg'), pick('flat', 'flach')];
    const [MOVED, FLAT] = [[[1.5, 0.5], [-1, 1]], [[1, 0.5], [2, 1]]];
    const ANSWERS = [[0.5, -0.25], [0.5, 0.75]]; // where (1, 0) and (0, 1) come from
    const factor = number => number < 0 ? `(${written(page, number)})` : written(page, number);
    const found = [false, false];

    const expectBoxes = async (when, pair) => {
        const [theMove, wayBack] = [pick('The move', 'Die Bewegung'), pick('The way back', 'Der Weg zurück')];
        await page.expect(`${when}: the numbers of the move`, demo.numbersIn(`${theMove}. a`), pair.flat().map(number => written(page, number)));
        const known = ANSWERS.map((answer, i) => found[i] && pair === MOVED ? answer : null);
        const box = `${wayBack}. ${placeOf(page, [1, 0])}`;
        await page.expect(`${when}: the numbers of the way back`, demo.numbersIn(box), known.flatMap(answer => answer ? answer.map(number => written(page, number)) : ['?', '?']));
        const spoken = known.map((answer, i) => `${placeOf(page, REST[i])}: ${answer ? way(page, answer) : pick('unknown', 'unbekannt')}.`);
        await page.expect(`${when}: the way back for a screen reader`, demo.box(box), `${wayBack}. ${spoken.join(' ')}`);
    };
    /** The ring with its dashed arrows, on the plane while it is moved or at rest. "origin" is the address of the place. */
    const expectPlace = async (when, origin, pair) => {
        const place = moved(pair, origin);
        await page.expect(`${when}: the ring`, () => demo.ring(ring), { place, says: way(page, place), colour: 'result' });
        await demo.expectStreets(...pair);
        await page.expect(`${when}: there is a dot at the place`, () => demo.has('result', place, 0), true);
        await demo.expectName('a', 'first', ZERO, pair[0]);
        await demo.expectName('b', 'second', ZERO, pair[1]);
        const corner = times(origin[0], pair[0]);
        if (origin[0] > 1 || origin[0] < 0) {
            await demo.expectLine('first', origin[0] > 1 ? pair[0] : ZERO, corner);
        }
        if (origin[1] !== 0 && origin[0] !== 0) {
            await demo.expectLine('second', corner, place);
            await page.expect(`${when}: the arrow along b is dashed`, demo.isDashed('second', corner, place), true);
        }
    };
    const expectMoved = async (when, place, origin) => {
        await expectPlace(when, origin, MOVED);
        await page.expect(`${when}: a white dot where the place comes from`, () => demo.has('chalk', origin, 0), true);
        await expectBoxes(when, MOVED);
        const column = found.map((_, i) => REST[i].every((number, k) => number === place[k])).indexOf(true);
        await page.expect(`${when}: the sentence`, demo.sentence(), pick(
            `The address of ${placeOf(page, place)} in the moved grid is ${written(page, origin[0])} · a + ${factor(origin[1])} · b. So this place came from ${placeOf(page, origin)}.`,
            `Die Adresse von ${placeOf(page, place)} im bewegten Gitter ist ${written(page, origin[0])} · a + ${factor(origin[1])} · b. Dieser Ort kommt also von ${placeOf(page, origin)}.`)
            + (column < 0 ? '' : pick(` That is the ${['first', 'second'][column]} column of the way back.`, ` Das ist die ${['erste', 'zweite'][column]} Spalte des Wegs zurück.`)));
        await page.expect(`${when}: there is no hint`, demo.text('.refused'), '');
        await page.expect(`${when}: the plane that is chosen`, [await demo.isChosen(slanted), await demo.isChosen(flat)], [true, false]);
    };
    const expectBack = async (when, place, origin) => {
        await expectPlace(when, origin, REST);
        await expectBoxes(when, MOVED);
        await page.expect(`${when}: the sentence`, demo.sentence(), pick(
            `The plane is back at rest. The place that was at ${placeOf(page, place)} has gone back to ${placeOf(page, origin)}.`,
            `Die Ebene ist wieder in Ruhe. Der Ort, der bei ${placeOf(page, place)} war, ist wieder bei ${placeOf(page, origin)}.`));
        await page.expect(`${when}: the hint`, demo.text('.refused'), pick('Press “Move”, and you can drag the ring again.', 'Drück auf „Bewegen“, dann kannst du den Ring wieder ziehen.'));
    };
    const expectFlat = async (when, place, origins) => {
        await page.expect(`${when}: the plane is flat at once and stays there`, demo.isAtRest(), true);
        await page.expect(`${when}: the ring`, demo.ring(ring), { place, says: way(page, place), colour: 'result' });
        await demo.expectStreets(...FLAT);
        await expectBoxes(when, FLAT);
        await page.expect(`${when}: the plane that is chosen`, [await demo.isChosen(slanted), await demo.isChosen(flat)], [false, true]);
        const names = origins.map(origin => origin.every(number => number === 0) ? '0' : placeOf(page, origin));
        for (const [i, origin] of origins.entries()) {
            await page.expect(`${when}: a white dot at ${names[i]}`, demo.has('chalk', origin, 0), true);
        }
        const [left, right] = place.every(number => number === 0) ? [[-3, 1.5], [-1, 0.5]] : [[-2, 2], [-1, 1.5]];
        await page.expect(`${when}: a white line`, demo.hasLine('chalk', left, right), origins.length > 0);
        await page.expect(`${when}: the sentence`, demo.sentence(), origins.length > 0
            ? pick(`Endlessly many places have ended at ${placeOf(page, place)}: all those on the white line. Two of them are ${names.join(' and ')}.`,
                `Bei ${placeOf(page, place)} sind unendlich viele Orte gelandet: alle auf der weißen Linie. Zwei davon sind ${names.join(' und ')}.`)
            : pick(`No place has ended at ${placeOf(page, place)}. The whole plane lies on one line now.`, `Bei ${placeOf(page, place)} ist kein Ort gelandet. Die ganze Ebene liegt jetzt auf einer Geraden.`));
        await page.expect(`${when}: there is no hint`, demo.text('.refused'), '');
    };
    const noWayBack = pick('There is no way back: endlessly many places lie on each other, and nobody can tell them apart.',
        'Es gibt keinen Weg zurück: Unendlich viele Orte liegen aufeinander, und niemand kann sie unterscheiden.');

    // Back and there again. The ring goes along, and it cannot be dragged at rest.
    await expectMoved('at the beginning', [2, 2], [2, 1]);
    await demo.press(back);
    await demo.standStill(ring);
    await expectBack('back at rest', [2, 2], [2, 1]);
    await demo.drag(ring, [-1, 1]);
    await demo.keys(ring, 'ArrowLeft');
    await expectBack('dragged at rest', [2, 2], [2, 1]);
    await demo.press(move);
    await demo.standStill(ring);
    await expectMoved('moved again', [2, 2], [2, 1]);

    // The two columns of the way back
    await demo.drag(ring, [1, 0]);
    found[0] = true;
    await expectMoved('the first column', [1, 0], [0.5, -0.25]);
    await demo.drag(ring, [0, 1]);
    found[1] = true;
    await expectMoved('the second column', [0, 1], [0.5, 0.75]);
    await demo.press(back);
    await demo.standStill(ring);
    await expectBack('the second column at rest', [0, 1], [0.5, 0.75]);
    await demo.press(move);
    await demo.standStill(ring);
    await demo.keys(ring, 'ArrowLeft', 2);
    await demo.keys(ring, 'ArrowUp');
    await expectMoved('with the keys', [-2, 2], [0, 2]);
    await demo.drag(ring, [3, -2]);
    await expectMoved('in the corner', [3, -2], [0.5, -2.25]);

    // In the middle of a movement: the other way, another place, the other plane
    await demo.press(back);
    await demo.press(move);
    await demo.standStill(ring);
    await expectMoved('back and there at once', [3, -2], [0.5, -2.25]);
    await demo.press(back);
    await demo.standStill(ring);
    await demo.press(move);
    await demo.keys(ring, 'ArrowUp', 3);
    await page.expect('a key during the movement: it stops at once', demo.isAtRest(), true);
    await expectMoved('a key during the movement', [3, 1], [2, 0]);
    await demo.press(back);
    await demo.standStill(ring);
    await demo.press(move);
    await demo.drag(ring, [1, 1]);
    await page.expect('dragged during the movement: it stops at once', demo.isAtRest(), true);
    await expectMoved('dragged during the movement', [1, 1], [1, 0.5]);
    await demo.press(back);
    await demo.choose(flat);
    await expectFlat('the flat plane during the movement', [1, 1], []);

    // Flat: endlessly many, or none. The message about the way back goes with the next place, and with the other plane.
    await demo.press(back);
    await page.expect('no way back', demo.text('.refused'), noWayBack);
    await page.expect('no way back: nothing moves', demo.isAtRest(), true);
    await demo.drag(ring, [2, 1]);
    await expectFlat('on the line', [2, 1], [[2, 0], [0, 1]]);
    await demo.press(back);
    await page.expect('no way back from the line', demo.text('.refused'), noWayBack);
    await demo.drag(ring, [1, 2]);
    await expectFlat('beside the line', [1, 2], []);
    await page.expect('beside the line, there is no white dot', await demo.has('chalk', [2, 0], 3) || await demo.has('chalk', [0, 1], 3), false);
    await demo.press(back);
    await demo.choose(slanted);
    await expectMoved('no longer flat', [1, 2], [1.5, 1.25]);
}

async function whoAsksWhom(page) {
    const { pick } = page;
    const demo = page.experiment('pixels');
    const [twice, turned] = [pick('twice as wide and high', 'doppelt so breit und hoch'), pick('turned by 30°', 'um 30° gedreht')];
    const [send, ask] = [pick('Send every old pixel forwards', 'Jedes alte Pixel vorwärts schicken'), pick('Ask every new pixel where it came from', 'Jedes neue Pixel fragen, woher es kommt')];
    const draw = pick('Draw', 'Zeichnen');
    const [OLD, NEW] = [12, 24];
    const empty = Array.from({ length: NEW }, () => Array(NEW).fill(''));
    const old = await demo.squares('.old');
    let [isTurn, isAsking] = [false, false];

    /** The new picture, worked out without the program: the old one has its middle at 0, and so has the new one. */
    const expected = () => {
        const [cos, sin] = [Math.sqrt(3) / 2, 0.5];
        const there = ([x, y]) => isTurn ? [x * cos - y * sin, x * sin + y * cos] : [2 * x, 2 * y];
        const from = ([x, y]) => isTurn ? [x * cos + y * sin, y * cos - x * sin] : [x / 2, y / 2];
        const middle = (row, column, size) => [column + 0.5 - size / 2, size / 2 - row - 0.5];
        const at = ([x, y], size) => [size / 2 - 1 - Math.floor(y), size / 2 + Math.floor(x)];
        const answer = (row, column) => {
            const [r, c] = at(from(middle(row, column, NEW)), OLD);
            return old[r]?.[c] ?? '';
        };
        const picture = empty.map(row => [...row]);
        old.forEach((line, row) => line.forEach((colour, column) => {
            const [r, c] = at(there(middle(row, column, OLD)), NEW);
            picture[r][c] = colour;
        }));
        return picture.map((line, row) => line.map((colour, column) => isAsking ? answer(row, column) : colour || (answer(row, column) && 'hatched')));
    };
    /** The first squares that look different from what they should, or none. */
    const wrongSquares = async wanted => (await demo.squares('.new')).flatMap((line, row) => line.flatMap((look, column) =>
        look === wanted[row][column] ? [] : [`row ${row + 1}, column ${column + 1}: "${look}" instead of "${wanted[row][column]}"`])).slice(0, 3);
    const count = (picture, isRight) => picture.flat().filter(isRight).length;
    const expectEmpty = async when => {
        await page.expect(`${when}: the new picture is empty at once and stays empty`, demo.isAtRest(), true);
        await page.expect(`${when}: squares that are not empty`, wrongSquares(empty), []);
        await page.expect(`${when}: the sentence`, demo.sentence(), pick('The new picture is still empty. Press “Draw”.', 'Das neue Bild ist noch leer. Drück auf „Zeichnen“.'));
        for (const [name, isChosen] of [[twice, !isTurn], [turned, isTurn], [send, !isAsking], [ask, isAsking]]) {
            await page.expect(`${when}: "${name}" is chosen`, demo.isChosen(name), isChosen);
        }
    };
    const expectDrawn = async (when, filled, holes, sentence) => {
        await page.expect(`${when}: wrong squares in the new picture`, () => wrongSquares(expected()), []);
        const picture = await demo.squares('.new');
        await page.expect(`${when}: how many squares are filled`, count(picture, look => look.startsWith('#')), filled);
        await page.expect(`${when}: how many holes there are`, count(picture, look => look === 'hatched'), holes);
        await page.expect(`${when}: the sentence`, demo.sentence(), sentence);
        await page.expect(`${when}: it stays like this`, () => demo.isAtRest(), true);
    };
    const choose = async name => {
        await demo.choose(name);
        [isTurn, isAsking] = [name === turned || (isTurn && name !== twice), name === ask || (isAsking && name !== send)];
    };

    await page.expect('the old picture is complete', [old.length, count(old, look => look.startsWith('#'))], [OLD, OLD * OLD]);
    await expectEmpty('at the beginning');
    await demo.press(draw);
    await expectDrawn('sent, twice as large', 144, 432, pick(
        '144 pixels have been sent, and each has landed in a square of its own. The other 432 of the 576 squares are holes.',
        '144 Pixel wurden losgeschickt, und jedes ist in einem eigenen Kästchen gelandet. Die anderen 432 der 576 Kästchen sind Löcher.'));
    await choose(ask);
    await expectEmpty('the other way');
    await demo.press(draw);
    await expectDrawn('asked, twice as large', 576, 0, pick(
        'All 576 new pixels have asked. Each of them has got a colour, and there are no holes.',
        'Alle 576 neuen Pixel haben gefragt. Jedes hat eine Farbe bekommen, und es gibt keine Löcher.'));
    await choose(turned);
    await expectEmpty('the turn');
    await demo.press(draw);
    await expectDrawn('asked, turned', 144, 0, pick(
        'All 576 new pixels have asked. 144 have got a colour, and the others come from outside the old picture. There are no holes.',
        'Alle 576 neuen Pixel haben gefragt. 144 haben eine Farbe bekommen, die anderen kommen von außerhalb des alten Bildes. Es gibt keine Löcher.'));
    await choose(send);
    await demo.press(draw);
    const sent = pick('144 pixels have been sent, but only 136 squares have been hit, 8 of them twice. 16 holes are left inside the picture.',
        '144 Pixel wurden losgeschickt, aber nur 136 Kästchen getroffen, 8 davon doppelt. Im Bild bleiben 16 Löcher.');
    await expectDrawn('sent, turned', 136, 16, sent);

    // In the middle of a drawing: from the beginning again, or something else, and then nothing goes on
    await demo.press(draw);
    await demo.press(draw);
    await expectDrawn('pressed twice', 136, 16, sent);
    await demo.press(draw);
    await choose(ask);
    await expectEmpty('the other way during the drawing');
    await demo.press(draw);
    await choose(twice);
    await expectEmpty('another move during the drawing');
}
