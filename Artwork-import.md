# Artwork import

This build scanned 178,561 records in 18 OpenClipart archives. The sources are listed in Sources/clip.json. Original data came from https://huggingface.co/datasets/nyuuzyou/openclipart. The new imports use records marked CC0. OpenCut transforms SVG paint and shapes into monochrome cutting geometry. Asset provenance is stored in Assets/Graphics.tsv and embedded on SVG export.

## Rebuilding locally

Use Node 24 with Zstandard support and the Windows .NET 9 SDK. Start in the repository root. Preserve the old path store in Sources/Base and the original .zst archives in Sources. BuildArt.cjs and Catalog.cjs represent an earlier edition. Do not run Catalog.cjs on the expanded release.

1. Verify each archive's SHA-256 against the lfs.oid in Sources/clip.json. For each two-digit archive number from 00 through 17, run node extract.cjs 00 with its corresponding number. Outputs go to Sources/Review.
2. Build with dotnet build Sources/Converter -c Release. For each .ndjson file, run dotnet Sources/Converter/bin/Release/net9.0-windows/Converter.dll Sources/Review/selected00.ndjson with the correct file name. Existing .paths files are skipped, so move prior .paths outputs aside before changing converters.
3. Run node Screen.cjs and node ExpandCatalog.cjs. The latter compares silhouettes and generates a compressed intermediate catalog. Run node SelectArt.cjs to publish the final pair of asset files. Keep Graphics.tsv and Graphics.bin together. Offsets address individual raw deflate records.
4. Publish with dotnet publish -c Release -r win-x64 --self-contained true -o bin/Collections. Run bin/Collections/OpenCut.exe --test, checking its exit code. Use --review for a sample contact sheet per subject group. Include Start here.txt in the distribution.

## Screening and limitations

Subject and complexity filters, close silhouette matches at 32 × 32 resolution, coverage, very small fragments, palette complexity and title checks help control noise. Tags and detail levels are approximate. Visual inspection covered samples only. Test intricate designs on scrap. Existing artwork keys remain resolvable even for entries excluded from ordinary browsing. The raw source archive and intermediate review data are not needed at runtime.
