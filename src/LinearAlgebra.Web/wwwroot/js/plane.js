// The plane: a grid, the same grid where a matrix has taken it, and on them arrows, lines, paths, shapes, angles, dots and names on a
// canvas. The handles that a visitor can move are elements of their own above it: so the Tab key reaches each of them, a screen reader
// can say its name and place, and a finger that touches the canvas beside them scrolls the page. C# calculates everything
// (Interop/Plane.cs). Only here are places in the plane turned into pixels and back.

import { multiples, numberWriter, roundStep } from './scale.js';

const THIN_LINE = 1;
const MOVED_LINE = 1.25; // a slanted line of 1 pixel comes out much paler than a level one
const AXIS_LINE = 1.5;
const ENDLESS_LINE = 2;
const ARROW_LINE = 3;
const FAINT_LINE = 2;
const FAINT_DASHES = [6, 5];
const OUTLINE_DASHES = [4, 4]; // shorter, because a letter F has short sides
const BROAD_LINE = 9;
const HEAD_LENGTH = 14;
const HEAD_WIDTH = 0.42; // half of it, compared with its length
const BROAD_HEAD_LENGTH = 20;
const BROAD_HEAD_SIDE = 10; // half of its width
const DOT_RADIUS = 5;
const GOAL_RADIUS = 13;

const ANGLE_LINE = 2;
const ANGLE_HEAD = 8;

const NAME_SIZE = 17;
const NUMBER_SIZE = 13;
const NAME_DISTANCE = 16; // from the point of an arrow. That is just outside the ring of a handle
const DOT_NAME_DISTANCE = 9;
const ANGLE_NAME_FARTHEST = 110;
const EDGE = 4; // so far names and numbers stay away from the edge
const NAME_BORDER = 9; // wide enough to close the gaps between "a", "+" and "b", where a line would look like a minus sign
const NUMBER_BORDER = 4;
const PATH_BORDER = 3; // the dark edge of a path on a picture, on both sides together
const CLEAR = 2; // so many pixels at least are between a name "in the clear" and everything else
const RING_RADIUS = 12; // of a handle, as in app.css
const WAYS_ASIDE = [0, 30, -30, 60, -60, 90, -90, 120, -120]; // in degrees, where such a name looks for room around the point of its arrow
const STEEP = 0.4; // an arrow with less than this share of its length to the side is close to the upright axis

// Whole numbers get lines if these are between so many pixels apart. Otherwise other round steps are used.
const NARROW_GRID = 28;
const WIDE_GRID = 170;
const NUMBER_ROOM = 44;

const CLOSEST = 6; // pixels between two lines of a moved grid. If there were less, only every 2nd, 5th, 10th, ... is drawn
const FAR = 2; // lines that come from farther away than so many times what can be seen become paler ...
const FAINTEST = 0.35; // ... but never paler than this
const PALE = 0.6; // how much of its strength the resting grid keeps when there is a moved one
const BEYOND = 5; // so far lines without ends go on behind the edge, so that nobody sees how they end

const FARTHEST = 1e6; // pixels. The canvas cannot draw lines to places that are much farther away

const planes = new Map(); // element id -> Plane

/**
 * The part from xMin to xMax and from yMin to yMax is always visible, and usually there is more to see on two sides. The lines of the grid
 * are "linesApart" from each other, or, if that is 0, as far as it suits the size of the picture.
 */
export function create(id, description, locale, xMin, yMin, xMax, yMax, grid, linesApart) {
    dispose(id);
    const element = document.getElementById(id);
    if (element) { // it is gone if the visitor left the page while this file was loading
        planes.set(id, new Plane(element, { description, locale, xMin, yMin, xMax, yMax, grid, linesApart }));
    }
}

/**
 * The label stands "beyond" the point of the arrow, "beside" it or "clear" of everything else around it, or at its middle: on its "left" or "right", seen along the arrow. A
 * broad arrow can still be seen when another one lies on it.
 */
export function updateArrow(id, name, fromX, fromY, toX, toY, colour, label, labelAt, isFaint, isBroad) {
    planes.get(id)?.set(name, { kind: 'arrow', from: [fromX, fromY], to: [toX, toY], colour, label, labelAt, isFaint, isBroad });
}

/**
 * The grid where a matrix takes it, given by its columns: where the first and the second unit arrow go. Whether it is flat, so that the
 * whole plane is on one line, is decided in C#.
 */
export function updateMovedGrid(id, name, firstX, firstY, secondX, secondY, isFlat) {
    planes.get(id)?.set(name, { kind: 'grid', first: [firstX, firstY], second: [secondX, secondY], isFlat, colour: '--board-grid-moved' });
}

/** Its label stands beside the given place, on the "left" or on the "right" as seen along the line. */
export function updateLine(id, name, x, y, directionX, directionY, colour, label, labelAt) {
    planes.get(id)?.set(name, { kind: 'line', at: [x, y], direction: [directionX, directionY], colour, label, labelAt });
}

/** "points" are x, y, x, y, ... */
export function updatePath(id, name, points, colour, hasLine, hasDots, thickness) {
    planes.get(id)?.set(name, { kind: 'path', points: points.slice(), colour, hasLine, hasDots, thickness });
}

/** With a pale filling, or only as a dashed outline. */
export function updateShape(id, name, corners, colour, isOutline) {
    planes.get(id)?.set(name, { kind: 'shape', points: corners.slice(), colour, isOutline });
}

/** "from" and "to" are in radians, against the clock. "radius" is in pixels. */
export function updateAngle(id, name, x, y, from, to, radius, colour, label) {
    planes.get(id)?.set(name, { kind: 'angle', at: [x, y], from, to, radius, colour, label });
}

export function updateLabel(id, name, x, y, label, colour, hasDot) {
    planes.get(id)?.set(name, { kind: 'label', at: [x, y], label, colour, hasDot });
}

