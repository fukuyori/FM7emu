# macOS特殊キーの見直し案（#3736）

2026-12-23のレビューと確定記録。現在の割当は直下の確定表を参照する。後半のCommand割当などは検討履歴であり、採用していない。Shift＋Enter案も実装しない。

## 確定した割当と実装（#3737）

レモンがF1～F10はアプリ内で使用できると補足し、そのままPF1～PF10へ割り当てると決定した。BREAKの「3」はF3であると回答を受けた。現在の実装は次の通りで、下記のF1～F4再配置案とCommand統一案は採用しない。

| Mac用のキー | 確定動作 |
|---|---|
| F1～F10 | FM-7のPF1～PF10 |
| Option＋F1 | 設定 |
| Option＋F2 | カナ／英数切替 |
| Option＋F3 | BREAK |
| Option＋F11 | リセット |
| F12 | 正常終了 |

起動時に`--keymap mac`で明示選択する。省略時は`standard`で、Windows/Linuxの現在の割当を保持する。OS判別の推測や、GUI初期化をキー選択のために強制する実装は用いない。Macでの旧Shift系追加・右Option単独カナ・CtrlF1/CtrlF11の本体操作は新しいOption系へ整理した。消費したF1～F3はPFへ漏らさず、複数の予約Fキーが同時なら本体操作を起こさない。左右Optionに対応し、余分なCtrl/Shift/Commandを重ねない。Command併用の文字/PF/リピート設定をFMへ渡さない。

読取レビューで見つかった標準BS抑止とCommand時リピート設定の漏れを修正し、3OSの関連9試験各921件、実help、CLIの選択・不正/欠落値等6ケースが成功した。実機受入れと設定操作#3288は#3741で完了した。2026-12-24にはWindowsの関連9試験921件と実helpを再実行して成功し、Mac実機のOption＋F11の5.195秒保持でも再リセットしないことを照合した。保存と別プロセスでの再読込も含む最終記録は[保存試験結果](MACOS_SAVE_VALIDATION_2026-12-24.md)を参照。以下は検討履歴であり、現在の割当ではない。

## 実機条件を受けた改訂案

レモンから、単独で使えるのはF1～F4とF12、Commandとの組合せではF5を避け、Optionとの組合せでは全ファンクションキーを使えると報告を受けた。この実機条件を優先し、下記のCommand系統一案を改訂する。報告された利用可否と、FM7emuでの全機能の実操作成功は区別する。

| キー | 新しい割当候補 |
|---|---|
| F1 | 設定画面 |
| F2 | BREAK |
| F3 | リセット |
| F4 | カナ／英数切替 |
| F12 | 正常終了 |
| Option＋F1～F10 | FM-7のPF1～PF10 |
| 左Option＋通常文字 | GRAPHを維持 |

F3のリセットを含め、上表は承認前の候補。Command＋F5は使わない。Mac専用profile、消費済みキーをFMへ重ねて送らない処理、長押し・復帰時の同期、テンキーと編集キーを含む一式検査は引き続き必要。Shift系の追加操作はMacの主操作から整理する。以下のCommand系の表はこの報告前の比較案として残す。

## 確認できた問題

- F11はMac側の機能が反応し、Fn＋F11でも使えなかった。Ctrl＋F1も実操作で設定を開けなかった。現在のMac設定にはF11/F12、Ctrl＋F1などの有効なOS割当がある。登録の存在と実際の奪取は区別する。
- MacのCtrl＋F1で設定画面を開けた実績は今回の作業にはない。非表示初期化や、自動試験からの画面直接呼出しの成功は別の結果である。
- 右OptionがなくCapsLockも使えないというレモンの条件がある。Sigma v0.15.7のDarwin対応表でもCapsLockとFnのキーコードはscan 0となり、通常キーとして代替操作に利用できない。
- 「あいう」はMacのIMEと競合した。ABC入力ではShift＋左Optionのカナ切替に成功した。Mac入力ソースは自動変更しない。
- 現在のShift＋左Option＋Backspaceは、カナ切替とBREAKの両方が成立する。Ctrl＋Shift＋左Option＋0/1も、カナ切替とリピート設定が重なる。個別の代替キーを追加するだけでは整理できない。
- 現在のFMキー変換はCommandを考慮しない。Command操作を追加する際は、操作に使った文字やPFをFM-7へ重ねて送らない処理が必要。

