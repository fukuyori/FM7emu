# 固定状態のGEN費用内訳（#3807）

2026-12-24、Linuxの導入済みSigma 0.15.7で、既存の固定状態ベンチを使いGEN内の呼出しを個別に計時した。実行体SHA256は`10f27b3bab34c450ab40d484fc0a7183403a3b1c74e5a35e42158df59bbeb5c0`。製品・Sigma・OS・音量・queueは変更せず、デバイスとperfを使わない私有コピーだけで実行した。

## 方法と成立条件

`tools/prepare-synth-cost-probe.py`は既存のROM warmup／patch、状態codec、fixed benchを使用する。対象の定義本体はそのまま残し、元の本体を呼ぶwrapperに計数／NTIME計時を加える。SSG clock群は既存の3clock呼出しを一つのwrapperへまとめる。1コピーで計時する成分は一つだけとし、親子の時間が同じ集計へ二重に入らないようにする。

各成分を無計数／計数のみ／計時／計時／計数のみ／無計数の6run、各200回で比較した。最初の5成分30run、FM内訳2成分12run、FM更新内訳2成分12run、計54run・10800呼出しを採取した。各回の状態復元とログ出力は外側のSYNTH-TO計時から除く。計時自体の負荷は除いていない。

内部のBB-CASE alias確認だけで同値と判定せず、54runの開始状態・終了状態・PCMを、別に保存済みの#3435通常版のhashと照合した。全runが一致し、各run終了0、入力hash不変、期限超過・主task読取りエラー・所有process残留なし。実行体hashも保存基準と同じだった。

- seed：`0c8dd85909c9f8604f800630321854063a0f003e6fe6b3034b7810577c729428`
- 終了状態：`2d8e758eefc9f809287408fb3b16336ef9e0cfd1a7c752a9c3ce327a869fc94e`
- PCM：`d5abc34827760a64e0122af4bd23920d42303cd6bdd7979d8fe971e8273f68a9`

## 観測値

時間は計時wrapperが観測したwall時間で、timestamp取得等の費用を含む。同じrunの外側GEN時間に対する割合を示す。別コピー・別runの結果であり、親子の割合は加算しない。

| 成分 | 呼出し/frame | 成分平均µs/frame | 同runのGENに対する割合 |
|---|---:|---:|---:|
| renderer advance（FM/SSG clockを含む） | 798 | 7065.884 | 72.43% |
| FM-CHIP-STEP | 284 | 4696.170 | 51.44% |
| 3SSG clock群 | 1278 | 1147.123 | 12.30% |
| SSG sample | 798 | 632.090 | 6.82% |
| base PSG advance | 798 | 1249.812 | 13.49% |
| FM channel clock（包絡・位相を含む） | 284 | 2733.771 | 29.63% |
| FM channel sample | 852 | 1723.852 | 18.68% |
| FM envelope clock | 284 | 2227.051 | 24.33% |
| FM cached phase clock | 284 | 204.761 | 2.26% |

計時版の外側GEN平均と無計数版平均の観測差は、成分ごとに−0.55〜+6.61%。無計数の2run間にも0.07〜3.18%の差があった。例えばrenderer計時版は10177.840／9333.270µsとばらつきがあり、速い方だけを選び直していない。負の観測差を「計時が処理を速くした」とは扱わず、差を機械的に内側時間から差し引かない。

この単一seedでは、FM演算のうち包絡更新を次の調査対象にする根拠が得られた。位相更新だけの最適化に大きな短縮を期待する根拠はない。これを通常ゲーム全般の内訳や、実デバイス供給切れの原因比率へ一般化しない。

## 次の候補の制約

包絡の率が0のときにkey scale計算を省く候補を検討する。ただし、現行のsustain率getterは率0でもpacked周波数を検査する。私有probeでpacked=0／16383は率0、16384／65535は例外−8902を確認した。

したがって無条件の早期returnは既存の不正入力検出を失う。候補では周波数検査、公開例外、状態更新順を保った上で、同値性と費用を別途検査する。この段階で製品の包絡処理は変更していない。

## 再現と証拠

`tools/run-synth-cost-probe.py --project /private/product --phases /private/saved/phases.fs --output /private/new-results --reps 200`で最初の5成分を採取する。追加成分は`--components fm-clock fm-sample`または`--components fm-envelope fm-phase`を指定する。出力先は毎回新規にする。

`tools/analyze-synth-cost-probe.py /private/results --reference /private/frozen-fixed-results --output /private/new-analysis.json`は全TIME/DETAIL行、合計、計数到達、全byteの保存基準、終了・入力・資源を再検査する。

私有共有先の`synth-cost-3807-20261224`、`synth-cost-3807-substeps-20261224`、`synth-cost-3807-fm-update-20261224`に生ログ・生成コピー・manifest・状態・PCM・解析JSONを保持した。LinuxとWindowsで集計値が一致し、回収アーカイブ`synth-cost-3807-results-20261224.tar.gz`のSHA256は両側で`ca9177d66a0b63b98322eea71d4b690f52a225ff9edece9e233960e939aba335`と一致した。ROM本体はアーカイブへ含めていない。
