# 引継ぎ(2026-12-17 Tcl/Tk設定UIの本体接続)

## 現状

- 2026-12-17: レモンが試作画面を確認し、太字ボタン・両ドライブの重複ファイル名削除を承認。その後の「実装して」に基づき、`src/disk-settings.tcl` と `src/disk-ui.fs` を本体へ接続した。通常の起動は `sigma play.fs`、設定はCtrl＋F1/F2。2ドライブを同時表示し、ファイル選択成功後に挿入表示を更新する。設定中はCPU停止、閉じると再開。書き込み許可は実ディスク処理へ接続し、閉じても保持、リセット・再挿入・収録ディスク切替で解除する。試験用リセットは本番画面に置かない。旧WinForms/PowerShellヘルパーと専用試験を削除した。
- 検証: PowerShell全体試験2475件合格後、大きい連結イメージの2件を追加し、最新の本体UI連携試験34件も合格。Tkの非表示画面試験21件は連携試験内で確認。試験用コピーで新しい画面のイベントから許可し、F-BASIC V3.0L10で同じD77へSAVE→NEW→LOAD→RUN80235、別プロセスの読み取り専用LOAD/RUN80235が成功。原本SHA256一致。通常の窓を5フレーム起動・終了コード0。保存失敗時の変更保持、救出先への保存・読み取り専用再挿入、救出失敗時の保持も人工ディスクで検証した。本体接続後の設定画面の動作はレモンが確認済みと報告した。IME、高DPI、Linux/macOSの個別確認は未実施。コミット・プッシュの結果はtque #2941へ記録する。

- 独立試作は比較用に `prototypes/` と `tools/disk-settings-prototype.fs` に残す。起動は `sigma tools/disk-settings-prototype.fs`。詳細は `prototypes/README.md`。こちらは引き続きファイルを書き換えない。本体の動作確認には `play.fs` を使う。

- 起動できないとの追加報告ではログが引数エラー(-4900)だった。以前案内した `--trace-disk-ui` を削除したため旧起動コマンドで再現。互換オプションとして再度受け付けるが診断出力はしない。旧コマンドに5フレームの上限を付け、出力リダイレクト・音声初期化を含む窓の起動と終了コード0を確認した。

- ファイル選択をWindows標準のOpenFileDialogへ置き換えた。取得済みの `build/disk-ui.log` ではクリック確定(picked=-1)を確認できたが、クリック後にマウスをOpenへ動かす途中でrowが変わり、別行のフォルダーを開いていた。旧独自一覧・ページ送り・診断用オプションは削除した。Windows PowerShell経由の標準ダイアログはUnicode/空白/引用符を含むパス、Cancel、異常終了、大量出力、EOF、子プロセス解放を自動確認し、UIとの接続も試験した。全体2454件合格。実際の標準ダイアログの選択操作は利用者確認待ち。Queued follow-up inputsは禁止されているため使わない。

- 追加依頼の保存方式とファイル選択を実装した。挿入時は必ず読み取り専用。挿入後の設定画面で明示許可すると内部保護も解除し、同じD77へ自動保存する。設定画面を閉じても許可を保持するが、リセット・Eject・再挿入で解除する（利用者の最終確定）。リセット前に未保存分を保存し、保存に失敗したらリセットしない。CLIで挿入と同時に許可するオプションは設けない。
- 同一ファイルへの再保存、外部変更の検出、実BASICの未許可SAVE拒否・挿入後の設定によるSAVE成功、別プロセスのLOAD/RUN80235を確認。Browseのフォルダー移動・日本語/空白名・描画も自動確認。最新の試験2451件とCPUTEST合格。タスク#2857/#2858。新しい画面・許可操作の実キー/マウス確認は利用者待ち。

- 段階5の2D D77/D88読み書き、2ドライブ、連結イメージ選択、CLI指定・別フォルダー保存、Ctrl+F1/F2交換画面を実装した。F-BASIC V3.0L10で起動・FILES・LOADに加え、コピー上のSAVE→NEW→LOAD→RUNと、別プロセスで保存イメージを再読込して80235を確認。元ファイルは変更していない。最新の試験は2417件とCPUTESTが合格。交換画面の描画・状態処理・保持キー・救済保存は自動確認済みだが、新しい交換操作の実キーは利用者確認待ち。`MANUAL_TEST.md` の追加3項目を使う。
- 利用者がV3.3はFM77AV用と確認したため、V3.3の起動エラー調査は今回のFM-7対象から外した。過去の停止ログは `DISKS.md` に残す。READ TRACK/WRITE TRACK、FORMAT、CPU外部IRQの配線再現、ゲーム互換性は未確認・未対応を含む。FD1FでのDRQ/INTRQポーリングは対応済み。