export function updateGoal(id, name, x, y, label, colour, isReached, isLabelBelow) {
    planes.get(id)?.set(name, { kind: 'goal', at: [x, y], label, colour, isReached, isLabelBelow });
}

export function remove(id, name) {
    planes.get(id)?.remove(name);
}

/** Another part that is always visible. */
export function show(id, xMin, yMin, xMax, yMax) {
    planes.get(id)?.show({ xMin, yMin, xMax, yMax });
}

/** "plane" for the grid with both axes, or "none". */
export function showGrid(id, grid) {
    planes.get(id)?.showGrid(grid);
}

export function showUnitCircle(id, isShown) {
    planes.get(id)?.showUnitCircle(isShown);
}

/**
 * "kind" is what a screen reader calls this kind of control, if it is something else than a slider. "drag" gets the place where
 * the visitor would like to have the handle, "step" the number of steps to the right and up. Both decide by themselves where it
 * goes, and then call moveHandle.
 */
export function addHandle(id, name, kind, colour, drag, step) {
    planes.get(id)?.addHandle(name, kind, colour, drag, step);
}

export function moveHandle(id, name, x, y, text) {
    planes.get(id)?.moveHandle(name, x, y, text);
}

/** Whether the visitor cannot move it at the moment. A finger on it scrolls the page then, as it does beside it. */
export function fixHandle(id, name, isFixed) {
    planes.get(id)?.fixHandle(name, isFixed);
}

/** Whether it is there at all. A hidden one takes no room, and neither the Tab key nor a finger reaches it. */
export function showHandle(id, name, isShown) {
    planes.get(id)?.showHandle(name, isShown);
}

/** The part that can be seen now: xMin, yMin, xMax, yMax. */
export function visible(id) {
    return planes.get(id)?.visible() ?? [];
}

/** True if everything can be found on the canvas, in its colour and where it should be. For tests. */
export function isDrawn(id) {
    return planes.get(id)?.isDrawn() ?? false;
}

/**
 * For each of the places x, y, x, y, ...: 1 if a line of a moved grid can be seen there, otherwise 0. isDrawn only knows what C# has
 * sent. This way C# can also ask for places that it has calculated by itself.
 */
export function movedGridAt(id, points) {
    return planes.get(id)?.movedGridAt(points.slice()) ?? [];
}

export function dispose(id) {
    planes.get(id)?.dispose();
    planes.delete(id);
}

class Plane {
    #element;
    #options;
    #items = new Map(); // name -> what C# has sent, in the order in which it is drawn
    #handles = new Map(); // name -> { element, at, wanted, drag }
    #hasUnitCircle = false;
    #canvas = document.createElement('canvas');
    #context = this.#canvas.getContext('2d');
    #colours = new Map(); // CSS variable -> value. Reading it from the page is slow
    #frame = 0; // the number of the next frame if one has been requested, and BUSY while it is made
    #resizeObserver;
    #listeners = new AbortController();

    static #BUSY = -1;

