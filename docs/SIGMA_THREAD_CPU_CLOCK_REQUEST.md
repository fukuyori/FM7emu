# Sigmaへのスレッド別CPU時計API要望案（#3584）

これは投稿前の本文案。レモンの投稿指示を受けてからGitHubへ送信する。語名・stack効果は提案の段階であり、FM7emuへ架空のAPIを実装しない。

## 要望本文案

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

## レモンに確認する選択肢

案A（推奨）は、この要望をSigmaへ投稿し、提供後の受入れから元のスレッド別計測へ戻る。案Bは、既存CPUTIMEを使うプロセス全体の傾向測定へ目的を変更する。その場合、主スレッドだけの待ち原因は結論しない。投稿前にA/Bを確認する。
