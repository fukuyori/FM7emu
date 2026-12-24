# SSG読み取り・phase検査の私有比較（#3435）

2026-12-24、レモンの指示でLinuxの導入済みSigma 0.15.7を使用した。実行体SHA256は`10f27b3bab34c450ab40d484fc0a7183403a3b1c74e5a35e42158df59bbeb5c0`。音声デバイス・画面・sudo・perfは使用しない。製品ソース、Sigma本体、OS設定は変更していない。

## 候補と保持する条件

既存の[固定状態ベンチ](FIXED_SYNTH_BENCH.md)を使い、次の候補を別々に通常版と比較した。以前の3CLOCK候補を重ねてはいない。

- `ssg-read`：閉区間の内部サンプル処理だけ、noiseの状態読み取りとenvelopeの状態読み取りで重複するCHECKを省く。envelopeの演算順・holding stateを32へclampする副作用・出力値は保持する。
- `phase`：閉区間の内部native deadline計算だけ、`OPH-NEXT-NATIVE@`の先頭CHECKを省く。距離計算・時刻上限の検査・32bit index wrap・ticks飽和時の公開経路へのfallbackは保持する。

両候補とも公開APIと最初の通常sampleを変更せず、既存の`SYNTH-BATCH-READY?`と`FM-CARD-BATCH-CHECK`を通った閉区間だけを対象にする。timer/feedbackの検査を削減しない。元のBSD由来コードのnoticeも保持する。

生成は`tools/prepare-fixed-synth-bench.py`の`--variant ssg-read`または`--variant phase`と`--definitions-only`を使う。証明用は別出力へ`--fixtures tests/audio-task-prototype.fs --reachability`を加え、`tools/validate-fixed-synth-guards.py /private/proof`で追加境界検査を生成する。実行するForthファイルは`matrix.fs`、`boundaries.fs`、`bench.fs baseline 1`である。

計時は計数なしコピーを`tools/run-fixed-synth-bench.py --repo /path/to/repo --base /private/base --probe /private/candidate --output /private/new-results --reps 1000 --device-free`で実行し、`tools/analyze-fixed-synth-bench.py --data /private/new-results --output /private/new-analysis`で解析する。出力先は毎回新規とし、計数コピーの計時使用はrunnerが拒否する。

## 入力と検査

今回のperf対照に使用した製品ソースを基に、保存済み診断のROM warmupと既存patchを使用した。旧診断の使わないwindow/audio/report入口は生成コピーから除き、現行ソースにない旧計時変数への参照を解消した。Sigmaの読込みファイル数上限にはcodecの直接展開で対応した。失敗した準備コピーも私有領域に保持した。

seedは35784byte、SYNTH-INDEX=143743、target CPU cycle=6022594、生成799sampleである。復元・一致検査・ログ出力は呼出し計時の外に置く。各経路10回warmup後、通常／候補／候補／通常を各1000回実行する。1秒の主task監視は全run共通で、host全列挙は行わない。

両候補の別計数コピーで以下を照合した。

- 既存の774条件（algorithm/shape/prescale/period、silent volume、5種類のfallback）で終了状態全35784byteが一致。不正なtone/noise/envelopeマーカー3条件も同じ例外。
- envelope state 31/32/33/32bit最大値とnoise状態、3 prescaleでのindex wrap、ticks飽和と内部rendererの飽和fallback、不正phase状態を含む追加202条件で、状態と例外が一致。
- phase候補はさらに3 prescale×6 index×通常/時刻上限の36条件で、次のnative時刻と範囲例外が一致。
- 実測seedでは最初のsample以外の798回がprivate rendererへ到達。計数コピーを性能測定へ流用しない。

## 最終比較

最初の8run後、実際のROM参照先もrunnerの入力ハッシュへ直接追加し、同条件で8runを採り直した。以下は追加検査を含む最終値である。実行体/include、元診断、生成ソース、codec、ROM、runner、保護対象とGit状態を各run前後で照合した。

| 候補 | run | 経路 | 呼出し平均µs | 呼出し中央値µs | 子process CPU秒 |
|---|---:|---|---:|---:|---:|
| SSG読み取り | 1 | 通常 | 9306.136 | 9290.0 | 11.627191 |
| SSG読み取り | 2 | 候補 | 9177.659 | 9126.0 | 11.487308 |
| SSG読み取り | 3 | 候補 | 9148.027 | 9088.0 | 11.432270 |
| SSG読み取り | 4 | 通常 | 9338.392 | 9300.0 | 11.674311 |
| phase | 1 | 通常 | 9333.904 | 9309.0 | 11.659700 |
| phase | 2 | 候補 | 9151.518 | 9132.0 | 11.478267 |
| phase | 3 | 候補 | 9181.813 | 9089.0 | 11.499653 |
| phase | 4 | 通常 | 9300.594 | 9234.0 | 11.624627 |

| 候補 | 通常2本平均µs | 候補2本平均µs | 呼出し時間減 | 子process CPU減 |
|---|---:|---:|---:|---:|
| SSG読み取り | 9322.264 | 9162.843 | 1.710110% | 1.639053% |
| phase | 9317.249 | 9166.6655 | 1.616180% | 1.315937% |

初回比較も短縮の方向は同じで、呼出し時間はSSG読み取り1.323753%、phase2.399514%減だった。run間変動があり、この単一seed・各経路2runの値を一般的な短縮率とは扱わない。呼出し時間はwall timeであり、子process CPUには起動・復元・検査・出力等も含む。純粋な生成CPU時間ではない。

最終8runは全終了0、期限超過なし、固定入力不変、所有子残留なし、主taskの読取りエラー0だった。開始状態・終了状態・PCMは全8runで同一だった。

実際のROM参照先25ファイルも直接照合し、元ソース60ファイルはWindows作業ツリーと一致した。回収アーカイブのLinux/Windows SHA256が一致し、Windowsでも生ログから同じ最終値を再計算した。ROM本体は回収アーカイブへ含めていない。

- seed SHA256：`0c8dd85909c9f8604f800630321854063a0f003e6fe6b3034b7810577c729428`
- 終了状態SHA256：`2d8e758eefc9f809287408fb3b16336ef9e0cfd1a7c752a9c3ce327a869fc94e`
- PCM SHA256：`d5abc34827760a64e0122af4bd23920d42303cd6bdd7979d8fe971e8273f68a9`

## 判断と次の範囲

両候補はこの私有比較では状態・PCM・例外を保って短縮した。併用時の短縮率を足し合わせない。音声デバイスを使わないため、供給切れの改善や通常プレイの効果はこの比較では評価できない。

2026-12-24にレモンが製品反映の継続を指示し、#3434で併用同値検査・製品接続・回帰・実デバイス対照へ進んだ。[接続と検証記録](RENDER_GUARD_INTEGRATION.md)を参照。従来の3CLOCK候補とは区別し、親#3291/#3548とFM7emu Issue #1は継続する。

生ログ・状態・PCM・生成ソース・manifest・解析JSONは指定私有共有先の`FM7emu/fixed-synth-3435-20261224/`に保持する。私有比較から後続#3434の製品反映へ進んだ経緯は上記の接続記録へ分けている。commit/push、外部Issueへの投稿は行っていない。
