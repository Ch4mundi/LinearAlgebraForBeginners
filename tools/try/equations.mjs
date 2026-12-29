// Chapter 8, "Two equations, one place": does everything that its text asks for, and looks whether it happens.
//
//   node tools/try/equations.mjs http://localhost:5495/LinearAlgebra

import { placeOf, plus, times, way, written, ZERO } from './matrices.mjs';
import { tryPage } from './try.mjs';

await tryPage('equations', async page => {
    await whichPlacesFit(page);
    await linesOrArrows(page);
    await oneAfterTheOther(page);
    await page.leave();
});

/** A number inside of a calculation: 2 · (−1). */
function factor(page, number) {
    return number < 0 ? `(${written(page, number)})` : written(page, number);
}

/** An equation is a list of numbers: 2x + y = 5 is [2, 1, 5]. This is its left side with numbers instead of x and y: "2 · 1 + 3 = 5". */
function calculation(page, [ofX, ofY], [x, y]) {
    const first = ofX === 1 ? written(page, x) : `${ofX} · ${factor(page, x)}`;
    const second = ofY === 1 ? factor(page, y) : `${ofY} · ${factor(page, y)}`;
    return `${first} + ${second} = ${written(page, ofX * x + ofY * y)}`;
}

function fits([ofX, ofY, right], [x, y]) {
    return ofX * x + ofY * y === right;
}

function judged(page, equation, place) {
    const result = fits(equation, place) ? page.pick('. That fits.', '. Das passt.') : page.pick(`, not ${equation[2]}.`, ` und nicht ${equation[2]}.`);
    return calculation(page, equation, place) + result;
}

/** At the beginning of a sentence. */
function nameOf(page, number) {
    return page.pick(`Equation ${number}`, `Gleichung ${number}`);
}

/** Beside a line. */
function onPlane(page, number) {
    return page.pick(`equation ${number}`, `Gleichung ${number}`);
}

