// The count-in's cells: the first sounds `msUntilFirst` from now and the rest every `beatMs`. Each lights on its beat and stays
// lit, so the row fills like a bar running out to the music. `shift` moves them all, as the click's beats come to be known.
const runs = new WeakMap();

export function start(element, msUntilFirst, beatMs, beats, beatsPerBar) {
    stop(element);
    const cells = Array.from({ length: beats }, (_, i) => {
        const cell = document.createElement("span");
        cell.className = "count-in-beat";
        cell.textContent = String(i % beatsPerBar + 1);
        return cell;
    });
    element.replaceChildren(...cells);
    const run = { first: performance.now() + msUntilFirst, frame: 0 };
    run.draw = now => {
        const beat = Math.floor((now - run.first) / beatMs);
        cells.forEach((cell, i) => {
            cell.classList.toggle("now", i === beat);
            cell.classList.toggle("past", i < beat);
        });
        run.frame = beat < beats ? requestAnimationFrame(run.draw) : 0;
    };
    run.frame = requestAnimationFrame(run.draw);
    runs.set(element, run);
}

// Every beat `ms` later (earlier when it's less than 0), drawn again from the next frame.
export function shift(element, ms) {
    const run = runs.get(element);
    if (!run) return;
    run.first += ms;
    if (!run.frame) run.frame = requestAnimationFrame(run.draw);
}

export function stop(element) {
    const run = runs.get(element);
    if (run) cancelAnimationFrame(run.frame);
    runs.delete(element);
}
