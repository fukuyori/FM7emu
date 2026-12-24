# Sigma Issue #13への報告文案

投稿先：[Issue #13](https://github.com/fukuyori/ForthSigma/issues/13)。以下はレビュー用で、まだ送信していない。

---

提案された`perf sched`方式で、FM7emuの外から計測できました。

Linux 7.0.0-56-generic、perf 7.0.14、Sigma 0.15.7（SHA256 `10f27b3bab34c450ab40d484fc0a7183403a3b1c74e5a35e42158df59bbeb5c0`）を使用しました。perfだけsudo、Sigmaとmonitor録音は一般ユーザーで動かし、OS設定・音量・queue閾値・音源算法は変更していません。

先にbusy/sleep probeで、UTIME/NTIMEとPythonの実時刻・単調時計の対応を確認しました。perfは`--clockid mono`で記録し、各runでも時刻の挟み込みを行いました。固定仕事量の短い対照では、perfありは前後のなし平均より0.512%長く、無影響とは扱っていません。

同じForth音源診断のperfなし／あり／あり／なし各600frameで、gap/underrunは8／4／4／0回でした。全runで生成PCM、論理音源状態、CPU/RAMがゲート結果と一致し、終了・固定入力・音量・資源回収も照合しました。中央2runの記録は298496／301719イベントで、報告された欠落0、clockid=monotonic/1、全処理区間を対応付けられました。

中央2runの計8回について、前WRITE終了からunderrun増加を観測したWRITE開始までの区間を調べました。合計148ms中、主TIDがCPU上にあった時間は147.992178ms、runnable待ちは7.822µs、blocked待ちは0でした。直前31frameを含めてもrunnable待ちは最大0.167ms、blockedは最大1.078msで、その31frameの処理時間は設定時間を15.343〜74.829ms超えていました。

測定全体のGEN区間は平均9.786〜10.206ms/frame、CPU区間は6.041〜6.687ms/frameでした。今回の観測範囲では、主スレッドが順番待ちやblocked待ちで長く停止していた記録はなく、CPU上で消費する処理時間を優先して調べる根拠が得られました。ただしCPU上の時間から割込み等の影響を除外したわけではなく、CPU区間にも音源同期処理が含まれます。

供給切れのあった3runでは、録音と受理PCMにずれがあり、補充後のanchorを左右で一意に照合できました。最後の0回のrunは完全一致でした。monitor rawにはpacket時刻がないため、装置側の空になった瞬間を直接perfへ結び付けたわけではありません。カウンター増加の観測区間との対応として扱っています。

外部計測で今回の区間分離は成立しました。公開スレッドCPU時計APIの追加を前提にする必要はありません。4runだけでperfの因果効果や音切れ解消は結論せず、FM7emu側の処理費用の調査を継続します。

詳細はFM7emuの`docs/LINUX_PERF_SCHED_RESULTS_2026-12-24.md`に記録しました。投稿時には公開先を確認してリンクを付けます。
