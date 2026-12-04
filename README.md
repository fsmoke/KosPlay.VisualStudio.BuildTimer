# KosPlay.VisualStudio.BuildTimer

A Visual Studio extension that measures solution builds and shows the time spent
building each project, with a timeline and CSV export.

This project was originally forked from
[Visual Studio Build Timer by Odysseas Petrocheilos](https://marketplace.visualstudio.com/items?itemName=OdysseasPetrocheilos.VisualStudioBuildTimer).
The Marketplace page also contains the original user guide.

## Development with Visual Studio 2026

Open KosPlay.VisualStudio.BuildTimer.slnx in Visual Studio 2026. This is the only solution file.
The build is verified with Community 18.11.

Install the **Visual Studio extension development** and **.NET desktop development**
workloads, including the **.NET Framework 4.8 targeting pack**.
All three projects target .NET Framework 4.8. The extension uses the in-process
VSSDK model supported by Visual Studio.

Dependencies use NuGet PackageReference. The broad Microsoft.VisualStudio.SDK
meta-package has been replaced with the shell package used by this extension.

| Dependency | Version | Purpose |
| --- | --- | --- |
| Microsoft.VisualStudio.Shell.15.0 | 17.14.40264 | Visual Studio shell and tool window APIs |
| Microsoft.VSSDK.BuildTools | 18.12.1606 | Command table compilation and VSIX packaging |
| DotNetProjects.AvalonDock | 3.2.59 | Docking inside the tool window |
| Newtonsoft.Json | 13.0.4 | Existing JSON settings format |
| Microsoft.NET.Test.Sdk | 18.12.0 | Test discovery and execution |
| MSTest.TestAdapter / MSTest.TestFramework | 4.5.3 | Unit tests |

The shell package stays on the stable 17.14 API line, supported by the installed
VS2026 18.11; 18.12-only APIs are not required. The manifest uses [17.14,) and
amd64, supporting VS2022 17.14 and VS2026. Visual Studio supplies the shell
assemblies at runtime; they are excluded from the VSIX payload. See Microsoft's
[extension compatibility model](https://learn.microsoft.com/en-us/visualstudio/extensibility/migration/extension-compatibility).

From a **Developer PowerShell for VS 2026**:

~~~powershell
msbuild .\KosPlay.VisualStudio.BuildTimer.slnx /restore /t:Rebuild /p:Configuration=Debug /p:DeployExtension=false
msbuild .\KosPlay.VisualStudio.BuildTimer.slnx /restore /t:Rebuild /p:Configuration=Release /p:DeployExtension=false
vstest.console.exe .\KosPlay.VisualStudio.BuildTimer.Tests\bin\Release\net48\KosPlay.VisualStudio.BuildTimer.Tests.dll
~~~

Use Visual Studio's MSBuild because WPF and VSIX packaging need the full
.NET Framework toolchain. The installer is created at
KosPlay.VisualStudio.BuildTimer\bin\Release\KosPlay.VisualStudio.BuildTimer.vsix.

Tests explicitly enable parallel execution at method level. Their assertions
use the MSTest APIs recommended by the analyzers.

For debugging, set KosPlay.VisualStudio.BuildTimer as the startup project and press F5. This
deploys the extension to the experimental instance and launches devenv.exe
with /rootsuffix Exp. Open **View > Other Windows > KosPlay Build Timer** there,
build/rebuild a solution containing several projects, and check the project
durations, success flags, timeline, and CSV export. Installation and this UI
smoke test remain manual checks.

## Credits

Timer icon made by [Freepik](https://www.freepik.com/) from
[Flaticon](https://www.flaticon.com/) is licensed under
[CC BY 3.0](https://creativecommons.org/licenses/by/3.0/).

## Licence

[MIT Licence](LICENCE.txt)