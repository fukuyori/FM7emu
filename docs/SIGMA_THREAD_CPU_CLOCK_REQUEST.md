# Sigmaへのスレッド別CPU時計API要望（#3584/#3590）

## 現在の決定：不採用（2026-12-24）

レモンの「採用しない」により、このAPIを前提とする計測案と#3591の対応版待ち・受入れ作業を中止した。FM7emuの音切れ調査#3548は継続するが、APIの提供・導入を再開条件にはしない。既存CPUTIMEでの別の調査案へ自動的に切り替えることもしない。

2026-12-23、当時の作業記録ではレモンの「1」を案Aの投稿承認と解釈し、[Sigma Issue #13](https://github.com/fukuyori/ForthSigma/issues/13)へ以下の本文を投稿した。GitHubから再取得した本文は用意した要望本文と完全一致した。2026-12-24、レモンから投稿を知らないとの説明を受けた。投稿を含むことまで伝わっていたかは、タスク記録だけでは判断できない。以下の投稿本文と以前の計画は経過の記録として残す。

## 投稿本文

FM7emuのLinux音声供給切れ調査で、呼出しスレッドだけの累積CPU時間を読む正式APIが必要になりました。既存の`CPUTIME`はプロセス全体のuser/system CPU時間として維持し、別の語として提供することを相談したいです。

計測したいのは、ゲストCPU実行・音源合成・表示などの区間ごとの壁時計時間と、同じ区間に呼出しスレッドがCPUを実行した時間の差です。差は純粋なrunqueue待ちとは扱わず、sleep・I/O待ち等も含む非実行時間の指標にします。

現在のLinux Sigma 0.15.7（SHA256 `10f27b3bab34c450ab40d484fc0a7183403a3b1c74e5a35e42158df59bbeb5c0`）で以下を確認しました。

- `/proc/thread-self/schedstat`の取得は1000回・6.494msでCPU値8種類、実効更新は約1msでした。数µsの区間やsub-msの残差には粗い結果です。
- 正式な`CPUTIME`は20ms busyと20ms sleepを区別できましたが、[固定sourceの実装](https://github.com/fukuyori/ForthSigma/blob/39e9fce3de4258941acc52a5192c0a3561351e26/src/main.zig#L309)は`getrusage(RUSAGE_SELF)`で、プロセス全体の値です。
- 窓とPCMを使う短い準備runでは、Sigma自身に`CLONE_THREAD`が2件あり、task数1/2/3を観測しました。そのため、CPUTIMEを主スレッドのCPU時間とみなす計測には進んでいません。

必要な契約は次の通りです。

1. 呼出しスレッドのuser＋systemを含むCPU実行時間の累積値。他スレッド・別プロセスの値を含めない。
2. 単位、整数幅、実効精度、後退の扱い、利用できない場合のエラーを明記する。µs〜msの処理区間を測れる低負荷の取得方法を希望する。
3. 単一スレッドのbusy/sleepに加え、別スレッドだけをbusyにした時に呼出し側の値へ加算されないことを検査する。
4. 語名・stack効果・Linux以外の対応範囲を確定してから、FM7emu側の小さな受入れprobeを実装する。

Linuxの`CLOCK_THREAD_CPUTIME_ID`による呼出しスレッドの取得は、[Sigma内の既存テスト](https://github.com/fukuyori/ForthSigma/blob/39e9fce3de4258941acc52a5192c0a3561351e26/src/main.zig#L4598)にもあります。実装方式や語名はSigma側で判断をお願いします。今回FM7emuで必要なのはLinuxの計測ですが、他OSの対応も契約として区別できる形を希望します。

この要望は、音声供給切れの原因がSigmaにあると断定したものではありません。FM7emu本体の算法・音量・queue閾値・OS設定は変えず、正しい計測範囲を確保するためのAPIの相談です。FM7emu担当はSigma本体のbuild/installを代行しません。

## 以前の決定と計画（不採用により中止）

レモンは、要望をSigmaへ投稿し、提供後の受入れから元のスレッド別計測へ戻る案Aを選択した。既存CPUTIMEによるプロセス全体の傾向測定へ変更する案Bは採らない。

#3591で、Sigma側の契約確定とレモンによる対応版導入後に受入れを行う。公開契約とruntime/includeのhash、語の存在を確認し、busy/sleep・他threadの分離・単調性・取得負荷を小さなprobeで検査する。成功後にPCM/状態同値のgateと600frame最大4runへ進む。Sigma本体のbuild/installは代行しない。
