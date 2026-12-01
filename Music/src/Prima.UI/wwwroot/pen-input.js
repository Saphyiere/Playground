// What a pointer coming down on the music does, from what's going on there: pure, so its rules can be tried without the tablet
// (Music/tests/Prima.UI.Tests/PenInput.test.mjs). pen.js asks it for every pointer that comes down on a piece's sheet.
//
// - Out of pen mode nothing writes, the stylus included: every pointer is the music's, to scroll it and tap it as ever (the
//   owner, 30 November 2026: "we should only ever write in write/pen mode. never anytime else").
// - In pen mode the stylus writes, with the tool chosen (so does a mouse, on the PC).
// - A finger with stylus mode on never writes: it scrolls the music. Unless it's the hand holding the stylus, resting on the
//   screen: a finger that comes down while the stylus is on the music, or held just over it, or a moment after it was, does
//   nothing at all, and so does one that comes down while another is scrolling. (The owner, 30 November 2026: "if you have a
//   stylus connected … my hand is touching it, which is also causing lines", and "I want to be able to touch things with my
//   finger while I'm writing".)
// - A finger with stylus mode off writes as the stylus does (a rubber-tipped stylus is a finger to the tablet), and a second
//   finger scrolls with the first, what the first had begun dropped.

/** How long after the stylus was last on the music, or held just over it, a finger coming down there is the hand holding it, in ms. */
export const handFor = 500;

/**
 * What a pointer of `type` ("pen", "touch" or "mouse") coming down on the music does: "music" (out of pen mode: it's the
 * music's), "write", "scroll", "both" (a second finger with stylus mode off: the fingers scroll together) or "hand" (nothing).
 * `now` is { penMode, stylus, penDown (the stylus is on the music), penAt (when it was last on the music or held over it, in
 * ms), at (now, in ms), scrolling (a finger is scrolling the music), fingers (how many fingers are down on it) }.
 */
export function comingDown(type, now) {
    if (!now.penMode) return "music";
    if (type !== "touch") return "write";
    if (now.stylus) return now.penDown || now.at - now.penAt < handFor || now.scrolling ? "hand" : "scroll";
    return now.fingers > 0 ? "both" : "write";
}
