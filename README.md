<img src="docs/icon.png" width="72" alt="OpenCut flower">

# OpenCut

Design gift tags, cards, vinyl decals and layered paper art on Windows. Start with one of 200 editable projects, trace a photo or import an SVG. Export cut files for your machine software. OpenCut runs offline and does not control the cutter directly.

[Windows x64 releases](https://github.com/TehRainMan17/OpenCricut/releases) · [Install guide](docs/INSTALL.md) · [Watch the MP4](docs/demo.mp4?raw=true) · [Report a problem](https://github.com/TehRainMan17/OpenCricut/issues)

![Find a cup gift tag, personalize the lettering and check the cutting mat](docs/demo.gif)

## Try it

Extract the entire Windows ZIP and open **OpenCut.exe**. Search for **cup**, select **Tea for two** and type a name. Choose **Make this** to see the mat layout and export your SVG.

[Full-size studio screenshot](docs/studio.png) · [Getting started](docs/Start%20here.txt) · [Artwork sources](docs/Artwork-import.md)

## Project library

The library contains 200 editable starting points. Run `OpenCut.exe --project-pack` from the published folder to export the complete ZIP with an offline Index.html. Run `--collection` for preview sheets.

Assets/Studio.tsv defines the illustrated series. Its columns are collection, construction index, caption, composition, typeface index and permanent edition ID. Keep existing edition IDs and construction indices stable for saved projects. The three opening color codes select backing, inset and lettering panel. Each following placement specifies a color and shape or catalog ID, center X and Y, size, optional height and optional rotation in degrees. Coordinates use a 100-unit face. Lettering starts with ! and uses i for direct pen work, o for an oval, b for a panel, t for a ticket or r for a rounded label. The shape functions, color keys and paper dimensions are in StudioSeries.cs.

## Build and test

Install Git LFS and the Windows .NET 10 SDK. Clone the repository with Git LFS enabled. Run these commands in PowerShell from the project folder.

```powershell
git lfs pull
./Release.ps1 -Test
# Launch the executable at the path printed by the script.
```

Close OpenCut before building. The script creates bin/Release/OpenCut.exe and OpenCut-Release-x64.zip with a SHA-256 checksum. Tests generate local preview images.

Run **Windows release** on `main` to publish the next patch version on GitHub, or push a `vX.Y.Z` tag to choose the version. After tests and checksum verification, the release includes the Windows ZIP, checksum and corresponding source. Manual builds on other branches only upload workflow artifacts.

See [Start here](docs/Start%20here.txt) for usage and [Artwork import](docs/Artwork-import.md) for catalog provenance. Assets include their own notices. The checked-in catalog is sufficient for a normal build. Local artwork, projects, autosaves, build output, source downloads and generated previews are excluded from the repository.


## Community projects

Open **Library → Community projects** to sign in or create a free account with an email code at https://opencut.realtimeray.com. No setup is required. The editor works offline without an account. For a private installation, set OPENCUT_COMMUNITY_URL to a trusted HTTPS origin and restart OpenCut.

Open or create a project, including a modified built-in project. Choose **Share project** in Craft Studio, check the preview, enter a title and up to eight optional tags, then publish. Choose My projects in the community dropdown and select Edit or delete to rename a listing, change tags or remove it. The **Community projects** tab sits beside **Built-in projects** in the library. Members can open editable copies and cast one upvote or downvote per project. Select the same arrow to clear your vote. Most upvoted ranks by net score, then newest. Save the current canvas before opening another project. Publishing shares the full editable project, including hidden layers, imported vectors, photos and trace sources. Review these before publishing. Uploads are limited to 24 MiB of JSON and 4,096 layers. Full projects require the updated server and desktop app. Recovery emails require email support on the server. Verify an address before you need a password reset.

### Sharing vectors

Choose **Add SVG vector** in the artwork panel or trace a photo. Keep it in the project, save a reusable copy in **My artwork** on this PC, or sign in through Community projects and publish with a name and one to eight comma-separated tags. Only the single-color vector and listing information are shared. SVG imports on a blank canvas retain their original layers.

Everyone can search **Community vectors** by name or tag. Updated apps fetch batches from the server while the artwork panel is visible and check for additions every 20 seconds once caught up. Deploy the community server with the POST endpoints /vectors and /publish-vector before distributing the desktop update.

## License and community rights

OpenCut code is licensed under the [GNU GPL version 3 only](LICENSE) (GPL-3.0-only), without warranty. You may use and modify it privately. If you distribute a covered combined work, including a library based on OpenCut, you must preserve GPL freedoms and meet the corresponding source requirements. Third-party fonts, artwork and dependencies retain their own licenses.

Your private designs remain yours. The [community terms](COMMUNITY.txt) apply when you submit a project. Submit original work only. Published contributions under these terms can be adapted through OpenCut and used to make items for personal use or sale. Check separate asset licenses. Do not assume these permissions for older projects without confirmation.

### Copyright complaints

If a copyright complaint identifies your project, OpenCut will promptly remove it from public access without waiting for a ruling on ownership. Removal does not establish infringement. We will notify you and handle counter-notices and restoration under applicable law. Repeat infringers may lose their accounts.

To flag a rights issue informally, [open an issue](https://github.com/TehRainMan17/OpenCricut/issues) with the project title and a public reference to the original. Keep personal information and private documents out of public reports. GitHub issues are not a channel for formal DMCA notices or counter-notices.
