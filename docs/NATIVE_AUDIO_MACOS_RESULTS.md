# macOS native音源の検証（#3456）

2026-12-22。レモンの「Linux機を使用する以外の作業を進めて」に基づきMac工程へ着手。この工程ではLinux機に接続していない。

## 環境と機能

- macOS 27.2.1、arm64。利用者fukのGUI sessionとWindowServerが稼働。
- login PATHの`/usr/local/bin/sigma`、0.15.7、SHA256 `b9d28884af12262a7d2c354e41588810198b31ea3b74a33459b64b423810f236`。Sigmaのbuild/installは行っていない。
- 既定出力は内蔵スピーカー48kHz stereo。BlackHole 2chも存在するが既定ではない。既定装置・音量は変更していない。
- 専用コピーは `~/Dropbox/.agent/FM7emu/native-macos-20261222-1821/`。実体は `~/Library/CloudStorage/Dropbox/.agent/FM7emu/native-macos-20261222-1821/`。既存checkoutを変更せず、source・試験・私有FM7 ROMを専用コピーで実行する。

最小APIのTimer B期限はYM2203が293688、YM2608が587376、両方active=true。Windows受け入れ版と一致。

| 検査 | 結果 |
|---|---|
| Forth側の比較検査 | 4/4ファイル成功 |
| native側の比較検査 | 13/13ファイル成功 |
| API受け入れ | 144035項目成功 |
| MED/tick0位相 | 10388項目成功 |
| 時刻・標本保持 | 3012項目成功 |
| bus時刻 | 各3096行が宣言契約へ一致。生差791行は保持 |
| 本体PSG/BEEP | base.pcmの96000byte全一致 |
| SAVESYS辞書 | 単独起動、48000標本の生成・混合、別所有者保護、二重close成功 |
| SAVESYS player | 私有実ROM・headless180frame、cleanup後の音源解放成功 |

## 全回帰と短画面配置の修正（#3523）

全52ファイルを両版に実行し、初回はForth51/52、native43/52。両版共通の`disk-layout.fs`失敗と、native既知8ファイルの失敗を保存した。

MacでTCL-ERROR$と実寸を取得すると、仮想画面高480に対してclient rooty70・高さ416で下端486だった。上へ移動する要求をgeometry+27としても実位置y38/rooty70に制限され、100ms後も変わらない。待ち時間を増やす修正では解消しなかった。

`src/disk-settings.tcl`で配置後に寸法を再取得し、OSが許す実位置の下に収まる高さへ調整した。内容更新後にもこの補正を適用する。負座標の副画面位置を保持する既存条件、本文のスクロール、固定footerを維持する。

既存の13条件を持つlayout試験とdisk-ui・disk-zip-ui・tape-ui・gamepad-uiをWindowsとMacで再実行して成功。MacはForth/native両版で実行した。元の全回帰へlayoutの再検査を反映した集計はForth52/52、native44/52であり、修正後に全52本を再度実行した値とは区別する。既知8件の失敗は成功へ置換していない。

Linuxの同じ検査失敗は#3504に残す。このMac修正の成功をLinuxの結果へ流用せず、そのタスクの再開時にLinux環境で検査する。

## 性能・実出力の次工程

240frame ABBAの予備測定は全4回exit0・入力hash不変・emitted191658・gap/underrun/lost=0。wrapperの`status`代入がzshの読取専用変数と衝突したが、benchmarkの4runはそれ以前に完了しており、保存results.jsonで各runの成功を確認した。以後のwrapperは別名を使う。

#3516で同じ固定入力の18000frame ABBAを行い、#3517で受理PCMと実出力の照合へ進む。性能測定と収録・別検査は同じMacで重ねない。収録方式は#3518でCoreAudio process tapを調査。権限と診断toolの準備後に短い検査から行う。

私有証拠はWindowsの`build/native-audio-macos-20261222/`とMac専用コピー。全回帰・比較検査・SAVESYSログ、配置前後の診断、修正後の検査、予備測定結果を保存する。ROM・生PCM・実行体はGitに含めない。
