# Sigma FM-7

FORTH/Σ 0.15.3 全部入り版で動かすFM-7エミュレーター。BASIC、映像、キー入力、タイマー、PSG・BEEP、音声出力、2Dディスクの読み書きを実装した。F-BASIC V3.0L10で起動・FILES・LOAD・SAVEを確認した。利用者が音の出力を確認済みだが、音量が小さい点が残る。

## 起動

利用者が用意したROMを `roms/fm7/` に置き、リポジトリのルートで実行する。対応する名前とCRC32は [docs/ROMS.md](docs/ROMS.md) を参照。

```powershell
sigma play.fs
sigma play.fs --help
```

窓は既定で640×400。640×200の画像を縦に2倍にして表示する。文字キーはJIS配列上の位置で対応させる。US配列での記号入力は未確認。

| PCのキー | 動作 |
|---|---|
| F1～F10 | PF1～PF10 |
| F11 | BREAK |
| Ctrl＋F11 | リセット。ファイルからの自動入力も停止 |
| Ctrl＋F1／F2 | ドライブ0／1の交換画面。表示中はエミュレーションと音声出力を一時停止 |
| F12 | 終了 |
| 左Alt | 押している間GRAPHモード |
| 右Alt | カナモードの切り替え。再度押すと英数へ戻る |
| End | DUP |
| Ctrl＋Delete | EL |
| Shift＋Home | CLS |
| Ctrl＋Backspace | INS |
| Shift、Ctrl | 文字の切り替え、制御文字 |
| Esc、Tab、Backspace、Enter、Home、Delete、矢印 | 同名のFM-7キー |

InsertとCapsLockは使わない。モードの優先順位はCtrl、GRAPH、カナ、英数の順。GRAPHではShiftの有無で文字を変えない。カナではShift付きの文字が定義されていないキーからは文字を出さない。

音を出さずに起動する場合は `sigma play.fs --mute`。BEEP・PLAYの確認用コマンドと音のモデルの制約は [docs/AUDIO.md](docs/AUDIO.md) を参照。

## ディスク版BASIC

利用者が用意したFM-7用の2Dディスクを指定する。次は確認済みの手元のイメージ名を使った例。

```powershell
sigma play.fs --disk0 'disks/F-BASIC V3.0L10 System Disk (1982)(Fujitsu)(JP).d77'
```

`How many disk drives ?` と `How many disk files(0-15)?` にそれぞれ `2` と入力するとReadyへ進む。FM77AV用のV3.3は今回の対象外。

`--disk1 FILE` で2台目、`--image0 N`／`--image1 N`で連結ファイル内のイメージを0から選ぶ。元ファイルは上書きしない。変更分を終了時に保存するには `--save-dir0 NEW_DIR`／`--save-dir1 NEW_DIR` を指定する。まだ存在しないフォルダーへ、連結全体を `disk.d77` として出力する。書き込み保護はディスクヘッダーに従う。

Ctrl＋F1／F2ではファイルのパス、イメージ番号、保存先の新しいフォルダーを入力できる。Insertで交換、Ejectで取り外し、Saveで変更分を別ファイルへ保存する。未保存なら通常の交換・取り外しを止める。破棄する場合のみDiscard and ejectを使う。CloseかEscで戻る。起動後に初めてディスクを入れた場合はCtrl＋F11で再起動する。

GUIで未保存のまま終了すると保存・破棄の画面へ進み、Close/Escで終了を取り消せる。処理の例外や保存失敗が起きた場合は、Windowsでは `%LOCALAPPDATA%/FM7emu/recovery/` 配下の新しいフォルダーへ救済保存し、保存先を表示する。この環境変数が無い場合は `build/` を使う。救済も失敗した場合、GUIでは保存か明示破棄まで画面を維持する。ヘッドレスで救済にも失敗すると未保存の変更はプロセス終了後に失われる。`--discard-changes` を指定した場合は終了時の変更を破棄する。

対応範囲と検証結果は [docs/DISKS.md](docs/DISKS.md)。交換画面の実キー操作は利用者による確認待ち。

長押しでは最後に押したキーだけを繰り返す。モードやShiftを変えると繰り返しを止める。Ctrl＋Shift＋0で繰り返しを停止し、Ctrl＋Shift＋1で再開する。複数キーを同じフレーム内で押した場合の時間順序は取得できないため、その場合はスキャンコード順で処理する。

## ヘッドレスでの確認

```powershell
.\scripts\test.ps1
sigma tools/cputest.fs
sigma play.fs --headless --frames 700 --type tests/data/basic.txt --png build/basic.png
```

`--headless` には `--frames N` が必須。`--type FILE` はASCIIのBASICテキストを、ROMのキー入力要求に合わせて送信する。LFとCRLFを受け付ける。`--png FILE` は最終画像を640×200で保存する。`build/` はGit除外なので、新しい環境で画像を保存するときは保存先フォルダーを先に用意する。

試験用BASICはプログラムを入力して `LIST`、`RUN` を実行し、計算結果 `80235` と赤い線の描画を確認する。固有ROMは数値のLIST整形で行末に `!` を付ける場合がある。今回の数値では、そのROM内の処理が実行されることを命令ログで確認した。

ROMがない環境では、それを必要とする試験をスキップする。cputestの再生成手順は [docs/HANDOFF.md](docs/HANDOFF.md) にある。

## 確認できた範囲

手元のROMと7032 Alternative ROMsで起動とBASICの実行、画像出力を確認した。窓の作成・120フレームの実行・終了も確認した。2026-12-16に利用者が実キーによるPRINT、GRAPH・カナ、BREAK、リセット、終了を確認し、全項目OKと報告した。キー配置・長押し・操作要求は入力状態を再現した自動試験でも確認している。

ROMやゲームは同梱せず、Gitにも登録しない。CPU・音源・D88パーサーの移植元の表示とライセンスは `licenses/` と各ソース、調査の根拠と残っている制約は [docs/SOURCES.md](docs/SOURCES.md) を参照。
