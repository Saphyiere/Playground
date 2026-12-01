// The pen on the music: the owner's writing, rings and highlights drawn over a piece's sheet, and, in pen mode, the stylus (or a
// finger) writing them. What's kept, and where it's drawn again when the music moves, is ink.js's; what a pointer coming down on
// the music does is pen-input.js's; this measures the drawn bars and notes, takes the points, draws, and tells the page what to
// save.
//
// The marks are drawn on a layer of their own over the music, in the sheet's own box, so they scroll with it and never take a tap.
// Out of pen mode nothing here takes a pointer, the stylus's included: the music scrolls and its taps (a bar to start at, a drag
// to loop) work as they always have. In pen mode every pointer on the music is the pen's, and the music doesn't scroll under the
// stylus. With stylus mode on (it comes on once a stylus is seen, and the page keeps it), only the stylus writes: a finger
// scrolls the music, and the hand holding the stylus, resting on the screen, does nothing. With it off, a finger writes as the
// stylus does and two fingers scroll.
import { barBox } from "./bar-box.js";
import { barAt, pin, join, ringRound, pinRing, band, place, outline, marksAt, space, tips } from "./ink.js";
import { comingDown } from "./pen-input.js";

export const inks = { pencil: "#33373f", red: "#d0281c", blue: "#2458d6", green: "#178a4a" };
export const highlights = { yellow: "#ffd84a", green: "#97e07a", pink: "#ff9fcd", blue: "#8fd1ff" };
const NS = "http://www.w3.org/2000/svg";
const pens = new WeakMap();

// The sheet's drawn bars and noteheads, in px from the sheet's own box: for pinning a stroke and putting a mark back.
export function measureSheet(sheet) {
    const box = sheet.getBoundingClientRect();
    const rel = r => ({ left: r.left - box.left, right: r.right - box.left, top: r.top - box.top, bottom: r.bottom - box.top });
    const systems = [...sheet.querySelectorAll(".sheet-music .system")];
    const bars = [...sheet.querySelectorAll(".sheet-music g.measure")].map((m, n) => {
        const b = barBox(m);
        if (!b) return null;
        const staves = [...m.querySelectorAll(":scope > .staff")].map(st => {
            const lines = [...st.querySelectorAll(":scope > path")].slice(0, 5).map(p => p.getBoundingClientRect());
            if (lines.length < 5) return null;
            const r = rel({ left: 0, right: 0, top: Math.min(...lines.map(l => l.top + l.height / 2)), bottom: Math.max(...lines.map(l => l.top + l.height / 2)) });
            return { top: r.top, bottom: r.bottom };
        }).filter(Boolean);
        const r = rel(b);
        return { n, id: m.dataset.id ?? m.id, system: systems.indexOf(m.closest(".system")), left: r.left, right: r.right, staves };
    }).filter(b => b && b.staves.length);
    const heads = new Map();
    for (const note of sheet.querySelectorAll(".sheet-music g.note")) {
        const head = note.querySelector(".notehead");
        if (!head) continue;
        const r = rel(head.getBoundingClientRect());
        if (r.right - r.left <= 0) continue;
        heads.set(note.dataset.id ?? note.id, { id: note.dataset.id ?? note.id, x: (r.left + r.right) / 2, y: (r.top + r.bottom) / 2, sp: Math.max(4, r.bottom - r.top) });
    }
    return { bars, heads };
}

