# Windows product build

PowerShell 7, an installed Windows x64 Sigma on PATH, and Inno Setup 6 are required.
These scripts do not build or install Sigma. Supply the product version explicitly;
neither script supplies a default or changes repository version files.

```powershell
./scripts/release-build.ps1 -Version <X.Y.Z> -AltRomRoot <7032AltROMs-directory> -Sign
./scripts/build-installer.ps1 -Version <X.Y.Z> -Sign
```

Replace `<X.Y.Z>` with the version selected for the product, without angle brackets.
Omit `-Sign` only when checking the scripts with unsigned test artifacts. The
release output defaults to `build/release/FM7emu-X.Y.Z-win-x64`, and installers to
`build/installers/FM7emu-X.Y.Z`. Both must be new directories. Failed builds leave
their evidence for inspection and do not delete an earlier build.

The release script compiles `src/product-entry.fs` with a fresh PATH Sigma. Native
audio requires the YMFM APIs provided by the accepted Sigma 0.15.7 builds; a
version string alone does not establish API availability. Forth remains the
default, and `--fm-engine native` selects the native backend at startup. That
entry must register its completed colon definition with `APP-ENTRY!` without
starting the emulator during compilation. Its default and optional native backend
are contained in the same SAVESYS image. The script checks registration, generates
the image, and adds Windows FileVersion/ProductVersion before signing. It verifies
both version strings and executes `FM7emu.exe --help`; it does not boot a ROM.

`SetProductVersion.cs` uses Windows SDK resource APIs on a separate copy of the
unsigned base PE. It preserves all dictionary image bytes and writes the adjusted
SAVESYS footer after resource editing. The original SAVESYS file and installed
Sigma remain unchanged. Compiler sources/logs stay in `build/release-work/`, outside
the distribution payload. The payload manifest records all 30 allowed files
and their SHA256 values; the installer verifies the exact list, hashes and PE version.

The repository-root `LICENSE` is the FM7emu MIT license, with
`Copyright (c) 2026 fukuyori`, and is copied to the payload root. The notices in
`licenses/` retain the separate terms and copyright notices for the imported code
and bundled Sigma/SDL runtime. Both sets of notices are required in the payload.

## Bundled firmware

Supply a 7032AltROMs v1.0.13 checkout. The default location is
`../../asm/7032AltROMs` relative to the FM7emu repository. The release script
checks the ten selected source ROMs and three notices against
`scripts/7032-hashes.json` and copies the files listed in `scripts/7032-layout.ps1`.
Keep the original license file bytes. Review changes against the upstream
`SHA256SUMS`, `docs/LEGAL.md` and `docs/SETUP.md` before updating the inventory.
Only the hashes, layout and notices are kept in Git.

The FM-7 set in `bundled/7032/fm7` runs by default. Use `--roms DIR` to
select personal ROMs in a separate folder. The FM77AV20EX set in
`bundled/7032/fm77av20ex` includes initex as initiate.rom and the optional
second kanji ROM. Select the AV boot path with `--model fm77av20ex`. The installer checks both
sets and the notices against the pinned hashes independently of the manifest.

Original machine ROMs, games, disk/tape files, private logs, tests, source snapshots and arbitrary
repository files are excluded by the installer file allowlist. The two Tcl UI
resources, SDL3.dll, application/runtime license notices and installation notes are
included. Tcl/Tk itself is an external runtime prerequisite. Shortcuts set the
working directory to the installation folder. Updates replace bundled files.
Uninstall removes those files. Keep user media and ROMs outside the application folder.

## Distribution checks

`./scripts/test-7032-package.ps1` builds an unsigned 0.0.0 test package under
`build/`, extracts it with innoextract and compares all 31 files including the
manifest. It checks rejection of missing, altered and unlisted files using a
separate copy. Supply `-AltRomRoot` as for the release script if necessary.

Run `./scripts/test-bundled-boot.ps1 -PayloadDirectory <release-directory>`
to check the FM-7 default, BASIC execution and invalid ROM directories from
a separate working directory. It compares every pixel of a 16×16 kanji glyph
for both models. Use `-OriginalRomDirectory <personal-FM7-directory>` and
`-OriginalAvRomDirectory <personal-AV-directory>` to test personal ROM sets.
Run `./scripts/test-av-boot.ps1 -PayloadDirectory <release-directory>` to
test an IPL on each drive. Add `-RomDirectory <personal-AV-directory>` to
repeat with personal ROMs. These checks do not install or sign the application.

## Signing

Set `CODESIGN_CERT` to the Windows certificate-store subject, a SHA1 thumbprint,
or an existing certificate-file path. For a password-protected PFX file,
`CODESIGN_CERT_PASSWORD` can supply its password. Certificate values are not printed
by the scripts. They do not import certificates or change the certificate store.

`-Sign` on the release script signs the application using SHA256. `-Sign` on the
installer script stages a separate copy, signs its application, updates staged
hashes, and configures Inno's named SignTool plus `SignedUninstaller=yes`. Inno
invokes that tool for setup, uninstaller and temporary setup self-copies. The
original release payload is unchanged. SignTool `/pa` verification must pass.

An optional `-TimestampServer <HTTP(S)-URL>` uses RFC3161 `/tr` and SHA256 `/td`.
With no URL, no timestamp is requested. Both scripts can be passed the same URL.
Timestamp/signature operations contact the configured signing services only when
the caller invokes signing. No production certificate was used to test these scripts.

Contracts checked during implementation:

- Installed Inno Setup 6.7.3 `ISCC.exe /?`: `/D`, `/O`, `/Sname=command`.
- Installed Windows SDK 10.0.28000.0 `signtool.exe sign /?`: `/n`, `/sha1`, `/f`,
  `/fd`, `/tr`, `/td`; `verify /pa` is used after signing.
- [Official Inno help source](https://github.com/jrsoftware/issrc/blob/d65fe00f2fbe05acad95cf810c3b28b5402853a4/ISHelp/isetup.xml):
  SignTool signs setup/uninstaller/self-copies; `$f` expands to the quoted target
  filename, `$q` to a quote, `$$` to a literal dollar; SignedUninstaller=yes uses
  the configured SignTool automatically.
- Windows SDK `winbase.h`: BeginUpdateResourceW, UpdateResourceW, EndUpdateResourceW.
- [Sigma footer implementation](https://github.com/fukuyori/ForthSigma/blob/39e9fce3de4258941acc52a5192c0a3561351e26/src/host_saved_image.zig):
  SIGEND01, image length and base length.

The validation used explicit test version `0.0.0`, not a selected product version.
After the IRQ fix, unsigned SAVESYS generation, PE version inspection, executable
help, both backends reaching Ready for 180 frames after version-resource editing,
and unsigned Inno compilation succeeded. Dictionary bytes before/after resource
editing were compared exactly. See [product validation](../docs/NATIVE_AUDIO_PRODUCT_RESULTS.md)
for the fixed runtime hashes and final evidence. These are saved validation
results for the earlier eleven-file payload; they predate the addition of the
FM7emu `LICENSE`. The LICENSE addition requires its own script validation; see
the current [handoff](../docs/HANDOFF.md) for that result.

Actual certificate signing, installation and uninstallation have not yet been
exercised. When the user requests a distribution build and installation, use
`-Sign` and the chosen `CODESIGN_CERT`, verify the signed executable's help and
both audio selections, then install and uninstall the signed setup in the
selected test environment. The product version, signing certificate and target
environment must be chosen before that work begins.
