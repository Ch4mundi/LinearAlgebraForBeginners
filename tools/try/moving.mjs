// Chapter 4, "Moving the whole plane": does everything that its text asks for, and looks whether it happens.
//
//   node tools/try/moving.mjs http://localhost:5495/LinearAlgebra

import { tryPage } from './try.mjs';

const ZERO = [0, 0];
const REST = [[1, 0], [0, 1]];
/** The corners of the letter F at rest, as in Figure.cs. */
const F = [[0.2, 0.1], [0.4, 0.1], [0.4, 0.4], [0.7, 0.4], [0.7, 0.56], [0.4, 0.56], [0.4, 0.74], [0.8, 0.74], [0.8, 0.9], [0.2, 0.9]];
const SQUARE = [[0, 0], [1, 0], [1, 1], [0, 1]];

const plus = ([x1, y1], [x2, y2]) => [x1 + x2, y1 + y2];
const times = (factor, [x, y]) => [factor * x, factor * y];
/** Where two arrows take a place: as many times a and b as it was steps to the right and up. */
const moved = ([a, b], [x, y]) => plus(times(x, a), times(y, b));
/** A number as it is written on the page. */
const written = (page, number) => String(number).replace('-', '\u2212').replace('.', page.pick('.', ','));
/** The numbers in the box, column by column below their names. */
const inColumns = (page, [a, b]) => ['a', ...a.map(number => written(page, number)), 'b', ...b.map(number => written(page, number))].join(' ');
const placeOf = (page, [x, y]) => `(${written(page, x)}${page.pick(',', ' |')} ${written(page, y)})`;
/** An arrow as a screen reader says it: "2 to the right, 1 down". */
const way = (page, [x, y]) => {
    const size = value => written(page, Math.abs(value));
    return `${size(x)} ${x < 0 ? page.pick('to the left', 'nach links') : page.pick('to the right', 'nach rechts')}, ${size(y)} ${y < 0 ? page.pick('down', 'nach unten') : page.pick('up', 'nach oben')}`;
};

await tryPage('moving', async page => {
    await takeAlong(page);
    await whichMove(page);
    await whereTo(page);

    // In the middle of a movement
    await page.experiment('where-to').press(page.pick('Move', 'Bewegen'));
    await page.leave();
});

/** The rings, the arrows with their names, the grid, the square and the F: all of it has to follow the same two arrows. */
async function expectMoved(page, demo, when, pair) {
    const tips = [page.pick('tip of a', 'Spitze von a'), page.pick('tip of b', 'Spitze von b')];
    const isFlat = Math.abs(pair[0][0] * pair[1][1] - pair[0][1] * pair[1][0]) < 1e-9;
    for (const [i, colour] of ['first', 'second'].entries()) {
        await page.expect(`${when}: the ring "${tips[i]}"`, () => demo.ring(tips[i]), { place: pair[i], says: way(page, pair[i]), colour });
        if (!isFlat) {
            await demo.expectArrow(colour, ZERO, pair[i]);
            await demo.expectName('ab'[i], colour, pair[i]);
        }
    }
    await demo.expectStreets(...pair);
    if (!isFlat) {
        await demo.expectShape('chalk', F.map(corner => moved(pair, corner)));
        const corner = plus(...pair);
        if (Math.abs(corner[0]) < 4 && Math.abs(corner[1]) < 3) {
            await demo.expectLine('result', pair[0], corner);
            await demo.expectLine('result', pair[1], corner);
        }
    }
}

