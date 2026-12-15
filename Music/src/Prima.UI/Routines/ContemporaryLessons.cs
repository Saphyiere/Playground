using static Prima.Core.Generation.HandUse;
using static Prima.UI.Routines.Lessons;

namespace Prima.UI.Routines;

/// <summary>Short original models for listening and playing. Creative responses stay outside exact-note scoring.</summary>
public static class ContemporaryLessons
{
    public static void Register(Lessons.RegisterLesson Add)
    {
        const string group = "Contemporary";

        Add("ear-answer", group, Early, "Play by ear · answer a phrase",
            "Echo a short idea and invent an ending that sounds related.", "Find C, D and E and keep a four-beat pulse.",
            Model("three", 2, "Sing the call", "Listen and sing C–D–E–D, then E–D–C and a rest. Now play it.", "Leave beat four silent at the end.", "Echo just C–D–E."),
            Echo(2),
            Reflect(2, "Invent an answer", "Play the three-note call again and answer it for two bars using C, D and E. Land on C.", "Does the answer start on time and keep some of the call’s rhythm?", "Repeat the first bar and change just the ending."),
            Reflect(2, "Keep the idea", "Start your answer on a different note, or add a low C on beat one. Play it again from memory.", "Can you sing back the ending you made?", "Sing it over one held C."));

        Add("rock", group, Basic, "Rock · a steady eighth-note bass",
            "Keep eighths even through a four-chord verse and place short chords on the backbeat.", "Play one bass note with an open fifth above it.",
            Model("verse", 2, "Hear the changes", "Play C, G, Am and F. Count four for each chord.", "Hear the change into A minor.", "Sing the four bass notes.", Together),
            Model("rock-pulse", 3, "Drive the verse", "Count one and two and three and four and. Play eight short bass notes per bar.", "Keep the last note as steady as the first.", "Use quarter notes.", Left, 56),
            Model("rock-backbeat", 3, "Add two and four", "Add open fifths on beats two and four. Sing the verse above them.", "Hear a clear space after each fifth.", "Tap the right hand first.", Together, 56),
            Reflect(2, "Change the texture", "Alternate a held-chord verse with the repeated bass for the chorus.", "Can you keep the same tempo at the change?", "Try one bar each on C."));

        Add("jazz", group, Developing, "Jazz · guide tones through a ii–V–I",
            "Hear how two notes connect Dm7, G7 and Cmaj7.", "Play a two-note chord while the other hand holds one bass note.",
            Model("jazz-pairs", 2, "Hear the moving voice", "Listen and play F–C, F–B, then E–B as pairs.", "C falls to B, then F falls to E.", "Sing one line at a time."),
            Model("jazz-roots", 3, "Add the roots", "Put D, G and C under the pairs. Keep the shared finger close to the key.", "Hear the change from G7 to Cmaj7.", "Say the bass notes over the pairs.", Together),
            Model("jazz-comp", 3, "Answer off the beat", "Hold the bass. Play each pair on one and the ‘and’ of two.", "Let the offbeat lead to the next bar.", "Tap the rhythm on your knees.", Together, 60),
            Reflect(3, "Accompany a voice", "Hum a three-bar line over Dm7, G7 and Cmaj7. Put the chord answers into the gaps.", "Can you hear the tune all the way through?", "Use one chord per bar."),
            Reflect(1, "Recall the changes", "Move both hands one octave and play from memory. End on Cmaj7.", "Did you hear the two half-step moves again?", "Sing C–B–B and F–F–E."));

        Add("jazz-colors", group, Middle, "Jazz · ninths and a short solo",
            "Bring out the ninth over each chord of a ii–V–I and echo it in a solo.", "Find the thirds and sevenths of Dm7, G7 and Cmaj7.",
            Model("jazz-roots", 2, "Hear the pairs", "Play the guide tones over D, G and C. Sing the upper line.", "Listen for C moving down to B.", "Hold F as you sing C–B.", Together),
            Model("jazz-ninths", 3, "Find the ninth", "Listen for E over Dm7, A over G7 and D over Cmaj7. Sing those notes as you play.", "Which chord has its ninth on top?", "Play just the root and ninth.", Together),
            Model("jazz-answer", 3, "Anticipate the beat", "Play the ninth chords on the ‘and’ of one and on four. Leave space for the solo.", "Let the bass mark each new bar.", "Tap the rhythm over each bass note.", Together, 54),
            Reflect(2, "Answer the chords", "Keep D, G, C in the bass. Improvise a bar each around E, A and D. End by resolving D to C.", "Does your rhythm connect the three bars?", "Sing two notes per chord."));

        Add("blues", group, Middle, "Blues · shuffle through twelve bars",
            "Keep a shuffle moving through the changes and choose a turnaround or a final ending.", "Count four beats and alternate bass notes steadily.",
            Model("blues-shuffle", 2, "Clap the shuffle", "Listen and clap the long–short pairs. Echo the bass with the left hand.", "The short note lands on the third part of a triplet.", "Tap three equal parts and leave out the middle one.", Left, 56),
            Model("blues-roots", 3, "Find bars five and nine", "Play the root of each chord for four beats. Say the bar numbers.", "F arrives in bar 5 and G in bar 9. Bar 12 leads home.", "Speak C for four bars, F for two and C for two before adding the last four.", Left, 64),
            Model("blues-call", 1, "Hear a call in C", "Listen and echo the two bars with your right hand.", "Hear E♭ and B♭ against C.", "Sing the first four notes."),
            Reflect(3, "Answer for two bars", "Repeat the call and invent two bars from C, E♭, F, G and B♭. Leave a breath in your answer.", "Enter on time and keep the long–short feel.", "Use C and E♭ only."),
            Model("blues-turn", 2, "Turn around", "Play the shuffle with short chords on beats two and four. Use G7 in bar 12 to lead back to C7.", "Can you find bar one without a pause?", "Play one bass note per bar.", Together, 54),
            Model("blues-end", 1, "Finish the chorus", "This time finish on C7 and hold it for the last bar.", "Does the last chord sound settled?", "Try bars 9–12 by ear first.", Together, 54));

        Add("boogie", group, Middle, "Boogie · walking eight to the bar",
            "Carry a shuffled bass figure through C7, F7 and G7.", "Count long–short pairs and release each bass note before moving.",
            Model("blues-shuffle", 2, "Set the shuffle", "Tap the long–short feel, then play it on C and its fifth and sixth.", "Hear four beats under eight notes.", "Tap on a single C.", Left, 52),
            Model("boogie-walk", 3, "Walk up and back", "Play C–E–G–A–B flat–A–G–E. Move the figure to F, G and back to C.", "Land the flat seventh on beat three.", "Use one bar on C.", Left, 48),
            Model("boogie-band", 3, "Play over the walk", "Place the right-hand pairs on beats two and four while the bass keeps moving.", "Both hands arrive together on the long note.", "Play only beat two with the right hand.", Together, 48),
            Reflect(2, "Extend the pattern", "Use the walk for four bars on C7 and two on F7, then return to C7. Leave a bar free of right-hand chords.", "Does the return land in time?", "Hum the right hand over the bass."));

        Add("gospel", group, Developing, "Gospel · leave room for the singer",
            "Support a sung line and reply in its rests.", "Move between C, F and G7 with one bass note under a chord.",
            Model("gospel-line", 2, "Sing the phrase", "Listen, sing and play the line. Breathe on beats three and four of bar two.", "Keep a full two beats of space.", "Sing only the second bar."),
            Model("gospel-support", 3, "Play under the line", "Play C–F–C, then G7–C. Sing the line over the first two bars.", "Keep the chords softer than the voice.", "Sing over the bass notes alone.", Together, 56),
            Model("gospel-fill", 3, "Fill the breath", "Answer on E and G at the end of bar two. Return to the chords on time.", "Finish the response before the next vocal entry.", "Tap the two answer beats.", Together, 56),
            Reflect(2, "Accompany a new phrase", "Sing a different line and move the reply into your new breathing space. End with G7–C.", "Did the piano leave the next word clear?", "Use a one-note reply."));

        Add("soul", group, Basic, "Soul · let the suspension resolve",
            "Give a singer room over two slow chord changes.", "Hold two common notes while another finger moves down a step.",
            Model("soul-sus", 3, "Sing the release", "Hold each chord for two beats. Sing F–E on C, then B flat–A on F.", "Only one voice changes in each bar.", "Play just the moving line."),
            Model("soul-bass", 3, "Answer the bass", "Alternate the root and fifth on beats one and three. Let the fourth settle to the third on three.", "Keep the resolution quieter.", "Play one bass note per bar.", Together, 56),
            Reflect(2, "Follow a voice", "Sing a two-bar line. Delay one resolution until the singer pauses, then repeat the original version.", "Which timing gives the line more space?", "Sing over held bass notes."));

        Add("funk", group, Middle, "R&B and funk · short chord accents",
            "Fit short chord attacks around a steady bass without rushing the rests.", "Count four subdivisions to a beat and release a triad cleanly.",
            Model("funk-eight", 2, "Hear the spaces", "Listen, then repeat the same three notes on one, the ‘and’ of two and the ‘and’ of four.", "Release before the next chord.", "Tap the attacks on one key.", Right, 56),
            Model("funk-sixteen", 3, "Add a late accent", "Count ‘three e and a’. Place the extra chord on ‘a’ and keep beat four empty.", "Can you hear the space before the last offbeat?", "Speak the count before playing.", Right, 52),
            Model("funk-bass", 3, "Lock in the bass", "Add C on one and G on three under the short chords.", "The late accent leaves the bass in place.", "Tap the bass against the right hand.", Together, 52),
            Reflect(2, "Make room for a line", "Keep the bass for four bars. Sing a short line and leave out one accent to make space for it.", "Can you bring back the original pattern on beat one?", "Keep just the first and last chord attacks."));

        Add("film", group, Developing, "Film piano · melody over an ostinato",
            "Keep a recurring figure quiet while shaping a long melody above it.", "Play an even broken chord under a sustained note.",
            Model("film-bass", 2, "Quiet eighths", "Play C–G–E–G twice in each bar. Sing G–A–G–E, one note per bar.", "Keep each returning G quiet.", "Sing over a held C.", Left, 52),
            Model("film-theme", 2, "Bring out the tune", "Hold each melody note for four beats over the repeated figure.", "Let A be the high point.", "Hum the tune over the left hand.", Together, 52),
            Reflect(3, "Move the high point", "Repeat the phrase. Shape it toward the final E this time. Compare the two versions by ear.", "Could a listener hum the line you meant to bring out?", "Shape just the right hand."),
            Model("film-change", 3, "Change the harmony", "In bar two change to F–C–A–C under the long A. Return to C for the last two bars.", "Does the tune stay clear through both changes?", "Block each bass shape before unfolding it.", Together, 52));

        Add("game-loop", group, Developing, "Game piano · a seamless loop",
            "Keep a repeating pattern going across the end of a four-bar loop.", "Read short groups of eighths and find Am, F, C and G.",
            Model("game-loop", 3, "Learn the repeating figure", "Play A–E–C–E twice. Follow the same shape over F, C and G.", "Hear two groups of four in every bar.", "Use only the first four notes.", Right, 52),
            Model("game-theme", 3, "Add the bass", "Play the root and fifth under each bar. Prepare the first A as you finish the last D.", "Can you hear the return to A minor without a pause?", "Hold one bass note through each bar.", Together, 52),
            Reflect(2, "Change the second pass", "Loop the four bars twice. Omit the bass on the first pass, then bring it back on the downbeat.", "Could someone tell where the loop restarts from a gap?", "Loop only the last bar into the first."));

        Add("ragtime", group, Middle, "Ragtime · bass travel and syncopation",
            "Keep four steady left-hand beats under a tied right-hand melody.", "Move the left hand from a bass note to a nearby two-note chord.",
            Model("rag-pulse", 2, "Find the bass beats", "Listen, then play C on one and G on three. Count all four beats.", "Give the rests their full length.", "Tap on one and three.", Left, 64),
            Model("rag-bass", 2, "Add a close chord", "Play E and G together on two and four, returning to the bass between chords.", "Land without slowing down.", "Rehearse the move from low G without sound.", Left, 60),
            Model("rag-tie", 3, "Hold across beat three", "Tap the upper rhythm first. Hold the ‘and’ of two over the bass on three.", "Only the left hand strikes on three.", "Count the eighths aloud.", Together, 52),
            Model("rag-tune", 3, "Restore the melody", "Play the two-bar tune. Let the right hand travel over the same steady bass.", "Keep the tie intact on the way to the final C.", "Rehearse the right hand alone.", Together, 52));

        Add("stride", group, Fluent, "Stride · bass to chord across the keys",
            "Alternate bass and chord through a four-bar cadence without breaking the beat.", "Land a close chord on two and four. Release before each jump.",
            Model("rag-bass", 2, "Start close", "Play C, then E and G together. Follow low G with the same chord.", "Keep quarters equal.", "Practice landing silently.", Left, 56),
            Model("stride-bass", 3, "Widen the trip", "Play root, chord, fifth, chord over C, F, G7 and C. Look at the next landing as you release.", "Can the middle chord stay light?", "Move the low C up an octave.", Left, 44),
            Model("stride-line", 3, "Bring out the tune", "Add a short right-hand call on beats one and three above the jumps.", "Listen for the top C at the return.", "Sing the line while playing the left hand.", Together, 44),
            Reflect(2, "Move the answer", "Repeat the four bars with a new melody. Place its second note between beats three and four.", "Does the left hand keep four even beats?", "Try it on the close pattern."));

        Add("son", group, Fluent, "Afro-Cuban piano · 3–2 son clave",
            "Fit a two-bar piano figure to the three side and the two side of son clave.", "Count eighths across a bar line and play two different rhythms together.",
            Model("son-clave", 2, "Clap the two sides", "Listen and clap one, the ‘and’ of two, four. In bar two clap beats two and three. Play it on C.", "Hear the space before the pair.", "Tap one side at a time.", Left, 64),
            Model("son-guajeo", 3, "Echo a guajeo", "Listen, then echo this repeating piano figure. The first bar starts off the beat and the second starts on one.", "Keep the two entrances distinct.", "Tap before adding the notes.", Right, 64),
            Model("son-return", 3, "Drop out and return", "Keep the left-hand clave going. Leave the right hand out for bars 3–4 and bring it back in bar 5.", "Re-enter on the ‘and’ of one on the three side.", "Sing the figure during the gap.", Together, 56),
            Model("son-together", 2, "Play one cycle", "Play both parts, then repeat the cycle from memory.", "Do you hear the same three side each time?", "Clap the clave over the example.", Together, 64));

        Add("bossa", group, Middle, "Brazilian piano · bossa nova accompaniment",
            "Keep a soft bass pulse under a syncopated two-bar chord rhythm.", "Alternate a root and fifth while placing right-hand chords between beats.",
            Model("bossa-bass", 2, "Root and fifth", "Play C and G on beats one and three. Change to F and C in bar three.", "Let each bass note carry two beats.", "Play just the first note of each bar.", Left, 68),
            Model("bossa-chords", 3, "Hear the guitar rhythm", "Listen to the upper part and tap it. Change chord after two bars.", "In the second bar feel beat two and the ‘and’ of three.", "Tap on one key first.", Right, 60),
            Model("bossa-together", 3, "Combine the parts", "Place the chords lightly above the bass and let the last offbeat breathe.", "Keep the bass steady as Cmaj7 changes to Fmaj7.", "Hum the bass under the chord rhythm.", Together, 60),
            Reflect(2, "Support a melody", "Sing over two bars each of Cmaj7 and Fmaj7. Return to Cmaj7 to finish.", "Can you hear both the voice and the steady bass?", "Sing over the bass alone."));
    }
}