// The pen on this sheet: its saved marks, drawn now, and again whenever the music is drawn anew (a new width, the tablet turned,
// another key: the sheet's parts are put in again) or the sheet changes size. Its names start with pen, as the sheet's module
// has names of its own. options: { fifths, keyNames: { fifths: name }, stylus }; dotnet gets PenSaved(json, or null for no marks
// left), PenHistory(canUndo, canRedo) and PenStylus() (a stylus seen on the music, or held over it, with stylus mode off: it's on
// now).
export function penStart(sheet, saved, options, dotnet) {
    penStop(sheet);
    const layer = document.createElementNS(NS, "svg");
    layer.classList.add("pen-layer");
    layer.setAttribute("aria-hidden", "true");
    sheet.appendChild(layer);
    let marks = [];
    try { marks = (JSON.parse(saved || "{}").marks ?? []).filter(m => m && m.kind); } catch { marks = []; }
    // fingers: those down on the music with stylus mode off (writing, or scrolling together); hands: pointers that do nothing
    // till they're lifted; drag: the finger scrolling the music with stylus mode on; penDown and penAt: the stylus on the music,
    // and when it was last on it or held over it.
    const pen = { sheet, layer, marks, options: options ?? {}, dotnet, tool: null, brush: "pencil", tip: "fine", color: "yellow",
        stylus: !!options?.stylus, undo: [], redo: [], last: null, stroke: null, fingers: new Map(), hands: new Set(), drag: null,
        fling: 0, penDown: false, penAt: -Infinity, saveTimer: 0, geometry: null };
    pens.set(sheet, pen);
    listen(pen);
    // Drawn again a frame after the music is: its parts put in, or the sheet a new size.
    const soon = () => { if (!pen.redrawing) pen.redrawing = requestAnimationFrame(() => { pen.redrawing = 0; penRedraw(sheet); }); };
    const music = sheet.querySelector(".sheet-music");
    const parts = new MutationObserver(soon);
    if (music) parts.observe(music, { childList: true });
    const size = typeof ResizeObserver === "function" ? new ResizeObserver(soon) : null;
    size?.observe(sheet);
    pen.unobserve = () => { parts.disconnect(); size?.disconnect(); cancelAnimationFrame(pen.redrawing); };
    penRedraw(sheet);
    return marks.length;
}

// Ends the pen on this sheet. Marks changed since the last save are handed back to be saved by the page going (the sheet, as
// it goes, can't take a call any more): as kept, "" for none left, or null for nothing unsaved.
export function penStop(sheet) {
    const pen = pens.get(sheet);
    if (!pen) return null;
    clearTimeout(pen.saveTimer);
    const unsaved = pen.pending ? (pen.marks.length ? JSON.stringify({ v: 1, marks: pen.marks }) : "") : null;
    pen.pending = false;
    pen.unobserve?.();
    pen.unlisten?.();
    letGo(pen);
    pen.layer.remove();
    sheet.classList.remove("pen-on");
    pens.delete(sheet);
    return unsaved;
}

// Pen mode: a tool ("pen", "highlight", "erase") and its choices ({ brush, tip, color, stylus }), or null to leave it.
export function penUse(sheet, tool, choices = {}) {
    const pen = pens.get(sheet);
    if (!pen) return;
    pen.tool = tool || null;
    Object.assign(pen, Object.fromEntries(Object.entries(choices ?? {}).filter(([, v]) => v != null)));
    sheet.classList.toggle("pen-on", !!pen.tool);
    sheet.dataset.penTool = pen.tool ?? "";
    // Out of pen mode, whatever was going on on the music is let go: a stroke begun is dropped.
    if (!pen.tool) letGo(pen);
}

// Every pointer on the music let go: a stroke being drawn dropped, a scroll stopped where it is.
function letGo(pen) {
    drop(pen);
    stopFling(pen);
    pen.drag = null;
    pen.fingers.clear();
    pen.hands.clear();
    pen.penDown = false;
}

// The stroke being drawn, dropped: nothing's kept of it.
function drop(pen) {
    pen.stroke = null;
    pen.layer.querySelector(".pen-live")?.remove();
}

// The key the music is drawn in now, for writing done in another to say which it was.
export function penKey(sheet, fifths) {
    const pen = pens.get(sheet);
    if (!pen) return;
    pen.options.fifths = fifths;
    penRedraw(sheet);
}

export function penUndo(sheet) { step(pens.get(sheet), "undo", "redo"); }
export function penRedo(sheet) { step(pens.get(sheet), "redo", "undo"); }

function step(pen, from, to) {
    if (!pen || !pen[from].length) return;
    pen[to].push(JSON.stringify(pen.marks));
    pen.marks = JSON.parse(pen[from].pop());
    pen.last = null;
    changed(pen);
}

// Before every change: what to go back to.
function remember(pen) {
    pen.undo.push(JSON.stringify(pen.marks));
    if (pen.undo.length > 200) pen.undo.shift();
    pen.redo = [];
}