async function takeAlong(page) {
    const { pick } = page;
    const demo = page.experiment('take-along');
    const [tipOfA, tipOfB] = [pick('tip of a', 'Spitze von a'), pick('tip of b', 'Spitze von b')];
    const fields = ['a', 'b'].flatMap(name => [`${name}, ${pick('to the right', 'nach rechts')}`, `${name}, ${pick('up', 'nach oben')}`]);

    const expectPlane = async (when, a, b, more = '') => {
        await expectMoved(page, demo, when, [a, b]);
        await page.expect(`${when}: the four numbers`, demo.numbers(...fields), [...a, ...b]);
        const [endOfA, endOfB] = [a, b].map(end => end.some(number => number !== 0) ? placeOf(page, end) : '0');
        await page.expect(`${when}: the sentence`, demo.sentence(),
            `${pick(`The arrow a ends at ${endOfA}, and the arrow b at ${endOfB}.`, `Der Pfeil a endet bei ${endOfA}, der Pfeil b bei ${endOfB}.`)}${more}`);
    };
    const atRest = pick(' The plane is at rest.', ' Die Ebene ist in Ruhe.');
    const isFlat = pick(' The plane is flat: everything lies on one line.', ' Die Ebene ist flach: Alles liegt auf einer Geraden.');
    const isAtZero = pick(' The plane is flat: everything has ended up at 0.', ' Die Ebene ist flach: Alles ist bei 0 gelandet.');

    await expectPlane('at the beginning', ...REST, atRest);

    // Only a: the line of b stays.
    await demo.drag(tipOfA, [1.5, 0.5]);
    await expectPlane('with another a', [1.5, 0.5], [0, 1]);
    await demo.drag(tipOfB, [-0.5, 1]);
    await expectPlane('with the arrows of the start page', [1.5, 0.5], [-0.5, 1]);
    await demo.drag(tipOfA, [-1, -2]);
    await demo.drag(tipOfB, [2, -1.5]);
    await expectPlane('as wildly as you like', [-1, -2], [2, -1.5]);

    // Flat in several ways
    await demo.drag(tipOfA, [-2, 1.5]);
    await expectPlane('flat, in opposite directions', [-2, 1.5], [2, -1.5], isFlat);
    await demo.drag(tipOfB, [0, 0]);
    await expectPlane('flat, with b at 0', [-2, 1.5], ZERO, isFlat);
    await demo.drag(tipOfA, [0.5, 1]);
    await demo.drag(tipOfA, [0, 0]);
    await page.expect('both at 0: the sentence', demo.sentence(), pick('The arrow a ends at 0, and the arrow b at 0.', 'Der Pfeil a endet bei 0, der Pfeil b bei 0.') + isAtZero);

    // Keys, and numbers with the keyboard
    await demo.press(pick('Back to rest', 'Zurück zur Ruhe'));
    await expectPlane('back at rest', ...REST, atRest);
    await demo.keys(tipOfA, 'ArrowRight', 2);
    await demo.keys(tipOfB, 'ArrowUp');
    await demo.keys(tipOfB, 'ArrowLeft', 5);
    await expectPlane('after the keys', [2, 0], [-2.5, 1.5]);
    await demo.type(fields[1], pick('-2.5', '-2,5'));
    await demo.type(fields[2], '3');
    await demo.type(fields[3], pick('-2.5', '-2,5'));
    await expectPlane('after typing, and its longest sentence without the word flat', [2, -2.5], [3, -2.5]);
    await demo.type(fields[0], '3');
    await expectPlane('both arrows at the same place', [3, -2.5], [3, -2.5], isFlat);
    await demo.type(fields[0], '4', false);
    await page.expect('what is said about a number that is too large', async () => (await demo.text('.refused')).length > 10, true);
    await demo.press(pick('Back to rest', 'Zurück zur Ruhe'));
    await expectPlane('at rest again', ...REST, atRest);
}

