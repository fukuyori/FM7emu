# schedとIRQを併記する追加計測（#3819／#3826／#3827）

## 12月26日の採取結果（#3900）

[録音と全フレームの解析結果](LINUX_IRQ_PAIR_RESULT.md)を参照。

専用手順は終了した。再実行しない。保存先は campaign-3DCAUo。対照1-Aは9.981730秒、計測2-Bは10.004859秒で各600フレームを完了し、両方ともgap、underrun、lostは0。2-Bのperfは603,269サンプル、LOST記録0だった。

両回とも本体・録音は終了コード0。生成PCM各479,146標本、両CPUとRAM、音源の論理状態が保存基準に一致した。出力先と音量64%・ミュート解除状態を保持し、終了時に対象プロセスや音声入力の残留はなかった。固定入力349件とスクリプト16件の照合、各回181入力の再ハッシュに成功した。回収アーカイブのSHA256はLinuxとWindowsで `0a0b80598a0ed75d87bff3a0d36e675f61cdfeef2ebaa0897d09698b2dfc348b` に一致した。

## 2026-12-26の追加計測（#3898、#3899、#3900）

レモンが対照1回と計測1回を選択。今回使うのは次の専用手順だけ。Linuxの通常のデスクトップ利用者が端末で1回実行する。

```sh
sudo bash ~/Dropbox/.agent/FM7emu/linux-irq-pair-3899-20261226/run-perf-irq-campaign.sh
```

1-Aはperfなし、2-BはschedとIRQ付きで各600フレーム。終了時の表示は `Saved two runs`。途中で失敗した場合も再実行せず、出力を保持する。開始前のイベント検査にはsudo認証が必要。計測後は両方の入力・状態・録音・音量・資源を照合し、2-Bの全フレームでCPU・GENの実行中、実行待ち、ブロック、記録対象の割り込みとキューの推移を調べる。過去の#3851の実行状況を復元することはできない。

[準備ツール](../tools/prepare-irq-pair.py)で検査済みの#3819一式から新規ディレクトリに生成した。固定入力349件と指定スクリプト16件が検査を通過。製品のsrc直下40ファイル中39件が同一で、audio.fsは記録用の先頭28行と書き込み4か所の置換のみ。模擬実行で順序と再実行拒否を検査し、非root拒否、イベント選択6条件、IRQ解析9条件を確認した。過去の1-Aと2-BでWindowsの録音比較、2-BでLinuxのIRQ解析を検証した。新しい計測の結果は採取後に記録する。

### 全フレームの解析準備（#3903）

採取後は既存のスケジューラーとIRQの検査で選択イベント、時計、欠落、音声、入力、資源を確認し、次のコマンドを使う。

```sh
python3 -B tools/analyze-irq-frames.py /private/campaign-XXXXXX --output /private/frames.json
```

2-Bの各フレームに書き込み直前のキュー、受理標本数、供給切れの累積回数を対応付ける。CPU・GEN・FLUSH・SHOW・PACE別に実行中、実行待ち、ブロックの時間をnsで保存する。irqは実行中に含まれる記録対象の割り込み区間で、irq_minとirq_maxは時計の対応範囲と両端各1µsを考慮した内側・外側の値。記録対象外の割り込みは分離できない。

検証には12月24日の保存記録 campaign-bMMrX6 の2-Bを使った。600フレーム、3,000区間、601回の書き込みを照合し、全5処理の状態別合計が#3827と一致した。360フレーム目のCPUとGENに重なった記録対象の割り込みはそれぞれ20,157nsと29,518ns。WindowsとLinuxの出力は改行をLFにそろえてSHA256が一致した。#3900の新しい計測結果は採取後に別途記録する。

## 以下は12月24日の4回版の記録

2026-12-24、[保存runtimeの検査](LINUX_SCHED_RUNTIME_AUDIT.md)では割込みを除いた時間を分離できなかったため、現行製品の供給観測窓と、記録可能なIRQ handler区間を対応付ける一式を準備した。前回の最大4runは終了済み。追加採取はLinux側の手動sudo操作後に限り、まだ開始していない。

## 開始方法と範囲

Linux端末で次の1行を実行する。#3826の開始判断に相当する。全体で約5分、完了時に`campaign-*`保存先を表示する。

