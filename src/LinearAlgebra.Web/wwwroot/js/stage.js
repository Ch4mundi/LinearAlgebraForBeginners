// What every picture in space needs, whatever it shows (space.js): a canvas and its size, turning it with a mouse, a finger or the arrow keys, gliding to a
// view, and drawing no more often than necessary. Taken over from the course about the Fourier transform, with everything that was learned there.

import { OrbitControls, Scene, Vector3, WebGLRenderer } from './three.bundle.js';

const GLIDE_TIME = 500; // in milliseconds
const KEY_STEP = 10 * Math.PI / 180; // one press of an arrow key. Nine of them are a quarter turn
const SIDEWAYS = 20; // pixels. By then the browser has decided whether a finger scrolls the page
const NEARLY_ABOVE = 1e-4; // exactly 0 would forget which way is right. This is far less than one pixel beside it
const SHARPEST = 2; // pixels of the screen for one of the page. More is invisible and costs battery

const reducedMotion = matchMedia('(prefers-reduced-motion: reduce)');

/** Puts a canvas for pictures in space into the element with this id. Without WebGL, it puts the message there and returns null. */
export function openCanvas(id, message) {
    const element = document.getElementById(id);
    if (!element) { // the visitor left the page while this file was loading
        return null;
    }

    const canvas = document.createElement('canvas');
    const context = canvas.getContext('webgl2', { alpha: true, antialias: true });
    if (!context) {
        const words = document.createElement('p');
        words.textContent = message;
        element.replaceChildren(words);
        return null;
    }
    element.replaceChildren(canvas);
    return { element, canvas, context };
}

/**
 * Whoever extends it overrides placeCamera(), and calls resize() at the end of the constructor. Directions are those of three.js here: "around" is the angle
 * around the upright axis, 0 at the front and a quarter turn at the right, and "fromTop" the angle from straight above.
 */
export class Stage {
    element;
    canvas;
    renderer;
    camera;
    scene = new Scene();
    middle = new Vector3(); // what the camera looks at
    width = 1; // in CSS pixels
    height = 1;
    #controls = null;
    #glide = null; // the way to the view that lookFrom() asked for
    #frame = 0; // the number of the next frame if one has been requested
    #isNear = true; // whether somebody can see it, or nearly
    #isDue = false; // something has changed while nobody could see it
    #resizeObserver;
    #nearObserver;
    #listeners = new AbortController();