async function whichMove(page) {
    const { pick } = page;
    const demo = page.experiment('copy');
    const tips = [pick('tip of a', 'Spitze von a'), pick('tip of b', 'Spitze von b')];
    const goals = [[[2, 0], [0, 2]], [[0, 1], [-1, 0]], [[-1, 0], [0, 1]], [[1, 0], [1, 1]], [[1.5, 0.5], [-0.5, 1]]];
    const reached = new Set();
    const nameOf = goal => `${goal + 1}${reached.has(goal) ? ' ✓' : ''}`;
    let chosen = 0;
    let tipsAt = REST;
    const isAt = (i, place) => tipsAt[i].every((number, k) => number === place[k]);

    const beginning = pick(
        'Drag both arrows until your square and your F lie exactly on the dashed ones.',
        'Zieh an beiden Pfeilen, bis dein Quadrat und dein F genau auf den gestrichelten liegen.');
    const notYet = pick('The square does not lie right yet.', 'Das Quadrat liegt noch nicht richtig.');
    const onlyTheSquare = pick('The square lies right, but the F does not.', 'Das Quadrat liegt richtig, das F aber nicht.');
    const names = [
        pick('You have stretched the plane: everything is twice as wide and twice as high.', 'Du hast die Ebene gestreckt: Alles ist doppelt so breit und doppelt so hoch.'),
        pick('You have turned the plane: it was a quarter turn to the left.', 'Du hast die Ebene gedreht: Das war eine Vierteldrehung nach links.'),
        pick('You have mirrored the plane: left and right have changed places.', 'Du hast die Ebene gespiegelt: Links und rechts haben die Plätze getauscht.'),
        pick('You have slanted the plane: the lower side of the square has stayed, the upper one has slid to the right.',
            'Du hast die Ebene schräg gezogen: Die untere Seite des Quadrats ist geblieben, die obere nach rechts gerutscht.'),
        pick('This move has no name of its own, but its four numbers say all about it.', 'Diese Bewegung hat keinen eigenen Namen, aber ihre vier Zahlen sagen alles über sie.'),
    ];
    const fits = pick('Everything fits. ', 'Alles passt. ');
    const fitsAll = pick('Everything fits, and that makes all five. ', 'Alles passt, und alle fünf sind geschafft. ');

    const expectCopy = async (when, pair, sentence) => {
        await expectMoved(page, demo, when, pair);
        const caption = pick('Where your arrows end', 'Wo deine Pfeile enden');
        await page.expect(`${when}: the four numbers for a screen reader`, demo.box(`${caption}. a`), `${caption}. a: ${way(page, pair[0])}. b: ${way(page, pair[1])}.`);
        await page.expect(`${when}: the four numbers`, demo.text('.columns'), inColumns(page, pair));
        await page.expect(`${when}: the sentence`, demo.sentence(), sentence);
        for (const goal of goals.keys()) { // a tick at each goal that has been reached, and at no other
            await page.expect(`${when}: goal ${goal + 1} is chosen`, demo.isChosen(nameOf(goal)), goal === chosen);
        }
    };
    /** The dashed square and F, as far as nothing lies on them. */
    const expectOutline = async pair => {
        await demo.expectOutline('chalk-soft', F.map(corner => moved(goals[chosen], corner)));
        for (const [i, corner] of SQUARE.entries()) {
            const [from, to] = [corner, SQUARE[(i + 1) % 4]].map(place => moved(goals[chosen], place));
            const isBelowAnArrow = [from, to].some(end => end.every(number => number === 0)) || pair.some(tip => tip.every((number, k) => number === from[k] || number === to[k]));
            if (!isBelowAnArrow) {
                await demo.expectLine('chalk-soft', from, to);
            }
        }
    };
    const choose = async goal => {
        await demo.choose(nameOf(goal));
        chosen = goal;
        tipsAt = REST;
        await expectCopy(`goal ${goal + 1} at the beginning`, REST, beginning);
    };
    const drag = async (when, pair, sentence, isLast = false) => {
        for (const i of [0, 1]) {
            if (!isAt(i, pair[i])) {
                await demo.drag(tips[i], pair[i]);
            }
        }
        tipsAt = pair;
        if (isLast) {
            reached.add(chosen);
        }
        await expectCopy(when, pair, sentence);
    };

    await expectCopy('goal 1 at the beginning', REST, beginning);
    await demo.expectLine('chalk-soft', [2, 1.2], [2, 2]);
    await demo.expectLine('chalk-soft', [1, 2], [2, 2]);
    await page.expect('the own square is filled', () => demo.hasFilling('result', [0.9, 0.65]), true);
    await page.expect('the square of the goal is only an outline', demo.hasFilling('chalk-soft', [1.8, 1.4]), false);
    await drag('goal 1, half done', [[2, 0], [0, 1]], notYet);
    await expectLineOfF(demo, goals[0]);
    await drag('goal 1, one step before', [[2, 0], [0, 1.5]], notYet);
    await drag('goal 1 with both arrows exchanged', [[0, 2], [2, 0]], onlyTheSquare);
    await drag('goal 1 reached', goals[0], fits + names[0], true);

    // Goals 2 and 3 lie on the same square.
    await choose(1);
    await expectOutline(REST);
    await drag('goal 2 with a mirror', goals[2], onlyTheSquare);
    await expectLineOfF(demo, goals[1]);
    await drag('goal 2, half done', [[0, 1], [1, 1]], notYet);
    await drag('goal 2 reached', goals[1], fits + names[1], true);
    await choose(2);
    await expectOutline(REST);
    await drag('goal 3 with a turn', goals[1], onlyTheSquare);
    await demo.keys(tips[0], 'ArrowDown', 2);
    await demo.keys(tips[0], 'ArrowLeft', 2);
    await expectCopy('goal 3, half done', [[-1, 0], [-1, 0]], notYet);
    await demo.keys(tips[1], 'ArrowRight', 2);
    await demo.keys(tips[1], 'ArrowUp', 2);
    reached.add(2);
    await expectCopy('goal 3 reached with the keys', goals[2], fits + names[2]);

    // A reached goal stays reached.
    await choose(1);

    // The last one before the fourth, so that not every goal is reached in its order
    await choose(4);
    await expectOutline(REST);
    await drag('goal 5, half done', [[1.5, 0.5], [0, 1]], notYet);
    await drag('goal 5 reached', goals[4], fits + names[4], true);
    await choose(3);
    await demo.expectLine('chalk-soft', [1.2, 1], [2, 1]);
    await drag('goal 4 with both arrows exchanged', [[1, 1], [1, 0]], onlyTheSquare);
    await drag('goal 4, one step before', [[1, 0], [0.5, 1]], notYet);
    await drag('goal 4 reached', goals[3], fitsAll + names[3], true);
    await choose(4);
    await drag('goal 5 again', goals[4], fitsAll + names[4], true);
}

