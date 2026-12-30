// Space: arrows, lines, dots, rings, a cube with a letter F, sheets that one can see through, right angles and names, drawn with three.js. C# calculates everything
// (Interop/Space.cs) and counts to the right, up, and forward, away from the viewer.
//
// Beside the picture there can be a second one, for example of a goal. Both are on the same canvas and are always seen from the same direction.

import {
    BufferAttribute, BufferGeometry, CatmullRomCurve3, ConeGeometry, DirectionalLight, DoubleSide, Group, HemisphereLight, Mesh, MeshLambertMaterial,
    OrthographicCamera, PerspectiveCamera, SphereGeometry, TubeGeometry, Vector3,
} from './three.bundle.js';
import { Stage, openCanvas } from './stage.js';

// All sizes are in pixels. So everything is equally thick, however large the picture is.
const ARROW_LINE = 4;
const FAINT_LINE = 2;
const DASH = [7, 5]; // a dash and the gap after it
const HEAD_LENGTH = 16;
const HEAD_WIDTH = 0.42; // half of it, compared with its length
const LINE = 2;
const EDGE_LINE = 1.5; // of a cube
const DOT_RADIUS = 5;
const OWN_DOT_RADIUS = 6; // of dots with colours of their own
const RIGHT_ANGLE = 14;
const RING_RADIUS = 12; // around a dot
const RING_LINE = 2.5;

const NAME_SIZE = 17;
const NAME_BORDER = 6;
const NAME_DISTANCES = [10, 18, 28, 38]; // from the point of an arrow to its name, whichever has room
const WAYS_ASIDE = Array.from({ length: 24 }, (_, i) => (i % 2 === 0 ? 1 : -1) * 15 * Math.ceil(i / 2)); // 0, -15, 15, -30, ...: in degrees, where a name looks for room around the point of its arrow
const CLEAR = 3; // so many pixels at least are between a name and everything else
const TIP = 9; // around the point of an arrow, no name should stand

const MARGIN = 24; // around a picture with names
const NARROW_MARGIN = 6; // around one without
const CAPTION_HEIGHT = 26;
const CAPTION_EDGE = 2; // between a caption and the edge of the canvas
const CAPTION_GAP = 12; // between two captions

// Light and shade. What faces the viewer has nearly its exact colour, so that yellow is the same yellow as on the plane, and the rest is a little darker.
const EVERYWHERE = 0.5;
const FROM_THE_LAMP = 0.5;
const LAMP = [-0.25, 0.55, 0.8]; // a little to the left of the viewer and above

const SEE_THROUGH = 0.24; // how much of its colour a sheet shows, about as much as a shape on the plane

// The letter F of Figure.cs, made of three bars: from the left, from below, to the right, up.
const F = [[0.2, 0.1, 0.4, 0.9], [0.4, 0.4, 0.7, 0.56], [0.4, 0.74, 0.8, 0.9]];

const spaces = new Map(); // element id -> Space

/**
 * Returns false, and shows the message instead of a picture, if the browser has no WebGL.
 *
 * "room" is what can be seen from every direction: right, up and forward of its middle, half its size in these three directions, and a radius. A radius of
 * 0 means a box, and a size of 0 a ball. "pane" is empty, or it is xMin, yMin, xMax, yMax on a window pane: then the eye is at 0 and looks forward through a
 * pane that is 1 away, and the picture cannot be turned. "from" is the direction from which one looks at first, as for lookFrom.
 */
export function create(id, kind, description, noWebGlMessage, room, pane, from) {
    dispose(id);
    const opened = openCanvas(id, noWebGlMessage);
    if (opened) {
        spaces.set(id, new Space(opened, { kind, description, room, pane, from }));
    }
    return opened !== null;
}

/** "points" are right, up and forward of the place where it begins, and then of its point. */
export function updateArrow(id, isBeside, name, points, colour, label, isFaint) {
    spaces.get(id)?.set(isBeside, name, Arrow, { points: points.slice(), colour, label, isFaint });
}

/** From one place to another. A name stands beside the second one. */
export function updateLine(id, isBeside, name, points, colour, label, isFaint) {
    spaces.get(id)?.set(isBeside, name, Line, { points: points.slice(), colour, label, isFaint });
}

export function updateDot(id, isBeside, name, x, y, z, colour, label, hasDot) {
    spaces.get(id)?.set(isBeside, name, Dot, { points: [x, y, z], colour, label, hasDot });
}

/** Dots with colours of their own. "points" are right, up, forward, right, ..., and "colours" red, green and blue from 0 to 1 for each of them. */
export function updateDots(id, isBeside, name, points, colours) {
    spaces.get(id)?.set(isBeside, name, Dots, { points: points.slice(), colours: colours.slice() });
}

/** A ring around a place, for one of many dots. It lies in front of everything, as the names do: otherwise other dots would hide it. */
export function updateRing(id, isBeside, name, x, y, z, colour) {
    spaces.get(id)?.set(isBeside, name, Ring, { points: [x, y, z], colour });
}

/** A cube around 0, with edges of the length "size" at rest and a letter F on its front, where a matrix takes it. "columns" are its nine numbers. */
export function updateCube(id, isBeside, name, columns, size) {
    spaces.get(id)?.set(isBeside, name, Cube, { columns: columns.slice(), size });
}

