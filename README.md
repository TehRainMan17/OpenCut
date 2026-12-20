# OpenCut

Windows desktop artwork, tracing, SVG export and project preparation for cutting machines. The app runs locally. It exports cut files and does not drive a machine directly.

## Project library

The library contains 200 editable starting points. Run `dotnet bin/Release/OpenCut.dll --project-pack` after publishing to export the complete ZIP with an offline Index.html. Run `--collection` for preview sheets.

Assets/Studio.tsv defines the illustrated series. Its columns are collection, construction index, caption, composition, typeface index and permanent edition ID. Keep existing edition IDs and construction indices stable for saved projects. The three opening color codes select backing, inset and lettering panel. Each following placement specifies a color and shape or catalog ID, center X and Y, size, optional height and optional rotation in degrees. Coordinates use a 100-unit face. Lettering starts with ! and uses i for direct pen work, o for an oval, b for a panel, t for a ticket or r for a rounded label. The shape functions, color keys and paper dimensions are in StudioSeries.cs.

## Build and test

Install Git LFS and the Windows .NET 9 SDK. Clone the repository with Git LFS enabled. Run these commands in PowerShell from the project folder.

```powershell
git lfs pull
./Release.ps1 -Test
./bin/Release/OpenCut.exe
```

Close the app before rebuilding. The script overwrites the same self-contained Windows x64 release in `bin/Release`. The portable package is overwritten at `OpenCut-Release-x64.zip`. Omit `-Test` to skip tests. Tests generate local preview images in the working directory.

See [Start here](Start%20here.txt) for usage and [Artwork import](Artwork-import.md) for catalog provenance. Assets include their own notices. The checked-in catalog is sufficient for a normal build. Local artwork, projects, autosaves, build output, source downloads and generated previews are excluded from the repository.

