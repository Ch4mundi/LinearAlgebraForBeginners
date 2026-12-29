// What the tests of the chapters about matrices share. A matrix is a pair of columns: [[1, 0], [0, 1]] is the plane at rest.

export const ZERO = [0, 0];
export const REST = [[1, 0], [0, 1]];
/** The corners of the letter F at rest, as in Figure.cs. */
export const F = [[0.2, 0.1], [0.4, 0.1], [0.4, 0.4], [0.7, 0.4], [0.7, 0.56], [0.4, 0.56], [0.4, 0.74], [0.8, 0.74], [0.8, 0.9], [0.2, 0.9]];
export const SQUARE = [[0, 0], [1, 0], [1, 1], [0, 1]];

export const plus = ([x1, y1], [x2, y2]) => [x1 + x2, y1 + y2];
export const times = (factor, [x, y]) => [factor * x, factor * y];
/** Where two arrows take a place: as many times a and b as it was steps to the right and up. */
export const moved = ([a, b], [x, y]) => plus(times(x, a), times(y, b));
/** A number as it is written on the page. */
export const written = (page, number) => String(number).replace('-', '\u2212').replace('.', page.pick('.', ','));
/** A place as it is written in a sentence. */
export const placeOf = (page, [x, y]) => `(${written(page, x)}${page.pick(',', ' |')} ${written(page, y)})`;
/** An arrow as a screen reader says it: "2 to the right, 1 down". */
export const way = (page, [x, y]) => {
    const size = value => written(page, Math.abs(value));
    return `${size(x)} ${x < 0 ? page.pick('to the left', 'nach links') : page.pick('to the right', 'nach rechts')}, ${size(y)} ${y < 0 ? page.pick('down', 'nach unten') : page.pick('up', 'nach oben')}`;
};