function changed(pen) {
    penRedraw(pen.sheet);
    pen.dotnet?.invokeMethodAsync("PenHistory", pen.undo.length > 0, pen.redo.length > 0).catch(() => { });
    pen.pending = true;
    clearTimeout(pen.saveTimer);
    pen.saveTimer = setTimeout(() => flush(pen), 400);
}

function flush(pen) {
    pen.pending = false;
    pen.dotnet?.invokeMethodAsync("PenSaved", pen.marks.length ? JSON.stringify({ v: 1, marks: pen.marks }) : null).catch(() => { });
}

// Every mark drawn where its bar (or note) is now. Called once the music is drawn, and again whenever it's drawn anew.
export function penRedraw(sheet) {
    const pen = pens.get(sheet);
    if (!pen) return;
    const box = sheet.getBoundingClientRect();
    pen.layer.setAttribute("viewBox", `0 0 ${Math.max(1, box.width)} ${Math.max(1, box.height)}`);
    pen.geometry = measureSheet(sheet);
    const { bars, heads } = pen.geometry;
    const parts = [];
    for (const mark of pen.marks.filter(m => m.kind === "band")) {
        const at = place(mark, bars, heads);
        if (!at) continue;
        for (const b of at.boxes) parts.push(`<rect class="pen-band" data-id="${mark.id}" x="${b.left.toFixed(1)}" y="${b.top.toFixed(1)}" width="${(b.right - b.left).toFixed(1)}" height="${(b.bottom - b.top).toFixed(1)}" rx="${(b.sp * 0.5).toFixed(1)}" fill="${highlights[mark.color] ?? highlights.yellow}"/>`);
    }
    for (const mark of pen.marks.filter(m => m.kind !== "band")) {
        const at = place(mark, bars, heads);
        if (!at) continue;
        const width = (tips[mark.tip] ?? tips.fine) * at.sp;
        for (const st of at.strokes) parts.push(`<path class="pen-ink" data-id="${mark.id}" fill="${inks[mark.brush] ?? inks.pencil}" d="${outline(st, width)}"/>`);
    }
    pen.layer.innerHTML = parts.join("");
    // Writing done in another key: a word on which, by its first stroke.
    const fifths = pen.options.fifths;
    for (const mark of pen.marks) {
        if (mark.kind !== "ink" || mark.part > 0 || mark.fifths == null || fifths == null || mark.fifths === fifths) continue;
        const at = place(mark, bars, heads);
        const name = pen.options.keyNames?.[mark.fifths];
        if (!at || !name) continue;
        const xs = at.strokes.flat().map(p => p[0]), ys = at.strokes.flat().map(p => p[1]);
        // Over writing done above its staff, under writing done below it or on it: off the staff's lines either way.
        const staff = bars.find(b => b.n === mark.bar)?.staves[(mark.staff ?? 1) - 1];
        const above = staff && (Math.min(...ys) + Math.max(...ys)) / 2 < staff.top;
        const t = document.createElementNS(NS, "text");
        t.setAttribute("class", "pen-written");
        t.setAttribute("x", Math.min(...xs).toFixed(1));
        t.setAttribute("y", (above ? Math.min(...ys) - at.sp * 0.6 : Math.max(...ys) + at.sp * 1.6).toFixed(1));
        t.setAttribute("font-size", (at.sp * 1.15).toFixed(1));
        t.textContent = `written in ${name}`;
        pen.layer.appendChild(t);
    }
    if (pen.stroke) live(pen);
}

// The stroke being drawn, as it goes.
function live(pen) {
    let path = pen.layer.querySelector(".pen-live");
    if (!path) {
        path = document.createElementNS(NS, "path");
        path.setAttribute("class", `pen-live ${pen.tool === "highlight" ? "pen-band" : "pen-ink"}`);
        pen.layer.appendChild(path);
    }
    const pts = pen.stroke.points;
    const sp = pen.stroke.sp;
    if (pen.tool === "highlight") {
        path.setAttribute("fill", "none");
        path.setAttribute("stroke", highlights[pen.color] ?? highlights.yellow);
        path.setAttribute("stroke-width", (sp * 5).toFixed(1));
        path.setAttribute("stroke-linecap", "round");
        path.setAttribute("d", "M" + pts.map(([x, y]) => `${x.toFixed(1)},${y.toFixed(1)}`).join("L"));
    } else {
        path.setAttribute("fill", pen.tool === "erase" ? "rgba(0,0,0,.18)" : inks[pen.brush] ?? inks.pencil);
        path.setAttribute("d", outline(pts, (pen.tool === "erase" ? 1.2 : tips[pen.tip] ?? tips.fine) * sp));
    }
}

