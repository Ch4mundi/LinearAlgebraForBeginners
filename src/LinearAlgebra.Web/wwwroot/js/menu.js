// The list of chapters in the header is a <details>, which opens and closes without any script. This adds what visitors expect of a
// menu: Escape closes it, and so does a click or the focus somewhere else. The whole document listens, and not the menu itself:
// when Blazor shows another page, it may exchange the header.

const openMenu = () => document.querySelector('header details[open]');

function closeUnlessIn(target) {
    const menu = openMenu();
    if (menu && !menu.contains(target)) {
        menu.open = false;
    }
}

document.addEventListener('keydown', event => {
    const menu = openMenu();
    if (event.key === 'Escape' && menu && !event.defaultPrevented) {
        menu.open = false;
        menu.querySelector('summary').focus(); // it was perhaps on a link that cannot be seen any more
    }
});
document.addEventListener('pointerup', event => closeUnlessIn(event.target)); // not "click": iPhones only send that for links and buttons
document.addEventListener('focusin', event => closeUnlessIn(event.target));
