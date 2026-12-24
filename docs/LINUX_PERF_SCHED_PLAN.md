# Linux音切れ調査の外部スケジューラー計測（#3775〜#3777）

2026-12-24、利用者の「すすめて」により、[Sigma Issue #13の回答](https://github.com/fukuyori/ForthSigma/issues/13#issuecomment-8022393411)に沿った`perf sched`方式を開始した。公開スレッドCPU時計APIの追加案は不採用のまま。Sigma本体のビルド・導入、sysctl、CPU配置、音量、製品の音源算法・キュー設定は変更しない。

## 工程とゲート

1. #3775：権限・時計対応・記録欠落・観測負荷を短い試験で確認する。
2. #3776：成立後、専用コピーのPCM・状態一致を検査し、600frameのtraceなし／あり／あり／なし対照を最大4run採取する。
3. #3777：主スレッドTIDに絞り、音切れとCPU実行・合成・表示の区間を、CPU上の実行、実行可能状態での順番待ち、それ以外の非実行時間へ対応付ける。

スケジュール上CPUに載っている時間を、割込み等を除いた厳密なスレッドCPU時計と同一とは扱わない。非実行時間全体をrunqueue待ちとも呼ばない。記録欠落、時計補正、観測による挙動の変化が原因判定を妨げる場合は、本計測を進めず具体的な方法を再検討する。

## 最初の短い試験

`tools/perf-sched-clock-probe.fs`は、20回の約20ms busy／20ms sleepと、`UTIME`・`NTIME`の挟み込みを記録する。ROM、エミュレーター本体、窓、音声は使わない。Pythonの補助プログラムが、同じホストの実時刻と`CLOCK_MONOTONIC`を挟んで読み、対応範囲と主スレッドTIDを保存する。

一般ユーザーでの事前実行は終了0、20行の時計データを取得し、`NTIME`が前後の`UTIME`の範囲に収まることと、約0.81秒の試験中に共通の実時刻−単調時計オフセット範囲が存在することを確認した。実行体・検査ファイルの前後ハッシュは一致した。これは時計の事前確認であり、perfの記録成功や長時間の時計安定を示すものではない。

導入済みperfは7.0.14。`perf_event_paranoid=4`、tracefsはroot専用で、SSH接続での`sudo -n`は対話認証が必要との結果だった。設定を緩めず、短時間のperf記録とレポート処理だけsudoで実行する。Sigmaの時計probe自体は呼出し元の一般ユーザーとして起動する。

指定共有先に置いた3ファイルを使い、Linux端末で次を実行する。

```sh
sudo bash ~/Dropbox/.agent/FM7emu/linux-perf-sched-3775-20261224/run-perf-sched-preflight.sh
```

スクリプトは自分の配置先に新規`recording-*`ディレクトリを作る。`perf sched record -a --clockid mono`で短いprobeを記録し、ヘッダー、イベント属性、ns表示のイベント列、欠落表示、`timehist --state`を保存する。記録コマンドには15秒の上限があり、各結果ファイルの所有者を呼出し元へ戻す。既存ファイルは上書きせず、OS設定は変更しない。

取得後は、clockidとTID、busy/sleep区間との対応、欠落・時刻の連続性、traceなしとの観測負荷を確認する。ゲート成立前に600frame対照は開始しない。取得データは私有共有先に保持し、公開Issueへの結果コメントは本文を用意して利用者の投稿指示を受けてから送信する。

参考：[perf sched](https://www.man7.org/linux/man-pages/man1/perf-sched.1.html)、[perfの権限](https://docs.kernel.org/admin-guide/perf-security.html)。
