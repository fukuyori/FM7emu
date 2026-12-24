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

## 600frame収録の全イベント対応（#3572）

queued/stop1各ABBA、計8runの`child.log`・受理PCM・録音rawを再解析した。各runの通常書込み600件とframe時間600行を対応付け、メインでも計4,800組について、生成数と要求数の差が初回4800標本の前置きと既存の±1標本補正の範囲であること、全要求受理・ior=0を照合した。

| 収録 | Forth run | underrun増加の測定frame（1始まり） | 各イベント後の累積ずれ（標本frame） |
|---|---|---|---|
| queued | 1 | 81, 267, 309, 411, 527, 588 | 381, 484, 509, 561, 956, 1154 |
| queued | 4 | 435, 525, 591 | 2, 78, 114 |
| stop1 | 1 | 264, 348, 426, 510, 594 | 185, 241, 285, 338, 394 |

全14件で送信前queue=0、要求・受理4800標本、補充列はすべて0だった。補充後512標本の位置から128標本をanchorとして探すと、左右とも一意に同じ録音位置へ対応した。初回3件だけでなく、その後の増加位置にも受理列と録音のずれが対応している。native4runとstop1のForth最終runは全標本一致を保持する。

14件の補充WRITEそのものは13〜14µsだった。前回WRITE終了から補充WRITE開始までは16.710〜23.564msで、この区間と「当該frameのCPU＋GEN、前frameのSHOW＋PACE」の和との差は全14件で5〜11µsだった。照会やtrace処理等がこの区間の大きな空白を占めた記録はなく、当該WRITE自体の長い待ちも観測されていない。

ただしCPU/GEN/SHOW/PACEは壁時計の区間であり、実行CPU時間とOSによる待ち時間を分けていない。大部分の供給間隔がこれらの区間と対応することから、合成・表示・CPU処理のどれか一つを原因には決められない。raw収録にはpacket時刻もないため、monitor側で欠落が生じた正確な時刻は復元できない。

分析に使った24ファイルは前後hash一致。私有結果は`build/linux-underrun-3548-20261223/capture/results.json`、メインの独立照合は同folder上位の`main-cross-check.json`に保持する。解析scriptの初回は入力base pathの階層誤りで停止し、修正後に全assertと照合が成功した。原ログは変更していない。

## 現在の方針（2026-12-24）

レモンの「採用しない」により、スレッド別CPU時計APIを前提とする計測案と#3591の受入れを中止した。その後、Sigma Issue #13の回答を確認し、レモンの「すすめて」により`perf sched`による外部計測を開始した。#3775で権限・時計・欠落・負荷の短いゲートを確認し、成立後に#3776の600frame対照、#3777の区間対応付けへ進む。[外部計測の計画と実行手順](LINUX_PERF_SCHED_PLAN.md)を参照。原因調査#3548は継続し、APIの回答や対応版導入を待つ方針には戻さない。以下は以前の検査結果と判断の履歴。

## 承認された追加計測の方針（#3576）

frame対応自体は600frame収録で得られた。次に必要なのは、処理区間の実行CPU時間と待機・スケジューリング時間を分ける記録である。

推奨は、現在導入済みのLinux Sigmaを読み取りで固定し、現行Forthの私有コピーで短い対照を取る案A。計測方法と観測負荷の確認・準備に約20分、600frame×4runと解析に約20分を見込む。正式なCPU時計または既存のproc監視で必要な区間を分離できることを準備で確認し、できなければ実測前に方法を再提示する。runtimeが旧hashと異なる場合は別条件として記録し、旧5/18件の原因や解消を直接結論にしない。

案Bは、追加計測を後日にして現在の証拠を保持する。レモンから「すすめて」との回答を受領し、案Aを#3577の時計確認と#3578の診断準備へ分割した。計測は最大4runとし、再現しなくても自動で追加しない。OS・音量・queue閾値・CPU配置は変更せず、Sigmaのbuild/installも行わない。既存の音声利用があれば開始を見合わせる。

## CPU時計の準備ゲート（#3577、2026-12-23）

