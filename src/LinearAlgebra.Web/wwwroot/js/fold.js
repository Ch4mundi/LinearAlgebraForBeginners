// The glossary links to the place where a chapter explains a word, such as "en/arrows#vector". A few of these words are inside
// a closed fold. Not every browser opens it by itself, and none does when Blazor exchanges the page without loading it. This opens the
// fold around the element that the address names, and brings the element into view.

function openTheFoldOfTheTarget() {
    const target = document.getElementById(location.hash.slice(1));
    const fold = target?.closest('details:not([open])');
    if (fold) {
        fold.open = true;
        target.scrollIntoView();
    }
}

openTheFoldOfTheTarget();
addEventListener('hashchange', openTheFoldOfTheTarget);
Blazor.addEventListener('enhancedload', openTheFoldOfTheTarget); // also after "back"
