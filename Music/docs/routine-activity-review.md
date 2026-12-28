# Prima 1.0.42 · Routine activities and exercise decisions

In **Steady steps in G**, two of seven rows were ordinary catalogue exercises under different names. One borrowed the ear drill, one generated sight-reading, two used the same music from the Library, and one was a written suggestion.

| Row shown in the routine | What you could actually find | What the step did |
| --- | --- | --- |
| Echo two bars | **Exercises → Listen and play back** | Generated two bars in C for one hand at step 1. The routine hid the score, put **Listen** below the blank space and offered **Show the phrase**. The expected response was to copy the notes. |
| Cross and return | **Exercises → Thumb under** | Right hand in C major, first bar only. C–D–E–F–E–D with the thumb passing under finger 3. |
| Bass and chords | **Exercises → I–IV–I–V–I, hands close** | Both hands in C major. The left hand plays the roots. |
| Fresh reading | **Sight-read** | A new level 2 passage at 60 beats per minute. The routine used its own passage and practice screen. |
| Petzold · melody | **Library → Minuet in G Major** | Right hand alone, bars 1–2. |
| Petzold · Minuet in G | **Library → Minuet in G Major** | The same bars with both hands. |
| Recall the opening | Written prompt | Play the opening from memory. No music or automatic assessment attached. |

Searching Exercises for *Cross and return* missed the name on the card. *Echo two bars* used the same phrase generator as *Listen and play back*, but the routine player replaced that drill’s normal controls. Even adding **Listen and play back** to a personal routine with **+** created this alternate version. The title *in G* came from the Minuet. The crossing, cadence and echo all used C.

## Decisions for all 251 steps

