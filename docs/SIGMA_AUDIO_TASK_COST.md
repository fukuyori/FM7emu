# TASK音源試作の費用切り分け

2026-12-19、#3234。ソース確認 #3235、対照計測 #3236。レモンの案1承認により実施。

次の常駐別SIGMA案は選択され、#3241で通信ゲートへ着手したが、Windows標準出力の変換で停止した。[現在の到達点](SIGMA_PROC_STDIO.md)を参照。以下の計測結果はTASK方式の記録として保持する。

## 結論

今回の条件では、**読み込み構成に依存するjobの固定的な費用と、workerで計算量を増やしたときの追加費用がともに大きい**。入力サイズや状態codecだけを主因とする根拠は得られなかった。35KiBのpacketを小さくするだけで解決するとは判断しない。

これは公開APIを用いた対照実験であり、固定費の内部をVM復元・領域準備・許可検査等に分けた測定ではない。workerの計算増分も、実行時のメモリ検査だけの費用とは断定できない。製品とSigma本体は変更していない。

## 測定方法と再実行

Windowsの既存Sigma 0.15.4を使用し、ROM・窓・音声デバイスを使わずに実行した。

```powershell
sigma tools/task-cost.fs > build/minimal.log
sigma tools/audio-task-cost.fs > build/audio.log
sigma tools/audio-task-control-cost.fs > build/audio-controls.log
python tools/task-cost-summary.py --minimal build/minimal.log --audio build/audio.log --audio-controls build/audio-controls.log --output build/task-cost.json
```

`build/`がなければ先に作成する。集計CLIの`--help`と必須引数省略時のエラーも確認した。

- 対照構成はEXTENSIONと共通計測用バッファ・語を読み込む。音源構成はさらに既存FM7・音源試作・比較用語を読み込む。共通の大きなバッファは両構成に置き、音源構成にしか必要ない初期packet用バッファも対照側に同じ大きさで確保した。
- 音源を読み込んだまま、対照と同じ12caseだけを実行する構成も追加した。音源計算jobの直後の影響などを、読み込み構成の差と混同しないための対照である。
- 同じ入口をhostとworkerで実行し、返却長・状態・全byteを測定外で比較した。音源は前回試作と同じ定常条件、初期時刻1000、799サンプルの要求時刻34333を使う。
- 入力はhostで作成済み。測定はSUBMIT開始からWAIT・RESULT・RELEASE・期限0の時計poll終了まで。hostの測定は同じ入口の実行だけで、比較用の入力コピーは含めない。前回の「要求作成〜decode」とは境界が異なる。
- 各入口を事前に一度実行してhost許可cacheを温める。異なる入口は対照3個・音源5個で、cache上限8以内。snapshotは各プロセスで一度取得して再利用する。
- 各構成で30roundを3回、順序を回転・交互反転し、host先行/worker先行も交互にした。対照1080行＋音源1350行＋音源読込の同一12case対照1080行＝3510行。出力は全測定終了後にまとめた。
- 集計は全case/round、入力サイズ、loop回数、時間の符号、区間時間の合計を確認する。完了印のないログと1行欠落ログを拒否することも確認した。

RELEASEとpollの終了は、全物理資源の破棄完了を保証しない。以下の「TASK API区間」は上記のAPI区間名であり、完全な回収完了時刻ではない。後続APIへ前jobの回収費用が入る可能性は残る。

## 結果

各caseは90回。単位はμs、時刻はUTIMEの壁時計値。

| 構成・case | host実行の中央値 | TASK API区間の中央値 | TASK p95 |
|---|---:|---:|---:|
| 対照・ECHO 1byte | 0 | 1592 | 1927 |
| 音源読込・対照と同じ12case・ECHO 1byte | 0 | 4258.5 | 4640 |
| 音源・ECHO 1byte | 0 | 4246 | 4702 |
| 音源・ECHO 4096byte | 0 | 4206.5 | 4514 |
| 音源・ECHO 35848byte | 0 | 4190.5 | 4485 |
| 音源・ECHO 131072byte | 0 | 4237 | 4907 |
| 音源・状態decode→encode | 20 | 4217.5 | 4724 |
| 音源・0サンプル | 30 | 4368 | 4945 |
| 音源・799サンプル | 2969.5 | 14033.5 | 15193 |
| 音源・算術10000回 | 130 | 4437 | 4702 |
| 音源・メモリ操作付き10000回 | 175.5 | 4614 | 5349 |

hostの0μsは計測分解能等の範囲で0と出た値であり、処理費用が厳密に0という意味ではない。音源0/799のpacketはともに35848byte。codecも同じ大きさで、状態部分を往復する。ECHOは値を変えず返す。

同じrun・roundの対応差を取った結果は次のとおり。中央値同士を単に引いたものではない。

| 対応差 | host増分の中央値 | TASK API区間の増分の中央値 |
|---|---:|---:|
| 35848byte ECHO − 1byte ECHO（音源） | 0 | -47 |
| codec − 同サイズECHO（音源） | 20 | 27 |
| 799サンプル − 0サンプル（音源） | 2936 | 9735 |
| 算術10000回 − 0回（音源） | 129 | 218 |
| メモリ操作付き10000回 − 0回（音源） | 175 | 379 |