    constructor(element, options) {
        this.#element = element;
        this.#options = options;
        this.#canvas.setAttribute('role', 'img');
        this.#canvas.setAttribute('aria-label', options.description);
        element.replaceChildren(this.#canvas);

        matchMedia('(prefers-color-scheme: dark)').addEventListener('change', () => {
            this.#colours.clear();
            this.#request();
        }, { signal: this.#listeners.signal });

        this.#resizeObserver = new ResizeObserver(() => {
            if (element.isConnected) {
                this.#bringHandlesBack();
                this.#makeFrame(); // at once, or the old picture would be stretched for a moment
            } else {
                dispose(element.id); // the page has changed
            }
        });
        this.#resizeObserver.observe(this.#canvas);
        this.#watchResolution();
    }

    set(name, item) {
        this.#items.set(name, item);
        this.#request();
    }

    remove(name) {
        this.#items.delete(name);
        this.#request();
    }

    show(area) {
        Object.assign(this.#options, area);
        this.#request();
    }

    showGrid(grid) {
        this.#options.grid = grid;
        this.#request();
    }

    showUnitCircle(isShown) {
        this.#hasUnitCircle = isShown;
        this.#request();
    }

    addHandle(name, kind, colour, drag, step) {
        this.#handles.get(name)?.element.remove();
        const element = document.createElement('div');
        element.className = 'plane-handle';
        element.tabIndex = 0;
        element.style.setProperty('--handle', `var(${colour})`);
        element.setAttribute('role', 'slider');
        element.setAttribute('aria-label', name);
        if (kind) {
            element.setAttribute('aria-roledescription', kind);
        }
        const handle = { element, at: [0, 0], wanted: null, drag, isFixed: false };
        this.#handles.set(name, handle);
        this.#listenToPointer(handle);
        element.addEventListener('keydown', event => {
            const steps = handle.isFixed ? null : stepsOf(event);
            if (steps) {
                event.preventDefault(); // the page would scroll
                step(...steps);
            }
        });
        this.#element.append(element);
    }

    moveHandle(name, x, y, text) {
        const handle = this.#handles.get(name);
        if (handle) {
            handle.at = [x, y];
            // A slider must have a number, but has room for only one. The text says both, and is what is read aloud.
            handle.element.setAttribute('aria-valuenow', x.toFixed(2));
            handle.element.setAttribute('aria-valuemin', Math.min(this.#options.xMin, x).toFixed(2));
            handle.element.setAttribute('aria-valuemax', Math.max(this.#options.xMax, x).toFixed(2));
            handle.element.setAttribute('aria-valuetext', text);
            // At once, and not only in the next frame: until then, a finger would find it at its old place, or at none.
            this.#putInPlace(handle, this.#layout());
            this.#request();
        }
    }

    fixHandle(name, isFixed) {
        const handle = this.#handles.get(name);
        if (handle) {
            handle.isFixed = isFixed;
            handle.element.classList.toggle('fixed', isFixed);
            handle.element.setAttribute('aria-disabled', isFixed);
        }
    }

    showHandle(name, isShown) {
        const handle = this.#handles.get(name);
        if (handle) {
            handle.element.hidden = !isShown;
            this.#request(); // names keep away from the rings that are there
        }
    }

    visible() {
        const { width, height, scale, left, top } = this.#layout();
        const { xMin, yMin, xMax, yMax } = this.#options;
        return scale > 0 ? [-left / scale, (top - height) / scale, (width - left) / scale, top / scale] : [xMin, yMin, xMax, yMax];
    }

    /** Looks where the items should be: a name has the same colour as its arrow, and a mirrored picture has all colours. */
    isDrawn() {
        this.#draw(); // in a hidden tab there are no frames
        const { width, height } = this.#canvas;
        if (width === 0 || height === 0 || this.#items.size === 0) {
            return false;
        }

        const pixels = this.#context.getImageData(0, 0, width, height).data;
        const { scale, left, top } = this.#layout();
        const hasColourAt = ([x, y], colour) => {
            const column = Math.floor((left + x * scale) * devicePixelRatio);
            const row = Math.floor((top - y * scale) * devicePixelRatio);
            const first = 4 * (row * width + column);
            return column >= 0 && column < width && row >= 0 && row < height
                && colour.every((value, channel) => Math.abs(pixels[first + channel] - value) < 12);
        };
        const [xMin, yMin, xMax, yMax] = this.visible();
        const isInside = ([x, y]) => x > xMin && x < xMax && y > yMin && y < yMax;
        return [...this.#items.values()].every(item => {
            const colour = this.#channels(item.colour);
            // Other drawings may lie above some of the places. But what has no ends has to be nearly everywhere.
            const isEndless = item.kind === 'grid' || item.kind === 'line';
            const all = placesOn(item, scale, this.#gridStep(scale));
            const places = isEndless ? all.filter(isInside) : all;
            const found = places.filter(place => hasColourAt(place, colour)).length;
            return places.length === 0 || (isEndless ? found > 0.6 * places.length : found > 0);
        });
    }

    movedGridAt(points) {
        this.#draw(); // in a hidden tab there are no frames
        const { scale, left, top } = this.#layout();
        const { width, height } = this.#canvas;
        const pixels = this.#context.getImageData(0, 0, Math.max(width, 1), Math.max(height, 1)).data;
        const colour = this.#channels('--board-grid-moved');
        const isLine = (column, row) => {
            const first = 4 * (row * width + column);
            return column >= 0 && column < width && row >= 0 && row < height
                && pixels[first + 3] > 128 && colour.every((value, channel) => Math.abs(pixels[first + channel] - value) < 36);
        };
        const reach = Math.ceil(devicePixelRatio); // lines may lie half a pixel beside their place
        const around = Array.from({ length: 2 * reach + 1 }, (_, i) => i - reach);
        return Array.from({ length: points.length / 2 }, (_, i) => {
            const column = Math.floor((left + points[2 * i] * scale) * devicePixelRatio);
            const row = Math.floor((top - points[2 * i + 1] * scale) * devicePixelRatio);
            return around.some(right => around.some(down => isLine(column + right, row + down))) ? 1 : 0;
        });
    }

    dispose() {
        cancelAnimationFrame(this.#frame);
        this.#frame = Plane.#BUSY; // nothing will be drawn any more
        this.#resizeObserver.disconnect();
        this.#listeners.abort();
        this.#items.clear();
        this.#handles.clear();
        this.#element.replaceChildren();
    }

    #listenToPointer(handle) {
        const { element } = handle;
        let grip = null; // the finger or mouse that holds the handle, and how far from the middle it does so

        const place = event => {
            const { left, top } = this.#element.getBoundingClientRect();
            return [event.clientX - left, event.clientY - top];
        };
        element.addEventListener('pointerdown', event => {
            if (event.button === 0 && !grip && !handle.isFixed) {
                const { scale, left, top } = this.#layout();
                const [x, y] = place(event);
                grip = { pointer: event.pointerId, x: x - (left + handle.at[0] * scale), y: y - (top - handle.at[1] * scale) };
                element.setPointerCapture(event.pointerId);
                element.classList.add('held');
            }
        });
        element.addEventListener('pointermove', event => {
            if (event.pointerId === grip?.pointer && !handle.isFixed) {
                const { scale, left, top } = this.#layout();
                const [x, y] = place(event);
                handle.wanted = [(x - grip.x - left) / scale, (top - (y - grip.y)) / scale];
                this.#request();
            }
        });
        // Comes after pointerup and pointercancel, and whenever something else takes the pointer away.
        element.addEventListener('lostpointercapture', event => {
            if (event.pointerId === grip?.pointer) {
                grip = null;
                element.classList.remove('held');
            }
        });
    }

    /** The size stays the same when the window moves to a screen with another resolution, but the picture would be blurred. */
    #watchResolution() {
        matchMedia(`(resolution: ${devicePixelRatio}dppx)`).addEventListener('change', () => {
            this.#request();
            this.#watchResolution();
        }, { once: true, signal: this.#listeners.signal });
    }

    /** After the window has become smaller, a handle could be outside, where nobody can reach it. */
    #bringHandlesBack() {
        const [xMin, yMin, xMax, yMax] = this.visible();
        for (const handle of this.#shownHandles()) {
            const [x, y] = handle.at;
            if (x < xMin || x > xMax || y < yMin || y > yMax) {
                handle.wanted ??= [x, y]; // C# knows the edge
            }
        }
    }

    #shownHandles() {
        return [...this.#handles.values()].filter(({ element }) => !element.hidden);
    }

    #request() {
        if (this.#frame === 0) {
            this.#frame = requestAnimationFrame(() => this.#makeFrame());
        }
    }

    /** First C# hears where the handles should go, and draws whatever depends on them. Then all of it appears together. */
    #makeFrame() {
        if (this.#frame === Plane.#BUSY) {
            return;
        }

        cancelAnimationFrame(this.#frame);
        this.#frame = Plane.#BUSY;
        try {
            for (const handle of this.#handles.values()) {
                if (handle.wanted) {
                    const wanted = handle.wanted;
                    handle.wanted = null;
                    handle.drag(...wanted);
                }
            }
        } finally {
            if (this.#element.contains(this.#canvas)) { // C# may have disposed it
                this.#frame = 0;
                this.#draw();
            }
        }
    }

    /** The value of a CSS variable. */
    #css(variable) {
        let value = this.#colours.get(variable);
        if (value === undefined) {
            value = getComputedStyle(this.#element).getPropertyValue(variable).trim();
            this.#colours.set(variable, value);
        }
        return value;
    }

    /** Red, green and blue of a CSS variable. */
    #channels(variable) {
        this.#context.fillStyle = this.#css(variable);
        return [1, 3, 5].map(i => parseInt(this.#context.fillStyle.slice(i, i + 2), 16)); // from "#ffc62a"
    }

    /** One step to the right is as long as one step up. "left" and "top" are the place of the number 0. */
    #layout() {
        const { clientWidth: width, clientHeight: height } = this.#canvas;
        const { xMin, yMin, xMax, yMax } = this.#options;
        const scale = Math.min(width / (xMax - xMin), height / (yMax - yMin));
        return { width, height, scale, left: width / 2 - (xMin + xMax) / 2 * scale, top: height / 2 + (yMin + yMax) / 2 * scale };
    }

    #draw() {
        const layout = this.#layout();
        const { width, height, scale, left, top } = layout;
        if (width === 0 || height === 0) {
            return;
        }

        // One canvas pixel for each pixel of the screen. The drawing itself uses CSS pixels.
        const ratio = devicePixelRatio;
        const [columns, rows] = [Math.round(width * ratio), Math.round(height * ratio)];
        if (this.#canvas.width !== columns || this.#canvas.height !== rows) {
            [this.#canvas.width, this.#canvas.height] = [columns, rows];
        }
        const context = this.#context;
        context.setTransform(ratio, 0, 0, ratio, 0, 0);
        context.clearRect(0, 0, width, height);
        context.lineCap = context.lineJoin = 'round';

        const place = ([x, y]) => {
            const [toRight, down] = [left + x * scale, top - y * scale];
            const farthest = Math.max(Math.abs(toRight), Math.abs(down));
            return farthest > FARTHEST ? [toRight * FARTHEST / farthest, down * FARTHEST / farthest] : [toRight, down];
        };
        const movedGrids = [...this.#items.values()].filter(item => item.kind === 'grid');
        if (this.#options.grid === 'plane') {
            this.#drawGrid(layout, movedGrids.length > 0);
        }
        movedGrids.forEach(grid => this.#drawMovedGrid(grid, layout));
        if (this.#options.grid === 'plane') {
            this.#drawAxes(layout, movedGrids.length > 0);
        }
        for (const item of this.#items.values()) {
            this.#drawItem(item, place, layout);
        }
        // Names last, so that no line crosses them. Those of the arrows come after all others, because only they can give way.
        const names = []; // where they are
        const items = [...this.#items.values()];
        const isArrow = item => item.kind === 'arrow';
        for (const item of [...items.filter(item => !isArrow(item)), ...items.filter(isArrow)]) {
            this.#drawName(item, place, layout, names);
        }
        for (const handle of this.#handles.values()) {
            this.#putInPlace(handle, layout);
        }
    }

    /** How far apart the lines of the resting grid are. Those of a moved grid are the same lines. */
    #gridStep(scale) {
        const { linesApart } = this.#options;
        return linesApart > 0 ? linesApart : scale >= NARROW_GRID && scale <= WIDE_GRID ? 1 : roundStep(NARROW_GRID * 1.4 / scale);
    }

    #putInPlace({ element, at: [x, y] }, { scale, left, top }) {
        element.style.transform = `translate(${left + x * scale}px, ${top - y * scale}px)`;
    }

    #drawGrid({ width, height, scale, left, top }, isPale) {
        const step = this.#gridStep(scale);
        this.#pen('--board-grid', THIN_LINE);
        this.#context.globalAlpha = isPale ? PALE : 1;
        for (const x of multiples(step, -left / scale, (width - left) / scale)) {
            this.#line([sharp(left + x * scale), 0], [sharp(left + x * scale), height]);
        }
        for (const y of multiples(step, (top - height) / scale, top / scale)) {
            this.#line([0, sharp(top - y * scale)], [width, sharp(top - y * scale)]);
        }
        this.#context.globalAlpha = 1;
    }

    /**
     * The same lines where the matrix takes them. Straight lines stay straight and parallel ones parallel. So all that is needed is the
     * direction of the lines and their distance from each other, and however much the plane has shrunk, they always fill the picture.
     * What was far outside before is paler. So when the plane becomes flat, one can see how it closes up around the line on which it
     * ends, and does not suddenly turn from a full picture into a single line.
     */
    #drawMovedGrid({ first, second, isFlat, colour }, layout) {
        const context = this.#context;
        const { width, height, scale, left, top } = layout;
        const step = this.#gridStep(scale) * scale;
        const sides = [first, second].map(([x, y]) => [x * step, -y * step]); // of what has become of a square, in pixels
        if (isFlat) {
            // All lines have fallen onto one, that of the longer side. If both have no length, the whole plane is in 0.
            this.#drawEndless([left, top], sides.sort((a, b) => Math.hypot(...b) - Math.hypot(...a))[0], ARROW_LINE, colour, layout);
            return;
        }

        // Level and upright lines are clear only on whole pixels, as those of the resting grid. If all lines are of that kind, each goes
        // there by itself. If only some are, 0 goes there and takes all lines along: in a slanted grid, half a pixel for one line alone
        // would move its crossings by several.
        const hasUpright = sides.some(([right]) => right === 0);
        const hasLevel = sides.some(([, down]) => down === 0);
        const settle = hasUpright && hasLevel ? place => place.map(sharp) : place => place;
        const zero = hasUpright === hasLevel ? [left, top] : [hasUpright ? sharp(left) : left, hasLevel ? sharp(top) : top];

        const corners = [[0, 0], [width, 0], [0, height], [width, height]];
        for (const [along, next] of [sides, [...sides].reverse()]) {
            const [right, down] = along.map(part => part / Math.hypot(...along));
            const { gap, every } = spacing(along, next);
            const distances = corners.map(([x, y]) => (x - zero[0]) * down - (y - zero[1]) * right); // from the line through 0
            for (const distance of multiples(every * gap, Math.min(...distances), Math.max(...distances))) {
                const ends = crossing(settle([zero[0] + distance * down, zero[1] - distance * right]), [right, down], layout);
                if (ends) {
                    const before = Math.abs(distance) / gap * step; // its distance from 0 in the resting grid
                    this.#pen(colour, distance === 0 ? ENDLESS_LINE : MOVED_LINE);
                    context.globalAlpha = Math.max(FAINTEST, Math.min(1, FAR * Math.hypot(width, height) / 2 / before));
                    this.#line(...ends);
                }
            }
        }
        context.globalAlpha = 1;
    }

    /** A line without ends, and only a dot if it has no direction. Everything in pixels. */
    #drawEndless(point, [x, y], thickness, colour, layout) {
        const length = Math.hypot(x, y);
        if (length === 0) {
            this.#dot(point, DOT_RADIUS, colour);
            return;
        }
        const ends = crossing(point, [x / length, y / length], layout);
        if (ends) {
            this.#pen(colour, thickness);
            this.#line(...ends);
        }
    }

    /** The two axes and their numbers. */
    #drawAxes({ width, height, scale, left, top }, isPale) {
        const context = this.#context;
        const step = this.#gridStep(scale);
        const numberStep = step * [1, 2, 5, 10].find(factor => factor * step * scale >= NUMBER_ROOM);
        const columns = multiples(step, -left / scale, (width - left) / scale);
        const rows = multiples(step, (top - height) / scale, top / scale);
        this.#pen('--chalk-soft', AXIS_LINE);
        context.globalAlpha = 0.7 * (isPale ? PALE : 1);
        this.#line([sharp(left), 0], [sharp(left), height]);
        this.#line([0, sharp(top)], [width, sharp(top)]);
        if (this.#hasUnitCircle) {
            context.beginPath();
            context.arc(left, top, scale, 0, 2 * Math.PI);
            context.stroke();
        }
        context.globalAlpha = 1;

        // The numbers stand beside the axes, or at the edge if an axis is outside. They leave out what would be cut off.
        const write = numberWriter(step, this.#options.locale);
        this.#setFont(NUMBER_SIZE, 500);
        const isNumbered = value => Math.abs(value / numberStep - Math.round(value / numberStep)) < 1e-6;
        const below = Math.min(Math.max(top + 5, EDGE), height - NUMBER_SIZE - EDGE);
        context.textBaseline = 'top';
        for (const x of columns.filter(isNumbered)) {
            const text = write(x);
            const half = context.measureText(text).width / 2;
            const centre = x === 0 ? left - half - 6 : left + x * scale; // the upright axis would cross the 0
            if (centre - half > EDGE && centre + half < width - EDGE) {
                this.#write(text, centre - half, below, '--chalk-soft');
            }
        }
        context.textBaseline = 'middle';
        for (const y of rows.filter(isNumbered)) {
            const text = y === 0 ? '' : write(y); // the 0 is there already
            const room = context.measureText(text).width;
            const centre = top - y * scale;
            if (centre > NUMBER_SIZE && centre < height - NUMBER_SIZE) {
                this.#write(text, Math.min(Math.max(left - 7 - room, EDGE), width - room - EDGE), centre, '--chalk-soft');
            }
        }
    }

    #drawItem(item, place, layout) {
        switch (item.kind) {
            case 'arrow': item.isBroad ? this.#drawBroadArrow(item, place) : this.#drawArrow(item, place); break;
            case 'line': this.#drawLine(item, layout); break;
            case 'path': this.#drawPath(item, place); break;
            case 'shape': this.#drawShape(item, place); break;
            case 'angle': this.#drawAngle(item, place); break;
            case 'goal': this.#drawGoal(item, place); break;
            case 'label':
                if (item.hasDot) {
                    this.#dot(place(item.at), DOT_RADIUS, item.colour);
                }
                break;
        }
    }

    #drawArrow({ from, to, colour, isFaint }, place) {
        const [start, end] = [place(from), place(to)];
        const length = Math.hypot(end[0] - start[0], end[1] - start[1]);
        const thickness = isFaint ? FAINT_LINE : ARROW_LINE;
        if (length < thickness) {
            this.#dot(end, thickness, colour); // an arrow without a length
            return;
        }

        const head = Math.min(HEAD_LENGTH * (isFaint ? 0.75 : 1), length * 0.6);
        const [right, down] = [(end[0] - start[0]) / length, (end[1] - start[1]) / length];
        this.#pen(colour, thickness, isFaint ? FAINT_DASHES : []);
        this.#line(start, [end[0] - right * head * 0.9, end[1] - down * head * 0.9]);
        this.#head(end, right, down, head, colour);
    }

    /** It begins exactly where it should, and not half a line before: whoever compares two lengths looks at both ends. */
    #drawBroadArrow({ from, to, colour }, place) {
        const [start, end] = [place(from), place(to)];
        const length = Math.hypot(end[0] - start[0], end[1] - start[1]);
        if (length < ARROW_LINE) {
            this.#dot(end, DOT_RADIUS, colour); // an arrow without a length
            return;
        }

        // A short one still has to look like an arrow: its point gets shorter, but stays broader than its line.
        const head = Math.min(BROAD_HEAD_LENGTH, length * 0.6);
        const [right, down] = [(end[0] - start[0]) / length, (end[1] - start[1]) / length];
        this.#pen(colour, Math.min(BROAD_LINE, length * 0.45));
        this.#context.lineCap = 'butt';
        this.#line(start, [end[0] - right * head * 0.9, end[1] - down * head * 0.9]);
        this.#context.lineCap = 'round';
        this.#head(end, right, down, head, colour, Math.min(BROAD_HEAD_SIDE, length / 2));
    }

