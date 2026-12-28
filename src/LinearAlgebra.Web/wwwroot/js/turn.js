// Lets a long calculation go on while nobody can see the page (Interop/Turn.cs).
//
// Between two portions of its work, a page has to give the browser a turn. The usual way is a timer, but in a hidden tab, browsers
// let timers run only about once per second. A message that the page sends to itself arrives at once, also there.

const { port1: inbox, port2: outbox } = new MessageChannel();

/** "goOn" is called once for each message of send(), as soon as the browser has done everything that was waiting before it. */
export function listen(goOn) {
    inbox.onmessage = () => goOn();
}

export function send() {
    outbox.postMessage(null);
}

/** True if nobody can see the page: it is in another tab, or the window is minimized or covered. */
export function isHidden() {
    return document.hidden;
}
