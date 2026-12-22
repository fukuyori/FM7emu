# Sigma 0.15.7 native音源の接続・比較（2026-12-22）

> 現行のMED・Windows出力修正版の結果は[NATIVE_AUDIO_MED.md](NATIVE_AUDIO_MED.md)を参照。以下の旧実行体の結果・未導入という記述は当時の履歴として保持する。

> tick 0仕様へ変更後の再検証は[Windows再検証記録](NATIVE_AUDIO_PHASE0.md)を参照。以下の旧測定は当時の実行体に対する結果として保持する。

既存YM2203カードをSigmaのSND-CHIPへ接続した**比較用の私有コピー**。
標準音源と製品CLIは変更していない。採用・音量差の許容は未決定。
Sigma本体の変更・ビルド・インストール、コミット・プッシュは行っていない。

## 追検証：Windowsの例外復旧・時刻境界（同日）

残りの検査を進め、私有mixerに次の2件を再現・修正した。Sigma本体の不具合ではない。

1. 出力先が満杯のブロックを受理せずTHROWしたとき、次の標本を先に消費していた。
   再開後の標本数・PCM一致が失敗したため、満杯ブロックの送信を次の標本の消費より先にした。
   修正前はrecovery検査4成功/2失敗、修正後は6/6成功。拒否されたブロックの再送後、19,200byteが全一致した。
   外部sinkが既に受理した後に例外を返す場合の二重送信まで保証するものではない。
2. handleの無効化を検出する前に、本体標本が生成・消費される場合があった。
   合成入口とsink callback後でlive handle・chip時刻・ring整合性を検査するようにした。
   修正前はguard検査1成功/2失敗。修正後は、追加した境界条件を含め8/8成功。
   native自身の無効handleエラー`-521`を維持し、私有buffer/timeの不整合は`NC-STATE-ERROR`（`-9401`）で返す。

| 追加・強化した検査 | 結果 |
|---|---|
| [出力先例外からの復旧](../prototypes/native-audio/recovery-check.fs) | 6成功。受理なしの例外後、標本数と全PCM byteが通常実行と一致 |
| [入口・callback境界](../prototypes/native-audio/guard-check.fs) | 8成功。stale handle、callback内destroy、不正ring添字/件数、出力容量、FM無効時の未使用contextを検査 |
| [標本時刻と書込み境界](../prototypes/native-audio/timing-check.fs) | 3,004時刻条件、3,012成功。連続CPU時刻と不規則分割で生成/消費/保留数を厳密照合 |
| [ring/FIFO容量不足からの復旧](../prototypes/native-audio/ring-check.fs) | 5成功。容量不足で中断・排出・同target再開して、48,000frame/768,000byteが細分割実行と一致 |
| [生成失敗と他所有者](../prototypes/native-audio/allocation-check.fs) | 20成功。16slot枯渇時の生成失敗、他所有者の時刻保持、解放後の再生成、二重close |
| 分周変更を含む一括/細分割 | CPU57/59で分周を変更する列を追加。Forth/native各backend内でPCM一致。本体のみ・bus traceの両版一致も保持 |
| SAVESYSのhandle番号衝突 | 起動後に別所有者のchipを先に作り、保存済み番号を占有。再生成時に別所有者を破棄/変更せず、48,000標本の生成/混合成功 |
| SAVESYS本体 | 修正後の私有版を保存し、実ROM・headless 180frameでReadyとhandle破棄を再確認 |

`check-native-audio.py`はForth側4ファイル、native側11ファイルを直列実行し、すべて成功。
既存全回帰も再実行し、Forth52/52、native44/52。失敗8件の顔ぶれは変わらず、新規の失敗はなかった。
失敗した旧検査は削除・skip・成功扱いにしていない。

6件のForth内部context/codec検査は、Forthコア/試作TASK・process経路の検査として引き続きForth版で成功している。
native側の保護・時刻・分割・再開・cold-startの保証は上の検査で確認する。
これをnativeによる既存codecの復元やprocess版との互換性の証明にはしない。
残る2件の外部動作差（保持標本、任意frame末尾の出力数）は採用判断の対象として残す。

### 保持標本の差の確認

CPU43（chip26）で生成済みのSSG値16,382は、同じ時刻で音量0を書いても変化しなかった。
次の取得値は5,460、その後0になった。ローカルforthzの`src/ymfm/ymfm_opn.cpp`の
`OPN_FIDELITY_MIN`、prescale6の`configure(2, 3)`と`resample_2_3`を照合し、
次の標本に直前のSSG値の1/3が残る再標本化処理と一致することを確認した。
「音量0の次のPCMが必ず即0」とは扱わない。
1標本保留はCPU41/42で1件、43で解消することと、1秒で48,000標本・保留0になることを実測した。

