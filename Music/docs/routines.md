# Routines that come with Prima

[BuiltInRoutines.cs](../src/Prima.UI/Routines/BuiltInRoutines.cs) resolves the 13 routines in
[StandardRoutines.cs](../src/Prima.Core/Routines/StandardRoutines.cs) through the same catalogue as the **+** on each
exercise card. The six RCM technique routines keep their own progress by key and hand. The Hanon menu also links
to the two ways to work through the book. See [how routines work](concept.md) for the player controls.

Each built-in has a stable key and a revision based on its contents. The app recognizes untouched older defaults
on upgrade. Edited routines stay in Yours. Previous definitions and scores remain available for historical records.
The [1.0.42 activity review](routine-activity-review.md) lists every former step and identifies its musical source.

## Current exercise collections

The **+** on a card lets the player choose a named variation. The routine's Edit action can change that choice.
Two variations of one exercise can be present at once. Removing one leaves the other in place. Changing to a different
variation gives that row its own progress and preserves earlier attempts. The player still chooses the key and tempo
unless an accepted plan or an RCM activity supplies them.

The [exercise catalogue](../src/Prima.Core/Generation/ExerciseCatalogue.cs) maps each variation to its player and its
musical options. For example, Even scales and arpeggios opens both dotted rhythms on the same score generator. A
standalone short–long preference cannot change the long–short row. Choosing one of the two rows leaves the other
row and the independent exercise choice intact.

| Routine | Minutes | Exercise choices in order |
|---|---:|---|
| Beginner daily | 19 | Five fingers with chord ending, parallel scales, triad walk, spaced note review, rhythm, timed jumps, listen and play back |
| Intermediate daily | 29 | Measured five fingers, parallel scales, continuous arpeggios, close cadences, Alberti bass, contrasting touches, key-signature phrase, intervals, rhythm, four-chord loop |
| Advanced daily | 40 | Parting scales, grouped arpeggios, moving thirds, octave scale, short Hanon No. 1, travelling cadences, trill resolving to tonic, holding one finger, two against three, key-signature phrase, intervals, rhythm, timed jumps, dynamics swell |
| Quick warm-up | 7 | Five fingers, chord handoffs, parallel scales |
| Concert warm-up | 12 | Five fingers with chord ending, parallel scales, continuous arpeggios, slurs in position, close cadences, stepped dynamics |
| Short concert warm-up | 5 | Five fingers with chord ending, parallel scales, stepped dynamics |
| Reading focus | 20 | Spaced note review, ledger lines, intervals, rhythm, key-signature phrase, chord changes, timed jumps |
| Even scales and arpeggios | 20 | Long–short, short–long, thumb crossings, parallel, contrary and chromatic scales, grouped and continuous arpeggios |
| Two hands, two jobs | 25 | Mirror, contrary motion, hold one hand, contrasting touches, chord handoffs, parting scales, two against one, two against three |
| Chords and jumps | 26 | Triad walk, blocked and broken inversions, octave jumps, chord quality, increasing distance, close cadences, chord jumps, travelling cadences, waltz bass |
| Touch and pedal | 19 | Slurs in position and moving up the scale, detached five fingers, stepped dynamics, swell, hold one hand, close cadences, pedal changes |
| Light day | 12 | Listen and play back, spaced note review, rhythm, five fingers, slurs in position |
| Hanon Focus | 6 | No. 6, No. 5 |

The six RCM rotations still use their own notation, key and hand choices. Complete Hanon and Through the Keys
stay separate. Setup, comfort checks and breaks are optional. The original defaults below remain available in
`StandardRoutines.Legacy` for recognizing edited or deleted routines during upgrades.

## Research for the original twelve routines · 24 November 2026

The following notes describe the first catalogue-only routines. Later versions added passages from pieces, listening,
sight-reading and personal copies. The original research builds on [exercises.md](exercises.md) and [research.md](research.md).

## What the sources agree on

