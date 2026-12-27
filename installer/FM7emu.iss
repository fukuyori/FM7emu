#ifndef AppVersion
  #error AppVersion must be supplied explicitly
#endif
#ifndef PayloadDir
  #error PayloadDir is required
#endif
[Setup]
AppId={{B5393A0F-BE57-4AA0-A20E-FA6A4B4C348C}
AppName=FM7emu
AppVersion={#AppVersion}
VersionInfoVersion={#AppVersion}
VersionInfoTextVersion={#AppVersion}
VersionInfoProductVersion={#AppVersion}
VersionInfoProductTextVersion={#AppVersion}
AppPublisher=fukuyori
DefaultDirName={localappdata}\Programs\FM7emu
DefaultGroupName=FM7emu
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputBaseFilename=FM7emu-{#AppVersion}-win-x64-setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\FM7emu.exe
#ifdef SignedBuild
SignTool=fm7sign
SignedUninstaller=yes
#else
SignedUninstaller=no
#endif
[Files]
Source: "{#PayloadDir}\FM7emu.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PayloadDir}\SDL3.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PayloadDir}\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PayloadDir}\INSTALL-NOTES.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PayloadDir}\build-manifest.json"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PayloadDir}\src\disk-settings.tcl"; DestDir: "{app}\src"; Flags: ignoreversion
Source: "{#PayloadDir}\src\gamepad-settings.tcl"; DestDir: "{app}\src"; Flags: ignoreversion
Source: "{#PayloadDir}\licenses\cmarrin-6809-MIT.txt"; DestDir: "{app}\licenses"; Flags: ignoreversion
Source: "{#PayloadDir}\licenses\PC8801emu-MIT.txt"; DestDir: "{app}\licenses"; Flags: ignoreversion
Source: "{#PayloadDir}\licenses\ymfm-BSD-3-Clause.txt"; DestDir: "{app}\licenses"; Flags: ignoreversion
Source: "{#PayloadDir}\licenses\Sigma\LICENSE"; DestDir: "{app}\licenses\Sigma"; Flags: ignoreversion
Source: "{#PayloadDir}\licenses\Sigma\SDL3-LICENSE.txt"; DestDir: "{app}\licenses\Sigma"; Flags: ignoreversion
Source: "{#PayloadDir}\licenses\Sigma\THIRD_PARTY_NOTICES.md"; DestDir: "{app}\licenses\Sigma"; Flags: ignoreversion
Source: "{#PayloadDir}\bundled\7032\fm7\fbasic30.rom"; DestDir: "{app}\bundled\7032\fm7"; Flags: ignoreversion
Source: "{#PayloadDir}\bundled\7032\fm7\boot_bas.rom"; DestDir: "{app}\bundled\7032\fm7"; Flags: ignoreversion
Source: "{#PayloadDir}\bundled\7032\fm7\boot_dos.rom"; DestDir: "{app}\bundled\7032\fm7"; Flags: ignoreversion
Source: "{#PayloadDir}\bundled\7032\fm7\subsys_c.rom"; DestDir: "{app}\bundled\7032\fm7"; Flags: ignoreversion
Source: "{#PayloadDir}\bundled\7032\fm7\kanji.rom"; DestDir: "{app}\bundled\7032\fm7"; Flags: ignoreversion
Source: "{#PayloadDir}\bundled\7032\fm77av20ex\fbasic30.rom"; DestDir: "{app}\bundled\7032\fm77av20ex"; Flags: ignoreversion
Source: "{#PayloadDir}\bundled\7032\fm77av20ex\boot_bas.rom"; DestDir: "{app}\bundled\7032\fm77av20ex"; Flags: ignoreversion
Source: "{#PayloadDir}\bundled\7032\fm77av20ex\boot_dos.rom"; DestDir: "{app}\bundled\7032\fm77av20ex"; Flags: ignoreversion
Source: "{#PayloadDir}\bundled\7032\fm77av20ex\subsys_c.rom"; DestDir: "{app}\bundled\7032\fm77av20ex"; Flags: ignoreversion
Source: "{#PayloadDir}\bundled\7032\fm77av20ex\kanji.rom"; DestDir: "{app}\bundled\7032\fm77av20ex"; Flags: ignoreversion
Source: "{#PayloadDir}\bundled\7032\fm77av20ex\initiate.rom"; DestDir: "{app}\bundled\7032\fm77av20ex"; Flags: ignoreversion
Source: "{#PayloadDir}\bundled\7032\fm77av20ex\subsys_a.rom"; DestDir: "{app}\bundled\7032\fm77av20ex"; Flags: ignoreversion
Source: "{#PayloadDir}\bundled\7032\fm77av20ex\subsys_b.rom"; DestDir: "{app}\bundled\7032\fm77av20ex"; Flags: ignoreversion
Source: "{#PayloadDir}\bundled\7032\fm77av20ex\subsyscg.rom"; DestDir: "{app}\bundled\7032\fm77av20ex"; Flags: ignoreversion
Source: "{#PayloadDir}\bundled\7032\fm77av20ex\kanji2.rom"; DestDir: "{app}\bundled\7032\fm77av20ex"; Flags: ignoreversion
Source: "{#PayloadDir}\licenses\7032AltROMs\LICENSE"; DestDir: "{app}\licenses\7032AltROMs"; Flags: ignoreversion
Source: "{#PayloadDir}\licenses\7032AltROMs\LICENSE-MIT.md"; DestDir: "{app}\licenses\7032AltROMs"; Flags: ignoreversion
Source: "{#PayloadDir}\licenses\7032AltROMs\LICENSE-FONT.md"; DestDir: "{app}\licenses\7032AltROMs"; Flags: ignoreversion
[Icons]
Name: "{group}\FM7emu"; Filename: "{app}\FM7emu.exe"; WorkingDir: "{app}"
Name: "{group}\Installation notes"; Filename: "{app}\INSTALL-NOTES.txt"
