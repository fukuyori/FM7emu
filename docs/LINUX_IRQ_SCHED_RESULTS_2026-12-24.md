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

## 全データの再解析（#3827）

全2400frameの相対時間と絶対timeline、全PCM書込みの件数・ior・累積位置、ステレオ録音、全perfイベントとraw sample数、時計属性、LOST、主TIDのswitch/wakingとtimehistを照合し、構造検査が成功した。4runで共通する95入力hashも一致。さらにLinux原本側で各181入力（計724件）を再ハッシュし、記録値と一致した。collectorのscript hashも保存ready manifestと一致している。

全runで生成PCM958292byte／479146標本が保存ゲートと一致し、SHA256は`ced550527b5b0fa1f5a3e4a630d0c23035ecb37c7e35e47dd0425e8899eaf4c8`。両CPU状態・各RAMも全byte一致し、flush済み論理音源状態も一致した。論理音源の比較では、既存codecの未使用PCM backing領域だけを正規化し、元ファイルを保持した。

| run | 受理標本数 | 左右録音 | 最初の不一致位置 | 比較範囲の末尾欠落 |
|---|---:|---|---:|---:|
| 1-A | 483891 | 全標本一致 | — | 0 |
| 2-B | 488845 | 不一致 | 296471 | 0 |
| 3-B | 483978 | 全標本一致 | — | 0 |
| 4-A | 488727 | 不一致 | 296314 | 0 |

両供給切れの観測frameは360だった。補充後の非0 anchorは左右とも一意で、累積位置ずれは2-Bが169標本、4-Aが326標本。これを欠落標本数とは呼ばない。raw monitorにpacket時刻はなく、装置が空になった厳密時刻は特定できない。またPCM-QUEUEDは[既存の契約照合](FM_PERFORMANCE.md)に従いsoftware ringの値として扱い、OS/device側の未再生時間に換算しない。

## IRQ付きで観測した1件

2-Bのframe360で観測した供給間隔は15.998ms。全区間が主TIDのon-CPUで、runnable待ち・blocked待ち・分類不能は0だった。

記録対象のIRQ handler区間と、主TIDが実際に載ったCPUの区間との共通部分は、入れ子を和集合にして**49.675µs（0.310508%）**。UTIMEの±1µsと時計offset範囲を保っても、この窓の値は同じだった。別方式の検査でも、個別pairをCPU別の開始/終了イベントへ展開してsweep集計し、49675nsと一致した。Bの両記録とも未対応の初末IRQ区間は0で、entry/exitの対応が成立した。

残り15.948325msを純粋なエミュレーターCPU時間とは扱わない。除外したirq_work、NMI、firmware、hook前後、計測処理等は残り得る。今回の1観測では取得対象handlerが区間の大部分を占める結果ではなく、主threadの順番待ちやblocked待ちも観測されなかった、という範囲の結論にとどめる。IRQ付き3-Bには供給切れ観測がないため、失敗窓のIRQ値は出さない。IRQなし4-Aへ2-Bの値を流用しない。

## 直前の累積時間と観測負荷

供給切れ直前31個の完了frameを、同じログから集計した。CPU区間には同期音源処理を含み、全てwall時間である。

| 指標（ms） | 2-B | 4-A |
|---|---:|---:|
| CPU＋GEN＋FLUSH＋SHOW | 530.030 | 574.582 |
| PACE | 2.152 | 0.033 |
| 合計 | 532.182 | 574.615 |
| 公称供給予算 | 515.747 | 515.747 |
| 予算超過 | 16.435 | 58.868 |

2-Bのframe329開始から360の観測まで（当該frameの途中も含む）の547.500msでは、on-CPU 545.368465ms、runnable 0.035884ms、blocked 2.095651ms、記録IRQ handler 1.780849msだった。この窓は上表の31完了frameだけの窓と異なるため、そのまま差し引かない。

既存PACE sourceモデルでは再基準化回数の範囲が0／1／0／1回となったが、失敗runの変更frameを一意に決めることはできない。これは変数変更履歴を直接記録した結果ではない。PACE変更の根拠へ置き換えない。

末尾GENの平均はAが8935.170833µs/frame、Bが9230.545000µs/frameで、Bは3.305747%長かった。B同士にも差があり、4runだけで差をperfだけへ帰属しない。計測負荷ゼロとも扱わない。供給切れはA/B各1runに残り、今回の結果から原因解消や一般的な発生率を結論しない。

## 保存と再現

IRQ解析JSONはLinuxとWindowsで完全一致した。私有共有先`FM7emu/irq-sched-3827-evidence-20261224`へ`scheduler-analysis.json`、`irq-analysis.json`、`linux-irq-analysis.json`、`linux-integrity.json`、`lookback-independent-analysis.json`と検査スクリプトを保持した。

`analyze-perf-sched-campaign.py`へ原本外の新規JSONを指定できる`--output`を追加した。省略時の従来動作を保持し、指定時は入力内の出力と既存ファイルを解析前に拒否する。実help、今回の全データ解析、拒否時のファイル不変を検査した。IRQ解析器の数値処理は今回変更していない。

#3826/#3827を完了する。今回の4runへ追加せず、供給切れ・録音不一致の課題#3548/#3291とIssue #1は継続する。IRQ区間と待ちを区別できた範囲、直前の予算超過、残るCPU/GEN費用変動を引き継ぐ。