**How long, and what's in it.** No standard exists, but the figures overlap: about 15–30 minutes a day for beginners, 45–60
for intermediates and an hour or more for advanced players (a concert pianist's tutoring guide; Pianote's survey of over a
thousand players). Pieces always take the largest share: Spanswick's hour is 5 minutes of warm-up, 10 of reading, 10 of
technique and 35 of pieces; Palmer's 70 minutes in *Pianist* give 10 to warming up, 20 to scales and arpeggios, 20 to pieces
and 10 to reading. A routine can't hold a piece, so each daily routine is the part of a session that isn't pieces, and its
line says what follows it.

**By level.** Beginners: sitting and hand shape, five-finger patterns, the first chord shapes, notes and rhythm, technique
kept short; adult methods bring arpeggios in late, so the beginner day walks chord shapes instead. Intermediates: scales,
arpeggios and cadences moved through the keys over a week or a month, the hands working apart, and the left hand's figures
(DiPaolo's lesson order: a chromatic warm-up, scales, cadences, arpeggios). Advanced: technique shrinks beside the pieces and
comes from them (DiPaolo); Chang rejects the traditional half hour of scales and Hanon first; a fluent reader can give
reading's time to technique (Spanswick).

**Reading** grows with the level, to at least 5, 10 and 15 minutes a day (Fonsny), on music a grade or two easier, in time
and without stopping. Lots of easy music read in time matters most (Mishra 2014).

**One focus at a time.**

- Evenness: a slow pulse of 60, then two and four notes to the beat, and a few attentive runs played clean (Estrin, Fitch),
  with contrary motion and chromatic, as ABRSM asks.
- Hand independence: one difference at a time over a simple pattern, touch first, then rhythm, two against one before two
  against three (PianoTV, Pianote, Trinity).
- Chords and jumps: shapes walked and turned (RCM), cadences in every key (DiPaolo); for jumps, arrive early, keep what you
  land on, shrink the pause, mix the distances (Fitch, Estrin, Bangert 2014).
- Touch: one note soft to loud with the arm's weight, then a swell (*Pianist*); the pedal changed just after the new chord,
  listening for gaps and blur (Morin).
- Finger independence is disputed and [exercises.md](exercises.md) keeps it short, so it's two or three light minutes in the
  daily routines rather than a routine of its own.

**The day of a concert.** Little practice, nothing new, never faster than you'll play, then each piece once near its tempo,
once medium and once slow, and stop (Chang). Big muscles first, arm weight and moving across the keyboard, then the fingers,
slowly (Han, tonebase). Try the piano and the bench, slowly and without pedal (Estrin). Warm the body away from the piano, then
gently at it; a warm-up isn't stretching (BAPAM). The same routine every time, rehearsed beforehand, shorter when time is short
(Latała, *The Strad*).

**Light days.** Alternate heavy and light days: light ones shorter, with more breaks, on details; about a day for muscles to
recover, and every fourth week lighter. Months above the usual load with no recovery are the common road to overuse (the
Uniarts planning guide).

## The safety limits they keep

- No technical activity over five minutes, most two or three. Hanon gets three minutes, played quietly: a loud Hanon loop
  brought trained pianists to high exertion in about three and a half minutes (Goubault 2021).
- At most 12–15 minutes at the keys before a minute or two away from them (Shake out, Shoulders down, Tension check); the long
  routines end on reading drills, the lightest load.
- Every routine with technique starts away from the keys, then a slow, soft exercise; stretches come only at the end (BAPAM).
- Octaves only in the advanced day, two quiet minutes, and only for a hand that spans one without stretching; chords close,
  with rests. In one study, 74% of overuse cases tied to a technique began on octaves or chords (Sakai 2002). One finger
  holds, Thirds and Bounced double notes are left out.
- BAPAM's rest of 3–5 minutes every 20–25 doesn't fit inside a routine, so the advanced day says to rest before pieces.
- Stop if anything hurts, and add minutes gradually. No study shows that warm-ups prevent injury (McCrary 2015): these are
  precautions.

**What "advanced" means here:** the four Later exercises, the drills in more keys and faster, and more minutes. That makes it
a late-intermediate day, not concert technique: double thirds, fast octaves and wide stretches aren't in the catalogue, and the
evidence argues against adding them.

## Original routines used for migration

| Routine | For | Min | Activities, in order (minutes) |
| --- | --- | --- | --- |
| Beginner daily | beginner | 19 | Arm swings 1, Sitting balanced 1, The pattern then its chord 2, Scales 3, One shape up the scale 2, Shake out 1, Notes 3, Rhythm 3, Keyboard geography 2, Stretches 1 |
| Intermediate daily | intermediate | 29 | Arm swings 1, Chromatic scale 2, Scales 4, I–IV–I–V–I 3, Arpeggios 3, Alberti bass 2, Shake out 1, Smooth against detached 2, Finger independence 2, Key signatures 2, Intervals and shapes 3, Rhythm 3, Stretches 1 |
| Advanced daily | advanced | 40 | Arm swings 1, Wrist circles 1, Chromatic scale 2, Scales 5, Arpeggios 4, Scale in octaves 2, Shake out 1, Shoulders down 1, Hanon quietly 3, Cadence chords jumping 3, Trill bursts 2, Two against three 3, Tension check 1, Key signatures 2, Intervals and shapes 3, Rhythm 3, Keyboard geography 2, Stretches 1 |
| Quick warm-up | any | 7 | Arm swings 1, Wrist circles 1, Drop onto one note 1, A chord passed between the hands 2, Five-finger pattern 2 |
| Concert warm-up | any | 12 | Arm swings 2, Wrist circles 1, Bench height 1, Drop onto one note 1, The pattern then its chord 2, Scales 2, Arpeggios 2, Tension check 1 |
| Short concert warm-up | any | 5 | Arm swings 1, Drop onto one note 1, The pattern then its chord 2, Tension check 1 |
| Reading focus | any | 20 | Notes 4, Ledger lines 3, Intervals and shapes 3, Shake out 1, Rhythm 3, Key signatures 2, Chords 2, Keyboard geography 2 |
| Even scales and arpeggios | beginner | 20 | Wrist circles 1, Long short 2, Thumb under 2, Scales 4, Scale in contrary motion 2, Shake out 1, Chromatic scale 2, Arpeggio counted in fours 2, Arpeggios 3, Stretches 1 |
| Two hands, two jobs | intermediate | 25 | Arm swings 1, Hands in mirror 2, Scale in contrary motion 3, One hand holds the other moves 3, Smooth against detached 3, Shake out 1, A chord passed between the hands 2, Scale that parts in the middle 3, Two notes against one 3, Two against three 3, Stretches 1 |
| Chords and jumps | intermediate | 26 | Arm swings 1, One shape up the scale 2, Up through the inversions 3, Octave jump 2, Four kinds of chord 2, Further each time 3, Shake out 1, I–IV–I–V–I 3, Chord jump 3, Cadence chords jumping 2, Bass note then chord 3, Stretches 1 |
| Touch and pedal | beginner | 19 | Arm drop onto your knee 1, Drop onto one note 2, One note soft to loud 2, Two-note slurs 2, Two-note slurs up the scale 2, Five fingers detached 2, Shake out 1, Growing and fading 3, The pedal by itself 1, Change the pedal on each chord 3 |
| Light day | any | 12 | Bench height 1, Sitting balanced 1, Film yourself from the side 2, Wrist circles on a held note 2, Two-note slurs 2, Notes 3, Stretches 1 |

Each routine's line in the app (its purpose) carries what a player needs on the day: what follows it (Sight-read and pieces),
the concert rule for pieces, and the octave caution. An activity plays as you last left its exercise, so a drill's key moves on
only when you move it: "move each drill on a key a week" is advice, not something Prima does.

Not used, and good swaps in a copy of one: Your hand's own shape, Fan and close, Finger taps on a table, Doorknob, Smaller
turns, Hold one turn to the next, Major then minor, Broken chords through the inversions, Four chords round and round, and the
three slow trills.

**Still open:** whether Today should offer Light day after a heavy day, or for a week each month; and bringing a routine's new
exercises in one per sitting, in Wait for me, as exercises.md suggests.

## Sources

Read for this:

- Palmer, structuring practice, *Pianist*: https://www.pianistmagazine.com/blogs/technique/struggling-to-structure-your-piano-practice-heres-our-advice/
- Spanswick, a practice schedule: https://melaniespanswick.com/2017/08/26/5-tips-for-the-perfect-practice-schedule/
- Pianote, how long to practice: https://www.pianote.com/blog/how-long-should-you-practice-piano/
- Pianote, a practice routine: https://www.pianote.com/blog/piano-practice-routine/
- A concert pianist's tutoring guide: https://www.tutorhunt.com/resource/21665
- DiPaolo, tonebase: https://www.tonebase.co/piano-blog-posts/piano-practice
- Estrin, ten minutes a day: https://www.livingpianos.com/articles/10-minutes-that-will-transform-your-piano-playing/
- Fonsny, sight-reading 101, *Pianist*: https://pianistmagazine.com/blogs/piano-sight-reading-101
- Chang, the practice routine: https://fundamentals-of-piano-practice.readthedocs.io/chapter1/ch1_procedures/II.1.html
- Chang, recitals: https://fundamentals-of-piano-practice.readthedocs.io/chapter1/ch1_topics/III.14.html
- Han, a warm-up routine, tonebase: https://www.tonebase.co/piano-blog-posts/3-tips-for-building-a-warm-up-routine-at-the-piano
- Estrin, preparing for a performance, *Pianist*: https://pianistmagazine.com/how-to-prepare-for-a-performance
- Latała, pre-performance routines, *The Strad*: https://www.thestrad.com/playing-hub/enhancing-musical-performance-the-power-of-pre-performance-routines/19896.article
- Dynamic range, *Pianist*: https://pianistmagazine.com/5-tips-on-how-to-develop-dynamic-range-at-the-piano
- Morin, legato pedalling: https://colorinmypiano.com/2011/03/01/forum-qa-how-do-you-teach-legato-pedaling/
- BAPAM, the healthy pianist: https://www.bapam.org.uk/?p=59585
- BAPAM, returning to playing: https://www.bapam.org.uk/?p=64145
- BAPAM, cramp: https://www.bapam.org.uk/dont-cramp-your-style/
- Uniarts, planning practice: https://web.uniarts.fi/practicingtipsformusicians/articles/planning-the-practicing/index.html

From this repo's earlier research ([exercises.md](exercises.md), [research.md](research.md)), not read again:
Goubault 2021 (https://pmc.ncbi.nlm.nih.gov/articles/PMC8047012/), Sakai 2002 (https://doi.org/10.21091/mppa.2002.4028),
McCrary 2015 (https://doi.org/10.1136/bjsports-2014-094228), Duke, Simmons & Cash 2009
(https://doi.org/10.1177/0022429408328851), Palmer & Meyer 2000 (https://doi.org/10.1111/1467-9280.00216), Furuya & Yokota
2018 (https://doi.org/10.1152/jn.00922.2017), Bangert 2014 (https://pmc.ncbi.nlm.nih.gov/articles/PMC4128393), Cara 2023
(https://pmc.ncbi.nlm.nih.gov/articles/PMC10696908), Mishra 2014 (https://doi.org/10.1177/0305735612463770), Fitch on scales,
jumps and waltzes (https://practisingthepiano.com/), Estrin on leaps (https://www.pianistmagazine.com/blogs/how-to-play-big-leaps-successfully-on-the-piano),
PianoTV (https://www.pianotv.net/2016/10/piano-exercises-hand-independence/), Pianote's beginner exercises
(https://www.pianote.com/blog/beginner-exercises/), and the RCM, Trinity and ABRSM syllabi.

The minute figures in the sources are teaching conventions, not research findings.
