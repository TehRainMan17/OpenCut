# Install OpenCut on Windows

OpenCut is a portable Windows x64 app. The ZIP includes the .NET runtime. You can design offline without an account.

1. Open [GitHub Releases](https://github.com/TehRainMan17/OpenCricut/releases). Under **Assets**, download the file ending in **OpenCut-Release-x64.zip**. The source archives do not contain the app. If there is no release yet, a public build is still pending.
2. For an integrity check, download the matching .sha256 file. In PowerShell in Downloads, run `Get-FileHash .\OpenCut-Release-x64.zip`. Compare the hash with the text in the checksum file. Discard the download if they differ.
3. Right-click the ZIP and choose **Extract All**. Pick a new folder under your user profile.
4. Open **OpenCut.exe** in that folder. Keep Assets and the DLLs alongside it. If Windows warns about an unknown publisher, check the download source and follow your device policy. The current build is unsigned.

## Make a first project

Search for **cup** in Built-in projects. Open **Tea for two**, edit **Your words**, then choose **Make this**. Review the mat and select **Export SVG**. Import the SVG into your cutter software and check dimensions and pen operations before cutting.

## Update or remove

Save projects outside the app folder. Close OpenCut and extract each update to a fresh folder. Test a saved project before deleting the old copy. To remove the app, delete its extracted folder. Separately saved projects and user settings can remain.

If artwork is missing, extract the entire ZIP again. For persistent issues, [report the version, Windows edition and steps to reproduce](https://github.com/TehRainMan17/OpenCricut/issues). Remove personal details from screenshots.
