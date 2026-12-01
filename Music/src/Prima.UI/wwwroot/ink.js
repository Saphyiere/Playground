// The owner's marks on the music, pinned to the music rather than to the screen: what the pen writes, a ring round a note, and a
// highlight over a stretch of bars. Each is kept by the bar (and the staff, and the note) it belongs to, in the staff's own units,
// so it's put back in its place when the music is drawn again: across or upright, wider or narrower, in another key.
//
// Nothing here touches the page: the sheet's pen layer (pen.js) measures the bars and notes, hands them in, and draws what comes
// back. A bar is { n, system, left, right, staves: [{ top, bottom }] } in the page's px: n its place among the drawn bars (the
// MEI's measures in order), system the line it's on, left and right its bar lines, and each staff's top and bottom line. A staff
// space is a fifth of a staff's height between its top and bottom lines (a quarter: four spaces between five lines).
//
// The kinds of mark, as they're saved:
// - Writing: { kind: "ink", id, bar, staff, u, brush, tip, fifths, strokes: [[[dx, dy, p], ...], ...] }. Pinned at a point u of
//   the way across its bar (0 its left bar line, 1 its right), each point dx staff spaces right of that point and dy below the
//   staff's top line, p the pen's pressure. Its shape is kept whatever the bar's width: handwriting is never squashed.
// - A line along the music, drawn across bar lines: the same, with stretch: true, a part a bar, each point's first number how far
//   across its bar it is (0 to 1). The parts share the line's id, so it goes with its bars and breaks where they break, as a slur
//   does at a line's end.
// - A ring round a note: { kind: "ring", id, note, bar, staff, u, brush, tip, strokes }, its points from the notehead's middle, so
//   it goes with the note to another line or another pitch. Its bar and u say where it was, for a note no longer there.
// - A highlight: { kind: "band", id, staff, from: { bar, u }, to: { bar, u }, color }, over one staff from a point in a bar to a
//   point in a bar.
// fifths is the key the writing was done in (sharps up, flats down; null as written), so writing done in one key can say so in
// another: "this is D" is wrong in G minor.

export const tips = { fine: 0.24, bold: 0.5 };

// A staff's space between lines.
export const space = staff => (staff.bottom - staff.top) / 4;

// The bar a point is over: on the line nearest it up and down, then the bar nearest it across. A point between two lines goes
// with the nearer.
export function barAt(bars, x, y) {
    let best = null, bestUp = Infinity, bestAcross = Infinity;
    for (const bar of bars) {
        if (!bar.staves.length) continue;
        const top = bar.staves[0].top, bottom = bar.staves.at(-1).bottom;
        const up = y < top ? top - y : y > bottom ? y - bottom : 0;
        const across = x < bar.left ? bar.left - x : x > bar.right ? x - bar.right : 0;
        if (up < bestUp - 0.5 || (Math.abs(up - bestUp) <= 0.5 && across < bestAcross)) { best = bar; bestUp = up; bestAcross = across; }
    }
    return best;
}

// The staff of a bar a point is nearest, numbered from 1 at the top.
export function staffAt(bar, y) {
    let best = 1, bestUp = Infinity;
    bar.staves.forEach((s, i) => {
        const up = y < s.top ? s.top - y : y > s.bottom ? y - s.bottom : 0;
        if (up < bestUp) { best = i + 1; bestUp = up; }
    });
    return best;
}

const round = v => Math.round(v * 1000) / 1000;
const staffOf = (bar, staff) => bar.staves[Math.min(staff, bar.staves.length) - 1];