function listen(pen) {
    const { sheet } = pen;
    const at = e => { const r = sheet.getBoundingClientRect(); return [e.clientX - r.left, e.clientY - r.top, e.pointerType === "pen" ? (e.pressure || 0.5) : 0.5]; };
    const swallow = e => { e.preventDefault(); e.stopPropagation(); };

    // The stylus on the music or held over it, in pen mode or out of it. In pen mode the music stops for it where it is: a finger
    // scrolling it then is the hand holding the stylus, come down before the stylus came near. Seen with stylus mode off,
    // there's a stylus: the mode comes on (the page keeps it, for every piece), and a finger's writing begun before it came was
    // the hand too.
    const stylus = e => {
        if (e.pointerType !== "pen") return;
        pen.penAt = performance.now();
        if (pen.tool) {
            stopFling(pen);
            if (pen.drag) { pen.hands.add(pen.drag.id); pen.drag = null; }
        }
        if (pen.stylus) return;
        pen.stylus = true;
        if (pen.stroke?.type === "touch") { pen.hands.add(pen.stroke.id); drop(pen); }
        for (const id of pen.fingers.keys()) pen.hands.add(id);
        pen.fingers.clear();
        pen.dotnet?.invokeMethodAsync("PenStylus").catch(() => { });
    };

    const down = e => {
        stylus(e);
        if (!pen.tool) return;
        // In pen mode the music's own taps (a bar to start at, a drag to loop) are put away: every pointer on it is the pen's,
        // and stays the sheet's till it's lifted, wherever it goes.
        swallow(e);
        if (e.pointerType === "mouse" && e.button > 0) return;
        try { sheet.setPointerCapture(e.pointerId); } catch { }
        stopFling(pen);
        if (e.pointerType === "pen") pen.penDown = true;
        const what = comingDown(e.pointerType, { penMode: true, stylus: pen.stylus, penDown: pen.penDown, penAt: pen.penAt,
            at: performance.now(), scrolling: !!pen.drag, fingers: pen.fingers.size });
        if (what === "hand") { pen.hands.add(e.pointerId); return; }
        if (what === "scroll") { dragStart(pen, e); return; }
        if (what === "both") {
            // A second finger with stylus mode off: the fingers scroll together, and the first's stroke wasn't writing.
            pen.fingers.set(e.pointerId, [e.clientX, e.clientY]);
            if (pen.stroke?.type === "touch") drop(pen);
            return;
        }
        // Writing. The stylus coming down while a finger writes takes over from it (the finger was the hand); anything else
        // coming down while something writes does nothing.
        if (pen.stroke) {
            if (pen.stroke.type !== "touch" || e.pointerType === "touch") { pen.hands.add(e.pointerId); return; }
            pen.hands.add(pen.stroke.id);
            drop(pen);
        }
        if (e.pointerType === "touch") pen.fingers.set(e.pointerId, [e.clientX, e.clientY]);
        const g = pen.geometry ?? measureSheet(sheet);
        const [x, y] = at(e);
        const bar = barAt(g.bars, x, y);
        pen.stroke = { id: e.pointerId, type: e.pointerType, points: [at(e)], sp: bar ? space(bar.staves[0]) : 10, started: performance.now() };
        if (pen.tool === "erase") erase(pen, x, y);
        live(pen);
    };
    const move = e => {
        stylus(e);
        if (!pen.tool) return;
        if (pen.hands.has(e.pointerId)) { swallow(e); return; }
        if (pen.drag?.id === e.pointerId) { swallow(e); dragMove(pen, e); return; }
        if (e.pointerType === "touch" && pen.fingers.size > 1 && pen.fingers.has(e.pointerId)) {
            const [px, py] = pen.fingers.get(e.pointerId);
            const s = scroller(sheet);
            s.scrollTop -= (e.clientY - py) / pen.fingers.size;
            s.scrollLeft -= (e.clientX - px) / pen.fingers.size;
            pen.fingers.set(e.pointerId, [e.clientX, e.clientY]);
            swallow(e);
            return;
        }
        if (!pen.stroke || pen.stroke.id !== e.pointerId) return;
        swallow(e);
        const list = e.getCoalescedEvents?.() ?? [];
        for (const ev of list.length ? list : [e]) pen.stroke.points.push(at(ev));
        if (pen.tool === "erase") { const [x, y] = at(e); erase(pen, x, y); }
        if (!pen.frame) pen.frame = requestAnimationFrame(() => { pen.frame = 0; if (pen.stroke) live(pen); });
    };
    const up = e => {
        if (e.pointerType === "pen") { pen.penDown = false; pen.penAt = performance.now(); }
        pen.fingers.delete(e.pointerId);
        if (pen.hands.delete(e.pointerId)) { if (pen.tool) swallow(e); return; }
        if (pen.drag?.id === e.pointerId) { swallow(e); dragEnd(pen, e); return; }
        if (!pen.stroke || pen.stroke.id !== e.pointerId) return;
        swallow(e);
        const stroke = pen.stroke;
        drop(pen);
        if (pen.tool !== "erase") finish(pen, stroke);
        else if (pen.erased) { pen.erased = false; changed(pen); }
    };
    // The system taking the pointer back (a palm it knows for one, or the stylus coming down over a touch): whatever it was
    // doing stops, and a stroke so far is dropped.
    const cancel = e => {
        if (e.pointerType === "pen") { pen.penDown = false; pen.penAt = performance.now(); }
        pen.fingers.delete(e.pointerId);
        pen.hands.delete(e.pointerId);
        if (pen.drag?.id === e.pointerId) pen.drag = null;
        if (pen.stroke?.id === e.pointerId) drop(pen);
    };
    // In pen mode a tap on the music is nothing, and a hand left resting on it opens no menu.
    const click = e => { if (pen.tool) swallow(e); };
    const menu = e => { if (pen.tool) e.preventDefault(); };

    sheet.addEventListener("pointerdown", down, true);
    sheet.addEventListener("pointermove", move, true);
    sheet.addEventListener("pointerup", up, true);
    sheet.addEventListener("pointercancel", cancel, true);
    sheet.addEventListener("click", click, true);
    sheet.addEventListener("contextmenu", menu, true);
    pen.unlisten = () => {
        sheet.removeEventListener("pointerdown", down, true);
        sheet.removeEventListener("pointermove", move, true);
        sheet.removeEventListener("pointerup", up, true);
        sheet.removeEventListener("pointercancel", cancel, true);
        sheet.removeEventListener("click", click, true);
        sheet.removeEventListener("contextmenu", menu, true);
    };
}