    #drawLine({ at: [x, y], direction: [right, up], colour }, layout) {
        this.#drawEndless([layout.left + x * layout.scale, layout.top - y * layout.scale], [right, -up], ENDLESS_LINE, colour, layout);
    }

    #drawPath({ points, colour, hasLine, hasDots, thickness }, place) {
        if (this.#element.classList.contains('above')) {
            // On a picture, all colours can lie below. A dark edge keeps the path visible.
            this.#pen('--board', thickness + PATH_BORDER);
            this.#trace(points, place);
            this.#context.stroke();
        }
        if (hasLine) {
            this.#pen(colour, thickness);
            this.#trace(points, place);
            this.#context.stroke();
        }
        if (hasDots) {
            for (let i = 0; i < points.length; i += 2) {
                this.#dot(place([points[i], points[i + 1]]), thickness * 1.5, colour);
            }
        }
    }

    /** Leads the pen through all points. The first one only sets the start. */
    #trace(points, place) {
        this.#context.beginPath();
        for (let i = 0; i < points.length; i += 2) {
            const [x, y] = place([points[i], points[i + 1]]);
            this.#context.lineTo(x, y);
        }
    }

    #drawShape({ points, colour, isOutline }, place) {
        const context = this.#context;
        this.#pen(colour, ANGLE_LINE, isOutline ? OUTLINE_DASHES : []);
        this.#trace(points, place);
        context.closePath();
        if (!isOutline) {
            context.fillStyle = this.#css(colour);
            context.globalAlpha = 0.22;
            context.fill();
            context.globalAlpha = 1;
        }
        context.stroke();
    }

    #drawAngle({ at, from, to, radius, colour }, place) {
        const context = this.#context;
        const centre = place(at);
        const turn = Math.min(Math.abs(to - from), 2 * Math.PI) * Math.sign(to - from);
        const head = Math.abs(turn) * radius > 2 * ANGLE_HEAD ? ANGLE_HEAD : 0;
        const end = from + turn - Math.sign(turn) * head * 0.8 / radius;
        this.#pen(colour, ANGLE_LINE);
        context.beginPath();
        context.arc(...centre, radius, -from, -end, turn > 0); // the canvas counts with the clock
        context.stroke();
        if (head) {
            // It lies on a circle, so its direction is that in its middle, not that at its point.
            const direction = from + turn - Math.sign(turn) * head / 2 / radius;
            const tip = [centre[0] + radius * Math.cos(from + turn), centre[1] - radius * Math.sin(from + turn)];
            this.#head(tip, -Math.sin(direction) * Math.sign(turn), -Math.cos(direction) * Math.sign(turn), head, colour);
        }
    }

    #drawGoal({ at, colour, isReached }, place) {
        const context = this.#context;
        this.#pen(colour, ANGLE_LINE);
        context.beginPath();
        context.arc(...place(at), GOAL_RADIUS, 0, 2 * Math.PI);
        if (isReached) {
            context.fillStyle = this.#css(colour);
            context.globalAlpha = 0.4;
            context.fill();
            context.globalAlpha = 1;
        }
        context.stroke();
    }

    #drawName({ kind, label, from, to, at, direction, radius, colour, labelAt, hasDot, isBroad, isLabelBelow }, place, { width, height }, names) {
        if (!label) {
            return;
        }

        const context = this.#context;
        this.#setFont(NAME_SIZE, 600);
        context.textBaseline = 'middle';
        const [halfWidth, halfHeight] = [context.measureText(label).width / 2, NAME_SIZE * 0.55];

        // From where the name is pushed away, how far and into which direction.
        let point, distance, right, down, middle;
        if (kind === 'arrow') {
            const start = place(from);
            point = place(to);
            const length = Math.hypot(point[0] - start[0], point[1] - start[1]);
            [right, down] = length > 0.001 ? [(point[0] - start[0]) / length, (point[1] - start[1]) / length] : [0.7, -0.7];
            distance = NAME_DISTANCE;
            if (length > 1 && (labelAt === 'left' || labelAt === 'right')) {
                const aside = labelAt === 'left' ? [down, -right] : [-down, right];
                const reach = ([right, down]) => Math.abs(right) * halfWidth + Math.abs(down) * halfHeight; // of the name in this direction
                // Beside a short arrow, the rings at its ends need the room.
                const gap = length / 2 > reach([right, down]) + NAME_DISTANCE ? NAME_BORDER / 2 + 2 + (isBroad ? BROAD_LINE / 2 : 0) : NAME_DISTANCE;
                middle = [0, 1].map(i => (start[i] + point[i]) / 2 + aside[i] * (gap + reach(aside)));
            }
        } else if (kind === 'angle') {
            point = place(at);
            [right, down] = [Math.cos((from + to) / 2), -Math.sin((from + to) / 2)];
            // In a small angle the name has to go farther out, to where there is room for it between the two sides.
            const half = Math.min(Math.abs(to - from), Math.PI) / 2;
            const room = (Math.abs(right) * halfHeight + Math.abs(down) * halfWidth + EDGE) / Math.tan(half);
            distance = Math.max(radius + EDGE, Math.min(room, ANGLE_NAME_FARTHEST));
        } else if (kind === 'line') {
            [point, distance] = [place(at), DOT_NAME_DISTANCE];
        } else if (kind === 'goal') {
            point = place(at);
            [right, down, distance] = [0, isLabelBelow ? 1 : -1, GOAL_RADIUS + EDGE];
        } else {
            point = place(at);
            [right, down] = hasDot ? [0.7, -0.7] : [0, 0];
            const hasRing = this.#shownHandles().some(handle => handle.at[0] === at[0] && handle.at[1] === at[1]);
            distance = hasRing ? NAME_DISTANCE : DOT_NAME_DISTANCE;
        }

        const keep = (value, half, size) => Math.min(Math.max(value, half + EDGE), size - half - EDGE);
        if (kind === 'line') {
            // Beside a steep line and above or below a flat one, at the same height or in the same column as the given place. So close that a corner of
            // the name nearly touches the dots on the line.
            const length = Math.hypot(...direction);
            const [across, along] = labelAt === 'left' ? [-direction[1] / length, -direction[0] / length] : [direction[1] / length, direction[0] / length];
            const [x, y] = point;
            const middle = Math.abs(across) > Math.abs(along) - 1e-9
                ? [x + Math.sign(across) * (halfWidth + (distance + Math.abs(along) * halfHeight) / Math.abs(across)), y]
                : [x, y + Math.sign(along) * (halfHeight + (distance + Math.abs(across) * halfWidth) / Math.abs(along))];
            const [nameX, nameY] = [keep(middle[0], halfWidth, width), keep(middle[1], halfHeight, height)];
            names.push({ x: nameX, y: nameY, halfWidth, halfHeight });
            this.#write(label, nameX - halfWidth, nameY, colour, NAME_BORDER);
            return;
        }
        const middleOf = ([right, down], aside = 0) => {
            // The box around the name touches a circle around the point.
            const push = distance + Math.abs(right) * halfWidth + Math.abs(down) * halfHeight;
            return [keep(point[0] + right * push + aside, halfWidth, width), keep(point[1] + down * push, halfHeight, height)];
        };
        if (kind !== 'arrow') {
            const [x, y] = middleOf([right, down]);
            names.push({ x, y, halfWidth, halfHeight });
            this.#write(label, x - halfWidth, y, colour);
            return;
        }
        if (point[0] < 0 || point[0] > width || point[1] < 0 || point[1] > height) {
            return; // the point cannot be seen
        }

        // The numbers of the upright axis are on its left. The steeper an arrow is, the more its name gives way to them.
        const aside = this.#options.grid === 'plane' ? Math.max(0, 1 - Math.abs(right) / STEEP) * (halfWidth + EDGE + NAME_BORDER / 2) : 0;
        const beyond = middleOf([right, down], aside);
        // Beside the arrow, rather above and on the right: the numbers of the axes are below and on the left.
        const side = right + down < 0 ? [-down, right] : [down, -right];
        const [oneSide, otherSide] = [middleOf(side), middleOf(side.map(part => -part))];
        const isFree = ([x, y]) => names.every(name =>
            Math.abs(x - name.x) > halfWidth + name.halfWidth + EDGE || Math.abs(y - name.y) > halfHeight + name.halfHeight);
        const atPoint = labelAt === 'beside' ? [oneSide, otherSide, beyond]
            : labelAt === 'clear' ? this.#placesInTheClear([beyond, ...WAYS_ASIDE.slice(1).map(degrees => middleOf(turned([right, down], degrees)))], [halfWidth, halfHeight], place)
            : [beyond, oneSide, otherSide];
        const wanted = middle ? [[keep(middle[0], halfWidth, width), keep(middle[1], halfHeight, height)], ...atPoint] : atPoint;
        const [x, y] = wanted.find(isFree) ?? wanted[0];
        names.push({ x, y, halfWidth, halfHeight });
        this.#write(label, x - halfWidth, y, colour, NAME_BORDER);
    }

    /** Of these places for a name, those where neither an arrow, a line nor a ring crosses it. Between too many lines, those without arrows and rings. */
    #placesInTheClear(all, [halfWidth, halfHeight], place) {
        const items = [...this.#items.values()];
        const arrows = items.filter(({ kind }) => kind === 'arrow').map(({ from, to }) => [place(from), place(to)]);
        const lines = items.filter(({ kind }) => kind === 'line').map(({ at: [x, y], direction: [right, up] }) => [-1, 1].map(end => place([x + end * 100 * right, y + end * 100 * up])));
        const rings = this.#shownHandles().map(({ at }) => place(at));
        const distance = ([x, y], [toRight, down]) => Math.hypot(Math.max(0, Math.abs(toRight - x) - halfWidth), Math.max(0, Math.abs(down - y) - halfHeight));
        const withRoom = ways => all.filter(middle => rings.every(ring => distance(middle, ring) >= RING_RADIUS + CLEAR) && ways.every(way => {
            // The part of the way that is close enough to touch the name, in steps of two pixels.
            const [[x1, y1], [x2, y2]] = way;
            const length = Math.hypot(x2 - x1, y2 - y1);
            const nearest = length === 0 ? 0 : ((middle[0] - x1) * (x2 - x1) + (middle[1] - y1) * (y2 - y1)) / length;
            const reach = halfWidth + halfHeight + CLEAR;
            for (let along = Math.max(0, nearest - reach); along <= Math.min(length, nearest + reach); along += 2) {
                if (distance(middle, [x1 + along / length * (x2 - x1), y1 + along / length * (y2 - y1)]) < CLEAR) {
                    return false;
                }
            }
            return true;
        }));
        return [withRoom([...arrows, ...lines]), withRoom(arrows), all].find(places => places.length > 0);
    }

    #setFont(size, weight) {
        this.#context.font = `${weight} ${size}px ${this.#css('--font-ui')}`;
    }

    /** Text with a dark edge, so that it can be read on top of lines. */
    #write(text, x, y, colour, border = NUMBER_BORDER) {
        this.#pen('--board', border);
        this.#context.strokeText(text, x, y);
        this.#context.fillStyle = this.#css(colour);
        this.#context.fillText(text, x, y);
    }

    #pen(colour, thickness, dashes = []) {
        this.#context.strokeStyle = this.#css(colour);
        this.#context.lineWidth = thickness;
        this.#context.setLineDash(dashes);
    }

    #line(from, to) {
        this.#context.beginPath();
        this.#context.moveTo(...from);
        this.#context.lineTo(...to);
        this.#context.stroke();
    }

    #dot([x, y], radius, colour) {
        this.#context.fillStyle = this.#css(colour);
        this.#context.beginPath();
        this.#context.arc(x, y, radius, 0, 2 * Math.PI);
        this.#context.fill();
    }

    /** The point of an arrow. It ends exactly at the given place. */
    #head([x, y], right, down, length, colour, side = length * HEAD_WIDTH) {
        const context = this.#context;
        const [backX, backY] = [x - right * length, y - down * length];
        context.fillStyle = this.#css(colour);
        context.beginPath();
        context.moveTo(x, y);
        context.lineTo(backX - down * side, backY + right * side);
        context.lineTo(backX + down * side, backY - right * side);
        context.fill();
    }
}

