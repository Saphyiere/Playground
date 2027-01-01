using static Prima.Core.Generation.HandUse;
using static Prima.UI.Routines.Lessons;

namespace Prima.UI.Routines;

public static class FocusLessons
{
    public static void Register(Lessons.RegisterLesson Add)
    {
        const string technique = "Technique", preparation = "Preparation";
        Add("quick-warm-up", preparation, Early, "Quick warm-up", "Find a comfortable starting sound.", "Choose easy, familiar notes.",
            Reflect(1, "Settle", "Adjust your seat and let the arms rest.", "Are your shoulders free?", "Take another moment."),
            Study("five", 1, "Quiet notes", "Play at an easy pace.", "Keep the tone light.", "Use three notes."),
            Study("passed", 1, "Pass the chord", "Let the sound travel from one hand to the other.", "Avoid a bump.", "Take one note in each hand.", Together),
            Reflect(2, "Your opening", "Play the first line of the music you planned.", "Does it feel ready?", "Play one hand."));
        foreach (var brief in new[] { true, false })
        {
            Add(brief ? "short-concert-warm-up" : "concert-warm-up", preparation, Early, brief ? "Performance · five minutes" : "Performance · ten minutes",
                "Prepare familiar entrances without learning new material.", "Use music already rehearsed. You can imagine the sounds away from the piano.",
                Reflect(brief ? 1 : 2, "Set up", "Check seat, touch and pedal.", "How quickly does sound clear?", "Visualize the keyboard."),
                Reflect(brief ? 1 : 2, "Find your touch", "Play a familiar quiet figure.", "Is the softest sound clear?", "Hum the melody."),
                Reflect(brief ? 2 : 3, "Entrances", "Recall the opening, an exposed entrance and the last phrase.", "Can you begin without a run-up?", "Hear the starting note."),
                Reflect(brief ? 1 : 3, "Opening pulse", brief ? "Hear your count-in and rest." : "Play an easy line. Rest, then hear your opening pulse.",
                    "Is the first tempo clear?", "Tap the first beat."));
        }
        Add("light-day", preparation, First, "Away from the piano", "Keep a familiar piece in mind away from the keys.", "Rest completely whenever needed.",
            Reflect(2, "Listen", "Listen to a familiar recording.", "Where does the melody return?", "Choose a single line."),
            Reflect(2, "Sing", "Hum the line or tap its rhythm.", "Keep the rests.", "Tap the first beat only."),
            Reflect(2, "Find a landmark", "Choose a place where the harmony or phrase changes.", "Can you hear the next note?", "Look at the score."),
            Reflect(2, "Recall", "Hear the line again from that point.", "Did the ending match?", "Listen to the recording again."));
        Add("reading-focus", "Reading", Early, "Read and recover", "Follow a line in time, then repair one spot.", "Find a few notes on the staff.",
            Reflect(2, "Preview", "Choose a comfortable pulse. Count four and locate middle C.", "Keep counting through rests.", "Tap one beat at a time."),
            Read(3), Read(3, 2),
            Reflect(2, "Repair one spot", "Recall the most awkward pair of notes. Add one beat on either side.", "Listen for an interruption.", "Tap just the rhythm."),
            Read(2));
        Add("broken-travel", technique, Basic, "Broken chords to arpeggios", "Travel without a gap.", "Play C, E and G comfortably.",
            Study("five-chord", 2, "Block the chord", "Find the three notes together.", "One clear attack.", "Begin with a third."),
            Study("arpeggios", 3, "Within the fifth", "Play up to G and back.", "Check the turn.", "Sing the three notes.", octaves: 0),
            Study("arpeggios", 2, "Reach the next C", "Move to the top note and come back.", "Keep a steady pulse.", "Pause before the move.", tempo: 48),
            Study("passed", 3, "Hand the line across", "Pass the figure between hands.", "Listen for a single line.", "Join just the middle notes.", Together));
        Add("two-hands", technique, Early, "Hand independence", "Keep a sustained note under a moving melody.", "Play a short figure in either hand.",
            Study("mirror", 2, "Move together", "Match the finger pairs.", "Turn together.", "Use three fingers.", Together),
            Study("hold-move", 3, "Trade roles", "Let one note last through the figure.", "Hear both endings.", "Tap the faster line.", Together),
            Model("answer", 3, "A musical answer", "Follow the first sustained pitch as the bass enters.", "Listen for each entrance.", "Sing the upper voice.", Together));
        Add("two-touches", technique, Developing, "Two different touches", "Separate the accompaniment from a connected melody.", "Play joined and detached notes separately.",
            Study("detached", 2, "Light bass", "Release cleanly.", "Keep the same volume.", "Use one note.", Left),
            Study("smooth-detached", 4, "Swap touches", "Start with the rhythm alone, then change one hand.", "Avoid gaps in the singing hand.", "Tap one hand.", Together),
            Piece(DailyLessons.Arabesque, 3, 4, 3, "Arabesque", "Keep the short chords beneath the tune.", "Is the entrance clear?", "Sing the melody."));
        Add("two-one", technique, Basic, "Two against one", "Keep a slow line steady under faster notes.", "Hold one note while the other hand moves.",
            Reflect(2, "Tap the roles", "Tap together, fast hand, together, fast hand.", "Hear even pairs.", "Count aloud."),
            Study("two-to-one", 4, "Reverse roles", "Hold each slow note to the next attack.", "Where do the hands line up?", "Use the first bar.", Together),
            Reflect(2, "Accompany", "Hold a bass note for two beats. Play a tune in quarters.", "Keep the slow pulse.", "Sing above the bass."));
        Add("three-two", technique, Fluent, "Three against two", "Hear one common beat through two subdivisions.", "Keep each rhythm independently.",
            Reflect(2, "Six equal slots", "Tap right on 1, 3, 5 and left on 1, 4.", "Land together on one.", "Use one hand at a time."),
            Study("two-three", 4, "Combine", "Keep each hand even. Count one shared beat.", "The second left note fits between right notes two and three.", "Tap on a table.", Together, 40),
            Reflect(2, "Return to the phrase", "Restore the rhythm in a phrase or play the pattern on two notes.", "Hear one pulse.", "Sing one part."));
        Add("chords-jumps", technique, Developing, "Bass to chord", "Land the chord in a waltz on beat two.", "Reach a comfortable triad and release before moving.",
            Study("jump-ladder", 2, "Find the distance", "Aim at a single key. Look at your destination.", "Check the first arrival.", "Use the shortest move.", Left),
            Study("octave-jump", 3, "Release and move", "Land silently before the beat, then play.", "Do you arrive early?", "Pause to locate the target.", Left),
            Study("chord-jump", 2, "Land a chord", "Find its outer note before filling in the others.", "Land together.", "Use two notes.", Left),
            Study("waltz", 4, "Bass then chord", "Count three and sing over the pattern.", "Keep beats two and three light.", "Leave out the last chord.", Left, 48),
            Reflect(1, "Change the start", "Try the same move from a different bass note.", "Does it still arrive?", "Stop on the landing."));
        Add("hear-harmony", technique, Basic, "Hear the chord change", "Recognize a change of harmony before moving the hand.", "Play three notes together and find C, E and G.",
            Study("major-minor", 2, "Sing the third", "Sing E, then E flat. Play the two five-note patterns and name the one you hear.", "The middle note changes the sound of the whole pattern.", "Compare just C–E with C–E flat."),
            Study("chord-kinds", 2, "Change the color", "Build each chord on C. Lower E, then lower G. Reset to major and raise G for augmented.", "Which chord sounds least settled?", "Compare only the first two triads."),
            Study("cadence", 2, "Hear the return", "Play C–F–C–G–C. Sing each bass note before you play the chord.", "Hear B rise to C in the last change.", "Play the final two chords alone.", Together),
            Reflect(2, "Reharmonize a tune", "Sing G–A–G–G–E over those chords. Replace the last C major with C minor and sing E flat.", "Can you hear the new ending before you play it?", "Compare the final two chords without singing."));
        Add("close-voicing", technique, Basic, "Close chord changes", "Hear moving voices and retain common tones.", "Find the tonic triad.",
            Study("inversions", 3, "Rotate the chord", "Name the lowest note in each shape.", "Listen for familiar notes.", "Play two shapes."),
            Study("cadence", 3, "Come home", "Play the close cadence over bass roots.", "Sing the leading note resolving.", "Use just the right hand.", Together),
            Study("four-chords", 3, "Accompany a verse", "Keep your melody above the chord changes.", "Move smoothly through G to Am.", "Play roots only.", Together));
        Add("touch-pedal", technique, Early, "Shape a slur", "Make a connected pair end lightly.", "Play two neighboring keys.",
            Study("slurs", 2, "A quiet ending", "Release after the second note.", "Avoid a gap.", "Use a single pair."),
            Study("detached", 3, "Contrast", "Try two lengths of short notes.", "Keep the same pulse.", "Use a repeated note."),
            Model("three", 3, "Answer softly", "Group the melody in pairs.", "Let each second note be lighter.", "Try one bar."));
        Add("dynamic-arc", technique, Early, "Louder, then softer", "Change the volume while keeping one steady pulse.", "Play C to G with the right hand and count four.",
            Study("soft-loud", 2, "Five bars on E", "Play softly, grow to a full sound in bar three, then return to soft.", "Does each quiet E speak?", "Try two levels on the same key.", tempo: 52),
            Study("swell", 2, "Shape the climb", "Play two notes per beat. Grow toward G and fade on the way back.", "Keep the beat steady through the peak.", "Play only C–D–E–D–C."),
            Model("crossing", 2, "Give the phrase a peak", "Grow across bar one. Arrive on G in bar two and taper to the last C.", "Can you hear a single rise and fall?", "Sing the phrase first.", tempo: 52),
            Reflect(2, "Move the peak", "Play the same tune from memory. This time bring out F on the way down.", "Which version sounds more like a question?", "Play just the last five notes."));
        Add("pedal", technique, Middle, "Clear pedal changes", "Connect two harmonies without blurring them.", "A sustain pedal helps. A dry comparison works without one.",
            Reflect(2, "Dry baseline", "Play C then F without pedal.", "Hear each chord clearly.", "Use two-note chords."),
            Study("pedal-changes", 3, "Change after the attack", "Play the new chord, then refresh the pedal while holding the keys.", "Listen for gaps or old harmony.", "Change between two chords slowly."),
            Piece(DailyLessons.Satie, 1, 4, 4, "Satie · second Gymnopédie", "Compare a dry pass with one using pedal.", "Keep the bass distinct.", "Omit an inner note."),
            Reflect(1, "Compare", "Choose the clearer sound.", "Was each new bass clear?", "Listen to the first change again."));
    }
}
