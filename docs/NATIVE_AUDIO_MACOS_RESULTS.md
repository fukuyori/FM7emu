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

## 18000frame ABBA結果（#3516）

Apple M5の同じMacでForth/native/native/Forthの順に直列実行。全4回がexit0、各14374368標本、gap/underrun/lost=0、入力hash不変。72000行の記録を照合し、負の区間時間は0件。実行体hash、既定出力、音量/muteは前後一致した。

| run | 版 | process CPU秒 |
|---|---|---:|
| 1 | Forth | 149.558684 |
| 2 | native | 152.138105 |
| 3 | native | 152.190599 |
| 4 | Forth | 149.933061 |

| 2回の平均 | Forth | native | nativeの変化 |
|---|---:|---:|---:|
| process CPU秒 | 149.745873 | 152.164352 | +1.62% |
| frame末尾の音源生成ms | 3.528277 | 1.639232 | -53.54% |
| pace込みframe全体ms | 16.636026 | 16.636079 | ほぼ同じ |

この条件でframe末尾の生成は短縮したが、全体CPU負荷の低減は得られなかった。Windowsの32.37%低減をMacへ適用しない。process CPUはUnixのRUSAGE_CHILDRENで、起動・180frame warmup・終了と回収済み子孫を含み得る。frame末尾生成はguest I/O中のSOUND-SYNCを含む全音源費用とは異なる。動作周波数を固定した複数機での統計評価や、ゲーム全般のFPS判定ではない。

性能測定後に[収録診断](MACOS_LOOPBACK_AUDIO.md)をコンパイルし、実help表示が成功した。次は#3526の短い収録検査で、指定Sigmaだけをtapする経路と権限・PCM一致を確認する。

## 実出力の短い検査（#3526）

JSON保存時の診断ツール不具合を修正し、Swift self-test成功後に新しいlabelで60frame stop1 ABBAを実行した。4runの収録処理・回収・設定不変は成功したが、録音はすべて0値で、受理列の非0標本とは一致しなかった。ASBDは48kHz stereo float32、frame時刻等の構造検査は成功した。音声一致の合格にはしない。

OSログでSSH起動元のkTCCServiceAudioCapture拒否とprompt不許可を確認した。MacのローカルTerminalから利用者が起動・許可する手順を[収録診断](MACOS_LOOPBACK_AUDIO.md)へ用意。現在のSSH経路では600frameの本収録へ進まない。利用者のローカル実行後、#3526で保存データを解析する。既定出力や音量の変更、マイク収録、TCC設定の書換えは行っていない。

私有証拠はWindowsの`build/native-audio-macos-20261222/`とMac専用コピー。全回帰・比較検査・SAVESYSログ、配置前後の診断、修正後の検査、予備測定結果を保存する。ROM・生PCM・実行体はGitに含めない。

## ローカル実出力・正常終了の結果（#3517）

ローカルTerminalでの短いprobeを経て、既定出力streamと主clockを明示したCoreAudio tapでqueued/stop1各600frame ABBAを取得した。計8runとも左右全標本が受理列と完全一致し、末尾欠落0。詳細とlabelは[収録記録](MACOS_LOOPBACK_AUDIO.md)を参照。queuedは各483,946標本、stop1は483,946〜483,947標本で、各runの受理件数をそのまま比較した。

全8runの測定中gap/underrun/lost=0、排出後queued=0。queued方式のみ排出後underrunが各1、stop1は0だった。設定・入力hash不変、ASBD/主clock/時刻/trace正常、形式・装置変更通知0、回収エラーなし。Sigma側へ排出後の固定待機を追加していない。Macの機能・保存起動・長時間性能・デジタル出力検査は完了。既知8回帰差とCPU平均1.62%増の結果は維持し、標準音源の採用は自動変更しない。Linux機は使用していない。
