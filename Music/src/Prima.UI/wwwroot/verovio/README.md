# Verovio

`verovio-toolkit-wasm.js` is Verovio 6.5.0's single-file JavaScript toolkit (WebAssembly inside), unchanged, from the npm package
`verovio@6.5.0`. Verovio engraves Prima's sheet music. It's under the GNU Lesser General Public License, version 3 or later
(COPYING.LESSER, which builds on COPYING); its source is at https://github.com/rism-digital/verovio.

The sheet sets the words in the music (lyrics, directions, the tempo, fingering) in Tinos, the text face the toolkit carries
and measures them with (SIL Open Font License), so they're drawn the width Verovio measured them at on any device. Asked to
(its `svgTextEmbedFont` option), the toolkit puts the styles of the face a drawing uses in it. `Sheet.razor.js` takes the four
from a first small drawing when it starts and gives them to the page; no font file is added here for them.

The toolkit carries two music fonts, Leipzig and Bravura. Leland, the third in Settings, it carried until 6.4.1: now its font
and its SMuFL metadata are beside the toolkit, `Leland.otf` and `leland_metadata.json`, unchanged, from Verovio's repository at
its `version-6.4.1` tag (`fonts/Leland`), so Leland is drawn as it was. Leland 0.80 is © MuseScore BVBA, under the SIL Open
Font License 1.1 (`OFL-Leland.txt`, the licence as the font's own records give it). `Sheet.razor.js` reads the two files when
Leland is first chosen and gives them to each toolkit that draws with it (`registerMusicFont`), the engraver's worker's too.

## Updating it

Replace the file with the same file from a newer package, and give the same version to the Library tool
(`Music/tools/Prima.Library/Program.cs`, its Humdrum build). The tablet's background renderer reads the same file
(`NativeRenderer.java`). Then look at what the sheet takes from Verovio's output, which a newer version may write another
way. 6.5.0 changed the first eight of these:

- **Its options.** `Sheet.razor.js` (`paperOf`, `engrave`, `toMei`), `engraver.js` and `NativeRenderer.java` name them. An
  option Verovio no longer has is an "Unsupported option" error on the console at every layout, and so in Settings › Problems.
- **The words' face.** Each style comes as `@font-face { font-family: 'Tinos'; … }` in a style sheet of its own; the sheet
  and the worker find them by that (`textFaces`), and the drawing asks for `Tinos, serif`.
- **The glyphs' outlines.** Each is a `<path id="E050-…">` in the drawing's `<defs>`, which notes use by id: `withNewGlyphs`
  puts each on the paper once, and `tint` draws a played note's head from it.
- **The music fonts it carries.** One it doesn't have is drawn in Leipzig, with a warning on the console.
- **The signs among the words.** A sign the text face hasn't (a flat, a natural: "B♭ major") comes in the music font since
  6.5.0, upright, as `<tspan font-family="Leipzig" font-style="normal" font-size="…">♭</tspan>`: small and high in Leipzig,
  under the line in Bravura, and with no face at all in a part of a whole piece after its first. `withOwnWords` and the worker
  give those two signs back to the words, for the device's own font to draw as it did. The music font's own signs (a metronome
  mark's note, a chord symbol's flat) stay in it.
- **A font a file names for its words.** MuseScore writes one on a direction (`<rend fontfam="FreeSerif">`, "Times New
  Roman"…), and since 6.5.0 Verovio passes it on as the span's `font-family` (6.4.1 left it out). The tablet has none of
  those fonts, so its own would stand in, at another width than Verovio measured the words at: `withOwnWords` and the worker
  take the name off every `class="rend"` span, and the words are set in the face all the music's words are in. A PC hides
  this (its Times New Roman looks like Tinos), so it shows in the drawing's text, not in a picture.
- **A song's hyphens.** Between two syllables of a word 6.5.0 draws the hyphen as a text in the syllable's group, where 6.4.1
  drew a bar. It fills the room left for it, so it touches the syllables either side: `crowded`, which finds a song whose
  words run together, measures only the syllables' own texts (the ones holding Verovio's `class="text"` span). Measured with
  the hyphens, every song with a divided word was set in the smallest size.
- **The ids it gives.** Reading a MusicXML file, 6.5.0 writes the same music as 6.4.1 with every id different. Music already
  stored keeps its ids, so nothing kept against a note loses it; but the Library tool's prepare step, run again, would
  rewrite the ids of the bundle's MusicXML pieces.
- **The time map** (`qstamp`, `on`, `measureOn`), the drawing's classes (`system`, `measure`, `staff`, `note`, `notehead`…)
  and the space between a page's lines (`seam`).

Where the lines break is Verovio's to choose, and a newer version may choose otherwise: 6.5.0 leaves room for the clef and
the key signature when it fills a line, where 6.4.1 left none and squeezed the notes to fit. On the tablet that moved the
breaks of about three pieces in ten with it on its side and of about half with it upright, and gave some a line or two
more (none fewer; the first line never changes). No spacing option brings the old breaks back (tried: each value only
trades pieces).

`node --test Music/tests/Prima.UI.Tests/` runs the sheet's script and the worker against the real toolkit, and
[tools/checks](../../../../tools/checks) plays the exercises and chooses bars in the preview. The engraving itself is compared
by eye: the same pieces before and after, in each font.
