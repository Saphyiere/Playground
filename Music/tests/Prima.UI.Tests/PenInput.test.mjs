import assert from "node:assert/strict";
import test from "node:test";
import vm from "node:vm";
import { script } from "./script.mjs";

// What a pointer coming down on a piece's music does (wwwroot/pen-input.js): nothing writes out of pen mode; in it the stylus
// writes, and with stylus mode on a finger scrolls, unless it's the hand holding the stylus.
const source = script(new URL("../../src/Prima.UI/wwwroot/pen-input.js", import.meta.url)).replace(/^export /gm, "");
const input = vm.runInNewContext(`${source}\n;({ comingDown, handFor })`);

// Pen mode with stylus mode on, the stylus last near the music long ago, nothing else going on; `at` is now, in ms.
const quiet = { penMode: true, stylus: true, penDown: false, penAt: -Infinity, at: 10_000, scrolling: false, fingers: 0 };

test("out of pen mode nothing writes: the stylus, a finger and a mouse are all the music's", () => {
    for (const stylus of [true, false])
        for (const type of ["pen", "touch", "mouse"])
            assert.equal(input.comingDown(type, { ...quiet, penMode: false, stylus }), "music", `${type}, stylus mode ${stylus}`);
    // The stylus just over the music, out of pen mode, still leaves a finger to the music.
    assert.equal(input.comingDown("touch", { ...quiet, penMode: false, penAt: 9_990 }), "music");
});

test("in pen mode the stylus writes, whatever else is on the music", () => {
    assert.equal(input.comingDown("pen", quiet), "write");
    assert.equal(input.comingDown("pen", { ...quiet, scrolling: true, penAt: 9_999 }), "write");
    assert.equal(input.comingDown("pen", { ...quiet, stylus: false, fingers: 2 }), "write");
    assert.equal(input.comingDown("mouse", quiet), "write");
});

test("with stylus mode on a finger never writes: it scrolls the music", () => {
    assert.equal(input.comingDown("touch", quiet), "scroll");
});

test("with stylus mode on, a finger while the stylus is on the music is the hand holding it, and does nothing", () => {
    assert.equal(input.comingDown("touch", { ...quiet, penDown: true }), "hand");
    // Pressed a long time without moving: still the hand.
    assert.equal(input.comingDown("touch", { ...quiet, penDown: true, penAt: 1_000 }), "hand");
});

test("with stylus mode on, a finger while the stylus is held just over the music, or a moment after it was, is the hand", () => {
    assert.equal(input.comingDown("touch", { ...quiet, penAt: quiet.at - 1 }), "hand");
    assert.equal(input.comingDown("touch", { ...quiet, penAt: quiet.at - input.handFor + 1 }), "hand");
    // Once the stylus has been away a moment, a finger scrolls again.
    assert.equal(input.comingDown("touch", { ...quiet, penAt: quiet.at - input.handFor }), "scroll");
    assert.ok(input.handFor <= 600, "a finger is back to scrolling within a little over half a second");
});

test("with stylus mode on, a finger while another is scrolling does nothing", () => {
    assert.equal(input.comingDown("touch", { ...quiet, scrolling: true }), "hand");
});

test("with stylus mode off a finger writes, and a second scrolls with it", () => {
    const off = { ...quiet, stylus: false };
    assert.equal(input.comingDown("touch", off), "write");
    assert.equal(input.comingDown("touch", { ...off, fingers: 1 }), "both");
    assert.equal(input.comingDown("touch", { ...off, fingers: 2 }), "both");
    // Off, the stylus near or on the music doesn't make a finger the hand: off means a finger writes.
    assert.equal(input.comingDown("touch", { ...off, penAt: quiet.at - 1 }), "write");
});