function turned([right, down], degrees) {
    const [cos, sin] = [Math.cos(degrees * Math.PI / 180), Math.sin(degrees * Math.PI / 180)];
    return [right * cos - down * sin, right * sin + down * cos];
}

/** How far the lines along one side of a moved square are from each other in pixels, and which of them are drawn: every 1st, 2nd, 5th, ... */
function spacing(along, next) {
    const gap = Math.abs(along[0] * next[1] - along[1] * next[0]) / Math.hypot(...along);
    return { gap, every: Math.max(1, roundStep(CLOSEST / gap)) };
}

/** The middle of a pixel, not its edge. */
function sharp(position) {
    return Math.floor(position + 1e-6) + 0.5; // 79.99999999 is 80
}

/** Where a line without ends enters and leaves the picture, or null if it passes by. In pixels; the direction has the length 1. */
function crossing([x, y], [right, down], { width, height }) {
    let [enter, leave] = [-Infinity, Infinity];
    for (const [start, direction, size] of [[x, right, width], [y, down, height]]) {
        const [one, other] = [(-BEYOND - start) / direction, (size + BEYOND - start) / direction];
        if (direction !== 0) {
            enter = Math.max(enter, Math.min(one, other));
            leave = Math.min(leave, Math.max(one, other));
        } else if (start < -BEYOND || start > size + BEYOND) {
            return null;
        }
    }
    return enter < leave ? [enter, leave].map(way => [x + way * right, y + way * down]) : null;
}

