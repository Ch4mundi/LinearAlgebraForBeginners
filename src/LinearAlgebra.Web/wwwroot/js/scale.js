// Round numbers for axes and grids.

/** The smallest of the round steps ..., 0.5, 1, 2, 5, 10, 20, ... that is not smaller than "least". */
export function roundStep(least) {
    const power = 10 ** Math.floor(Math.log10(least) + 1e-9);
    return power * ([1, 2, 5].find(factor => factor * power >= least * (1 - 1e-9)) ?? 10);
}

/** All multiples of "step" from min to max. */
export function multiples(step, min, max) {
    const result = [];
    for (let i = Math.ceil(min / step - 1e-9); i <= max / step + 1e-9; i++) {
        result.push(i === 0 ? 0 : i * step); // not -0
    }
    return result;
}

/** Writes multiples of "step" without needless zeros and with a real minus sign, as C# does (Lang.cs). */
export function numberWriter(step, locale) {
    const digits = Math.min(20, Math.max(0, -Math.floor(Math.log10(step) + 1e-9)));
    const format = new Intl.NumberFormat(locale, { maximumFractionDigits: digits, useGrouping: 'min2' });
    return value => format.format(value).replace('-', '\u2212');
}
