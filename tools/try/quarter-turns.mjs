// "Tip the cube over", the first experiment of chapter 10: three buttons turn a cube with an F by a quarter turn each.
//
//   node tools/try/quarter-turns.mjs http://localhost:5495/LinearAlgebra
//
// Where the F and the arrows are has been worked out with a real cube. The F is read on the picture, so a mirrored one is noticed.

import { tryPage } from './try.mjs';

const CHALK = '#f6f8fd';
const HALF = 0.55 / 2; // an edge of the cube

// Directions in the room, and where they lead in each view: to the right and up in the picture.
const VIEWS = {
    slanted: { names: ['Slanted', 'Schräg'], from: [-3, 3, -4], right: [0.8, 0.3087], up: [0, 0.8575], forward: [-0.6, 0.4116] },
    front: { names: ['From the front', 'Von vorn'], from: [0, 0, -1], right: [1, 0], up: [0, 1], forward: [0, 0] },
    left: { names: ['From the left', 'Von links'], from: [-1, 0, 0], right: [0, 0], up: [0, 1], forward: [-1, 0] },
    above: { names: ['From above', 'Von oben'], from: [0, 1, 0], right: [1, 0], up: [0, 0], forward: [0, 1] },
};

// Points on the lines of an F in a square from 0 to 1, and points beside them.
const LINES = [[0.3, 0.2], [0.3, 0.5], [0.6, 0.82], [0.75, 0.82], [0.6, 0.48]];
const GAPS = [[0.7, 0.2], [0.8, 0.5], [0.6, 0.65], [0.1, 0.82], [0.1, 0.48]];