async function whichPlacesFit(page) {
    const { pick } = page;
    const demo = page.experiment('lines');
    const [ring, beginAgain] = [pick('place', 'Ort'), pick('Begin again', 'Von vorn')];
    const [showOne, showBoth] = [pick('Show the line', 'Gerade anzeigen'), pick('Show both lines', 'Beide Geraden anzeigen')];
    const FIRST = [2, 1, 5];
    // A line is given by two places on it, between which nothing else is in the way. "beside" is where its name stands, and "side" is seen upwards.
    const none = { name: pick('none yet', 'noch keine') };
    const crossing = { name: 'x + y = 3', numbers: [1, 1, 3], line: [[-2, 5], [1.5, 1.5]], beside: [[2.5, 0.5], [3, 0]], side: 'right' };
    const same = { name: '4x + 2y = 10', numbers: [4, 2, 10] };
    const parallel = { name: '4x + 2y = 6', numbers: [4, 2, 6], line: [[-1, 5], [2, -1]], beside: [[2, -1], [2.25, -1.5]], side: 'left' };
    const all = [none, crossing, same, parallel];
    const seven = [[0, 5], [0.5, 4], [1, 3], [1.5, 2], [2, 1], [2.5, 0], [3, -1]];

    let [place, second, found, hasFirst, hasSecond] = [[1, 1], none, [], false, false];
    const isFound = other => found.some(([x, y]) => x === other[0] && y === other[1]);
    const count = equation => found.filter(other => fits(equation, other)).length;

    /** Everything that follows from the state above, on the plane, beside it and below it. */
    const expectAll = async when => {
        hasFirst ||= count(FIRST) >= 3;
        hasSecond ||= second !== none && count(second.numbers) >= 3;
        const areSame = hasFirst && hasSecond && second === same;
        await page.expect(`${when}: the ring`, demo.ring(ring), { place, says: way(page, place), colour: 'chalk' });
        await page.expect(`${when}: the first line`, demo.hasLine('chalk', [0, 5], [2, 1]), hasFirst);
        await page.expect(`${when}: the name of the first line alone`, demo.hasName(onPlane(page, 1), 'chalk', [0.5, 4], [0, 5]), hasFirst && !areSame);
        if (hasFirst) {
            const name = areSame ? pick('equations 1 and 2', 'Gleichungen 1 und 2') : onPlane(page, 1);
            await page.expect(`${when}: the side of the first line on which its name stands`, demo.sideOfName(name, 'chalk', [0.5, 4], [0, 5]), 'right');
        }
        await page.expect(`${when}: one name for both lines`, demo.hasName(pick('equations 1 and 2', 'Gleichungen 1 und 2'), 'chalk', [0.5, 4], [0, 5]), areSame);
        for (const other of [crossing, parallel]) {
            const isThere = hasSecond && other === second;
            await page.expect(`${when}: the line of ${other.name}`, demo.hasLine('result', ...other.line), isThere);
            await page.expect(`${when}: the name of ${other.name}`, demo.hasName(onPlane(page, 2), 'result', ...other.beside), isThere);
            if (isThere) {
                // Its other side is towards the first line, whose name could stand there.
                await page.expect(`${when}: the side of ${other.name} on which its name stands`, demo.sideOfName(onPlane(page, 2), 'result', ...[...other.beside].reverse()), other.side);
            }
        }
        await page.expect(`${when}: the second line on the first one`, demo.hasLine('result', [0, 5], [3, -1]), areSame);
        for (const other of seven) {
            const isSecond = second !== none && fits(second.numbers, other);
            // Not quite in the middle of a dot, because a line goes through it. Its inner part has the colour of the second equation if it fits that, too.
            const aside = page.isPhone ? 0.055 : 0.035;
            await page.expect(`${when}: a dot at ${placeOf(page, other)}`, demo.has(isSecond ? 'result' : 'chalk', plus(other, [aside, aside]), 0), isFound(other));
            // Its rim stays white: these places are at a right angle to the first line, half way between the edges of both dots.
            for (const [right, down] of [[4.8, -2.4], [-4.8, 2.4]]) {
                await page.expect(`${when}: the white rim of the dot at ${placeOf(page, other)}`, demo.hasBeside('chalk', other, [right, down]), isFound(other));
            }
        }
        for (const choice of all) {
            await page.expect(`${when}: "${choice.name}" is chosen`, demo.isChosen(choice.name), choice === second);
        }

        let both = '';
        if (second !== none && fits(FIRST, place) && fits(second.numbers, place)) {
            both = pick(` So ${placeOf(page, place)} fits both`, ` ${placeOf(page, place)} passt also zu beiden`);
            both += !hasFirst || !hasSecond ? '.'
                : second === same ? pick(', like every place on this line.', ', wie jeder Ort auf dieser Geraden.')
                : pick(': here the lines cross.', ': Hier kreuzen sich die Geraden.');
        } else if (hasFirst && hasSecond && second === parallel) {
            both = pick(' The lines never meet, so no place fits both.', ' Die Geraden treffen sich nie, also passt kein Ort zu beiden.');
        }
        await page.expect(`${when}: the sentence`, demo.sentence(), second === none ? judged(page, FIRST, place)
            : `${nameOf(page, 1)}: ${judged(page, FIRST, place)} ${nameOf(page, 2)}: ${judged(page, second.numbers, place)}${both}`);
    };

    // The ring leaves dots on its way. So it goes step by step, first to the side and then up or down, and every place on the way is noted.
    const note = next => {
        place = next;
        if ((fits(FIRST, place) || (second !== none && fits(second.numbers, place))) && !isFound(place)) {
            found.push(place);
        }
    };
    const walk = async next => {
        for (const [i, [less, more]] of [['ArrowLeft', 'ArrowRight'], ['ArrowDown', 'ArrowUp']].entries()) {
            while (place[i] !== next[i]) {
                const step = Math.sign(next[i] - place[i]) / 2;
                await demo.keys(ring, step > 0 ? more : less);
                note(place.map((number, k) => k === i ? number + step : number));
            }
        }
    };
    const choose = async next => {
        await demo.choose(next.name);
        [second, hasSecond] = [next, false];
        note(place);
    };
    const show = async () => {
        await demo.press(second === none ? showOne : showBoth);
        [hasFirst, hasSecond] = [true, second !== none];
    };
    const startAgain = async () => {
        await demo.press(beginAgain);
        [place, second, found, hasFirst, hasSecond] = [[1, 1], none, [], false, false];
    };

    // The line of the first equation: after three places, and not after two of them, also if one is visited twice
    await expectAll('at the beginning');
    await walk([1, 3]);
    await expectAll('one place');
    await walk([1.5, 3]);
    await expectAll('a place that does not fit');
    await walk([1, 3]);
    await expectAll('the same place again');
    await walk([1, 4]);
    await walk([0.5, 4]);
    await expectAll('two places');
    await walk([0.5, 5]);
    await expectAll('beside the third place');
    await walk([0, 5]);
    await expectAll('three places');

    // By mouse or finger. Whatever lies on the way may leave a dot as well, so only the end is looked at.
    await demo.drag(ring, [3, -1]);
    await page.expect('dragged to the lower end: the sentence', demo.sentence(), judged(page, FIRST, [3, -1]));
    await page.expect('dragged to the lower end: the ring', demo.ring(ring), { place: [3, -1], says: way(page, [3, -1]), colour: 'chalk' });
    await demo.expectLine('chalk', [0, 5], [3, -1]);
    await startAgain();
    await expectAll('from the beginning');

    // The second equation: its own line after three places, and what is found counts for both
    await choose(crossing);
    await expectAll('with a second equation');
    await walk([2, 1]);
    await expectAll('the place that fits both, without the lines');
    await walk([2.5, 1]);
    await walk([2.5, 0.5]);
    await walk([3, 0.5]);
    await expectAll('two places of the second equation');
    await walk([3, 0]);
    await expectAll('three places of the second equation');
    await show();
    await expectAll('both lines');
    await walk([2, 0]);
    await walk([2, 1]);
    await expectAll('where the lines cross');

    // Another second equation takes the line and the sentence of the last one away at once
    await choose(same);
    await expectAll('the same line, not yet shown');
    await show();
    await expectAll('the same line');
    await walk([3, 1]);
    await expectAll('beside the same line');
    await choose(parallel);
    await expectAll('lines that never meet, not yet shown');
    await show();
    await expectAll('lines that never meet');
    await walk([3, -1]);
    await expectAll('on one of two lines that never meet');
    await choose(none);
    await expectAll('without a second equation');
    await choose(crossing);
    await expectAll('the second equation once more');
    await startAgain();
    await expectAll('from the beginning with everything gone');
    await show();
    await expectAll('the line without looking for it');
    await choose(same);
    await expectAll('the same line for somebody who has not looked for it');
    await startAgain();
    await expectAll('at the end');
    await page.expect('nothing moves by itself', demo.isAtRest(), true);
}