// A stroke's points thinned to what draws the same: Ramer–Douglas–Peucker, with the pressure as a third direction so a press
// that changes along a straight line keeps its points. In staff spaces; tolerance in staff spaces too.
export function simplify(points, tolerance = 0.06, pressureWeight = 2) {
    if (points.length < 3) return points.slice();
    const keep = new Array(points.length).fill(false);
    keep[0] = keep[points.length - 1] = true;
    const stack = [[0, points.length - 1]];
    while (stack.length) {
        const [a, b] = stack.pop();
        let far = -1, farthest = tolerance;
        for (let i = a + 1; i < b; i++) {
            const d = distance3(points[i], points[a], points[b], pressureWeight);
            if (d > farthest) { far = i; farthest = d; }
        }
        if (far >= 0) { keep[far] = true; stack.push([a, far], [far, b]); }
    }
    return points.filter((_, i) => keep[i]);
}

function distance3(p, a, b, w) {
    const [px, py, pp] = [p[0], p[1], (p[2] ?? 0) * w], [ax, ay, ap] = [a[0], a[1], (a[2] ?? 0) * w], [bx, by, bp] = [b[0], b[1], (b[2] ?? 0) * w];
    const [dx, dy, dp] = [bx - ax, by - ay, bp - ap];
    const len2 = dx * dx + dy * dy + dp * dp;
    const t = len2 ? Math.max(0, Math.min(1, ((px - ax) * dx + (py - ay) * dy + (pp - ap) * dp) / len2)) : 0;
    return Math.hypot(px - (ax + t * dx), py - (ay + t * dy), pp - (ap + t * dp));
}

// Where a stroke drawn in the page's px is pinned. One bar's worth (with a little over its bar lines) is writing, kept in shape
// from where it starts; one that runs on across bar lines is a line along the music, a part a bar. Points are [x, y, pressure].
export function pin(points, bars, { id, brush = "pencil", tip = "fine", fifths = null } = {}) {
    const [x0, y0] = points[0];
    const bar = barAt(bars, x0, y0);
    if (!bar) return [];
    const staff = staffAt(bar, y0);
    const s = staffOf(bar, staff), sp = space(s);
    const slack = 1.5 * sp;
    const inOneBar = points.every(([x]) => x >= bar.left - slack && x <= bar.right + slack);
    if (inOneBar) {
        const u = (x0 - bar.left) / (bar.right - bar.left);
        return [{ kind: "ink", id, bar: bar.n, staff, u: round(u), brush, tip, fifths, strokes: [offsets(points, x0, s.top, sp)] }];
    }
    return along(points, bars, bar, staff, { id, brush, tip, fifths });
}

// A stroke's points from a point in staff spaces, thinned.
function offsets(points, x0, top, sp) {
    return simplify(points.map(([x, y, p]) => [(x - x0) / sp, (y - top) / sp, p ?? 0.5])).map(([dx, dy, p]) => [round(dx), round(dy), round(p)]);
}

// A line across bar lines, cut at each bar line it crosses (the crossing in both parts, so they meet), each part's points as how
// far across its bar they are. Only its line's bars: a line drawn past the end of a line of music keeps to that line's last bar.
function along(points, bars, first, staff, mark) {
    const line = bars.filter(b => b.system === first.system).sort((a, b) => a.left - b.left);
    const which = x => line.reduce((best, b) => (x >= b.left ? b : best), line[0]);
    const parts = [];
    let part = null;
    const add = (bar, x, y, p) => {
        if (!part || part.bar !== bar) { part = { bar, points: [] }; parts.push(part); }
        part.points.push([x, y, p]);
    };
    let prev = null;
    for (const [x, y, p = 0.5] of points) {
        const bar = which(x);
        if (prev && prev.bar !== bar) {
            // The bar lines crossed between two points, each crossing put in the parts on both sides of it.
            const step = bar.left > prev.bar.left ? 1 : -1;
            let at = line.indexOf(prev.bar);
            while (line[at] !== bar) {
                const edge = step > 0 ? line[at].right : line[at].left;
                const t = (edge - prev.x) / ((x - prev.x) || 1);
                const cy = prev.y + (y - prev.y) * t, cp = prev.p + (p - prev.p) * t;
                add(line[at], edge, cy, cp);
                at += step;
                add(line[at], step > 0 ? line[at].left : line[at].right, cy, cp);
            }
        }
        add(bar, x, y, p);
        prev = { bar, x, y, p };
    }
    return parts.filter(q => q.points.length > 1).map((q, i) => {
        const s = staffOf(q.bar, staff), sp = space(s), w = q.bar.right - q.bar.left;
        const pts = simplify(q.points.map(([x, y, p]) => [(x - q.bar.left) / w * 10, (y - s.top) / sp, p]))
            .map(([u10, dy, p]) => [round(u10 / 10), round(dy), round(p)]);
        return { kind: "ink", id: mark.id, part: i, stretch: true, bar: q.bar.n, staff, brush: mark.brush, tip: mark.tip, fifths: mark.fifths, strokes: [pts] };
    });
}

