using static Prima.Core.Generation.HandUse;
using static Prima.UI.Routines.Lessons;

namespace Prima.UI.Routines;

/// <summary>Short selections from the book. Practice here leaves the reader's book and key-cycle bookmarks alone.</summary>
public static class HanonLessons
{
    public static void Register(Lessons.RegisterLesson Add)
    {
        Add("hanon-groups", "Hanon", Basic, "Hanon — Even groups",
            "Keep the first skip and the next steps equally spaced.", "Play a five-note pattern easily. Move to A without holding C.",
            Study("five", 1, "Settle into C", "Play the right hand quietly up and back.", "Does the pulse change on the way down?", "Use C, D and E."),
            Study("hanon-01", 2, "No. 1 · the opening skip", "Take C and E with 1 and 2. Continue up to A, then back to E.",
                "Leave the same space after C as after E.", "Stop after C–E–F–G and release.", last: 1),
            Study("hanon-02", 2, "No. 2 · a new direction", "Begin with C and E again. This time go straight to A. Count four notes per beat.",
                "Is the new leap as quiet as the first?", "Find just C–E–A freely.", tempo: 32, last: 1),
            Model("crossing", 2, "Sing through the change", "Play the tune with G as the peak. Keep the thumb quiet.",
                "Let the melody rise smoothly through F.", "Sing the first bar, then play it.", tempo: 56),
            Reflect(1, "An ending of your own", "Play C–E–F–G twice, then change the ending to lead home to C.",
                "Did the beat continue through the change?", "Keep the same ending twice."));

        Add("hanon-left-return", "Hanon", Developing, "Hanon — A quiet left thumb",
            "Carry the light return from Nos. 6 and 5 into a left-hand accompaniment.", "Move easily between two notes a sixth apart. Rest after each group.",
            Study("hanon-06", 1, "No. 6 · left hand", "Find the recurring A with the thumb. Let the lower notes move.",
                "Can you hear C–G–F–E below the A?", "Play just the lower line.", Left, last: 1),
            Study("hanon-05", 1, "No. 5 · move the return", "Let the upper note step down from A to G to F.",
                "Avoid an extra accent as you change fingers.", "Play F–G–E–F alone.", Left, last: 1),
            Study("hanon-11", 2, "No. 11 · change the approach", "Begin C–E–A with fingers 5–3–1. Keep counting as A alternates with G.",
                "Does the thumb speak more loudly than finger 2?", "Use just A–G–A–G.", Left, last: 1),
            Study("alberti", 2, "A singing line above", "Keep C–G–E–G behind a hummed tune. Play two notes per click.",
                "Hear the bass under the melody.", "Hum over one quiet bass note.", Left, tempo: 48, last: 1),
            Reflect(1, "Return without a lead-in", "Recall the first group of No. 11, then play the accompaniment again.",
                "Was the thumb still quiet?", "Alternate E and G softly."));

        Add("hanon-coordination", "Hanon", Middle, "Hanon — Turns against the pulse",
            "Fit a fast neighbour figure into a steady beat and leave it on time.", "Keep a pulse in one hand while playing a short figure in the other.",
            Study("hanon-23", 2, "No. 23 · two turns", "Play C–D–E–D twice with the right hand. Rest the left hand on your knee and tap each beat.",
                "Does the second turn fit the same space?", "Sing four notes per tap.", last: 1),
            Study("hanon-23", 2, "No. 23 · align both hands", "Bring the hands together an octave apart. Count four notes to each beat.",
                "Keep the two entries together after the turn.", "Play the left hand alone first.", Together, tempo: 32, last: 1),
            Study("hanon-30", 2, "No. 30 · change the pair", "Hear C and D alternate before the reach to A. Release as the hand moves to the upper pair.",
                "Keep the same pulse in both pairs.", "Alternate just C and D.", last: 1),
            Reflect(2, "Put a turn in a tune", "Tap four beats. Play C, D, E, C. On a second pass replace beat two with D–E–D–C in four equal parts.",
                "Does the E on beat three still arrive on time?", "Speak the rhythm while tapping."));

        Add("hanon-crossings", "Hanon", Developing, "Hanon — Across the thumb",
            "Carry the hand past the thumb without a gap or accent.", "Find the E–F crossing of the right-hand C major scale.",
            Study("thumb-three", 1, "Find the new position", "Play E with 3 and F with 1. Reverse the crossing.",
                "Listen for a louder F.", "Play E–F–E.", variation: "under=3", last: 1),
            Study("hanon-33", 2, "No. 33 · turn back", "Group six notes at a time. Cross onto F and immediately come back over the thumb.",
                "Keep the return to E light.", "Try the first six notes, then rest.", last: 1),
            Study("hanon-38", 2, "No. 38 · finish the octave", "Play the rising scale in two groups of four. Finish with finger 5.",
                "Keep the crossing inside the phrase.", "Use only the first four notes.", tempo: 36, last: 1),
            Study("hanon-39", 1, "No. 39 · keep going", "Now land on the upper C with the thumb, ready to continue.",
                "Did the second crossing change the pulse?", "Play A–B–C with 3–4–1.", last: 1),
            Model("crossing", 2, "Make G sing", "Shape the rising and falling line. Give G more weight than F.",
                "Do both crossings disappear into the phrase?", "Sing the phrase, then play one bar at a time.", tempo: 60));

        Add("hanon-harmony", "Hanon", Fluent, "Hanon — From a chord to a run",
            "Keep the harmony audible while the hand travels.", "Play one-octave arpeggios and identify a dominant seventh. Release each shape before moving.",
            Study("inversions", 1, "Find the chord", "Play the first two shapes of C major. Say which note is at the bottom.",
                "Hear the same harmony in each shape.", "Block just C–E–G.", last: 1),
            Study("arpeggios", 2, "Carry C up two octaves", "Move the right hand towards the next C. Play two notes per click.",
                "Keep the spacing even on either side of the thumb.", "Use one octave.", tempo: 48, octaves: 2),
            Study("hanon-41", 2, "No. 41 · across the keyboard", "Follow C–E–G through each position. Move the arm with the hand.",
                "Does each return to C sound part of the same line?", "Play a group of three and release.", last: 1),
            Study("hanon-42", 1, "No. 42 · equal intervals", "Compare C–E♭–F♯–A with the major chord. Hear a minor third at every step.",
                "Can you sing the next interval?", "Listen, then play just two notes.", last: 1),
            Study("hanon-43", 1, "No. 43 · a dominant seventh", "Find B♭ in the broken C7 chord. Sing where it wants to go.",
                "Hear B♭ pull down to A.", "Play B♭ and A separately.", last: 1),
            Reflect(2, "Resolve to F", "Play the first four notes of No. 43, then answer with F–A–C. Repeat with B♭ leading directly to A over a low F.",
                "Does the answer sound settled?", "Sing B♭ down to A over the bass."));

        Add("hanon-repetition", "Hanon", Fluent, "Hanon — Repeated notes and trills",
            "Release a key in time to sound it again, then compare a neighbouring-note trill.", "Play two quiet attacks without tightening. Rest after each group.",
            Study("hanon-45", 1, "No. 45 · repeat on the way up", "Play C–D–D–E. Allow D to rise before the thumb repeats it.",
                "Can you hear both Ds?", "Try D twice and release.", last: 1),
            Study("hanon-44", 1, "No. 44 · three on C", "Use 3–2–1 on C, three attacks per beat. Keep the hand close.",
                "Listen for a missing or accented thumb.", "Play a single triplet.", tempo: 36, last: 1),
            Study("hanon-47", 1, "No. 47 · four on C", "Try 4–3–2–1, four to the beat. Rest before starting again.",
                "Keep the fourth attack clear.", "Use two attacks and a pause.", tempo: 32, last: 1),
            Study("hanon-46", 1, "No. 46 · two keys", "Alternate C and D with 1 and 2. End the group deliberately and let go.",
                "Does the second pitch speak as clearly as the first?", "Play four notes and stop.", last: 1),
            Reflect(2, "Decorate a melody", "Play C–E–D–C in quarters. Replace beat three with D–E–D–E in sixteenths. Return to C on beat four.",
                "Did the last C arrive where you expected?", "Use D–E in eighths on beat three."));

        Add("hanon-thirds", "Hanon", Specialist, "Hanon — Two voices in thirds",
            "Make the upper strand audible above the lower one in a short passage of thirds.", "Only play paired notes if they feel easy. Separate the voices or stop at any discomfort.",
            Study("thirds", 1, "Prepare the two lines", "In the right hand, hear C–D–E below E–F–G. Release whenever needed.",
                "Can you follow the higher line?", "Play just E–F–G.", variation: "where=place;motion=same", last: 1),
            Study("hanon-48", 1, "No. 48 · short releases", "Play the first C and E together, then release. Rest between small groups.",
                "Do both notes speak at once?", "Listen to the example and tap one note.", last: 1),
            Study("hanon-50", 1, "No. 50 · moving pairs", "Start with one pair at a time. Let the hand move sideways as the line rises.",
                "Keep the upper note clear.", "Play each strand alone.", last: 1),
            Study("hanon-52", 1, "No. 52 · hear the scale", "Listen to the upper voice through the changes of fingering. Sing along.",
                "Does it sound like one line?", "Sing E–F–G.", last: 1, listen: true),
            Reflect(2, "Shape an answer", "Play E–F–G–F–E as a melody. Add C–D–E–D–C softly underneath, in the other hand if easier.",
                "Which line would a listener hum?", "Keep the lower part on a single C."));

        Add("hanon-tremolo", "Hanon", Specialist, "Hanon — A shaped tremolo",
            "Hear one sustained shape in a brief alternation between a note and a chord.", "Use only comfortable single attacks. Rest between gestures. Listening alone is a complete option.",
            Study("hanon-60", 1, "No. 60 · hear the exchange", "Listen to the right hand. Notice the pair E and G alternating with C.",
                "Hear the pulse above the faster exchanges.", "Tap the slower beat only.", tempo: 28, last: 1, listen: true),
            Reflect(1, "One exchange", "If comfortable, play E and G together once, then C. Release fully and rest. Repeat softly.",
                "Do the two sounds balance?", "Sing G and C instead."),
            Reflect(2, "A quiet ending", "Try two brief exchanges, then settle on a held C. Repeat more softly or imagine the diminuendo.",
                "Did the last C feel like an arrival?", "Play a single G falling to C."));
    }
}
