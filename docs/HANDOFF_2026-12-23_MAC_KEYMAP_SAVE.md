# 引き継ぎ：Macキー割当・保存試験（2026-12-23 21:53 JST）

**過去時点の記録。** 保存・再読込とMacキー受入れは2026-12-24に完了し、当時の試験processは終了した。現在の再開先は[通常の引き継ぎ](HANDOFF.md)を読む。[保存結果](MACOS_SAVE_VALIDATION_2026-12-24.md)と[窓close調査の終了](MACOS_WINDOW_CLOSE_2026-12-24.md)を優先し、この記録だけを根拠に旧GUIを再開しない。

ロクから次の担当への引き継ぎ。レモンの「引き継ぎを作成して」により、ここで実装と新しい試験を止めた。Macの現在の試験本体は終了・再起動していない。

## 最初に読むこと

**次は#3748のreadonly SAVEの表示結果から再開する。** 最後に案内した操作は次の2行だが、この案内に対する結果報告はまだ受け取っていない。

```basic
10 PRINT 12345+67890
SAVE"MAC3289"
```

期待する表示は`Disk Write Protected`。引き継ぎ時にA/Bとも原本と同じハッシュだった。現在の窓とログを読み、レモンへ操作済みか・何が表示されたかを確認して続ける。ゲスト内の入力済みプログラムが残っている可能性があるので、先にNEWやリセット、再起動をしない。

## 作業環境・Git

- Windows作業場所：`D:\home\source\forth\FM7emu`、PowerShell。
- ブランチ：`main`。HEAD、`origin/main`、`git ls-remote origin refs/heads/main`はすべて`1906cff002aab28e0941b851dee667490f5cc4aa`。
- 今回のコード・試験・文書はワークツリーに保持している。最新AGENTSの「依頼の中で明示された場合だけ」に従い、今回の差分のコミット・プッシュは行っていない。タグ・リリースも作成していない。
- 既存の`tools/__pycache__/`が追跡外で存在する。引き継ぎ作業で削除しない。
- ROM/D77/画像/生ログは`build/`と指定私有共有先だけで扱う。Gitへ加えない。
- Sigma本体はレモンが準備・導入する。こちらでビルド・インストールしない。
- tqueの更新はメインだけ、進捗はauto。質問と実装を区別し、未決のキーを推測で増やさない。

## 稼働中のMac試験

| 項目 | 引き継ぎ時の値 |
|---|---|
| SSH | `fuk@192.168.12.16` |
| 指定共有先 | `~/Dropbox/.agent/FM7emu` |
| 現在root | `~/Dropbox/.agent/FM7emu/macos-save-3289-20261223` |
| 実体root | `/Users/fuk/Library/CloudStorage/Dropbox/.agent/FM7emu/macos-save-3289-20261223` |
| guardian / Sigma | PID8214 / PID8215。再開時に`active.json`と実processを照合する |
| 起動 | `/usr/local/bin/sigma observe-settings.fs --fm-engine forth --keymap mac --disk0 disks/操作確認A.d77 --png build/final.png` |
| Sigma | 導入済み0.15.7、SHA256 `6250a875cb37814367c04a2bc97153b2360d9624860b8df65e788ff47c08a790` |
| 入力ソース | live TIS queryで`com.apple.keylayout.ABC`/ABC |
| 音量 | output63%、mute false。input50%、alert100%。自動変更しない |
| 変更を許可した媒体 | このrootの`disks/操作確認A.d77`だけ |
| 保護対象 | 原D77、B、runtime/include、source、ROM等211ファイル。21:53時点で差異0 |

A/Bの初期SHA256はいずれも`fc09980daa3045224db1c485b53fe79792755434061bc8f6d8d59f0b1b0133f6`。引き継ぎ時も両方一致していた。原D77は`~/Dropbox/.agent/FM7emu/native-product-macos-20261222-2148-irqfix/disks/F-BASIC V3.0L10 System Disk (1982)(Fujitsu)(JP).d77`。

現在rootの記録：