### 修正後の短時間比較

修正後の版を各600frameのABBAで実行し、全4回で固定入力hash一致、gap/underrun/lost全0、
sink入力479,146標本を確認した。frame末尾GEN平均はForth4.126664ms、native1.418899ms。
全process CPU平均は7.398438秒対5.679688秒だが、短い実行に起動・180frame準備も含む。
この短時間の0件を、修正前の18,000frameで記録した供給切れ・lostの取消しや、長時間改善の証明にはしない。
証拠は`build/native-audio-compare/bench-recovery-v2-600/`。
通常経路の4秒WAVも再生成し、修正前のnative版とヘッダーを含む384,044byteが全一致した。

以下の18,000frameの性能値は**修正前の版**の測定として保持する。
当時のhashに一致する2つのnative sourceを`bench-windows-18000/source-v1-verified/`へ復元して保存した。
修正後の18,000frame比較は再実行していない。

### 実出力収録と他OSの到達点

Windowsのloopback収録開始を試みたが、ツールが
`Computer audio recording requires a model that supports audio input`を返し、収録は開始されなかった。
その後、レモンの指示でNAudio/WASAPI方式を実装し、既定CABLE Inputの録音と数値照合を行った。
native版の600frame×2回は受理PCMと左右の録音が全標本一致。
Forth版では開始部に追加0値blockを45ms/5ms相当記録した。録音packetは連続し、原因は未特定。
詳細は[Windows loopback収録](WINDOWS_LOOPBACK_AUDIO.md)。実聴取は未実施。システム音量やmute状態は変更していない。

残件を進める指示を受けてSSH接続し、各hostのlogin環境のPATH上で実行体と語の存在を確認した。

| OS | 実行体 | 版 | YM2203 / INPUT / PARTS32 / DEADLINE |
|---|---|---|---|
| Linux | `/usr/bin/sigma` | 0.15.6 | すべて未定義 |
| macOS | `/usr/local/bin/sigma` | 0.15.6 | すべて未定義 |