## 推奨する方針

Mac専用のキー割当を設け、アプリ操作、FM-7の特殊キー、通常文字入力を分ける。Windows/Linuxの現行割当はこの変更で動かさない。MacのOSショートカットは変更しない。

Macの主操作はCommand系にまとめ、Fキーやキーボードに存在しないキーへ依存しない。検査済みのShift＋BackspaceとShift＋左Optionを互換操作として残すかは、同時成立の解消方法を含めて承認時に決める。

| 操作 | 現行 | Mac用候補 |
|---|---|---|
| 設定を開く | Ctrl＋F1 | Command＋, |
| リセット | Ctrl＋F11 | Command＋Shift＋R |
| 正常終了 | F12 | Command＋Q |
| BREAK | F11、Shift＋Backspace | Command＋. |
| カナ切替 | 右Option、Shift＋左Option | Command＋K |
| GRAPH | 左Option | 左Optionを維持 |
| PF1～PF10 | F1～F10 | Command＋1～9、0（PF10）。届くFキーは併用候補 |
| HOME | Home | Command＋左矢印 |
| DUP | End | Command＋D |
| EL | Ctrl＋前方Delete | Command＋E |
| CLS | Shift＋Home | Command＋L |
| INS | Ctrl＋Backspace | Command＋I |
| DEL | 前方Delete | Command＋Backspace（Macのdeleteキー） |
| Escape、Tab、BS、Return、矢印 | 同名FMキー | 通常操作を維持 |
| Shift、Controlと制御文字 | FMの修飾・制御文字 | 通常のFM入力を維持。アプリ操作で消費した組合せは送らない |
| リピート停止/再開 | Ctrl＋Shift＋0/1 | FM機能として維持し、カナ切替との同時成立を解消 |
| テンキー・NumLock・テンキージョイスティック | 物理テンキーを使用、NumLock非依存 | 外付けの有無を確認し、テンキーなしの機器で必要な機能を確定する。上段数字や矢印へ無断で置換しない |
| CapsLock、Fn、「あいう」/英数 | 割当なし、又はOS入力切替 | FM操作には使用しない。Mac側ABC入力の条件を明記 |
| フルスクリーンの解除 | SigmaのControl＋Command＋F | Sigma側の予約として避ける。FMへCtrl＋Fが漏れない対照も行う |
| 設定・アーカイブ・ゲームパッド画面 | Escape、Tab、Enter、Ctrl＋F1等のTk操作 | 画面内操作も合わせて点検。閉じる/取消は既存の状態保持・救出処理を通す |

現在のMacのsymbolic hotkeys一覧には上記Command候補と同じ組合せは見つからなかった。ただし、この一覧でアプリ側の処理や他の常駐ソフトとの競合まで保証はできない。実機で一式を先に検査する。

## 実装前に決める事項

1. Command系をMacの主操作にするか、Shift系の代替追加を続けるか。前者を推奨する。
2. 検査済みShift＋Backspace/Shift＋左Optionを残すか。単純に両方残さず、同時成立をなくす必要がある。MacではCommand系へ統一する案を推奨する。
3. テンキーなしで必要なFM機能。利用者の機器と用途を確認してから代替を決める。

## 検証の順序

候補一式の物理キーを専用probeで観測し、OS動作・IME窓・文字漏れを先に検査する。次にMac用割当の認識→消費→FM変換と、押下/解放・長押し・同時押し・focus復帰・リセット・設定から復帰時の同期を実装する。OSの選別方法とprofileの選択方法も、その時点でSigmaの提供情報を確認して設計し、推測のAPIは用いない。

最後に、全操作の実キー試験とWindows/Linuxの回帰を行い、README/help/Tk表示の案内を一致させる。正常終了・未保存媒体の救出を迂回するOSアクションは採用しない。設定画面#3288、保存#3289は入口の問題を解決してから再開する。

根拠は製品`src/host-keys.fs`、`src/host-modes.fs`、`src/player.fs`、`src/disk-settings.tcl`、`src/gamepad-settings.tcl`、実操作記録、Sigma v0.15.7の`physical_key_map.zig`と`host_window_macos.zig`。Mac設定の読取記録は私有`build/mac-key-review-3736-20261223/`へ保持する。
