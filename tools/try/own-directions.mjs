// Chapter 9, "Arrows that keep their direction": does everything that its text asks for, and looks whether it happens.
//
//   node tools/try/own-directions.mjs http://localhost:5495/LinearAlgebra

import { F, moved, placeOf, way, written, ZERO } from './matrices.mjs';
import { tryPage } from './try.mjs';

const LONGER_THAN_A_DOUBLE_CLICK = 450; // milliseconds

await tryPage('own-directions', async page => {
    await whichStay(page);
    await page.leave();
});

function isSamePlace([x1, y1], [x2, y2]) {
    return x1 === x2 && y1 === y2;
}

function areOnOneLine([x1, y1], [x2, y2]) {
    return Math.abs(x1 * y2 - y1 * x2) < 1e-9;
}

async function whichStay(page) {
    const { pick } = page;
    const demo = page.experiment('hunt');
    const [ring, caption] = [pick('tip of v', 'Spitze von v'), pick('The matrix makes w out of v', 'Die Matrix macht aus v den Pfeil w')];
    const [move, back] = [pick('Move the plane', 'Ebene bewegen'), pick('Back to rest', 'Zurück zur Ruhe')];
    const [none, one, two, everyOne] = [pick('none', 'keine'), pick('one', 'eine'), pick('two', 'zwei'), pick('every one', 'jede')];
    const keepsItsPlace = pick('Found: this line keeps its place!', 'Gefunden: Diese Gerade behält ihren Platz!');
    const start = [1, 1];

    // The lines of each matrix with the factor, found by hand. "says" is what the sentence calls the factor.
    const twice = { factor: 2, name: pick('times 2', 'mal 2'), says: pick('w lies on the same line and is twice as long: factor 2.', 'w liegt auf derselben Geraden und ist doppelt so lang: Faktor 2.') };
    const half = { factor: 0.5, name: pick('times ½', 'mal ½'), says: pick('w lies on the same line and is half as long: factor ½.', 'w liegt auf derselben Geraden und ist halb so lang: Faktor ½.') };
    const same = { factor: 1, name: pick('times 1', 'mal 1'), says: pick('w is the same arrow: factor 1.', 'w ist derselbe Pfeil: Faktor 1.') };
    const around = { factor: -1, name: pick('times −1', 'mal −1'), says: pick('w lies on the same line, but turned around: factor −1.', 'w liegt auf derselben Geraden, aber umgedreht: Faktor −1.') };
    const pulled = { name: pick('pulled', 'gedehnt'), matrix: [[1.5, 0.5], [1, 1]], lines: [{ along: [2, 1], ...twice }, { along: [1, -1], ...half }], right: two };
    const mirrored = { name: pick('mirrored', 'gespiegelt'), matrix: [[-1, 0], [0, 1]], lines: [{ along: [1, 0], ...around }, { along: [0, 1], ...same }], right: two };
    const slanted = { name: pick('slanted', 'schräg'), matrix: [[1, 0], [1, 1]], lines: [{ along: [1, 0], ...same }], right: one };
    const turned = { name: pick('quarter turn', 'Vierteldrehung'), matrix: [[0, 1], [-1, 0]], lines: [], right: none };
    const larger = { name: pick('twice as large', 'doppelt so groß'), matrix: [[2, 0], [0, 2]], lines: [], right: everyOne };
    const all = [pulled, mirrored, slanted, turned, larger];

    let [chosen, v, found, isNew, answer, isMoved, solved] = [pulled, start, [], false, null, false, []];
    const labelOf = other => solved.includes(other) ? `${other.name} ✓` : other.name;
    const lineOf = place => isSamePlace(place, ZERO) ? undefined
        : chosen === larger ? { along: place, ...twice } : chosen.lines.find(({ along }) => areOnOneLine(along, place));

    /** What there is to be done with the state after the ring has come to a place. */
    const note = next => {
        [v, isMoved] = [next, false];
        const line = lineOf(v);
        isNew = line !== undefined && !found.some(({ along }) => areOnOneLine(along, line.along));
        if (isNew) {
            found.push(line);
        }
        tick();
    };
    const tick = () => {
        if (answer === chosen.right && (chosen === larger || found.length === chosen.lines.length) && !solved.includes(chosen)) {
            solved.push(chosen);
        }
    };

    const sentence = () => {
        if (isMoved) {
            return pick('The whole plane has moved. ', 'Die ganze Ebene hat sich bewegt. ') + [
                pick('You have not found a line through 0 that kept its place.', 'Du hast keine Gerade durch 0 gefunden, die ihren Platz behalten hat.'),
                pick('The line that you have found is still where it was.', 'Die Gerade, die du gefunden hast, ist noch da, wo sie war.'),
                pick('The lines that you have found are still where they were.', 'Die Geraden, die du gefunden hast, sind noch da, wo sie waren.'),
            ][Math.min(found.length, 2)];
        }
        if (isSamePlace(v, ZERO)) {
            return pick('Now v has no length, and neither has w. Such an arrow lies on every line through 0, so it does not count.',
                'Jetzt hat v keine Länge, und w auch nicht. So ein Pfeil liegt auf jeder Geraden durch 0, also zählt er nicht.');
        }
        const [w, line] = [moved(chosen.matrix, v), lineOf(v)];
        const ends = pick(`v leads to ${placeOf(page, v)}, and w to ${placeOf(page, w)}. `, `v führt zu ${placeOf(page, v)} und w zu ${placeOf(page, w)}. `);
        if (!line) {
            const degrees = Math.atan2(v[0] * w[1] - v[1] * w[0], v[0] * w[0] + v[1] * w[1]) * 180 / Math.PI;
            const isExact = Math.abs(degrees - Math.round(degrees)) < 1e-9;
            const size = `${isExact ? '' : pick('about ', 'etwa ')}${Math.round(Math.abs(degrees))}°`;
            return ends + pick(`So v swings round by ${size} to the ${degrees > 0 ? 'left' : 'right'}.`, `Also schwenkt v um ${size} nach ${degrees > 0 ? 'links' : 'rechts'} herum.`);
        }
        return `${ends}${line.says} ${isNew ? keepsItsPlace
            : pick('You already have this line, with every arrow on it.', 'Diese Gerade hast du schon, mit jedem Pfeil darauf.')}`;
    };

    /** Everything that follows from the state above, on the plane, beside it and below it. */
    const expectAll = async (when, hint) => {
        const w = moved(chosen.matrix, v);
        await page.expect(`${when}: the sentence`, demo.sentence(), sentence());
        await page.expect(`${when}: the ring`, demo.ring(ring), { place: v, says: way(page, v), colour: 'chalk' });
        await page.expect(`${when}: the choices`, await Promise.all(all.map(other => demo.isChosen(labelOf(other)))), all.map(other => other === chosen));
        await page.expect(`${when}: the answers`, await Promise.all([none, one, two, everyOne].map(other => demo.isChosen(other))), [none, one, two, everyOne].map(other => other === answer));
        await page.expect(`${when}: the matrix`, demo.numbersIn(`${caption}. a`), chosen.matrix.flat().map(number => written(page, number)));
        await page.expect(`${when}: the hint`, demo.text('.refused'), answer === null ? '' : hint);
        await page.expect(`${when}: the button "${isMoved ? back : move}"`, demo.isOff(isMoved ? back : move), false);

        // The arrows. If they lie on each other, only what goes beyond the shorter one can be seen of the longer one.
        const line = lineOf(v);
        if (!isSamePlace(v, ZERO)) {
            const factor = line?.factor;
            if (factor === 1) {
                await demo.expectArrow('result', ZERO, w);
                await demo.expectName('v = w', 'result', w);
            } else {
                if (factor === 0.5) {
                    await demo.expectLine('chalk', w, v);
                } else {
                    await demo.expectArrow('chalk', ZERO, v);
                }
                if (factor === 2) {
                    await demo.expectLine('result', v, w);
                } else {
                    await demo.expectArrow('result', ZERO, w);
                }
                await demo.expectName('v', 'chalk', v);
                await demo.expectName('w', 'result', w);
            }
        }

        // The lines that have been found, and no others. Each factor is written once, beside the newest of its lines.
        const candidates = chosen === larger ? [[1, 1], [1, 0], [0, 1], [2, 1], [1, -1], [0.5, 1.5]].map(along => ({ along, ...twice })) : [...pulled.lines, ...mirrored.lines, ...slanted.lines];
        for (const candidate of candidates) {
            const isThere = found.some(({ along }) => areOnOneLine(along, candidate.along));
            const [far, near] = [4.9, 4.5].map(length => candidate.along.map(number => number * Math.min(length / Math.abs(candidate.along[0] || 1e-9), (length - 1.2) / Math.abs(candidate.along[1] || 1e-9))));
            const isOneThere = [await demo.hasLine('first', near, far), await demo.hasLine('first', near.map(number => -number), far.map(number => -number))];
            await page.expect(`${when}: the line along ${placeOf(page, candidate.along)}`, isOneThere[0] || isOneThere[1], isThere);
        }
        for (const [i, { along, name, factor }] of found.entries()) {
            const isNamed = !found.slice(i + 1).some(other => other.factor === factor);
            const up = along[1] < 0 || (along[1] === 0 && along[0] < 0) ? along.map(number => -number) : along;
            const end = up.map(number => 5 * number / Math.max(Math.abs(up[0]), 1.3 * Math.abs(up[1])));
            if (isNamed) {
                await demo.expectName(name, 'first', end.map(number => -number), end);
                // Above the line, and on the right of an upright one
                await page.expect(`${when}: the side of "${name}"`, demo.sideOfName(name, 'first', ZERO, end), up[0] > 0 ? 'left' : 'right');
            }
        }
        // Where every line stays, there are so many of them that no name could avoid them all.
        const inTheWay = [[ZERO, v], [ZERO, w], ...chosen === larger ? [] : found.map(({ along }) => [along.map(number => -9 * number), along.map(number => 9 * number)])];
        await page.expect(`${when}: names that something lies on`, demo.crossedOut(...inTheWay), []);
        await page.expect(`${when}: the F`, demo.hasShape('chalk', F.map(corner => moved(isMoved ? chosen.matrix : [[1, 0], [0, 1]], corner))), isMoved);
    };

    // Step by step, first to the side and then up or down. Every place on the way counts.
    const walk = async (...next) => {
        for (const [i, [less, more]] of [['ArrowLeft', 'ArrowRight'], ['ArrowDown', 'ArrowUp']].entries()) {
            while (v[i] !== next[i]) {
                const step = Math.sign(next[i] - v[i]) / 2;
                await demo.keys(ring, step > 0 ? more : less);
                note(v.map((number, k) => k === i ? number + step : number));
            }
        }
    };
    const choose = async next => {
        await demo.choose(labelOf(next));
        [chosen, found, answer] = [next, [], null];
        note(start);
    };
    const say = async next => {
        await demo.choose(next);
        [answer, isMoved] = [next, false];
        tick();
    };
    const toggle = async () => {
        await demo.press(isMoved ? back : move);
        isMoved = !isMoved;
        await page.expect('the plane comes to rest', () => demo.isAtRest(), true);
    };

    const goHalfway = pick('Drag v halfway around 0: on the way, it passes every line once.', 'Zieh v halb um 0 herum: Dabei kommt es an jeder Geraden einmal vorbei.');
    const hints = {
        atLeastOne: `${pick('There is at least one.', 'Mindestens eine gibt es.')} ${goHalfway}`,
        more: `${pick('There are more.', 'Es gibt mehr.')} ${goHalfway}`,
        oneFound: pick('But you have already found one.', 'Aber eine hast du schon gefunden.'),
        twoFound: pick('But you have already found two.', 'Aber du hast schon zwei gefunden.'),
        rightNow: pick('Then v would never swing round. But look: right now it does.', 'Dann würde v nie herumschwenken. Aber sieh hin: Gerade tut es das.'),
        others: pick('Then v would never swing round. Try some other directions.', 'Dann würde v nie herumschwenken. Probier ein paar andere Richtungen aus.'),
        findBoth: pick('Right, there are two. Can you find them?', 'Stimmt, es gibt zwei. Findest du sie?'),
        findOther: pick('Right, there are two. Can you find the other one as well?', 'Stimmt, es gibt zwei. Findest du die andere auch noch?'),
        bothFound: pick('Right, there are these two and no others.', 'Stimmt, es gibt diese beiden und keine andere.'),
        findIt: pick('Right, there is one. Can you find it?', 'Stimmt, es gibt eine. Findest du sie?'),
        onlyThis: pick('Right, there is only this one.', 'Stimmt, es gibt nur diese eine.'),
        slides: pick('There are not so many. If v points up, its tip slides to the right, and if down, to the left. And in between?',
            'So viele nicht. Zeigt v nach oben, rutscht es nach rechts, zeigt es nach unten, nach links. Und dazwischen?'),
        angle: pick('Watch the angle: by how much does v swing round, wherever you drag it?', 'Achte auf den Winkel: Um wie viel schwenkt v herum, egal, wohin du es ziehst?'),
        sameAngle: pick('Right: every arrow swings round by the same angle, so none can stay on its line.', 'Stimmt: Jeder Pfeil schwenkt um denselben Winkel herum, also kann keiner auf seiner Geraden bleiben.'),
        anyDirection: pick('There are more. Is there any direction in which v swings round?', 'Es gibt mehr. Gibt es überhaupt eine Richtung, in der v herumschwenkt?'),
        everywhere: pick('Right: wherever v points, w points in the same direction.', 'Stimmt: Wohin v auch zeigt, w zeigt in dieselbe Richtung.'),
    };

    // The first move: both lines, with every hint on the way. A hint changes as soon as something else is true.
    await expectAll('at the beginning');
    await walk(1.5, 1);
    await walk(1.5, 0); // not past the first line yet
    await walk(1, 0);
    await expectAll('to the right');
    await say(none);
    await expectAll('"none" without a line', hints.atLeastOne);
    await say(two);
    await expectAll('"two" without a line', hints.findBoth);
    await say(everyOne);
    await expectAll('"every one" beside a line', hints.rightNow);
    await walk(0, 0);
    await expectAll('without length', hints.others);
    await walk(1, 0);
    await walk(1, 0.5);
    await expectAll('the first line', hints.others);
    await say(none);
    await expectAll('"none" with a line', hints.oneFound);
    await say(one);
    await expectAll('"one" with a line', hints.more);
    await demo.drag(ring, [2, 1]);
    note([2, 1]);
    await expectAll('further along the same line', hints.more);
    await say(two);
    await expectAll('"two" with one line', hints.findOther);
    await walk(2, -1.5);
    await walk(1.5, -1.5);
    await expectAll('the second line', hints.bothFound);
    await say(one);
    await expectAll('"one" with two lines', hints.twoFound);
    await say(two);
    await expectAll('"two" with two lines', hints.bothFound);
    await walk(-1.5, 1.5);
    await expectAll('the other end of the second line', hints.bothFound);
    await walk(-2, -1);
    await expectAll('the other end of the first line', hints.bothFound);

    // The plane moves, and the lines stay
    await toggle();
    await expectAll('moved', hints.bothFound);
    await toggle();
    await expectAll('back at rest', hints.bothFound);

    // The other moves. Lines, answer and hint of the last one are gone
    await choose(mirrored);
    await expectAll('mirrored');
    await say(one);
    await expectAll('mirrored, "one"', hints.more);
    await walk(1, 0);
    await expectAll('mirrored, turned around', hints.more);
    await walk(2, 0);
    await expectAll('mirrored, turned around with the longest arrow', hints.more);
    await say(two);
    await walk(0, 0);
    await expectAll('mirrored, without length', hints.findOther);
    await walk(0, 1.5);
    await expectAll('mirrored, upright', hints.bothFound);
    await choose(slanted);
    await expectAll('slanted');
    await say(two);
    await expectAll('slanted, "two"', hints.slides);
    await say(one);
    await expectAll('slanted, "one" without the line', hints.findIt);
    await walk(1, 0);
    await expectAll('slanted, level', hints.onlyThis);
    await walk(-2, 0);
    await expectAll('slanted, level to the left', hints.onlyThis);
    await walk(2, -1.5);
    await expectAll('slanted, down', hints.onlyThis);
    await choose(turned);
    await expectAll('quarter turn');
    await say(one);
    await expectAll('quarter turn, "one"', hints.angle);
    await walk(-2, 1);
    await say(everyOne);
    await expectAll('quarter turn, "every one"', hints.rightNow);
    await say(none);
    await expectAll('quarter turn, "none"', hints.sameAngle);
    await toggle();
    await expectAll('quarter turn, moved', hints.sameAngle);
    await choose(larger);
    await expectAll('twice as large');
    await say(none);
    await expectAll('twice as large, "none"', hints.oneFound);
    await say(two);
    await expectAll('twice as large, "two"', hints.anyDirection);
    await walk(1, -1);
    await walk(2, 1);
    await say(everyOne);
    await expectAll('twice as large, "every one"', hints.everywhere);

    // Something else in the middle of a movement: it stops at once, and nothing goes on behind the visitor's back
    const MIDDLE = 500;
    await page.pause(LONGER_THAN_A_DOUBLE_CLICK);
    await choose(pulled);
    await demo.press(move);
    await page.pause(MIDDLE);
    await walk(1, -1);
    await expectAll('the ring in the middle of the move');
    await page.expect('the ring in the middle of the move: nothing goes on', demo.isAtRest(), true);
    await demo.press(move);
    await page.pause(MIDDLE);
    await say(two);
    await expectAll('an answer in the middle of the move', hints.bothFound);
    await page.expect('an answer in the middle of the move: nothing goes on', demo.isAtRest(), true);
    await demo.press(move);
    await page.pause(MIDDLE);
    await choose(turned);
    await expectAll('another matrix in the middle of the move');
    await page.expect('another matrix in the middle of the move: nothing goes on', demo.isAtRest(), true);
    await demo.press(move);
    await page.pause(MIDDLE);
    await demo.press(back);
    await page.expect('back in the middle of the move', () => demo.isAtRest(), true);
    await expectAll('back in the middle of the move');

    // Whoever clicks twice wants the plane to move, and not to come back at once
    await walk(1, 0); // there, neither v nor w is in the way of the F
    await page.pause(LONGER_THAN_A_DOUBLE_CLICK);
    await demo.pressTwice(move);
    isMoved = true;
    await page.expect('a double click', () => demo.isAtRest(), true);
    await expectAll('after a double click');
}