/** Some places in the plane that have the colour of the item, unless something else lies above them. "step" is that of the grid. */
function placesOn({ kind, from, to, points, at, direction, first, second, isFlat, radius, hasDot }, scale, step) {
    const corners = Array.from({ length: (points?.length ?? 0) / 2 }, (_, i) => [points[2 * i], points[2 * i + 1]]);
    const between = ([x1, y1], [x2, y2]) => [0.2, 0.35, 0.5, 0.65, 0.8].map(share => [x1 + share * (x2 - x1), y1 + share * (y2 - y1)]);
    const along = ([x, y], [right, up]) => right === 0 && up === 0 ? []
        : multiples(0.5, -20, 20).map(way => way / Math.hypot(right, up)).map(way => [x + way * right, y + way * up]);
    switch (kind) {
        case 'arrow': return between(from, to);
        case 'line': return along(at, direction);
        case 'grid': return isFlat
            ? along([0, 0], Math.hypot(...first) > Math.hypot(...second) ? first : second)
            : [[first, second], [second, first]].flatMap(([side, next]) => {
                // The two lines next to the one through 0, which may lie below an arrow or an axis.
                const [sideInPixels, nextInPixels] = [side, next].map(arrow => arrow.map(part => part * step * scale));
                const nearest = step * spacing(sideInPixels, nextInPixels).every;
                return [-nearest, nearest].flatMap(way => along(next.map(part => way * part), side));
            });
        case 'path': return corners;
        case 'shape': return corners.flatMap((corner, i) => between(corner, corners[(i + 1) % corners.length]));
        case 'angle': return [0.2, 0.4, 0.5, 0.6].map(share => from + share * (to - from))
            .map(angle => [at[0] + radius / scale * Math.cos(angle), at[1] + radius / scale * Math.sin(angle)]);
        case 'goal': return [0.1, 0.35, 0.6, 0.85].map(share => share * 2 * Math.PI)
            .map(angle => [at[0] + GOAL_RADIUS / scale * Math.cos(angle), at[1] + GOAL_RADIUS / scale * Math.sin(angle)]);
        default: return hasDot ? [at] : [];
    }
}

/** How many steps to the right and up a key means. As usual for areas, Page Up and Page Down go far up and down, Home and End far to the side. */
function stepsOf({ key, shiftKey, ctrlKey, altKey, metaKey }) {
    if (ctrlKey || altKey || metaKey) {
        return null; // belongs to the browser
    }

    const count = shiftKey ? 10 : 1;
    return {
        ArrowRight: [count, 0],
        ArrowLeft: [-count, 0],
        ArrowUp: [0, count],
        ArrowDown: [0, -count],
        PageUp: [0, 10],
        PageDown: [0, -10],
        End: [10, 0],
        Home: [-10, 0],
    }[key] ?? null;
}
