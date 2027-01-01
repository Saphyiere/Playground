import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { createRequire } from "node:module";
import test from "node:test";
import vm from "node:vm";
import { script } from "./script.mjs";

// The engraver's worker (engraver.js) with the real Verovio, and the rule the sheet stacks a scroll's parts by: a piece drawn a
// part at a time has to come out as the one tall page it used to be drawn as, the same bars on every line and every line where
// it was, or opening a piece without the wait would have changed its engraving.
const verovio = createRequire(import.meta.url)("../../src/Prima.UI/wwwroot/verovio/verovio-toolkit-wasm.js");
const worker = readFileSync(new URL("../../src/Prima.UI/wwwroot/engraver.js", import.meta.url), "utf8");
const sheet = script(new URL("../../src/Prima.UI/Components/Sheet.razor.js", import.meta.url));

await new Promise(resolve => {
    if (verovio.module.calledRun) resolve();
    else verovio.module.onRuntimeInitialized = resolve;
});

// The worker as Sheet.razor.js starts it: its script run where a worker's would be, with what it posts kept, and a way to ask
// it a step and have the answer.
function startWorker() {
    const posted = [];
    const context = vm.createContext({ verovio, importScripts() { }, postMessage: message => posted.push(message) });
    vm.runInContext(worker, context);
    // Verovio is ready already here, and doesn't say so by itself a second time: the worker is told, as it would be.
    verovio.module.onRuntimeInitialized();
    let id = 0;
    const ask = (op, ...args) => {
        context.onmessage({ data: { id: ++id, op, args } });
        const answer = posted.find(m => m.id === id);
        if ("error" in answer) throw new Error(answer.error);
        return answer.result;
    };
    return { posted, ask };
}

// A piece for two hands, its bars of different widths and its notes from well under the staves to well over them, so its
// lines hold different numbers of bars and need different room above and below.
function piece(bars) {
    const names = ["c", "e", "g", "b", "d", "f", "a"];
    const notes = (bar, staff, count) => Array.from({ length: count }, (_, i) => {
        const octave = staff === 1 ? 4 + (bar * 7 + i) % 4 : 1 + (bar * 5 + i) % 3;
        return `<note xml:id="n${bar}-${staff}-${i}" pname="${names[(bar + i * 2) % 7]}" oct="${octave}" dur="${count === 4 ? 4 : count === 8 ? 8 : 16}"/>`;
    }).join("");
    const measures = Array.from({ length: bars }, (_, i) => {
        const bar = i + 1;
        const count = [4, 8, 16, 4, 8][bar % 5];
        const right = count === 4 ? notes(bar, 1, 4) : `<beam>${notes(bar, 1, count / 2)}</beam><beam>${notes(bar, 1, count / 2).replaceAll(`n${bar}-1-`, `n${bar}-1b-`)}</beam>`;
        // Its first bar has words: a tempo (bold) and a direction (italic), so its first part carries two styles of the text face.
        const words = bar === 1 ? `<tempo staff="1" tstamp="1">Andante</tempo><dir staff="1" tstamp="1" place="below">dolce</dir>` : "";
        return `<measure n="${bar}" xml:id="m${bar}"><staff n="1"><layer n="1">${right}</layer></staff><staff n="2"><layer n="1">${notes(bar, 2, 4)}</layer></staff>${words}</measure>`;
    }).join("");
    return `<mei xmlns="http://www.music-encoding.org/ns/mei" meiversion="5.0"><meiHead><fileDesc><titleStmt><title>A test piece</title></titleStmt><pubStmt/></fileDesc></meiHead>`
        + `<music><body><mdiv><score><scoreDef meter.count="4" meter.unit="4">`
        + `<staffGrp symbol="brace" bar.thru="true"><staffDef n="1" lines="5" clef.shape="G" clef.line="2"/><staffDef n="2" lines="5" clef.shape="F" clef.line="4"/></staffGrp>`
        + `</scoreDef><section>${measures}</section></score></mdiv></body></music></mei>`;
}

// The paper as the sheet asks for it: the options a scroll's parts are drawn with, and the one tall page it used to be.
const context = vm.createContext({});
vm.runInContext(sheet.replace(/^export /gm, ""), context);
const [partHeight, seam] = [vm.runInContext("partHeight", context), vm.runInContext("seam", context)];
const paper = { font: "Leipzig", scale: 100, pageWidth: 2400, adjustPageHeight: true, breaks: "auto", minLastJustification: 0.8, header: "none", footer: "none", pageMarginLeft: 50, pageMarginRight: 24,
    svgViewBox: true, svgHtml5: true, svgTextEmbedFont: true, lyricSize: 4.5, lyricWordSpace: 1.2 };
const [top, bottom] = [24, 24];
const parts = { ...paper, pageHeight: partHeight, pageMarginTop: 0, pageMarginBottom: 0 };
const tall = { ...paper, pageHeight: 60000, pageMarginTop: top, pageMarginBottom: bottom };

