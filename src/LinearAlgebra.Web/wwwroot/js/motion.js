// Gives a movement its frames (Interop/Motion.cs). C# decides where everything is; this only tells it how much time has passed.

const frames = new Map(); // id -> the number of the next frame

/** Calls "pass" once per frame with the milliseconds since the start, until stop() is called. */
export function start(id, pass) {
    stop(id);
    const begin = performance.now();
    const next = () => frames.set(id, requestAnimationFrame(now => {
        next(); // first, because "pass" may stop it
        pass(Math.max(0, now - begin)); // the frame may have begun a little before the movement
    }));
    next();
}

export function stop(id) {
    cancelAnimationFrame(frames.get(id));
    frames.delete(id);
}

/** True if a movement would be unwelcome or if nobody could see it: a hidden page gets no frames. */
export function isUnwanted() {
    return document.hidden || matchMedia('(prefers-reduced-motion: reduce)').matches;
}

/** Calls "hide" whenever the page disappears, so that no movement stops halfway. */
export function watch(hide) {
    document.addEventListener('visibilitychange', () => {
        if (document.hidden) {
            hide();
        }
    });
}
