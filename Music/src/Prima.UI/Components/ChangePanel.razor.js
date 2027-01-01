// The practice settings' size, which the stylesheet can't say alone. The panel is as tall as its longest section and never
// taller than the music it opens over; once it would come within a sliver of the music's height it takes all of it (data-fill),
// so no strip of the page is left showing over its top. That height is settled as it opens, and again when the room for it
// changes (the tablet turned), and held in between: a section that grows under a tap (a goal's rows) scrolls, so nothing above
// the tap moves from under the finger. And the fade over Done shows only while there's more below (data-more on the side
// that scrolls).
const watched = new WeakMap();

// Under this much of the music left showing over the panel, the panel takes it all.
const sliver = 40;

export function fit(panel) {
    stop(panel);
    const pane = panel.querySelector(":scope > .panel-pane");
    const stack = pane?.querySelector(":scope > .panel-stack");
    if (!pane || !stack) return;

    // The music it opens over, where the stylesheet holds it to the music (a browser that can't is held by a height of the
    // stylesheet's own).
    const stage = CSS.supports("top", "anchor(--piece-stage top)") ? panel.closest(".piece-fit")?.querySelector(".piece-stage") ?? null : null;
    const more = () => pane.toggleAttribute("data-more", pane.scrollTop + pane.clientHeight < pane.scrollHeight - 1);
    const settle = () => {
        // What it asks for, whatever room it has now: the taller of its list and its longest section with Done under it.
        const list = panel.querySelector(":scope > .panel-list");
        const end = pane.querySelector(":scope > .change-panel-end");
        const style = getComputedStyle(panel);
        const edges = parseFloat(style.paddingTop) + parseFloat(style.paddingBottom);
        const paneEdges = parseFloat(getComputedStyle(pane).paddingTop) + parseFloat(getComputedStyle(pane).paddingBottom);
        const wanted = Math.ceil(edges + Math.max(list?.scrollHeight ?? 0, paneEdges + stack.offsetHeight + (end?.offsetHeight ?? 0)));
        const fill = stage !== null && wanted > stage.getBoundingClientRect().height - sliver;
        panel.toggleAttribute("data-fill", fill);
        panel.style.height = fill ? "" : `${wanted}px`;
        more();
    };
    // The room: the music's, or what the panel is placed by (its width is theirs, and its rows wrap by it). Neither's size
    // follows the panel's, so settling asks for nothing more.
    const around = stage ?? panel.offsetParent;
    const room = new ResizeObserver(settle);
    if (around) room.observe(around);
    const sizes = new ResizeObserver(more);
    sizes.observe(pane);
    sizes.observe(stack);
    pane.addEventListener("scroll", more, { passive: true });
    watched.set(panel, { room, sizes, pane, more });
    settle();
}

export function stop(panel) {
    const watching = watched.get(panel);
    if (!watching) return;

    watching.room.disconnect();
    watching.sizes.disconnect();
    watching.pane.removeEventListener("scroll", watching.more);
    watched.delete(panel);
    panel.style.height = "";
    panel.removeAttribute("data-fill");
}