- `manifest.json`：固定入力と音量基準。Aは書込対象として固定リストから分けた。
- `media-before.json`：A/B初期ハッシュ。
- `active.json`、`session.log`、`guardian.log`。
- `build/picker.log`：実ファイル選択の戻り値。取消は空戻りでForthイベントを出さない。
- `source-original-hashes.json`：計測用wrapperを入れる前のsource。
- `handoff-snapshot-20261223.json`：今回の稼働中スナップショット。
- `results.json`、`hashes-after.json`、`build/final.png`は終了後にguardianが保存する。引き継ぎ時点では`results.json`はまだ作られていない。

private observerは実処理へ委譲して、dialog/ACCEPT/reset前後の`SD-STATE`、媒体状態、実scan、カナ状態変化を記録する。resetはphase4/5、dialogはphase0/1、イベントはphase2/3。製品repoへ計測wrapperを入れてはいない。

準備script等は`macos-save-3289-20261223-upload/`、Windows側は`build/macos-save-3289-20261223/`。現在rootが稼働中なのでprepareを再実行しない。

## 確定したMacキー

レモンが明示した割当。起動時に`--keymap mac`が必要。省略時はWindows/Linuxと共通の`standard`で、自動OS判別は行わない。

| キー | 動作 |
|---|---|
| F1～F10 | そのままFM-7のPF1～PF10 |
| Option＋F1 | 設定画面 |
| Option＋F2 | カナ／英数切替 |
| Option＋F3 | BREAK |
| Option＋F11 | リセット |
| 無修飾F12 | 正常終了 |
| 左Option＋文字 | GRAPH |

左右Option対応。本体操作にはCtrl/Shift/Commandを重ねない。Macの旧Shift＋Optionカナ、Shift＋BSのBREAK、右Option単独カナ、Ctrl＋F1/Ctrl＋F11の本体操作は新割当へ整理した。標準profileには先行タスクで追加したShift系を残している。HEADとの比較では標準profileにも追加差分があるため、「Windows/LinuxのコードをHEADから変更していない」とは言わない。

右Optionがない、CapsLockは使えない、というレモンの条件がある。「あいう」はIME窓が開くため不採用。Mac側がひらがなだと普通の文字入力でもIME窓が出るのでABCで使う。Shift＋Enter、Command系への統一、F1～F4を本体操作へ変える案は採用していない。

## 完了した範囲とコード差分

- #2965 Linux実操作は#3284/#3285/#3286を完了。計算・実キー・音声・設定操作・保存/別process読込・許可解除を照合。[Linux記録](LINUX_MANUAL_VALIDATION.md)。
- #3287 Mac基本実操作、#3288 Mac設定実操作は完了。[Mac記録](MACOS_MANUAL_VALIDATION.md)。
- #3737の実装・試験・文書・読取レビュー・通常キー実操作は完了し、#3746の実機長押し確認だけを残した。
- `src/disk-settings.tcl`：ドライブ0/1の右寄せ・変更/表示時の末尾表示、同じpath更新で手動scroll維持。媒体更新時の再配置を除去。テープ欄は対象外。
- `src/host-keys.fs`、`src/host-modes.fs`：Mac/standard分離、予約PFの消費、同時action抑止、押下同期、MacのCommand入力消費。標準用BS抑止とCommand時repeat設定の境界漏れもレビューで修正。
- `src/player.fs`：`--keymap mac|standard`とhelp。reset時のprofile/保持状態は既存の保存復元を利用。
- 新試験：`tests/host-keys-macos.fs`、`tests/player-keymap.fs`。既存host/keypadとTcl表示/位置の回帰も更新。
- README、KEYBOARD、PLATFORM_TESTS、各実操作記録を更新。[キー全体レビュー・検討履歴](MACOS_SPECIAL_KEYS_REVIEW.md)の先頭に確定表がある。

## 検証済みの根拠

3OSの導入済みSigmaで、最終sourceの関連9試験が各921件成功、skipなし：host-keys146、host-keys-macos144、player-keymap8、keyboard13、keypad428、keypad-joystick131、disk-ui34、disk-layout1、disk-zip-ui16。Tcl表示検査は内側39条件、layoutは内側20条件。実helpとCLI6ケース（省略、mac、standard、上書き、不正値、値欠落）も成功。runtime hashは前後一致。