/** A piece of a plane that one can see through. "points" are one corner and the two arrows along its sides. */
export function updateSheet(id, isBeside, name, points, colour) {
    spaces.get(id)?.set(isBeside, name, Sheet, { points: points.slice(), colour });
}

/** The sign for a right angle. "points" are the corner and the two directions. */
export function updateRightAngle(id, isBeside, name, points, colour) {
    spaces.get(id)?.set(isBeside, name, RightAngle, { points: points.slice(), colour });
}

export function remove(id, isBeside, name) {
    spaces.get(id)?.remove(isBeside, name);
}

/**
 * Shows the second picture. "size" is its scale compared with that of the first one, and "reach" how much of the room has to fit into it. A size of 0 hides
 * it, but keeps what has been drawn.
 */
export function showBeside(id, size, reach) {
    spaces.get(id)?.showBeside(size, reach);
}

/** What stands below both pictures. */
export function setCaptions(id, first, second) {
    spaces.get(id)?.setCaptions([first, second]);
}

/** Looks at the middle from this direction. Its length does not matter: (0, 0, -1) is from the front, because the viewer is there. */
export function lookFrom(id, x, y, z) {
    spaces.get(id)?.lookFromPlace([x, y, z]);
}

/** Says anew what there is to see, for people who cannot see it. */
export function describe(id, description) {
    spaces.get(id)?.describe(description);
}

/** True if there is something on the canvas wherever something should be. For tests. */
export function isDrawn(id) {
    return spaces.get(id)?.isDrawn() ?? false;
}

/** Where places are on the canvas, in CSS pixels: x, y, x, y, ... For tests. */
export function whereIs(id, isBeside, points) {
    return spaces.get(id)?.whereIs(isBeside, points.slice()) ?? [];
}

/** From where the picture is seen: right, up, forward, with the length 1. For tests. */
export function direction(id) {
    return spaces.get(id)?.seenFrom() ?? [];
}

/** All pixels as they are shown now, { width, height, data }, row by row from the bottom. For tests. */
export function picture(id) {
    return spaces.get(id)?.pixels() ?? null;
}

export function dispose(id) {
    spaces.get(id)?.dispose();
    spaces.delete(id);
}

/**
 * Our numbers inside, those of three.js outside. This is the only place that knows about the difference: we count forward, away from the viewer, and
 * three.js counts towards them.
 */
function newRoom() {
    const room = new Group();
    room.scale.z = -1;
    return room;
}

