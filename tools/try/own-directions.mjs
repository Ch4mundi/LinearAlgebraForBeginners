// Chapter 9, "Arrows that keep their direction": does everything that its text asks for, and looks whether it happens.
//
//   node tools/try/own-directions.mjs http://localhost:5495/LinearAlgebra

import { F, moved, placeOf, plus, times, way, written, ZERO } from './matrices.mjs';
import { tryPage } from './try.mjs';

const LONGER_THAN_A_DOUBLE_CLICK = 450; // milliseconds
const DASH = '\u2011'; // one that does not let a new line begin

await tryPage('own-directions', async page => {
    await whichStay(page);
    await againAndAgain(page);
    await rabbits(page);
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

    const placesOfAll = () => Promise.all(all.map(other => demo.whereIs(labelOf(other))));
    const places = await placesOfAll();

    /** Everything that follows from the state above, on the plane, beside it and below it. */
    const expectAll = async (when, hint) => {
        const w = moved(chosen.matrix, v);
        await page.expect(`${when}: the sentence`, demo.sentence(), sentence());
        await page.expect(`${when}: the ring`, demo.ring(ring), { place: v, says: way(page, v), colour: 'chalk' });
        await page.expect(`${when}: the choices`, await Promise.all(all.map(other => demo.isChosen(labelOf(other)))), all.map(other => other === chosen));
        await page.expect(`${when}: the places of the choices, with and without a tick`, await placesOfAll(), places);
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

        // The arc from v to w, in its middle. It is 26 pixels from 0, and there is room for it if v swings far enough.
        const [from, swing] = [Math.atan2(v[1], v[0]), Math.atan2(v[0] * w[1] - v[1] * w[0], v[0] * w[0] + v[1] * w[1])];
        if (!line && Math.abs(swing) > Math.PI / 4) {
            await page.expect(`${when}: the arc from v to w`, demo.hasBeside('chalk-soft', ZERO, [26 * Math.cos(from + swing / 2), -26 * Math.sin(from + swing / 2)]), true);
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
    await walk(-1.5, 0.5);
    await expectAll('slanted, where the name of w would lie on the ring', hints.onlyThis);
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

async function againAndAgain(page) {
    const { pick } = page;
    const demo = page.experiment('again');
    const [ring, more, beginAgain, showParts] = [pick('tip of v', 'Spitze von v'), pick('Once more', 'Noch einmal'), pick('Begin again', 'Von vorn'), pick('Show the two parts', 'Zeig die zwei Teile')];
    const [grows, shrinks] = [pick('times 1.5', 'mal 1,5'), pick('times ½', 'mal ½')];
    const [growing, shrinking] = [pick(`the line “${grows}”`, `der Geraden „${grows}“`), pick(`the line “${shrinks}”`, `der Geraden „${shrinks}“`)];
    const matrix = [[1, 0.5], [0.5, 1]];

    let [v, count, areParts] = [[1, -0.5], 0, false];
    const endAfter = steps => Array.from({ length: steps }).reduce(end => moved(matrix, end), v);
    const partAlongGrowing = ([x, y]) => [(x + y) / 2, (x + y) / 2];
    const isTooFar = ([x, y]) => Math.abs(x) > 4 || Math.abs(y) > 3.5;
    const canGoOn = () => !isSamePlace(v, ZERO) && count < 6 && !isTooFar(endAfter(count + 1));
    const rounded = number => Math.sign(number) * Math.round(Math.abs(number) * 100 + 1e-9) / 100;

    const sentence = () => {
        if (isSamePlace(v, ZERO)) {
            return pick('Now v has no length. 0 keeps its place in every move, so nothing happens here.', 'Jetzt hat v keine Länge. 0 behält bei jeder Bewegung seinen Platz, also passiert hier nichts.');
        }
        const w = endAfter(count);
        const beside = Math.atan2(Math.abs(w[0] - w[1]), Math.abs(w[0] + w[1])) * 180 / Math.PI;
        const size = beside < 1 ? pick('less than 1°', 'weniger als 1°') : `${Math.abs(beside - Math.round(beside)) < 1e-9 ? '' : pick('about ', 'etwa ')}${Math.round(beside)}°`;
        const angle = pick(`Angle to ${growing}: ${size}.`, `Winkel zur Geraden „${grows}“: ${size}.`);
        const [isOnGrowing, isOnShrinking] = [w[0] === w[1], w[0] === -w[1]];
        if (count === 0) {
            const start = pick(`v leads to ${placeOf(page, v)}`, `v führt zu ${placeOf(page, v)}`);
            return isOnGrowing || isOnShrinking
                ? `${start}${pick(' and lies on ', ' und liegt auf ')}${isOnGrowing ? growing : shrinking}.${areParts ? pick(' So it has no part along the other line.', ' Also hat v keinen Teil entlang der anderen Geraden.') : ''}`
                : `${start}. ${angle}${areParts ? pick(' v is made of two parts, one along each line.', ' v besteht aus zwei Teilen, einem entlang jeder Geraden.') : ''}`;
        }
        const shown = w.map(rounded);
        const about = isSamePlace(shown, w) ? '' : pick('about ', 'etwa ');
        const end = pick(`After ${count} ${count === 1 ? 'move' : 'moves'}, w leads to ${about}${placeOf(page, shown)}.`, `Nach ${count} ${count === 1 ? 'Bewegung' : 'Bewegungen'} führt w zu ${about}${placeOf(page, shown)}.`);
        return isOnGrowing ? `${end} ${pick(`It stays on ${growing} and gets longer each time.`, `Es bleibt auf ${growing} und wird jedes Mal länger.`)}`
            : isOnShrinking ? `${end} ${pick(`It stays on ${shrinking} and only gets shorter. v had no part along the other line, so nothing grows.`, `Es bleibt auf ${shrinking} und wird nur kürzer. v hatte keinen Teil entlang der anderen, also wächst nichts.`)}`
            : !canGoOn() ? `${end} ${angle} ${pick('Hardly anything is left of the part along the other line.', 'Vom Teil entlang der anderen Geraden ist kaum noch etwas da.')}`
            : areParts ? `${end} ${angle} ${pick('Each move makes one part 1.5 times as long and the other half as long.', `Jedes Mal wird ein Teil 1,5${DASH}mal und der andere halb so lang.`)}`
            : `${end} ${angle}`;
    };

    /** Everything that follows from the state above. The dots have to be those of the steps until now, and "gone" are places where there must be none any more. */
    const expectAll = async (when, ...gone) => {
        const w = endAfter(count);
        const arrow = count === 0 ? 'chalk' : 'result';
        await page.expect(`${when}: the sentence`, demo.sentence(), sentence());
        await page.expect(`${when}: the ring`, demo.ring(ring), { place: v, says: way(page, v), colour: 'chalk' });
        await page.expect(`${when}: the switch`, demo.isChosen(showParts), areParts);
        await page.expect(`${when}: the matrix`, demo.numbersIn(`${pick('The same matrix every time', 'Jedes Mal dieselbe Matrix')}. a`), matrix.flat().map(number => written(page, number)));
        await page.expect(`${when}: whether the buttons are off`, await Promise.all([more, beginAgain].map(button => demo.isOff(button))), [!canGoOn(), count === 0]);
        await page.expect(`${when}: the hint`, demo.text('.refused'), canGoOn() || isSamePlace(v, ZERO) ? ''
            : count === 6 ? pick('Six moves are enough to see it.', 'Sechs Bewegungen genügen, um es zu sehen.') : pick('The next arrow does not fit into the picture.', 'Der nächste Pfeil passt nicht mehr ins Bild.'));

        const length = Math.hypot(...w);
        if (length > 0.4) {
            await demo.expectArrow(arrow, ZERO, w);
            await demo.expectName(count === 0 ? 'v' : 'w', arrow, w);
        }
        if (count > 0 && !areOnOneLine(v, w)) {
            await demo.expectArrow('chalk', ZERO, v);
        } else if (length < Math.hypot(...v)) {
            await demo.expectLine('chalk', w, v); // the shorter arrow w lies on it
        }
        for (let steps = 1; steps < count; steps++) {
            await page.expect(`${when}: the dot after ${steps} of the moves`, demo.has('result', endAfter(steps)), true);
        }
        for (const place of gone) {
            await page.expect(`${when}: a dot of before at ${placeOf(page, place.map(rounded))}`, demo.has('result', place), false);
        }

        // Both lines with their names, the one with the factor 1.5 at the end where the arrow does not go
        for (const [along, name] of [[[1, 1], grows], [[1, -1], shrinks]]) {
            const isThere = [await demo.hasLine('first', times(3.2, along), times(3.7, along)), await demo.hasLine('first', times(-3.2, along), times(-3.7, along))];
            await page.expect(`${when}: the line "${name}"`, isThere, [true, true]);
        }
        const nameOfGrowing = times(partAlongGrowing(w)[0] > 0 ? -1.7 : 1.7, [1, 1]);
        await demo.expectName(grows, 'first', nameOfGrowing);
        await page.expect(`${when}: the side of "${grows}"`, demo.sideOfName(grows, 'first', ZERO, [1, 1]), nameOfGrowing[0] < 0 ? 'left' : 'right');
        await page.expect(`${when}: the side of "${shrinks}"`, demo.sideOfName(shrinks, 'first', ZERO, [1, -1]), 'left');
        await demo.expectName(shrinks, 'first', [1.7, -1.7]);
        await page.expect(`${when}: names that something lies on`, demo.crossedOut([ZERO, v], [ZERO, w], [[-9, -9], [9, 9]], [[-9, 9], [9, -9]]), []);

        // One part along each line, dashed. Together they lead to the end of the arrow. Those that are too short, or below the arrow itself, cannot be seen.
        const corner = partAlongGrowing(w);
        const rest = plus(w, times(-1, corner));
        if (Math.hypot(...rest) > (page.isPhone ? 0.6 : 0.5) && Math.hypot(...corner) > 0.3) {
            await page.expect(`${when}: the part from the corner to the end`, demo.hasLine(arrow, plus(corner, times(0.1, rest)), plus(corner, times(0.6, rest))), areParts);
            if (areParts) {
                if (Math.hypot(...rest) > 0.6) {
                    await page.expect(`${when}: the part from the corner is dashed`, demo.isDashed(arrow, corner, w), true);
                }
                await page.expect(`${when}: the part from 0 to the corner`, demo.hasLine(arrow, times(0.4, corner), corner), true);
            }
        }
    };
    const once = async () => {
        await demo.press(more);
        count++;
    };
    const comeToRest = when => page.expect(`${when}: comes to rest`, () => demo.isAtRest(), true);
    const isStillAtRest = when => page.expect(`${when}: nothing goes on`, demo.isAtRest(), true);

    // To the end, with the two parts and without them
    await expectAll('again, at the beginning');
    await demo.choose(showParts);
    areParts = true;
    await expectAll('again, two parts');
    await once();
    await expectAll('again, one move');
    await once();
    await once();
    await comeToRest('again, three moves');
    await expectAll('again, three moves');
    await demo.choose(showParts);
    areParts = false;
    await once();
    await once();
    await once();
    await comeToRest('again, six moves');
    await expectAll('again, six moves');
    await demo.choose(showParts);
    areParts = true;
    const dots = [2, 3, 5].map(endAfter);
    await demo.press(beginAgain);
    count = 0;
    await expectAll('again, from the beginning', ...dots);

    // An arrow that never turns to the strong line
    await demo.drag(ring, [1, -1]);
    v = [1, -1];
    await expectAll('again, the exception');
    await once();
    await comeToRest('again, the exception after a move');
    await expectAll('again, the exception after a move');
    await once();
    await comeToRest('again, the exception after two moves');
    await expectAll('again, the exception after two moves');

    // In the middle of a movement: another arrow, back to the beginning, the switch, one move more. A double click means two moves, and never the beginning.
    const MIDDLE = 250;
    await demo.keys(ring, 'ArrowUp', 2);
    [v, count] = [[1, 0], 0];
    await once();
    await once();
    await page.pause(MIDDLE);
    const lastDot = endAfter(1);
    await demo.keys(ring, 'ArrowUp', 2);
    [v, count] = [[1, 1], 0];
    await isStillAtRest('again, the ring in the middle of a move');
    await expectAll('again, the ring in the middle of a move', lastDot);
    await once();
    await page.pause(MIDDLE);
    await demo.press(beginAgain);
    count = 0;
    await isStillAtRest('again, the beginning in the middle of a move');
    await expectAll('again, the beginning in the middle of a move');
    await demo.keys(ring, 'ArrowLeft', 2);
    v = [0, 1];
    await once();
    await page.pause(MIDDLE);
    await demo.choose(showParts);
    areParts = false;
    await isStillAtRest('again, the switch in the middle of a move');
    await expectAll('again, the switch in the middle of a move');
    await demo.pressTwice(more);
    count += 2;
    await comeToRest('again, a double click');
    await expectAll('again, a double click');
    await once();
    await comeToRest('again, no room for another arrow');
    await expectAll('again, no room for another arrow');

    // Without a length
    await demo.keys(ring, 'ArrowDown', 2);
    [v, count] = [ZERO, 0];
    await expectAll('again, without a length');

    // With the keyboard only
    await demo.keys(ring, 'ArrowLeft');
    await demo.keys(ring, 'ArrowDown', 2);
    v = [-0.5, -1];
    await page.key('Tab');
    await page.expect('after the ring comes the switch', page.ask('focused'), showParts);
    await page.key(' ');
    areParts = true;
    await page.key('Tab');
    await page.expect('after the switch comes the button', page.ask('focused'), more);
    for (let i = 0; i < 3; i++) {
        await page.key(' ');
    }
    count = 3;
    await comeToRest('again, with the keyboard');
    await expectAll('again, with the keyboard');
    await page.key('Tab');
    await page.expect('after the button comes the way back', page.ask('focused'), beginAgain);
    await page.key(' ');
    count = 0;
    await page.settle();
    await expectAll('again, back with the keyboard');
}

async function rabbits(page) {
    const { pick } = page;
    const demo = page.experiment('rabbits');
    const [adultPairs, youngPairs] = [pick('Adults', 'Erwachsene'), pick('Young', 'Junge')];
    const [later, beginAgain, strong] = [pick('One month later', 'Einen Monat später'), pick('Begin again', 'Von vorn'), pick('times 1.618', 'mal 1,618')];
    const golden = [0.850651, 0.525731]; // along (1.618, 1), with the length 1

    let [start, month] = [[0, 1], 0];
    const pairsUntilNow = () => {
        const all = [start];
        while (all.length <= month) {
            const [adults, young] = all.at(-1);
            all.push([adults + young, adults]); // the young ones grow up, and each adult pair has a young one
        }
        return all;
    };
    const quotient = ([adults, young]) => young === 0 ? '–' : written(page, (adults / young).toFixed(3));
    const tipOf = ([adults, young], length = 3) => times(length / Math.hypot(adults, young), [adults, young]);
    const degrees = ([adults, young]) => {
        const angle = Math.atan2(young, adults) * 180 / Math.PI;
        return Math.abs(angle - Math.round(angle)) < 1e-9 ? `${Math.round(angle)}°` : pick(`about ${angle.toFixed(1)}°`, `etwa ${written(page, angle.toFixed(1))}°`);
    };
    const isSettled = all => month > 0 && quotient(all.at(-1)) !== '–' && quotient(all.at(-1)) === quotient(all.at(-2));

    const expectAll = async (when, ...gone) => {
        const all = pairsUntilNow();
        const [adults, young] = all.at(-1);
        const areNone = adults + young === 0;
        await page.expect(`${when}: the sliders`, [await demo.slider(adultPairs), await demo.slider(youngPairs)], start.map(String));
        await page.expect(`${when}: whether the buttons are off`, await Promise.all([later, beginAgain].map(button => demo.isOff(button))), [month === 12 || areNone, month === 0]);
        await page.expect(`${when}: the table`, demo.table(), Array.from({ length: 13 }, (_, i) => i <= month ? [`${i}`, `${all[i][0]}`, `${all[i][1]}`, quotient(all[i])] : [`${i}`, '', '', '']));
        await page.expect(`${when}: the row that is marked`, demo.text('tbody .now th'), `${month}`);
        const time = month === 0 ? pick('At the beginning', 'Am Anfang') : month === 1 ? pick('After 1 month', 'Nach 1 Monat') : pick(`After ${month} months`, `Nach ${month} Monaten`);
        await page.expect(`${when}: the sentence`, demo.sentence(), areNone ? pick('No rabbits at all: then there are none next month either.', 'Gar keine Kaninchen: Dann gibt es auch nächsten Monat keine.') : [
            pick(`${time}: ${adults} adult ${adults === 1 ? 'pair' : 'pairs'} and ${young} young ${young === 1 ? 'pair' : 'pairs'}.`,
                `${time}: ${adults} ${adults === 1 ? 'erwachsenes Paar' : 'erwachsene Paare'} und ${young} ${young === 1 ? 'junges Paar' : 'junge Paare'}.`),
            pick(`Direction of the arrow: ${degrees([adults, young])}.`, `Richtung des Pfeils: ${degrees([adults, young])}.`),
            ...isSettled(all) ? [pick('It hardly changes now. Each month, there are about 1.618 times as many.', `Sie ändert sich kaum noch. Jeden Monat sind es etwa 1,618${DASH}mal so viele.`)]
                : month > 0 ? [pick(`A month before, it was ${degrees(all.at(-2))}.`, `Einen Monat vorher war sie ${degrees(all.at(-2))}.`)] : [],
        ].join(' '));

        // Adults to the right and young ones up, always equally long. The directions of before are thin lines, as far as the arrow does not lie on them.
        if (areNone) {
            await page.expect(`${when}: an arrow without rabbits`, demo.has('result', tipOf([0, 1], 2)), false);
        } else {
            await demo.expectArrow('result', ZERO, tipOf([adults, young]));
        }
        for (const before of all.slice(0, -1)) {
            if (Math.abs(Math.atan2(before[1], before[0]) - Math.atan2(young, adults)) > 0.03) {
                // The arrow may still hide it on the last steps of its way, when it nearly points where it should.
                await page.expect(`${when}: the direction of ${placeOf(page, before)}`, () => demo.hasLine('chalk-soft', tipOf(before, 1.8), tipOf(before, 2.9)), true);
            }
        }
        for (const before of gone) {
            await page.expect(`${when}: the direction of ${placeOf(page, before)} is gone`, demo.hasLine('chalk-soft', tipOf(before, 1.8), tipOf(before, 2.9)), false);
        }
        await page.expect(`${when}: the line that keeps its place`, demo.hasLine('first', times(3.2, golden), times(4.4, golden)), isSettled(all));
        if (isSettled(all)) {
            await demo.expectName(strong, 'first', ZERO, times(5.1, golden));
            await page.expect(`${when}: the side of "${strong}"`, demo.sideOfName(strong, 'first', ZERO, golden), 'left');
        }
        if (young > 0 || areNone) {
            await demo.expectArrow('chalk-soft', ZERO, [4.3, 0]); // otherwise the arrow lies on it
        }
        await demo.expectName(pick('adults', 'Erwachsene'), 'chalk-soft', ZERO, [4.3, 0]);
        await demo.expectName(pick('young', 'Junge'), 'chalk-soft', ZERO, [0, 3.4]);
        await page.expect(`${when}: names that something lies on`, demo.crossedOut(...areNone ? [] : [[ZERO, tipOf([adults, young])]], [ZERO, [4.3, 0]], [ZERO, [0, 3.4]], ...isSettled(all) ? [[times(-9, golden), times(9, golden)]] : []), []);
    };
    const wait = async months => {
        for (let i = 0; i < months; i++) {
            await demo.press(later);
            month++;
        }
    };
    const slide = async (slider, value) => {
        await demo.slide(slider, value);
        start = slider === adultPairs ? [value, start[1]] : [start[0], value];
        month = 0;
    };
    const isStillAtRest = when => page.expect(`${when}: nothing goes on`, demo.isAtRest(), true);

    // A year with one young pair
    await expectAll('rabbits, at the beginning');
    for (const months of [1, 1, 1, 2, 5, 1, 1]) {
        await wait(months);
        await expectAll(`rabbits, after ${month} months`);
    }
    await demo.press(beginAgain);
    month = 0;
    await expectAll('rabbits, from the beginning', [1, 1], [2, 1], [3, 2]);

    // As many as possible, and none at all
    await slide(adultPairs, 3);
    await expectAll('rabbits, three adult pairs and a young one');
    await slide(youngPairs, 3);
    await wait(12);
    await expectAll('rabbits, a year with three of each');
    await slide(youngPairs, 0);
    await expectAll('rabbits, only adult ones', [1, 1], [2, 1], [3, 2]);
    await slide(adultPairs, 0);
    await expectAll('rabbits, none');

    // In the middle of a movement: a slider, back to the beginning. A double click means two months.
    const MIDDLE = 250;
    await slide(youngPairs, 2);
    await wait(1);
    await page.pause(MIDDLE);
    await slide(adultPairs, 1);
    await isStillAtRest('rabbits, a slider in the middle of a month');
    await expectAll('rabbits, a slider in the middle of a month');
    await wait(1);
    await page.pause(MIDDLE);
    await demo.press(beginAgain);
    month = 0;
    await isStillAtRest('rabbits, the beginning in the middle of a month');
    await expectAll('rabbits, the beginning in the middle of a month');
    await demo.pressTwice(later);
    month = 2;
    await expectAll('rabbits, a double click');

    // With the keyboard only
    await slide(adultPairs, 2);
    await page.key('Tab');
    await page.expect('after the adult ones come the young ones', page.ask('focused'), youngPairs);
    await page.key('ArrowLeft');
    start = [2, 1];
    await page.key('Tab');
    await page.expect('after the sliders comes the button', page.ask('focused'), later);
    for (let i = 0; i < 12; i++) {
        await page.key(' ');
    }
    month = 12;
    await page.settle();
    await expectAll('rabbits, a year with the keyboard');
    await page.key('Tab');
    await page.expect('after the button comes the way back', page.ask('focused'), beginAgain);
    await page.key(' ');
    month = 0;
    await page.settle();
    await expectAll('rabbits, back with the keyboard');
}
