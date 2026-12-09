# Releasing Melora

Melora reads new versions from the GitHub releases page. Publishing a release is all it takes for installed copies to find it.

## What the app asks GitHub for

`GET https://api.github.com/repos/TGFUKAUSIK/melora/releases/latest`

The newest non-draft, non-prerelease release is used. The app compares its `tag_name` with its own version, then looks for an asset named:

```
Melora-<version>-Setup.exe
```

That asset's `browser_download_url`, `size`, and `digest` (`sha256:...`) are used for the in-app download. If the release has no matching setup asset, the app treats it as nothing to install.

## What users see

The app reads the release body. Bullet lines under headings such as **What's new**, **Added**, or **Fixed** become the update sheet's list. Headings named **Requirements**, **Install**, **Download**, or **Notes** are skipped. Keep the release body in the same shape as the existing releases.

The bundled `assets/Assets/WhatsNew.json` is what the app shows once after it has updated. Bump its `version` to the new version and update the highlights and lists.

## Steps

1. Bump `<Version>` in `Directory.Build.props`.
2. Update `assets/Assets/WhatsNew.json` (version, build, highlights, added, fixed, url).
3. Update the download links in `README.md`.
4. Build and publish:

   ```powershell
   dotnet build Melora.slnx -c Release
   dotnet publish src/Melora.App/Melora.App.csproj -c Release -o <release>\app
   ```

   Then build the native taskbar part and drop it into the publish folder (the
   managed build does not produce it; without it the Windows 11 taskbar options
   fall back to the accent engine). With Visual Studio Build Tools installed:

   ```powershell
   .\build-native.ps1 -PublishDir <release>\app
   ```

   Without VS (the DLL source is unchanged), copy the previously built binary
   instead: `src\Melora.TaskbarXaml\bin\x64\Release\Melora.TaskbarXaml.dll`
   into `<release>\app`.

5. Zip the publish folder as `Melora-<version>-win-x64.zip`.
6. Build the setup with IExpress from a `.sed` whose `FILE2` is that zip and whose `TargetName` is `Melora-<version>-Setup.exe`.
7. Run the setup once to check it installs and launches.
8. Commit, tag `v<version>`, and push the tag.
9. Create the GitHub release for that tag and attach:
   - `Melora-<version>-Setup.exe`
   - `Melora-<version>-win-x64.zip`
10. Paste the release notes into the release body.

## Notes

- The tag and the setup file name must carry the same version.
- The app checks quietly every few hours, and immediately when **Check** is pressed in General.
- The downloaded setup is verified against GitHub's SHA-256 digest before it runs.
- The installer closes the running app, extracts over `%LOCALAPPDATA%\Melora`, refreshes the Start Menu shortcut, and starts the new version.
