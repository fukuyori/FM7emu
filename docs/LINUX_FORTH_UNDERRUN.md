# Linux Forth音源の供給切れ調査（#3548）

2026-12-23、保存済みログを再解析した。新しいLinux接続・測定・録音は行っていない。対象は2026-12-22の私有比較で、Sigma 0.15.7のSHA256は`d3787a42d6ffe0d65336e9f7ebb37bb5b760724cf8f21e3096f94ac1f8d98640`。後の製品検査に使った別hashの実行体と混ぜない。元の結果は[Linux比較記録](NATIVE_AUDIO_LINUX_RESULTS.md)を参照。

## 長時間性能ログの再照合（#3571）

`build/native-audio-compare/bench-linux-resume-18000-20261222-2013/`の4ログ、計72,000行を解析した。各行の5段階時間の和はtotalと一致し、最終emittedはRESULTと一致した。保存済み両方式のbench/audio/player/machine計8ファイルは当時のmanifestと一致し、分析入力も前後hash不変だった。

| run | 方式 | 最終gap / underrun | 最長frame ms | PACE以外の平均壁時間 ms | 設定上の1frame時間との差 ms |
|---|---|---|---:|---:|---:|
| 1 | Forth | 5 / 5 | 22.503 | 16.106840 | 0.530160 |
| 2 | native | 0 / 0 | 17.773 | 8.653474 | 7.983526 |
| 3 | native | 0 / 0 | 17.783 | 8.681474 | 7.955526 |
| 4 | Forth | 18 / 18 | 22.098 | 16.564217 | 0.072783 |

設定上の1frame時間は262 slice × 127 cycle ÷ 2MHz = 16.637msである。Forthの平均余裕は小さいが、この平均値を供給切れの原因や許容上限とは扱わない。全4runで単一frameの33ms超はなかった。

このCSVは`cpu_us,gen_us,flush_us,show_us,pace_us,total_us,emitted`の7列だけで、gap/underrunは先頭RESULTの最終集計に限られる。そのため、長時間runの5回・18回がどのframeで起きたかは、今あるログから復元できない。最長frameを供給切れの発生frameと呼ばない。

`cpu_us`はゲストCPU実行区間の壁時計時間で、ホストCPU使用時間ではない。`gen_us`はframe末尾の合成だけで、ゲスト実行中の音源同期はCPU区間に入る。FLUSHにはqueue照会・補正・PCM送信が入り得る。process CPUはRUSAGE_CHILDREN差分で回収済み子孫を含み得る。emittedはAUDIO-FILLの補充無音や件数補正を含まないため、そこからgap発生位置を逆算しない。

私有再解析は`build/linux-underrun-3548-20261223/timing/analyze.py`と`timing-summary.json`に保存した。元の生ログ・ROM・PCMはGitへ含めない。
