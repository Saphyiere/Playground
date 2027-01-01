# Practice and Play

The owner's design, 12 November, put together from the four reviews and the mock-ups on the canvas
([Prima: Practice and Play through](https://claude.ai/artifact/BDoxbjCTPokP5ZWP1ZkfAo)), with the owner's answers to its
questions the same day, and built the same week. Every screen there is used, and how much the app says while you practice is
yours to set. Where the owner didn't say, my picks are marked *(pick)*. [concept.md](concept.md) describes it with the rest of
the piece's page.

The current feedback controls and practice history are described in [the app concept](concept.md). The sections below record the original November 12 design.

## The piece's front: Practice or Play

- A notation piece opens on its music, with About this piece under it (what's been done on it), and two big keys on its bar:
  **Practice** and **Play**. Nothing else is on the bar but the piece's level. The music scrolls, and a tap on it does
  nothing there. A PDF whose notes haven't been read opens on its pages, as before.
- Both are taps on the screen. The piano's buttons (the low C♯ and D♯) never press them, nor Finish practice, Keep
  practicing, Back to practicing, In-depth review or Done: starting and finishing are always deliberate. Inside Practice and
  Play the piano's go key still starts a run, and presses Again, since your hands are on the keys by then.

## Practice

- **Practice** starts a practice session on the piece, and the page is the practice screen every screen with music is
  ([concept.md](concept.md#playing-to-a-tempo)): the head (the way back, the title, About, full screen), the music, a run's
  review under it, the play bar near the hands (the practice settings, the hands Left · Right · Both, Timed and Wait for
  notes, the tempo, Loop, Listen, Play), and the foot, with the strip of bars to start from and loop on its left. The practice
  settings have the rest, a section each: the key it's played in, Mistakes, Play along, Metronome, Display (the view and
  lyrics, the cursor and the marks) and Feedback (how much Practice tells you).
  You start each run as before.
- **Two clocks** at the foot's right (none in full screen, which is for the music): **Playing**, the time a run or Listen is going
  or you're playing the piano yourself, the music stopped too (going over a bar on your own counts: a key within the last
  ten seconds *(pick)*); and **Idle**, the rest of the session: looking at the music, working out a fingering, a drink of
  water.
- **Finish practice**, beside them (in full screen, first on the bar), ends the session and shows the look back. Pressed while a run plays, the run stops and
  is kept with the session first.
- **After 15 minutes with nothing played** the session pauses: the page is covered by "Still practicing?" with **Keep
  practicing** and **Finish practice**, both taps; a key played on the piano carries on too *(pick)*. Leaving the piece, or
  the tablet sleeping or Prima put away, pauses it the same way, and coming back shows the cover. The clocks stop while it's
  paused, and Finish practice from the cover ends the session as of the last thing played. A session left paused until
  another day has been finished that way, and the piece opens on its front *(pick)*.
- Today and You count a piece's practice minutes from its sessions' playing time, added as it's counted (every half minute,
  and as the session pauses or finishes), and from Play's runs. A run in Practice doesn't add its own minutes on top.

## How much Practice tells you

In Settings › Practice, and in the practice settings' Feedback on the piece's play bar for a quick change. Three ways, each
a set of the four settings under it, which Settings lets you change one by one (Feedback has the ways and whether a loop
waits):

| | Simple | Standard | Hands-on |
| --- | --- | --- | --- |
| After a run | nothing: it's ready to go again | its summary under the music | its review takes the screen |
| Round a loop, how the last loop went | no: the bar counts the loops only | on the bar | on the bar |
| A loop, after each time round | goes straight on | goes straight on | pauses |
| At a run's end | waits for you | waits for you | waits for you |

- **Simple** is for learning: loops, Timed, Wait for notes, hands, everything but the reviews. Nothing tells you how it went.
  The marks stay on the music after a run if Mark notes as I play is on; with it off, nothing marks the music at all *(pick)*.
- **Standard** is the app as it was.
- **Hands-on** gives each run the in-depth review, for that one run, with **Again** (the run again from the same bar; the
  go key presses it) and **Back to practicing**, which goes back with all of the run's marks on the music.
- **Pause after each loop** is a setting of its own in every way: off, to drill a riff over and over, or on,
  for a breather to look at what happened. Paused, each time round is a run of its own, ended and kept as one (in
  Hands-on, its review takes the screen), and the next starts with the loop's key, the go key or Again; the loop still counts
  on, its number and how the last went on the bar and every time round so far in the summary (in Hands-on, at the review's head), while
  it's the same loop, hand and mode (round 2's reviews).
- **Repeat automatically** is too: off, or on, where a run that comes to its end starts over after its
  count-in, until you stop it. Every way starts on waiting.
- **The marks on the music** (while you play, and afterwards) and **the cursor** stay settings of their own, as before.
- Whatever you choose, every run and every time round is kept, with what went wrong in each bar and the marks it left, so the look
  back and the in-depth review have them all.

## Mistakes: Off, Back a bar, Fix the bar

The owner, 28 November: "if I make a mistake, stop it, count me in again … 90% of the time you're going to want to go one bar
back and redo that … you have to play through that loop 7 times in a row until you get it perfect. And then it continues
playing … if I'm only focusing on a piece of music in a loop, I only want to focus in that loop". A section of the piece's
practice settings, **Mistakes**, kept for each piece; Off until it's changed. Until 31 December 2026 it was When I slip,
with Keep going and Lock in, and Timing too and In a row under them; the owner: "Lock in, no idea what that means … things
need to be pretty concise so that people aren't struggling to figure out what things do". The names now are their picks from
the page 'Prima wording proposals' (Loop the bar, Drill the bar, Repeat the bar, Don't stop, Keep playing and Ignore were
turned down first). The code keeps the first names (`SlipWay.KeepGoing`, `SlipWay.LockIn`); the review's "Fixed" and
the lines said while a spot goes round are in the new words too (the wording pass, 31 December 2026).

- **A mistake** is a note heard wrong or missed as it's played: a wrong key at once, a missed note when its window shuts (four
  tenths of a beat, 0.12 to 0.30 s). An extra key away from any note is only heard in the run's review afterwards, so it
  never stops a run. Timing never stops one either. Timed only: Wait for notes waits at the note anyway.
- **Off** plays on, as a run always has.
- **Back a bar**: the metronome stops at the mistake (a wrong key's run stops 0.15 s later, so the rest of its chord lands), its mark
  stays on the music even with Mark notes as I play off, and the bar keeps its running look; a second later it counts in from
  the bar before the mistake, inside the loop if one is set (a mistake in the loop's first bar counts in from there). Stop in that
  second ends the go at the mistake; taps and ‹ Bar are ignored until it's counting in.
- **One go**: what was played up to each mistake is a part of the go, and the go is kept as one run from where it started: every
  part's notes scored together (a bar played again counts twice), every time round in order round a loop, and on the music
  each note marked the worst it was played, so the mistake still shows after the bar was played right. The review and the look
  back see the mistake where it was. The piece's own start bar and loop don't move.
- **Fix the bar**: stopped as with Back a bar, then the mistake's bar with one either side (never outside your loop or the
  piece) goes round, without a pause between times round, until it's clean so many times in a row: **Times in a row**, 3, 5 or
  7, the same for
  every piece, 7 to start with (the owner's habit; teachers use three to seven, and no study fixes a number: Gebrian 2024 asks
  five at least). A dot each on the bar, lit as they come; a mistake puts them all out, and counts in on the spot's first bar
  again. A line over the bar's end says what it's doing for a few seconds: "Fixing bars 8–10 until 7 clean in a row".
  - Two spoiled times round in a row go one tempo mark slower (76 → 72: "Two mistakes in a row. Slowing to 72 BPM."), for as long as the spot goes round.
  - After ten spoiled in all it moves on, rather than keep you there ("Moving on to bar 11. Come back to bars 8–10 later."): the run goes on from the bar after it at your tempo (past
    the piece's end, the go ends).
  - At the number, "Fixed: 7 clean in a row. Playing on from bar 8.": it counts in from the spot's first bar and plays on at your tempo.
  - The spot is kept as a loop of its own (its bars, every time round in order, those a mistake cut short too, its tempo, and how
    it ended: done, let go or stopped), so the look back sees it; the go round it is one run, as with Back a bar. Stopped round
    a spot, the review shows the spot's Loops, and the go before it is kept as a run stopped at its mistake; stopped in the
    second after the mistake that starts it, before it's gone round at all, there's no spot, only that run.
  - **Your own loop** stays your loop: no bigger than a spot, it is the spot; bigger, its spots are inside it, and after each it
    goes on round itself from the spot's first bar. It's counted too, and at the number clean in a row the run ends, its review
    saying "Fixed: 7 clean in a row at 76 BPM." with **Faster, 80 BPM** (the same loop one tempo mark up, counted afresh) and **Play
    on** (the loop off, from its first bar to the end). Where a loop pauses after each time round, its count carries on from run to
    run while it's the same loop.
  - **Count timing mistakes** (off to start with) has a note off the beat spoil a time round. It never stops a run.
  - A tap on a bar, or ‹ Bar, while a spot goes round leaves it, kept as it was, at your tempo.
- *(pick)* About a second's pause, the length of a breath, before the count-in; the count-in is the usual one.
- Evidence (the research, 28 November): Duke, Simmons & Cash 2009, the share of correct tries predicted the next day's playing,
  and the best pianists fixed errors where they were, slowly, until they stuck; Mishra 2002, going back to the start after
  every error was what the slower memorizers did.

## The quick review: after a run, round a loop, after a session

Rebuilt on 28 November, the third time, from the owner: the review "just doesn't help", "I hit 96% notes. Okay, like, what
do I do?", and the bar map "way overcomplicated, there's so much going on each of those bar pieces". Round one of the
redesign (the page "Prima Quick Review") drew a column a bar with the start of the session shaded behind; the owner couldn't
read it ("there's no legend… what is opaque versus just a flat no bar?"). Round two is what's built, checked by two cold
reads (agents given only the pictures): every chart reads from its marks and its legend alone, and every number the words
say is on the chart under them. Everything below is a pick *(pick)*, its thresholds too, to change once lived with.

- **Two kinds of mistake**, everywhere: **wrong notes** (wrong, missed, or a wrong key put right at once; in Wait for notes a
  chord a key at a time too) and **off the beat** (a right note more than a tenth of a beat early or late, once your lean is
  taken out; Timed only). Wrong notes are the chart's red; off the beat its second colour, so the two differ by more
  than their place. A bar not played is hatched on every chart. Notes let go early,
  touch and pedal stay in Details. Tempos are written with BPM (69 BPM): a cold reader took a bare "69" on a key for a score.
- **After a run** (a piece's, under the music; not a loop): one box. In its left column the figure, **Correct and on time**,
  with the run before's under it ("previous run 92%"; after a stop, the bars it counts); then one sentence and the keys; under
  them two rows sharing the bars' numbers, **Wrong notes** and **Off the beat**, each named with the run's total, a column a
  bar with its count over it, nothing where the bar was clean, the bars the sentence names picked out.

  | What it came to | It's that when | It says | First key |
  | --- | --- | --- | --- |
  | One place | the fewest bars, four at most, holding 85% of the worst four bars' mistakes, with half the run's or more (three at least) | "Bars 21–22 need help: 13 wrong notes. 2 more mistakes elsewhere."; timing alone, "every note right, but 18 off the beat: you rushed" (two thirds of them early) or "you were late" (two thirds late) | Loop bars 21–22 |
  | Mistakes all through | mistakes in more than half the bars played, and no place with half of them | "Mistakes all through: 49 wrong notes and 77 off the beat, in 32 of the 32 bars. Try it slower, at 69 BPM, or a hand at a time." | Again at 69 BPM, two tempo marks down |
  | A stretch | six bars or more holding three quarters of them, grown through the bars either side that went wrong; near half the run, that half | "Bars 17–32, the second half: all the run's mistakes, 49 wrong notes and 52 off the beat. The first half was clean." | Loop bars 17–32 |
  | A stop | stopped on the way | "You stopped at bar 14, after 11 wrong notes and 4 off the beat in bars 12–13. Before that, 1 mistake." | Loop bars 12–14, Again |
  | Clean | nothing wrong | "Clean: every note right and on time. Try 80 BPM next." | Again at 80 BPM |
  | Spread out | anything else | "2 wrong notes, spread out." | none |

  **Again at** sets the tempo, and the go key or Play starts the run. **Details** opens what was the summary: the three
  panels, the expression line and the bar map, without loudness. A piece of more than 40 bars has narrow columns: the counts
  show over the bars named, the numbers every five.
- **Round a loop**: **Loops**, one chart by time round. A column each time round, wrong notes under and off the beat
  over, the two together on top (the number the sentence quotes); under each column what each bar of the loop got wrong that
  time round, 0 when clean, so each column of counts adds up to the number over it and a bar coming right shows along its
  row. Its head has the times round, the bars and the tempo. It's **getting better** when its last two times round (the last,
  under four) have at most 60% of the mistakes its first two had, **getting worse** at 125% or more, otherwise **no better
  yet**. A bar came right with two mistakes or more its first times round and none its last; a bar still goes wrong with two
  or more its last, and a neighbour at least half as bad goes with it. Keys: getting better, **Loop** the bars still wrong and
  **Again**; no better or worse, **Again at** one tempo mark slower; clean by the end, one faster.
- **After a session** (Finish practice): what it came to and a line under it, then **Where it went wrong** ⇄ **Over time**:
  - **Where it went wrong** is the heat map: a row for each run through the piece (from a bar to the end or stopped; not a
    loop's times round), "Run 3 · 72 BPM", and a cell a bar with its count printed in it, blank for none, hatched where the run
    didn't play the bar. **Notes** ⇄ **Timing** picks the kind it counts. More than eight runs: the first two and the last six;
    a piece of more than 40 bars goes down the screen in lines of 30, with the first two runs and the last two.
  - **Over time** is the timeline: each run a dot and each time round a loop a ring, left to right in the order played, as
    high as it went correct and on time, a loop's times round joined and named under them ("21–24 ×6"); runs in Wait for
    notes aren't timed, so they're left out and the legend says so.
  - The words are judged on the heat map's rows, so they can be checked against them. The **places** are the worst bars of the
    last two runs (a mistake a run or more), grown through neighbours at least half as bad to four bars at most, and a second
    place apart from it if it's 70% as bad, each with what it needs, timing when two thirds of its mistakes are off the beat,
    wrong notes when two thirds are notes, both otherwise: "Getting better. Bar 7 still needs help with wrong notes and timing,
    bar 21 with wrong notes." The heat map opens on the kind the first place needs. A stretch **came right** with a mistake a
    run or more in the first two runs and none in the last two (four runs or more). **Getting better**: the last run through
    the whole piece 2.5 points up on the first at the same tempo or faster, or faster and within 3 points, or a stretch came
    right; **slipping by the end** at 5 points or more down; otherwise **holding steady**. The line under it says what came
    right and the first and last runs through, with their tempos.
  - **Next**: the first place looped one tempo mark under the tempo you ended at, until two loops in a row are clean, with
    **Practice it** (the loop, the tempo and Timed set, and the session carried on); with nothing to fix, the piece one tempo mark
    faster. Practice it's loop is counted, whatever Mistakes is set to: two dots on the bar, lit as clean times round come
    (a note off the beat spoils one where the place needs its timing), and at two in a row the run ends, its review saying
    "Done: 2 clean in a row at 63 BPM." with **Faster** and **Play on**, as Fix the bar's own loop does. It's counted while
    the loop is still those bars.
  - **Bars you fixed**: under the words, a line for each spot Fix the bar went round and each loop counted to its clean loops in
    a row, in the order played: "Bars 8–10: 7 clean in a row at 72 BPM, after 3 loops with mistakes.", "Bars 20–22: moved on after 10
    loops with mistakes at 63 BPM. Still to fix.", "Bars 13–16: 2 clean in a row of 7 at 76 BPM when you stopped." Its
    times round are on the timeline with the other loops', a mistake's cut short among them.
  - Keys: **Keep practicing**, **Details** (the in-depth review) and **Done**. **Passages and results**, each stretch's line
    from first to last, stays folded under it.
- **Loudness** against the dynamics and crescendos isn't judged any more, in the review or in Details. A marking has no fixed
  level, even for one pianist; a passage's marking couldn't be told from its loudness in studies of recordings (right 23–31% of
  the time); and MIDI doesn't say how loud a velocity is (the research is on the page). Velocity is still kept, an accent still
  counts when it's no louder than the notes around it, and the owner may want it back: "we can add the loudness part later".

## The in-depth review

- The session as a whole, taking the screen as on the canvas: its figures, led by where it ended (its last stretch, first →
  last, and that stretch's tempo), not the session's average; its lines (notes, timing, held, Look at and Fixed, by the look
  back's rule) over every run and time round, mistakes corrected and Wait for notes' chord notes not together named apart from wrong notes;
  the bars shaded by what went wrong against the worst bar; and the music of the bar you tap, outlined, marked as the latest
  run that played it left it. It opens on the bar still hard. **Back** returns to the look back, **Practice bar N** loops the
  bar picked, **Done** goes to the front. Its line on notes let go early names the three bars with the most (it named every
  bar that had one: most of a piece), and Look at says how many times its counts are over.
- **A long piece**: up to 24 bars every bar has its cell. Past that, only the bars that had something wrong, the most to fix
  first, up to 16, each with its number, and over them a thin strip of the whole piece with each of them marked on it, so
  you can see where they are. More than 16 with something wrong: the 16 with the most, and "and 9 more" to show them all.
- Hands-on's run and Play's run open it too, for their one run.

## Play

- **Play** opens the piece full screen, the page and nothing else: a slim strip at the top with the piece's name, the tempo
  (tap it to change it), **Start** and **Done**, so the tempo can be set first. Start, or the piano's go key, counts in; the
  strip then says the bar and the time, with Stop; at the end it keeps only the tempo, the quick review having the keys.
- No cursor and no marks while it plays, whatever the settings say. It's Timed, with the metronome, from the first bar to the
  end, both hands, whatever bar and hand Practice had. Following you without a click is the advanced reviewer's ask, on hold
  with the other seats.
- **At the end** (or Stop): every note marked on the music, and a very quick review at the bottom: the headline and a few
  words, like "93% right in time · 88 of 95 notes · look at bar 1", with **Again**, **Practice bar 1** (Practice started,
  looping that bar with a bar either side), **In-depth review** and **Done**.
- A play-through is kept as a run, and counts in About's "played through" and its best.

## How it's built

- **The session** is a row of its own (the piece, when it started and finished, its playing and idle time, whether it's
  paused and when something was last played, and the way it was practiced), kept every half minute. Its clock is
  `PracticeClock` in Prima.Core, tested with the rest of the core.
- **Each run** keeps the session it was played in, or that it was Play's; what went wrong in each bar, for the run and for
  each time round a loop; how long it took, its timing and its markings; and the marks it left on the music (`KeptRun` in
  Prima.UI writes it, the store reads it back). `SessionReview` in Prima.Core sums a session's runs up into its stretches,
  the bars still hard and each bar's trouble, for the look back and the in-depth review.
- **The quick review** is `QuickReview` in Prima.Core, tested sentence by sentence (`QuickReviewTests`): a run's, a loop's and
  a session's, each with its sentence in parts (the place, the counts of each kind) for the screen to draw. Its screens are
  `QuickRows` (after a run), `QuickLoopChart` (Loop by loop), `SessionHeat` and `SessionTimeline` (after a session), in
  PlaySummary and LookBack. `PieceStanding` is where the piece stands, bar by bar. `BarWords` names bars the same
  everywhere, and `TempoMarks` has the metronome's marks a tempo moves by, which the tempo control uses too.
- **The piece's page** has five states: the front, Practice (the page as it was, with the clocks and Finish practice, and the
  pause's cover over it), the look back, the in-depth review, and Play (full screen, with its strip).
- **Mistakes**: the play bar stops a run at a slip when its screen gives it `OnSlip`, scores what was played up to it as a
  run stopped there (round a loop, the time round it cut short as `CutShort`), and counts in again with the music the screen
  gives back, keeping the marks; the screen's own `Cut()` moves a run on the same way, and `OnPass` tells it each time round
  as it's scored. The piece's page keeps the parts and the spots (`Piece.Slips.cs`) and `Go.Join` makes the parts one run with
  its end. `CleanStreak`, `LockedSpot` and `Slips` in Prima.Core count clean times round, go a notch slower or let a spot go,
  and name the bars a slip goes back to or locks; a spot is kept by `KeptRun.Lock`, and a run's `Lock` (`RunLock`) says how
  a counted loop ended.
- Checked in the preview, both looks, the tablet's landscape and portrait: the front, a session's runs and loops, Finish
  practice mid-loop, the look back and the in-depth review, Play and its quick review, leaving and coming back to the cover,
  and the three ways, Wait after each pass and Go again. The rebuilt look back: the thirteen pretend sessions in Studio,
  four of them in Vinyl and in portrait in both looks; Practice it into a session set up for its step; and the front's Next
  and Start there. The quick review (28 November): seven kinds of run, two loops, two pretend sessions and Für Elise, in both
  looks, landscape and portrait, played by the preview's stand-in, whose `hard`, `hardRight`, `hardLean` and `hardSpread`
  make a run stumble in chosen bars, in its notes or its timing. Back a bar (28 November): the Minuet played wrong from bar 9,
  the stop with the slip marked, the count-in from bar 8 and the go's review after Stop, in Porcelain and Night, landscape and
  portrait, with motion on. Fix the bar the same way: the spot on bars 8–10 named over the bar, two slips round it and a notch
  slower (♩ 72), the dots filling, three clean and on from bar 8 at ♩ 76; a loop of bars 9–10 of your own ending at three
  clean in a row with A notch faster and Play on; and the look back's line for the spot, then Practice it's loop counted to
  two clean in a row.

## Left for the tablet

Only the tablet and the piano can show these:

- the clocks counting keys played with the music stopped as playing time, and a pause after 15 minutes with nothing played;
- the cover after the tablet sleeps or Prima is put away, and a key on the piano carrying the session on;
- the go key starting runs, loops' next passes and Again, and never Practice, Play, Finish practice or Done;
- Play's click and its quick review after a real play-through;
- the quick review after real runs, loops and sessions: whether its sentences name the bars you'd name (the pretend
  pianist's mistakes are tidier than a person's);
- Again at, Loop bars and Practice it with the piano plugged in: the tempo and the loop as they say, and the go key
  starting them;
- Back a bar and Fix the bar with real hands: false stops (a key brushed, a chord a hair apart, a grace note), how the stop, the
  second's pause and the count-in feel, and whether seven clean in a row is too many for a spot, or ten spoiled too few to let
  it go.

## Decided

1. Three ways: Simple, Standard and Hands-on.
2. A loop after each pass: a setting, waiting for you or going straight on; Hands-on starts on waiting, the others on going
   straight on.
3. Play: a Start key first, so the tempo can be set.
4. Two clocks, Playing and Idle, in place of one that pauses after five idle minutes.
5. After 15 minutes with nothing played, the session pauses under a cover asking whether you're still practicing.

The look back, decided by the owner on 15 November from the review of it (each was a pick before):

6. Next stays, on the look back (Practice it) and on the piece's front (Start there).
7. A bar that went wrong every time it was played is named, however few times through: "the slips moved around" is said
   only when no bar did.
8. Two steps may cover the same bars in a different hand or mode; no two are on the same bars in the same hand and mode.
9. Six lines at most: up to five, and the line on how the end went when it went worse.
10. What was played and the in-depth review name runs stopped on the way by the bars they reached, as the words above them
    do, not "The whole piece".
11. "Came back" is a later go today within three points of where the session before left it.

The quick review, decided by the owner on 28 November from round two of "Prima Quick Review":

12. Build it as drawn: after a run two named rows, Loop by loop, and after a session Where it went wrong ⇄ Over time.
13. Loudness against the dynamics comes out, of the review and of Details, for now: "we can add the loudness part later".

The practice screen, decided by the owner on 28 November from "Prima Practice Screen":

14. One practice screen for a piece and an exercise (28 November 2026, the wireframes' C): the head, the music, a run's review,
    the play bar under the music near the hands, and the foot; More for what a run doesn't need every time; the hands Left,
    Right or Both, one tap each.