const scroller = sheet => sheet.closest(".piece-frame-scroll") ?? sheet.parentElement;

// A finger scrolling the music with stylus mode on, as a finger scrolls it out of pen mode: it follows the finger once the finger
// has moved a little (a hand settling on the screen doesn't move it), and goes on a little, slowing, when it's let go moving.
const slop = 8;

function dragStart(pen, e) {
    pen.drag = { id: e.pointerId, from: [e.clientX, e.clientY], x: e.clientX, y: e.clientY, t: e.timeStamp, vx: 0, vy: 0, moving: false };
}

function dragMove(pen, e) {
    const d = pen.drag;
    if (!d.moving) {
        if (Math.hypot(e.clientX - d.from[0], e.clientY - d.from[1]) < slop) return;
        Object.assign(d, { moving: true, x: e.clientX, y: e.clientY, t: e.timeStamp });
        return;
    }
    const dx = e.clientX - d.x, dy = e.clientY - d.y, dt = Math.max(1, e.timeStamp - d.t);
    const s = scroller(pen.sheet);
    s.scrollLeft -= dx;
    s.scrollTop -= dy;
    Object.assign(d, { vx: 0.8 * dx / dt + 0.2 * d.vx, vy: 0.8 * dy / dt + 0.2 * d.vy, x: e.clientX, y: e.clientY, t: e.timeStamp });
}