// A stroke added to writing a moment before, near it: pinned where the writing is, so a word stays a word.
export function join(mark, points, bars) {
    const bar = bars.find(b => b.n === mark.bar);
    if (!bar || mark.stretch) return null;
    const s = staffOf(bar, mark.staff), sp = space(s);
    const x0 = bar.left + mark.u * (bar.right - bar.left);
    return { ...mark, strokes: [...mark.strokes, offsets(points, x0, s.top, sp)] };
}

// A ring drawn round one note: a stroke that comes back near where it started, round the middle of exactly one notehead, and no
// bigger than a few staff spaces. heads: [{ id, x, y, sp }]. Its points are kept from the notehead's middle.
export function ringRound(points, heads) {
    if (points.length < 8) return null;
    const xs = points.map(p => p[0]), ys = points.map(p => p[1]);
    const box = { left: Math.min(...xs), right: Math.max(...xs), top: Math.min(...ys), bottom: Math.max(...ys) };
    const inside = heads.filter(h => h.x > box.left && h.x < box.right && h.y > box.top && h.y < box.bottom && enclosed(points, h.x, h.y));
    if (inside.length !== 1) return null;
    const head = inside[0];
    const [sx, sy] = points[0], [ex, ey] = points.at(-1);
    const closed = Math.hypot(ex - sx, ey - sy) < 2.5 * head.sp;
    const small = box.right - box.left < 7 * head.sp && box.bottom - box.top < 7 * head.sp;
    return closed && small ? head : null;
}

// Whether a point is inside a stroke taken as a closed shape (its ends joined): the even-odd rule.
function enclosed(points, x, y) {
    let inside = false;
    for (let i = 0, j = points.length - 1; i < points.length; j = i++) {
        const [xi, yi] = points[i], [xj, yj] = points[j];
        if ((yi > y) !== (yj > y) && x < (xj - xi) * (y - yi) / ((yj - yi) || 1e-9) + xi) inside = !inside;
    }
    return inside;
}

export function pinRing(points, head, bars, { id, brush = "red", tip = "fine" } = {}) {
    const bar = barAt(bars, head.x, head.y);
    const staff = bar ? staffAt(bar, head.y) : 1;
    const u = bar ? (head.x - bar.left) / (bar.right - bar.left) : 0;
    const pts = simplify(points.map(([x, y, p]) => [(x - head.x) / head.sp, (y - head.y) / head.sp, p ?? 0.5])).map(([dx, dy, p]) => [round(dx), round(dy), round(p)]);
    return { kind: "ring", id, note: head.id, bar: bar?.n ?? 0, staff, u: round(u), brush, tip, strokes: [pts] };
}

