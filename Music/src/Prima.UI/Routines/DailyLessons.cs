using static Prima.Core.Generation.HandUse;
using static Prima.UI.Routines.Lessons;

namespace Prima.UI.Routines;

public static class DailyLessons
{
    // Prepared MusicXML editions in the local bundle. Diabelli's pickup is measure zero.
    internal const string Minuet = "pdmx-QmUq8P8pvoDes682mBCKFiSSdvmfdAXak31oEPnxVNBAqv";
    internal const string Arabesque = "pdmx-QmZfHayYiHJJBpxa5yZpMwR9RDMcDRYGvFC25NyyKa8ziH";
    internal const string Sonatina = "pdmx-QmZLmH4rC6AGdK4MYd4L7bhADET4o9wRSjoVWYJRoW6mrV";
    internal const string Czerny = "pdmx-QmWRxYQDfXpXsQj9RbrcVMza6LNZk7PLTYYcXTcZnurZD5";
    internal const string Satie = "pdmx-QmSAaoisBVUDRtz4ifCWCfGn64GpBthzU5xRGBmhBX1uLe";
    internal const string Prelude = "pdmx-QmccyTuSVcX3X4QAgMqXVEhXdkGEfEebqXMQpFXYFxqqKk";

    public static void Register(RegisterLesson Add)
    {
        Add("first-notes", "Daily", First, "First notes",
            "Find C and answer with a tiny tune.", "Start with two black keys near the middle.",
            Reflect(1, "Find C", "Play the white key just left of the two black keys.", "Can you find another C?", "Point to it before playing."),
            Reflect(2, "Speak the beat", "Count four. Sing C, D, E, D on four steady beats.", "Keep the steps equal.", "Tap on one key."),
            Model("three", 2, "Three notes", "Use right fingers 1, 2 and 3 over C, D and E. Try the same notes with the left hand on your own.", "Hear the return to C.", "Play the opening pair."),
            Reflect(2, "Make an answer", "Change the order of those three notes and finish on C.", "Does the ending sound settled?", "Answer with two notes."),
            Reflect(1, "Remember your tune", "Count in and play the answer from memory.", "Can you start on the beat?", "Sing it back."));

        Add("beginner-daily", "Daily", Early, "Five notes and a chord",
            "Connect a familiar shape to something you can sing.", "Find C, D and E with either hand.",
            Echo(2),
            Study("five-chord", 2, "Find the chord", "Play five notes, then C, E and G.", "Hear a single arrival.", "Play C and E together."),
            Study("major-minor", 2, "Hear the third", "Sing the note that changes before playing the second pattern.", "Notice the change of color.", "Compare E and E flat."),
            Read(3), Model("three", 2, "A little melody", "Sing first, then play.", "Give the last note its time.", "Play just one bar."),
            Reflect(1, "Move to G", "Find G, A and B. Try the tune there by ear.", "Does it keep the same shape?", "Sing the first three pitches."));

        Add("beginner-minuet", "Daily", Basic, "Steady steps in G",
            "Keep the dance moving through a change of position.", "Play five notes and recognize a G chord.",
            Echo(2), Study("thumb-three", 3, "Cross and return", "Pass from finger 3 to the thumb.", "Keep the thumb soft.", "Isolate E to F.", last: 1),
            Study("cadence", 3, "Bass and chords", "Find the bass below each shape.", "Keep the melody hand light.", "Play only the bass.", Together),
            Read(3, 2),
            Piece(Minuet, 1, 2, 3, "Petzold · melody", "Find the opening D to G, then move up by step.", "Count three.", "Play just the landing and the next note.", Right),
            Piece(Minuet, 1, 2, 3, "Petzold · Minuet in G", "Bring in the bass and keep counting three.", "Keep the leap in time.", "Use one bass note per bar."),
            Reflect(1, "Recall the opening", "Look away and start the phrase.", "Does it dance?", "Sing the opening."));

        Add("daily-arabesque", "Daily", Developing, "A clear entrance",
            "Let the right hand sing above the repeated left-hand chords.", "Play short five-note groups and a comfortable triad.",
            Piece(Arabesque, 1, 4, 2, "Burgmüller · first try", "Locate the right-hand entrance.", "What covers it?", "Listen first."),
            Piece(Arabesque, 1, 2, 3, "Quiet chords", "Release each left-hand chord cleanly.", "Keep both beats even.", "Tap the rhythm.", Left),
            Piece(Arabesque, 3, 4, 3, "Two endings", "Play A–B–C–B–A, then climb to E.", "Listen for the different endings.", "Sing each group.", Right),
            Reflect(2, "Listen and rest", "Rest your hands. Imagine the two bars leading in.", "Hear the entrance.", "Count aloud."),
            Piece(Arabesque, 1, 4, 7, "Burgmüller · Arabesque", "Join the hands, resting between takes.", "Keep the tune audible.", "Tap the left-hand part."),
            Read(3, 3), Piece(Arabesque, 3, 4, 2, "Enter at bar three", "Begin without a run-up.", "Keep the bass light.", "Hear one beat first."));

        Add("intermediate-daily", "Daily", Middle, "Melody over Alberti bass",
            "Keep a singing line over an even broken-chord accompaniment.", "Coordinate a simple tune with left-hand triads.",
            Piece(Sonatina, 0, 3, 3, "Diabelli · first take", "Start at the pickup. Listen for the loudest voice.", "Can you sing it back?", "Listen to the model."),
            Study("alberti", 4, "Alberti bass in F", "Block F–A–C. Unfold F–C–A–C.", "Let the thumb return quietly.", "Use the first four notes.", Left, fifths: -1, last: 1),
            Piece(Sonatina, 1, 2, 4, "Change the bass", "Move from F to the B flat shape.", "Keep the upper notes light.", "Block each shape.", Left),
            Reflect(2, "Hear the pickup", "Rest and sing A to B flat, then imagine the bass.", "Where does beat one fall?", "Tap the beat."),
            Piece(Sonatina, 0, 3, 8, "Diabelli · Sonatina in F", "Restore the pickup and melody in short takes.", "Hear the melody through each change.", "Sing over blocked chords."),
            Read(4, 4), Piece(Sonatina, 2, 3, 3, "Second harmony", "Restart on the second harmony.", "Keep the pulse without a run-up.", "Find the bass first."));

        Add("daily-voices", "Daily", Fluent, "Two independent voices",
            "Bring out either entrance while keeping the other line moving.", "Read two-part music and sustain one voice independently.",
            Model("answer", 3, "Hear the imitation", "Trace the theme from the top staff to the bottom.", "Hear both entries.", "Sing only the opening.", Together),
            Reflect(5, "Sing and play", "Play the first line and sing the delayed entrance. Swap.", "Keep both lines going.", "Sing one bar."),
            Study("smooth-detached", 4, "Two touches", "Keep one hand joined and the other light.", "Listen at each reversal.", "Tap the detached hand.", Together),
            Reflect(2, "Rest", "Hear the second entrance in silence.", "Can you start there?", "Count four."),
            Model("answer", 8, "Bach-style dialogue", "Play the original study in short takes. Bring out the entering voice.", "Listen for the answer under the long notes.", "Play one line and sing the other.", Together, 60),
            Model("answer", 5, "Reverse the balance", "Keep the upper voice singing when the lower one enters.", "Can you hear the difference?", "Use the opening two bars.", Together, 56),
            Read(5, 6));

        Add("advanced-daily", "Daily", Advanced, "Shape the chorale",
            "Keep the soprano continuous through chord changes and recover at a landmark.", "Use only comfortable spans. Redistribute or omit inner notes when needed.",
            Piece(Prelude, 1, 4, 4, "Chopin · opening take", "Hear the top line through the full chords.", "Where does it disappear?", "Listen first."),
            Reflect(6, "Outer voices", "Alternate short attempts and rests. Play the soprano with single bass notes.", "Keep both lines clear.", "Sing above the bass."),
            Study("cadence", 4, "Project the top note", "Play the cadence in C minor with the upper voice singing.", "Keep inner notes quiet.", "Use outer notes.", Together, fifths: -3, minor: true),
            Reflect(3, "Listen away from the keys", "Hear the harmony change without playing.", "Where does it settle?", "Hum the bass."),
            Piece(Prelude, 1, 4, 10, "Restore the texture", "Add comfortable inner voices in short takes. Pause between them.", "Keep the top line connected.", "Omit the widest shapes."),
            Reflect(6, "Three starts", "Begin on bars four, two and three in that order. Release and rest after each.", "Can you enter at the right dynamic?", "Start with the soprano."),
            Piece(Prelude, 1, 4, 5, "Chopin · Op. 28 No. 20", "Play through without restarting.", "Compare the soprano with your first take.", "Use your redistributed version.", tempo: 48),
            Reflect(2, "Listen back", "Sing the voice that stood out.", "Was it the intended one?", "Compare the opening alone."));
    }
}
