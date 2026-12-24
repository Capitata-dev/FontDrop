<p align="center">
  <img src="docs/images/icon.png" alt="" width="128">
</p>

<h1 align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/images/logotype-dark.svg">
    <img src="docs/images/logotype-light.svg" alt="FontDrop" width="280">
  </picture>
</h1>

<p align="center">
  Batch font installer for Windows.<br>
  Drop in fonts, archives or whole folders, check what they look like, and install only the ones you want.
</p>

<p align="center">
  <a href="README_JP.md">日本語</a> ·
  <a href="#install">Install</a> ·
  <a href="#build">Build</a> ·
  <a href="https://capitata.dev">capitata.dev</a>
</p>

<p align="center">
  <img src="docs/images/screenshot-en.png" alt="FontDrop with eight fonts in the list and Yu Gothic shown in the preview" width="640">
</p>

## Install

Download `FontDrop-1.0.3.exe` from [Releases](https://github.com/Capitata-dev/FontDrop/releases/latest)
and run it. There is nothing to install: it is a single program.

**Requirements:** Windows 11. FontDrop opens archives other than ZIP with the
`tar` that comes with Windows 11, and uses the .NET Framework that is
already part of Windows; nothing else is needed.

The program is not code-signed yet, so Windows SmartScreen may ask you to
confirm before it runs.

## How it works

1. Drop font files, archives or folders onto the window, or pick them
   with **Files...** and **Folder...**. Folders are searched with
   their subfolders.
2. Click a font's name to preview it. The sample text at the top of the preview
   can be changed.
3. Clear the check box of anything you do not want, then press **Install**.

Fonts are installed for the current user, so no administrator rights are
needed. To install for everyone on the PC, check **Install for all users
(administrator)** first; Windows asks for permission before anything is
copied. Fonts that are already installed are skipped.

Supported fonts: `.ttf`, `.otf`, `.ttc`, `.fon` and `.fnt`, on their own or
inside these archives:

| Archive | Extensions |
| --- | --- |
| ZIP | `.zip` |
| 7-Zip | `.7z` |
| RAR | `.rar` |
| tar | `.tar`, `.tar.gz`, `.tgz`, `.tar.bz2`, `.tbz2`, `.tbz`, `.tar.xz`, `.txz`, `.tar.zst`, `.tzst` |
| LZH | `.lzh`, `.lha` |
| Cabinet | `.cab` |

Archives inside archives are opened too, such as a 7z inside a ZIP, up to
three levels deep. Password-protected or damaged archives are skipped, and
FontDrop tells you which ones after adding everything else.

The window is in Japanese or English, following Windows; you can switch it
with the button in the top right.

## Privacy

Everything FontDrop does happens on your computer. It does not use the
network, has no account and no telemetry, and keeps no settings or history.
Fonts taken out of archives wait in a temporary folder that is removed when
you close FontDrop. See [the privacy notice](PRIVACY.md).

## Build

No SDK or packages are needed; the build uses the C# compiler that comes
with the .NET Framework on Windows.

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

This writes `bin\FontDrop.exe` and runs its self-test
(`FontDrop.exe --self-test`). `tools\make-icon.ps1` rebuilds the icon from
the PNGs in `assets`, and `tools\make-social-preview.ps1` redraws the image
GitHub shows when the repository is shared.

Pushing a `v*` tag builds the program on GitHub Actions and publishes a
release with its SHA-256 checksum, using the notes in
`.github/release-notes/<tag>.md`.

## Repository layout

| Path | Contents |
| --- | --- |
| `MainForm.cs` | The window: the font list, preview and install buttons. |
| `Theme.cs` | Colors, buttons, the drop area, the list and the preview drawing. |
| `FontDiscovery.cs` | Finds fonts in files, folders and archives, including archives inside archives. |
| `FontInstaller.cs` | Copies fonts into place and registers them with Windows. |
| `Localization.cs` | Japanese and English text. |
| `Program.cs` | Start-up, the administrator install and the self-test. |
| `assets` | The icon and the artwork it is built from. |
| `docs/images` | Screenshots, the social preview image and the FontDrop and Capitata logos. |
| `tools` | Scripts that build the icon and the social preview image. |

## License

FontDrop is available under the [MIT License](LICENSE).

FontDrop is made by [Capitata](https://capitata.dev).

<p align="center">
  <a href="https://capitata.dev">
    <picture>
      <source media="(prefers-color-scheme: dark)" srcset="docs/images/capitata-dark.png">
      <img src="docs/images/capitata-light.png" alt="Capitata" width="160">
    </picture>
  </a>
</p>