await tryPage('space', async page => {
    const { pick } = page;
    const demo = page.experiment('quarter-turns');
    const [tip, spin, roll] = [pick('Tip backwards', 'Nach hinten kippen'), pick('Spin', 'Drehen wie einen Kreisel'), pick('Roll to the side', 'Zur Seite rollen')];
    const [back, begin, own] = [pick('Back', 'Zurück'), pick('Begin again', 'Neu anfangen'), pick('Back to your cube', 'Zu deinem Würfel')];
    const pairs = [pick('Tip, spin', 'Kippen, drehen'), pick('Spin, roll', 'Drehen, rollen'), pick('Tip, roll', 'Kippen, rollen')];
    const box = pick('Where the three arrows lead. a', 'Wohin die drei Pfeile führen. a'); // a box is found by what it says before its first number

    // The app is only asked where the middle of a cube is on the canvas, and how long a step is. What lies where around it is known here.
    const look = async (view, isBeside = false) => {
        const [middle, ...ends] = await demo.pixelsOf([[0, 0, 0], [1, 0, 0], [0, 1, 0], [0, 0, 1]], isBeside);
        const step = Math.max(...ends.map(end => Math.hypot(end[0] - middle[0], end[1] - middle[1])));
        const longest = Math.max(...[view.right, view.up, view.forward].map(way => Math.hypot(...way)));
        return ([x, y, z]) => [0, 1].map(i => middle[i] + (i === 0 ? 1 : -1) * step / longest * (x * view.right[i] + y * view.up[i] + z * view.forward[i]));
    };

    /** Reads the F on one side of a cube: "side" and "up" are directions in the room, and so is "right", to which its bars lead. */
    const expectF = async (when, view, { side, up, right }, isBeside = false) => {
        const place = await look(view, isBeside);
        const onSide = ([u, v]) => place([0, 1, 2].map(i => HALF * (side[i] + (2 * u - 1) * right[i] + (2 * v - 1) * up[i])));
        await page.expect(`${when}: the lines of the F`, () => demo.coloursAt(LINES.map(onSide)), LINES.map(() => CHALK));
        const beside = await demo.coloursAt(GAPS.map(onSide));
        await page.expect(`${when}: beside the lines of the F`, beside.map(colour => colour !== '' && colour !== CHALK), GAPS.map(() => true));
        const names = async () => (await demo.namesInSpace()).filter(({ at, reach }) => LINES.map(onSide).some(spot => [0, 1].every(i => Math.abs(spot[i] - at[i]) < reach[i] + 1))).map(({ text }) => text);
        await page.expect(`${when}: the names that lie on the F`, names, []);
    };
    /** The box, and the arrows with their names. "ends" are where a, b and c lead. */
    const expectArrows = async (when, view, ends) => {
        await page.expect(`${when}: the matrix`, () => demo.numbersIn(box), ends.flat().map(number => String(number).replace('-', '\u2212')));
        const place = await look(view);
        const isThere = async () => {
            const names = await demo.namesInSpace();
            return ['a', 'b', 'c'].map((label, i) => {
                const [x, y] = place(ends[i]);
                const name = names.find(({ text }) => text === label);
                return name?.colour === ['first', 'second', 'chalk'][i] && Math.hypot(name.at[0] - x, name.at[1] - y) < 45 ? label : `${label} is somewhere else`;
            });
        };
        await page.expect(`${when}: the names beside the points of the arrows`, isThere, ['a', 'b', 'c']);
        await page.expect(`${when}: the goal has no arrows`, (await demo.namesInSpace()).filter(({ text }) => text.length === 1).length, 3);
        const spots = ends.map(place);
        const zero = place([0, 0, 0]);
        const points = async () => {
            const colours = await demo.coloursAt(spots.map(([x, y]) => [x + 0.06 * (zero[0] - x), y + 0.06 * (zero[1] - y)]));
            return colours.map((colour, i) => Math.hypot(spots[i][0] - zero[0], spots[i][1] - zero[1]) < 20 || isLike(colour, ['#ffc62a', '#ff6976', CHALK][i])); // one that is seen from its end has no point
        };
        await page.expect(`${when}: the points of the arrows`, points, [true, true, true]);
    };
    /** What stands below the two cubes, from left to right. */
    const captions = async () => (await demo.namesInSpace()).filter(({ text }) => text.length > 1).sort((one, other) => one.at[0] - other.at[0]).map(({ text }) => text);
    const gotIt = async goal => {
        await page.expect(`goal ${goal} has a tick`, () => demo.isChosen(`${goal} ✓`), true);
        await page.expect(`below goal ${goal}`, captions, [pick('Your cube', 'Dein Würfel'), pick(`Goal ${goal} ✓`, `Ziel ${goal} ✓`)]);
    };
    const view = async which => {
        await demo.press(pick(...which.names));
        await demo.expectDirection(`after "${pick(...which.names)}"`, which.from);
    };

    // ---- At rest, and one turn after the other ----

    const [RIGHT, LEFT, UP, DOWN, AWAY, HERE] = [[1, 0, 0], [-1, 0, 0], [0, 1, 0], [0, -1, 0], [0, 0, 1], [0, 0, -1]];
    await expectArrows('at rest', VIEWS.slanted, [RIGHT, UP, AWAY]);
    await expectF('at rest', VIEWS.slanted, { side: HERE, up: UP, right: RIGHT });
    await expectF('goal 1', VIEWS.slanted, { side: HERE, up: DOWN, right: LEFT }, true);
    await page.expect('the first sentence', demo.sentence(), pick(
        'Turn your cube until it stands like the goal. There, the F is in front, and its upper end points down.',
        'Dreh deinen Würfel, bis er so steht wie das Ziel. Dort ist das F vorn, und sein oberes Ende zeigt nach unten.'));
    await page.expect('below the cubes', captions, [pick('Your cube', 'Dein Würfel'), pick('Goal 1', 'Ziel 1')]);
    await page.expect('nothing to take back yet', [await demo.isOff(back), await demo.isOff(begin), await demo.isOff(own)], [true, true, true]);

    // Tipping backwards takes up to forward, and the front to the top.
    await demo.press(tip);
    await expectArrows('tipped', VIEWS.slanted, [RIGHT, AWAY, DOWN]);
    await expectF('tipped', VIEWS.slanted, { side: UP, up: AWAY, right: RIGHT });
    await page.expect('what a screen reader says about it', demo.description(), pick(
        'A cube with a letter F on one side and three arrows a, b and c: the F is on top, and its upper end points away from you. Beside it the goal: the F is in front, and its upper end points down.',
        'Ein Würfel mit einem Buchstaben F auf einer Seite und drei Pfeilen a, b und c: Das F ist oben, und sein oberes Ende zeigt von dir weg. Daneben das Ziel: Das F ist vorn, und sein oberes Ende zeigt nach unten.'));
    await demo.press(back);
    await expectArrows('after "back"', VIEWS.slanted, [RIGHT, UP, AWAY]);
    await expectF('after "back"', VIEWS.slanted, { side: HERE, up: UP, right: RIGHT });

    // Spinning takes forward to the right, and the front to the left side.
    await demo.press(spin);
    await expectArrows('spun', VIEWS.slanted, [HERE, UP, RIGHT]);
    await expectF('spun', VIEWS.slanted, { side: LEFT, up: UP, right: HERE });
    await demo.press(begin);
    await expectF('after "begin again"', VIEWS.slanted, { side: HERE, up: UP, right: RIGHT });

    // Rolling takes right to up. Seen from the front, the F leans to the left.
    await view(VIEWS.front);
    await demo.press(roll);
    await expectArrows('rolled, from the front', VIEWS.front, [UP, LEFT, AWAY]);
    await expectF('rolled, from the front', VIEWS.front, { side: HERE, up: LEFT, right: UP });
    await page.expect('the sentence after one roll', demo.sentence(), pick(
        'So far: rolled. The F is in front, and its upper end points to the left. The side is right, but in the goal the F is turned differently.',
        'Bisher: gerollt. Das F ist vorn, und sein oberes Ende zeigt nach links. Die Seite stimmt, aber im Ziel ist das F anders gedreht.'));

    // Nothing is drawn while nobody can see it. So the newest picture has to be there as soon as somebody scrolls to it.
    await page.expect('the picture on the screen is the newest one', () => demo.isUpToDate(), true);
    await demo.pressFarAway(pick(...VIEWS.above.names));
    await page.expect('the picture on the screen after something has changed far away', await demo.isUpToDate(), true);
    await view(VIEWS.front);

    // ---- The goals ----

    await demo.press(roll);
    await expectF('goal 1 is reached', VIEWS.front, { side: HERE, up: DOWN, right: LEFT });
    await page.expect('the sentence at goal 1', demo.sentence(), pick('So far: rolled, rolled. This is the goal, after 2 turns.', 'Bisher: gerollt, gerollt. Das ist das Ziel, nach 2 Drehungen.'));
    await gotIt(1);

    await demo.choose('2');
    await page.expect('a new goal begins at rest', demo.sentence(), pick(
        'Turn your cube until it stands like the goal. There, the F is on top, and its upper end points to the right.',
        'Dreh deinen Würfel, bis er so steht wie das Ziel. Dort ist das F oben, und sein oberes Ende zeigt nach rechts.'));
    await view(VIEWS.above);
    await expectF('goal 2, from above', VIEWS.above, { side: UP, up: RIGHT, right: HERE }, true);
    await demo.press(tip);
    await demo.press(spin); // probably still in the middle of the first turn
    await expectArrows('goal 2 is reached, from above', VIEWS.above, [HERE, RIGHT, DOWN]);
    await expectF('goal 2 is reached, from above', VIEWS.above, { side: UP, up: RIGHT, right: HERE });
    await gotIt(2);

    await demo.choose('3');
    await view(VIEWS.left);
    await expectF('goal 3, from the left', VIEWS.left, { side: LEFT, up: DOWN, right: AWAY }, true);
    for (const turn of [tip, roll, tip]) {
        await demo.press(turn);
    }
    await expectF('goal 3 is reached, from the left', VIEWS.left, { side: LEFT, up: DOWN, right: AWAY });
    await page.expect('the sentence at the last goal', demo.sentence(), pick(
        'So far: tipped, rolled, tipped. This is the goal, after 3 turns. You have reached all three goals.',
        'Bisher: gekippt, gerollt, gekippt. Das ist das Ziel, nach 3 Drehungen. Damit hast du alle drei Ziele erreicht.'));
    await gotIt(3);

    // ---- In the middle of a movement ----

    // Two quick presses are two turns: a button always does the same.
    await demo.press(begin);
    await view(VIEWS.front);
    await demo.pressTwice(roll);
    await expectF('after two quick presses', VIEWS.front, { side: HERE, up: DOWN, right: LEFT });

    // An arrow that points at the viewer has its name on the cube. On the screen, it lies in front of it.
    await demo.press(begin);
    await demo.pressTwice(tip);
    await expectArrows('tipped twice, from the front', VIEWS.front, [RIGHT, DOWN, HERE]);
    await page.expect('both turns have ended', () => demo.isAtRest(), true);
    const { at, reach } = (await demo.namesInSpace()).find(({ text }) => text === 'c');
    const letter = Array.from({ length: 400 }, (_, i) => [at[0] + (i % 20 / 10 - 1) * reach[0], at[1] + (Math.floor(i / 20) / 10 - 1) * reach[1]]);
    const [below, above] = [await demo.coloursAt(letter), await demo.coloursOnScreen(letter)];
    await page.expect('below the name there is only the cube', below.some(colour => colour === '' || colour === CHALK), false);
    await page.expect('the name on the screen', above.filter(colour => colour === CHALK).length > 5, true);

    // The picture goes on from where it is, with the next turn and with "back". After 60 degrees, a name is as far from its beginning as from the middle.
    // Whether it lies beyond the point of its arrow or beside it depends on the way there: names stay where they are until another place is clearly better.
    const [[x], [right]] = await demo.pixelsOf([[0, 0, 0], [1, 0, 0]]);
    for (const next of [tip, back]) {
        await demo.press(begin);
        await expectArrows('at rest before the next turn', VIEWS.front, [RIGHT, UP, AWAY]);
        await demo.pressOnItsWay(roll, next, 'a', right - x);
        await page.expect('nothing moves any more', () => demo.isAtRest(), true);
    }
    await expectF('"back" after 60 degrees', VIEWS.front, { side: HERE, up: UP, right: RIGHT });

    // The same with a real mouse, and a new goal ends everything.
    await demo.press(roll);
    await page.pause(250);
    await demo.press(back);
    await expectF('"back" in the middle of a turn', VIEWS.front, { side: HERE, up: UP, right: RIGHT });
    await page.expect('the numbers after "back" in the middle of a turn', () => demo.numbersIn(box), ['1', '0', '0', '0', '1', '0', '0', '0', '1']);
    await demo.press(roll);
    await page.pause(150);
    await demo.choose('1 ✓');
    await expectF('a new goal in the middle of a turn', VIEWS.front, { side: HERE, up: UP, right: RIGHT });
    await page.expect('nothing goes on after that', await demo.isAtRest(), true);

    // ---- Two turns in both orders ----

    await view(VIEWS.slanted);
    await demo.press(tip); // the own cube has to be there again afterwards
    await demo.press(pairs[0]);
    await page.expect('the sentence while both cubes turn', demo.sentence(), pick('First the left cube turns, then the right one. Watch where the F goes.', 'Erst dreht sich der linke Würfel, dann der rechte. Achte darauf, wohin das F wandert.'));
    await page.expect('the buttons for turns meanwhile', await Promise.all([tip, spin, roll, back, begin, own].map(button => demo.isOff(button))), [true, true, true, true, true, false]);
    await page.expect('the sentence when both have turned', () => demo.sentence(), pick(
        'Left, first tipped, then spun: F on top, upper end to the right. Right, first spun, then tipped: F on the left, upper end away from you. So in space, the order matters.',
        'Links, erst gekippt, dann gedreht: F oben, oberes Ende nach rechts. Rechts, erst gedreht, dann gekippt: F links, oberes Ende von dir weg. Die Reihenfolge zählt.'));
    await page.expect('below the two cubes', captions, [pick('tipped, spun', 'gekippt, gedreht'), pick('spun, tipped', 'gedreht, gekippt')]);
    for (const width of [340, 270]) { // on a phone, and on a very small one
        const words = (await demo.namesInWidth(width)).filter(({ text }) => text.length > 1).sort((one, other) => one.at[0] - other.at[0]);
        const [one, other] = words.map(({ at, reach }) => [at[0] - reach[0], at[0] + reach[0]]);
        await page.expect(`the words below the cubes beside each other in ${width} pixels`, words.length === 2 && one[0] >= 0 && one[1] + 5 < other[0] && other[1] <= width, true);
    }
    await expectF('first tipped, then spun', VIEWS.slanted, { side: UP, up: RIGHT, right: HERE });
    await expectF('first spun, then tipped', VIEWS.slanted, { side: LEFT, up: AWAY, right: UP }, true);
    await page.expect('the matrix of the left cube', demo.numbersIn(pick('Left cube. a', 'Linker Würfel. a')), ['0', '0', '−1', '1', '0', '0', '0', '−1', '0']);
    await page.expect('the matrix of the right cube', demo.numbersIn(pick('Right cube. a', 'Rechter Würfel. a')), ['0', '1', '0', '0', '0', '1', '1', '0', '0']);
    await demo.press(own);
    await expectArrows('the own cube has waited', VIEWS.slanted, [RIGHT, AWAY, DOWN]);
    await expectF('the own cube has waited', VIEWS.slanted, { side: UP, up: AWAY, right: RIGHT });
    await expectF('its goal is there again', VIEWS.slanted, { side: HERE, up: DOWN, right: LEFT }, true);

    // The left cube is the first one, as the sentence says.
    await page.expect('which cube turns first', await demo.whichMovesFirst(pairs[0]), 'left');

    // Another pair in the middle, and then back to the own cube in the middle of that: nothing goes on behind the visitor's back.
    await demo.press(pairs[1]);
    await page.pause(300);
    await demo.press(pairs[2]);
    await page.pause(300);
    await demo.press(own);
    await expectF('back to the own cube in the middle of a turn', VIEWS.slanted, { side: UP, up: AWAY, right: RIGHT });
    await page.expect('nothing goes on after that', await demo.isAtRest(), true);
    await page.expect('the sentence of the own cube', demo.sentence(), pick('So far: tipped. The F is on top, and its upper end points away from you.', 'Bisher: gekippt. Das F ist oben, und sein oberes Ende zeigt von dir weg.'));

    // ---- Only with the keyboard ----

    await demo.press(begin);
    await page.ask('focus', 'quarter-turns', 'button', tip);
    await page.key(' ');
    for (const wanted of [roll, spin]) {
        await page.key('Tab');
        await page.expect('the next button with the Tab key', await page.ask('focused'), wanted);
    }
    await page.key(' ');
    await expectArrows('with the keys', VIEWS.slanted, [HERE, RIGHT, DOWN]);
    await demo.keysInSpace('ArrowDown', 9);
    await demo.expectDirection('after the arrow keys', [0, 1, 0]);

    // ---- For visitors who prefer less motion, everything is at its end at once ----

    await page.preferLessMotion();
    await demo.press(pick(...VIEWS.slanted.names));
    await page.expect('the view is there without a movement', await demo.isAtRest(), true);
    await demo.expectDirection('without a movement', VIEWS.slanted.from);
    await demo.press(begin);
    await demo.press(roll);
    await page.expect('a turn has ended without a movement', await demo.isAtRest(), true);
    await expectF('a turn without a movement', VIEWS.slanted, { side: HERE, up: LEFT, right: UP });
    await demo.press(pairs[0]);
    await page.expect('both orders have ended without a movement', await demo.isAtRest(), true);
    await expectF('both orders without a movement', VIEWS.slanted, { side: LEFT, up: AWAY, right: UP }, true);
    await page.preferLessMotion(false);

    // In the middle of a turn, the visitor leaves.
    await demo.press(pairs[0]);
    await page.leave();
});

/** Light and shade make a colour a little darker, but its channels keep their order and roughly their sizes. */
function isLike(colour, wanted) {
    if (colour === '') {
        return false;
    }
    const [seen, full] = [colour, wanted].map(text => [1, 3, 5].map(i => parseInt(text.slice(i, i + 2), 16)));
    const share = seen.reduce((sum, value, i) => sum + value * full[i], 0) / full.reduce((sum, value) => sum + value * value, 0);
    return share > 0.5 && seen.every((value, i) => Math.abs(value - share * full[i]) < 30);
}