macOSのSSH非login環境にはsigmaがなく、login環境で上記へ解決した。
専用の新規preflightディレクトリに語存在probeだけを置いて実行した。
既存checkoutの更新や、Sigmaのbuild/installは行っていない。
両OSともレモンによるYMFM有効版の導入後に受け入れを再開する。
独立した別担当によるレビューも未実施。メイン担当の検査を独立レビューの完了へ代用しない。
追検証の証拠は`build/native-audio-followup/`、native側の`build/*-check.log`とSAVESYS起動ログ。
[Issue #12への追記](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7933396597)も投稿し、再取得で本文一致を確認した。

## 実行体と入力

PowerShellのPATHから解決した`C:\Program Files\FORTH Sigma\sigma.exe`、0.15.7を使用した。
レモンによる機能有効化後、YM2203・INPUT・PARTS32・DEADLINEを利用できた。
有効化前の未定義エラーは解消しており、現行版の不具合として扱わない。
実行体・元ソース・ROM/媒体のhashは`build/native-audio-3449/`に保存した。
元ソースのHEADは`de3f49c6dde430911c63e340f31f1c95fc2c3caf`。
各OSの実行体/includeの確認と固定は未完了で、#3449全体の完了とはしない。

[Issue #12への比較報告](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7931931633)を投稿し、
再取得した本文が投稿内容と一致することを確認した。有効化前の未定義を報告する旧投稿はキャンセル済みのまま。
新しい投稿は有効化後のAPI受け入れ・性能効果・未解決の供給切れと時刻境界の報告であり、Sigma側の不具合とは断定していない。

比較対象はYM2203、入力1,228,800Hz、CPU2MHz、48kHz mono、PARTS32の16byte/frame。
`roms/ym2608_adpcm_rom.bin`は8,192byteで配置を確認したが、今回のYM2203接続では使用しない。
ROM・媒体・WAV・生PCM・実行体・実測ログは`build/`以下の私有物とし、公開しない。

## 実装と寿命

[fm-card.fs](../prototypes/native-audio/fm-card.fs)と[synth.fs](../prototypes/native-audio/synth.fs)を
`build/native-audio-compare/native/src/`へ配置する。元の`src/`は書き換えない。

- CPUからchipへは絶対時刻の整数比を切り捨て、timer deadlineからCPUへは切り上げる。
- native RUNから成分をまとめて取得し、上限付きringへ保持する。容量不足を送信落ちとして隠さずエラーにする。
- PB方向・出力ラッチはForth側のregister shadowで追跡し、既存ジョイスティックcallbackの値をINPUTへ渡す。
  このshadowでForth音源の合成は行わない。
- 本体PSG/BEEPの標本時刻とDC除去を維持する。カードSSGは3音を平均し、従来のDC除去・ゲインでFMと混合する。
- native標本の時刻に届かない本体標本を保留する。未来のguest I/Oより先にchipを進めない。
- 音声装置のclose/open・PLAYER-REBASEでchipをresetしない。guestのpower/resetではchipをresetする。
- [専用起動入口](../prototypes/native-audio/entry.fs)が正常・例外終了時のDESTROYを担当する。
  SAVESYS起動入口は保存されたhandle番号を使わず、chipを再生成する。既存35,784byte codecは使わない。

## 検証結果

| 検査 | 結果 |
|---|---|
| [API受け入れ](../prototypes/native-audio/accept.fs) | 成功。生成/破棄、INPUT/方向、Timer Aの72tick期限とIRQ、1秒48,000標本、容量0/1/3、FIFOでの0進行と再開・INPUT失敗時の時刻保持、全PCM一致 |
| 既存CPU・IRQ統合 | 両版22項目成功 |
| 既存ジョイスティック | 両版131項目成功 |
| [bus trace](../prototypes/native-audio/bus-trace.fs) | 3分周×Timer A/B/CSMの3,096観測行（見出しを含むファイルは3,108行）が全byte一致 |
| [混合・分割](../prototypes/native-audio/mixer-check.fs) | native 9項目成功。一括と37 CPU cycle刻みのPCM一致。本体PSG/BEEPのみは両版96,000byte一致 |
| [寿命・音声装置再開](../prototypes/native-audio/lifetime-check.fs) | 実PCM装置close/openを含む7項目成功。guest時刻・deadline・保留数・DC状態保持 |
| [例外時の入口](../prototypes/native-audio/entry-check.fs) | 2項目成功。player例外を保持してhandleを破棄 |
| [SAVESYS辞書](../prototypes/native-audio/save-check.fs) | 単独実行体で再生成→48,000標本の生成/混合→二重close成功 |
| [SAVESYS本体](../prototypes/native-audio/save-player.fs) | 実ROM、headless 180frameでF-BASIC Ready。終了後handle=0を確認 |
| 既存52ファイルの回帰 | 従来版52/52成功、native私有版44/52成功。以下の8件を失敗として保存 |

API検査のassert回数は144,035。大半は分割ループの進捗・容量検査であり、独立した144,035ケースではない。

### 既存試験との差

| 試験 | 保存された差 |
|---|---|
| `audio-task-prototype.fs`、`proc-audio-reference.fs`、`proc-audio.fs` | Forth版内部の`FM-CARD-TIMER`と既存codecを参照。nativeへcodecを流用しない方針と区別する |
| `cpu-audio-phase.fs`、`fm-phase.fs`、`fm-batch.fs` | Forth MAX版の`FM-CARD-PHASE`、内部context破壊・batch guardを前提としている |
| `fm-card.fs` | 20/21成功。音量0書込み直後に保持標本も即座に0になるという1項目が不一致。native側は取得済みPCM標本を保持する |
| `music.fs` | 7/8成功。出力標本数が798,576対798,575で不一致 |

これらを試験削除や合格への置換で処理していない。native共通契約と既存の公開補助語の互換範囲を評価し、標準採用前に判断する。

実ROM音楽試験の診断では、CPU時刻33,274,000、chip時刻20,443,545、
本体生成798,576、native生成/消費798,575、本体保留1、native保留0だった。
`floor(floor(cpu*1228800/2000000)*48000/1228800)`と本体の
`floor(cpu*48000/2000000)`の差で説明できる。標本破棄ではない。
1秒ちょうどの比較では両方48,000標本であり、保留も解消している。
任意のframe末尾で従来版と出力件数が同じという契約には達していない。

## 初回のWindows長時間比較（修正前の版）

既存の自作負荷に合わせたFM3音・SSG3音。実ROMで180frame準備後、
本体CPU・ウィンドウ表示・実PCM装置を含む各18,000frameをABBA順で直列実行した。
48kHz・既存ゲイン・queue閾値・OS音量を変更せず、同じ待機方式を使用。
監視は親processの待機と終了後のGetProcessTimesのみ。各実行前後の実行体・src・ROM・診断のhash一致を確認した。

| 順 | backend | 測定区間秒 | 全process CPU秒 | frame末尾GEN平均ms | gap / underrun / lost標本 |
|---|---|---:|---:|---:|---|
| 1 | Forth | 299.469297 | 169.343750 | 4.286020 | 0 / 0 / 0 |
| 2 | native | 299.770739 | 120.578125 | 1.480110 | 2 / 2 / 0 |
| 3 | native | 299.469558 | 106.203125 | 1.393663 | 0 / 0 / 0 |
| 4 | Forth | 299.470347 | 155.250000 | 4.030483 | 0 / 0 / 11166 |

2回平均のframe末尾GENは4.158251ms→1.436886ms（65.44%減）、全process CPU時間は
162.296875秒→113.390625秒（30.13%減）。全process CPUは起動・180frame準備・終了も含む。
GENはframe末尾の合成であり、CPU I/O中に呼ばれる合成はCPU区間に含まれる。
再生は同じguest時間へpaceしているので、約299.5秒の経過時間を速度向上率として扱わない。

全4回のsink入力は14,374,368標本。これは既存queue補正前の値であり、PCM装置の受理数や実出力数と同一ではない。
nativeの2回目が0件でも、1回目の供給切れ2件を取り消さない。Forthの送信落ち11,166標本も保持する。
**CPU費用は減ったが、音声供給切れの改善完了とは判定していない。#3070/#3291を閉じない。**

native 1回目のframe 3786〜3789で長い経過時間を記録した。
3786のPACE 101.619ms、3787の全体80.833ms、3788のCPU区間138.035ms/全体153.684ms、
3789のCPU区間86.769ms/全体90.607ms。
これらは経過時間であり、CPUがその時間ずっと実行されたという意味ではない。
今回の診断はgap/underrunの発生frameを保存していないため、上記frameとの対応や原因は未特定。
Forth側のlostについても発生frameは未特定。供給切れ調査の既存課題へ結果を渡す。
結果は#3454と#3291へ記録して再取得確認した。#3070は既存備考9,995文字が上限に近く追記できず、既存記録を保持した。

証拠は`build/native-audio-compare/bench-windows-18000/`のresults/analysis JSONと全CSVログ。
測定時のrunnerは同ディレクトリの`orchestration.py`へ固定保存した。
後から追加したUnixのprocess CPU取得分岐はWindows本測定に含まれず、Linux/macOSでは未実行。

## 波形・音量と残件

自作4秒のWAVは両版192,000標本で生成成功、最終16bit出力のclipは0。
FM単音列（間の無音含む）のRMSは646.485対646.499、カードSSG列は342.744対339.981、
全音源を混合する最後の1秒は7,082.723対8,215.119だった。
ゲイン式を保持しても混合波形に差がある。合成fidelity、位相、混合への寄与の分離は未完了で、許容差を新設していない。
生成WAVの計算結果と、音声装置へ届く音・無音・実聴取を同一視しない。
既定デジタルendpointでの実出力波形の捕捉・数値照合は実施済み（[記録](WINDOWS_LOOPBACK_AUDIO.md)）。
物理出力や実聴取は未検証。聴取は既存#3039へ集約する。

Linux/macOSの実行体受け入れ・本体比較・音声再開、#3457の独立レビュー、#3458の採用判断は未完了。
Linux/macOSのSSH接続と専用preflightへのprobe転送は過去の追検証として記録する。
Linux #3455とmacOS #3456は#2956直下の独立した未着手タスク（todo、依存なし）。環境は各タスクを実行するときに準備し、実行体も再確認する。現在のWindows作業では他OSの準備・確認を先行しない。
Windows #3448と全OSの採用案#3458も分離し、採用案は各OSの結果とレビューを待って判断する。

## 再現

PowerShellから実行する。`--with-media`は元のROM/媒体を私有コピーへ複製する。原本へは書かない。

```powershell
sigma prototypes/native-audio/accept.fs
python tools/prepare-native-audio.py --with-media
python tools/check-native-audio.py
python tools/regress-native-audio.py
python tools/bench-native-audio.py --frames 120 --label new-smoke
python tools/bench-native-audio.py --frames 18000 --label new-long
python tools/analyze-native-bench.py build/native-audio-compare/bench-new-long
```

ラベルは未使用名を指定する。性能測定中は同じhostで追加試験・source編集を行わない。
回帰runnerは失敗があると終了1を返す。現時点のnative版は上記8件が残るため、回帰全成功とはならない。
Windows以外のrunner分岐と環境準備は未検証であり、上記Windows結果を代用しない。

私有版を起動する場合は、そのコピーをcwdにする。製品の`play.fs`とは別の比較用入口。

```powershell
Set-Location build/native-audio-compare/native
sigma play.fs --headless --frames 180 --mute
sigma prototypes/native-audio/lifetime-check.fs
sigma prototypes/native-audio/entry-check.fs
sigma prototypes/native-audio/save-player.fs
.\build\native-player.exe --headless --frames 180 --mute
```