function dragEnd(pen, e) {
    const d = pen.drag;
    pen.drag = null;
    // Held still before it was let go, it stays where it is.
    if (!d?.moving || e.timeStamp - d.t > 60 || Math.hypot(d.vx, d.vy) < 0.3) return;
    const s = scroller(pen.sheet);
    let { vx, vy } = d, last = performance.now();
    const step = now => {
        const dt = Math.min(40, Math.max(0, now - last));
        last = now;
        s.scrollLeft -= vx * dt;
        s.scrollTop -= vy * dt;
        const slowing = Math.pow(0.997, dt);
        vx *= slowing;
        vy *= slowing;
        pen.fling = Math.hypot(vx, vy) > 0.03 ? requestAnimationFrame(step) : 0;
    };
    pen.fling = requestAnimationFrame(step);
}

function stopFling(pen) {
    if (pen.fling) cancelAnimationFrame(pen.fling);
    pen.fling = 0;
}

// A stroke done: a highlight, a ring round a note, more of the writing just done, or new writing.
function finish(pen, stroke) {
    const { bars, heads } = pen.geometry ?? measureSheet(pen.sheet);
    const points = stroke.points;
    if (points.length === 0 || !bars.length) return;
    const id = `m${Date.now().toString(36)}${Math.random().toString(36).slice(2, 6)}`;
    const fifths = pen.options.fifths ?? null;
    remember(pen);
    if (pen.tool === "highlight") {
        const b = band(points, bars, { id, color: pen.color });
        if (b) pen.marks.push(b); else pen.undo.pop();
        pen.last = null;
        changed(pen);
        return;
    }
    const head = ringRound(points, [...heads.values()]);
    if (head) {
        pen.marks.push(pinRing(points, head, bars, { id, brush: pen.brush, tip: pen.tip }));
        pen.last = null;
        changed(pen);
        return;
    }
    // Writing a moment after the last, starting near it: the same writing.
    const last = pen.last && pen.marks.find(m => m.id === pen.last.id);
    if (last && !last.stretch && performance.now() - pen.last.at < 1500 && near(pen.last.box, points[0], 3 * stroke.sp) && last.brush === pen.brush && last.tip === pen.tip) {
        const joined = join(last, points, bars);
        if (joined) {
            pen.marks[pen.marks.indexOf(last)] = joined;
            pen.last = { id: last.id, at: performance.now(), box: grow(pen.last.box, points) };
            changed(pen);
            return;
        }
    }
    const pinned = pin(points, bars, { id, brush: pen.brush, tip: pen.tip, fifths });
    if (!pinned.length) { pen.undo.pop(); return; }
    pen.marks.push(...pinned);
    pen.last = pinned.length === 1 && !pinned[0].stretch ? { id, at: performance.now(), box: grow(null, points) } : null;
    changed(pen);
}

function grow(box, points) {
    const xs = points.map(p => p[0]), ys = points.map(p => p[1]);
    const b = { left: Math.min(...xs), right: Math.max(...xs), top: Math.min(...ys), bottom: Math.max(...ys) };
    return box ? { left: Math.min(box.left, b.left), right: Math.max(box.right, b.right), top: Math.min(box.top, b.top), bottom: Math.max(box.bottom, b.bottom) } : b;
}

const near = (box, [x, y], reach) => box && x >= box.left - reach && x <= box.right + reach && y >= box.top - reach && y <= box.bottom + reach;

// The eraser: the marks it passes over go, all of a line's parts with it.
function erase(pen, x, y) {
    const { bars, heads } = pen.geometry ?? measureSheet(pen.sheet);
    const ids = marksAt(pen.marks, bars, heads, x, y, (pen.stroke?.sp ?? 10) * 0.9);
    if (!ids.length) return;
    if (!pen.erased) remember(pen);
    pen.erased = true;
    pen.marks = pen.marks.filter(m => !ids.includes(m.id));
    penRedraw(pen.sheet);
}
