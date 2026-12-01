import assert from "node:assert/strict";
import test from "node:test";
import vm from "node:vm";
import { script } from "./script.mjs";

// The owner's marks pinned to the music (wwwroot/ink.js): where a stroke is kept, and where it's drawn again when the music moves.
const source = script(new URL("../../src/Prima.UI/wwwroot/ink.js", import.meta.url)).replace(/^export /gm, "");
const ink = vm.runInNewContext(`${source}\n;({ barAt, staffAt, simplify, pin, join, ringRound, pinRing, band, place, outline, marksAt, space })`);

// A grand staff's bars laid along lines: each bar `width` px wide, its staves 40 px tall (10 px a space), 60 px apart, a line's
// systems 200 px apart.
function layout(perLine, width = 150, gap = 10) {
    const bars = [];
    for (let n = 0; n < 12; n++) {
        const system = Math.floor(n / perLine), at = n % perLine;
        const top = 100 + system * 200, left = 60 + at * width;
        bars.push({ n, system, left, right: left + width, staves: [{ top, bottom: top + 4 * gap }, { top: top + 6 * gap + 40, bottom: top + 10 * gap + 40 }] });
    }
    return bars;
}
const across = layout(6), upright = layout(4, 120);
// Arrays made in the module's own context aren't this one's: compare them as plain values.
const plain = v => JSON.parse(JSON.stringify(v));
const close = (a, b, d = 0.6) => assert.ok(Math.abs(a - b) <= d, `${a} is not near ${b}`);

test("writing in a bar is pinned to that bar and staff, and drawn where it was", () => {
    const stroke = [[230, 150, 0.5], [236, 152, 0.6], [244, 151, 0.7]];
    const [mark] = ink.pin(stroke, across, { id: "w1" });
    assert.equal(mark.kind, "ink");
    assert.equal(mark.bar, 1);
    assert.equal(mark.staff, 1);
    assert.ok(!mark.stretch);
    const at = ink.place(mark, across);
    close(at.strokes[0][0][0], 230);
    close(at.strokes[0][0][1], 150);
    close(at.strokes[0].at(-1)[0], 244);
});

test("writing keeps its shape in a narrower bar, starting the same share of the way across it", () => {
    const stroke = [[230, 150, 0.5], [260, 150, 0.5]];
    const [mark] = ink.pin(stroke, across, { id: "w1" });
    const at = ink.place(mark, upright);
    const bar = upright[1];
    // As far across the narrower bar as it was across the wider one.
    close(at.strokes[0][0][0], bar.left + (230 - 210) / 150 * 120);
    // And as long as it was: 30 px, three staff spaces.
    close(at.strokes[0].at(-1)[0] - at.strokes[0][0][0], 30);
});

test("writing goes with its bar onto another line", () => {
    const stroke = [[700, 140, 0.5], [710, 142, 0.5]];
    const [mark] = ink.pin(stroke, across, { id: "w1" });
    assert.equal(mark.bar, 4);
    const at = ink.place(mark, upright);
    // Upright, bar 4 starts the second line: 200 px lower.
    close(at.strokes[0][0][1], 340);
});

test("a line drawn across bar lines is cut at each, and each part goes with its bar", () => {
    const stroke = [[100, 120, 0.5], [180, 121, 0.5], [260, 122, 0.5], [340, 123, 0.5], [420, 124, 0.5]];
    const parts = ink.pin(stroke, across, { id: "line" });
    assert.deepEqual(plain(parts.map(p => p.bar)), [0, 1, 2]);
    assert.ok(parts.every(p => p.stretch && p.id === "line"));
    // The parts meet at the bar lines: one ends where the next starts.
    const at = parts.map(p => ink.place(p, across).strokes[0]);
    close(at[0].at(-1)[0], at[1][0][0]);
    close(at[1].at(-1)[0], 360);
    // Upright with bar 2 on the next line (four to a line, so not here); three to a line puts bar 2 under bars 0 and 1.
    const three = layout(2);
    const moved = parts.map(p => ink.place(p, three).strokes[0]);
    assert.ok(moved[2][0][1] > moved[1][0][1] + 150, "the third part went down a line with its bar");
});

