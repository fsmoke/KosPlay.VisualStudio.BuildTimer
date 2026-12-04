# KosPlay.VisualStudio.BuildTimer

A Visual Studio extension that measures solution builds and shows the time spent
building each project, with a timeline and CSV export.

This project was originally forked from
[Visual Studio Build Timer by Odysseas Petrocheilos](https://marketplace.visualstudio.com/items?itemName=OdysseasPetrocheilos.VisualStudioBuildTimer).
The Marketplace page also contains the original user guide.

Fork changes:

- Highlighted build results.
- Redesigned project build table.
- Support for switching Visual Studio themes.

![KosPlay Build Timer - dark theme](Assets/Screenshot1.png)

![KosPlay Build Timer - light theme](Assets/Screenshot2.png)

## Usage

1. Install the VSIX from [GitHub Releases](../../releases) and restart Visual Studio.
2. Open a solution and select **View > Other Windows > KosPlay Build Timer**.
3. Run **Build** or **Rebuild**: the table and timeline update as the build progresses.

Key features:

- **Project table:** build result, project name, configuration, start time, duration, and end time. Click a column header to sort the rows.
- **Failure highlighting:** `Succeeded = False` cells have a pink background. Selecting a row preserves the cell color and adds a selection border.
- **Readability:** alternating row backgrounds; column headers remain hidden until data is available.
- **Timeline:** shows the order and duration of project builds. Use the slider below it to adjust the zoom level.
- **CSV export:** right-click the table and select **Export ...**.
- **Themes and panels:** colors follow the current Visual Studio theme; panels can be moved, docked, and auto-hidden.

See [build.md](build.md) for development and build instructions.
## Credits

Timer icon made by [Freepik](https://www.freepik.com/) from
[Flaticon](https://www.flaticon.com/) is licensed under
[CC BY 3.0](https://creativecommons.org/licenses/by/3.0/).

## Licence

[MIT Licence](LICENCE.txt)