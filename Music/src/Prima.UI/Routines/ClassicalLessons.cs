using static Prima.Core.Generation.HandUse;
using static Prima.UI.Routines.Lessons;

namespace Prima.UI.Routines;

public static class ClassicalLessons
{
    public static void Register(Lessons.RegisterLesson Add)
    {
        const string shortStudy = "pdmx-QmQWr1UengcgoHx2v2AWwUytQY3KhwxvBRp3TZtvYNhqfy";

        Add("czerny-821-1", "Classical", Middle, "Czerny · Eight measures, Op. 821 No. 1",
            "Keep the right hand moving in groups of four as the left hand plays and releases.", "Read sixteenths and travel an octave between single notes.",
            Piece(shortStudy, 1, 1, 2, "Find the octave", "Play E–G–F–G, then E–F–D–E. On beat three, release the lower C and travel up to the next C.",
                "Does the jump interrupt the four-note group?", "Land silently on the high C and wait.", Right),
            Piece(shortStudy, 1, 2, 2, "Leave space", "Count four beats. Release each left-hand interval into its rest.",
                "Hear the second and fourth beats in silence.", "Tap the attacks on beats one and three.", Left, 44),
            Piece(shortStudy, 1, 2, 2, "Join at the leap", "Keep four right-hand notes to each beat. Start the jump as the left hand comes back in.",
                "Does the third beat stay light?", "Play one right-hand note per beat with the intervals.", tempo: 36),
            Piece(shortStudy, 7, 8, 2, "Find a second entrance", "Begin with the descending line in bar seven. Find the last short C before you play.",
                "Can you hear the silence after the ending?", "Learn the last bar on its own."),
            Piece(shortStudy, 1, 8, 3, "One short study", "Try all eight bars at a comfortable pulse. If you lose your place, restart at bar seven.",
                "Keep the beat through both the first leap and the final descent.", "Play the opening and ending as two separate phrases.", tempo: 32));

        Add("czerny-599-63", "Classical", Developing, "Czerny · Triplets in D, Op. 599 No. 63",
            "Turn a scale into even groups of three over a steady bass.", "Find F♯ and C♯ in D major and count three notes inside one beat.",
            Study("scales", 2, "Hear D major", "Play an octave slowly. Name both sharps on the way down.",
                "Hear C♯ lead back to D.", "Sing the top three notes in reverse.", fifths: 2),
            Piece(DailyLessons.Czerny, 1, 1, 2, "Turn at B", "Play D–E–F♯ and G–A–B. Come back down in two more groups of three.",
                "Keep B inside its group, with no pause before A.", "Sing G–A–B then A–G–F♯.", Right),
            Piece(DailyLessons.Czerny, 1, 2, 1, "The returning A", "Alternate each left-hand pair with a single A on the following beat.",
                "Keep A quiet and even.", "Tap four steady beats.", Left, 48),
            Piece(DailyLessons.Czerny, 1, 3, 3, "Change the contour", "Keep three notes per beat as the repeated run gives way to D–F♯–E in bar three.",
                "Does the change arrive without a pause?", "Play bar three in the right hand alone.", tempo: 40),
            Reflect(1, "Remember the change", "Start at the last beat of bar two and sing into bar three. Try again without looking.",
                "Can you hear the change before you play?", "Sing just D–F♯–E."));

        Add("burgmuller-arabesque", "Classical", Developing, "Burgmüller · Arabesque, Op. 100 No. 2",
            "Give two similar figures different endings and a clean release.", "Find A minor and play a soft, short left-hand triad.",
            Study("five", 1, "Find the five notes", "Play A to E and back. Listen to the C natural.",
                "Keep the middle of the figure light.", "Start with just A–B–C.", minor: true),
            Piece(DailyLessons.Arabesque, 3, 4, 2, "Turn or climb", "Compare A–B–C–B–A with A–B–C–D–E. Release into the written rest.",
                "Are the two endings distinct?", "Say the last two notes before each figure.", Right),
            Piece(DailyLessons.Arabesque, 3, 6, 2, "Follow the harmony", "Change the left-hand chord in bar five and return to A minor in bar six.",
                "Keep the chords short at the change.", "Play once on the first beat of each bar.", Left),
            Piece(DailyLessons.Arabesque, 1, 6, 3, "Play the entrance", "Count two beats per bar through the introduction, then let the melody take over.",
                "Does the right hand keep its character when the harmony changes?", "Tap the left hand quietly under the tune.", tempo: 40),
            Reflect(1, "Recall the two endings", "Sing both shapes from memory. Use the first as a question and the second as its answer.",
                "Which ending sounds more open?", "Sing only the last three notes."));

        Add("schmitt-preparation", "Classical", Developing, "Schmitt-style preparation · A sustained voice",
            "Keep a bass note sounding while a melody moves above it.", "Play a quiet five-note pattern. Use both hands instead of holding with one if that feels easier.",
            Study("hold-move", 2, "Separate the parts", "Sustain the long note while the other hand plays. Leave the pedal up.",
                "Listen for an early release as the tune turns.", "Hum the moving line over a single held note.", Together),
            Study("hold-one", 1, "Keep C sounding", "If comfortable, hold C lightly with the right thumb. Play the other notes with a small movement, then let go.",
                "Can you hear C through the whole bar?", "Put the held note in the left hand. Stop if the hand tightens.", last: 1, variation: "holding=1"),
            Study("hold-move", 2, "Reverse the roles", "Play the two parts again. Bring out whichever hand is moving.",
                "Does each hand get a chance to sing?", "Play the moving part alone.", Together, 48),
            Reflect(2, "Make a short phrase", "Hold a low C with the left hand. Play E–F–G–E above it. Let the melody fade as C continues.",
                "Can a listener follow the line to its end?", "Sing the four notes over C."));

        Add("bach-imitation", "Classical", Middle, "Bach-style imitation · Two entrances",
            "Follow the same idea as it passes from one voice to another in this original study.", "Keep one part steady while the other hand changes rhythm.",
            Reflect(1, "Learn the idea", "Play C–D–E–G on four beats. Answer it an octave lower with the left hand.",
                "Does the answer sound like the same voice?", "Sing the second entry."),
            Model("answer", 2, "Overlap the entries", "The right hand begins. In bar two the left hand answers below the longer right-hand notes.",
                "Hear the lower C begin on beat one.", "Sing the first four notes while playing the lower answer.", Together),
            Model("answer", 2, "Bring out the answer", "Count four and lean gently towards the entering voice. Let the other part recede.",
                "Can you follow the tune through the change of hand?", "Tap the rhythm of each part separately.", Together, 48),
            Reflect(2, "Imitate a new subject", "Change the opening to G–E–D–C. Hold the final C as the left hand begins its answer an octave lower.",
                "Did the first voice continue through the second entry?", "Play the two ideas without overlap."));

        Add("bartok-grouping", "Classical", Middle, "Bartók-inspired study · Changing accents",
            "Shift the grouping of eight notes over four steady beats in an original two-bar study.", "Play two right-hand notes to each left-hand beat.",
            Study("two-to-one", 1, "Find the steady part", "Count the slower hand aloud and place two notes inside each beat.",
                "Keep the slower notes full length.", "Tap two against one on your knees.", Together),
            Reflect(1, "Clap the pattern", "Count eight equal pulses. Clap on 1, 4 and 7. Repeat with claps on 1, 3 and 6.",
                "Keep all eight pulses the same length.", "Speak ONE two three, ONE two three, ONE two."),
            Model("groups", 2, "Find the new accents", "Gently stress each right-hand C. Group the eighths 3+3+2, then 2+3+3.",
                "Hear the left hand stay in four.", "Speak the groups and tap the left beats.", Together),
            Model("groups", 2, "Make the switch", "Keep the left-hand quarters even across the bar line. Shift only the right-hand emphasis.",
                "Is the second bar the same length as the first?", "Play the right hand alone.", Together, 48),
            Reflect(1, "Invent a third bar", "Keep the same bass and try 3+2+3. Return to the first pattern without a pause.",
                "Does the pulse stay steady?", "Clap only on 1, 4 and 6."));
    }
}