class Space extends Stage {
    materials = new Materials(variable => this.#css(variable));
    #parts = [new Part(), new Part()]; // the picture, and the one beside it
    #besideSize = 0;
    #besideReach = 1;
    #captions = ['', ''];
    #room;
    #pane;
    #names = document.createElement('canvas'); // lies above the picture, because names and rings are never hidden
    #pen = this.#names.getContext('2d');
    #colours = new Map(); // CSS variable -> value. Reading it from the page is slow
    #listeners = new AbortController();

    constructor(opened, { kind, description, room, pane, from }) {
        const hasPane = pane.length > 0;
        const camera = hasPane ? new PerspectiveCamera() : new OrthographicCamera();
        const lamp = new DirectionalLight(0xffffff, FROM_THE_LAMP * Math.PI);
        lamp.position.set(...LAMP);
        camera.add(lamp); // it comes along, so the side we look at is never in the dark
        super(opened, camera, !hasPane, dispose);

        this.#room = { middle: room.slice(0, 3), half: room.slice(3, 6), radius: room[6] };
        this.#pane = hasPane ? pane : null;
        this.scene.add(new HemisphereLight(0xffffff, 0xffffff, EVERYWHERE * Math.PI), ...this.#parts.map(part => part.group));
        this.#parts[1].group.visible = false;
        this.scene.updateMatrixWorld();

        // Whoever uses the keyboard reaches the picture with the Tab key. "application" lets a screen reader pass the arrow keys on.
        this.canvas.setAttribute('role', hasPane ? 'img' : 'application');
        if (!hasPane) {
            this.canvas.setAttribute('aria-roledescription', kind);
        }
        this.describe(description);
        this.#names.className = 'names';
        this.#names.setAttribute('aria-hidden', 'true');
        this.element.append(this.#names);

        matchMedia('(prefers-color-scheme: dark)').addEventListener('change', () => {
            this.#colours.clear();
            this.materials.paint();
            this.renderSoon();
        }, { signal: this.#listeners.signal });

        if (!hasPane) {
            this.middle.set(...this.#room.middle).applyMatrix4(this.#parts[0].group.matrixWorld);
            this.aim(this.#directionOf(from));
        }
        this.resize();
    }

    /** Something new, or other numbers for what has the same name. Only what is of another kind has to be made anew. */
    set(isBeside, name, Kind, data) {
        const { group, items } = this.#parts[isBeside ? 1 : 0];
        let item = items.get(name);
        if (!(item instanceof Kind)) {
            item?.dispose();
            item = new Kind(this.materials);
            items.set(name, item);
            group.add(item.group);
        }
        item.update(data);
        this.renderSoon();
    }

    remove(isBeside, name) {
        const { items } = this.#parts[isBeside ? 1 : 0];
        items.get(name)?.dispose();
        items.delete(name);
        this.renderSoon();
    }

    showBeside(size, reach) {
        this.#besideSize = size;
        this.#besideReach = reach;
        this.#parts[1].group.visible = size > 0;
        this.renderSoon();
    }

    setCaptions(captions) {
        this.#captions = captions;
        this.renderSoon();
    }

    lookFromPlace(place) {
        if (!this.#pane) {
            this.lookFrom(this.#directionOf(place));
        }
    }

    describe(description) {
        this.canvas.setAttribute('aria-label', description);
    }

    render() {
        super.render();
        this.#writeNames();
    }

    /** First the camera, then everything whose size is given in pixels. */
    placeCamera() {
        const pixelsPerStep = this.#pane ? this.#lookThroughPane() : this.#lookAtRoom();
        this.camera.updateMatrixWorld();
        for (const { group, items } of this.#parts.filter(part => part.group.visible)) {
            group.updateMatrixWorld();
            // How long a pixel is at a place, in our numbers. Behind the pane, everything gets smaller with its distance.
            const pixel = this.#pane ? place => Math.max(place.z, 0.01) / pixelsPerStep : () => 1 / (pixelsPerStep * group.scale.y);
            items.forEach(item => item.arrange(pixel));
        }
    }

    isDrawn() {
        const { width, height, data } = this.pixels();
        const isAnythingAt = place => {
            const [x, y] = this.#toPixels(this.#parts[0], place);
            const [column, row] = [Math.floor(x / this.width * width), Math.floor((1 - y / this.height) * height)];
            return column >= 0 && column < width && row >= 0 && row < height && data[4 * (row * width + column) + 3] > 0;
        };
        const items = [...this.#parts[0].items.values()];
        return items.length > 0 && items.every(item => item.places().every(isAnythingAt));
    }

    whereIs(isBeside, points) {
        this.placeCamera();
        return placesOf(points).flatMap(place => this.#toPixels(this.#parts[isBeside ? 1 : 0], place));
    }

    seenFrom() {
        // The way back through the same place: whatever it does to a number, doing it twice changes nothing.
        const { x, y, z } = this.camera.position.clone().sub(this.middle).normalize().applyMatrix4(newestMatrix(this.#parts[0].group));
        return [x, y, z];
    }

    dispose() {
        this.#listeners.abort();
        this.#parts.forEach(({ items }) => items.forEach(item => item.dispose()));
        this.materials.dispose();
        super.dispose();
    }

    /** A direction of ours as the stage counts it. */
    #directionOf(place) {
        const { x, y, z } = new Vector3(...place).applyMatrix4(newestMatrix(this.#parts[0].group)).normalize();
        return { around: Math.atan2(x, z), fromTop: Math.acos(Math.min(Math.max(y, -1), 1)) };
    }

    /**
     * Without perspective, so that lengths can be compared: shows the room as large as possible without cutting off anything, seen from wherever the camera
     * is. The second picture lies beside it on the screen, and not in space. So it is there in every view. Returns how many pixels one step has.
     */
    #lookAtRoom() {
        const { half, radius } = this.#room;
        const size = 4 * (Math.hypot(...half) + radius);
        const { around, fromTop } = this.direction();
        this.aim({ around, fromTop });
        this.camera.position.sub(this.middle).multiplyScalar(size).add(this.middle); // without perspective, any distance will do
        this.camera.lookAt(this.middle);

        // The first two columns of the camera are the directions to the right and up in the picture.
        this.camera.updateMatrixWorld();
        const columns = this.camera.matrixWorld.elements;
        const [toRight, up] = [0, 4].map(first => half.reduce((sum, length, i) => sum + Math.abs(columns[first + i]) * length, radius));
        const isBeside = this.#besideSize > 0;
        const share = isBeside ? this.#besideSize * this.#besideReach : 0;
        const caption = this.#captions.some(text => text) ? CAPTION_HEIGHT : 0;
        const margins = this.#parts.map(({ items }) => [...items.values()].some(item => item.name()?.label) ? MARGIN : NARROW_MARGIN);
        const free = [this.width - 2 * margins[0] - (isBeside ? 2 * margins[1] : 0), this.height - 2 * margins[0] - caption];
        const scale = Math.max(1, Math.min(free[0] / (2 * toRight * (1 + share)), free[1] / (2 * up * Math.max(1, share))));

        // Both pictures side by side, and the same room to the left of the first one and to the right of the second one.
        const widths = [1, share].map((part, i) => 2 * margins[i] + 2 * toRight * part * scale);
        const left = isBeside ? (this.width - widths[0] - widths[1]) / 2 : (this.width - widths[0]) / 2;
        this.#parts[0].centre = left + widths[0] / 2;
        this.#parts[1].centre = left + widths[0] + widths[1] / 2;
        const height = (this.height - caption) / 2;

        const beside = this.#parts[1].group;
        const aside = (this.#parts[1].centre - this.#parts[0].centre) / scale;
        beside.position.set(columns[0], columns[1], columns[2]).multiplyScalar(aside).add(this.middle);
        beside.scale.copy(this.#parts[0].group.scale).multiplyScalar(this.#besideSize || 1);
        const middle = new Vector3(...this.#room.middle).multiply(beside.scale);
        beside.position.sub(middle);

        this.camera.left = -this.#parts[0].centre / scale;
        this.camera.right = (this.width - this.#parts[0].centre) / scale;
        this.camera.top = height / scale;
        this.camera.bottom = -(this.height - height) / scale;
        this.camera.near = 0;
        this.camera.far = 2 * size;
        this.camera.updateProjectionMatrix();
        return scale;
    }

    /** The eye is at 0. One step on the pane to the right is as long as one step up, so there is usually more to see on two sides, as on the plane. */
    #lookThroughPane() {
        const [xMin, yMin, xMax, yMax] = this.#pane;
        const scale = Math.min(this.width / (xMax - xMin), this.height / (yMax - yMin));
        const [x, y, right, up] = [(xMin + xMax) / 2, (yMin + yMax) / 2, this.width / scale / 2, this.height / scale / 2];
        const near = 0.05;
        this.camera.projectionMatrix.makePerspective(
            near * (x - right), near * (x + right), near * (y + up), near * (y - up), near, 1000, this.camera.coordinateSystem);
        this.camera.projectionMatrixInverse.copy(this.camera.projectionMatrix).invert();
        return scale;
    }

    /** Where a place is on the canvas, in CSS pixels. */
    #toPixels({ group }, place) {
        const { x, y } = new Vector3(place.x, place.y, place.z).applyMatrix4(group.matrixWorld).project(this.camera);
        return [(x + 1) / 2 * this.width, (1 - y) / 2 * this.height];
    }

    /** Names lie in front of everything, and each looks for a place where it lies on nothing. */
    #writeNames() {
        const pen = this.#pen;
        const ratio = this.renderer.getPixelRatio();
        const [columns, rows] = [Math.round(this.width * ratio), Math.round(this.height * ratio)];
        if (this.#names.width !== columns || this.#names.height !== rows) {
            [this.#names.width, this.#names.height] = [columns, rows];
        }
        pen.setTransform(ratio, 0, 0, ratio, 0, 0);
        pen.clearRect(0, 0, this.width, this.height);
        pen.textBaseline = 'middle';
        pen.lineJoin = 'round';

        this.#writeCaptions();
        this.#useFont(NAME_SIZE);

        for (const part of this.#parts.filter(({ group }) => group.visible)) {
            const items = [...part.items.values()];
            const place = point => this.#toPixels(part, point);
            const ways = items.flatMap(item => item.ways().map(way => way.map(place)));
            const tips = items.flatMap(item => item.tips().map(place));
            const strokes = items.flatMap(item => item.strokes(this.#towardsViewer(part)).map(way => way.map(place)));
            const rings = items.filter(item => item.ring()).map(item => ({ middle: place(item.ring()), colour: item.colour }));
            rings.forEach(({ middle, colour }) => this.#drawRing(middle, colour));
            const names = []; // where they are
            for (const item of items.filter(item => item.name()?.label)) {
                const { label, at, from } = item.name();
                const [point, start] = [at, from].map(place);
                const half = [pen.measureText(label).width / 2, NAME_SIZE * 0.42];
                const middle = this.#placeOfName(item, point, start, half, { ways, tips, strokes, rings, names });
                names.push({ middle, half });
                this.#write(label, [middle[0] - half[0], middle[1]], item.colour);
            }
        }
    }

    /** Below the middle of each picture. Where there is too little room for both, as for long German words on a small phone, they move apart and get smaller. */
    #writeCaptions() {
        const shown = this.#captions.map((text, i) => ({ text, centre: this.#parts[i].centre })).filter(({ text }, i) => text && (i === 0 || this.#besideSize > 0));
        const measure = () => shown.map(({ text }) => this.#pen.measureText(text).width);
        const sum = widths => widths.reduce((all, width) => all + width, 0);
        this.#useFont(NAME_SIZE);
        const room = this.width - 2 * CAPTION_EDGE - (shown.length - 1) * CAPTION_GAP;
        this.#useFont(NAME_SIZE * Math.min(1, room / Math.max(sum(measure()), 1)));

        const widths = measure();
        let left = CAPTION_EDGE; // where the next one may begin
        shown.forEach(({ text, centre }, i) => {
            const others = widths.slice(i + 1); // they need room on the right
            const right = this.width - CAPTION_EDGE - sum(others) - others.length * CAPTION_GAP;
            const x = Math.max(left, Math.min(centre - widths[i] / 2, right - widths[i]));
            this.#write(text, [x, this.height - CAPTION_HEIGHT / 2], '--chalk');
            left = x + widths[i] + CAPTION_GAP;
        });
    }

    #useFont(size) {
        this.#pen.font = `600 ${size}px ${this.#css('--font-ui')}`;
    }

    /** The direction to the viewer in the numbers of a picture. */
    #towardsViewer({ group }) {
        return this.camera.position.clone().sub(this.middle).transformDirection(newestMatrix(group).clone().invert());
    }

    /** Beyond the point of an arrow if there is room, otherwise around it. What is worst comes first: a name on a name, on a point or a ring, on a line, on the F. */
    #placeOfName(item, [x, y], [startX, startY], half, { ways, tips, strokes, rings, names }) {
        const length = Math.hypot(x - startX, y - startY);
        const [right, down] = length > 4 ? [(x - startX) / length, (y - startY) / length] : [Math.SQRT1_2, Math.SQRT1_2]; // an arrow seen from its end
        let [best, least, bestWay] = [[x, y], Infinity, ''];
        for (const [i, distance] of NAME_DISTANCES.entries()) {
            for (const [j, degrees] of WAYS_ASIDE.entries()) {
                const [cos, sin] = [Math.cos(degrees * Math.PI / 180), Math.sin(degrees * Math.PI / 180)];
                const way = [right * cos - down * sin, right * sin + down * cos];
                const middle = [x, y].map((value, k) => value + way[k] * (distance + Math.abs(way[0]) * half[0] + Math.abs(way[1]) * half[1]));
                const isOutside = middle.some((value, k) => value < half[k] + 2 || value > [this.width, this.height][k] - half[k] - 2);
                const burden = (isOutside ? 1000 : 0)
                    + 300 * names.filter(name => [0, 1].every(k => Math.abs(name.middle[k] - middle[k]) < name.half[k] + half[k] + CLEAR)).length
                    + 100 * tips.filter(tip => crosses([tip, tip], middle, half, TIP)).length
                    + 100 * rings.filter(ring => crosses([ring.middle, ring.middle], middle, half, RING_RADIUS + CLEAR)).length
                    + 30 * ways.filter(way => crosses(way, middle, half, CLEAR)).length
                    + 10 * strokes.filter(way => crosses(way, middle, half, 1)).length
                    + 2 * i + 0.05 * j
                    - (item.wayOfName === `${i} ${j}` ? 1 : 0); // it stays where it is unless another place is clearly better
                if (burden < least) {
                    [best, least, bestWay] = [middle, burden, `${i} ${j}`];
                }
            }
        }
        item.wayOfName = bestWay;
        return best;
    }

    /** With a dark edge, so that it can be read on top of everything. */
    #write(text, [x, y], colour) {
        this.#pen.strokeStyle = this.#css('--board');
        this.#pen.lineWidth = NAME_BORDER;
        this.#pen.strokeText(text, x, y);
        this.#pen.fillStyle = this.#css(colour);
        this.#pen.fillText(text, x, y);
    }

    /** With a dark edge as well, for a ring around a white dot among white ones. */
    #drawRing([x, y], colour) {
        this.#pen.beginPath();
        this.#pen.arc(x, y, RING_RADIUS, 0, 2 * Math.PI);
        for (const [thickness, variable] of [[RING_LINE + 3, '--board'], [RING_LINE, colour]]) {
            this.#pen.lineWidth = thickness;
            this.#pen.strokeStyle = this.#css(variable);
            this.#pen.stroke();
        }
    }

    /** The value of a CSS variable. */
    #css(variable) {
        let value = this.#colours.get(variable);
        if (value === undefined) {
            value = getComputedStyle(this.element).getPropertyValue(variable).trim();
            this.#colours.set(variable, value);
        }
        return value;
    }
}

/** One of the two pictures: what C# has sent for it. */
class Part {
    group = newRoom();
    items = new Map(); // name -> item
    centre = 0; // of the picture on the canvas, in pixels from the left
}

/** One material for each colour and kind, for everything in a picture. */
class Materials {
    #css;
    #all = new Map(); // kind and CSS variable -> { material, variable }

    constructor(css) {
        this.#css = css;
    }

    /** With light and shade, so that one sees what is round and where a cube has its edges. A mirrored cube is inside out, so it needs both sides. */
    solid(variable) {
        return this.#get('solid', variable, () => new MeshLambertMaterial({ side: DoubleSide }));
    }

    /** In exactly this colour everywhere. */
    flat(variable) {
        return this.#get('flat', variable, () => withoutLight(new MeshLambertMaterial({ side: DoubleSide })));
    }

    seeThrough(variable) {
        return this.#get('see-through', variable, () => withoutLight(new MeshLambertMaterial({
            side: DoubleSide, transparent: true, opacity: SEE_THROUGH, depthWrite: false,
        })));
    }

    /** The colours come from the corners of the shape. */
    own() {
        return this.#get('own', '', () => withoutLight(new MeshLambertMaterial({ vertexColors: true })));
    }

    /** Reads all colours from the page again. */
    paint() {
        for (const { material, variable } of this.#all.values()) {
            if (variable) {
                material.color.set(this.#css(variable));
            }
        }
    }

    dispose() {
        this.#all.forEach(({ material }) => material.dispose());
        this.#all.clear();
    }

    #get(kind, variable, make) {
        const key = `${kind} ${variable}`;
        let one = this.#all.get(key);
        if (!one) {
            one = { material: make(), variable };
            this.#all.set(key, one);
            if (variable) {
                one.material.color.set(this.#css(variable));
            }
        }
        return one.material;
    }
}

/** The bundle has no material without light. This one leaves out the last step, in which the light is added. */
function withoutLight(material) {
    material.onBeforeCompile = shader => {
        shader.fragmentShader = shader.fragmentShader.replace('#include <opaque_fragment>', 'outgoingLight = diffuseColor.rgb;\n#include <opaque_fragment>');
    };
    return material;
}

// Straight pieces, points and balls are always the same three shapes, only stretched. They have the length or the radius 1 and are never given back,
// because there are only three of them on a page.
const PIPE = new TubeGeometry(new CatmullRomCurve3([new Vector3(0, 0, 0), new Vector3(0, 1, 0)]), 1, 1, 12); // open at both ends
const CONE = new ConeGeometry(1, 1, 24).translate(0, -0.5, 0); // its point is at 0
const BALL = new SphereGeometry(1, 16, 12);
const UP = new Vector3(0, 1, 0);

/** What all kinds of things have in common. */
class Item {
    group = new Group();
    colour = '--chalk';
    data = {};
    points = [];
    wayOfName = ''; // where its name stands now
    #pieces = new Group(); // pipes, points and balls
    #shapes = []; // shapes that only this item has
    #used = 0; // how many pieces there are in the current picture

    constructor(materials) {
        this.materials = materials;
        this.group.add(this.#pieces);
    }

    /** Other numbers from C#. */
    update(data) {
        this.data = data;
        this.colour = data.colour ?? this.colour;
        this.points = placesOf(data.points ?? []);
    }

    /** Called before every picture. "pixel" says how long a pixel is at a place. */
    arrange(pixel) {
        this.#used = 0;
        this.draw(pixel);
        while (this.#pieces.children.length > this.#used) {
            this.#pieces.remove(this.#pieces.children.at(-1));
        }
    }

    draw(pixel) {
    }

    /** What is drawn as a line, for names that must not lie on it: pairs of places. */
    ways() {
        return [];
    }

    /** The points of arrows, and dots. */
    tips() {
        return [];
    }

    /** Lines on the letter F, if it faces the viewer. */
    strokes(towardsViewer) {
        return [];
    }

    name() {
        return null;
    }

    /** The place around which there is a ring. */
    ring() {
        return null;
    }

    /** Some places that it covers. */
    places() {
        return this.points;
    }

    dispose() {
        this.group.removeFromParent();
        this.discardShapes();
    }

    /** Gives back the shapes, because others are needed. */
    discardShapes() {
        this.#shapes.forEach(({ shape, mesh }) => {
            shape.dispose();
            mesh.removeFromParent();
        });
        this.#shapes = [];
    }

    /** A shape of its own, with room for so many corners. */
    shape(corners, material, attributes = ['position', 'normal']) {
        const shape = new BufferGeometry();
        for (const attribute of attributes) {
            shape.setAttribute(attribute, new BufferAttribute(new Float32Array(3 * corners), 3));
        }
        const mesh = new Mesh(shape, material);
        mesh.frustumCulled = false; // three.js would have to measure it again after every change
        this.#shapes.push({ shape, mesh });
        this.group.add(mesh);
        return shape;
    }

    /** Puts one of the three shapes into the picture. Those of the last picture are used again. */
    piece(shape, material, position, scale, direction = UP) {
        let mesh = this.#pieces.children[this.#used];
        if (!mesh) {
            mesh = new Mesh(shape, material);
            this.#pieces.add(mesh);
        }
        this.#used++;
        [mesh.geometry, mesh.material] = [shape, material];
        mesh.position.copy(position);
        mesh.quaternion.setFromUnitVectors(UP, direction);
        mesh.scale.set(...scale);
    }

    /** A round line between two places, closed at both ends. */
    line(from, to, radius, material) {
        const way = to.clone().sub(from);
        const length = way.length();
        if (length > 0) {
            this.piece(PIPE, material, from, [radius, length, radius], way.divideScalar(length));
        }
        for (const end of [from, to]) {
            this.piece(BALL, material, end, [radius, radius, radius]);
        }
    }

    /** The same with gaps. It begins and ends with a dash. */
    dashes(from, to, radius, pixel, material) {
        const way = to.clone().sub(from);
        const [dash, gap] = DASH.map(length => length * pixel);
        const count = Math.max(1, Math.round((way.length() - dash) / (dash + gap)));
        const share = Math.min(1, dash / way.length());
        for (let i = 0; i <= count; i++) {
            const begin = i / count * (1 - share);
            this.line(from.clone().addScaledVector(way, begin), from.clone().addScaledVector(way, begin + share), radius, material);
        }
    }
}

class Arrow extends Item {
    /** Its point ends exactly at its place. */
    draw(pixel) {
        const [from, to] = this.points;
        const { isFaint, colour } = this.data;
        const material = this.materials.solid(colour);
        const size = pixel(to);
        const radius = (isFaint ? FAINT_LINE : ARROW_LINE) / 2 * size;
        const way = to.clone().sub(from);
        const length = way.length();
        if (length < radius) {
            this.piece(BALL, material, to, Array(3).fill(DOT_RADIUS * size)); // an arrow without a length
            return;
        }
        way.divideScalar(length);
        const head = Math.min(HEAD_LENGTH * (isFaint ? 0.75 : 1) * size, 0.6 * length);
        const neck = to.clone().addScaledVector(way, -0.95 * head);
        isFaint ? this.dashes(from, neck, radius, size, material) : this.line(from, neck, radius, material);
        this.piece(CONE, material, to, [HEAD_WIDTH * head, head, HEAD_WIDTH * head], way);
    }

    ways() {
        return [this.points];
    }

    tips() {
        return [this.points[1]];
    }

    name() {
        const [from, at] = this.points;
        return { label: this.data.label, at, from };
    }

    places() {
        return [0.05, 0.95].map(share => this.points[0].clone().lerp(this.points[1], share)); // a faint one has gaps between them
    }
}

class Line extends Item {
    draw(pixel) {
        const [from, to] = this.points;
        const { isFaint, colour } = this.data;
        const size = pixel(to);
        const material = this.materials.flat(colour);
        isFaint ? this.dashes(from, to, LINE / 2 * size, size, material) : this.line(from, to, LINE / 2 * size, material);
    }

    ways() {
        return [this.points];
    }

    name() {
        const [from, at] = this.points;
        return { label: this.data.label, at, from };
    }

    places() {
        return this.points;
    }
}

class Dot extends Item {
    draw(pixel) {
        if (this.data.hasDot) {
            const [place] = this.points;
            this.piece(BALL, this.materials.solid(this.data.colour), place, Array(3).fill(DOT_RADIUS * pixel(place)));
        }
    }

    tips() {
        return this.data.hasDot ? this.points : [];
    }

    name() {
        const [at] = this.points;
        return { label: this.data.label, at, from: at };
    }

    places() {
        return this.data.hasDot ? this.points : [];
    }
}

/** Not drawn by three.js, but on the canvas of the names. */
class Ring extends Item {
    ring() {
        return this.points[0];
    }

    places() {
        return [];
    }
}

/** All of them are one shape, or a hundred dots would be a hundred pieces for the graphics card. */
class Dots extends Item {
    #shape = null;
    #sizes = [];

    update(data) {
        const before = this.points.length;
        super.update(data);
        const each = BALL.getAttribute('position').count;
        if (before !== this.points.length) {
            this.discardShapes(); // also if there is no dot any more
            this.#shape = this.points.length > 0 ? this.#make(each) : null;
        }
        this.#sizes = []; // their places may have changed
        const colours = this.#shape?.getAttribute('color');
        this.points.forEach((_, i) => {
            const [red, green, blue] = [0, 1, 2].map(k => amountOfLight(data.colours[3 * i + k]));
            for (let j = 0; j < each; j++) {
                colours.setXYZ(i * each + j, red, green, blue);
            }
            colours.needsUpdate = true;
        });
    }

    draw(pixel) {
        const sizes = this.points.map(place => OWN_DOT_RADIUS * pixel(place));
        if (sizes.length === this.#sizes.length && sizes.every((size, i) => size === this.#sizes[i])) {
            return;
        }
        this.#sizes = sizes;
        const [corners, ball] = [this.#shape.getAttribute('position'), BALL.getAttribute('position')];
        this.points.forEach(({ x, y, z }, i) => {
            for (let j = 0; j < ball.count; j++) {
                corners.setXYZ(i * ball.count + j, x + sizes[i] * ball.getX(j), y + sizes[i] * ball.getY(j), z + sizes[i] * ball.getZ(j));
            }
        });
        corners.needsUpdate = true;
    }

    tips() {
        return this.points;
    }

    #make(each) {
        const shape = this.shape(each * this.points.length, this.materials.own(), ['position', 'color']);
        const sides = BALL.getIndex();
        const all = Array.from({ length: sides.count * this.points.length }, (_, i) => sides.getX(i % sides.count) + each * Math.floor(i / sides.count));
        shape.setIndex(all);
        return shape;
    }
}

/** A cube with an F on its front. A matrix takes its corners, so it can also lean, stretch, or lie flat. */
class Cube extends Item {
    #faces = null;
    #letter = null;

    update(data) {
        super.update(data);
        this.#faces ??= this.shape(36, this.materials.solid('--cube'));
        this.#letter ??= this.shape(6 * F.length, this.materials.flat('--chalk'));
        const [a, b, c] = placesOf(data.columns);
        this.to = (x, y, z) => new Vector3().addScaledVector(a, x * data.size).addScaledVector(b, y * data.size).addScaledVector(c, z * data.size);

        const corners = [];
        for (const side of [-0.5, 0.5]) {
            corners.push(...this.#rectangle([-0.5, -0.5, 0.5, 0.5], (u, v) => this.to(u, v, side)));
            corners.push(...this.#rectangle([-0.5, -0.5, 0.5, 0.5], (u, v) => this.to(v, side, u)));
            corners.push(...this.#rectangle([-0.5, -0.5, 0.5, 0.5], (u, v) => this.to(side, u, v)));
        }
        fill(this.#faces, corners);
        fill(this.#letter, F.flatMap(bar => this.#rectangle(bar, (u, v) => this.to(u - 0.5, v - 0.5, -0.505)))); // a little in front of its face

        // Which way the face with the F looks: across it, and away from the middle of the cube.
        this.front = a.clone().cross(b);
        if (this.front.dot(c) > 0) {
            this.front.negate();
        }
    }

    draw(pixel) {
        const material = this.materials.flat('--chalk-soft');
        const signs = [-0.5, 0.5];
        for (const u of signs) {
            for (const v of signs) {
                for (const edge of [[[-0.5, u, v], [0.5, u, v]], [[u, -0.5, v], [u, 0.5, v]], [[u, v, -0.5], [u, v, 0.5]]]) {
                    const [from, to] = edge.map(corner => this.to(...corner));
                    this.line(from, to, EDGE_LINE / 2 * pixel(from), material);
                }
            }
        }
    }

    strokes(towardsViewer) {
        if (this.front.dot(towardsViewer) <= 0) {
            return [];
        }
        // The four edges of each bar, and a line along its middle. A name is too large to lie between them.
        return F.flatMap(([left, bottom, right, top]) => {
            const place = (u, v) => this.to(u - 0.5, v - 0.5, -0.5);
            const corners = [place(left, bottom), place(right, bottom), place(right, top), place(left, top)];
            const [x, y] = [(left + right) / 2, (bottom + top) / 2];
            const middle = right - left > top - bottom ? [place(left, y), place(right, y)] : [place(x, bottom), place(x, top)];
            return [middle, ...corners.map((corner, i) => [corner, corners[(i + 1) % 4]])];
        });
    }

    places() {
        return [this.to(0, 0, 0)];
    }

    /** Two triangles. */
    #rectangle([left, bottom, right, top], to) {
        return [[left, bottom], [right, bottom], [right, top], [left, bottom], [right, top], [left, top]].map(([u, v]) => to(u, v));
    }
}

class Sheet extends Item {
    #shape = null;
    #material = null;
    corners = [];

    update(data) {
        super.update(data);
        const material = this.materials.seeThrough(data.colour);
        if (material !== this.#material) {
            this.discardShapes(); // another colour
            this.#shape = this.shape(6, material);
            this.#material = material;
        }
        const [corner, first, second] = this.points;
        this.corners = [corner, corner.clone().add(first), corner.clone().add(first).add(second), corner.clone().add(second)];
        const [p, q, r, s] = this.corners;
        fill(this.#shape, [p, q, r, p, r, s]);
    }

    draw(pixel) {
        const material = this.materials.flat(this.data.colour);
        this.corners.forEach((corner, i) => this.line(corner, this.corners[(i + 1) % 4], EDGE_LINE / 2 * pixel(corner), material));
    }

    places() {
        return [this.corners[0].clone().add(this.corners[2]).multiplyScalar(0.5)];
    }
}

class RightAngle extends Item {
    draw(pixel) {
        const [corner, first, second] = this.points;
        if (first.length() === 0 || second.length() === 0) {
            return; // no direction, no angle
        }
        const size = pixel(corner);
        const [along, up] = [first, second].map(way => way.clone().normalize().multiplyScalar(RIGHT_ANGLE * size));
        const material = this.materials.flat(this.data.colour);
        const middle = corner.clone().add(along).add(up);
        this.line(corner.clone().add(along), middle, LINE / 2 * size, material);
        this.line(middle, corner.clone().add(up), LINE / 2 * size, material);
    }

    places() {
        return [];
    }
}

/** Right, up, forward, right, ... as places. */
function placesOf(numbers) {
    return Array.from({ length: numbers.length / 3 }, (_, i) => new Vector3(numbers[3 * i], numbers[3 * i + 1], numbers[3 * i + 2]));
}

/** Writes the corners of triangles into a shape, and which way each triangle looks. */
function fill(shape, corners) {
    const [positions, normals] = ['position', 'normal'].map(name => shape.getAttribute(name));
    for (let i = 0; i < corners.length; i += 3) {
        const [p, q, r] = corners.slice(i, i + 3);
        const normal = q.clone().sub(p).cross(r.clone().sub(p)).normalize();
        [p, q, r].forEach((corner, j) => {
            positions.setXYZ(i + j, corner.x, corner.y, corner.z);
            normals.setXYZ(i + j, normal.x, normal.y, normal.z);
        });
    }
    positions.needsUpdate = normals.needsUpdate = true;
}

/** The numbers of a screen are not amounts of light, but three.js wants those: half the number is only about a fifth of the light. */
function amountOfLight(value) {
    return value <= 0.04045 ? value / 12.92 : ((value + 0.055) / 1.055) ** 2.4;
}

/** The place and the size of a group as they are now, and not as they were in the last picture. */
function newestMatrix(group) {
    group.updateMatrixWorld();
    return group.matrixWorld;
}

/** Whether a line on the canvas comes closer to a rectangle than "distance". */
function crosses([[x1, y1], [x2, y2]], middle, half, distance) {
    let [begin, end] = [0, 1];
    for (const [from, to, centre, size] of [[x1, x2, middle[0], half[0] + distance], [y1, y2, middle[1], half[1] + distance]]) {
        const way = to - from;
        const [low, high] = [centre - size - from, centre + size - from];
        if (Math.abs(way) < 1e-9) {
            if (low > 0 || high < 0) {
                return false;
            }
        } else {
            begin = Math.max(begin, Math.min(low / way, high / way));
            end = Math.min(end, Math.max(low / way, high / way));
        }
    }
    return begin <= end;
}
