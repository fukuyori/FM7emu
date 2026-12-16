# 引継ぎ(2026-12-16 17:30 時点)

## 状態

| 項目 | 状態 |
|---|---|
| Git | `main...origin/main`、差分なし。最新は 8b0476b(6809 CPU)。リモートは https://github.com/fukuyori/FM7emu |
| tque | #1872「FM-7(その後に FM-77AV を検討)」の下。段階 0(#2797)と段階 1(#2798)は完了。次は段階 2(#2799)。段階 3〜7 は #2800〜#2804 |
| 試験 | `.\scripts\test.ps1` で `tests/cpu.fs` の 166 件が合格。`sigma tools/cputest.fs` で cputest が「All Tests succeded」 |
| C64 | 別リポジトリ `D:\home\source\forth\C64emu`(7feada3)。tque #1873 は完了になっている |

## 読む順

1. `docs/PLAN.md`: 決定済みの仕様、流用する部品、構成、段階、決定事項
2. `docs/SOURCES.md`: FM-7 のハードウェアの事実と出典、移植元と検証用の資料のライセンス
3. `src/cpu/6809.fs`、`src/cpu/bus.fs`: CPU と、CPU ごとのページ表

## 決定事項(すべて利用者の回答)

- FM-7 を先に作り、FM-77AV は後で検討する。
- 範囲は、ディスクのゲームが動くまで。FM 音源カード(YM2203 の FM と SSG、ジョイスティック端子)を含む。カセット、プリンター、RS-232C、漢字は範囲外。
- キー配置は C64 と同じ方針。文字キーは位置で割り当て、通常のキーを PC の特殊キーに割り当てない。Insert と CapsLock は使わない。
- ROM は機種付属のもの(`roms/fm7/`)と 7032 Alternative ROMs の両方を受け付け、CRC32 で照合する。どちらでもない ROM は拒否する。
- Web の資料を調べてよい。他のエミュレーターのコードは取り込まない。MAME は動作の事実を確かめるためにだけ読んだ。
- 6809 は cmarrin/6809(MIT)の移植。flexemu(GPL-2.0)と emu6809(GPL-3.0)のコードは取り込まない。

## 手元の資料と道具

| 場所 | 内容 |
|---|---|
| `roms/`(Git の対象外) | 機種付属の ROM。`roms/fm7/` に fbasic300、boot_bas、boot_dos_a、subsys_c、kanji。SHA1 は PLAN.md |
| `disks/`(Git の対象外) | ゲームのディスクイメージを置く場所。まだフォルダーが無い |
| `D:\home\source\asm\7032AltROMs` | 代替 ROM(MIT)。`roms/` にビルド済み、`docs/BUILD.md` にメモリーマップと固定エントリーポイント、`src/devtest/` にサブシステムの試験 |
| `D:\home\source\c\6809` | 6809 の移植元(MIT) |
| `D:\home\source\cpp\flexemu` | cputest の原本 `src/tools/cputest.txt`(GPL-2.0、検証専用) |
| `D:\home\source\forth\PC8801emu` | YM2203 の FM(中核は BSD-3-Clause、接続部分は MIT)と D88 の読み込み |
| `D:\home\source\forth\C64emu` | 窓、音声、入力、ゲームパッド、配布用スクリプトの手本 |
| 仕様書のスキャン | https://archive.org/details/FM7SystemSpecifications |

### cputest の作り直し

`build/` は Git の対象外なので、新しい環境では作り直す。

1. lwasm 4.23 を WSL の Ubuntu でビルドする。`D:\home\source\c\6809\lwtools` を作業用フォルダーに写し、そこで `make` を実行して、できた `lwasm/lwasm` を `build/tools/` に置く。元のフォルダーではビルドしない。
2. `python -I tools/cputest_prep.py D:/home/source/cpp/flexemu/src/tools/cputest.txt build/cputest/cputest.asm`
3. WSL で `build/cputest` に移り、次の 2 つを実行する。
   - `../tools/lwasm --6809 --format=srec --output=cputest.s19 cputest.asm`
   - `../tools/lwasm --6809 --format=srec --output=flexstub.s19 ../../tools/flexstub.asm`
