# native音源の採用案（#3458、2026-12-22）

レモンの「推奨で」によりForth既定・native選択式を採用し、製品へ反映した。[使い方](NATIVE_AUDIO_SELECTION.md)と[製品統合検査](NATIVE_AUDIO_PRODUCT_RESULTS.md)を参照。以下は方式決定時の比較と判断を保持した資料である。

FM7emuで検査した範囲ではSigmaの追加音源APIを受け入れる。Sigmaへ追加修正を要求する根拠は、今回の検査では得られなかった。FM7emuへの反映は、**既存Forthを既定に残し、nativeを選択できる方式**を推奨する。製品の標準音源は現在もForthである。

## OSごとの結果

同じ固定負荷での各OS内Forth/native比較。CPUは各2回の平均であり、異なる機種やOSのCPU秒数を直接比較しない。

| OS | nativeの全体CPU変化 | frame末尾の音源生成 | デジタル出力・終了 |
|---|---:|---:|---|
| Windows | -32.37% | [保存結果](NATIVE_AUDIO_WINDOWS_RESULTS.md)参照 | [queued/stop1計8回が全標本一致](NATIVE_AUDIO_SHUTDOWN.md) |
| Linux | -43.92% | -75.89% | native4回が全標本一致、Forthは4回中3回で供給切れと不一致 |
| macOS | +1.62% | -53.54% | queued/stop1計8回が全標本一致 |

Linuxの詳細は[Linux結果](NATIVE_AUDIO_LINUX_RESULTS.md)、Macは[Mac結果](NATIVE_AUDIO_MACOS_RESULTS.md)。Windowsは既存の固定実行体で保存した結果を使い、今回の作業ではWindowsのSigmaを起動していない。Macで末尾生成が短縮しても、全体CPU低減は得られなかった。FPSやすべてのゲーム・機種での改善率とは扱わない。

機能/API・時刻・SSG・bus契約、所有権・寿命・reset/音声再開・SAVESYS起動の検査は各OSの記録へ残した。SAVESYSでの起動時handle再生成は、チップの途中状態保存・復元とは異なる。録音はデジタル経路の検査で、物理スピーカーやA/V同期の判定へ広げない。

## 残る差と新しい問題

nativeには既知8ファイルの差がある。6件は旧Forthのphase/timer/context/codecを直接利用する内部・試作検査、2件は先頭SSG周期と任意時刻のsink件数。期待値の緩和や試験削除で消していない。[Windows比較](NATIVE_AUDIO_WINDOWS_RESULTS.md)と[独立レビュー](NATIVE_AUDIO_INDEPENDENT_REVIEW.md)の境界を採用後の設計でも維持する。旧内部状態や並列プロトコルをnativeが提供するという前提では実装しない。

Linux Forth側の新しい供給切れは[FM7emu Issue #1](https://github.com/fukuyori/FM7emu/issues/1)、tque #3548へ分離した。長時間のgap/underrunはForth5/18回、native両回0。収録ではForth3回の失敗を保持し、両版合格とはしていない。CPU・表示・backend待機の原因切り分けを次の調査とする。Sigmaの不具合と断定してIssue12を開き直す根拠にはしない。

## レモンに確認する反映方針

| 選択肢 | 内容と判断 |
|---|---|
| Forthを既定、nativeを選択可能にする（推奨） | 既存動作を維持し、Windows/Linuxの負荷低減を利用できる。既知の互換差を説明し、選択した方式での製品entry/cleanupを検査する |
| nativeを既定、Forthを選択可能にする | 初期状態からnativeを使えるが、既知8差が既定動作へ及ぶ。Macでは全体CPU低減も得られていないため現時点では推奨しない |
| 比較候補として維持する | 製品へ選択機能を加えず、互換差とLinux Forth供給切れの調査を先に進める |

この方針をレモンが決めてから、互換範囲とsink件数契約を明記した実装手順、製品entry/cleanup、選択UI/CLIと実help、保存起動・終了回帰を具体化する。今回の採用案作成で製品音源の既定値やリリースを変更しない。