導入済みLinuxのSigma 0.15.7を確認した。SHA256は`10f27b3bab34c450ab40d484fc0a7183403a3b1c74e5a35e42158df59bbeb5c0`で、旧供給切れの実行体とは異なる。開始時にSigmaと既存sink inputはなかった。専用の私有コピーだけを使い、runtimeとinclude・source・ROMのhashを検査前後で照合した。

`/proc/thread-self/schedstat`の第1列を、毎回OPEN/READ/CLOSEするprobeを実行した。1000回の読取りを6.494msで行い、CPU値は8種類、更新差は998,868〜1,000,306nsだった。読取りを壁時計で挟んだ時間は平均6.418µs、最大31µs。この取得方法の実効更新は約1msで、数µsのFLUSHやsub-msの残差を分ける用途には粗い。`sched_schedstats=0`だったため、第2列も待ち時間の根拠にはしない。

導入済み辞書には正式な`CPUTIME`があった。[Sigma固定source](https://github.com/fukuyori/ForthSigma/blob/39e9fce3de4258941acc52a5192c0a3561351e26/src/main.zig#L309)ではLinuxの`getrusage(RUSAGE_SELF)`による**プロセス全体**のuser/system累積µsである。[語の実装](https://github.com/fukuyori/ForthSigma/blob/39e9fce3de4258941acc52a5192c0a3561351e26/src/core/words_system.zig#L238)はuser、systemの順にdoubleを返す。実機で1000回の読取り時間は平均0.819µs、最大24µs。20msのbusyではCPUが約19.97〜19.99ms、20ms sleepでは14〜22µs増加し、process時計としてbusy/sleepを区別できた。

ただし、実際の窓・音声・同じ自作負荷を使った20frameの準備runで、Sigma本体のtask数は58回の観測で1/2/3、Sigma自身による`CLONE_THREAD`は2件だった。`strace -ff --seccomp-bpf`でclone/clone3/fork/vfork/execveだけを記録し、外部pacatのprocess生成とは区別した。したがってCPUTIMEを主スレッドの実行時間へ読み替えられず、wallとの差も主スレッドの待ち時間にはできない。このrunはスレッド条件の検査で、性能値や供給切れの発生率を評価する測定ではない。

主スレッド分離のゲートを満たさなかったため、**600frame×4runは開始していない**。20frame runの終了は0、入力hashは全一致、Sigma/pacatとsink inputの残存はなかった。proc probeの初稿はトップレベルDOのcompile errorで停止し、定義内へ修正した第2版は終了0でbusy/sleep検査も成功した。初稿の失敗ログを保持する。

私有証拠はWindowsの`build/linux-cpu-probe-20261223/`と、指定共有領域の`FM7emu/linux-cpu-probe-20261223-1010/`。`gate-summary.json`、`proc-clock-v2.log`、`cputime-clock.log`、`thread-gate-results.json`とtraceを保持する。

## 診断の成立判定と次の選択（#3578、#3584）

ForthのみA/B/B/A、600frame×最大4runとし、A/Bに共通の壁時計・イベント記録を置き、BだけCPU時計を取得する設計を用意した。6境界の生時計値を有限配列へ保存し、counterは装置停止前にsnapshot、配列出力はdrain/close後に行う。AのCPU欄0は取得無効の印で、実測CPU0ではない。

ただしCPU時計の対象・分解能ゲートが不成立だったため、PCM/状態の同値確認と600frame対照は開始していない。元の設計目的に合う時計を使うことになった場合、busy/sleep・別スレッド分離・取得負荷、装置なしの生成PCM/状態一致の順で準備を再開する。平均取得費用を機械的に差し引いたり、process CPUをthread CPUに置き換えたりしない。

次の判断を#3584へ登録し、レモンが案Aを選択した。#3590で呼出しスレッドのCPU時計APIを[Sigma Issue #13](https://github.com/fukuyori/ForthSigma/issues/13)へ要望し、投稿本文を再取得して完全一致を確認した。[要望本文と決定](SIGMA_THREAD_CPU_CLOCK_REQUEST.md)を参照。#3591で契約確定と対応版導入後の受入れを行い、成功後に本来の計測へ戻る。既存CPUTIMEを使うプロセス全体の傾向測定へ変更する案Bは採らない。
