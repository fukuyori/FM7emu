# 引継ぎ(2026-12-16 段階3の確認待ち)

## 現状

- 段階0・1に続き、段階2「メモリー、共有RAM、HALT/BUSY、ブート、ROM照合」を実装し検証した。
- tqueの親は #1872。段階2は #2799、子タスクは #2814 ROM照合、#2815 メモリー、#2816 統合・起動検証。番号は振り直されることがあるので開始前に再照合する。
- 段階3 #2800は実装とヘッドレス検証まで進めた。#2818 映像、#2819 キー入力回路は検証・コミット・プッシュ・リモート確認後に完了。#2820の子#2822 GRAPH・カナ変換、#2823 残キーとBASIC確認を追加し、実装と試験を行った。残るのは実際の窓でのキー操作確認。
- キー配置と窓操作はすべて承認済み。起動手順はルートの `README.md`、仕様書との照合は `KEYBOARD.md`。利用者の窓操作許可後も画面操作ツール側が `Computer Use was not approved to use FORTH Sigma` として拒否したため、実キー入力は未検証。手元での確認手順は `MANUAL_TEST.md`。利用者の許可不足とは扱わない。
- コミットとプッシュはタスクごとに許可済み。最新のGit状態とtqueの完了状態は、それぞれのコマンドで確認する。

## 検証結果

PowerShellから `.\scripts\test.ps1` を実行し349件合格(basic 11、cpu 166、host-keys 88、keyboard 13、machine 16、memory 28、rom 7、video 20)。`sigma tools/cputest.fs` も `All Tests succeded`、`CPUTEST OK` を確認。

`tools/boot.fs` は180フレームのヘッドレス診断用。共有RAM $FC82 への非ゼロ書き込みと、サブのコンソールバッファを出力する。

- `sigma tools/boot.fs`: 手元のROMで共有コマンド33件、`FUJITSU F-BASIC Version 3.0`、`30530 Bytes Free`、`Ready` を確認。
- `sigma tools/boot.fs --roms D:/home/source/asm/7032AltROMs/roms`: 代替ROMで共有コマンド142件、`30528 bytes free`、`Ready` を確認。
- `--help` の出力と、`--roms` の値省略時のエラーも実行確認した。
- 段階3では `sigma play.fs --headless --frames 700 --type tests/data/basic.txt --png build/basic.png` でLIST、RUNの計算結果80235、赤いLINEを確認。7032でも同じBASICを実行し画像を保存できた。
- `tests/basic.fs` ではGRAPHの人($FD)とカナのチ($C1)をホスト側のキー変換から入力し、固有ROMの入力行とPRINTの出力へ届くことも確認した。
- 窓の作成・120フレーム実行・終了コード0を確認した。窓での実キー入力は未検証。音、ディスク、ゲームは未実装。

## 実装

読む順は `PLAN.md`、`SOURCES.md`、`ROMS.md`、以下のソース。

| ファイル | 内容 |
|---|---|
| `src/rom.fs` | BASIC、BASICブート、サブROMのサイズ・CRC32照合と読み込み |
| `src/main.fs` | メインRAM、BASIC ROM/裏RAM、ブートROM、ベクターRAM、I/O |
| `src/sub.fs` | VRAM、サブRAM・ROM、表示制御状態、サブI/O |
| `src/shared.fs` | 128バイト共有RAM、HALT/BUSY、CANCEL IRQ、ATTENTION FIRQ |
| `src/machine.fs` | 電源投入、127サイクル単位で2CPUを交代、サブNMI、コンソール検索 |
| `src/video.fs` | 640×200画像、パレット、スクロール、プレーン制御 |
| `src/keyboard.fs` | 9ビットキーラッチ、ACK、メインIRQ/サブFIRQの切替 |
| `src/host-keys.fs` | JIS位置対応、長押し、確定済みの操作キー |
| `src/host-modes.fs` | GRAPH、カナ、制御文字の変換とカナ切り替え |
| `src/player.fs`、`play.fs` | 窓、CLI、ヘッドレス画像保存、BASICテキストの自動入力 |
| `src/cpu/` | 段階1の6809とCPUごとのページ表 |

`FM7-POWER` はメモリーを初期化して両CPUをリセットする。先に `ROM-LOAD (directory length --)` を呼ぶ。`MACHINE-RUN (frames --)` で進める。

メインの共有RAMはサブがHALT中だけ読み書きできる。BASIC ROM可視中の書き込みは裏RAMに届く。$FFE0-$FFFFはRAM。機種付属と推測しているブートROMの末尾32バイトはすべてFFだったので、リセットベクターをブートROMから読むとFFFFへ進んでしまう。MAMEで確認した互換処理に合わせ、電源投入時にRAMのリセットベクターをFE00へ初期化した。実機の供給回路は未確認。