async function linesOrArrows(page) {
    const { pick } = page;
    const demo = page.experiment('two-views');
    const [asLines, asArrows, goal, and] = [pick('as lines', 'als Geraden'), pick('as arrows', 'als Pfeile'), pick('goal', 'Ziel'), pick('and', 'und')];
    // The arrows and the goals are written down once more: whoever exchanges rows and columns gets something else in the second pair.
    const FIRST = {
        name: `2x + y = 5 ${and} x + y = 3`, rows: ['2x + y = 5', 'x + y = 3'], one: [2, 1, 5], other: [1, 1, 3],
        a: [2, 1], b: [1, 1], goal: [5, 3], solution: [2, 1],
        lines: [[[-0.5, 6], [1.5, 2]], [[-1, 4], [1.5, 1.5]]], beside: [[[0, 5], [0.5, 4]], [[4, -1], [5, -2]]],
    };
    const SECOND = {
        name: `x + 2y = 7 ${and} x + y = 4`, rows: ['x + 2y = 7', 'x + y = 4'], one: [1, 2, 7], other: [1, 1, 4],
        a: [1, 1], b: [2, 1], goal: [7, 4], solution: [1, 3],
        lines: [[[4, 1.5], [9, -1]], [[2, 2], [5, -1]]], beside: [[[4, 1.5], [7, 0]], [[-1, 5], [0, 4]]],
    };
    let [pair, x, y, isArrows] = [FIRST, 1, 1, false];

    const expectAll = async when => {
        const isSolved = x === pair.solution[0] && y === pair.solution[1];
        const [place, corner] = [[x, y], times(x, pair.a)];
        const end = plus(corner, times(y, pair.b));
        await page.expect(`${when}: the sliders`, [await demo.slider('x'), await demo.slider('y')], [written(page, x), written(page, y)]);
        await page.expect(`${when}: the choices`, [await demo.isChosen(asLines), await demo.isChosen(asArrows), await demo.isChosen(pair.name)], [!isArrows, isArrows, true]);
        for (const [i, colour] of ['chalk', 'result'].entries()) {
            await page.expect(`${when}: line ${i + 1}`, demo.hasLine(colour, ...pair.lines[i]), !isArrows);
            await page.expect(`${when}: the name of line ${i + 1}`, demo.hasName(onPlane(page, i + 1), colour, ...pair.beside[i]), !isArrows);
        }
        await page.expect(`${when}: the rows`, demo.text('.rows'), isArrows ? '' : `${nameOf(page, 1)}: ${pair.rows[0]} ${nameOf(page, 2)}: ${pair.rows[1]}`);
        for (const [name, numbers] of [['a', pair.a], ['b', pair.b], [goal, pair.goal]]) {
            await page.expect(`${when}: the column "${name}"`, demo.numbersIn(name), isArrows ? numbers.map(String) : ['', '']);
        }
        if (isArrows) {
            if (x !== 0) {
                await demo.expectArrow('first', ZERO, corner);
                await demo.expectName(`${written(page, x)} · a`, 'first', ZERO, corner);
            }
            if (y !== 0) {
                await demo.expectArrow('second', corner, end);
                await demo.expectName(`${written(page, y)} · b`, 'second', corner, end);
            }
            await page.expect(`${when}: the end of the mix`, demo.has('result', end, 0), true);
            await demo.expectName(goal, 'chalk', pair.goal);
            await page.expect(`${when}: the goal is reached`, demo.isGoalReached(pair.goal), isSolved);
        } else {
            await page.expect(`${when}: the place`, demo.has('chalk', place, 0), true);
            if (x !== 0 && y !== 0) {
                await page.expect(`${when}: the way up to the place`, demo.isDashed('chalk-soft', [x, 0], place), true);
            }
            await page.expect(`${when}: the place is where the lines cross`, demo.isGoalReached(pair.solution), isSolved);
        }
        await page.expect(`${when}: the sentence`, demo.sentence(),
            `${nameOf(page, 1)}: ${judged(page, pair.one, place)} ${nameOf(page, 2)}: ${judged(page, pair.other, place)}`
            + (isSolved ? pick(` So this is the solution: x is ${x} and y is ${y}.`, ` Das ist also die Lösung: x ist ${x} und y ist ${y}.`) : ''));
    };
    const slide = async (nextX, nextY) => {
        await demo.slide('x', nextX);
        await demo.slide('y', nextY);
        [x, y] = [nextX, nextY];
    };
    const look = async arrows => {
        await demo.choose(arrows ? asArrows : asLines);
        isArrows = arrows;
    };
    const take = async next => {
        await demo.choose(next.name);
        pair = next;
    };

    await expectAll('at the beginning');
    await slide(2, 1);
    await expectAll('where the lines cross');
    await look(true);
    await expectAll('the same as arrows');
    await slide(1.5, 2);
    await expectAll('another mix with 5 to the right');
    await look(false);
    await expectAll('the same on one of the lines');
    await take(SECOND);
    await expectAll('the other two equations');
    await look(true);
    await expectAll('the other two as arrows');
    await slide(1, 3);
    await expectAll('the goal of the other two');
    await look(false);
    await expectAll('the same as lines');
    await take(FIRST);
    await expectAll('back to the first two');
    await look(true);
    await slide(3, 0);
    await expectAll('only a');
    await slide(0, 0);
    await expectAll('nothing of both');
    await take(SECOND);
    await slide(3, 3);
    await expectAll('as far as possible');
    await page.expect('nothing moves by itself', demo.isAtRest(), true);
}