サイズ差の-47μsを「大きい入力ほど速い」とは解釈しない。codecの差も最小-776〜最大943μsで背景変動の範囲に入り、27μsを厳密な内部codec時間とは扱わない。入力が1byteから128KiBになっても、数ms単位の増加はこの実験では観測しなかった。

対照と同じ12caseに揃えても、音源を読み込んだ構成のECHOは4258.5μsだった。読み込み構成でECHOの固定的な費用が変わることは確認したが、snapshot byte数だけを変えた実験ではない。辞書・コード・heap・領域検査等のどれが主因かは未分離。snapshot取得は対照2437〜2669μs、音源6817〜7693μs、音源読込の同一12case対照6681〜6754μsで各プロセス初回の別値であり、各jobの時間には足さない。

799サンプルによるTASKの追加費用はhost実行の増分より大きかった。算術・メモリloopでも増分を観測したが、これらの差にはdispatch・ローカル操作・実行時検査等が含まれる。特定の検査だけに帰属させたり、安全検査の無効化を対策にしたりしない。

前回の12.712msとは読み込み構成・計測境界・実行時点が異なるため、今回の14.0335msとの差を性能の改善/悪化とは判定しない。

## Sigma固定版ソースで確認した経路

- hostの許可cacheは入口名とpolicyを用いて最大8入口を保持する。[task_snapshot.zig:108–128](https://github.com/fukuyori/ForthSigma/blob/v0.15.4/src/core/task_snapshot.zig#L108-L128)
- workerは毎job、新しいVMを復元し、領域準備・許可検査・入力copy・実行・結果copyを行う。host cacheとは別にworker側の許可検査が残る。[task_job.zig:40–75](https://github.com/fukuyori/ForthSigma/blob/v0.15.4/src/core/task_job.zig#L40-L75)
- 復元対象はコード・名前・辞書データ・保存heapを含む。小さいpacketでもこの経路は残る。[image_restore.zig:47–83](https://github.com/fukuyori/ForthSigma/blob/v0.15.4/src/core/image_restore.zig#L47-L83)
- workerのメモリ操作には取消checkpoint・stack/range・memory gate等の検査がある。領域の検索は二分探索であり、全heapを毎回走査するという説明はしない。[task_memory.zig](https://github.com/fukuyori/ForthSigma/blob/v0.15.4/src/core/task_memory.zig#L65-L192)
- RELEASEはphysical handback後の後続pollで資源を回収する。[host_task_api.zig:198–209](https://github.com/fukuyori/ForthSigma/blob/v0.15.4/src/host_task_api.zig#L198-L209)
- 内部の受入試験用に段階stamp等があるが、通常の公開TASK APIとは別。今回の既存実行体で内部段階を直接取得したものではない。[task_acceptance.zig](https://github.com/fukuyori/ForthSigma/blob/v0.15.4/src/core/task_acceptance.zig#L1-L35)

## 修正と検証範囲

音源構成の初稿はINCLUDE入れ子上限に当たったため、深いFM7依存を上位で読み込み、試作loaderでは既存FM7を再読み込みしない形にした。その後、TASK-WAIT-MANYの対象/結果配列が8byte非整列で-24を直接THROWした。対象アドレス1406748は8で割ると余り4で、[固定版の引数検査](https://github.com/fukuyori/ForthSigma/blob/v0.15.4/src/host_task_api.zig#L659-L665)の拒否条件と一致する。両配列をALIGNして完走した。これらは診断コードの修正であり、Sigmaの不具合とはしていない。

集計対象の9runはすべて終了0、全返却byte一致、stack depth0。loader変更後の既存音源試作比較も398ケース一致・終了0を確認した。全体試験・他OS・CPUとの重なり・実際の供給切れ改善は未検証。製品src/play.fs、Sigma本体、OS設定、音量やPCMキューは変更していない。

## 次の判断

今回の公開APIでの費用切り分けは完了。本体採用は引き続き見送る。次はレモンに以下を確認する。

1. **常駐する別SIGMAの試作（推奨）**：毎jobのVM復元を行わない別方式を比較する。まず有限バイナリ往復と回収を検証する。速度改善は未測定。
2. **Sigma側で内部段階を計測する**：VM復元・worker許可検査・実行時検査等を分けるため、新たな計測対応が必要。今回の「Sigma本体を変更しない」範囲を超えるので、着手前に確認する。
3. **並列化を保留する**：#3202等の発生条件調査へ戻る。

証拠は`build/audio-task-cost-3234/`。集計対象はminimal-run1〜3.log、audio-run1〜3.log、audio-controls-run1〜3.log、results.json。固定版ソースはsource/、回帰比較はequality-regression.log、集計負例はsummary-negative.log。私有共有先は`FM7emu/audio-task-cost-3234-20261219T1225`。ROM・ゲームは含めない。