- 段階0・1に続き、段階2「メモリー、共有RAM、HALT/BUSY、ブート、ROM照合」を実装し検証した。
- tqueの親は #1872。段階2は #2799、子タスクは #2814 ROM照合、#2815 メモリー、#2816 統合・起動検証。番号は振り直されることがあるので開始前に再照合する。
- 段階3 #2800は完了。#2818 映像、#2819 キー入力回路、#2820 窓・キー配置・BASIC確認と、その子#2822・#2823を実装・検証した。
- キー配置と窓操作はすべて承認済み。画面操作ツール側の拒否でエージェントによる実キー試験はできなかったが、利用者が `MANUAL_TEST.md` の6項目を実施し「ぜんぶOK」と報告した(2026-12-16)。起動、PRINT、GRAPH・カナ、BREAK、リセット、終了を利用者確認済みとして記録する。
- 段階4は#2831 タイマー、#2832 PSG/BEEP、#2833 音声出力・BASIC確認へ分割して実装・検証した。利用者が再生を確認し「音が小さけどなった」と報告したため、音の出力を確認済みとする。音量が小さい点は記録し、調整は未実施。次は段階5 #2802 FDCとD77/D88。
- 最新の指示では、コミット・タグ・プッシュはその依頼内で明示された場合のみ行う。最新のGit状態とtqueの完了状態は、それぞれのコマンドで確認する。

## 検証結果

PowerShellから `.\scripts\test.ps1` を実行し397件合格(basic 11、cpu 166、host-keys 88、keyboard 13、machine 16、memory 28、music 8、rom 7、sound 20、timer 20、video 20)。`sigma tools/cputest.fs` も `CPUTEST OK`。

`tools/boot.fs` は180フレームのヘッドレス診断用。共有RAM $FC82 への非ゼロ書き込みと、サブのコンソールバッファを出力する。

- `sigma tools/boot.fs`: 手元のROMで共有コマンド33件、`FUJITSU F-BASIC Version 3.0`、`30530 Bytes Free`、`Ready` を確認。
- `sigma tools/boot.fs --roms D:/home/source/asm/7032AltROMs/roms`: 代替ROMで共有コマンド142件、`30528 bytes free`、`Ready` を確認。
- `--help` の出力と、`--roms` の値省略時のエラーも実行確認した。
- 段階3では `sigma play.fs --headless --frames 700 --type tests/data/basic.txt --png build/basic.png` でLIST、RUNの計算結果80235、赤いLINEを確認。7032でも同じBASICを実行し画像を保存できた。
- `tests/basic.fs` ではGRAPHの人($FD)とカナのチ($C1)をホスト側のキー変換から入力し、固有ROMの入力行とPRINTの出力へ届くことも確認した。
- 窓の作成・120フレーム実行・終了コード0をエージェントが確認した。実キーの6項目は利用者がすべて合格と報告。ディスクとゲームは未実装。
- 段階4で音声デバイスへの600フレームの出力を確認。送信600回、最大待機4740サンプル、バッファ切れ0、送信落ち0、終了コード0。聴取は利用者が音の出力と音量の小ささを報告。固有ROMと7032でBEEP・音階・3声和音・次のPRINTまでヘッドレスで進行した。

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
| `src/timer.fs` | 4069サイクル周期のメインタイマーとIRQ解除 |
| `src/psg.fs`、`src/beep.fs`、`src/synth.fs` | AY音源の接続、固定ブザー、48kHz合成 |
| `src/audio.fs` | Windows PCMへの出力と待機量の調整 |
| `src/player.fs`、`play.fs` | 窓、CLI、ヘッドレス画像保存、BASICテキストの自動入力 |
| `src/cpu/` | 段階1の6809とCPUごとのページ表 |

`FM7-POWER` はメモリーを初期化して両CPUをリセットする。先に `ROM-LOAD (directory length --)` を呼ぶ。`MACHINE-RUN (frames --)` で進める。

メインの共有RAMはサブがHALT中だけ読み書きできる。BASIC ROM可視中の書き込みは裏RAMに届く。$FFE0-$FFFFはRAM。機種付属と推測しているブートROMの末尾32バイトはすべてFFだったので、リセットベクターをブートROMから読むとFFFFへ進んでしまう。MAMEで確認した互換処理に合わせ、電源投入時にRAMのリセットベクターをFE00へ初期化した。実機の供給回路は未確認。

## 残っている制約と判断