4. `sigma tools/cputest.fs`

## 次の作業: 段階 2(#2799)

目標は、機種付属の ROM で F-BASIC の起動画面が出ること。30 分を超えるので、子タスクに分けてから始める。分け方の案は次のとおり。

1. **ROM の読み込みと照合**: 両方の ROM の CRC32 を記録し、機種付属と 7032 のどちらも受け付ける。ファイル名は `roms/fm7/` の構成と、7032 の名前(`7tbasic3.rom` は `fbasic30.rom` として読まれることが多い)の両方に対応させる。
2. **メインのメモリー**: $0000〜$7FFF の RAM、$8000〜$FBFF の F-BASIC ROM と裏 RAM($FD0F の読み出しで ROM、書き込みで RAM)、$FC00〜$FC7F の RAM、$FE00〜$FFFF のブート ROM。
3. **サブのメモリー**: $0000〜$BFFF の VRAM、$C000〜$D37F の RAM、$D800〜$FFFF のサブシステム ROM。
4. **共有 RAM と制御**: メインの $FC80〜$FCFF とサブの $D380〜$D3FF を同じ 128 バイトにする。メインの $FD05(HALT、CANCEL、BUSY の読み出し)と、サブの $D402(CANCEL の応答)、$D404(ATTENTION)、$D40A(BUSY)をつなぐ。
5. **2 個の CPU の交互実行**: `CPU-SWITCH` で、一定のサイクル数ずつ交代する。HALT 中のサブは進めない。初期の間隔は 1 ライン(約 127 サイクル)とし、起動の様子を見て調整する。
6. **起動の確認**: ヘッドレスで動かし、VRAM からの画面の再現は段階 3 で行う。段階 2 では、サブの共有 RAM に届くコマンドと、コンソールバッファ($C000〜)の文字で、F-BASIC の起動メッセージを確かめる。

## 注意点

- Sigma では、ローカル変数の名前が同じ名前の語を隠す(大文字と小文字は区別しない)。過去に `to` と `pads` で不具合になった。
- 既存の語と同じ名前を定義すると「WARNING: SAME NAME WORD EXISTS」が出る。C64 では BIT と SAVE-PNG で起きた。
- `{ }` のローカル変数と DO ループは、ファイルの最上位では使えない。
- Git Bash の sed で `/パターン/` を使うと、MSYS がパスに書き換える。python か PowerShell を使う。
- 試験は `.\scripts\test.ps1` を PowerShell から実行する。
- 6809 で根拠が推測にとどまる値は、IRQ と NMI に入るときのサイクル数(19)、FIRQ のサイクル数(10)、大きさの違うレジスター同士の TFR/EXG。
- 資料の食い違い(ATTENTION の線、サブの NMI と CANCEL)と未確認の事項は、`docs/SOURCES.md` の各節と「未確認の事項」にある。

## 作業規則(利用者の指示の要点)

- 回答と文書は日本語で書く。謝罪しない。推測には「※推測です」と書く。
- 質問には先に答え、実装は依頼されてから行う。レモンにしか決められない事項は、課題の概要・選択肢・利点と欠点・推奨を揃えて、1 つずつ確認する。
- 各タスクの開始時に、番号・名前・終了予定時刻を示す。30 分を超える作業は子タスクに分ける。並行できるタスクには `[P]` を付ける。
- tque の更新はメインだけが行う。タスクの完了時は、検証してからコミット・プッシュし、リモートを確かめて tque に記録する(タスクごとのコミット・プッシュは許可済み)。
- 報告の直前に `git status -sb`、`git log --oneline -3`、試験の実行で状態を確かめる。
- ROM とゲームは Git に登録しない。配布物(ZIP、インストーラー)は利用者が `-Sign` 付きで作る。タグとリリースは明示された場合だけ行う。