```sh
sudo bash ~/Dropbox/.agent/FM7emu/linux-irq-sched-3819-20261224/run-perf-irq-campaign.sh
```

採取は現行版でA（perfなし）／B（schedとIRQ）／B／Aの各600frame、最大4run。以前のA/B版比較とは別で、計測負荷の対照でもある。Sigma・窓・音声・monitorは一般ユーザーとして実行し、perf記録・reportと必要なtracefs読取りのみsudo側で行う。Sigmaのbuild/install、新API、OS設定、CPU配置、音量/mute、queue、PACEは変更しない。

実際のIRQイベント可読性はsudo認証後、最初のrun前に検査する。利用できない場合は採取せず停止する。途中失敗も証拠と一度限りの開始markerを保持し、自動再試行や追加runは行わない。現在の`sudo -n`は対話認証が必要であり、ロクからこの採取は開始できない。

## 選ぶイベント

通常の`perf sched record`へ`-e`を追加する。[公開perf実装](https://github.com/torvalds/linux/blob/v7.0/tools/perf/builtin-sched.c#L4741)では既定のsched選択の後ろへ引数を追加する。既定のsched単独モードはそのまま使用できる。

- [generic IRQ／softirq](https://github.com/torvalds/linux/blob/v7.0/include/trace/events/irq.h)のentry/exit各2組。
- [x86 local timer](https://github.com/torvalds/linux/blob/v7.0/arch/x86/include/asm/trace/irq_vectors.h)のentry/exitを必須とし、reschedule、call_function等は両側が読める組だけを追加する。

同じ公開定義で`irq_work_exit`はperf samplingを禁止しているため、その組を選ばない。NMIやfirmware、hookの前後も全てを覆うわけではない。イベント一覧と実kernelのformatを結果へ保存し、残余を純粋なthread CPU時間と呼ばない。

## 固定入力と解析

検証済み`zero-rate-product-3811-20261224/prepared`を使用する。保存gate349入力、runtimeの実行先とhash、kernel release、一式16コードファイルをready manifestに固定した。開始前と各run前に一般ユーザーのcheckerで照合する。manifestが途中で変わっても停止する。copyでのhash変更拒否も検査した。

取得後の#3827では、まず既存`analyze-perf-sched-campaign.py`で全4runのPCM・状態・録音・時計・LOST・負荷対照を検査する。次に`analyze-perf-irq-campaign.py`で主TIDが実際に載ったCPUとIRQ区間を結び付ける。入れ子は区間の和集合にし、重複加算しない。capture初末の片側欠落が観測窓に重なる場合は原因判定を停止する。

UTIMEの丸め方向を仮定せず±1µsと時計bridge範囲を保持する。結果は記録したhandler hookの区間であり、装置が空になった厳密時刻でも純CPU時計でもない。perf/IRQ観測負荷が判定を妨げた場合も、追加採取へ自動移行しない。

```sh
python3 tools/analyze-perf-sched-campaign.py /private/campaign-XXXXXX --output /private/new-sched.json
python3 tools/analyze-perf-irq-campaign.py /private/campaign-XXXXXX --output /private/new-irq.json
```

## 準備の検証

Bash構文・非root拒否・fake tracefsイベント選択6条件、IRQ解析9条件、既存runtime/scheduler解析9条件が成功した。IRQ解析はCPU移動、入れ子、初末欠落、不一致pair、禁止イベント、時計変換を含む合成campaignも検査している。これを実IRQ採取の成功とは扱わない。旧保存runtimeの再解析結果も維持した。

指定私有共有先`FM7emu/linux-irq-sched-3819-20261224`へスクリプト・ready manifest・既存preparedへの参照・検査記録を用意した。ROM・媒体・生PCM・perfデータをGitへ登録しない。#3826の採取開始と#3827の実データ解析は端末操作後に進める。

prepared参照とcacheを除く回収アーカイブ`linux-irq-sched-3819-prepared-20261224.tar.gz`のSHA256は両側で`f6d6e3da6cec6bd6e21321589c1565491c9c1d19b1ccae6078b9685997b72e90`と一致した。製品source/test 135ファイルも#3811の3OS回帰記録と一致を維持した。