// A highlight from a stroke along a staff: the staff it's over at its start, from its leftmost point to its rightmost, each end
// on a bar line if it's within a fifth of a bar of one, and kept to the line the stroke is on.
export function band(points, bars, { id, color = "yellow" } = {}) {
    const [x0, y0] = points[0];
    const first = barAt(bars, x0, y0);
    if (!first) return null;
    const ys = points.map(p => p[1]), mid = (Math.min(...ys) + Math.max(...ys)) / 2;
    const staff = staffAt(first, mid);
    const line = bars.filter(b => b.system === first.system).sort((a, b) => a.left - b.left);
    const xs = points.map(p => p[0]);
    const end = x => {
        const bar = line.reduce((best, b) => (x >= b.left ? b : best), line[0]);
        let u = Math.max(0, Math.min(1, (x - bar.left) / (bar.right - bar.left)));
        if (u < 0.2) u = 0; else if (u > 0.8) u = 1;
        return { bar: bar.n, u: round(u) };
    };
    const from = end(Math.min(...xs)), to = end(Math.max(...xs));
    if (from.bar === to.bar && to.u - from.u < 0.05) return null;
    return { kind: "band", id, staff, from, to, color };
}

// Where a saved mark is drawn now, in the page's px: for writing and rings their strokes' points ([x, y, pressure]) and the staff
// space they're drawn at; for a highlight a box a line of music it runs over. Null for a mark whose bar (or note) isn't drawn.
export function place(mark, bars, heads = null) {
    if (mark.kind === "band") {
        const from = bars.find(b => b.n === mark.from.bar), to = bars.find(b => b.n === mark.to.bar);
        if (!from || !to) return null;
        const boxes = [];
        for (const system of [...new Set(bars.filter(b => b.n >= mark.from.bar && b.n <= mark.to.bar).map(b => b.system))]) {
            const line = bars.filter(b => b.system === system && b.n >= mark.from.bar && b.n <= mark.to.bar).sort((a, b) => a.n - b.n);
            const a = line[0], z = line.at(-1);
            const s = staffOf(a, mark.staff), sp = space(s);
            const left = a.n === mark.from.bar ? a.left + mark.from.u * (a.right - a.left) : a.left;
            const right = z.n === mark.to.bar ? z.left + mark.to.u * (z.right - z.left) : z.right;
            boxes.push({ left, right, top: s.top - 1.1 * sp, bottom: s.bottom + 1.1 * sp, sp });
        }
        return { boxes };
    }
    if (mark.kind === "ring" && heads) {
        const head = heads.get?.(mark.note) ?? heads[mark.note];
        if (head) return { sp: head.sp, strokes: mark.strokes.map(st => st.map(([dx, dy, p]) => [head.x + dx * head.sp, head.y + dy * head.sp, p])) };
    }
    const bar = bars.find(b => b.n === mark.bar);
    if (!bar) return null;
    const s = staffOf(bar, mark.staff), sp = space(s), w = bar.right - bar.left;
    if (mark.stretch) return { sp, strokes: mark.strokes.map(st => st.map(([u, dy, p]) => [bar.left + u * w, s.top + dy * sp, p])) };
    if (mark.kind === "ring") {
        // Its note isn't drawn: where it was in its bar, a notehead's middle there taken as the staff's middle line.
        const x = bar.left + mark.u * w, y = (s.top + s.bottom) / 2;
        return { sp, strokes: mark.strokes.map(st => st.map(([dx, dy, p]) => [x + dx * sp, y + dy * sp, p])) };
    }
    const x0 = bar.left + mark.u * w;
    return { sp, strokes: mark.strokes.map(st => st.map(([dx, dy, p]) => [x0 + dx * sp, s.top + dy * sp, p])) };
}