async function oneAfterTheOther(page) {
    const { pick } = page;
    const demo = page.experiment('steps');
    const [write, back, howOften] = [pick('Write it down', 'Aufschreiben'), pick('Back', 'Zurück'), pick('How often?', 'Wie oft?')];
    const [FIRST, SECOND, SECOND_NEW] = ['x + y + z = 6', '2x + 3y + z = 11', 'y − z = −1'];

    const task = (taken, changed, unknown) => pick(
        `Take equation ${taken} away from equation ${changed} so often that ${unknown} disappears.`,
        `Zieh Gleichung ${taken} so oft von Gleichung ${changed} ab, dass ${unknown} verschwindet.`);
    const upwards = pick('Now from the bottom up: the last equation comes first.', 'Jetzt von unten nach oben: Die letzte Gleichung kommt zuerst.');
    const finished = pick('Finished. “Back” undoes the last step.', 'Fertig. „Zurück“ macht den letzten Schritt rückgängig.');
    const writeDown = number => pick(` Write the new equation down: it takes the place of equation ${number}.`, ` Schreib die neue Gleichung auf: Sie ersetzt Gleichung ${number}.`);
    const gone = unknown => pick(`${unknown} has disappeared.`, `${unknown} ist verschwunden.`);
    const always = pick('0 = 0 is always true: it says nothing new.', '0 = 0 stimmt immer: Das sagt nichts Neues.');
    const never = pick('0 = 1 can never be true.', '0 = 1 kann nie stimmen.');
    const bothGone = pick('y has disappeared, and z with it.', 'y ist verschwunden und z gleich mit.');

    // All steps, worked out by hand. "right" is the only position of the slider that makes the unknown disappear, and "left" is what the others leave of it.
    const down = (third, thirdNew, times, end) => [
        { rows: [FIRST, SECOND, third], changed: 2, task: task(1, 2, 'x'), right: 2, next: SECOND_NEW, says: gone('x') + writeDown(2), left: ['', 'x', '', '−x', '−2x'] },
        { rows: [FIRST, SECOND_NEW, third], changed: 3, task: task(1, 3, 'x'), right: times, next: thirdNew, says: gone('x') + writeDown(3),
            left: times === 1 ? ['', '', '−x', '−2x', '−3x'] : ['', '2x', 'x', '', '−x'] },
        { rows: [FIRST, SECOND_NEW, thirdNew], changed: 3, task: task(2, 3, 'y'), right: 1, next: end, left: ['', '', '−y', '−2y', '−3y'],
            says: (end === '3z = 9' ? gone('y') : `${bothGone} ${end === '0 = 0' ? always : never}`) + writeDown(3) },
    ];
    const lists = [
        { name: 'x + 2y + 3z = 14', steps: [
            ...down('x + 2y + 3z = 14', 'y + 2z = 8', 1, '3z = 9'),
            { rows: [FIRST, SECOND_NEW, '3z = 9'], task: upwards, button: pick('Divide by 3', 'Durch 3 teilen'), says: pick(
                'The equations look like stairs now. The last one only has z left: 3z = 9.', 'Die Gleichungen sehen jetzt aus wie eine Treppe. In der letzten gibt es nur noch z: 3z = 9.') },
            { rows: [FIRST, SECOND_NEW, 'z = 3'], task: upwards, button: pick('Put in z = 3', 'z = 3 einsetzen'), says: pick('Both sides divided by 3: z = 3.', 'Beide Seiten durch 3 geteilt: z = 3.') },
            { rows: [FIRST, 'y = 2', 'z = 3'], task: upwards, button: pick('Put in both', 'Beide einsetzen'), says: pick('Equation 2: y − 3 = −1, so y = 2.', 'Gleichung 2: y − 3 = −1, also y = 2.') },
            { rows: ['x = 1', 'y = 2', 'z = 3'], task: finished, button: pick('Put in both', 'Beide einsetzen'), isEnd: true, says: pick(
                'Equation 1: x + 2 + 3 = 6, so x = 1. There is exactly one solution: x = 1, y = 2 and z = 3.',
                'Gleichung 1: x + 2 + 3 = 6, also x = 1. Es gibt genau eine Lösung: x = 1, y = 2 und z = 3.') },
        ] },
        { name: '3x + 4y + 2z = 17', steps: [
            ...down('3x + 4y + 2z = 17', 'y − z = −1', 3, '0 = 0'),
            { rows: [FIRST, SECOND_NEW, '0 = 0'], task: finished, button: write, isEnd: true, says: `${always} ${pick(
                'So there are endlessly many solutions. Two of them for x, y and z: 1, 2, 3 and 3, 1, 2.', 'Also gibt es unendlich viele Lösungen. Zwei davon für x, y und z: 1, 2, 3 und 3, 1, 2.')}` },
        ] },
        { name: '3x + 4y + 2z = 18', steps: [
            ...down('3x + 4y + 2z = 18', 'y − z = 0', 3, '0 = 1'),
            { rows: [FIRST, SECOND_NEW, '0 = 1'], task: finished, button: write, isEnd: true, says: `${never} ${pick(
                'So no three numbers fit all three equations: there is no solution.', 'Also passen keine drei Zahlen zu allen drei Gleichungen: Es gibt keine Lösung.')}` },
        ] },
    ];
    const buttonOf = (list, number) => lists[list].steps[number].button ?? write;

    /** Everything that can be seen after so many steps, with the slider at "count". On the way up there is no slider. */
    const expectStep = async (list, number, count) => {
        const step = lists[list].steps[number];
        const isDown = step.right !== undefined;
        const when = `${lists[list].name}, step ${number + 1}${isDown ? `, ${count} times` : ''}`;
        const rows = step.rows.map((row, i) => `${i + 1} ${row}`);
        for (const [i, row] of rows.entries()) {
            await page.expect(`${when}: equation ${i + 1}`, demo.text(`.row:nth-child(${i + 1})`), row);
        }
        if (!isDown || count === step.right || count === 0) {
            const next = !isDown ? '' : `${pick('new', 'neu')} ${count === 0 ? step.rows[step.changed - 1] : step.next}`;
            await page.expect(`${when}: the new equation`, demo.text('.row.new'), next);
        }
        await page.expect(`${when}: the task`, demo.text('.task'), step.task);
        await page.expect(`${when}: the lists`, await Promise.all(lists.map(({ name }) => demo.isChosen(name))), lists.map((_, i) => i === list));
        if (isDown) {
            await page.expect(`${when}: the slider`, demo.slider(howOften), String(count));
        }
        await page.expect(`${when}: the slider can be seen`, demo.text('.controls > div:not(.presets)'), isDown ? `${howOften} ${count}` : '');
        await page.expect(`${when}: "${buttonOf(list, number)}" is switched off`, demo.isOff(buttonOf(list, number)), isDown ? count !== step.right : step.isEnd === true);
        await page.expect(`${when}: "${back}" is switched off`, demo.isOff(back), number === 0);
        const says = !isDown || count === step.right ? step.says
            : count === 0 ? pick('Nothing has been taken away yet.', 'Noch ist nichts abgezogen.')
            : count < step.right ? pick(`Not often enough: ${step.left[count]} is left.`, `Noch nicht oft genug: ${step.left[count]} bleibt übrig.`)
            : pick(`Too often: ${step.left[count]} is left.`, `Zu oft: ${step.left[count]} bleibt übrig.`);
        await page.expect(`${when}: the sentence`, demo.sentence(), says);
    };

    for (const [list, { name, steps }] of lists.entries()) {
        await demo.choose(name);
        for (const [number, step] of steps.entries()) {
            if (step.right === undefined) {
                await expectStep(list, number);
            } else {
                await expectStep(list, number, 0);
                for (const count of [4, 3, 2, 1].filter(other => other !== step.right).concat(step.right)) { // the right one last
                    await demo.slide(howOften, count);
                    await expectStep(list, number, count);
                }
            }
            if (!step.isEnd) {
                await demo.press(buttonOf(list, number));
            }
        }
        // Back at every step: everything is as it was before the button was pressed, the slider as well
        for (let number = steps.length - 2; number >= 0; number--) {
            await demo.press(back);
            await expectStep(list, number, steps[number].right);
        }
        await demo.press(write);
        await expectStep(list, 1, 0);
    }

    // Another list begins at its beginning, also in the middle of a step. "Back" undoes the step, wherever the slider is.
    await demo.slide(howOften, 2);
    await demo.choose(lists[0].name);
    await expectStep(0, 0, 0);
    await demo.slide(howOften, 2);
    await demo.press(write);
    await demo.slide(howOften, 4);
    await demo.press(back);
    await expectStep(0, 0, 2);
    await demo.choose(lists[2].name);
    await expectStep(2, 0, 0);
    await demo.choose(lists[0].name);

    // With nothing but the keyboard. After the button, the Tab key goes on to "Back" and never to something that is switched off.
    await page.expect('the list has the focus', page.ask('focused'), lists[0].name);
    await page.key('Tab');
    await page.expect('after the lists comes the slider', page.ask('focused'), howOften);
    await page.key('ArrowRight');
    await page.key('ArrowRight');
    await page.settle();
    await expectStep(0, 0, 2);
    await page.key('Tab');
    await page.expect('after the slider comes the button', page.ask('focused'), write);
    await page.key(' ');
    await page.settle();
    await expectStep(0, 1, 0);
    await page.key('Tab');
    await page.expect('after the button comes the way back', page.ask('focused'), back);
    await page.key(' ');
    await page.settle();
    await expectStep(0, 0, 2);

    // On the way up, the button has the focus all the time and only changes its name
    await demo.press(write);
    for (const number of [1, 2]) {
        await demo.slide(howOften, lists[0].steps[number].right);
        await demo.press(write);
    }
    for (const number of [3, 4, 5]) {
        await expectStep(0, number);
        await page.expect('the button keeps the focus', page.ask('focused'), buttonOf(0, number));
        await page.key(' ');
        await page.settle();
    }
    await expectStep(0, 6);
}
