# sched/IRQ併記計測の結果（#3826／#3827）

レモンが2026-12-24に[準備済みコマンド](LINUX_IRQ_SCHED_PLAN.md)を実行し、`linux-irq-sched-3819-20261224/campaign-bMMrX6`へ4runを保存した。最初のrunの時計bridgeは18:44:26 JST。以前の4runとは別の追加採取であり、以降の自動追加は行わない。

## 採取の終了検査（#3826）

| run | perf | gap / underrun | lost | perf sample数 | 報告LOST |
|---|---|---:|---:|---:|---:|
| 1-A | なし | 0 / 0 | 0 | — | — |
| 2-B | sched＋IRQ | 1 / 1 | 0 | 1031673 | 0 |
| 3-B | sched＋IRQ | 0 / 0 | 0 | 1263942 | 0 |
| 4-A | なし | 1 / 1 | 0 | — | — |

各600frame、排出479146標本、一般ユーザーuid1000、全run終了0。保存gate349入力と一式16コードの事前検査が各runで成功し、固定入力・音量/muteの保持、frame内時刻順、共通時計offset範囲、終了後のSigmaとsink inputの回収も成立した。個別runの保存gate比較も成功している。選択されたIRQイベントは24個で、handler/softirq/local timerと利用可能な追加vectorのentry/exitを含む。

この段階のLOST確認はraw record集計とheader/evlistによる。全イベントの再読取り、生成PCMと録音、主TIDの配置とIRQ区間の照合は#3827で続ける。供給切れ件数だけでperf効果や原因解消とは判定しない。

ROMを除いて回収した`campaign-bMMrX6-evidence.tar.gz`のSHA256はLinux/Windowsで`3439d687a9397f098e02714c340444544215a880d64486beab61102d30371c86`と一致した。元記録を保持し、解析はWindows共有先`FM7emu/irq-sched-3827-evidence-20261224/campaign-bMMrX6`の展開コピーで行う。