// A stroke's shape to fill: as wide as its tip at full pressure, narrower as the pen presses less; round at both ends. Points in
// px with pressure; width in px. An SVG path.
export function outline(points, width) {
    const pts = steady(points);
    const r = p => width / 2 * (0.45 + 0.55 * Math.max(0, Math.min(1, p ?? 0.5)));
    const f = v => Math.round(v * 10) / 10;
    if (pts.length === 1) {
        const [x, y, p] = pts[0], rr = r(p);
        return `M${f(x - rr)},${f(y)}a${f(rr)},${f(rr)} 0 1,0 ${f(2 * rr)},0a${f(rr)},${f(rr)} 0 1,0 ${f(-2 * rr)},0Z`;
    }
    const left = [], right = [];
    for (let i = 0; i < pts.length; i++) {
        const a = pts[Math.max(0, i - 1)], b = pts[Math.min(pts.length - 1, i + 1)];
        let dx = b[0] - a[0], dy = b[1] - a[1];
        const len = Math.hypot(dx, dy) || 1;
        dx /= len; dy /= len;
        const rr = r(pts[i][2]);
        left.push([pts[i][0] - dy * rr, pts[i][1] + dx * rr]);
        right.push([pts[i][0] + dy * rr, pts[i][1] - dx * rr]);
    }
    const cap = (c, from, toward, rr) => {
        const a0 = Math.atan2(from[1] - c[1], from[0] - c[0]);
        let turn = Math.atan2(toward[1], toward[0]) - a0;
        while (turn > Math.PI) turn -= 2 * Math.PI;
        while (turn <= -Math.PI) turn += 2 * Math.PI;
        const sign = turn >= 0 ? 1 : -1;
        return Array.from({ length: 7 }, (_, k) => {
            const a = a0 + sign * Math.PI * (k + 1) / 8;
            return [c[0] + rr * Math.cos(a), c[1] + rr * Math.sin(a)];
        });
    };
    const n = pts.length - 1;
    const endDir = [pts[n][0] - pts[n - 1][0], pts[n][1] - pts[n - 1][1]];
    const startDir = [pts[0][0] - pts[1][0], pts[0][1] - pts[1][1]];
    const ring = [
        ...left,
        ...cap(pts[n], left[n], endDir, r(pts[n][2])),
        ...right.slice().reverse(),
        ...cap(pts[0], right[0], startDir, r(pts[0][2])),
    ];
    return "M" + ring.map(([x, y]) => `${f(x)},${f(y)}`).join("L") + "Z";
}

// A stroke steadied a little: each point a weighted mean of itself and its neighbours (the ends kept), and points closer than a
// tenth of a px to the last dropped.
function steady(points) {
    const out = [];
    for (const p of points) if (!out.length || Math.hypot(p[0] - out.at(-1)[0], p[1] - out.at(-1)[1]) > 0.1) out.push(p);
    if (out.length < 3) return out;
    return out.map((p, i) => {
        if (i === 0 || i === out.length - 1) return p;
        const a = out[i - 1], b = out[i + 1];
        return [(a[0] + 2 * p[0] + b[0]) / 4, (a[1] + 2 * p[1] + b[1]) / 4, p[2]];
    });
}

// The marks under a point, for the eraser: writing or a ring whose line passes within reach, or a highlight's box it's in.
export function marksAt(marks, bars, heads, x, y, reach) {
    const ids = new Set();
    for (const mark of marks) {
        const at = place(mark, bars, heads);
        if (!at) continue;
        if (mark.kind === "band") {
            if (at.boxes.some(b => x >= b.left && x <= b.right && y >= b.top && y <= b.bottom)) ids.add(mark.id);
            continue;
        }
        if (at.strokes.some(st => near(st, x, y, reach))) ids.add(mark.id);
    }
    return [...ids];
}

function near(stroke, x, y, reach) {
    if (stroke.length === 1) return Math.hypot(stroke[0][0] - x, stroke[0][1] - y) <= reach;
    for (let i = 1; i < stroke.length; i++) {
        const [ax, ay] = stroke[i - 1], [bx, by] = stroke[i];
        const dx = bx - ax, dy = by - ay, len2 = dx * dx + dy * dy;
        const t = len2 ? Math.max(0, Math.min(1, ((x - ax) * dx + (y - ay) * dy) / len2)) : 0;
        if (Math.hypot(x - (ax + t * dx), y - (ay + t * dy)) <= reach) return true;
    }
    return false;
}
