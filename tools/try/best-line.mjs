// Chapter 11, "The best line": the squares of all mistakes, first on the plane and then as a distance in space.
//
//   node tools/try/best-line.mjs http://localhost:5495/LinearAlgebra
//
// Every line, square and place has been worked out here once more, and not with the numbers of the app.

import { tryPage } from './try.mjs';

const MEASURED = [1.5, 0.5, 2, 3.5, 2.5]; // the five points
const PLANT = [1.5, 2, 5.5]; // the three heights
const [A, B] = [[0, 1, 2], [1, 1, 1]];

const total = values => values.reduce((sum, value) => sum + value, 0);
const squared = values => total(values.map(value => value * value));
const dot = (one, other) => total(one.map((value, i) => value * other[i]));
const unit = way => way.map(value => value / Math.hypot(...way));
const isClose = (one, other, reach) => Math.hypot(...one.map((value, i) => value - other[i])) <= reach;
const rounded = place => place.map(value => Number(value.toFixed(2)));

/** How far a line misses each point. "left" and "right" are its heights at the first and at the last one. */
const mistakesOf = ({ left, right, heights }) => heights.map((height, x) => height - left - x * (right - left) / (heights.length - 1));
/** The best line through five points at 0 to 4: 30m + 10n and 10m + 5n are known, so twice the second one is taken away from the first. */
const bestFor = heights => {
    const m = (total(heights.map((height, x) => x * height)) - 2 * total(heights)) / 10;
    const n = total(heights) / 5 - 2 * m;
    return { left: n, right: n + 4 * m, heights };
};

/**
 * What is wrong in a drawing: { lines, shapes, dots, rings } should be this line with these points, and a square straight up or down from each point to the
 * line, on the left of a point above it and on the right of a point below it. "" if nothing is.
 */
const faultsIn = ({ lines, shapes, dots }, { left, right, heights }, hasSquares) => {
    const at = x => left + x * (right - left) / (heights.length - 1);
    // On the way, a line may pass a point so closely that nobody can say whether there should be a square. Such a one may be there, but need not.
    const squares = smallest => heights.map((height, x) => ({ x, height, size: height - at(x) }))
        .filter(({ size }) => hasSquares && Math.abs(size) > smallest)
        .map(({ x, height, size }) => [[x, height], [x, height - size], [x - size, height - size], [x - size, height]]);
    const isIn = (corners, all) => all.some(others => corners.every(corner => others.some(other => isClose(corner, other, 0.03))));
    const seen = shapes.map(({ corners }) => corners).filter(corners => Math.hypot(corners[0][0] - corners[2][0], corners[0][1] - corners[2][1]) > 0.03);
    return [
        ...(lines.length === 1 && lines[0].colour === 'result' && lines[0].corners.every(([x, y]) => Math.abs(y - at(x)) < 0.03) ? [] : [`the line is ${JSON.stringify(lines.map(({ corners }) => corners.map(rounded)))}`]),
        ...(dots.length === heights.length && heights.every((height, x) => dots.some(({ place, colour }) => colour === 'chalk' && isClose(place, [x, height], 0.03))) ? [] : [`the points are at ${JSON.stringify(dots.map(({ place }) => rounded(place)))}`]),
        ...squares(0.05).filter(square => !isIn(square, seen)).map(square => `the square at ${square[0]} is missing`),
        ...seen.filter(square => !isIn(square, squares(0))).map(square => `there is a square with the corners ${JSON.stringify(square.map(rounded))}`),
        ...(shapes.every(({ colour }) => colour === 'result') ? [] : ['a square has another colour']),
    ].join(', ');
};

