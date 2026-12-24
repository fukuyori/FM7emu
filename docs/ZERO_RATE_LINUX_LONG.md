# 包絡率最適化の長時間Linux対照（#3813）

2026-12-24、[短い録音対照](ZERO_RATE_LINUX_CAPTURE.md)で改善が得られなかったため、録音を外して費用を比較した。対象は#3811反映前／反映後／反映後／反映前、各18000frameの4run。perfは追加していない。導入済みSigma 0.15.7、既存のworkload・主task軽監視を使用し、OS・音量・mute・queue・PACEは変更していない。

## 結果と採否

| run | gap / underrun | lost | 対象process群 CPU秒 |
|---|---:|---:|---:|
| 1 反映前 | 22 / 22 | 0 | 311.179651 |
| 2 反映後 | 3 / 3 | 0 | 297.942034 |
| 3 反映後 | 3 / 3 | 0 | 299.545786 |
| 4 反映前 | 19 / 19 | 0 | 310.882220 |

| 指標 | 反映前2本平均 | 反映後2本平均 | 短縮 |
|---|---:|---:|---:|
| GEN wall µs/frame | 9330.267778 | 8747.126833 | 6.249992% |
| CPU区間 wall µs/frame | 5880.513361 | 5804.777028 | 1.287920% |
| 対象process群 CPU秒 | 311.030936 | 298.743910 | 3.950419% |
| 全区間 wall µs/frame | 16751.363583 | 16652.526556 | 0.590024% |

GENとprocess CPUの両方が減り、後述の事前基準を満たしたため製品反映を保持する。PACE待機は687.620833→1248.615111µs/frameへ増え、計算費用の削減率をFPS向上率としては扱わない。

供給切れ件数は今回の対照で少なくなったが、反映後にも各3件残った。短600frame録音では逆方向だった事実も保持し、この4runを一般的な供給切れ改善率や原因解消とは扱わない。今回は録音していないので、残る録音不一致の解消も示さない。#3548/#3291とIssue #1は継続する。

全4runが終了0、固定入力・実行体・音量/mute不変、期限超過なし、主task読取りエラー0、所有processとsink input残留なし。各runの排出標本数14374368と、末尾の論理音源状態・両CPU/RAMが一致した。LinuxとWindowsで全72000行を再集計し、結果JSONが一致した。

## 採否と集計方法

4run集計前に、GEN平均と計測対象process群のCPU平均がともに減る場合に費用削減として保持し、どちらかが増えれば製品反映を戻す基準をtqueへ記録した。供給切れ回数だけでは採否を決めない。保持した場合も、単一host・単一workloadの結果を一般的な改善率や原因解消へ置き換えない。

`tools/bench-render-linux.py`は、両版の保存済み600frame gate（生成PCM、音源、両CPU/RAM）が全hash一致した後に開始する。source・ROM・実行体・include・計測器を固定し、同一のbench本文を生成する。起動前後の音声sink設定、全runの終了・所有process・入力hash・末尾状態も検査する。

末尾音源生成GEN、同期音源処理を含むCPU区間、出力FLUSH、表示SHOW、待機PACEは順番に取ったwall時間。各frameの5区間和とtotal、排出標本累積を全行照合する。process CPUは所有子のuser+sys合計で、起動・warmup・復元・helper・終了も含む。システム全体のCPU時間ではない。

`tools/analyze-render-linux.py`で全72000行と保存集計値を再照合する。末尾音源はflush済みcount=0を検査し、未使用PCM backing領域8192byteを正規化した論理状態を比較する。CPU scalar状態と各RAMはそのまま全byte比較する。録音は含まないため、受理PCMとmonitor波形の一致を示す検査ではない。

## 再現

```sh
python3 tools/bench-render-linux.py \
  --baseline /private/before --candidate /private/after \
  --gate-before /private/before-prepared/gate-result.json \
  --gate-after /private/after-prepared/gate-result.json \
  --output /private/new-long-abba --frames 18000
python3 tools/analyze-render-linux.py /private/new-long-abba \
  --output /private/new-long-analysis.json
```

出力先は新規にする。Sigmaのbuild/installやOS設定変更は含めない。私有共有先の`FM7emu/zero-rate-long-3813-20261224`へ生ログ・入力manifest・状態を保持する。

ROMを含めない回収アーカイブ`zero-rate-long-3813-results-20261224.tar.gz`のSHA256は両側で`927333c57695d754eb3b6f015d9fb08ed429b10997dfaaa55cfecadf45742379`。Windows展開先は共有先の`zero-rate-long-3813-evidence-20261224`。sourceと試験は#3811の3OS回帰時から変更していない。
