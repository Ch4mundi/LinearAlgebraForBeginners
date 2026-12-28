// The experiment of the self-check page: two arrows take the whole plane with them.
//
//   node tools/try/two-arrows.mjs http://localhost:5495/LinearAlgebra

import { tryPage } from './try.mjs';

const ZERO = [0, 0];

await tryPage('check', async page => {
    const { pick } = page;
    const demo = page.experiment('two-arrows');
    const names = [pick('first arrow', 'erster Pfeil'), pick('second arrow', 'zweiter Pfeil')];
    const fields = names.map(name => [`${name}, ${pick('to the right', 'nach rechts')}`, `${name}, ${pick('up', 'nach oben')}`]);
    const colours = ['first', 'second'];

    // Rings, fields, arrows and slider have to say the same, whoever has changed it.
    const expectArrows = async (when, ...arrows) => {
        for (const i of [0, 1]) {
            const lookAtRing = async () => {
                const { place, colour } = await demo.ring(names[i]);
                return { place, colour };
            };
            await page.expect(`${when}: the ring "${names[i]}"`, lookAtRing, { place: arrows[i], colour: colours[i] });
            await page.expect(`${when}: the column "${names[i]}"`, demo.numbers(...fields[i]), arrows[i]);
            await demo.expectArrow(colours[i], ZERO, arrows[i]);
        }
        await page.expect(`${when}: the slider`, demo.slider(slider), number(arrows[1][0]));
    };
    const slider = pick('Second arrow, to the right', 'Zweiter Pfeil, nach rechts');
    const number = value => pick(value.toFixed(2), value.toFixed(2).replace('.', ',')).replace('-', '\u2212');

    await expectArrows('at the beginning', [2, 1], [-1, 1.5]);

    await demo.drag(names[0], [1.5, -1]);
    await expectArrows('after dragging the first arrow', [1.5, -1], [-1, 1.5]);
    await demo.drag(names[1], [2, 2]);
    await expectArrows('after dragging the second arrow', [1.5, -1], [2, 2]);

    await demo.keys(names[0], 'ArrowUp', 5);
    await demo.keys(names[1], 'PageDown');
    await expectArrows('after the keys', [1.5, -0.5], [2, 1]);

    await demo.type(fields[0][0], pick('-2.5', '-2,5'));
    await demo.type(fields[1][1], '-1');
    await expectArrows('after typing', [-2.5, -0.5], [2, -1]);
    await page.expect('a typed number, written properly', demo.field(fields[0][0]), pick('−2.5', '−2,5'));

    await demo.slide(slider, 0.5);
    await expectArrows('after the slider', [-2.5, -0.5], [0.5, -1]);

    // The way there begins at rest, with the first arrow level, and ends where the numbers are.
    const seen = await demo.follow('first', [[[0.5, 0], [0.9, 0]]], () => demo.press(pick('Show the way', 'Zeig den Weg')));
    await page.expect('the first arrow begins at rest', seen, [0]);
    await expectArrows('after the way there', [-2.5, -0.5], [0.5, -1]);

    await demo.press(pick('Back to rest', 'Zurück zur Ruhe'));
    await expectArrows('back at rest', [1, 0], [0, 1]);
});
