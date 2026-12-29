# 起動用ROM

## 起動時の選択

Windows配布版は `FM7emu.exe` のあるフォルダーを基準に `bundled/7032/fm7/` を使う。ソースから `sigma play.fs` で起動するときは、作業フォルダーの `roms/fm7/` にFM-7用ROMを用意する。いずれも `--roms DIR` で別のフォルダーを指定できる。

```powershell
.\FM7emu.exe
.\FM7emu.exe --roms "D:\FM7\my-roms"
sigma play.fs --roms "D:\FM7\my-roms"
```

例のパスは手元の配置に合わせる。利用者のROMは同梱先と分け、必要な一式を同じフォルダーにそろえる。指定先に足りないROMを別のフォルダーから補う処理はない。コマンド名だけで起動して `PATH` が長すぎるというエラーが出た場合は、実行ファイルのフルパスか `--roms DIR` を指定する。

## Windows配布版に含める代替ROM

7032 Alternative ROMs v1.0.13から次のファイルを収録する。富士通製の機種付属ROMやゲームは同梱しない。ROMやゲームはこのリポジトリのGit管理外とし、代替ROMは[配布物の作成時](../installer/BUILD.md)に取り込む。

| 配置先 | 収録内容 |
|---|---|
| `bundled/7032/fm7/` | `fbasic30.rom`（元の名前は `7tbasic3.rom`）、`boot_bas.rom`、`boot_dos.rom`、`subsys_c.rom`、`kanji.rom` |
| `bundled/7032/fm77av20ex/` | 上記5点に加えて `initiate.rom`（元の名前は `initex.rom`）、`subsys_a.rom`、`subsys_b.rom`、`subsyscg.rom`、`kanji2.rom` |

`--model fm77av20ex` でAV20EX用のフォルダーに切り替わる。ソース版の既定は `roms/fm77av/`。`--roms DIR` は機種を変えず、選択した機種の検索先を置き換える。

AV20EXでは `fbasic30.rom`（なければ `7tbasic3.rom`）、`initex.rom`（なければ `initiate.rom`）、`subsys_c.rom` が必要。`kanji.rom` は任意。上流の7032には別機種向けの `initiate.rom` もあるため、両方あれば `initex.rom` を優先する。[起動対応の範囲](FM77AV20EX.md)も参照。

代替BASICの7T-BASIC 3.1には互換性の制限がある。たとえば、F-BASICの中間コード形式で保存したテープを読めない。ROM内の特定アドレスを直接呼び出すソフトも動かないことがある。こうした場合は手元の機種付属ROMに切り替える。代替ROMと東雲フォント由来の漢字字形の利用条件は[第三者のライセンス表示](THIRD_PARTY_NOTICES.md)を参照。

## FM-7の起動モード

起動スクリプトでは `BOOT DOS` または `BOOT BASIC` で選択できる。コマンドラインの `--boot` を明示するとそちらが優先される。

| 起動オプション | ブートROM | リセット直後の `$8000～$FBFF` |
|---|---|---|
| `--boot basic`（既定） | `boot_bas.rom` | BASIC ROM |
| `--boot dos` | `boot_dos_a.rom`、なければ `boot_dos.rom` | RAM（64 KiB RAMモード） |

FM-7では選択したブートROMに加え、どちらのモードでもBASIC ROMとサブシステムROMが必要。DOS起動後も `$FD0F` の読み出しでBASIC ROM、書き込みでRAMに切り替わる。リセットすると選択した初期状態に戻る。DOS用ROMのサイズやCRC32が合わない場合は別のROMに切り替えずエラーで停止する。

`--boot dos` はFM-7専用。`--model fm77av20ex` との併用はエラーになる。OS-9のディスクは各自で用意する。[起動例](../README.md#fm-7のdos起動os-9など)を参照。

## 対応するファイルとCRC32

`src/rom.fs` はファイル全体のサイズとCRC32を照合する。次のどちらかに一致するものだけを受け付ける。

| 用途 | 受け付けるファイル名 | バイト数 | 手元のROM | 7032 Alternative ROMs |
|---|---|---:|---|---|
| FM-7 BASIC | `fbasic300.rom`、`fbasic30.rom`、`7tbasic3.rom` | 31744 | `87C98494` | `5A75611F` |
| FM-7 BASIC起動 | `boot_bas.rom` | 512 | `C70F0C74` | `8016D771` |
| FM-7 DOS起動 | `boot_dos_a.rom`、`boot_dos.rom` | 512 | `BF441864` | `8D64D2CE` |
| AV20EX BASIC | `fbasic30.rom`、`7tbasic3.rom` | 31744 | `A96D19B6` | `5A75611F` |
| AV20EX イニシエータ | `initex.rom`、`initiate.rom` | 8192 | `785CB06C` | `F1A94B11` |
| サブシステム | `subsys_c.rom` | 10240 | `24CEC93F` | `C3C39870` |
| 漢字（任意） | `kanji.rom` | 131072 | `62402AC9` | `3EBFCFA4` |

FM-7用の必須3種は2026年12月16日、漢字ROMは同月18日、AV用のBASICとイニシエータは同月28日に手元のファイルからCRC32を算出し、ローダーで照合した。手元のROMの出自は特定できていない。FM-7のSHA1は [PLAN.md](PLAN.md) に記録している。

`kanji.rom` は任意。選択したROMフォルダーにあれば自動で読み込む。ファイルがない場合もBASICを起動でき、漢字データの読出しはFFを返す。存在するがサイズ・CRCが合わない場合や、読出しに失敗した場合はエラーとして停止し、無視して続行しない。別フォルダーの読込に失敗した場合も古い漢字ROMを使い続けない。

FD20/21へ16ビットの行アドレスを設定し、FD22/23から左右8ドットのバイトを読む。読出しでアドレスは自動加算しない。リセットではアドレスを0へ戻し、読み込み済みROMを保持する。対応は128KiBのROMだけで、第二漢字ROMやバンク切替は含めない。

F-BASICは表のファイル名の順で探し、最初に見つかったファイルを照合する。名前が合っていても、サイズやCRC32が違えば拒否する。7032 Alternative ROMsを更新してCRC32が変わった場合は、更新内容を確認したうえで、この表と `src/rom.fs` の許可値を更新する必要がある。

## ヘッドレス起動の確認

リポジトリのルートから `sigma tools/boot.fs` を実行する。180フレーム動かし、共有RAMへのコマンドとコンソールの文字、CPUの状態を出力する。画面は描画しない。

`sigma tools/boot.fs --roms <ROMフォルダー>` で配置先を変更できる。`--roms` にはフォルダー名が必須。`--help` で使い方を表示する。手元のROMで `F-BASIC Version 3.0`、`30530 Bytes Free`、`Ready`、7032で `30528 bytes free`、`Ready` を確認した。

ディスク起動用ROMは、このBASIC起動用ローダーでは読み込まない。漢字ROMは上記のとおり任意で読み込む。