/** Of a dashed F that is partly covered: its left side and its upper edge. */
async function expectLineOfF(demo, pair) {
    await demo.expectLine('chalk-soft', moved(pair, F[9]), moved(pair, F[8]));
}

async function whereTo(page) {
    const { pick } = page;
    const demo = page.experiment('where-to');
    const MATRIX = [[1.5, 0.5], [-0.5, 1]];
    const GOAL = [2, 3];
    const ring = pick('place', 'Ort');
    const [move, back] = [pick('Move', 'Bewegen'), pick('Back', 'Zurück')];
    const factor = number => number < 0 ? `(${written(page, number)})` : written(page, number);
    let isGoalReached = false;

    /** What does not depend on whether the plane has moved: the dashed route has the same address in both grids. */
    const expectPlace = async (when, place, pair) => {
        const end = moved(pair, place);
        await page.expect(`${when}: the ring`, () => demo.ring(ring), { place: end, says: way(page, end), colour: 'chalk' });
        await demo.expectStreets(...pair);
        await page.expect(`${when}: there is a dot at the place`, () => demo.has('chalk', end, 0), true);
        await demo.expectName('a', 'first', ZERO, pair[0]);
        await demo.expectName('b', 'second', ZERO, pair[1]);
        const corner = times(place[0], pair[0]);
        if (place[0] > 1 || place[0] < 0) {
            await demo.expectLine('first', place[0] > 1 ? pair[0] : ZERO, corner);
        }
        if (place[1] !== 0 && place[0] !== 0) {
            await demo.expectLine('second', corner, end);
        }
        await demo.expectName(pick('goal', 'Ziel'), 'chalk', GOAL);
        await page.expect(`${when}: the goal looks reached`, () => demo.isGoalReached(GOAL), isGoalReached);
        const title = pick('The matrix', 'Die Matrix');
        await page.expect(`${when}: the matrix for a screen reader`, demo.box(`${title}. a`), `${title}. a: ${way(page, MATRIX[0])}. b: ${way(page, MATRIX[1])}.`);
        await page.expect(`${when}: the matrix`, demo.text('.columns'), inColumns(page, MATRIX));
    };
    const expectAtRest = async (when, place) => {
        await expectPlace(when, place, REST);
        const address = `${written(page, place[0])} · a + ${factor(place[1])} · b`;
        await page.expect(`${when}: the sentence`, demo.sentence(), pick(
            `The ring is at the place ${placeOf(page, place)}. Its address is ${address}. Where will it go?`,
            `Der Ring ist am Ort ${placeOf(page, place)}. Seine Adresse ist ${address}. Wo wird er landen?`));
        await page.expect(`${when}: there is no hint`, demo.text('.refused'), '');
    };
    const expectAway = async (when, place, right, up, last) => {
        await expectPlace(when, place, MATRIX);
        await page.expect(`${when}: the sentence`, demo.sentence(), `${pick(`To the right: ${right}. Up: ${up}.`, `Nach rechts: ${right}. Nach oben: ${up}.`)} ${last}`);
        await page.expect(`${when}: the hint`, demo.text('.refused'), pick('Press “Back”, and you can drag the ring again.', 'Drück auf „Zurück“, dann kannst du den Ring wieder ziehen.'));
    };

    // The place of the text. On its way, it is not yet at the end.
    await expectAtRest('at the beginning', [2, 1]);
    const seen = await demo.follow('chalk', [[[2, 1], [2.25, 1.5]], [[2.25, 1.5], [2.5, 2]]], () => demo.press(move));
    await page.expect('the place goes there bit by bit', seen, [0, 1]);
    const [right, up] = [pick('2 · 1.5 + 1 · (−0.5) = 2.5', '2 · 1,5 + 1 · (−0,5) = 2,5'), '2 · 0.5 + 1 · 1 = 2'.replace('.', pick('.', ','))];
    await expectAway('(2, 1) moved', [2, 1], right, up, pick('So (2, 1) goes to (2.5, 2).', 'Also landet (2 | 1) bei (2,5 | 2).'));

    // Now the ring cannot be moved. A finger on it scrolls the page, as it does beside it.
    await demo.keys(ring, 'ArrowLeft', 2);
    if (!page.isPhone) {
        await demo.drag(ring, [0, -2]);
    }
    await expectAway('after pulling at the fixed ring', [2, 1], right, up, pick('So (2, 1) goes to (2.5, 2).', 'Also landet (2 | 1) bei (2,5 | 2).'));
    await demo.press(back);
    await demo.standStill(ring);
    await expectAtRest('back at rest', [2, 1]);

    // On the way to the goal: another place, and the right one
    await demo.drag(ring, [1, 2]);
    await expectAtRest('at another place', [1, 2]);
    await demo.press(move);
    await expectAway('(1, 2) moved', [1, 2], pick('1 · 1.5 + 2 · (−0.5) = 0.5', '1 · 1,5 + 2 · (−0,5) = 0,5'), pick('1 · 0.5 + 2 · 1 = 2.5', '1 · 0,5 + 2 · 1 = 2,5'),
        pick('So (1, 2) goes to (0.5, 2.5).', 'Also landet (1 | 2) bei (0,5 | 2,5).'));
    await demo.press(back);
    await demo.press(move); // in the middle of the way back
    await demo.press(back);
    await demo.keys(ring, 'ArrowRight');
    await expectAtRest('at the place that ends at the goal', [2, 2]);
    await demo.press(move);
    isGoalReached = true;
    await expectAway('(2, 2) moved', [2, 2], pick('2 · 1.5 + 2 · (−0.5) = 2', '2 · 1,5 + 2 · (−0,5) = 2'), pick('2 · 0.5 + 2 · 1 = 3', '2 · 0,5 + 2 · 1 = 3'),
        pick('So (2, 2) goes to (2, 3), and that is the goal.', 'Also landet (2 | 2) bei (2 | 3), und das ist das Ziel.'));

    // During the way back, the ring is free again. The plane is at rest at once then and stays there, and a key goes on from the place at
    // rest, not from wherever the ring has come to: that would be (1, 2).
    await demo.press(back);
    await demo.drag(ring, [2, 1]);
    await demo.press(move);
    await demo.standStill(ring);
    await demo.press(back);
    await demo.keys(ring, 'ArrowLeft');
    await page.expect('moved on during the way back: the plane is at rest at once and stays there', demo.isAtRest(), true);
    await expectAtRest('moved on during the way back', [1, 1]);

    // Its longest calculation, and 0
    await demo.drag(ring, [-2, -1]);
    await expectAtRest('at a place with two minus signs', [-2, -1]);
    await demo.press(move);
    await expectAway('(−2, −1) moved', [-2, -1], pick('−2 · 1.5 + (−1) · (−0.5) = −2.5', '−2 · 1,5 + (−1) · (−0,5) = −2,5'), pick('−2 · 0.5 + (−1) · 1 = −2', '−2 · 0,5 + (−1) · 1 = −2'),
        pick('So (−2, −1) goes to (−2.5, −2).', 'Also landet (−2 | −1) bei (−2,5 | −2).'));
    await demo.press(back);
    await demo.drag(ring, ZERO);
    await expectAtRest('at 0', ZERO);
    await demo.press(move);
    await expectAway('0 moved', ZERO, pick('0 · 1.5 + 0 · (−0.5) = 0', '0 · 1,5 + 0 · (−0,5) = 0'), pick('0 · 0.5 + 0 · 1 = 0', '0 · 0,5 + 0 · 1 = 0'), pick('So 0 stays where it is.', 'Also bleibt 0, wo es ist.'));
    await demo.press(back);
}