## 残っている制約と判断

- 127サイクルは初期の交代間隔。262回を1フレームとしており、正確な映像タイミングとゲーム互換性は後で検証する。
- サブNMIは20msごと、HALT中は発生させない。HALT中のサブの経過サイクルは進め、再開後に停止期間の命令をまとめて実行しない。
- 未実装I/Oは暫定FF。メインタイマー・音源・FDCは後続段階。キーの割り込み経路とBREAK/ATTENTIONの合成は実装した。タイマー追加時はメインIRQの全要因を合成する必要がある。
- GRAPH/カナのコード表は一次仕様書のp1-29〜34を画像として照合し実装した。タイマー解除、ブザー、FDC、FM音源カードの未確認点は `SOURCES.md` を参照。
- 利用者の承認済み・実装済み: PF1-PF10=F1-F10、F11=BREAK、Ctrl+F11=リセット、F12=終了、左Alt=GRAPH、右Alt=カナ切り替え、End=DUP、Ctrl+Delete=EL、Shift+Home=CLS、Ctrl+Backspace=INS。
- 長押しは最後のキーのみ。モードやShift変更で停止し、Ctrl+Shift+0/1で繰り返しを停止・再開する。1フレーム内で同時に押された複数キーの時系列は取得できず、その場合はスキャンコード順で扱う。
- リセット時は自動入力を停止する。Ctrl+F11を押し続けたときに毎フレームリセットしないよう、押下状態を保持する。自動入力はReadyだけで開始せず、サブへの入力要求も確認する。先頭文字欠落の原因とLISTの数値型記号については `SOURCES.md` に記録した。
- 通常の文字キーは位置で対応させる。InsertとCapsLockは使わない。他エミュレーターのコードを取り込まない。

## 資料・資産

ROMの名前とCRC32は `ROMS.md`。`roms/` と `disks/` はGit除外。disksには利用者が置いたZIPがあるが、今回内容は読んでいない。ROMとゲームをGitHubや配布物に含めない。

指定済み参照先: `D:/home/source/asm/7032AltROMs`、`D:/home/source/c/6809`、`D:/home/source/cpp/flexemu`、`D:/home/source/forth/PC8801emu`、`D:/home/source/forth/C64emu`。Web資料の調査は許可済み。6809移植元はcmarrin/6809(MIT)。flexemuのcputestは検証専用でGPLコードを取り込まない。FM音源の流用予定部分にはBSD-3-Clauseがある。

### cputestの作り直し

`build/` はGit除外なので、新しい環境では再生成する。

1. lwasm 4.23をWSL Ubuntuでビルドする。`D:/home/source/c/6809/lwtools` を作業用フォルダーに写し、そのコピーでmakeする。元のフォルダーではビルドしない。できた `lwasm/lwasm` を `build/tools/` に置く。
2. `python -I tools/cputest_prep.py D:/home/source/cpp/flexemu/src/tools/cputest.txt build/cputest/cputest.asm`
3. WSLで `build/cputest` に移り、次を実行する。
   - `../tools/lwasm --6809 --format=srec --output=cputest.s19 cputest.asm`
   - `../tools/lwasm --6809 --format=srec --output=flexstub.s19 ../../tools/flexstub.asm`
4. `sigma tools/cputest.fs`

## 作業規則

- レモンへの説明と文書は自然な日本語で簡潔に。質問には先に回答し、重大な不明点を推測で実装しない。仮説・未検証を明示する。
- 各タスク開始時に番号・名前・終了予定時刻を示す。30分以上なら子タスクへ分割。並行可能な名前は[P]で始め、担当範囲を分ける。tque更新はメインのみ。
- 検証後にコミット・プッシュし、リモート確認後にtqueへ記録する。タグとリリースは別途依頼時のみ。次の実行可能な作業へ進み、レモンの判断が必要なところで確認する。
- 配布物は利用者が-Sign付きで作る。リリースビルドとInno Setupのスクリプトは段階7。署名はCODESIGN_CERT、実行ファイル・インストーラー・アンインストーラーが対象。
- リポジトリ外・外部データへのアクセスは原則許可が必要。指定済みの参照先と共有先、GitHub、AppData、.configは許可範囲。
- Sigmaはローカル変数名と語名が衝突する(大小文字を区別しない)。トップレベルでローカル変数とDOループを使わない。試験はPowerShellから実行する。