    /** "canTurn" is false for a camera that stays where it is. "leave" is called when the page has changed. */
    constructor({ element, canvas, context }, camera, canTurn, leave) {
        this.element = element;
        this.canvas = canvas;
        this.camera = camera;
        this.renderer = new WebGLRenderer({ canvas, context, alpha: true, antialias: true });
        this.scene.add(camera);

        const { signal } = this.#listeners;
        if (canTurn) {
            this.#listenToPointer(signal);
            this.#listenToKeys(signal);
        }
        canvas.addEventListener('webglcontextrestored', () => this.render(), { signal });
        document.addEventListener('visibilitychange', () => {
            if (document.hidden) {
                this.#finishGlide(); // a hidden page gets no frames, and nothing should stop halfway
            }
        }, { signal });

        this.#resizeObserver = new ResizeObserver(() => {
            if (element.isConnected) {
                this.resize();
            } else {
                leave(element.id);
            }
        });
        this.#resizeObserver.observe(canvas);
        this.#watchResolution();

        this.#nearObserver = new IntersectionObserver(entries => {
            this.#isNear = entries.at(-1).isIntersecting;
            if (this.#isNear && this.#isDue) {
                this.render(); // now and not in the next frame, or an old picture would be seen for a moment
            }
        }, { rootMargin: '50%' });
        this.#nearObserver.observe(canvas);
    }

    /** Puts the camera where it can see everything, without changing the direction of view. */
    placeCamera() {
    }

    render() {
        this.#isDue = false;
        this.placeCamera();
        this.renderer.render(this.scene, this.camera);
    }

    /** One picture for all changes until the next frame, and none while nobody can see it. */
    renderSoon() {
        this.#isDue = true;
        if (this.#frame === 0) {
            this.#frame = requestAnimationFrame(time => {
                this.#frame = 0;
                if (this.#glide) {
                    this.#glideOn(time);
                }
                if (this.#isNear) {
                    this.render();
                }
            });
        }
    }

    /** Glides to this direction, or shows it at once for visitors who prefer less motion. */
    lookFrom({ around, fromTop }) {
        const from = this.direction();
        const turn = 2 * Math.PI;
        this.#glide = {
            start: null, // the time of the first picture
            from,
            way: {
                around: ((around - from.around + 1.5 * turn) % turn) - turn / 2, // the shorter way round
                fromTop: fromTop - from.fromTop,
            },
            to: { around, fromTop },
        };
        if (reducedMotion.matches || document.hidden) {
            this.#finishGlide();
        }
        this.renderSoon();
    }

    /** From where the camera looks at the middle. */
    direction() {
        const { x, y, z } = this.camera.position.clone().sub(this.middle).normalize();
        return { around: Math.atan2(x, z), fromTop: Math.acos(Math.min(Math.max(y, -1), 1)) };
    }

    /** Looks at the middle from this direction, at once. */
    aim({ around, fromTop }) {
        const tilt = Math.min(Math.max(fromTop, NEARLY_ABOVE), Math.PI - NEARLY_ABOVE);
        this.camera.position.setFromSphericalCoords(1, tilt, around).add(this.middle);
    }

    /** All pixels as they are shown now, row by row from the bottom. The browser clears a picture after showing it, so this draws it again and reads at once. */
    pixels() {
        this.render();
        const gl = this.renderer.getContext();
        const { drawingBufferWidth: width, drawingBufferHeight: height } = gl;
        const data = new Uint8Array(4 * width * height);
        gl.readPixels(0, 0, width, height, gl.RGBA, gl.UNSIGNED_BYTE, data);
        return { width, height, data };
    }

    resize() {
        const { clientWidth: width, clientHeight: height } = this.canvas;
        if (width === 0 || height === 0) {
            return;
        }

        this.renderer.setPixelRatio(Math.min(devicePixelRatio, SHARPEST));
        this.renderer.setSize(width, height, false);
        this.width = width;
        this.height = height;
        this.render(); // now and not soon, because setSize() has cleared the picture
    }

    /** Browsers allow only about 16 of these pictures at a time, so all of it has to be given back. */
    dispose() {
        cancelAnimationFrame(this.#frame);
        this.#frame = -1; // nothing will be drawn any more
        this.#glide = null;
        this.#resizeObserver.disconnect();
        this.#nearObserver.disconnect();
        this.#listeners.abort();
        this.#controls?.dispose();
        this.renderer.dispose();
        this.renderer.forceContextLoss();
        this.element.replaceChildren();
    }

    /** The size stays the same when the window moves to a screen with another resolution, but the picture would be blurred. */
    #watchResolution() {
        matchMedia(`(resolution: ${devicePixelRatio}dppx)`).addEventListener('change', () => {
            this.resize();
            this.#watchResolution();
        }, { once: true, signal: this.#listeners.signal });
    }

    /**
     * A finger moving up or down scrolls the page, but the browser only knows that after a few pixels. Until then the picture would tilt with the finger. So a
     * finger can tilt it only after it has moved sideways, and if the browser takes the finger away for scrolling, the picture goes back to where it was.
     */
    #listenToPointer(signal) {
        const { canvas } = this;
        const before = new Vector3();
        let left = null; // where the finger touched the picture, or null if it can be tilted

        // These come before the controls, so that they hear of a finger first.
        const allowTilting = () => {
            left = null;
            this.#controls.minPolarAngle = 0;
            this.#controls.maxPolarAngle = Math.PI;
        };
        canvas.addEventListener('pointerdown', event => {
            this.#finishGlide(); // or the picture would stay on its way
            if (event.pointerType === 'touch') {
                left = event.clientX;
                before.copy(this.camera.position);
                this.#controls.minPolarAngle = this.#controls.maxPolarAngle = this.direction().fromTop;
            }
        }, { signal });
        canvas.addEventListener('pointermove', event => {
            if (left !== null && Math.abs(event.clientX - left) > SIDEWAYS) {
                allowTilting();
            }
        }, { signal });
        canvas.addEventListener('pointerup', allowTilting, { signal });
        canvas.addEventListener('pointercancel', () => {
            allowTilting();
            this.camera.position.copy(before);
            this.renderSoon();
        }, { signal });

        this.#controls = new OrbitControls(this.camera, canvas);
        this.#controls.target = this.middle;
        this.#controls.enableZoom = false; // the mouse wheel must keep scrolling the page
        this.#controls.enablePan = false;
        this.#controls.addEventListener('change', () => this.renderSoon());
        canvas.style.touchAction = 'pan-y'; // a finger moving up or down scrolls the page, sideways it turns the picture
    }

    /** The arrow keys do what the mouse does: what is in front goes to the right with "right", and up with "up". */
    #listenToKeys(signal) {
        this.canvas.tabIndex = 0;
        this.canvas.addEventListener('keydown', event => {
            const step = { ArrowRight: [-1, 0], ArrowLeft: [1, 0], ArrowUp: [0, 1], ArrowDown: [0, -1] }[event.key];
            if (!step || event.ctrlKey || event.altKey || event.metaKey || event.shiftKey) {
                return; // belongs to the browser
            }
            event.preventDefault(); // the page would scroll
            this.#finishGlide();
            const { around, fromTop } = this.direction();
            this.aim({ around: around + step[0] * KEY_STEP, fromTop: fromTop + step[1] * KEY_STEP });
            this.renderSoon();
        }, { signal });
    }

    #finishGlide() {
        if (this.#glide) {
            this.aim(this.#glide.to);
            this.#glide = null;
            this.renderSoon();
        }
    }

    #glideOn(time) {
        const { from, way, to } = this.#glide;
        this.#glide.start ??= time;
        const share = (time - this.#glide.start) / GLIDE_TIME;
        if (share >= 1) {
            this.aim(to);
            this.#glide = null;
        } else {
            const eased = share * share * (3 - 2 * share); // a gentle start and end
            this.aim({ around: from.around + eased * way.around, fromTop: from.fromTop + eased * way.fromTop });
            this.renderSoon();
        }
    }
}