// A page's lines, from its drawing: each one's top and bottom staff lines (in the drawing's own tenths of a unit, from the
// page's top) and how many bars it holds; and the page's height.
function lines(svg) {
    const height = Number(svg.match(/<svg viewBox="0 0 \d+ (\d+)"/)[1]) * 10;
    const down = Number(svg.match(/class="page-margin" transform="translate\(\d+, (\d+)\)"/)[1]);
    const systems = svg.split(/<g [^>]*class="system"[^>]*>/).slice(1).map(system => {
        // A staff's lines run the width of their bar; a ledger line is a few note heads wide.
        const staffLines = [...system.matchAll(/<path d="M(\d+) (\d+) L(\d+) (\d+)" stroke-width="\d+" \/>/g)].filter(m => m[2] === m[4] && m[3] - m[1] > 800).map(m => Number(m[2]) + down);
        return { top: Math.min(...staffLines), bottom: Math.max(...staffLines), bars: (system.match(/ class="measure"/g) ?? []).length };
    });
    return { height, systems };
}

test("the worker lays a piece out, counts its lines, and draws each part with only the styles asked for", () => {
    const { posted, ask } = startWorker();
    assert.equal(JSON.stringify(posted), '[{"ready":true}]');

    const mei = piece(60);
    const laid = ask("load", mei, parts, null);
    assert.ok(laid.pages > 3, `a scroll of 60 bars comes in several parts, not ${laid.pages}`);

    const drawn = Array.from({ length: laid.pages }, (_, i) => ask("page", i + 1, i === 0 ? "rules" : "none"));
    assert.equal(laid.lines, drawn.reduce((sum, svg) => sum + lines(svg).systems.length, 0));
    // The first part brings the drawing's own rules, without the text faces; the others no style sheet at all.
    assert.match(drawn[0], /<style type="text\/css">#\w+ g\.ending/);
    assert.doesNotMatch(drawn[0], /@font-face/);
    for (const svg of drawn.slice(1)) assert.doesNotMatch(svg, /<style/);
    // Asked for all of it, the first part has the text face's styles its words are set in (bold and italic), a style sheet each.
    const faces = [...ask("page", 1, "all").matchAll(/<style[^>]*>\s*@font-face\s*\{\s*font-family:\s*'Tinos';[^}]*?font-weight:\s*(\w+);\s*font-style:\s*(\w+);\s*\}\s*<\/style>/g)].map(m => `${m[1]} ${m[2]}`);
    assert.deepEqual(faces.sort(), ["bold normal", "normal italic"]);
    // The words are set in that face, and asked for by its name first.
    assert.match(drawn[0], /<svg class="definition-scale"[^>]* font-family="Tinos, serif"/);
    // Every part is the same drawing's: the first part's rules, by its id, hold for them all.
    const ids = new Set(drawn.map(svg => svg.match(/<svg [^>]*id="(\w+)"/)[1]));
    assert.equal(ids.size, 1);

    assert.equal(ask("pageOf", "m1"), 1);
    assert.equal(ask("pageOf", "m60"), laid.pages);
    const map = ask("timemap");
    assert.equal(map.filter(entry => entry.measureOn).length, 60);

    // Music it can't read is an answer, not the worker's end.
    assert.throws(() => ask("load", "<not-mei/>", parts, null), /couldn't read the music/);
    // Only some of its bars: one part, its lines not counted.
    assert.equal(JSON.stringify(ask("load", mei, parts, "6-9")), '{"pages":1,"lines":0}');
});

test("the worker draws with Leland once it's given the font's file and metadata, and with Leipzig until then", () => {
    const { ask } = startWorker();
    const clef = () => {
        ask("load", piece(2), { ...parts, font: "Leland" }, null);
        return ask("page", 1, "none").match(/<path id="E050-\w+"[^>]*? d="([^"]+)"/)[1];
    };
    const leipzig = clef();
    const folder = new URL("../../src/Prima.UI/wwwroot/verovio/", import.meta.url);
    ask("font", "Leland", new Uint8Array(readFileSync(new URL("Leland.otf", folder))), readFileSync(new URL("leland_metadata.json", folder), "utf8"));
    const leland = clef();
    assert.notEqual(leland, leipzig, "the G clef's outline is Leland's own");
    // Leipzig is still Leipzig, and another font's name isn't taken for Leland.
    ask("load", piece(2), { ...parts, font: "Leipzig" }, null);
    assert.equal(ask("page", 1, "none").match(/<path id="E050-\w+"[^>]*? d="([^"]+)"/)[1], leipzig);
});