await tryPage('best-line', async page => {
    const { pick } = page;
    const number = value => pick(`${value}`, `${value}`.replace('.', ',')).replace('-', '\u2212');
    const about = (value, digits = 2) => Number(value.toFixed(digits)) === Number(value.toFixed(9)) ? number(Number(value.toFixed(9))) : `${pick('about', 'etwa')} ${number(value.toFixed(digits))}`;
    const added = sum => pick(`The squares add up to ${about(sum)}.`, `Die Quadrate ergeben zusammen ${about(sum)}.`);

    // ---- Lay the line as well as you can ----

    const fit = page.experiment('fit');
    const [byEye, withSquares, points] = [pick('the line, by eye', 'die Gerade, nach Augenmaß'), pick('the line, with squares', 'die Gerade, mit Quadraten'), pick('the points', 'die Punkte')];
    const show = pick('Show the best line', 'Beste Gerade anzeigen');
    const [leftEnd, rightEnd] = [pick('left end of the line', 'linkes Ende der Geraden'), pick('right end of the line', 'rechtes Ende der Geraden')];
    const point = x => pick(`point at ${x}`, `Punkt bei ${x}`);
    const best = pick('There is no smaller sum: this is the best line.', 'Eine kleinere Summe gibt es nicht: Das ist die beste Gerade.');
    /** The drawing, its rings and the sentence, all at once. */
    const expectLine = async (when, picture, hasSquares, sentence) => {
        await page.expect(`${when}: what is wrong in the drawing`, async () => faultsIn(await fit.drawing(), picture, hasSquares), '');
        const { left, right, heights } = picture;
        const wanted = await fit.isChosen(points) ? heights.map((height, x) => ({ name: point(x), place: [x, height] })) : [{ name: leftEnd, place: [0, left] }, { name: rightEnd, place: [4, right] }];
        await page.expect(`${when}: the rings`, async () => (await fit.drawing()).rings, wanted);
        await page.expect(`${when}: the sentence`, () => fit.sentence(), sentence);
    };
    /** Every picture on the way fits together, and nothing jumps. "between" says how the line and the points should be after a share of the way. */
    const expectWay = async (when, course, from, to) => {
        const between = share => ({
            left: from.left + share * (to.left - from.left), right: from.right + share * (to.right - from.right),
            heights: from.heights.map((height, x) => height + share * (to.heights[x] - height)),
        });
        // How far it has come can be seen at whatever moves farthest.
        const all = ({ left, right, heights }) => [left, right, ...heights];
        const ways = all(to).map((value, i) => value - all(from)[i]);
        const farthest = ways.reduce((one, way, i) => Math.abs(way) > Math.abs(ways[one]) ? i : one, 0);
        const seen = ({ lines: [{ corners: [[x1, y1], [x2, y2]] }], dots }) => {
            const at = x => y1 + (x - x1) * (y2 - y1) / (x2 - x1);
            return all({ left: at(0), right: at(4), heights: MEASURED.map((_, x) => dots.find(({ place }) => Math.abs(place[0] - x) < 0.03)?.place[1]) })[farthest];
        };
        const shares = course.map(frame => (seen(frame) - all(from)[farthest]) / ways[farthest]);
        const moving = course.slice(1); // the first picture is that before it, perhaps without squares
        await page.expect(`${when}: the first picture is where it was, and the last one at the end, on the way ${shares.map(share => share.toFixed(2)).join(' ')}`, [shares[0], shares[1] < 0.3, shares.at(-1)], [0, true, 1]);
        await page.expect(`${when}: ${course.length} pictures without a jump`, course.length > 8 && shares.slice(1).every((share, i) => share >= shares[i] - 0.001 && share - shares[i] < 0.25), true);
        await page.expect(`${when}: what is wrong on the way`, moving.map((frame, i) => faultsIn(frame, between(shares[i + 1]), true)).filter(faults => faults !== '').slice(0, 2), []);
        const rings = moving.flatMap(({ rings }, i) => rings.filter(({ name, place }) => {
            const { left, right, heights } = between(shares[i + 1]);
            const y = name === leftEnd ? left : name === rightEnd ? right : heights[Math.round(place[0])];
            return Math.abs(place[1] - y) > 0.06;
        }).map(({ name }) => name));
        await page.expect(`${when}: rings that are not where they belong on the way`, rings, []);
    };

    // By eye: no square, no sum, and no best line for those who have not looked yet.
    const line = (left, right, heights = MEASURED) => ({ left, right, heights });
    const byEyeSentence = (left, right) => pick(
        `Your line is at height ${number(left)} on the left and at height ${number(right)} on the right. When you are happy with it, choose “${withSquares}”.`,
        `Deine Gerade liegt links auf Höhe ${number(left)} und rechts auf Höhe ${number(right)}. Wenn du zufrieden bist, wähle „${withSquares}“.`);
    await expectLine('at first', line(3, 1), false, byEyeSentence(3, 1));
    await page.expect('the choice at first, and the button', [await fit.isChosen(byEye), await fit.isOff(show)], [true, true]);
    await fit.drag(leftEnd, [0, 1]);
    await expectLine('after dragging the left end', line(1, 1), false, byEyeSentence(1, 1));
    await fit.drag(rightEnd, [4, 1.5]);
    await page.expect('what the ring says', (await fit.ring(rightEnd)).says, pick('height 1.5', 'Höhe 1,5'));

    // With squares: the sum, the smallest one so far, and squares that cover as much as the sentence says.
    await fit.choose(withSquares);
    const sumOf = picture => squared(mistakesOf(picture));
    const [soFar, smallest] = [pick('That is your smallest sum so far.', 'Das ist bisher deine kleinste Summe.'), sum => pick(`Your smallest sum so far is ${about(sum)}.`, `Deine kleinste Summe bisher ist ${about(sum)}.`)];
    await expectLine('with squares', line(1, 1.5), true, `${added(sumOf(line(1, 1.5)))} ${soFar}`);
    await fit.keys(rightEnd, 'ArrowUp');
    await expectLine('a better line', line(1, 2), true, `${added(sumOf(line(1, 2)))} ${soFar}`);
    await fit.keys(leftEnd, 'ArrowUp', 6);
    const onTheWay = Math.min(...[1, 1.5, 2, 2.5, 3, 3.5, 4].map(left => sumOf(line(left, 2))));
    await expectLine('the largest squares', line(4, 2), true, `${added(sumOf(line(4, 2)))} ${smallest(onTheWay)}`);
    const onTop = (demo, heights) => Promise.all(heights.map((height, x) => demo.has('chalk', [x, height], 0)));
    await page.expect('the points lie on top of the squares and of the line', () => onTop(fit, MEASURED), MEASURED.map(() => true));
    await fit.keys(leftEnd, 'ArrowDown', 4);

    await page.expect('the best line, worked out here', bestFor(MEASURED), line(1, 3));
    const course = await fit.courseOfDrawing('button', show);
    await expectWay('the way to the best line', course, line(2, 2), line(1, 3));
    await expectLine('the best line', line(1, 3), true, `${added(2.5)} ${best}`);
    for (const corners of [[[0, 1.5], [0, 1], [-0.5, 1], [-0.5, 1.5]], [[1, 0.5], [1, 1.5], [2, 1.5], [2, 0.5]], [[3, 3.5], [3, 2.5], [2, 2.5], [2, 3.5]], [[4, 2.5], [4, 3], [4.5, 3], [4.5, 2.5]]]) {
        await fit.expectShape('result', corners);
    }
    await fit.choose(byEye);
    await expectLine('by eye again', line(1, 3), false, byEyeSentence(1, 3));
    await fit.rememberDrawing();
    await fit.choose(withSquares);
    await expectLine('with squares again', line(1, 3), true, `${added(2.5)} ${best}`);
    // The outline of each square stands out by one pixel on every side.
    const [area, edge] = [await fit.changedArea(), 1 / (await fit.pixelsPerStep())];
    const covered = total([0.5, 1, 1, 0.5].map(side => (side + 2 * edge) ** 2));
    await page.expect(`the squares cover ${area.toFixed(2)}, and with their outlines 2.5 becomes ${covered.toFixed(2)}`, Math.abs(area - covered) < 0.12, true);

    // Now the points move, and the best line follows. One of them pulls it far away: this is what the text says about the price.
    await fit.choose(points);
    const bestSentence = picture => pick(
        `The best line is at height ${number(picture.left)} on the left and at height ${number(picture.right)} on the right. `,
        `Die beste Gerade liegt links auf Höhe ${number(picture.left)} und rechts auf Höhe ${number(picture.right)}. `)
        + (sumOf(picture) < 1e-9 ? pick('It goes through all five points, so no square is left.', 'Sie geht durch alle fünf Punkte, also bleibt kein Quadrat übrig.') : added(sumOf(picture)));
    await expectLine('the points', line(1, 3), true, bestSentence(line(1, 3)));
    await page.expect('the button without a line of the visitor', await fit.isOff(show), true);
    await fit.drag(point(4), [4, 0]);
    const pulled = bestFor([1.5, 0.5, 2, 3.5, 0]);
    await page.expect('the line that is pulled down', pulled, line(1.5, 1.5, [1.5, 0.5, 2, 3.5, 0]));
    await expectLine('the last point far below', pulled, true, bestSentence(pulled));
    await page.expect('the sum of the text', sumOf(pulled), 7.5);
    await fit.keys(point(2), 'ArrowUp');
    const tenths = { left: 1.6, right: 1.6, heights: [1.5, 0.5, 2.5, 3.5, 0] };
    await expectLine('a point in the middle lifts it', tenths, true, bestSentence(tenths));
    await expectWay('back to the measured points', await fit.courseOfDrawing('choice', withSquares), tenths, line(1, 3));

    // Another choice in the middle of a movement: it goes on from where the line is, and not from where the line was going to.
    await fit.keys(leftEnd, 'ArrowUp', 5);
    await fit.press(show);
    const lefts = (await fit.courseOfDrawing('choice', points)).map(({ lines: [{ corners: [[x1, y1], [x2, y2]] }] }) => y1 - x1 * (y2 - y1) / (x2 - x1));
    await page.expect(`another choice in the middle of the way: the left end goes on from there, ${lefts.map(left => left.toFixed(2)).join(' ')}`,
        [lefts[0] > 1.2, lefts.slice(1).every((left, i) => Math.abs(left - lefts[i]) < 0.7), Math.abs(lefts.at(-1) - 1) < 0.02], [true, true, true]);
    await fit.choose(withSquares);

    // A key in the middle of a movement: nothing jumps, and nothing goes on.
    await fit.keys(leftEnd, 'ArrowUp', 5);
    await fit.press(show);
    await page.pause(300);
    await fit.keys(leftEnd, 'ArrowUp');
    await expectLine('a key in the middle of the way', line(1.5, 3), true, `${added(sumOf(line(1.5, 3)))} ${smallest(2.5)}`);
    await page.expect('nothing goes on after that', await fit.isAtRest(), true);

    // All on one line, only with the keyboard: every square disappears.
    await page.ask('focus', 'fit', 'choice', withSquares);
    await page.key('ArrowDown');
    await page.expect('the choice with an arrow key', () => fit.isChosen(points), true);
    await page.ask('focus', 'fit', 'ring', point(0));
    for (const [key, times] of [['ArrowDown', 1], ['ArrowUp', 2], [null, 0], ['ArrowDown', 2], ['ArrowUp', 1]]) {
        for (let i = 0; i < times; i++) {
            await page.key(key);
        }
        await page.key('Tab');
    }
    const straight = line(1, 3, [1, 1.5, 2, 2.5, 3]);
    await expectLine('all points on one line', straight, true, bestSentence(straight));
    await page.expect('no square is left', (await fit.drawing()).shapes, []);
    await page.preferLessMotion();
    const jump = await fit.courseOfDrawing('choice', byEye);
    await page.expect('without a movement', [jump.length, faultsIn(jump.at(-1), line(1.5, 3), false)], [2, '']);
    await page.preferLessMotion(false);

    // ---- The same search in space ----

    const foot = page.experiment('foot');
    const [m, n] = [pick('m: growth per week', 'm: Wachstum pro Woche'), pick('n: height at the beginning', 'n: Höhe am Anfang')];
    const [goal, mix, mistakes] = [pick('goal', 'Ziel'), pick('mix', 'Mischung'), pick('mistakes', 'Fehler')];
    const VIEWS = { slanted: { name: pick('Slanted', 'Schräg'), from: [3, 4, -7] }, along: { name: pick('Along the sheet', 'Entlang der Ebene'), from: [1, 0, -1] } };
    /** Where a place is on the canvas, in pixels. The app is only asked where 0 is, and how long a step is. */
    const look = async ({ from }) => {
        const [x, y, z] = unit(from);
        const right = unit([-z, 0, x]);
        const up = [-right[2] * y, right[2] * x - right[0] * z, right[0] * y];
        const [zero, ...ends] = await foot.pixelsOf([[0, 0, 0], [1, 0, 0], [0, 1, 0], [0, 0, 1]]);
        const step = Math.max(...ends.map(end => Math.hypot(end[0] - zero[0], end[1] - zero[1]))) / Math.max(...[0, 1, 2].map(i => Math.hypot(right[i], up[i])));
        const flat = way => [dot(way, right), -dot(way, up)];
        return { step, flat, place: place => flat(place).map((value, i) => zero[i] + step * value) };
    };
    /** The name of the colour that is closest to this one, whatever the light is like. */
    const nameOf = colour => {
        if (colour === '') {
            return '';
        }
        const hue = value => [1, 3, 5].map(i => parseInt(value.slice(i, i + 2), 16)).map((channel, _, all) => channel / Math.max(...all));
        const all = { first: '#ffc62a', second: '#ff6976', result: '#2fcbf0', chalk: '#f6f8fd', soft: '#b7c5e0' };
        return Object.keys(all).reduce((one, other) => Math.hypot(...hue(all[other]).map((value, i) => value - hue(colour)[i])) < Math.hypot(...hue(all[one]).map((value, i) => value - hue(colour)[i])) ? other : one);
    };
    /** Both pictures, the columns and the sentence for the same two numbers. */
    const expectBoth = async (view, growth, start) => {
        const when = `m = ${growth}, n = ${start}`;
        const end = [0, 1, 2].map(week => growth * week + start);
        const way = PLANT.map((height, week) => height - end[week]);
        const isBest = dot(way, A) === 0 && dot(way, B) === 0;
        const picture = { left: end[0], right: end[2], heights: PLANT };
        await page.expect(`${when}: what is wrong on the plane`, async () => faultsIn(await foot.drawing(), picture, true), '');
        await page.expect(`${when}: the points can be seen and lie on top`, () => onTop(foot, PLANT), PLANT.map(() => true));
        await page.expect(`${when}: the sentence`, foot.sentence(), [
            added(squared(way)),
            pick(`In space, the mix is ${about(Math.hypot(...way))} away from the goal. The square of that is ${number(squared(way))} too.`,
                `Im Raum ist die Mischung ${about(Math.hypot(...way))} vom Ziel entfernt. Das Quadrat davon ist auch ${number(squared(way))}.`),
            isBest ? pick('There is no shorter way: this one is at a right angle to both arrows.', 'Kürzer geht es nicht: Der Weg steht im rechten Winkel zu beiden Pfeilen.')
                : pick('There is a shorter way: this one is not at a right angle to both arrows.', 'Es geht noch kürzer: Der Weg steht nicht im rechten Winkel zu beiden Pfeilen.'),
        ].join(' '));
        await page.expect(`${when}: the columns`, await Promise.all([goal, mix, mistakes].map(box => foot.numbersIn(box))), [PLANT, end, way].map(column => column.map(number)));

        const { place, flat } = await look(view);
        const all = await foot.namesInSpace();
        const names = all.filter(({ text }) => text.includes('·')).map(({ text, colour }) => [text, colour]);
        await page.expect(`${when}: the names of the arrows`, names.sort(), [...(growth > 0 ? [[`${number(growth)} · a`, 'first']] : []), ...(start > 0 ? [[`${number(start)} · b`, 'second']] : [])].sort());
        const dots = [place(PLANT), place(end)];
        const covered = all.filter((one, i) => all.some((other, j) => i !== j && [0, 1].every(k => Math.abs(one.at[k] - other.at[k]) < one.reach[k] + other.reach[k]))
            || dots.some(spot => [0, 1].every(k => Math.abs(one.at[k] - spot[k]) < one.reach[k] + 3)));
        await page.expect(`${when}: names that lie on another one or on a dot`, covered.map(({ text }) => text), []);
        // Points on both arrows and on the way, and one on each leg of the sign for a right angle. It is 14 pixels long. Everywhere else, no sign may be
        // left, neither at this mix nor at the best one.
        const ofA = A.map(value => growth * value);
        const between = (from, to, share) => from.map((value, i) => value + share * (to[i] - value));
        const signAt = (mix, toGoal) => [[14, 7], [7, 14]].map(([far, aside]) => place(mix).map((value, i) => value + far * flat(unit(toGoal))[i] + aside * flat(unit(B))[i]));
        const signs = [...signAt(end, way), ...(isBest ? [] : signAt([1, 3, 5], [0.5, -1, 0.5]))];
        const spots = [
            ...(growth > 0 ? [0.3, 0.45, 0.6].map(share => ['first', place(between([0, 0, 0], ofA, share))]) : []),
            ...(start > 0 ? [0.3, 0.45, 0.6].map(share => ['second', place(between(ofA, end, share))]) : []),
            ['result', place(end)], ...[0.5, 0.7].map(share => ['result', place(between(end, PLANT, share))]),
            ['chalk', place(PLANT)],
            ...signs.map(spot => ['chalk', spot]),
        ];
        // Lines are thin, and seen from the edge of the sheet, its own edges lie on the arrows. So it is enough if the colour is close to the place.
        const near = [-2, -1, 0, 1, 2].flatMap(right => [-2, -1, 0, 1, 2].map(down => [right, down])).filter(aside => Math.hypot(...aside) <= 2);
        const areThere = async () => {
            const seen = (await foot.coloursAt(spots.flatMap(([, [x, y]]) => near.map(([right, down]) => [x + right, y + down])))).map(nameOf);
            return spots.map(([colour], i) => `${colour} ${seen.slice(near.length * i, near.length * (i + 1)).includes(colour) ? 'is there' : 'is missing'}`);
        };
        const wanted = spots.map(([colour], i) => `${colour} ${i < spots.length - signs.length || isBest ? 'is there' : 'is missing'}`);
        await page.expect(`${when}: both arrows, the mix, the way to the goal, the goal and the sign for a right angle at ${JSON.stringify(spots.map(([, spot]) => spot.map(Math.round)))}`, areThere, wanted);
        await page.expect(`${when}: what a screen reader says about the right angle`, (await foot.description()).includes(pick('at a right angle to the sheet', 'im rechten Winkel zur Ebene')), isBest);
        await page.expect(`${when}: what a screen reader says about the mix`, (await foot.description()).includes(pick(`the mix at (${end.map(number).join(', ')}), on a flat sheet`, `zur Mischung bei (${end.map(number).join(' | ')}), auf einer Ebene`)), true);
    };

    await page.expect('both arrows', [await foot.numbersIn('a'), await foot.numbersIn('b')], [A, B].map(arrow => arrow.map(number)));
    await foot.expectDirection('at first', VIEWS.slanted.from);
    await expectBoth(VIEWS.slanted, 1, 1);
    // Every direction is one measurement: each name stands beyond the end of its own axis.
    const { place } = await look(VIEWS.slanted);
    for (const [name, axis] of [[pick('beginning', 'Anfang'), [2, 0, 0]], [pick('week 1', 'Woche 1'), [0, 5, 0]], [pick('week 2', 'Woche 2'), [0, 0, 6.5]], [goal, PLANT]]) {
        const all = (await foot.namesInSpace()).filter(({ text }) => text === name);
        const far = Math.hypot(...[0, 1].map(i => Math.max(0, Math.abs((all[0]?.at[i] ?? NaN) - place(axis)[i]) - (all[0]?.reach[i] ?? 0))));
        await page.expect(`the name "${name}" is ${Math.round(far)} pixels away from its place`, all.length === 1 && far < 40, true);
    }

    // The sliders one after the other, as the text says. Whatever belongs to the best place comes and goes with it, more than once.
    // Asked only once and before anything else, because every other question about space draws the picture anew.
    await foot.slide(m, 2);
    await page.expect('the picture on the screen is the newest one', await foot.isUpToDate(), true);
    await expectBoth(VIEWS.slanted, 2, 1);
    await foot.slide(n, 1.5);
    await expectBoth(VIEWS.slanted, 2, 1.5);
    await foot.slide(m, 0);
    await foot.slide(n, 0);
    await expectBoth(VIEWS.slanted, 0, 0);
    // Without the arrows, the sheet lies free. It has edges around all that the sliders can reach, and only between them it has a colour.
    const { place: inSpace } = await look(VIEWS.slanted);
    const mixAt = ([growth, start]) => inSpace([0, 1, 2].map(week => growth * week + start));
    const edges = [[1.5, 0], [0, 1.3], [3, 1], [1.5, 2]];
    const around = [-2, -1, 0, 1, 2].flatMap(right => [-2, -1, 0, 1, 2].map(down => [right, down]));
    const atEdges = await foot.coloursAt(edges.map(mixAt).flatMap(([x, y]) => around.map(([right, down]) => [x + right, y + down])));
    await page.expect('the four edges of the sheet', edges.map((_, i) => atEdges.slice(around.length * i, around.length * (i + 1)).some(colour => colour !== '')), [true, true, true, true]);
    const [background, ...onScreen] = await foot.coloursOnScreen([[3.4, 1], [1.5, 2.5], [0.6, 1.5], [1.5, 1.2], [2.6, 0.7]].map(mixAt));
    await page.expect(`beside the sheet, and three times on it: ${[background, ...onScreen]}`, onScreen.map(colour => colour === background), [true, false, false, false]);
    await foot.slide(m, 3);
    await expectBoth(VIEWS.slanted, 3, 0);
    await page.expect('what stands beside the sliders', [await foot.slider(m), await foot.slider(n)], ['3', '0']);
    await foot.slide(n, 2);
    await expectBoth(VIEWS.slanted, 3, 2);
    await page.expect('there is room for the highest square', () => foot.has('result', [2, 8]), true);
    await page.expect('the numbers that need two lines on a small phone', await foot.brokenNumbersInWidth(272), []);

    // Along the sheet, only with the keyboard: the sheet is a line, the right angle looks like one, and the distance is as long as it is.
    await foot.press(VIEWS.along.name);
    await foot.expectDirection('along the sheet', VIEWS.along.from);
    await expectBoth(VIEWS.along, 3, 2);
    await page.ask('focus', 'foot', 'slider', m);
    await page.key('ArrowLeft');
    await page.key('Tab');
    await page.expect('the second slider with the Tab key', await page.ask('focused'), n);
    await page.key('ArrowLeft');
    await page.key('ArrowLeft');
    await expectBoth(VIEWS.along, 2.5, 1);
    await page.ask('focus', 'foot', 'slider', m);
    await page.key('ArrowLeft');
    await page.settle();
    await page.expect('the picture along the sheet on the screen', await foot.isUpToDate(), true);
    await expectBoth(VIEWS.along, 2, 1);
    const seen = await look(VIEWS.along);
    const [atMix, atGoal] = [await foot.middleOfColour('#2fcbf0', seen.place([1, 3, 5]), 6), await foot.middleOfColour('#f6f8fd', seen.place(PLANT), 6)];
    const far = Math.hypot(atMix[0] - atGoal[0], atMix[1] - atGoal[1]) / seen.step;
    const areas = (await foot.drawing()).shapes.map(({ corners: [[, y1], [, y2]] }) => (y1 - y2) ** 2);
    await page.expect(`the squares cover ${total(areas).toFixed(2)}, and the mix is ${far.toFixed(2)} away from the goal`, [Math.abs(total(areas) - 1.5) < 0.03, Math.abs(far * far - 1.5) < 0.15], [true, true]);
    await foot.press(VIEWS.slanted.name);
    await foot.expectDirection('slanted again', VIEWS.slanted.from);

    // In the middle of a movement, the visitor leaves.
    await fit.choose(withSquares);
    await fit.press(show);
    await page.leave();

    // Without WebGL, the first experiment still works, and the second one says why it does not.
    if (!page.isPhone) {
        await page.openWithoutWebGl();
        await page.expect('the first experiment needs no WebGL, the second one does', [await page.ask('areOff', 'fit'), await page.ask('areOff', 'foot')], [false, true]);
        await page.expect('the sentence without WebGL', async () => (await foot.sentence()).startsWith(pick('This experiment needs 3D pictures', 'Dieses Experiment braucht 3D-Bilder')), true);
    }
});
