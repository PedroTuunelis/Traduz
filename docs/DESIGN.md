# Traduz design

[Windows app](../Traduz.csproj) · [Interface examples](../README.md#using-traduz) · [Website](https://pedrotuunelis.github.io/Traduz/)

## Reading and writing

The selected sentence is the focus of the interface. The reading panel puts the translation above its actions. A second block appears only when there is another version to compare. A user can copy the original, change the tone or dismiss the panel without sending a message.

The tray menu shows one primary language and two targets. Swapping languages keeps all three choices distinct. A short line and a label identify the active option. The practice window uses fictional text and works offline.

## Colour and type

| Role | Dark theme | Light theme |
| --- | --- | --- |
| Reading surface | Plum `#161215` | Paper `#F5EBE1` |
| Text | Ivory `#FFF3E0` | Wine `#231B1F` |
| Primary action | `#FFF0D9` | `#391F25` |

The speech bubble uses coral `#FF6852` and a T shaped like an arrow. The Windows app pairs Constantia for the sentence with Segoe UI for controls. See [Theme.cs](../src/Theme.cs) for drawing and scaling and [ReadingPanel.cs](../src/ReadingPanel.cs) for layout. The website pairs Newsreader with DM Sans. Both web fonts and their licenses ship with the site.

## Website and film

The Insert key on the page and the first frame in both films share the same 16:9 composition. The player moves the key from its current position and angle to the centre of the screen. It keeps that image visible until a video frame is available. With reduced motion enabled, the player opens directly.

The browser’s primary language selects the film. Portuguese locales use the Brazilian Portuguese version. All other locales use English. The language selector changes both the page and the film.

## Checking a change

- Check the reading panel with a short sentence, a long paragraph and an alternative translation. Keep actions reachable at different Windows display scales.
- In a browser, check keyboard focus, touch, reduced motion and playback on a slow connection. Opening and closing the player twice should start a fresh film and leave only one audio stream.
- Use fictional text for [documentation images](../CONTRIBUTING.md). The generators are [Showcase.cs](../tests/Showcase.cs) and [PracticeTests.cs](../tests/PracticeTests.cs).