test("the music's words keep their own face: a flat or a natural among them, and words a file names a font for", () => {
    const { ask } = startWorker();
    const [flat, natural] = ["\u266D", "\u266E"];
    // A key's name with its signs, a chord symbol, and a direction as MuseScore writes one, with the font it was typed in.
    const words = `<dir staff="1" tstamp="1" place="above"><rend fontstyle="italic">B${flat} major, then B${natural}</rend></dir><harm staff="1" tstamp="2" place="below">E${flat}7</harm>`
        + `<dir staff="2" tstamp="3" place="below"><rend fontfam="FreeSerif" fontstyle="italic">cresc.</rend></dir>`;
    const mei = piece(2).replace("</measure>", `${words}</measure>`);
    // As Verovio draws it since 6.5.0: the signs Tinos hasn't come in the music font, upright, and the direction in its file's font.
    const own = new verovio.toolkit();
    own.setOptions(parts);
    own.loadData(mei);
    const raw = own.renderToSVG(1);
    assert.equal((raw.match(/<tspan font-family="Leipzig" font-style="normal" font-size="\d+px">[\u266D\u266E]<\/tspan>/g) ?? []).length, 2);
    assert.match(raw, /<tspan [^>]*class="rend" font-family="FreeSerif" font-style="italic">/);

    ask("load", mei, parts, null);
    for (const svg of [ask("page", 1, "none"), vm.runInContext("withOwnWords", context)(raw)]) {
        // Each sign is among the words again: a piece of the text with its size and nothing else, so its face and slant are theirs.
        assert.deepEqual([...svg.matchAll(/<tspan([^>]*)>([\u266D\u266E])<\/tspan>/g)].map(m => [m[1].trim().replace(/\d+/, "n"), m[2]]), [['font-size="npx"', flat], ['font-size="npx"', natural]]);
        // The chord symbol's flat is one of the music font's own signs, and stays in it.
        assert.match(svg, /<tspan font-family="Leipzig" font-size="\d+px">[\uE000-\uF8FF]<\/tspan>/);
        // The direction is in the face of all the words, still slanted: no font is named but the music's.
        assert.match(svg, /<tspan [^>]*class="rend" font-style="italic">\s*<tspan [^>]*class="text">\s*<tspan font-size="\d+px">cresc\.<\/tspan>/);
        assert.deepEqual([...new Set([...svg.matchAll(/ font-family="([^"]+)"/g)].map(m => m[1]))].sort(), ["Leipzig", "Tinos, serif"]);
    }
});

test("a song's syllables can be told from the hyphens Verovio draws between them", () => {
    // A word over the first bar's first two notes, "some-body": since 6.5.0 its hyphen is a text as the syllables are.
    const sung = (id, syllable) => [new RegExp(`<note xml:id="${id}"([^>]*)/>`), `<note xml:id="${id}"$1><verse n="1">${syllable}</verse></note>`];
    const mei = piece(2).replace(...sung("n1-1-0", `<syl con="d" wordpos="i">some</syl>`)).replace(...sung("n1-1-1", `<syl wordpos="t">body</syl>`));
    const own = new verovio.toolkit();
    own.setOptions(parts);
    own.loadData(mei);
    const texts = [...own.renderToSVG(1).matchAll(/<g [^>]*class="syl"[^>]*>([\s\S]*?)<\/g>/g)].flatMap(group => [...group[1].matchAll(/<text[^>]*>[\s\S]*?<\/text>/g)].map(text => text[0]));
    // What crowded() goes by: a syllable's text holds the span of an encoded text (class "text"), the hyphen's holds none.
    assert.deepEqual(texts.map(text => [/class="text"/.test(text), text.replace(/<[^>]+>/g, "").trim()]), [[true, "some"], [false, "-"], [true, "body"]]);
});

test("what's asked before Verovio is ready is answered once it is, in order", () => {
    const posted = [];
    const waiting = { module: { calledRun: false }, toolkit: verovio.toolkit };
    const context = vm.createContext({ verovio: waiting, importScripts() { }, postMessage: message => posted.push(message) });
    vm.runInContext(worker, context);
    context.onmessage({ data: { id: 1, op: "load", args: [piece(8), parts, null] } });
    context.onmessage({ data: { id: 2, op: "pageOf", args: ["m8"] } });
    assert.equal(posted.length, 0);

    waiting.module.onRuntimeInitialized();

    assert.deepEqual(posted.map(m => m.id ?? "ready"), ["ready", 1, 2]);
    assert.equal(posted[2].result, posted[1].result.pages);
});

test("a scroll's parts, stacked as the sheet stacks them, are the one tall page it used to be drawn as", () => {
    const { ask } = startWorker();
    for (const bars of [40, 137]) {
        const mei = piece(bars);
        ask("load", mei, tall, null);
        const before = lines(ask("page", 1, "none")).systems;

        const laid = ask("load", mei, parts, null);
        const now = Array.from({ length: laid.pages }, (_, i) => lines(ask("page", i + 1, "none")));
        assert.equal(now.flatMap(part => part.systems).length, before.length);
        assert.deepEqual(now.flatMap(part => part.systems.map(system => system.bars)), before.map(system => system.bars), "the same bars on every line");

        // Each part goes under the one before with the seam between them, the first under the paper's top margin.
        let [y, line, seams] = [top * 10, 0, 0];
        for (const part of now) {
            for (const system of part.systems) {
                // A page's height is cut to a whole unit, so each seam can be out by under one (ten of these tenths), no more.
                const off = Math.abs(y + system.top - before[line].top);
                assert.ok(off <= seams * 6 + 1, `line ${line + 1} of ${bars} bars is ${off / 10} units from where it was, after ${seams} seams`);
                assert.equal(system.bottom - system.top, before[line].bottom - before[line].top);
                line++;
            }
            y += part.height + seam * 10;
            seams++;
        }
        assert.ok(seams > 2);
    }
});