The [released version](https://github.com/Saphyiere/Playground/tree/b6c70cfe9059453c9d34d7f326bb95c1490b6d68/Music) defined **55 built-ins with 251 steps**. All 251 opened a separate routine player. That explains why even familiar music felt different.

**Reuse the existing catalogue wherever the exercise already exists.** Keep its actual name, show any settings and use the ordinary exercise controls. A different goal, one bar, another hand, a new tempo or a reminder to listen does not need another exercise. Keep distinct musical skills as choices in Exercises before using them in a routine.

| Decision | Uses | What the decision covers |
| --- | ---: | --- |
| Reuse existing exercises and drills | 89 | 81 renamed uses of 47 exercises and two drills, three alternate uses of *Listen and play back*, four copies of *Five-finger pattern* and one loop of *Alberti bass*. |
| Add variations to existing exercises | 11 | Seven scores fit within *Five-finger pattern*, *Four chords round and round* and *Alberti bass*. These settings would need to be added. |
| Group genuinely new music in Exercises | 46 | 37 scores teach 12 distinct exercises. Share one name per exercise with selectable parts, rhythms and endings. |
| Use Sight-read | 8 | Generated passages at five levels. Keep the existing reading controls. |
| Use the Library | 27 | Excerpts from seven pieces. Keep the title and bars attached to the music. |
| Keep as optional instructions only | 70 | Prompts, rests and musical suggestions. None had a separate score or automatic assessment. |

**What actually changed.** Of the 251 steps, 84 were linked to or derived from catalogue entries. The other 167 came from reading, the Library, new examples and written prompts. Of the 55 routines only *Broken chords to arpeggios*, *Close chord changes* and *Hanon — Light returns and rotation* consisted entirely of steps built directly from catalogue studies. Both performance warm-ups and *Light day* consisted entirely of prompts.

**How I checked the music.** I compared all 46 distinct routine patterns with 6,760 combinations of the 107 playable written exercises, their available keys, hands and variation settings. The comparison used every note’s pitch, onset, length and hand. It found a complete match for `crossing` with *Five-finger pattern*. *Five fingers, detached* shares those notes but adds a different touch. I then checked loops, changes of rhythm, the drill generators and the written instructions separately. The new exercise groups below are judgments about what the player practices. They describe a proposed home for the material, independent of what a particular tablet has installed.

### Hanon, Yours and Claude

- **Hanon.** The earlier *Hanon Focus* was No. 6 for three minutes followed by No. 5 for three minutes. The replacement [routine 25](#r25) split that budget into six steps. Four used bar 1 of No. 6. *Through the Keys* and *Complete Hanon* were separate links under **Exercises → Hanon**. The nine Hanon entries below are the added routines.
- **Yours.** The app grouped editable routines here. That included personal copies, earlier defaults it believed had been edited, the old *My routine* list, and RCM templates created by choosing a level. This category alone could not establish who wrote an entry. No private tablet data was inspected for this review.
- **From Claude.** All 55 routines below shipped with Prima. They were separate from accepted AI proposals. In this release Claude already received the playable exercise catalogue and ten supported drills. The drill list omitted *Listen and play back*. With a selected score Claude could also choose excerpts and six transformations of the score, covering jumps, chord shapes, chord changes, accompaniment, rhythm and coordination. Prima built the notes locally. Use ordinary exercise names for catalogue selections. Keep piece-derived exercises under a separate Claude source with their piece and bars.

## Decisions for the extra material

**In the debug build**, the 13 standard routines use catalogue exercises and drills. The six RCM routines retain their key and hand rotations. The previous guided definitions and scores are preserved outside the active library. The 143 catalogue entries are unchanged in number. Music derived from a piece in an accepted Claude routine is available separately under **Exercises → From Claude**.

**Keep these 12 ideas for development as exercises.** Each needs its own playable entry in Exercises before it belongs in a standard routine. The score names, settings and reasons for each decision are in the table below.

| Skill | Exercises worth keeping |
| --- | --- |
| Independence and pulse | Imitation between hands, shifting accents over a steady beat |
| Harmony | Jazz ii–V–I, suspended fourth resolving to a third |
| Accompaniment | Broken-chord loop over changing bass, accompanying a singer and filling a gap |
| Blues and dance rhythms | Twelve-bar blues and shuffle, boogie bass, funk chord accents, ragtime and stride bass |
| Clave and bossa nova | 3–2 son clave with a piano figure, bossa nova accompaniment |

**Keep seven other patterns as possible variations** of *Five-finger pattern*, *Four chords round and round* and *Alberti bass*. These and the 12 ideas above are review decisions. They have not been added as new catalogue cards.

Open a reference such as **[3.2](#r3)** to jump to routine 3. Its second row is the step in question. Numbers follow the release definitions before filtering or starring. They are independent of personal history.

<a name="patterns"></a>

### All 46 musical patterns

Each code identifies one score written for the routine player. Each linked name is how the routine showed it. Different codes filed under one exercise are choices within that exercise. **New** means the activity adds a distinct musical requirement that merits its own exercise family. The 37 scores in this group belong to 12 families.

| Decision | Exercise | Pattern and names in routines | Musical reason |
| --- | --- | --- | --- |
| Reuse | Five-finger pattern (`five`) | `crossing` · [22.3](#r22) Give the phrase a peak · [24.5](#r24) A small tune · [27.4](#r27) Sing through the change · [30.5](#r30) Make G sing | C–D–E–F–G–F–E–D–C, eight quarter notes and a held C, right hand. No thumb crossing occurs. |
| Reuse | Alberti bass (`alberti`) | `film-bass` · [50.1](#r50) Quiet eighths | Repeat bar 1 in C four times. The eight left-hand eighths per bar are identical. |
| Variation | Five-finger pattern (`five`) | `three` · [1.3](#r1) Three notes · [2.5](#r2) A little melody · [21.3](#r21) Answer softly · [41.1](#r41) Sing the call | C–D–E–D and E–D–C–rest. Use a three-key beginner option with a different ending. |
| Variation | Four chords round and round (`four-chords`) | `verse` · [26.3](#r26) One chord per bar · [42.1](#r42) Hear the changes | Same C–G–Am–F shapes and bass roots. Hold each chord for four beats in one pass. The existing score uses two beats per chord, repeats and closes on C. |
| Variation | Four chords round and round (`four-chords`) | `offbeat` · [26.4](#r26) An offbeat answer | Preserve the shapes but play short chords on beat one and the “and” of two over a held root. |
| Variation | Four chords round and round (`four-chords`) | `rock-pulse` · [42.2](#r42) Drive the verse | Use the same four roots as repeated eighths, left hand only. |
| Variation | Four chords round and round (`four-chords`) | `rock-backbeat` · [42.3](#r42) Add two and four | Put open fifths on beats two and four over the repeated rock bass. |
| Variation | Alberti bass (`alberti`) | `film-theme` · [50.2](#r50) Bring out the tune | Add sustained right-hand G–A–G–E, one note per bar, to the first-bar bass loop. Current Alberti bass is left hand only. |
| Variation | Alberti bass (`alberti`) | `film-change` · [50.4](#r50) Change the harmony | Use the same melody and put F–C–A–C under the long A. The normal exercise uses the closer C–A–F–A shape there. |
| New | Imitation between hands | `answer` · [6.1](#r6) Hear the imitation · [6.5](#r6) Bach-style dialogue · [6.6](#r6) Reverse the balance · [14.3](#r14) A musical answer · [39.2](#r39) Overlap the entries · [39.3](#r39) Bring out the answer | A second voice repeats C–D–E–G a bar later under the first. *One hand holds, the other moves* lacks the delayed entry. All six uses share one score. |
| New | Shifting accents over a steady beat | `groups` · [40.3](#r40) Find the new accents · [40.4](#r40) Make the switch | Right-hand eighths regroup from 3+3+2 to 2+3+3 over left-hand quarters. *Rhythm* works on a single key. Check the emphasis by ear. |
| New | Jazz ii–V–I | `jazz-pairs` · [43.1](#r43) Hear the moving voice | F–C, F–B and E–B trace thirds and sevenths. *I–IV–I–V–I, hands close* uses different chord functions and triads. |
| New | Jazz ii–V–I | `jazz-roots` · [43.2](#r43) Add the roots · [44.1](#r44) Hear the pairs | Add roots D, G, C below those pairs. The two labels use identical notes. |
| New | Jazz ii–V–I | `jazz-comp` · [43.3](#r43) Answer off the beat | Keep those roots and move the second chord attack to the “and” of two. |
| New | Jazz ii–V–I | `jazz-ninths` · [44.2](#r44) Find the ninth | Add the ninth of each chord, E, A, then D. *Four kinds of chord on one note* only changes triad quality. |
| New | Jazz ii–V–I | `jazz-answer` · [44.3](#r44) Anticipate the beat | Place the ninth chords on the “and” of one and on four. |
| New | Twelve-bar blues and shuffle | `blues-shuffle` · [45.1](#r45) Clap the shuffle · [46.1](#r46) Set the shuffle | Use the C–G, C–A bass with a 2:1 long–short split. *Long, short* uses a 3:1 dotted split on a five-note line. |
| New | Twelve-bar blues and shuffle | `blues-roots` · [45.2](#r45) Find bars five and nine | Mark the form with C, F and G across twelve bars. A close cadence does not teach the bar-five and bar-nine changes. |
| New | Twelve-bar blues and shuffle | `blues-call` · [45.3](#r45) Hear a call in C | Retain a two-bar response exercise with C, E♭, F, G and B♭ in shuffle rhythm. Use the ear drill controls for copying. |
| New | Twelve-bar blues and shuffle | `blues-turn` · [45.5](#r45) Turn around | Add the third and flat seventh on two and four. Finish on G7 for a repeat. |
| New | Twelve-bar blues and shuffle | `blues-end` · [45.6](#r45) Finish the chorus | Same first eleven bars. Choose a sustained C7 in bar 12 for a final ending. |
| New | Boogie bass | `boogie-walk` · [46.2](#r46) Walk up and back | Walk through root, third, fifth, sixth and flat seventh and back in shuffled eighths. The two-note blues shuffle does not cover that travel. |
| New | Boogie bass | `boogie-band` · [46.3](#r46) Play over the walk | Add right-hand pairs on beats two and four over the walk. |
| New | Accompanying a singer and filling a gap | `gospel-line` · [47.1](#r47) Sing the phrase | Keep the short G–A–G–E, D–C call as the reference melody for the two-beat gap. |
| New | Accompanying a singer and filling a gap | `gospel-support` · [47.2](#r47) Play under the line | Start from *I–IV–I–V–I, hands close*. Here the cadence includes G7 and a measured two-beat gap under the vocal line. |
| New | Accompanying a singer and filling a gap | `gospel-fill` · [47.3](#r47) Fill the breath | Play the E–G answer in the vocal pause and return to the next chord in time. |
| New | Suspended fourth resolving to a third | `soul-sus` · [48.1](#r48) Sing the release | Hold two notes while F resolves to E over C and B♭ resolves to A over F. *Major, then minor* changes the third to a different third. |
| New | Suspended fourth resolving to a third | `soul-bass` · [48.2](#r48) Answer the bass | Alternate root and fifth below each resolution. |
| New | Funk chord accents | `funk-eight` · [49.1](#r49) Hear the spaces | Attack E–G–B on one, the “and” of two and the “and” of four. *Rhythm* could rehearse the taps but misses the chord releases. |
| New | Funk chord accents | `funk-sixteen` · [49.2](#r49) Add a late accent | Shorten the chord to sixteenths and add the final sixteenth of beat three. |
| New | Funk chord accents | `funk-bass` · [49.3](#r49) Lock in the bass | Fit the short chords around separate bass notes on one and three. |
| New | Broken-chord loop over changing bass | `game-loop` · [51.1](#r51) Learn the repeating figure | A–E–C–E starts on the root and goes down to the fifth, then up to the third. *Alberti bass* moves low–high–middle–high with the other hand. |
| New | Broken-chord loop over changing bass | `game-theme` · [51.2](#r51) Add the bass | Add roots and fifths under Am–F–C–G. Practice joining the last bar to the first. |
| New | Ragtime and stride bass | `rag-pulse` · [52.1](#r52) Find the bass beats | Start the four-beat alternation with C and G on one and three. *Bass note, then chord* is a three-beat waltz. |
| New | Ragtime and stride bass | `rag-bass` · [52.2](#r52) Add a close chord · [53.1](#r53) Start close | Add close E–G chords on two and four. This same score appears in stride. |
| New | Ragtime and stride bass | `rag-tie` · [52.3](#r52) Hold across beat three | Tie the upper E across beat three while the left hand strikes the bass. |
| New | Ragtime and stride bass | `rag-tune` · [52.4](#r52) Restore the melody | Add a moving melody with the same tie over the close bass pattern. |
| New | Ragtime and stride bass | `stride-bass` · [53.2](#r53) Widen the trip | Widen the root-to-chord jumps through C, F, G7 and C. *Chord jump, an octave away* moves a whole chord and leaves silence between attacks. |
| New | Ragtime and stride bass | `stride-line` · [53.3](#r53) Bring out the tune | Add short right-hand attacks on one and three over the wide left-hand jumps. |
| New | 3–2 son clave with a piano figure | `son-clave` · [54.1](#r54) Clap the two sides | Three attacks in bar one and two in bar two establish a specific two-bar rhythm. *Two against three* layers two subdivisions within one beat. |
| New | 3–2 son clave with a piano figure | `son-guajeo` · [54.2](#r54) Echo a guajeo | Isolate the repeating right-hand line. The first bar starts off the beat and the second starts on it. |
| New | 3–2 son clave with a piano figure | `son-return` · [54.3](#r54) Drop out and return | Hold the left-hand clave through a two-bar pause in the right hand, then re-enter. |
| New | 3–2 son clave with a piano figure | `son-together` · [54.4](#r54) Play one cycle | Combine both parts for one two-bar cycle. |
| New | Bossa nova accompaniment | `bossa-bass` · [55.1](#r55) Root and fifth | Use a root and fifth lasting two beats each, changing to F after two bars. This is the left-hand part of the bossa example. |
| New | Bossa nova accompaniment | `bossa-chords` · [55.2](#r55) Hear the guitar rhythm | Isolate the two-bar offbeat figure on Cmaj7 and Fmaj7. The four-chord loop lacks both that rhythm and these voicings. |
| New | Bossa nova accompaniment | `bossa-together` · [55.3](#r55) Combine the parts | Place the two-bar chord rhythm above the sustained bass beats. |

### All 70 written prompts

Every prompt below was a self-check. Keep the useful advice with its exercise or piece. These words do not need separate timed rows. The full task for every reference appears in the routine tables.

| Use | Steps | Decision |
| --- | --- | --- |
| Find the keyboard landmark | [1.1](#r1) | Use *Keyboard geography* (`geography`) or *Notes* (`notes`) for middle C. |
| Basic pulse | [1.2](#r1), [11.2](#r11), [12.1](#r12) | Keep as a note on *Tap a rhythm* (`taps`) or *Rhythm* (`rhythm`). |
| Imitation and memory | [1.4](#r1), [1.5](#r1), [2.6](#r2), [27.5](#r27), [41.3](#r41), [41.4](#r41) | Put the call under *Listen and play back* (`playback`). A free answer is an optional suggestion with no exact pitch target. |
| Recall or repair a named passage | [3.7](#r3), [4.4](#r4), [5.4](#r5), [7.2](#r7), [7.4](#r7), [7.6](#r7), [7.8](#r7), [36.5](#r36), [37.5](#r37) | Attach to that piece’s bars, with *Hands separately, then together* (`hands-apart`) or *Small sections* (`small-bits`) where relevant. |
| Hear the second entrance | [6.2](#r6), [6.4](#r6), [39.1](#r39), [39.4](#r39) | Keep as hints for the imitation exercise below. The delayed-entry score already supplies the voices. |
| Settle at the piano | [8.1](#r8), [9.1](#r9), [10.1](#r10) | Use *Bench height and distance* (`bench`) or *Tension check* (`tension-check`) when needed. |
| Warm up, rehearse an entrance or listen | [8.4](#r8), [9.2](#r9), [9.3](#r9), [9.4](#r9), [10.2](#r10), [10.3](#r10), [10.4](#r10), [11.1](#r11), [11.3](#r11), [11.4](#r11) | Keep as preparation notes on the player’s chosen music. No specific score is supplied. |
| Return to the difficult spot | [12.4](#r12) | Use *Repair a difficult spot* (`fix-now`) as the instruction on the passage. |
| Hand coordination | [16.1](#r16), [16.3](#r16), [17.1](#r17), [17.3](#r17) | Put two-to-one tapping on *Two notes against one* (`two-to-one`) and six-slot tapping on *Two against three* (`two-three`). |
| Move the starting bass | [18.5](#r18) | Use the key setting of *Bass note, then chord* (`waltz`). |
| Change the harmony | [19.4](#r19) | Sing the altered ending over *I–IV–I–V–I, hands close* (`cadence`) or compare the thirds in *Major, then minor* (`major-minor`). |
| Change the phrase peak | [22.4](#r22) | Attach to *Growing and fading* (`swell`) or *Five-finger pattern* (`five`). |
| Compare pedal and dry sound | [23.1](#r23), [23.4](#r23) | Use *Change the pedal on each chord* (`pedal-changes`) and compare the same bars of the Satie piece. |
| Restart or change texture | [26.5](#r26), [42.4](#r42) | Use *Four chords round and round* (`four-chords`) with a chosen start or rhythm. |
| Return after a hand change | [28.5](#r28) | Keep as a cue on *Hanon No. 11* (`hanon-11`) and *Alberti bass* (`alberti`). |
| Add a turn or trill | [29.4](#r29), [32.5](#r32) | Attach the melody examples to *Hanon No. 23* (`hanon-23`) and *The trill* (`hanon-46`). |
| Resolve the dominant seventh | [31.6](#r31) | Keep the F-major answer as a use for *Hanon No. 43* (`hanon-43`). |
| Thirds and tremolo | [33.5](#r33), [34.2](#r34), [34.3](#r34) | Keep the separate lines on *Thirds, three up and back* (`thirds`) and the brief exchanges on *Hanon No. 60* (`hanon-60`). |
| A sustained note | [38.4](#r38) | Use *One hand holds, the other moves* (`hold-move`). |
| Clap and vary the accents | [40.2](#r40), [40.5](#r40) | Attach to the shifting-accent score. Let the player tap or clap the third bar. |
| Accompany, answer or vary an existing example | [43.4](#r43), [43.5](#r43), [44.4](#r44), [45.4](#r45), [46.4](#r46), [47.4](#r47), [48.3](#r48), [49.4](#r49), [50.3](#r50), [51.3](#r51), [53.4](#r53), [55.4](#r55) | Keep as optional ideas beside each corresponding style pattern. Preserve the freedom to change a solo or sung line. |

### Reading, echo and Library material

**Echo two bars** appears at [2.1](#r2), [3.1](#r3), [41.2](#r41). All three use the first step of *Listen and play back*. The exact phrase and hand can vary by day and position in the routine. Use the normal ear drill for all three. **Fresh reading** uses level 1 at [2.4](#r2), [12.2](#r12), [12.5](#r12), level 2 at [3.4](#r3), [12.3](#r12), level 3 at [4.6](#r4), level 4 at [5.6](#r5), level 6 at [6.7](#r6). Use the normal reading screen for all eight. The generator uses the day and the step’s identity, so two level 1 steps can show different music.

Keep the following seven selections in the Library. These are their exact editions from the [Library manifest](https://github.com/Saphyiere/Playground/blob/b6c70cfe9059453c9d34d7f326bb95c1490b6d68/Music/library/manifest.json). Titles follow that edition’s spelling so they can be found in the Library. The links in the first column identify the exact bundled score files.

| Composer | Library title | Steps using these bars |
| --- | --- | --- |
| [Christian Petzold](https://github.com/Saphyiere/Playground/blob/b6c70cfe9059453c9d34d7f326bb95c1490b6d68/Music/library/pieces/pdmx-QmUq8P8pvoDes682mBCKFiSSdvmfdAXak31oEPnxVNBAqv.mei.gz) | Minuet in G Major | [3.5](#r3), [3.6](#r3) |
| [Friedrich Burgmüller](https://github.com/Saphyiere/Playground/blob/b6c70cfe9059453c9d34d7f326bb95c1490b6d68/Music/library/pieces/pdmx-QmZfHayYiHJJBpxa5yZpMwR9RDMcDRYGvFC25NyyKa8ziH.mei.gz) | Arabesque - Op. 100 No. 2 | [4.1](#r4), [4.2](#r4), [4.3](#r4), [4.5](#r4), [4.7](#r4), [15.3](#r15), [37.2](#r37), [37.3](#r37), [37.4](#r37) |
| [Anton Diabelli](https://github.com/Saphyiere/Playground/blob/b6c70cfe9059453c9d34d7f326bb95c1490b6d68/Music/library/pieces/pdmx-QmZLmH4rC6AGdK4MYd4L7bhADET4o9wRSjoVWYJRoW6mrV.mei.gz) | Sonatina in F major op. 168 no. 1 - 1st movement | [5.1](#r5), [5.3](#r5), [5.5](#r5), [5.7](#r5) |
| [Frédéric Chopin](https://github.com/Saphyiere/Playground/blob/b6c70cfe9059453c9d34d7f326bb95c1490b6d68/Music/library/pieces/pdmx-QmccyTuSVcX3X4QAgMqXVEhXdkGEfEebqXMQpFXYFxqqKk.mei.gz) | Prelude in C minor Op.28 No.20 | [7.1](#r7), [7.5](#r7), [7.7](#r7) |
| [Erik Satie](https://github.com/Saphyiere/Playground/blob/b6c70cfe9059453c9d34d7f326bb95c1490b6d68/Music/library/pieces/pdmx-QmSAaoisBVUDRtz4ifCWCfGn64GpBthzU5xRGBmhBX1uLe.mei.gz) | Deuxième Gymnopèdie | [23.3](#r23) |
| [Carl Czerny](https://github.com/Saphyiere/Playground/blob/b6c70cfe9059453c9d34d7f326bb95c1490b6d68/Music/library/pieces/pdmx-QmQWr1UengcgoHx2v2AWwUytQY3KhwxvBRp3TZtvYNhqfy.mei.gz) | 160 Kurze Übungen op. 821 no. 1 | [35.1](#r35), [35.2](#r35), [35.3](#r35), [35.4](#r35), [35.5](#r35) |
| [Carl Czerny](https://github.com/Saphyiere/Playground/blob/b6c70cfe9059453c9d34d7f326bb95c1490b6d68/Music/library/pieces/pdmx-QmWRxYQDfXpXsQj9RbrcVMza6LNZk7PLTYYcXTcZnurZD5.mei.gz) | Op.599 n.63 | [36.2](#r36), [36.3](#r36), [36.4](#r36) |

### Catalogue exercises that appeared under several names

The same exercise can appear several times in a single routine. For example, the four uses of **Thumb under** all use the same hand, key, crossing and bar. One puts it on a beat. The index below includes every repeated catalogue target, even when its title stayed the same.

| Name in Exercises | Names in routines |
| --- | --- |
| Listen and play back `playback` | [2.1](#r2) Echo two bars · [3.1](#r3) Echo two bars · [41.2](#r41) Echo two bars |
| The pattern, then its chord `five-chord` | [2.2](#r2) Find the chord · [13.1](#r13) Block the chord |
| Major, then minor `major-minor` | [2.3](#r2) Hear the third · [19.1](#r19) Sing the third |
| Thumb under `thumb-three` | [3.2](#r3) Cross and return · [24.2](#r24) Join E to F · [24.3](#r24) Find the pulse · [30.1](#r30) Find the new position |
| I–IV–I–V–I, hands close `cadence` | [3.3](#r3) Bass and chords · [7.3](#r7) Project the top note · [19.3](#r19) Hear the return · [20.2](#r20) Come home |
| Alberti bass `alberti` | [5.2](#r5) Alberti bass in F · [25.5](#r25) Accompany a tune · [28.4](#r28) A singing line above |
| Smooth against detached `smooth-detached` | [6.3](#r6) Two touches · [15.2](#r15) Swap touches |
| Five-finger pattern `five` | [8.2](#r8) Quiet notes · [24.1](#r24) Find a soft pulse · [24.6](#r24) Return to the opening · [27.1](#r27) Settle into C · [37.1](#r37) Find the five notes |
| A chord passed between the hands `passed` | [8.3](#r8) Pass the chord · [13.4](#r13) Hand the line across |
| Arpeggios `arpeggios` | [13.2](#r13) Within the fifth · [13.3](#r13) Reach the next C · [31.2](#r31) Carry C up two octaves |
| One hand holds, the other moves `hold-move` | [14.2](#r14) Trade roles · [38.1](#r38) Separate the parts · [38.3](#r38) Reverse the roles |
| Five fingers, detached `detached` | [15.1](#r15) Light bass · [21.2](#r21) Contrast |
| Two notes against one `two-to-one` | [16.2](#r16) Reverse roles · [40.1](#r40) Find the steady part |
| Up through the inversions `inversions` | [20.1](#r20) Rotate the chord · [26.1](#r26) Close chord shapes · [31.1](#r31) Find the chord |
| Four chords round and round `four-chords` | [20.3](#r20) Accompany a verse · [26.2](#r26) Four changes |
| Scales `scales` | [24.4](#r24) One octave in C · [36.1](#r36) Hear D major |
| Hanon No. 6 · Returning to the upper note `hanon-06` | [25.1](#r25) Hear the return · [25.2](#r25) No. 6 · right hand · [25.3](#r25) No. 6 · steady beat · [25.6](#r25) Compare the return · [28.1](#r28) No. 6 · left hand |
| Hanon No. 5 · Alternating reaches `hanon-05` | [25.4](#r25) No. 5 · changing reaches · [28.2](#r28) No. 5 · move the return |
| Hanon No. 23 · Repeated neighbouring turns `hanon-23` | [29.1](#r29) No. 23 · two turns · [29.2](#r29) No. 23 · align both hands |

## All 55 routines in release order

[Daily](#r1) · [Preparation](#r8) · [Reading](#r12) · [Technique](#r13) · [Hanon rotation](#r25) · [Pop](#r26) · [Other Hanon](#r27) · [Classical](#r35) · [Other contemporary](#r41)

The first column gives the displayed step name. **Exercise** and **Drill** give the actual name in Exercises and its identifier. **Echo** is the alternate ear drill. **Read** uses Sight-read’s generator. **Piece** uses a Library excerpt. **Pattern** identifies a score created for the routine player. The [pattern decisions](#patterns) give its destination. **Prompt** is text alone. The final column records the task given in the release so that its wording and musical content can be reviewed together.

**Wait** means the player can take time to find the notes. **Timed** gives beats per minute. **Listen** has playback only. **Self** leaves the musical result to the player. Study keys are starting selections. Some studies change harmony within the pattern. A bar range restricts the selection. Unrestricted studies show the full pattern. Each minute value is the budget for that step.

<a name="r1"></a>

### 1. First notes

Daily · First contact · 8 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 1.1 Find C | Prompt | Self | 1 | Play the white key just left of the two black keys. |
| 1.2 Speak the beat | Prompt | Self | 2 | Count four. Sing C, D, E, D on four steady beats. |
| 1.3 Three notes | Pattern · `three` | 2 bars · right hand · Wait | 2 | Use right fingers 1, 2 and 3 over C, D and E. Try the same notes with the left hand on your own. |
| 1.4 Make an answer | Prompt | Self | 2 | Change the order of those three notes and finish on C. |
| 1.5 Remember your tune | Prompt | Self | 1 | Count in and play the answer from memory. |

<a name="r2"></a>

### 2. Five notes and a chord

Daily · Early beginner · 12 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 2.1 Echo two bars | Echo · Listen and play back `playback` | Step 1 · C major · one hand · 2 bars hidden · Wait | 2 | Listen, sing the shape and play it back. Reveal the notes to compare. |
| 2.2 Find the chord | Exercise · The pattern, then its chord `five-chord` | C major · right hand · Wait | 2 | Play five notes, then C, E and G. |
| 2.3 Hear the third | Exercise · Major, then minor `major-minor` | C major · right hand · Wait | 2 | Sing the note that changes before playing the second pattern. |
| 2.4 Fresh reading | Read · Sight-read `sight-read` | Level 1 · Timed 60 | 3 | Find the first notes, count in and read once without stopping. |
| 2.5 A little melody | Pattern · `three` | 2 bars · right hand · Wait | 2 | Sing first, then play. |
| 2.6 Move to G | Prompt | Self | 1 | Find G, A and B. Try the tune there by ear. |

<a name="r3"></a>

### 3. Steady steps in G

Daily · Established beginner · 18 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 3.1 Echo two bars | Echo · Listen and play back `playback` | Step 1 · C major · one hand · 2 bars hidden · Wait | 2 | Listen, sing the shape and play it back. Reveal the notes to compare. |
| 3.2 Cross and return | Exercise · Thumb under `thumb-three` | C major · under finger 3 · right hand · bar 1 · Wait | 3 | Pass from finger 3 to the thumb. |
| 3.3 Bass and chords | Exercise · I–IV–I–V–I, hands close `cadence` | C major · both hands · Wait | 3 | Find the bass below each shape. |
| 3.4 Fresh reading | Read · Sight-read `sight-read` | Level 2 · Timed 60 | 3 | Find the first notes, count in and read once without stopping. |
| 3.5 Petzold · melody | Piece · Petzold · Minuet in G | right hand · bars 1–2 · Wait | 3 | Find the opening D to G, then move up by step. |
| 3.6 Petzold · Minuet in G | Piece · Petzold · Minuet in G | both hands · bars 1–2 · Wait | 3 | Bring in the bass and keep counting three. |
| 3.7 Recall the opening | Prompt | Self | 1 | Look away and start the phrase. |

<a name="r4"></a>

### 4. A clear entrance

Daily · Early intermediate · 22 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 4.1 Burgmüller · first try | Piece · Burgmüller · Arabesque | both hands · bars 1–4 · Wait | 2 | Locate the right-hand entrance. |
| 4.2 Quiet chords | Piece · Burgmüller · Arabesque | left hand · bars 1–2 · Wait | 3 | Release each left-hand chord cleanly. |
| 4.3 Two endings | Piece · Burgmüller · Arabesque | right hand · bars 3–4 · Wait | 3 | Play A–B–C–B–A, then climb to E. |
| 4.4 Listen and rest | Prompt | Self | 2 | Rest your hands. Imagine the two bars leading in. |
| 4.5 Burgmüller · Arabesque | Piece · Burgmüller · Arabesque | both hands · bars 1–4 · Wait | 7 | Join the hands, resting between takes. |
| 4.6 Fresh reading | Read · Sight-read `sight-read` | Level 3 · Timed 60 | 3 | Find the first notes, count in and read once without stopping. |
| 4.7 Enter at bar three | Piece · Burgmüller · Arabesque | both hands · bars 3–4 · Wait | 2 | Begin without a run-up. |

<a name="r5"></a>

### 5. Melody over Alberti bass

Daily · Intermediate · 28 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 5.1 Diabelli · first take | Piece · Diabelli · Sonatina in F, first movement | both hands · pickup to bar 3 · Wait | 3 | Start at the pickup. Listen for the loudest voice. |
| 5.2 Alberti bass in F | Exercise · Alberti bass `alberti` | F major · left hand · bar 1 · Wait | 4 | Block F–A–C. Unfold F–C–A–C. |
| 5.3 Change the bass | Piece · Diabelli · Sonatina in F, first movement | left hand · bars 1–2 · Wait | 4 | Move from F to the B flat shape. |
| 5.4 Hear the pickup | Prompt | Self | 2 | Rest and sing A to B flat, then imagine the bass. |
| 5.5 Diabelli · Sonatina in F | Piece · Diabelli · Sonatina in F, first movement | both hands · pickup to bar 3 · Wait | 8 | Restore the pickup and melody in short takes. |
| 5.6 Fresh reading | Read · Sight-read `sight-read` | Level 4 · Timed 60 | 4 | Find the first notes, count in and read once without stopping. |
| 5.7 Second harmony | Piece · Diabelli · Sonatina in F, first movement | both hands · bars 2–3 · Wait | 3 | Restart on the second harmony. |

<a name="r6"></a>

### 6. Two independent voices

Daily · Late intermediate · 32 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 6.1 Hear the imitation | Pattern · `answer` | 4 bars · both hands · Wait | 3 | Trace the theme from the top staff to the bottom. |
| 6.2 Sing and play | Prompt | Self | 5 | Play the first line and sing the delayed entrance. Swap. |
| 6.3 Two touches | Exercise · Smooth against detached `smooth-detached` | C major · both hands · Wait | 4 | Keep one hand joined and the other light. |
| 6.4 Rest | Prompt | Self | 2 | Hear the second entrance in silence. |
| 6.5 Bach-style dialogue | Pattern · `answer` | 4 bars · both hands · Timed 60 | 8 | Play the original study in short takes. Bring out the entering voice. |
| 6.6 Reverse the balance | Pattern · `answer` | 4 bars · both hands · Timed 56 | 5 | Keep the upper voice singing when the lower one enters. |
| 6.7 Fresh reading | Read · Sight-read `sight-read` | Level 6 · Timed 60 | 5 | Find the first notes, count in and read once without stopping. |

<a name="r7"></a>

### 7. Shape the chorale

Daily · Advanced · 40 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 7.1 Chopin · opening take | Piece · Chopin · Prelude in C minor, Op. 28 No. 20 | both hands · bars 1–4 · Wait | 4 | Hear the top line through the full chords. |
| 7.2 Outer voices | Prompt | Self | 6 | Alternate short attempts and rests. Play the soprano with single bass notes. |
| 7.3 Project the top note | Exercise · I–IV–I–V–I, hands close `cadence` | C minor · both hands · Wait | 4 | Play the cadence in C minor with the upper voice singing. |
| 7.4 Listen away from the keys | Prompt | Self | 3 | Hear the harmony change without playing. |
| 7.5 Restore the texture | Piece · Chopin · Prelude in C minor, Op. 28 No. 20 | both hands · bars 1–4 · Wait | 10 | Add comfortable inner voices in short takes. Pause between them. |
| 7.6 Three starts | Prompt | Self | 6 | Begin on bars four, two and three in that order. Release and rest after each. |
| 7.7 Chopin · Op. 28 No. 20 | Piece · Chopin · Prelude in C minor, Op. 28 No. 20 | both hands · bars 1–4 · Timed 48 | 5 | Play through without restarting. |
| 7.8 Listen back | Prompt | Self | 2 | Sing the voice that stood out. |

<a name="r8"></a>

### 8. Quick warm-up

Preparation · Early beginner · 5 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 8.1 Settle | Prompt | Self | 1 | Adjust your seat and let the arms rest. |
| 8.2 Quiet notes | Exercise · Five-finger pattern `five` | C major · right hand · Wait | 1 | Play at an easy pace. |
| 8.3 Pass the chord | Exercise · A chord passed between the hands `passed` | C major · both hands · Wait | 1 | Let the sound travel from one hand to the other. |
| 8.4 Your opening | Prompt | Self | 2 | Play the first line of the music you planned. |

<a name="r9"></a>

### 9. Performance · five minutes

Preparation · Early beginner · 5 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 9.1 Set up | Prompt | Self | 1 | Check seat, touch and pedal. |
| 9.2 Find your touch | Prompt | Self | 1 | Play a familiar quiet figure. |
| 9.3 Entrances | Prompt | Self | 2 | Recall the opening, an exposed entrance and the last phrase. |
| 9.4 Opening pulse | Prompt | Self | 1 | Hear your count-in and rest. |

<a name="r10"></a>

### 10. Performance · ten minutes

Preparation · Early beginner · 10 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 10.1 Set up | Prompt | Self | 2 | Check seat, touch and pedal. |
| 10.2 Find your touch | Prompt | Self | 2 | Play a familiar quiet figure. |
| 10.3 Entrances | Prompt | Self | 3 | Recall the opening, an exposed entrance and the last phrase. |
| 10.4 Opening pulse | Prompt | Self | 3 | Play an easy line. Rest, then hear your opening pulse. |

<a name="r11"></a>

### 11. Light day

Preparation · First contact · 8 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 11.1 Listen | Prompt | Self | 2 | Listen to a familiar recording. |
| 11.2 Sing | Prompt | Self | 2 | Hum the line or tap its rhythm. |
| 11.3 Find a landmark | Prompt | Self | 2 | Choose a place where the harmony or phrase changes. |
| 11.4 Recall | Prompt | Self | 2 | Hear the line again from that point. |

<a name="r12"></a>

### 12. Read and recover

Reading · Early beginner · 12 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 12.1 Preview | Prompt | Self | 2 | Choose a comfortable pulse. Count four and locate middle C. |
| 12.2 Fresh reading | Read · Sight-read `sight-read` | Level 1 · Timed 60 | 3 | Find the first notes, count in and read once without stopping. |
| 12.3 Fresh reading | Read · Sight-read `sight-read` | Level 2 · Timed 60 | 3 | Find the first notes, count in and read once without stopping. |
| 12.4 Repair one spot | Prompt | Self | 2 | Recall the most awkward pair of notes. Add one beat on either side. |
| 12.5 Fresh reading | Read · Sight-read `sight-read` | Level 1 · Timed 60 | 2 | Find the first notes, count in and read once without stopping. |

<a name="r13"></a>

### 13. Broken chords to arpeggios

Technique · Established beginner · 10 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 13.1 Block the chord | Exercise · The pattern, then its chord `five-chord` | C major · right hand · Wait | 2 | Find the three notes together. |
| 13.2 Within the fifth | Drill · Arpeggios `arpeggios` | C major · broken triad · 2 notes per beat · right hand · Wait | 3 | Play up to G and back. |
| 13.3 Reach the next C | Drill · Arpeggios `arpeggios` | C major · 1 octave · 2 notes per beat · right hand · Timed 48 | 2 | Move to the top note and come back. |
| 13.4 Hand the line across | Exercise · A chord passed between the hands `passed` | C major · both hands · Wait | 3 | Pass the figure between hands. |

<a name="r14"></a>

### 14. Hold one voice

Technique · Early beginner · 8 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 14.1 Move together | Exercise · Hands in mirror `mirror` | C major · both hands · Wait | 2 | Match the finger pairs. |
| 14.2 Trade roles | Exercise · One hand holds, the other moves `hold-move` | C major · both hands · Wait | 3 | Let one note last through the figure. |
| 14.3 A musical answer | Pattern · `answer` | 4 bars · both hands · Wait | 3 | Follow the first sustained pitch as the bass enters. |

<a name="r15"></a>

### 15. Two different touches

Technique · Early intermediate · 9 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 15.1 Light bass | Exercise · Five fingers, detached `detached` | C major · left hand · Wait | 2 | Release cleanly. |
| 15.2 Swap touches | Exercise · Smooth against detached `smooth-detached` | C major · both hands · Wait | 4 | Start with the rhythm alone, then change one hand. |
| 15.3 Arabesque | Piece · Burgmüller · Arabesque | both hands · bars 3–4 · Wait | 3 | Keep the short chords beneath the tune. |

<a name="r16"></a>

### 16. Two against one

Technique · Established beginner · 8 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 16.1 Tap the roles | Prompt | Self | 2 | Tap together, fast hand, together, fast hand. |
| 16.2 Reverse roles | Exercise · Two notes against one `two-to-one` | C major · both hands · Wait | 4 | Hold each slow note to the next attack. |
| 16.3 Accompany | Prompt | Self | 2 | Hold a bass note for two beats. Play a tune in quarters. |

<a name="r17"></a>

### 17. Three against two

Technique · Late intermediate · 8 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 17.1 Six equal slots | Prompt | Self | 2 | Tap right on 1, 3, 5 and left on 1, 4. |
| 17.2 Combine | Exercise · Two against three `two-three` | C major · both hands · Timed 40 | 4 | Keep each hand even. Count one shared beat. |
| 17.3 Return to the phrase | Prompt | Self | 2 | Restore the rhythm in a phrase or play the pattern on two notes. |

<a name="r18"></a>

### 18. Bass to chord

Technique · Early intermediate · 12 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 18.1 Find the distance | Exercise · Further each time `jump-ladder` | C major · left hand · Wait | 2 | Aim at a single key. Look at your destination. |
| 18.2 Release and move | Exercise · Octave jump: get there, then play `octave-jump` | C major · left hand · Wait | 3 | Land silently before the beat, then play. |
| 18.3 Land a chord | Exercise · Chord jump, an octave away `chord-jump` | C major · left hand · Wait | 2 | Find its outer note before filling in the others. |
| 18.4 Bass then chord | Exercise · Bass note, then chord `waltz` | C major · left hand · Timed 48 | 4 | Count three and sing over the pattern. |
| 18.5 Change the start | Prompt | Self | 1 | Try the same move from a different bass note. |

<a name="r19"></a>

### 19. Hear the chord change

Technique · Established beginner · 8 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 19.1 Sing the third | Exercise · Major, then minor `major-minor` | C major · right hand · Wait | 2 | Sing E, then E flat. Play the two five-note patterns and name the one you hear. |
| 19.2 Change the color | Exercise · Four kinds of chord on one note `chord-kinds` | C major · right hand · Wait | 2 | Build each chord on C. Lower E, then lower G. Reset to major and raise G for augmented. |
| 19.3 Hear the return | Exercise · I–IV–I–V–I, hands close `cadence` | C major · both hands · Wait | 2 | Play C–F–C–G–C. Sing each bass note before you play the chord. |
| 19.4 Reharmonize a tune | Prompt | Self | 2 | Sing G–A–G–G–E over those chords. Replace the last C major with C minor and sing E flat. |

<a name="r20"></a>

### 20. Close chord changes

Technique · Established beginner · 9 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 20.1 Rotate the chord | Exercise · Up through the inversions `inversions` | C major · right hand · Wait | 3 | Name the lowest note in each shape. |
| 20.2 Come home | Exercise · I–IV–I–V–I, hands close `cadence` | C major · both hands · Wait | 3 | Play the close cadence over bass roots. |
| 20.3 Accompany a verse | Exercise · Four chords round and round `four-chords` | C major · both hands · Wait | 3 | Keep your melody above the chord changes. |

<a name="r21"></a>

### 21. Shape a slur

Technique · Early beginner · 8 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 21.1 A quiet ending | Exercise · Two-note slurs: down, then up `slurs` | C major · right hand · Wait | 2 | Release after the second note. |
| 21.2 Contrast | Exercise · Five fingers, detached `detached` | C major · right hand · Wait | 3 | Try two lengths of short notes. |
| 21.3 Answer softly | Pattern · `three` | 2 bars · right hand · Wait | 3 | Group the melody in pairs. |

<a name="r22"></a>

### 22. Grow and fade

Technique · Early beginner · 8 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 22.1 Five bars on E | Exercise · One note, soft to loud `soft-loud` | C major · right hand · Timed 52 | 2 | Play softly, grow to a full sound in bar three, then return to soft. |
| 22.2 Shape the climb | Exercise · Growing and fading `swell` | C major · right hand · Wait | 2 | Play two notes per beat. Grow toward G and fade on the way back. |
| 22.3 Give the phrase a peak | Pattern · `crossing` | 3 bars · right hand · Timed 52 | 2 | Grow across bar one. Arrive on G in bar two and taper to the last C. |
| 22.4 Move the peak | Prompt | Self | 2 | Play the same tune from memory. This time bring out F on the way down. |

<a name="r23"></a>

### 23. Clear pedal changes

Technique · Intermediate · 10 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 23.1 Dry baseline | Prompt | Self | 2 | Play C then F without pedal. |
| 23.2 Change after the attack | Exercise · Change the pedal on each chord `pedal-changes` | C major · right hand · Wait | 3 | Play the new chord, then refresh the pedal while holding the keys. |
| 23.3 Satie · second Gymnopédie | Piece · Satie · Deuxième Gymnopédie | both hands · bars 1–4 · Wait | 4 | Compare a dry pass with one using pedal. |
| 23.4 Compare | Prompt | Self | 1 | Choose the clearer sound. |

<a name="r24"></a>

### 24. Smooth thumb crossings

Technique · Established beginner · 10 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 24.1 Find a soft pulse | Exercise · Five-finger pattern `five` | C major · right hand · Wait | 1 | Play C to G and back in the right hand. |
| 24.2 Join E to F | Exercise · Thumb under `thumb-three` | C major · under finger 3 · right hand · bar 1 · Wait | 2 | Play just the first group. Move from finger 3 on E to the thumb on F, then reverse. |
| 24.3 Find the pulse | Exercise · Thumb under `thumb-three` | C major · under finger 3 · right hand · bar 1 · Timed 48 | 2 | Count each group aloud. |
| 24.4 One octave in C | Drill · Scales `scales` | C major · 1 octave · 2 notes per beat · right hand · Timed 48 | 2 | Cross in both directions. Play two notes per click. |
| 24.5 A small tune | Pattern · `crossing` | 3 bars · right hand · Wait | 2 | Shape the phrase toward G. |
| 24.6 Return to the opening | Exercise · Five-finger pattern `five` | C major · right hand · Wait | 1 | Compare the original five notes. |

<a name="r25"></a>

### 25. Hanon — Light returns and rotation

Hanon · Early intermediate · 6 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 25.1 Hear the return | Exercise · Hanon No. 6 · Returning to the upper note `hanon-06` | C major · right hand · bar 1 · Listen at 48 | 1 | Listen to C–A–G–A. Find the first four notes silently. |
| 25.2 No. 6 · right hand | Exercise · Hanon No. 6 · Returning to the upper note `hanon-06` | C major · right hand · bar 1 · Wait | 1 | Play the first bar with a small comfortable turn. |
| 25.3 No. 6 · steady beat | Exercise · Hanon No. 6 · Returning to the upper note `hanon-06` | C major · right hand · bar 1 · Timed 36 | 1 | Keep four quiet notes to the beat. |
| 25.4 No. 5 · changing reaches | Exercise · Hanon No. 5 · Alternating reaches `hanon-05` | C major · right hand · bar 1 · Wait | 1 | Compare the second half of bar one. F now leads to G. |
| 25.5 Accompany a tune | Exercise · Alberti bass `alberti` | C major · left hand · bar 1 · Wait | 1 | Try the same light return in your left hand. Sing over it. |
| 25.6 Compare the return | Exercise · Hanon No. 6 · Returning to the upper note `hanon-06` | C major · right hand · bar 1 · Wait | 1 | Return to the first bar after the change of hand. |

<a name="r26"></a>

### 26. Pop · accompany a verse

Contemporary · Established beginner · 12 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 26.1 Close chord shapes | Exercise · Up through the inversions `inversions` | C major · right hand · Wait | 2 | Play one shape at a time. Find the nearest G chord from C. |
| 26.2 Four changes | Exercise · Four chords round and round `four-chords` | C major · both hands · Wait | 3 | Play C–G–Am–F. Left hand plays roots. |
| 26.3 One chord per bar | Pattern · `verse` | 4 bars · both hands · Timed 64 | 3 | Count four beats per change and sing a verse. |
| 26.4 An offbeat answer | Pattern · `offbeat` | 4 bars · both hands · Timed 64 | 3 | Listen to the offbeat, then leave room for the singer. |
| 26.5 Restart at Am | Prompt | Self | 1 | Start from Am without a lead-in. Try the loop in G another day. |

<a name="r27"></a>

### 27. Hanon — Even groups

Hanon · Established beginner · 8 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 27.1 Settle into C | Exercise · Five-finger pattern `five` | C major · right hand · Wait | 1 | Play the right hand quietly up and back. |
| 27.2 No. 1 · the opening skip | Exercise · Hanon No. 1 · The opening third `hanon-01` | C major · right hand · bar 1 · Wait | 2 | Take C and E with 1 and 2. Continue up to A, then back to E. |
| 27.3 No. 2 · a new direction | Exercise · Hanon No. 2 · Changing direction `hanon-02` | C major · right hand · bar 1 · Timed 32 | 2 | Begin with C and E again. This time go straight to A. Count four notes per beat. |
| 27.4 Sing through the change | Pattern · `crossing` | 3 bars · right hand · Timed 56 | 2 | Play the tune with G as the peak. Keep the thumb quiet. |
| 27.5 An ending of your own | Prompt | Self | 1 | Play C–E–F–G twice, then change the ending to lead home to C. |

<a name="r28"></a>

### 28. Hanon — A quiet left thumb

Hanon · Early intermediate · 7 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 28.1 No. 6 · left hand | Exercise · Hanon No. 6 · Returning to the upper note `hanon-06` | C major · left hand · bar 1 · Wait | 1 | Find the recurring A with the thumb. Let the lower notes move. |
| 28.2 No. 5 · move the return | Exercise · Hanon No. 5 · Alternating reaches `hanon-05` | C major · left hand · bar 1 · Wait | 1 | Let the upper note step down from A to G to F. |
| 28.3 No. 11 · change the approach | Exercise · Hanon No. 11 · Upper-finger alternation `hanon-11` | C major · left hand · bar 1 · Wait | 2 | Begin C–E–A with fingers 5–3–1. Keep counting as A alternates with G. |
| 28.4 A singing line above | Exercise · Alberti bass `alberti` | C major · left hand · bar 1 · Timed 48 | 2 | Keep C–G–E–G behind a hummed tune. Play two notes per click. |
| 28.5 Return without a lead-in | Prompt | Self | 1 | Recall the first group of No. 11, then play the accompaniment again. |

<a name="r29"></a>

### 29. Hanon — Turns against the pulse

Hanon · Intermediate · 8 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 29.1 No. 23 · two turns | Exercise · Hanon No. 23 · Repeated neighbouring turns `hanon-23` | C major · right hand · bar 1 · Wait | 2 | Play C–D–E–D twice with the right hand. Rest the left hand on your knee and tap each beat. |
| 29.2 No. 23 · align both hands | Exercise · Hanon No. 23 · Repeated neighbouring turns `hanon-23` | C major · both hands · bar 1 · Timed 32 | 2 | Bring the hands together an octave apart. Count four notes to each beat. |
| 29.3 No. 30 · change the pair | Exercise · Hanon No. 30 · Preparing the trill `hanon-30` | C major · right hand · bar 1 · Wait | 2 | Hear C and D alternate before the reach to A. Release as the hand moves to the upper pair. |
| 29.4 Put a turn in a tune | Prompt | Self | 2 | Tap four beats. Play C, D, E, C. On a second pass replace beat two with D–E–D–C in four equal parts. |

<a name="r30"></a>

### 30. Hanon — Across the thumb

Hanon · Early intermediate · 8 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 30.1 Find the new position | Exercise · Thumb under `thumb-three` | C major · under finger 3 · right hand · bar 1 · Wait | 1 | Play E with 3 and F with 1. Reverse the crossing. |
| 30.2 No. 33 · turn back | Exercise · Hanon No. 33 · Thumb under the third finger `hanon-33` | C major · right hand · bar 1 · Wait | 2 | Group six notes at a time. Cross onto F and immediately come back over the thumb. |
| 30.3 No. 38 · finish the octave | Exercise · Hanon No. 38 · Preparing the scales `hanon-38` | C major · right hand · bar 1 · Timed 36 | 2 | Play the rising scale in two groups of four. Finish with finger 5. |
| 30.4 No. 39 · keep going | Exercise · Hanon No. 39 · Major and minor scales `hanon-39` | C major · right hand · bar 1 · Wait | 1 | Now land on the upper C with the thumb, ready to continue. |
| 30.5 Make G sing | Pattern · `crossing` | 3 bars · right hand · Timed 60 | 2 | Shape the rising and falling line. Give G more weight than F. |

<a name="r31"></a>

### 31. Hanon — From a chord to a run

Hanon · Late intermediate · 9 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 31.1 Find the chord | Exercise · Up through the inversions `inversions` | C major · right hand · bar 1 · Wait | 1 | Play the first two shapes of C major. Say which note is at the bottom. |
| 31.2 Carry C up two octaves | Drill · Arpeggios `arpeggios` | C major · 2 octaves · 2 notes per beat · right hand · Timed 48 | 2 | Move the right hand towards the next C. Play two notes per click. |
| 31.3 No. 41 · across the keyboard | Exercise · Hanon No. 41 · Triad arpeggios `hanon-41` | C major · right hand · bar 1 · Wait | 2 | Follow C–E–G through each position. Move the arm with the hand. |
| 31.4 No. 42 · equal intervals | Exercise · Hanon No. 42 · Diminished-seventh arpeggios `hanon-42` | C major · right hand · bar 1 · Wait | 1 | Compare C–E♭–F♯–A with the major chord. Hear a minor third at every step. |
| 31.5 No. 43 · a dominant seventh | Exercise · Hanon No. 43 · Dominant-seventh arpeggios `hanon-43` | C major · right hand · bar 1 · Wait | 1 | Find B♭ in the broken C7 chord. Sing where it wants to go. |
| 31.6 Resolve to F | Prompt | Self | 2 | Play the first four notes of No. 43, then answer with F–A–C. Repeat with B♭ leading directly to A over a low F. |

<a name="r32"></a>

### 32. Hanon — Repeated notes and trills

Hanon · Late intermediate · 6 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 32.1 No. 45 · repeat on the way up | Exercise · Hanon No. 45 · Repeated notes in twos `hanon-45` | C major · right hand · bar 1 · Wait | 1 | Play C–D–D–E. Allow D to rise before the thumb repeats it. |
| 32.2 No. 44 · three on C | Exercise · Hanon No. 44 · Repeated notes in threes `hanon-44` | C major · right hand · bar 1 · Timed 36 | 1 | Use 3–2–1 on C, three attacks per beat. Keep the hand close. |
| 32.3 No. 47 · four on C | Exercise · Hanon No. 47 · Repeated notes in fours `hanon-47` | C major · right hand · bar 1 · Timed 32 | 1 | Try 4–3–2–1, four to the beat. Rest before starting again. |
| 32.4 No. 46 · two keys | Exercise · Hanon No. 46 · The trill `hanon-46` | C major · right hand · bar 1 · Wait | 1 | Alternate C and D with 1 and 2. End the group deliberately and let go. |
| 32.5 Decorate a melody | Prompt | Self | 2 | Play C–E–D–C in quarters. Replace beat three with D–E–D–E in sixteenths. Return to C on beat four. |

<a name="r33"></a>

### 33. Hanon — Two voices in thirds

Hanon · Specialist · 6 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 33.1 Prepare the two lines | Exercise · Thirds, three up and back `thirds` | C major · in place · right hand · bar 1 · Wait | 1 | In the right hand, hear C–D–E below E–F–G. Release whenever needed. |
| 33.2 No. 48 · short releases | Exercise · Hanon No. 48 · Wrist movement in double notes `hanon-48` | C major · right hand · bar 1 · Wait | 1 | Play the first C and E together, then release. Rest between small groups. |
| 33.3 No. 50 · moving pairs | Exercise · Hanon No. 50 · Preparing scales in thirds `hanon-50` | C major · right hand · bar 1 · Wait | 1 | Start with one pair at a time. Let the hand move sideways as the line rises. |
| 33.4 No. 52 · hear the scale | Exercise · Hanon No. 52 · Scales in thirds `hanon-52` | C major · right hand · bar 1 · Listen at 48 | 1 | Listen to the upper voice through the changes of fingering. Sing along. |
| 33.5 Shape an answer | Prompt | Self | 2 | Play E–F–G–F–E as a melody. Add C–D–E–D–C softly underneath, in the other hand if easier. |

<a name="r34"></a>

### 34. Hanon — A shaped tremolo

Hanon · Specialist · 4 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 34.1 No. 60 · hear the exchange | Exercise · Hanon No. 60 · The tremolo `hanon-60` | C major · right hand · bar 1 · Listen at 28 | 1 | Listen to the right hand. Notice the pair E and G alternating with C. |
| 34.2 One exchange | Prompt | Self | 1 | If comfortable, play E and G together once, then C. Release fully and rest. Repeat softly. |
| 34.3 A quiet ending | Prompt | Self | 2 | Try two brief exchanges, then settle on a held C. Repeat more softly or imagine the diminuendo. |

<a name="r35"></a>

### 35. Czerny · Eight measures, Op. 821 No. 1

Classical · Intermediate · 11 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 35.1 Find the octave | Piece · Czerny · Op. 821 No. 1 | right hand · bar 1 · Wait | 2 | Play E–G–F–G, then E–F–D–E. On beat three, release the lower C and travel up to the next C. |
| 35.2 Leave space | Piece · Czerny · Op. 821 No. 1 | left hand · bars 1–2 · Timed 44 | 2 | Count four beats. Release each left-hand interval into its rest. |
| 35.3 Join at the leap | Piece · Czerny · Op. 821 No. 1 | both hands · bars 1–2 · Timed 36 | 2 | Keep four right-hand notes to each beat. Start the jump as the left hand comes back in. |
| 35.4 Find a second entrance | Piece · Czerny · Op. 821 No. 1 | both hands · bars 7–8 · Wait | 2 | Begin with the descending line in bar seven. Find the last short C before you play. |
| 35.5 One short study | Piece · Czerny · Op. 821 No. 1 | both hands · bars 1–8 · Timed 32 | 3 | Try all eight bars at a comfortable pulse. If you lose your place, restart at bar seven. |

<a name="r36"></a>

### 36. Czerny · Triplets in D, Op. 599 No. 63

Classical · Early intermediate · 9 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 36.1 Hear D major | Drill · Scales `scales` | D major · 1 octave · 2 notes per beat · right hand · Wait | 2 | Play an octave slowly. Name both sharps on the way down. |
| 36.2 Turn at B | Piece · Czerny · Op. 599 No. 63 | right hand · bar 1 · Wait | 2 | Play D–E–F♯ and G–A–B. Come back down in two more groups of three. |
| 36.3 The returning A | Piece · Czerny · Op. 599 No. 63 | left hand · bars 1–2 · Timed 48 | 1 | Alternate each left-hand pair with a single A on the following beat. |
| 36.4 Change the contour | Piece · Czerny · Op. 599 No. 63 | both hands · bars 1–3 · Timed 40 | 3 | Keep three notes per beat as the repeated run gives way to D–F♯–E in bar three. |
| 36.5 Remember the change | Prompt | Self | 1 | Start at the last beat of bar two and sing into bar three. Try again without looking. |

<a name="r37"></a>

### 37. Burgmüller · Arabesque, Op. 100 No. 2

Classical · Early intermediate · 9 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 37.1 Find the five notes | Exercise · Five-finger pattern `five` | A minor · right hand · Wait | 1 | Play A to E and back. Listen to the C natural. |
| 37.2 Turn or climb | Piece · Burgmüller · Arabesque | right hand · bars 3–4 · Wait | 2 | Compare A–B–C–B–A with A–B–C–D–E. Release into the written rest. |
| 37.3 Follow the harmony | Piece · Burgmüller · Arabesque | left hand · bars 3–6 · Wait | 2 | Change the left-hand chord in bar five and return to A minor in bar six. |
| 37.4 Play the entrance | Piece · Burgmüller · Arabesque | both hands · bars 1–6 · Timed 40 | 3 | Count two beats per bar through the introduction, then let the melody take over. |
| 37.5 Recall the two endings | Prompt | Self | 1 | Sing both shapes from memory. Use the first as a question and the second as its answer. |

<a name="r38"></a>

### 38. Schmitt-style preparation · A sustained voice

Classical · Early intermediate · 7 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 38.1 Separate the parts | Exercise · One hand holds, the other moves `hold-move` | C major · both hands · Wait | 2 | Sustain the long note while the other hand plays. Leave the pedal up. |
| 38.2 Keep C sounding | Exercise · One finger holds, four play `hold-one` | C major · hold thumb · right hand · bar 1 · Wait | 1 | If comfortable, hold C lightly with the right thumb. Play the other notes with a small movement, then let go. |
| 38.3 Reverse the roles | Exercise · One hand holds, the other moves `hold-move` | C major · both hands · Timed 48 | 2 | Play the two parts again. Bring out whichever hand is moving. |
| 38.4 Make a short phrase | Prompt | Self | 2 | Hold a low C with the left hand. Play E–F–G–E above it. Let the melody fade as C continues. |

<a name="r39"></a>

### 39. Bach-style imitation · Two entrances

Classical · Intermediate · 7 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 39.1 Learn the idea | Prompt | Self | 1 | Play C–D–E–G on four beats. Answer it an octave lower with the left hand. |
| 39.2 Overlap the entries | Pattern · `answer` | 4 bars · both hands · Wait | 2 | The right hand begins. In bar two the left hand answers below the longer right-hand notes. |
| 39.3 Bring out the answer | Pattern · `answer` | 4 bars · both hands · Timed 48 | 2 | Count four and lean gently towards the entering voice. Let the other part recede. |
| 39.4 Imitate a new subject | Prompt | Self | 2 | Change the opening to G–E–D–C. Hold the final C as the left hand begins its answer an octave lower. |

<a name="r40"></a>

### 40. Bartók-inspired study · Changing accents

Classical · Intermediate · 7 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 40.1 Find the steady part | Exercise · Two notes against one `two-to-one` | C major · both hands · Wait | 1 | Count the slower hand aloud and place two notes inside each beat. |
| 40.2 Clap the pattern | Prompt | Self | 1 | Count eight equal pulses. Clap on 1, 4 and 7. Repeat with claps on 1, 3 and 6. |
| 40.3 Find the new accents | Pattern · `groups` | 2 bars · both hands · Wait | 2 | Gently stress each right-hand C. Group the eighths 3+3+2, then 2+3+3. |
| 40.4 Make the switch | Pattern · `groups` | 2 bars · both hands · Timed 48 | 2 | Keep the left-hand quarters even across the bar line. Shift only the right-hand emphasis. |
| 40.5 Invent a third bar | Prompt | Self | 1 | Keep the same bass and try 3+2+3. Return to the first pattern without a pause. |

<a name="r41"></a>

### 41. Play by ear · answer a phrase

Contemporary · Early beginner · 8 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 41.1 Sing the call | Pattern · `three` | 2 bars · right hand · Wait | 2 | Listen and sing C–D–E–D, then E–D–C and a rest. Now play it. |
| 41.2 Echo two bars | Echo · Listen and play back `playback` | Step 1 · C major · one hand · 2 bars hidden · Wait | 2 | Listen, sing the shape and play it back. Reveal the notes to compare. |
| 41.3 Invent an answer | Prompt | Self | 2 | Play the three-note call again and answer it for two bars using C, D and E. Land on C. |
| 41.4 Keep the idea | Prompt | Self | 2 | Start your answer on a different note, or add a low C on beat one. Play it again from memory. |

<a name="r42"></a>

### 42. Rock · a steady eighth-note bass

Contemporary · Established beginner · 10 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 42.1 Hear the changes | Pattern · `verse` | 4 bars · both hands · Wait | 2 | Play C, G, Am and F. Count four for each chord. |
| 42.2 Drive the verse | Pattern · `rock-pulse` | 4 bars · left hand · Timed 56 | 3 | Count one and two and three and four and. Play eight short bass notes per bar. |
| 42.3 Add two and four | Pattern · `rock-backbeat` | 4 bars · both hands · Timed 56 | 3 | Add open fifths on beats two and four. Sing the verse above them. |
| 42.4 Change the texture | Prompt | Self | 2 | Alternate a held-chord verse with the repeated bass for the chorus. |

<a name="r43"></a>

### 43. Jazz · guide tones through a ii–V–I

Contemporary · Early intermediate · 12 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 43.1 Hear the moving voice | Pattern · `jazz-pairs` | 3 bars · right hand · Wait | 2 | Listen and play F–C, F–B, then E–B as pairs. |
| 43.2 Add the roots | Pattern · `jazz-roots` | 3 bars · both hands · Wait | 3 | Put D, G and C under the pairs. Keep the shared finger close to the key. |
| 43.3 Answer off the beat | Pattern · `jazz-comp` | 3 bars · both hands · Timed 60 | 3 | Hold the bass. Play each pair on one and the ‘and’ of two. |
| 43.4 Accompany a voice | Prompt | Self | 3 | Hum a three-bar line over Dm7, G7 and Cmaj7. Put the chord answers into the gaps. |
| 43.5 Recall the changes | Prompt | Self | 1 | Move both hands one octave and play from memory. End on Cmaj7. |

<a name="r44"></a>

### 44. Jazz · ninths and a short solo

Contemporary · Intermediate · 10 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 44.1 Hear the pairs | Pattern · `jazz-roots` | 3 bars · both hands · Wait | 2 | Play the guide tones over D, G and C. Sing the upper line. |
| 44.2 Find the ninth | Pattern · `jazz-ninths` | 3 bars · both hands · Wait | 3 | Listen for E over Dm7, A over G7 and D over Cmaj7. Sing those notes as you play. |
| 44.3 Anticipate the beat | Pattern · `jazz-answer` | 3 bars · both hands · Timed 54 | 3 | Play the ninth chords on the ‘and’ of one and on four. Leave space for the solo. |
| 44.4 Answer the chords | Prompt | Self | 2 | Keep D, G, C in the bass. Improvise a bar each around E, A and D. End by resolving D to C. |

<a name="r45"></a>

### 45. Blues · shuffle through twelve bars

Contemporary · Intermediate · 12 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 45.1 Clap the shuffle | Pattern · `blues-shuffle` | 2 bars · left hand · Timed 56 | 2 | Listen and clap the long–short pairs. Echo the bass with the left hand. |
| 45.2 Find bars five and nine | Pattern · `blues-roots` | 12 bars · left hand · Timed 64 | 3 | Play the root of each chord for four beats. Say the bar numbers. |
| 45.3 Hear a call in C | Pattern · `blues-call` | 2 bars · right hand · Wait | 1 | Listen and echo the two bars with your right hand. |
| 45.4 Answer for two bars | Prompt | Self | 3 | Repeat the call and invent two bars from C, E♭, F, G and B♭. Leave a breath in your answer. |
| 45.5 Turn around | Pattern · `blues-turn` | 12 bars · both hands · Timed 54 | 2 | Play the shuffle with short chords on beats two and four. Use G7 in bar 12 to lead back to C7. |
| 45.6 Finish the chorus | Pattern · `blues-end` | 12 bars · both hands · Timed 54 | 1 | This time finish on C7 and hold it for the last bar. |

<a name="r46"></a>

### 46. Boogie · walking eight to the bar

Contemporary · Intermediate · 10 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 46.1 Set the shuffle | Pattern · `blues-shuffle` | 2 bars · left hand · Timed 52 | 2 | Tap the long–short feel, then play it on C and its fifth and sixth. |
| 46.2 Walk up and back | Pattern · `boogie-walk` | 4 bars · left hand · Timed 48 | 3 | Play C–E–G–A–B flat–A–G–E. Move the figure to F, G and back to C. |
| 46.3 Play over the walk | Pattern · `boogie-band` | 4 bars · both hands · Timed 48 | 3 | Place the right-hand pairs on beats two and four while the bass keeps moving. |
| 46.4 Extend the pattern | Prompt | Self | 2 | Use the walk for four bars on C7 and two on F7, then return to C7. Leave a bar free of right-hand chords. |

<a name="r47"></a>

### 47. Gospel · leave room for the singer

Contemporary · Early intermediate · 10 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 47.1 Sing the phrase | Pattern · `gospel-line` | 2 bars · right hand · Wait | 2 | Listen, sing and play the line. Breathe on beats three and four of bar two. |
| 47.2 Play under the line | Pattern · `gospel-support` | 4 bars · both hands · Timed 56 | 3 | Play C–F–C, then G7–C. Sing the line over the first two bars. |
| 47.3 Fill the breath | Pattern · `gospel-fill` | 4 bars · both hands · Timed 56 | 3 | Answer on E and G at the end of bar two. Return to the chords on time. |
| 47.4 Accompany a new phrase | Prompt | Self | 2 | Sing a different line and move the reply into your new breathing space. End with G7–C. |

<a name="r48"></a>

### 48. Soul · let the suspension resolve

Contemporary · Established beginner · 8 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 48.1 Sing the release | Pattern · `soul-sus` | 2 bars · right hand · Wait | 3 | Hold each chord for two beats. Sing F–E on C, then B flat–A on F. |
| 48.2 Answer the bass | Pattern · `soul-bass` | 2 bars · both hands · Timed 56 | 3 | Alternate the root and fifth on beats one and three. Let the fourth settle to the third on three. |
| 48.3 Follow a voice | Prompt | Self | 2 | Sing a two-bar line. Delay one resolution until the singer pauses, then repeat the original version. |

<a name="r49"></a>

### 49. R&B and funk · short chord accents

Contemporary · Intermediate · 10 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 49.1 Hear the spaces | Pattern · `funk-eight` | 2 bars · right hand · Timed 56 | 2 | Listen, then repeat the same three notes on one, the ‘and’ of two and the ‘and’ of four. |
| 49.2 Add a late accent | Pattern · `funk-sixteen` | 2 bars · right hand · Timed 52 | 3 | Count ‘three e and a’. Place the extra chord on ‘a’ and keep beat four empty. |
| 49.3 Lock in the bass | Pattern · `funk-bass` | 2 bars · both hands · Timed 52 | 3 | Add C on one and G on three under the short chords. |
| 49.4 Make room for a line | Prompt | Self | 2 | Keep the bass for four bars. Sing a short line and leave out one accent to make space for it. |

<a name="r50"></a>

### 50. Film piano · melody over an ostinato

Contemporary · Early intermediate · 10 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 50.1 Quiet eighths | Pattern · `film-bass` | 4 bars · left hand · Timed 52 | 2 | Play C–G–E–G twice in each bar. Sing G–A–G–E, one note per bar. |
| 50.2 Bring out the tune | Pattern · `film-theme` | 4 bars · both hands · Timed 52 | 2 | Hold each melody note for four beats over the repeated figure. |
| 50.3 Move the high point | Prompt | Self | 3 | Repeat the phrase. Shape it toward the final E this time. Compare the two versions by ear. |
| 50.4 Change the harmony | Pattern · `film-change` | 4 bars · both hands · Timed 52 | 3 | In bar two change to F–C–A–C under the long A. Return to C for the last two bars. |

<a name="r51"></a>

### 51. Game piano · a seamless loop

Contemporary · Early intermediate · 8 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 51.1 Learn the repeating figure | Pattern · `game-loop` | 4 bars · right hand · Timed 52 | 3 | Play A–E–C–E twice. Follow the same shape over F, C and G. |
| 51.2 Add the bass | Pattern · `game-theme` | 4 bars · both hands · Timed 52 | 3 | Play the root and fifth under each bar. Prepare the first A as you finish the last D. |
| 51.3 Change the second pass | Prompt | Self | 2 | Loop the four bars twice. Omit the bass on the first pass, then bring it back on the downbeat. |

<a name="r52"></a>

### 52. Ragtime · bass travel and syncopation

Contemporary · Intermediate · 10 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 52.1 Find the bass beats | Pattern · `rag-pulse` | 2 bars · left hand · Timed 64 | 2 | Listen, then play C on one and G on three. Count all four beats. |
| 52.2 Add a close chord | Pattern · `rag-bass` | 2 bars · left hand · Timed 60 | 2 | Play E and G together on two and four, returning to the bass between chords. |
| 52.3 Hold across beat three | Pattern · `rag-tie` | 2 bars · both hands · Timed 52 | 3 | Tap the upper rhythm first. Hold the ‘and’ of two over the bass on three. |
| 52.4 Restore the melody | Pattern · `rag-tune` | 2 bars · both hands · Timed 52 | 3 | Play the two-bar tune. Let the right hand travel over the same steady bass. |

<a name="r53"></a>

### 53. Stride · bass to chord across the keys

Contemporary · Late intermediate · 10 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 53.1 Start close | Pattern · `rag-bass` | 2 bars · left hand · Timed 56 | 2 | Play C, then E and G together. Follow low G with the same chord. |
| 53.2 Widen the trip | Pattern · `stride-bass` | 4 bars · left hand · Timed 44 | 3 | Play root, chord, fifth, chord over C, F, G7 and C. Look at the next landing as you release. |
| 53.3 Bring out the tune | Pattern · `stride-line` | 4 bars · both hands · Timed 44 | 3 | Add a short right-hand call on beats one and three above the jumps. |
| 53.4 Move the answer | Prompt | Self | 2 | Repeat the four bars with a new melody. Place its second note between beats three and four. |

<a name="r54"></a>

### 54. Afro-Cuban piano · 3–2 son clave

Contemporary · Late intermediate · 10 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 54.1 Clap the two sides | Pattern · `son-clave` | 2 bars · left hand · Timed 64 | 2 | Listen and clap one, the ‘and’ of two, four. In bar two clap beats two and three. Play it on C. |
| 54.2 Echo a guajeo | Pattern · `son-guajeo` | 2 bars · right hand · Timed 64 | 3 | Listen, then echo this repeating piano figure. The first bar starts off the beat and the second starts on one. |
| 54.3 Drop out and return | Pattern · `son-return` | 6 bars · both hands · Timed 56 | 3 | Keep the left-hand clave going. Leave the right hand out for bars 3–4 and bring it back in bar 5. |
| 54.4 Play one cycle | Pattern · `son-together` | 2 bars · both hands · Timed 64 | 2 | Play both parts, then repeat the cycle from memory. |

<a name="r55"></a>

### 55. Brazilian piano · bossa nova accompaniment

Contemporary · Intermediate · 10 min

| Step shown | Source | Setup | Min | Task |
| --- | --- | --- | ---: | --- |
| 55.1 Root and fifth | Pattern · `bossa-bass` | 4 bars · left hand · Timed 68 | 2 | Play C and G on beats one and three. Change to F and C in bar three. |
| 55.2 Hear the guitar rhythm | Pattern · `bossa-chords` | 4 bars · right hand · Timed 60 | 3 | Listen to the upper part and tap it. Change chord after two bars. |
| 55.3 Combine the parts | Pattern · `bossa-together` | 4 bars · both hands · Timed 60 | 3 | Place the chords lightly above the bass and let the last offbeat breathe. |
| 55.4 Support a melody | Prompt | Self | 2 | Sing over two bars each of Cmaj7 and Fmaj7. Return to Cmaj7 to finish. |

## Source and scope

The [1.0.42 release](https://github.com/Saphyiere/Playground/releases/tag/prima-1.0.42) is the reference. This list covers its 55 supplied definitions, including repeated appearances of the same music. A player’s starred order, removed defaults, selected RCM templates, personal copies, accepted Claude proposals and saved progress can change what appears on a device. This is an inventory of the shipped material. It leaves those records untouched.

- [Built-in order and initial settings](https://github.com/Saphyiere/Playground/blob/b6c70cfe9059453c9d34d7f326bb95c1490b6d68/Music/src/Prima.UI/Routines/Lessons.cs) with the [daily](https://github.com/Saphyiere/Playground/blob/b6c70cfe9059453c9d34d7f326bb95c1490b6d68/Music/src/Prima.UI/Routines/DailyLessons.cs), [preparation and technique](https://github.com/Saphyiere/Playground/blob/b6c70cfe9059453c9d34d7f326bb95c1490b6d68/Music/src/Prima.UI/Routines/FocusLessons.cs), [Hanon](https://github.com/Saphyiere/Playground/blob/b6c70cfe9059453c9d34d7f326bb95c1490b6d68/Music/src/Prima.UI/Routines/HanonLessons.cs), [classical](https://github.com/Saphyiere/Playground/blob/b6c70cfe9059453c9d34d7f326bb95c1490b6d68/Music/src/Prima.UI/Routines/ClassicalLessons.cs) and [contemporary](https://github.com/Saphyiere/Playground/blob/b6c70cfe9059453c9d34d7f326bb95c1490b6d68/Music/src/Prima.UI/Routines/ContemporaryLessons.cs) definitions.
- [Exercise names](https://github.com/Saphyiere/Playground/blob/b6c70cfe9059453c9d34d7f326bb95c1490b6d68/Music/src/Prima.Core/Generation/Exercises.cs), [Hanon](https://github.com/Saphyiere/Playground/blob/b6c70cfe9059453c9d34d7f326bb95c1490b6d68/Music/src/Prima.Core/Generation/Hanon.cs), [variations](https://github.com/Saphyiere/Playground/blob/b6c70cfe9059453c9d34d7f326bb95c1490b6d68/Music/src/Prima.Core/Generation/ExerciseFamilies.cs), [echo generation](https://github.com/Saphyiere/Playground/blob/b6c70cfe9059453c9d34d7f326bb95c1490b6d68/Music/src/Prima.Core/Generation/Drills.cs) and the [music written for the routines](https://github.com/Saphyiere/Playground/blob/b6c70cfe9059453c9d34d7f326bb95c1490b6d68/Music/src/Prima.Core/Routines/LessonMusic.cs).
- [How the app chose a player](https://github.com/Saphyiere/Playground/blob/b6c70cfe9059453c9d34d7f326bb95c1490b6d68/Music/src/Prima.UI/Routines/RoutineService.cs), [the routine screen](https://github.com/Saphyiere/Playground/blob/b6c70cfe9059453c9d34d7f326bb95c1490b6d68/Music/src/Prima.UI/Pages/RoutinePlay.razor), [what the + button added](https://github.com/Saphyiere/Playground/blob/b6c70cfe9059453c9d34d7f326bb95c1490b6d68/Music/src/Prima.UI/Routines/OwnRoutines.cs) and the [ordinary ear drill](https://github.com/Saphyiere/Playground/blob/b6c70cfe9059453c9d34d7f326bb95c1490b6d68/Music/src/Prima.UI/Pages/PlaybackPractice.razor).
- [Original standard routines](https://github.com/Saphyiere/Playground/blob/b6c70cfe9059453c9d34d7f326bb95c1490b6d68/Music/src/Prima.Core/Routines/StandardRoutines.cs), [saved routine migration](https://github.com/Saphyiere/Playground/blob/b6c70cfe9059453c9d34d7f326bb95c1490b6d68/Music/src/Prima.UI/Storage/PrimaStore.Routines.cs), [which routines appeared on each tab](https://github.com/Saphyiere/Playground/blob/b6c70cfe9059453c9d34d7f326bb95c1490b6d68/Music/src/Prima.UI/Pages/RoutineLibrary.razor) and [the catalogue and transformations offered to Claude](https://github.com/Saphyiere/Playground/blob/b6c70cfe9059453c9d34d7f326bb95c1490b6d68/Music/src/Prima.Core/Routines/RoutineCompiler.cs).