- 127サイクルは初期の交代間隔。262回を1フレームとしており、正確な映像タイミングとゲーム互換性は後で検証する。
- サブNMIは20msごと、HALT中は発生させない。HALT中のサブの経過サイクルは進め、再開後に停止期間の命令をまとめて実行しない。
- 未実装I/Oは暫定FF。FDCは読み取り接続まで実装途中。キーとタイマーのIRQ、BREAK/ATTENTIONのFIRQを合成した。FDCのINTRQはFD1Fで読めるが、CPU拡張IRQは未接続。
- GRAPH/カナのコード表は一次仕様書のp1-29〜34を画像として照合し実装した。タイマー解除、ブザー、FDC、FM音源カードの未確認点は `SOURCES.md` を参照。
- 利用者の承認済み・実装済み: PF1-PF10=F1-F10、F11=BREAK、Ctrl+F11=リセット、F12=終了、左Alt=GRAPH、右Alt=カナ切り替え、End=DUP、Ctrl+Delete=EL、Shift+Home=CLS、Ctrl+Backspace=INS。
- 長押しは最後のキーのみ。モードやShift変更で停止し、Ctrl+Shift+0/1で繰り返しを停止・再開する。1フレーム内で同時に押された複数キーの時系列は取得できず、その場合はスキャンコード順で扱う。
- 音源はSigmaの理想的なYMモデルをAY16段階へ合わせたもので、実機DACの一致は未検証。固定ブザー1200Hz/205msとFD03 bit0の互換処理の根拠・相違は `AUDIO.md`。音源合成はミュートやヘッドレスでも進める。
- リセット時は自動入力を停止する。Ctrl+F11を押し続けたときに毎フレームリセットしないよう、押下状態を保持する。自動入力はReadyだけで開始せず、サブへの入力要求も確認する。先頭文字欠落の原因とLISTの数値型記号については `SOURCES.md` に記録した。
- 通常の文字キーは位置で対応させる。InsertとCapsLockは使わない。他エミュレーターのコードを取り込まない。

## 資料・資産

- 2026-12-16: 追加指定の `disks/[OS] F-BASIC v3.3 L20 (FM77AV).d77` は348848バイト、種類0x00(2D)、保護なし。80トラック項目・1280セクター、各256バイトで、全セクターステータス0。実装中の `DISK-OPEN` でイメージ0をドライブ0へ読み込み、全セクター検証と取り外しが終了コード0で成功した(`build/check-fbasic33.fs`)。ファイル名のバージョン・機種表記は内容の動作保証ではなく、FM-7での起動とBASICのバージョンは未確認。起動検証の候補にする。元ファイルは変更していない。

- 2026-12-16: 利用者指定の `disks/F-BASIC V3.4L21 System Disk (1988)(Fujitsu)(JP).zip` を確認。D77が1個で、ラベルは `F-BASIC3.4 L21`、701360バイト、ヘッダーの種類は0x10(2DD)、書き込み保護0x10。全161トラック項目・2576セクターのデータ範囲を確認し、`disks/fbasic-v34l21.d77` にコピーを展開した。ZIPは変更していない。現在のドライブ実装は種類0x00(2D)のみ受け付けるため、このイメージの起動は未検証。2DDを理由に対象機種を拡張する判断はしていない。種類の値は https://boukichi.github.io/HuDisk/DISK.html を参照。

ROMの名前とCRC32は `ROMS.md`。`roms/` と `disks/` はGit除外。利用者が置いたZIPの確認結果は上記を参照。ROMとゲームをGitHubや配布物に含めない。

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
- 各タスク開始時に番号・名前・終了予定時刻を示す。進捗はautoのままとし数値を入れない。30分以上なら子タスクへ分割。並行可能な名前は[P]で始め、担当範囲を分ける。tque更新はメインのみ。
- コミット・タグ・プッシュは依頼内の明示指示がある場合のみ行う。実施時はGit状態を確認し、検証・リモート確認後にtqueへ記録する。次の実行可能な作業へ進み、レモンの判断が必要なところで確認する。
- 配布物は利用者が-Sign付きで作る。リリースビルドとInno Setupのスクリプトは段階7。署名はCODESIGN_CERT、実行ファイル・インストーラー・アンインストーラーが対象。
- リポジトリ外・外部データへのアクセスは原則許可が必要。指定済みの参照先と共有先、GitHub、AppData、.configは許可範囲。
- Sigmaはローカル変数名と語名が衝突する(大小文字を区別しない)。トップレベルでローカル変数とDOループを使わない。試験はPowerShellから実行する。