証拠は各OS共有先`FM7emu/mac-keymap-3737-20261223-final/`とWindows`build/mac-keymap-3737-20261223/`。この変更後に全試験一式を走らせたとの主張はせず、上記の対象9試験として扱う。

Mac実機の直前runは`macos-keymap-3737-20261223-run2`。無修飾F1～F10全受信、4Option操作、カナ状態反転、reset、`Break In 10`/Ready、F12によるexit0を照合。設定3回のframe/cyclesは各前後一致し、閉じた後は進行。A保持取消・B交換・排出、readonly/dirty0もログに一致した。固定211hashとvolume63保持、所有group/Sigma残存なし。

このrunのOptionF11観測間隔は約91msで、2秒保持の実機根拠にはしない。単体試験で保持・復帰の動作は検証済み。OptionF1の押下/解放間隔はdialog中の観測停止を含むため物理保持時間には使わない。

## tqueと再開手順

| task | 残る内容 |
|---|---|
| #3748（親#3289） | readonly SAVE表示結果を受領後、許可してSAVE/NEW/LOAD/RUN80235、reset/再挿入で許可解除 |
| #3746（親#3737） | 上記resetをOptionF11で2秒保持し、繰返しresetしないことを実機で追加照合 |
| #3749（親#3289） | 保存後F12終了、記録照合、保存Aのbyte一致copyを別processでreadonly LOAD/RUN80235 |
| #3744 | 窓close後にプロセスが残った条件の切り分け。F12正常終了とは別課題 |
| #2966 | 上記を残すMac検証の親 |

readonly SAVE拒否を確認した後の案内は、OptionF1→drive0の書込許可ON→設定を閉じ、次の順に実操作してもらう。

```basic
SAVE"MAC3289"
NEW
LOAD"MAC3289"
RUN
```

80235を確認してから、OptionF11長押しreset後の許可OFF、再許可後の同じA再挿入による許可OFFを確認する。再びLOAD/RUN80235、F12終了後にguardian/固定hash/保存Aのhashを回収する。Aの正常変更を固定入力の異常と取り違えない。別processでの再読込root/scriptはまだ作っていないので、Linuxの再読込手順とMac guardianのvolume形式を参考に新規の専用rootを用意する。

ファイル名は大文字を使う。過去のMac実操作では小文字名がFile Not Foundとなり、大文字名で成功した。

## 窓close問題の扱い

旧`macos-settings-3288-20261223`で、レモンのclose報告後にもmain7067/native7072/wish7068が残った。sampleとwindow metadataを保存したが、どの閉じ方で何が起きたか、単独原因は確定していない。SIGTERMも停止しなかったため、PID/PPID/PGID/完全command/cwdと媒体hashを照合後、この所有process群だけを強制停止した。

guardianの結果は**exit-9**、211固定hash一致、volume63保持、残存なし。通常終了とは数えない。`stop-request.json`、`forced-stop.json`、`main-close-sample.txt`等をそのrootに保持する。その後の新Mac profile run2はF12でexit0に成功した。現在の保存試験を勝手に強制停止せず、close/F12対照は保存データを保護したreadonly段階で行う。

最初の`macos-keymap-3737-20261223`準備rootは二重起動guardで起動前に止まり、そのまま保持した。実際に受け入れたrunは`-run2`である。

## 別系統の継続事項

Linux Forth音源の供給切れ#3548は解決扱いにしない。#3591は[ForthSigma Issue #13](https://github.com/fukuyori/ForthSigma/issues/13)のスレッドCPU時計契約・レモンによる対応版導入後に受入れを進める。今回はその契約やruntimeを更新していない。詳細は既存HANDOFFとLINUX_FORTH_UNDERRUNを参照。

引き継ぎ作成後は作業を止める。稼働Macの状態を保ち、再開依頼時に現Git/tque/processと入力ソースを更新してから次の終了予定を提示する。