test("a stroke written a moment after a word, near it, is pinned where the word is", () => {
    const [word] = ink.pin([[230, 150, 0.5], [240, 152, 0.5]], across, { id: "w1" });
    const joined = ink.join(word, [[250, 150, 0.5], [256, 155, 0.5]], across);
    assert.equal(joined.strokes.length, 2);
    assert.equal(joined.bar, word.bar);
    const at = ink.place(joined, upright);
    // Still 20 px after the word's start, whatever the bar's width.
    close(at.strokes[1][0][0] - at.strokes[0][0][0], 20);
});

test("a ring round one note goes with that note to another pitch and line", () => {
    const heads = [{ id: "n1", x: 300, y: 130, sp: 10 }, { id: "n2", x: 340, y: 120, sp: 10 }];
    const circle = Array.from({ length: 24 }, (_, i) => [300 + 14 * Math.cos(i / 22 * 2 * Math.PI), 130 + 10 * Math.sin(i / 22 * 2 * Math.PI), 0.5]);
    const head = ink.ringRound(circle, heads);
    assert.equal(head?.id, "n1");
    const ring = ink.pinRing(circle, head, across, { id: "r1" });
    assert.equal(ring.note, "n1");
    // In another key the note is a step lower, on another line.
    const at = ink.place(ring, across, new Map([["n1", { x: 500, y: 450, sp: 10 }]]));
    const xs = at.strokes[0].map(p => p[0]), ys = at.strokes[0].map(p => p[1]);
    close((Math.min(...xs) + Math.max(...xs)) / 2, 500, 2);
    close((Math.min(...ys) + Math.max(...ys)) / 2, 450, 2);
});

test("a ring round two notes, or an open curve, isn't a ring round a note", () => {
    const heads = [{ id: "n1", x: 300, y: 130, sp: 10 }, { id: "n2", x: 310, y: 128, sp: 10 }];
    const circle = Array.from({ length: 24 }, (_, i) => [305 + 16 * Math.cos(i / 22 * 2 * Math.PI), 130 + 10 * Math.sin(i / 22 * 2 * Math.PI), 0.5]);
    assert.equal(ink.ringRound(circle, heads), null);
    const arc = Array.from({ length: 12 }, (_, i) => [300 + 14 * Math.cos(i / 22 * Math.PI), 130 + 10 * Math.sin(i / 22 * Math.PI), 0.5]);
    assert.equal(ink.ringRound(arc, [heads[0]]), null);
});

test("a highlight's ends go to a bar line within a fifth of a bar, and it breaks at a line's end", () => {
    // From near bar 1's start to most of the way through bar 3, over the lower staff.
    const swipe = [[215, 185, 0.5], [300, 186, 0.5], [450, 184, 0.5], [640, 186, 0.5]];
    const b = ink.band(swipe, across, { id: "h1" });
    assert.deepEqual(plain([b.staff, b.from.bar, b.from.u, b.to.bar, b.to.u]), [2, 1, 0, 3, 1]);
    // Two to a line: bars 1 to 3 are on two lines, so two boxes.
    const at = ink.place(b, layout(2));
    assert.equal(at.boxes.length, 2);
});

test("the eraser finds writing within reach and a highlight under it", () => {
    const [word] = ink.pin([[230, 150, 0.5], [260, 150, 0.5]], across, { id: "w1" });
    const b = ink.band([[215, 185, 0.5], [640, 186, 0.5]], across, { id: "h1" });
    assert.deepEqual(plain(ink.marksAt([word, b], across, null, 245, 153, 6)), ["w1"]);
    assert.deepEqual(plain(ink.marksAt([word, b], across, null, 400, 190, 6)), ["h1"]);
    assert.deepEqual(plain(ink.marksAt([word, b], across, null, 245, 300, 6)), []);
});

test("a stroke is thinned to what draws the same, a change of press kept", () => {
    const line = Array.from({ length: 20 }, (_, i) => [i, 0, 0.5]);
    assert.equal(ink.simplify(line).length, 2);
    const pressed = Array.from({ length: 20 }, (_, i) => [i, 0, i < 10 ? 0.2 : 0.9]);
    assert.ok(ink.simplify(pressed).length > 2);
});

test("a stroke's outline is a closed shape, and a dot is round", () => {
    const path = ink.outline([[0, 0, 0.5], [10, 0, 0.8], [20, 5, 0.6]], 4);
    assert.match(path, /^M[\d.,L-]+Z$/);
    assert.match(ink.outline([[5, 5, 0.5]], 4), /a/);
});
