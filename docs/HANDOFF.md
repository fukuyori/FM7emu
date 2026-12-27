# 引継ぎ（2026-12-27）

## #3963 本体PSG発音時の比較完了、次は #3964 で判断

[本体PSGの3音を鳴らし毎フレーム音量を変えた比較](PSG_SILENT_3944.md)では、製品版の音声生成は4組すべてで長くなり平均0.76%増、フレーム全体は平均0.55%増。全8回でPCMと状態が一致した。本体PSG無音時の #3951 ではフレーム全体が6.73%短縮している。製品は変更していない。

次は製品を維持し、発音時だけ3音の更新ループを直接実行する案を検証用コピーで比較するか、追加検証を保留するかを決める。#3430 は別判断。以下は履歴。

## #3963 本体PSG発音時の速度測定前で停止

#3961 でレモンが案1を選択。[発音と音量変更を含む入力](PSG_SILENT_3944.md)を #3962 で準備し、計時を外して従来版と製品版のPCM・状態を照合した。速度測定はまだ始めていない。

レモンが他の処理の終了を確認し、再開を指示したら git status -sb と tque show 3963 を確認する。Linuxの私有共有先 FM7emu/psg-3962 の A・B を各回コピーし、#3951 と同じ AB、BA、BA、AB の順で測定する。入力は A.json・B.json、出力6ファイルは reference.json と照合する。check-A・check-B は発音確認専用で計時には使わない。以下は履歴。

## #3955・#3956 本体PSGの一括更新を製品に反映

#3954 で採用した[本体PSGの無音区間の一括更新](PSG_SILENT_3944.md)を反映した。Windowsの全59ファイルとLinuxの関連9ファイルが合格。両OSで従来版と製品版のPCM・状態・時刻が1,046か所で一致した。実音声での処理計10.55%短縮は採用前の比較値。音声供給切れと録音不一致は #3291・#3548 で継続する。

次は #3961 で本体PSGの発音・音量変更を含む入力で速度を比較するか、追加測定を保留するかを決める。#3430 の長時間比較は別判断。以下は履歴。

## #3953 Linuxの実音声比較完了、次は #3954 で採用判断

[本体PSGの一括更新](PSG_SILENT_3944.md)は、実音声で待ちを除く処理時間が平均10.55%短縮した。検証版は2回とも供給切れ0回で左右の録音が一致し、従来版は2回目に供給切れ1回、両側に142標本の無音が加わった。各2回のため #3291・#3548 は継続する。製品は変更していない。

#3954 では製品に反映して回帰試験を行う案を推奨する。別案は本体PSG発音時の速度を先に比較するか、現状を維持する。以下は履歴。

## #3951 速度比較完了、次は #3952 で判断

レモンの再開指示後、[本体PSGの無音区間の比較](PSG_SILENT_3944.md)をLinuxで実施。検証版は音声生成が平均10.45%、全体が6.73%短縮し、CPU区間は0.52%増加。全8回のPCMと状態が保存基準に一致した。製品は変更していない。

次はLinuxで実音声の供給切れと録音を両版で比較する案を推奨する。製品への反映、本体PSGが発音する別入力での比較、現状維持も選択肢。#3291・#3548は継続。以下は履歴。

## #3951 速度測定の前で停止中

レモンが #3945 で案1を選択。[検証版と従来版の照合](PSG_SILENT_3944.md)を #3949・#3950 で終えた。製品は変更していない。**レモンが他の処理の終了を確認し、測定開始を指示するまで速度を測らない。**

再開指示後に git status -sb と tque show 3951 を確認。Linuxの導入済みSigmaは今回0.15.8。#3944 の固定入力で計数を外し、従来版Aと検証版Bの実行順を入れ替えて比較する。PCM・状態の一致も確認する。実音声の評価と製品採用は別判断。以下は履歴。


## 再開時は #3945 の判断から（#3946、2026-12-26 22時台）

レモンの依頼で、[本体PSGの計測](PSG_SILENT_3944.md)を終えたところで作業を区切った。前回の「1」は #3943 の計測を選んだ回答。#3945 の回答はまだない。再開時は `git status -sb` と `tque show 3945` を確認し、レモンの選択を受けてから次へ進む。

1. **推奨は検証用コピーで従来版と比較する案。** 本体PSGの出力がゼロと確定する区間で、3音のカウンターと反転状態の更新をまとめる。固定入力では呼び出しを大幅に減らせる見込みがある。製品への採用は比較結果を見て別に決める。
2. **別の入力で適用頻度を先に調べる。** 今回はFMカードが鳴り、本体PSGは無音の条件に偏っていた。本体PSGにも発音や音量変更があるときに対象区間がどれだけ残るかを測る。
3. **見送る。** 現行製品を維持し、この案の実装や追加測定は行わない。

### 現在地

- 製品の基準は `b5684ce`。[CCとFD05](CC_FD05_COMPARISON_3922.md)と[6809のPC再読込削減](PC_FETCH_3933.md)を採用済み。Windowsの全58ファイルとLinuxの関連6ファイルが成功した。[FMカードのSSG周期再利用](SSG_LINUX_CAPTURE_3929.md)は #3930 で見送った。本体PSGの案とは別件。
- #3944（`0a58247`）は計測のみ。600フレームで797標本の区間が254回、798標本が346回。3音の更新呼び出しは実測1,437,438回、集約後の試算3,600回。**99.75%は呼び出し回数の削減上限**。候補の速度と音切れへの効果は、候補を作成していないためまだ測っていない。
- Linuxの音声供給切れと録音不一致は #3291・#3548 で継続中。#3430の長時間比較は別判断。今回の引き継ぎでは実音声の再生・録音や追加のperf採取は行っていない。

### 案1を選んだ場合の検証手順

1. forthz の `docs/FORTH_STYLE.md` 第4節と[計測記録](PSG_SILENT_3944.md)を参照する。私有共有先はLinuxの `FM7emu/psg-3944` とWindowsの `FM7emu/psg-3944-evidence`。計測時はLinux Sigma 0.15.7、直近の製品試験はWindows Sigma 0.15.8。再開時に導入版を確認する。
2. [SYNTH-TO](../src/synth.fs)の先頭標本を格納した後、fast と psg-zero がともに成立する残りの区間だけを対象にする。[PSG-TONE-STEPS](../src/psg.fs)に渡す実ステップ数を使い、時計が先行して更新がない場合も保つ。雑音・包絡・時計・DC補正・FM・BEEPの順序は変えない。
3. 同じ乱数列で復音、周期短縮、短い区間、途中出力、状態復元、FM時刻上限での例外を比較する。例外時は当該標本のPSGだけが先に進む場合に注意する。PCM・内部状態・時刻を照合し、意図的な誤りを試験が検出することも確かめる。
4. 製品構成のコード残量を測り、計数処理を外して従来版と候補版の実行順を入れ替え、同じ入力で処理時間を比較する。実音声の評価と製品反映はレモンの判断を受けてから行う。

以下は作業履歴。過去の「次の判断」は当時の記録として読む。

## #3944 本体PSGの無音区間を計測（履歴）

#3943で選んだ[本体PSGの状態更新回数の調査](PSG_SILENT_3944.md)を完了。固定入力600フレームで対象区間は797標本が254回、798標本が346回。3音の更新をまとめた場合の呼び出し回数は1,437,438回から3,600回に減る計算。速度への効果はこれから測る。製品は変更していない。#3945で検証用コピーでの比較に進むか、別の入力を先に調べるか、見送るかを決める。以下は履歴。

## #3942 6809命令取得時のPC再読込を削減（履歴）

#3934で採用した[PCを一度だけ読む案](PC_FETCH_3933.md)を製品に反映し、I/Oから見えるPCの更新順とSTOP-RUNの試験を追加した。Windowsの全58ファイル（件数を出す試験は計845,746件）とLinuxの関連6ファイル6,109件が成功した。両OSで状態・I/O・RAMなど7,766行が従来版に一致した。

次は#3943で、本体PSGの無音区間の長さと頻度を調べるか、PC変更前後をLinuxの実音声で比較するか、追加測定を保留するかを決める。#3933の速度は実音声を使わない比較値。音声供給切れは#3291と#3548で引き続き扱う。以下は履歴。

## #3933 6809のPC再読込を省く案の比較完了（履歴）

#3932で選択した[PCを一度だけ読む案](PC_FETCH_3933.md)は、Linux固定入力でCPU区間が平均3.21%、全体が1.20%短縮した。Windowsの混合命令では中央値は短縮、平均は増加。製品は従来版のまま。#3934で製品に採用するか、実音声で先に比較するか、見送るかを決める。以下は履歴。

## #3930・#3931 SSG周期の再利用を見送り、次の候補を選定（履歴）

#3930で[SSG周期の再利用](SSG_LINUX_CAPTURE_3929.md)は見送り、従来版Aを維持する。AとDの長時間比較は行わない。#3430は別件。#3932では次の2案から比較対象を選ぶ。いずれも速度への効果はまだ測っていない。

1. **6809の命令取得時にPCを一度だけ読む案を推奨する。** WindowsのSigma 0.15.8とLinuxのSigma 0.15.7で、[6809](../src/cpu/6809.fs)と[バス](../src/cpu/bus.fs)のハッシュが一致し、両方の `SEE STEP` と `SEE RUN-UNTIL` に `R.PC @ OP-PC ! R.PC @ DUP 1+ 65535 AND R.PC !` が現れた。R.PCとOP-PCは別セルで、間にI/Oはない。最初に読んだ値を複製してOP-PCに保存し、残した値をFETCHのPC更新以降の処理に渡す。通常のオペランド取得と命令先頭の取得でこの後半を共有する。[過去の固定入力](CPU_COST_3910.md)では両CPU合計で600フレームに11,834,049命令。特定の命令やポートに依存せず、変更範囲を命令先頭に限定できる。回数から短縮率は求められない。
2. **本体PSGの無音区間で3音の状態更新をまとめる案。** [SYNTH-TO](../src/synth.fs)は一括処理中に出力がゼロと分かれば標本値の計算を省くが、[PSG-TONE-STEPS](../src/psg.fs)は引き続き標本ごとに呼ぶ。[以前の計測](SIGMA_OPTIMIZATION_3914.md)では30フレーム差で71,871回。まずfastとpsg-zeroが同時に成立する区間の長さと頻度を数える。まとめる場合は雑音・包絡・DCの更新順、途中で例外が起きた時点の状態、音量を戻した直後の出力を保つ必要がある。

PC案は検証用コピーで従来版と切り替え、同じ乱数列で両CPUの状態、RAM、サイクル、I/Oの順序と読み取り時のPCを比べる。特に $FFFF からの折り返し、接頭辞付きの不正命令でのPC復元、割り込み、SYNC、CWAI、STOP-RUNを含める。PC更新順を意図的に壊して差を検出できることと、製品構成のコード残量を確認する。時間は診断処理を外し、固定入力と命令構成の違う入力で別々に比較する。以下は履歴。

## #3929 Linux実音声でのSSG比較を完了（履歴）

[録音と処理時間の比較](SSG_LINUX_CAPTURE_3929.md)では従来版A、周期再利用版Dともに供給切れ0回で左右の録音が一致した。速度調整の待ちを除く処理時間はAが平均15.160ms、Dが15.780ms。製品はAのまま。次は#3930でDを見送るか、録音なしの長時間比較で再評価するかを決める。以下は履歴。

## #3926 SSGの周期再利用を検証用コピーで比較（履歴）

#3925で選んだ[SSGの周期再利用](SSG_PERIOD_3926.md)を比較した。16標本以上に限定するDは従来版に比べて音声生成が平均1.71%、フレーム全体が平均0.76%短縮。全16回のPCMと状態が保存基準に一致した。製品は #3924 のまま。#3928で実音声の比較を先に行うか、Dを採用するか、見送るかを決める。以下は履歴。

## #3924 CCとFD05の併用版を製品に反映（履歴）

#3916で[比較版D](CC_FD05_COMPARISON_3922.md)を採用。Windowsで全58ファイルが成功（件数を出す試験は計845,740件）。Linuxでも関連4ファイル230件が成功し、両OSでCCとI/Oの照合に合格した。固定入力での短縮率は比較時の値で、実音声の供給切れは#3291と#3548で継続して扱う。

次は#3925で[SSGの周期計算の再利用](FORTH_STYLE_REVIEW_3921.md)を先に比較するか、実音声での比較を先に行うか、追加測定を保留するかを決める。以下は履歴。

## #3916 採用決定前の記録

[4条件の比較](CC_FD05_COMPARISON_3922.md)を#3922で完了。検証用コピーでは併用版が固定負荷でCPU区間15.97%、フレーム全体5.71%短縮。対象外I/Oでは中央値が通常版より2.09%長かった。全8回のPCM・状態一致と異常検出を確認。実デバイスの音切れへの効果は今回の測定では判断できない。製品には反映していない。以下は履歴。

## #3922の比較前の記録

#3921で[FORTH_STYLE第4節と実装の照合](FORTH_STYLE_REVIEW_3921.md)を完了。次の判断は#3916。検証用コピーで通常版・CCのみ・FD05のみ・両方の比較を推奨する。製品構成のコード残量はWindowsで24,410命令。

レモンの案1選択を受け、#3913の[CC候補の私有比較](CC_MASK_3913.md)と#3914の[forthz文書・プロファイル照合](SIGMA_OPTIMIZATION_3914.md)を完了。固定負荷でCPU区間5.99%、フレーム全体2.33%減。製品には反映していない。次はFD05優先判定を単独・CC併用で比較する案を提示。音切れへの効果は今回の測定では判定できない。以下は履歴。

## #3912の判断前の記録

レモンが#3907で案1を選択し、#3910・#3911を完了。[CPU時間と命令分布](CPU_COST_3910.md)を参照。同じ命令別回数でも実行時間が変動した。次は条件コード更新処理の削減を私有コピーで比較するか決める。製品への反映は別判断。音切れの原因は特定できていない。#3291・#3548は継続。追加perfや#3430の採取は開始しない。以下は履歴。

## #3907の判断前の記録

追加2回は採取・解析とも終了。再実行しない。#3900、#3901、#3906の[結果](LINUX_IRQ_PAIR_RESULT.md)を参照。左右録音は一致し、音切れは再現しなかった。過去の供給切れはNVIDIAの割り込みとの直接の重なりでは説明できない。#3291と#3548は継続する。次は#3907でCPU処理の内訳を私有コピーで計測するか判断する。以下は履歴。

## #3898の判断前の記録

#3853、#3896、#3897は完了。[保存録音13回と処理時間の比較](LINUX_SUPPLY_3853.md)を参照。960標本単位で計算した無音を挿入すると左右全標本が一致した。音切れは残り、#3291と#3548を継続する。#3851の記録から当時の実行と待ちを分離することはできない。次は#3898で追加計測の採否をレモンに確認する。#3430は別案。RDP調査は終了。以下は履歴。

## RDP切断状態を実測（2026-12-24、#3850/#3851）

レモンの「RDPを閉じて測ればいい」「とじた」を受け、ABBA接続切替案を取り下げ、SSHから切断状態の600frameを1回採取した。gap/under5/5、左右録音不一致。処理平均17.559msは予算16.637msを超え、切断だけでは解消しなかった。生成PCM・論理音源・両CPU/RAM・共通95入力は保存基準と一致。349入力の前後gate・固有181入力再hash・音量維持・資源回収が成功した。[結果と比較の限界](RDP_DISCONNECTED_RESULT.md)を参照。追加perf・CPU固定・OS/製品変更はしていない。過去接続中との単発比較であり、切断の因果効果やRDP無関係とは断定しない。以下の追加ABBA案・判断待ちは履歴。

## 別campaign照合と次の判断（2026-12-24、#3849）

保存済み`campaign-bXXVbi`にも適用し、旧2-BでSMT同時実行とCPU/GEN時間の強い関連が再現した。一方、旧3-Bは相手稼働が少なくても費用が増え、SMTだけで全てを説明できない。追加6000区間を別方式で全一致照合、全4run gate再検査成功。[別campaignの結果と対照案](LINUX_SMT_ACTIVITY.md)を参照。次はRDP接続あり／client切断／切断／再接続の追加4runを採用するかレモンの判断が必要。採取上限を自動延長せず、接続・他process・CPU配置は操作していない。

## SMT同時実行と費用増加の関連（2026-12-24、#3848）

既存2-B/3-Bの全CPU schedと記録内topologyを照合した。CPU/GENの遅いframeはSMT相手CPUの稼働と強く関連し、同じframe同士の差でもCPU相関0.97558 / GEN0.99474。相手側稼働の主成分はリモートデスクトップ描画threadだった。別の全CPU時系列走査で6000区間が整数で全一致。[結果と因果の制約](LINUX_SMT_ACTIVITY.md)を参照。追加採取・CPU固定・他process操作はしていない。次は保存済み別campaignで関連を照合する。

## 保存ログの費用変動を調査（2026-12-24、#3845）

再開指示に従いCPU/GENのframe位置とqueue推移を照合した。31frameの最大予算超過は7.387／22.505／24.178／71.510msで、3-Bは2-Bより大きくても供給切れなし。短い窓の超過だけでは発生条件としない。write間のqueue差から得た480/960境界の不足モデルは、今回2件と以前16件の録音位置ずれ増分に全一致したが、境界サイズは一意に決まらない。[方法・事実・モデルの区別](LINUX_FRAME_COST_VARIATION.md)を参照。次は既存schedのCPU配置と同物理core共有threadの活動を照合する。追加採取や製品変更は行っていない。

## 現在：IRQ併記4runの解析完了（2026-12-24）

#3826/#3827の`campaign-bMMrX6`を照合した。全4run正常終了、gap/under0／1／0／1、lost0。録音は1-A/3-Bが左右全標本一致、2-B/4-Aは不一致。全生成PCM・論理音源・両CPU/RAMは保存gateと一致し、各181入力の再hashも成功した。

IRQ付きの供給切れ1観測（2-B frame360）の15.998msは全て主TIDのon-CPUで、runnable/blocked待ちは0。取得対象IRQ handler区間は49.675µs（0.310508%）、別方式の集計とLinux/Windows解析が一致。残余は取得範囲外の割込み等も含み得るため純CPU時間にしない。直前31frameは予算を2-Bで16.435ms、IRQなし4-Aで58.868ms超過。BのGEN平均はAより3.305747%長く、観測負荷もゼロとは扱わない。[全結果と制約](LINUX_IRQ_SCHED_RESULTS_2026-12-24.md)を参照。

追加4runの取得と解析を完了し、これ以上の採取は始めない。#3548/#3291/Issue1は原因解消として完了せず、残るCPU/GEN費用変動を引き継ぐ。以下の「端末操作へ」「次は3827」は各時点の履歴。

## IRQ併記の追加4runを受領（2026-12-24）

#3826はレモンのsudo操作で`campaign-bMMrX6`を取得。4run全終了0、gap/under0／1／0／1、lost全0。Bのraw sample数1031673／1263942、報告LOST=0、monotonic時計属性成立。各runの349入力/16コード・保存gate比較・音量保持・終了資源回収が成功し、回収archive SHAも両側一致。[記録](LINUX_IRQ_SCHED_RESULTS_2026-12-24.md)を参照。次は#3827で展開コピーの全gateとIRQ区間を解析する。追加採取は開始しない。

## 現在：追加IRQ計測の準備完了、Linux端末操作へ（2026-12-24）

#3819で一度限りのsched/IRQ併記4run一式を用意した。#3826はLinux側のsudo対話認証が必要なため開始できず、レモンの端末操作後に進める。コマンドは[手順](LINUX_IRQ_SCHED_PLAN.md)を参照。現行版A off/B sched+recordable IRQ/B/A各600frame、最大4run、追加や再試行は自動化しない。既定の4run完了分とは別の採取になる。

保存gate349入力と一式16コードを固定。Bash構文、非root拒否、イベント選択6条件、IRQ解析9条件、既存解析9条件、copy改変拒否を検査した。実IRQイベントの可読性は認証後に採取前guardで判定する。irq_workはkernelのsampling禁止に従い除外し、NMI/firmware等を含めた純CPU時計にはしない。取得後は#3827でPCM/state/録音/時計/LOST/負荷対照とIRQ/CPU配置を照合する。Sigma/計測processは残っていない。

## 保存runtimeの利用範囲を確認（2026-12-24 18:23 JST）

#3817で既存B2/B3の13078／13913 runtimeイベントを解析し、26 schedstat snapshotが累積値と整数で全一致。8供給窓の対応も検査したが、約1msの発行bucketと境界の制約があり、差をIRQ時間にしない。現在の同release kernelはCONFIG_IRQ_TIME_ACCOUNTING無効。IRQを除く厳密なCPU時計としては採用せず、旧on-CPU解析の制約を保持する。[根拠と再現](LINUX_SCHED_RUNTIME_AUDIT.md)を参照。新perf/新API/OS変更はない。割込み寄与の次段にはsched/IRQ/softirq/x86 local timer併記の別計測が必要で、既定の最大4runへ自動追加しない。

## 包絡率最適化の長時間対照を完了（2026-12-24 18:21 JST）

#3813の録音なし18000frame ABBAでGEN平均6.249992%／対象process群CPU3.950419%減、全区間wall0.590024%減。事前採否基準を満たしたため#3811の製品反映を保持する。gap/under22／3／3／19、lost0。全run終了0・固定入力/音量保持・末尾論理音源/両CPU/RAM一致・資源残留なし。Linux/Windowsの72000行再集計一致。[長時間対照](ZERO_RATE_LINUX_LONG.md)を参照。反映後にも供給切れが残るため#3548/#3291/Issue1は継続。

並行して#3817で保存済みperfのsched_stat_runtimeを調査中。主TIDの13078／13913イベントの累積は、26個全てのschedstat snapshotと完全一致した。約1msの遅延反映と区間境界の制約を保ち、on-CPUとの差をそのままIRQ時間としない。追加perfや新APIは使用していない。予定18:35 JST。

## 包絡率反映後の短い録音対照（2026-12-24 17:59 JST）

#3812の600frame通常／反映後／反映後／通常はgap/under 3／5／6／2、lost全0。生成PCMと論理音源・両CPU/RAMは一致したが、左右録音は全4回不一致。CPU区間も反映後が長く、実デバイス改善は得られていない。[観測と制約](ZERO_RATE_LINUX_CAPTURE.md)へ記録。次は録音なし18000frame ABBAでGEN/全process CPUを比較する。追加perf・OS/音量/queue/PACE変更は行わない。

## 包絡率getterを製品へ接続（2026-12-24 17:57 JST）

#3811で#3808改訂案を製品AR/DR/SRへ反映した。周波数範囲検査と公開例外を維持し、公開EFFECTIVE-RATE/releaseは変更していない。常設oracle試験を加え、3OS各58試験・845731検査が全成功。source/test 135ファイルが3OS/現在製品で一致し、固定入力も前後不変。製品から再生成した600frameのPCM・音源状態・両CPU/RAMは保存基準と一致。[実装と検証](ZERO_RATE_INTEGRATION.md)を参照。これは供給切れ解決ではなく費用削減の反映。次はLinux実デバイスで反映前／後の600frame対照を行う。追加perfやOS/音量/queue変更は行わない。

## 包絡率getter候補の私有比較を完了（2026-12-24 17:51 JST）

#3808で周波数検査・公開例外を保つ改訂案を比較した。417864 getter条件、774完全状態、202境界条件が通常版と一致。率0のfixed seedはcall wall 5.749678%／子process CPU 4.584331%減、率1条件は0.509697%／0.319051%減。率1の小差を一般化しない。全状態・PCM一致、入力不変・終了0・残留なし。[方法と証拠](ZERO_RATE_BENCH.md)を参照。製品へ接続する候補に採用し、続けて常設試験と製品接続を検証する。供給切れ解決とは扱わない。

## GEN内訳の私有計測を完了（2026-12-24 17:27 JST）

#3806でレモンの明示指示に基づきcommit/pushし、HEAD/remote main `c702ce0`一致を記録した。その後#3807で固定状態の54runを採取し、保存済みの開始状態・終了状態・PCMと全一致。計時込みwall値ではFM-CHIP-STEPがGENの約51%、内側の包絡更新が約24%、位相更新が約2%だった。親子の割合は加算せず、計時負荷とrun変動を含む資料として[GEN費用内訳](SYNTH_COST_BREAKDOWN.md)へ記録した。

次の私有候補は包絡率0での不要計算の省略。率0でも不正packed周波数で例外−8902になる実動作を確認したため、周波数検査と公開例外を維持して比較する。製品の包絡処理はまだ変更していない。新しいperf採取やOS/音量/queue変更は行っていない。

## 現在：renderer接続と供給ログ分析を完了（2026-12-24 17:08 JST）

レモンの継続指示で#3434のSSG読み取り・phase検査削減を製品の閉区間へ接続した。3OS各57試験が成功。Linuxの18000frame対照でGEN平均3.359132%、子process CPU2.425729%減、全体時間短縮はなし。供給切れは通常／製品／製品／通常で23／21／12／7回、別600frame録音は12／4／7／11回で、全runに録音不一致が残る。生成PCM・論理音源・両CPU/RAMは一致した。[実装と検証](RENDER_GUARD_INTEGRATION.md)を参照。

#3803で保存ログ34観測を解析し、直前最大31frameのPACE合計33〜55µsに対し、それ以外の区間が予算を20.607〜105.389ms超えることを確認した。再基準化frameは変数の変更履歴がないため特定できず、PACE変更や新しいperf採取は行っていない。[分析と制約](LINUX_SUPPLY_BUDGET_2026-12-24.md)を参照。#3548/#3291とIssue #1は継続し、次はCPU/GEN区間内の費用増大を調べる。

17:08の明示指示により#3806で検証済み変更のcommit/pushとremote照合を行い、結果はtqueへ記録する。テストGUIや録音processは残っていない。Linux/macOSの実操作は既に終了しており、以下の「試験中」「表示結果待ち」は各時点の履歴として読む。

## スレッドCPU時計API案を不採用（2026-12-24 14:35 JST）

レモンの「採用しない」により、APIを前提とする計測と#3591の対応版待ち・受入れを中止。#3548の音切れ調査は継続するが、API回答/導入待ちを再開条件とせず、既存CPUTIMEの別案へも自動変更しない。[要望の経緯と現在の決定](SIGMA_THREAD_CPU_CLOCK_REQUEST.md)を更新した。旧記録の案A承認は当時「1」を投稿承認と解釈した記録であり、今回レモンから投稿を知らないとの説明を受けた事実も残す。以下のAPI待ちという記載は過去の履歴。

## テープ高速読込の実操作まで完了（2026-12-24 14:01 JST）

#3006の高速OFF/ON、読込後PRINT 1+2とBEEP、reset後のテープ/高速設定保持と再読込に、レモンから問題なしを受領。F12/exit0、295固定hash一致、volume63/mute false保持、Sigma/Tcl/Tk残存なし。高速中audio0から停止後の音声handle復帰も実処理observerで照合した。#3006と親#3002/#2994を完了とする。[結果](TAPE_UI_VALIDATION_2026-12-24.md)を参照。試験セッションは稼働していない。以下は経過の履歴。

## テープ設定・パス表示の確認完了（2026-12-24 13:43 JST）

#2999のテープ実操作はレモンの「動作は問題無し」とログで照合。発見されたテープ欄の右寄せ不足を承認後に修正し、子#3773の3OS各64件と実画面#3774も成功。最終run`macos-tape-path-3774-20261224`はF12/exit0、固定293hash一致、volume63/mute false保持、Sigma/Tcl/Tk残存なし。#3774/#2999の完了を記録した。[結果](TAPE_UI_VALIDATION_2026-12-24.md)を参照。次のテープ関連作業は#3006の高速読込切替と読込後の操作・音の実操作確認。試験セッションは稼働していない。以下は経過の履歴。

## macOS検証終了（2026-12-24 13:01 JST）

レモンの「終了させて」により、#3744を現行条件では再現なしとして調査終了。赤いcloseボタンでexit0、212固定hash一致、音量保持、Sigma/Tcl/Tk残存なしを確認した。旧原因は操作記録から確定できず、追加対照は取りやめる。[窓closeの結果](MACOS_WINDOW_CLOSE_2026-12-24.md)に記録。#3289と#3737も完了し、親#2966のmacOS検証を完了とする。稼働中の試験セッションはなく、媒体と過去ログは保持。以下は経過の履歴。

## 現在：保存・キー受入れ完了、窓closeの切り分け（2026-12-24 12:54 JST）

#3748/#3749/#3289と#3746/#3737を完了。保存実操作と別processのheadless自動入力でLOAD/RUN80235、終了・固定入力・音量・資源を照合した。結果は[保存試験結果](MACOS_SAVE_VALIDATION_2026-12-24.md)。Macキー関連実装・試験・文書を02a132dとしてpushしremote一致を確認。途中の残存は追加起動した別GUIとの対応違いであり、今回F12不具合を再現したとは扱わない。不要GUIも対象同定後に停止し、旧記録は保持した。

次は#3744の窓close。新専用`macos-window-close-3744-20261224`（guardian21213）をreadonly起動し、原本/保存元/コピー/runtime等212ファイル固定、volume63/mute falseでhelp/Tcl gate成功。レモンが新しい本体窓の赤い閉じるボタンで閉じた後、guardian/固定hash/音量/資源を照合する。終了予定13:10。以下の保存試験中・結果待ちの記載は経過の履歴。

## 保存試験の再開（2026-12-24 12:24 JST）

レモンの再開指示に従い、新専用`macos-save-3289-20261224`を起動した。guardian20550/Sigma20551、wish20552/native20556の稼働を確認。旧rootと記録は保持。前回と同じsource archiveが現在の対応ファイルとbyte一致し、導入済みSigmaのSHA256も前回と一致した。help/Tcl事前検査成功、固定211ファイル、Aのみmutableでreadonly起動。A/B初期hash一致、入力ソースABC、volume63/mute false。画面取得は`could not create image from display`で失敗したため、Readyや画面表示は未確認。次はレモンの画面操作で#3748のreadonly SAVE拒否を確認する。旧runの`-265`はSigmaのTcl関連説明にも現れるが、今回の発生条件・原因は未特定。

## 再開時の確認（2026-12-24）

レモンの接続許可を受け、Mac保存試験`macos-save-3289-20261223`を読取確認した。guardian8214/Sigma8215は既に終了し、`results.json`の更新は12月23日22:26:30、exit_code=1。`session.log`には`FM7 error: -265`と`observe-settings.fs:45: ERROR #-2`、console dumpにはドライブ数の質問が残る。原因・終了操作は未特定で、保存保護の表示確認や正常終了の根拠にはしない。pickerログと最終PNGはない。

終了時のguardian記録は固定211ファイル差異0、音量63/mute false保持、所有group/Sigma残存なし。12月24日の再照合でも固定211ファイル差異0、A/Bとも初期SHA256 `fc09980daa3045224db1c485b53fe79792755434061bc8f6d8d59f0b1b0133f6`、音量63/mute falseを確認した。本体の再起動・リセット・媒体更新は行っていない。#3748は未完了のまま、レモンへ前回の画面表示と終了前の操作を確認する。以下の「稼働中」は引き継ぎ作成時点の記録であり、現在の状態ではない。

## 最新の再開点：保存保護の表示結果待ち

レモンの引き継ぎ作成指示で作業を停止した。**[2026-12-23 21:53の専用引き継ぎ](HANDOFF_2026-12-23_MAC_KEYMAP_SAVE.md)を最初に読む。** 現在は`macos-save-3289-20261223`（guardian8214/Sigma8215）が稼働中。新Aのreadonly SAVE結果を受けるところで、A/Bは初期hash、固定211ファイル差異0、MacABC/volume63を確認した。現在の窓を終了・再起動せず、レモンの表示結果から#3748を再開する。Git HEAD/remoteは1906cff、今回差分はワークツリー保持。コミット・プッシュの指示は受けていない。以下は経過の履歴。

## 現行：Mac設定完了・保存再読込へ（#3288/#3289）

新Mac profileのrun2は、レモンの媒体・キー一式の実操作報告とraw入力/SDsnapshot/最終PNG、exit0/211固定hash一致/volume63保持/残存なしを照合した。OptionF1設定から取消・交換・排出・CPU復帰が成功し#3288を完了。無修飾PF1～10と4Option操作の受信、カナ反転、reset、BreakIn10/Ready、F12正常終了を確認して#3741を完了した。[macOS実操作記録](MACOS_MANUAL_VALIDATION.md)を参照。OptionF11の観測押下間隔は約91msなので、2秒保持は#3746で保存試験と合わせて追加する。#3737はその子を残して継続。

#3289を準備3747/実操作3748/再起動3749へ分割し、新専用`macos-save-3289-20261223`（guardian8214）をMac profile・disk0 Aでreadonly起動した。Aだけmutable、原本/B/runtime/src/ROM等211ファイル固定、media-beforeでA/B初期hashを保持し、実reset前後もsnapshotする。事前help/Tcl gate成功、TIS=ABC、volume63。次はレモンが10 PRINT12345+67890、SAVE"MAC3289"の保護表示を確認する。予定21:10。旧copyのclose残留/強制停止は#3744で別途継続。コミット・プッシュは明示依頼後。

## 現行：Mac確定キーを実装し3OS回帰成功（#3737）

レモン確定のF1～F10=PF1～PF10、OptionF1=設定/F2=カナ/F3=BREAK/F11=reset、F12=終了を`--keymap mac`で選択する実装を追加した。省略時`standard`でWindows/Linuxの現在の割当を保持する。Macでは旧Shift代替と右Option単独カナを整理し、予約Fキーの消費・複数同時抑止・押下同期・CommandのFM漏れ抑止を接続した。README/KEYBOARD/helpへ反映した。

実装3738/回帰3739/文書3740/読取レビュー3742は完了。レビュー指摘2件（Macへの標準BS抑止流用、Command時のFMリピート設定漏れ）を修正し、3OS host146/Mac144/player-keymap8/keyboard13/keypad428/keypad-joystick131/UI34/layout1/ZIP16の各921件、実help、CLI6ケースが全成功・skipなし。runtime hashは前後一致。証拠は各OS共有先`FM7emu/mac-keymap-3737-20261223-final/`とWindows`build/mac-keymap-3737-20261223/`。

次は3741の実機受入れ。稼働中の`macos-settings-3288-20261223`は旧profileなのでレモンのclose後にguardian結果を回収し、用意済みの`macos-keymap-3737-20261223-upload/prepare.py`で新専用copyを起動する。起動引数へ`--keymap mac`を明示し、snapshotのkeymap/kanaとraw入力を記録する。OptionF1で開けたことを確認して#3288を再開する。予定20:00。コミット・プッシュは明示依頼後。

レモンのclose報告後も旧main7067/native7072/wish7068が残り、SIGTERMでも停止しなかった。識別・cwd・媒体hashを照合後にこの所有process群のみ強制停止し、guardianはexit-9、211固定hash一致、volume63保持、残存なしを記録した。通常終了には数えず#3744で窓close条件を後続調査する。最初の新copyは二重起動guardで起動前に停止したためその準備rootを保持し、`prepare-run2.py`で`macos-keymap-3737-20261223-run2`（guardian7978）を新規起動した。Mac profile、Tcl gate成功、TIS=ABC、volume63。次はレモンのOptionF1設定表示。予定20:35。

## 現行：Mac特殊キーの全体見直し案を提示（#3736）

レモンからMac版の特殊キーを全て見直すべきとの指摘を受け、[全体レビュー案](MACOS_SPECIAL_KEYS_REVIEW.md)を作成した。CtrlF1で設定を開けた実績は今回にはなく、#3288は入口で停止中。ShiftEnterの個別追加は承認されておらず実装しない。

sourceではShiftOptionBSのカナ/BREAK二重成立、CtrlShiftOption0/1のカナ/リピート設定二重成立、Command未消費を確認。Mac専用profileでCommand系を主操作へまとめ、PF/編集/画面内操作/テンキー/Fn/IMEまで一式で実機検査する案を推奨する。Command候補は文書の表に示し、OS設定の一覧だけでは競合なしと断定しない。Mac主操作方式、旧Shift互換を残すか、テンキーなしで必要な機能はレモンと決めてから実装する。今回はレビュー文書と記録のみで、キーsourceは変更していない。稼働中の専用copyは`macos-settings-3288-20261223`のまま。

その後レモンから、単独F1～F4/F12、Command併用はF5を避け、Option併用は全Fキーが使えると実機条件を受領した。Command系統一案を修正し、単独F1=設定/F2=BREAK/F3=reset/F4=kana/F12=終了、OptionF1～F10=PFという候補を全体レビュー文書の先頭へ追加した。具体的割当は承認前で実装しない。Mac専用化と消費/同期/全体検査の方針は維持する。

## 現行：macOS設定画面の実操作を開始（#3288）

#3287はレモンの最終「問題無し」とraw scan、最終PNG/console、exit0・207固定hash一致・volume63保持・所有group/Sigma残存なしを照合して完了した。[macOS実操作記録](MACOS_MANUAL_VALIDATION.md)を参照。

#3288を準備3727/実操作3728/停止復帰・終了照合3729へ分割し、専用`macos-settings-3288-20261223`を起動した。原D77から作った操作確認A/Bのみ使用、書込許可OFF。原本/runtime/src/ROM/媒体等211ファイルを固定し、volume63/mute false基準、guardian7066が終了コードを保持する。実picker戻りと元Forth処理に委譲するsnapshotでdialog前後frame/cycles、媒体状態を記録する。事前help/Tcl検査成功。次はCtrlF1→A挿入→B選択取消でA保持をレモンが確認する。予定19:05。コミット・プッシュは明示依頼後。

## 現行：Shift＋BackspaceをBREAKへ追加（#3721）

MacのF11はOS機能が反応し、Fn＋F11でも使えないとレモンから報告された。read-only設定確認では通常Fキー設定fnState1、F11/hardware103のOSショートカット有効を観測した（OS機能名を設定IDだけから断定しない）。OS設定は変更せず、レモン提案・承認のShift＋BackspaceをBREAKへ追加した。左右Shift可、CtrlなしでBREAK押下/解放を渡し、Backspace文字を送らない。F11は維持し、通常BSの削除、CtrlBS/CtrlShiftBSのINSも保持する。

実装3722、入力回帰3723、文書help3724は完了。3OS host-keys146、keyboard13、keypad428、keypad-joystick131の各718件と実helpが成功、skipなし。Linux/Mac runtime hashは前後一致。証拠は私有共有先`FM7emu/mac-break-3721-20261223/`、Windows`build/mac-break-3721-20261223/`。

次は3725の製品実操作。現在のMac english copyをレモンが閉じ、guardian結果を回収後、共有先へ用意した`mac-break-prepare.py`で新専用copyを起動する。`10 GOTO 10`→`RUN`→Shift＋BackspaceでBREAK/Readyを確認する。カナ切替とMac側ABC入力条件は維持する。終了予定18:20。コミット・プッシュは明示依頼後。

旧english copyはレモンの終了報告後、exit0/固定207hash一致/所有groupとSigma残存なしを回収した。音量76→63の変化を観測したため保持成功とは扱わず、現在の63%を次runの基準にした。TIS=ABCを確認し、新専用`macos-break-3721-20261223`（guardian6880）を起動済み。事前help/Tcl検査成功。次はレモンのShift＋Backspaceによる中断確認。予定18:25。

修正版で10 GOTO 10/RUN後にレモンから「とまった」を受領し、Shift＋BackspaceによるBREAKを確認した。#3725/#3721は実装・実操作確認の範囲で完了。最終sessionのrawキー、console/PNG、終了コード・固定hash・音量・残存照合は親#3655で続ける。次は#3654のfocus復帰後PRINT3+4=7と、残るGRAPH/reset操作・#3703 PLAY構文エラーの照合。

focus復帰後PRINT3+4=7とPLAYの構文エラーなし/音階聴取にレモンから「問題無し」を受領し、#3703を閉じた。旧SyntaxErrorの単独原因は断定せず、ABC条件での成功と区別する。[macOS実操作記録](MACOS_MANUAL_VALIDATION.md)を追加した。残るGRAPH/reset操作後に現copyを終了し、#3655で記録を照合して#3287を閉じる。

## 現行：Shift＋左Optionでカナ切替を実装（#3667）

レモン提案のShift＋左Optionを事前probeで実操作し、raw左Shift225/左Option226を複数回受信した。レモンからIME窓は「開かない」を受領。probeはexit0、固定207hash・音量76%保持、所有groupとSigma残存なし。このgate後、Shift（左右どちらでも可）＋左Altを右Altと同じカナtoggleへ接続した。同時押し中は文字/PFを送らず、両キーを離してから入力する。左Alt単独GRAPHは維持し、あいう/Caps/Commandは割り当てない。

実装3709/回帰3710/文書3711完了。3OSのhost-keys125、keyboard13、keypad428、keypad-joystick131の各697件と実helpが全成功、skipなし。keypadの旧ShiftGRAPH期待は新しいchord中文字抑止へ更新した。Linux/Mac runtime hashは前後一致。私有証拠は`FM7emu/mac-shiftoption-3667-20261223/`とWindows`build/mac-shift-option-3704-20261223/`。

次は3712の製品実操作。専用`macos-shiftoption-3667-20261223`を起動済み、guardian6424、help/Tcl事前検査成功、固定207ファイルと音量76%を記録した。レモンがShift＋左Optionを押して離してAで「チ」、再操作後Aで「a」を確認する。observerは実HOST-MODES-POLLへ委譲しraw scanとHOST-KANA変化を記録する。終了予定17:40。コミット・プッシュは明示依頼後。

製品の文字入力を含む操作ではレモンからIME窓が開くと報告された。liveのTIS読取queryでMac入力ソースが`com.apple.inputmethod.Kotoeri.RomajiTyping.Japanese`/Hiraganaと確認した。Sigma v0.15.7 nativeは物理scanを送る一方、keyDownでAppKitのinterpretKeyEventsも呼ぶ。次はレモンがMacを英数入力にして同じchord→Aを試す対照。modifier-only probeでIME窓が出なかった結果だけでは、文字入力時の共存成功を意味しなかった。キーをさらに替えたりOS設定を自動変更したりせず、対照結果で条件を確定する。

その後Mac英数入力での対照にレモンから「問題無し」を受領し、TISでも`com.apple.keylayout.ABC`/ABCを確認した。#3712/#3667の実装確認を完了する。Mac側は英数（ABC）、FM-7カナはShift＋左Optionで切り替える条件をREADME/KEYBOARDへ明記。稼働中copyは`macos-shiftoption-3667-20261223-english`（Sigma6518/guardian6517）。最初の製品copyはexit0/固定207hash一致/音量76保持/所有groupとSigma残存なしを回収済み。現在のcopy終了時の照合は親の#3655で続ける。#3654のGRAPH/BREAK/reset/focus確認と#3703のPLAY構文エラー照合を残す。

## 現行：Mac「あいう」案はIME競合で取り下げ（#3667）

修正版の実操作でレモンから「IMEの窓が開くので、よくない」を受領し、このキー案を不採用にした。3OSの模擬入力成功は実MacのIME共存を保証していなかった。今回のカナ対応6ファイルだけを元へ戻し、Windowsの従来入力試験685件が成功した。ドライブ表示の修正は保持している。開いている私有copyには試験実装が残るため、F12終了後にguardian記録を回収する。次は代替操作の再選定。Caps不可、右Optionなし、「あいう」はIME競合という制約を守り、代替キー又は設定画面案をレモンと決めてから実装する。以下は取り下げ前の履歴。

レモンのキーボードはOptionが左のみで、CapsLockも使えない。設定画面の切替案Aを選んだ後、code編集前にB（代替キー）へ変更し、「あいう」案を承認した。Sigma v0.15.7のDarwin対応表でhardware104→SC-LANG1(144)を確認し、HOST-MODES-POLLの切替条件をSC-RALT OR SC-LANG1へ変更した。両キーは一つの押下状態として立上りでtoggleし、長押し・重ね押しでは二重に切り替えない。右Optionは維持し、Command/CapsLockの割当は追加しない。

実装3672、回帰3673、文書help3674は完了。3OSのhost-keys115件（追加20条件）、keyboard13、keypad446、keypad-joystick131の各705件が成功し、skipなし。実helpにも`Mac kana key (あいう)`を確認し、Linux/Macのruntime hashは前後一致した。証拠は私有共有先`FM7emu/mac-kana-3667-20261223/`とWindowsの同名build folder。

次は3675の実操作。現在開いている`macos-ui-3287-20261223-1400`は変更前なので、レモンのF12終了後にguardianの結果を回収する。新copyを作る`mac-kana-3667-prepare.py`、source archiveと`kana-observe.fs`は指定共有先へ配置済みで、まだ新本体は起動していない。新observerは実HOST-MODES-POLLへ委譲し、raw scanに加えHOST-KANAの変化を有限記録する。「あいう」→Aでチ、再押下→Aでaを実操作確認して3287の残るGRAPH/BREAK/reset/focus確認へ続く。コミット・プッシュは明示依頼後。

## 現行：macOS実操作を開始（#3287）

レモンの「すすめて」でmacOSへ続行。導入済みSigma 0.15.7（SHA256 `6250a875cb37814367c04a2bc97153b2360d9624860b8df65e788ff47c08a790`）と既存ROMを使い、専用`macos-ui-3287-20261223-1400`を起動した。help/Tcl事前検査成功、Sigma PID5365、親guardian5364。runtime/include・原ROMとcopy等207ファイルを固定し、音量25%・mute falseを変更せず保持する。`/dev/console`所有者rootだけではGUI状態を判断せず、scutilのfuk OnConsole/LoginDoneとlaunchctl gui/501を照合した。

準備3653完了、次は実操作3654（BASIC計算、実キー、BEEP/PLAY聴取、focus復帰）、その後3655でF12終了コード・hash・音量・process回収・最終画面を照合する。30分超の見込みで子分割し、終了予定14:30。手操作はレモンが担当し、observerは実APIへ委譲して変化を記録する。続く設定3288・保存3289は順番に進める。

## 現行：Linux設定・保存・再読込の実操作完了（#3285/#3286）

#3285はレモンの実操作報告とログ・最終PNGの`PRINT 5+6`→11/Ready、3回のexit0・固定211ファイル保持・音量保持・資源回収を照合して完了した。[実操作記録](LINUX_MANUAL_VALIDATION.md)を参照。

#3286は準備3638、保存と許可解除3639、再起動後読込3640へ分割。専用コピー`linux-save-3286-20261223-1320`を原ディスクから新規作成し、drive0の`操作確認A.d77`だけを書込対象にしてreadonly起動した。原本/B/runtime/src等211ファイルを固定し、A/Bの初期hashは`media-before.json`へ保存。実処理に委譲するprivate observerでdialog/write/reset前後を記録し、親guardianが終了コードを保持する。次はレモンの保護表示・書込許可・SAVE/NEW/LOAD/RUN操作。保存する自作プログラム名は`LNX3286`。起動前help/Tcl検査成功。コミット・プッシュは明示依頼後。

上記操作は完了。レモンの報告と実ログで、許可前の保護表示・媒体不変、許可後の保存再読込、リセット/再挿入による許可解除、別processのreadonly読込80235を確認した。保存段階はexit0/固定211ファイル保持、再起動段階`linux-save-3286-20261223-reopen`はexit0/保存Aを含む304ファイル保持、両段階で音量保持・資源残存なし。詳細と小文字名によるFile Not Foundから大文字名で成功した経過は[実操作記録](LINUX_MANUAL_VALIDATION.md)へ記録した。#3286/#2965を完了する。次のmacOS実操作#3287〜#3289にはレモンの操作可能な時期の確認が必要。Linux供給切れ#3548は継続する。

## 現行：媒体更新時のウィンドウ位置保持（#3626）

レモンの「修正して」により、`fit_minimum`から更新時の`place_visible`呼出しを除去した。画面を開くときの配置と、画面高さに合わせるサイズ調整は保持する。媒体変更前後の実座標と、挿入・交換・書込状態更新・排出時に位置指定を送らない条件を回帰へ追加し、layout内部検査は20条件となった。短い座標probeでは実移動そのものは再現せず、更新時の位置指定の回帰条件は修正前に失敗、修正後に成功した。

Windows/Linux/macOSの`disk-ui`34件（内部表示39）、`disk-layout`1件（内部20）、`disk-zip-ui`16件は全成功・skipなし。Linux/macOSのruntime hashは前後一致。私有証拠は`FM7emu/window-position-3626-20261223/`、Windowsは`build/window-position-3626-20261223/`。

修正前のLinuxコピー`linux-settings-3623-20261223-1220`はF12終了コード0、固定211ファイルhash・sink/音量/mute前後一致、Sigma/pacat/sink input残存なし。ログでは同一drive0のB→A交換と両drive排出も確認した。修正版`linux-settings-3626-20261223-1314`を新規起動し、事前help/Tcl検査成功と本体窓を確認した。次はレモンがCtrlF1で開き、任意位置へ移動してからA挿入・B交換・排出で位置が保持されるか確認する。コミット・プッシュは明示依頼後。

修正版の実操作についてレモンから「問題無し」を受領し、#3626の位置保持を確認した。今回の実ログはdrive0へのA挿入、drive1へのB挿入、両driveの排出とcloseを記録し、設定中frame1063/cycles35370262は不変だった。今回のログを同一driveの交換記録とは扱わず、交換は直前コピーの記録と区別する。残る#3610/#3611は、設定を閉じた後のBASIC計算とF12終了後の入力hash・終了コード・資源回収を照合する。

## 現行：ドライブパスの右寄せ・末尾表示（#3620）

レモンの「修正して」により、ドライブ0/1のパス欄を右寄せに変更した。パス変更時と設定画面を開いた時は末尾を表示し、同じパスの状態更新では手動の横スクロール位置を保持する。パス値や媒体操作は変えない。遅延処理は破棄済み欄と古いパスを除外する。

Windows/Linux/macOSの導入済みSigma 0.15.7で、`disk-ui.fs`（34件、内部表示検査39件）、`disk-layout.fs`（1件、内部13条件）、`disk-zip-ui.fs`（16件）がすべて成功し、skipなし。日本語・角括弧・引用符を含む長いパスの末尾表示、値保持、手動スクロール保持、交換・空欄・破棄後idleを検査した。Linux/macOSの実行体hashは前後一致。証拠は各OSの指定私有共有先`FM7emu/path-tail-3620-20261223/`とWindowsの`build/path-tail-3620-20261223/`に保存した。

Linux実操作#3610は、A挿入後の取消と保持をレモンが確認し、パス欄の読みにくさを指摘した。旧UIの専用コピー`linux-settings-3285-20261223-1155`はF12で終了コード0、固定211ファイルhash全一致、sink/音量/mute一致、Sigma/pacat/sink input残存なしを確認した。

修正版の専用コピー`linux-settings-3623-20261223-1220`を起動し、レモンから実表示について「確認した」を受領した。実ログではドライブ0にB、ドライブ1にAを挿入し、取消は空戻りで媒体を保持した。設定中のframe11918/cycles396559532は閉じるまで一致し、再表示時はframe12647/cycles420816278へ進んでいた。#3620/#3623の表示修正は完了し、#3610の同一ドライブ内の交換・排出・BASIC入力再開へ続く。今回の追加AGENTS指示に従い、コミット・プッシュは明示の依頼を受けてから行う。

## 現行：Linux実キー・表示・聴取を確認（#3284）

レモンの実操作で、BASIC計算、GRAPH/カナ、BEEP/PLAYの聴取、BREAK、reset、focus復帰、F12終了を確認した。[実操作と記録照合](LINUX_MANUAL_VALIDATION.md)へ受領結果を記録。イベント353件/超過0、固定205ファイルhash・sink/音量/mute前後一致、最終PNGとconsoleの7/Ready、Sigma/pacat/sink input残存0を照合した。起動親を保持しなかった今回のOS数値終了コードは回収できず、ログと資源回収の確認範囲を明記した。次の起動は親を保持して終了コードを保存する。

次は#3285のLinux設定画面（選択・取消・媒体交換・CPU再開）、その後#3286の試験用コピーでの保存・再読込。物理キー確認を自動試験の成功で代用せず、#3548の長時間供給切れを解決扱いにしない。以下のLinux実操作がこれからという記述は履歴として読む。

## 現行：Sigmaへスレッド別CPU時計を要望（#3590）

レモンの「1」を#3584の案A・投稿承認として受領し、[Sigma Issue #13](https://github.com/fukuyori/ForthSigma/issues/13)へ承認済みの本文を投稿した。再取得した本文と保存本文の完全一致を確認。要望と決定は[記録](SIGMA_THREAD_CPU_CLOCK_REQUEST.md)、投稿・再取得の私有証拠は`build/thread-cpu-clock-issue-20261223/`へ保存した。

次は#3591。Sigma側で語名・stack・単位・精度・対象thread・error・対応OSの契約が決まり、レモンが対応版を導入してから受入れを行う。小probeの成功後にPCM/state gateと600frame最大4runへ戻る。APIを推測で実装せず、Sigma本体build/installは代行しない。プロセス全体のCPUTIMEで目的を変更する案Bは採らない。#3548とFM7emu Issue #1は継続する。

以下の#3584判断待ち・投稿前という記述は承認前の履歴として読む。

## 現行：LinuxのCPU時計ゲートで本計測を停止（#3577/#3578）

レモンの「すすめて」により#3576の案Aを承認記録し、Linuxの導入済み0.15.7（10f27b3...）でCPU時計の事前検査を実行した。proc方式は約1ms更新、正式CPUTIMEはprocess全体のuser/system時間だった。実際の窓・音声を使う20frame検査ではSigma自身のtask数1/2/3とCLONE_THREAD2件を確認した。CPUTIMEに補助threadのCPUが混ざるため、主threadの待ちを分ける条件を満たさず、600frame×4runは開始していない。入力hash不変、検査後のSigma/pacat/sink input残存なし。[実測したゲートと制限](LINUX_FORTH_UNDERRUN.md)を参照。

次は#3584。呼出しthreadだけのCPU時計APIをSigmaへ要望する案Aを推奨し、[投稿前の要望本文案](SIGMA_THREAD_CPU_CLOCK_REQUEST.md)を用意した。案Bは既存CPUTIMEによるprocess全体の傾向調査へ変更し、主threadの待ち原因を結論しない方法。レモンに選択・投稿指示を確認する。Sigma本体build/installは代行しない。#3548とIssue #1は継続する。

## 現行：Linux供給切れの既存ログを対応付け（#3548）

#3571で長時間4run・72,000行を照合した。長時間のgap5/18は最終集計のみで、発生frameは保存されていない。一方、#3572では600frame収録の失敗3run・全14eventをframe時間へ対応付け、4800標本の無音補充後の録音ずれを左右で照合した。WRITE自体は13〜14µs、供給間隔とCPU/GEN＋前frameSHOW/PACEの差は5〜11µs。各区間の壁時間を実行CPU時間と待機に分ける記録がないため、単独原因はまだ決められない。[調査結果と次の判断](LINUX_FORTH_UNDERRUN.md)を参照。

次は#3576で、導入済みLinux版の私有コピーによる計測準備と短い対照（計約40分）を今行う案A、後日にする案Bをレモンに確認する。Aを推奨するが、Linuxの利用時期と範囲は回答を受けてから確定する。既存ログの解析だけを実施し、新しいLinux接続・計測・録音は始めていない。#3548とIssue #1は継続する。

## 現行：本体LICENSEを追加・同梱し動作確認（#3564）

レモンの「OK」により、本体MIT、`Copyright (c) 2026 fukuyori`の独立した[LICENSE](../LICENSE)を追加した。配布rootへ全文をコピーし、release/installerの明示リストとInnoを12ファイル＋manifestへ更新した。実装は`fe8d6bc`、案内・出所通知・版管理表は`7b8c2b5`でcommit/pushし、各remote一致を確認した。

#3568では新規専用出力`build/license-distribution-20261223/`へ、script動作確認用`0.0.0`のunsigned SAVESYSとInno installerを作成した。LICENSEの全文hash一致、12ファイルのhash、manifestとInnoの対象一致、exe/setup版、保存実行体の実helpが成功。Innoログにもroot LICENSEの圧縮を確認した。root LICENSE欠落、manifestからLICENSE除外、配布LICENSE改変の3負例は出力作成前に拒否した。入力と既存成果物・導入済みSigmaの前後hashは全一致し、Sigma残存processは0。詳細は同folderの`results.json`、`release-build.log`、`installer-build.log`に保持する。

この検査で正式配布物・タグ・公開リリースは作成していない。実証明書での署名・導入・削除は、利用者が製品版・証明書・試験環境を決めて配布作成を指示した時に行う。以下のLICENSE欠如と判断待ちは承認・実装前の履歴である。#3568と#3564/#2959の完了記録には、検証文書のcommitとremote一致も追記する。

## 現行：文書監査と配布通知の判断（#2959）

操作説明・OS別結果・機能別制約・配布手順・ライセンスの出所・版管理表を照合した。#3560は`60ca464`、#3561は`86d8b76`でcommit/pushし、それぞれGitHub mainとの一致を確認した。#3563の機能別文書更新も、検証後にcommit/pushして結果を同タスクへ記録する。保存済みの実helpと現行CLIを照合し、16文書のローカルリンク93件は欠落なし。新しい試験・録音・ビルド・他OS接続は行っていない。

**次の判断は#3564。** 本体のMIT指定はソースと計画にあるが、FM7emu自身の著作権名・年の表示と独立LICENSEはリポジトリにも配布payloadにもない。PC8801emuの表示は別作品なので転用しない。レモンに、MITの本体へ`Copyright (c) 2026 fukuyori`と記したLICENSEを追加・同梱する案（推奨）か、別の名義・年を指定する案を確認する。回答後に、LICENSE、配布scriptの明示リスト、Innoと文書の更新を子タスクへ分けて進める。#2959はこの判断と反映を残すため完了にしない。

Linux/macOSの実画面検査は既存#3284〜#3289、実機の利用環境と測定範囲は#2967に方法と判断事項を保持する。自動検査・保存起動・デジタル収録の成功を、それらの完了記録へ置き換えない。ゲーム確認のタスクは新設していない。

## 現行：native選択式の最終結果を反映

レモンの「再開して」により、中断時に残った文書とタスク記録の整理を再開した。Forth既定・`--fm-engine native`による選択式は実装済み。IRQ修正後の3OS全54試験、source/保存実行体の両方式起動、保存native CPU IRQ、Windows製品入口の音声収録4回を、保存済みの最終証拠と照合した。[製品検査結果](NATIVE_AUDIO_PRODUCT_RESULTS.md)と[音源の選択](NATIVE_AUDIO_SELECTION.md)を更新した。新しい試験・録音・ビルドは行っていない。

Windows検証時の入力131ファイルは現在のファイルと全一致し、配布payloadの11ファイルもmanifestのhashと全一致した。最終値は2151/2153-irqfixとfinal-validationに基づく。古い初回集計・2132/2133の測定値は最終結果へ混ぜない。[中断時引き継ぎ](HANDOFF_NATIVE_SELECTION_2026-12-22.md)は当時の証拠と作業経過として保持する。

tque #3552〜#3557へ最終結果を記録し、既完了の#3551/#3558と合わせて親#3550の全子タスク完了・100%を再取得で確認した。関連する配布scriptの#2960/#2961も完了にした。#2959には今回の文書反映と未実施の全体照合を区別して記録し、未完了で保持した。

再開時に照会したGitHub mainとローカルHEADは`6ad81800fd941632d03c0fcbd96ebd4fa514eb25`で一致。続くレモンの指示で、タスクごとのcommit/pushが許可された。この文書更新のcommitとremote照合結果はtque #3550へ記録する。コードの最終修正は`ed5c5d9`。タグ・リリース公開は別途指示を受けて行う。

Linux Forth供給切れのIssue #1/#3548、native既知8互換差は別課題として保持する。実証明書での署名と実導入・削除は、配布作成・導入の指示を受けた時にその経路で検査する。#2959はREADME・操作方法・制約・ライセンス・導入方法全体の照合を含むため、今回の文書更新だけで完了にしない。Sigma本体のbuild/installは行わない。

以下は2026-12-22以前の履歴。中断の解除と最終文書反映については、この現行節を優先する。

## 中断：2026-12-22 22:00

レモンの指示で実装・検証を停止した。最新状態は[中断時引き継ぎ](HANDOFF_NATIVE_SELECTION_2026-12-22.md)を優先する。IRQ修正後は3OS全54試験と保存native IRQ、製品入口のWindows音声4回が成功。最終結果の既存文書反映とtque完了記録が残る。新しい試験・buildを始めず、再開指示を待つ。以下はそれ以前の経過として読む。

## 現行：Forth既定・native選択式を製品へ反映

レモンの承認で#3550を実装。`sigma play.fs --fm-engine native`で選び、無指定はForth。両方式を1つのSAVESYSに含め、保存起動時はhost handleを引き継がず、正常終了のbounded drainと失敗時のnative解放を行う。[使い方](NATIVE_AUDIO_SELECTION.md)、[3OSの製品検査結果](NATIVE_AUDIO_PRODUCT_RESULTS.md)を参照。

各OSの更新済み0.15.7を固定して起動・保存起動・回帰を確認。Windowsは全53本と追加1本、Linux/Macは初回53本＋私有ディスク補充後の該当1本が成功。製品entryのWindows録音はForth/native・source/SAVESYSの4回すべて左右全標本一致、末尾欠落・gap/underrun/lost0。短い性能確認を過去の長時間改善率へ流用しない。

署名対応のrelease/Innoスクリプトを用意し、版情報・辞書保持・実help・unsigned作成・誤指定拒否を検査した。製品版番号は利用者が`-Version`で指定する。テスト用`0.0.0`を正式版番号にせず、タグ/公開リリースは作成していない。Linux Forth供給切れのIssue1/#3548と既知8互換差を解決扱いにしない。

## 現行：Linux比較を完了、全OSの採用方針を確認

[採用案](NATIVE_AUDIO_ADOPTION_PROPOSAL.md)を作成。LinuxはCPU43.92%減・末尾生成75.89%短縮、native本収録4回が全標本一致。Forthは供給切れと音声不一致を4回中3回で記録し、[Issue1](https://github.com/fukuyori/FM7emu/issues/1)/#3548へ分離した。Linux全体を合格と読み替えない。設定画面の修正はLinuxでも成功した。

今回WindowsのSigmaは起動していない。Windowsの既存結果とMacの完了記録を合わせ、Sigma APIは検査範囲で受入れ、FM7emuはForth既定のnative選択式を推奨する。既知8互換差を維持し、製品の既定値は変えていない。次はレモンが反映方式を決めてから製品への実装手順を具体化する。

## 現行：Mac本収録8回のPCM完全一致を確認

[収録手順と結果](MACOS_LOOPBACK_AUDIO.md)を参照。20:01のqueued/stop1各600frame ABBA、計8runが左右全標本完全一致・末尾欠落0。測定中gap/underrun/lost=0、排出後queued=0。queued方式の排出後underrunは各1、stop1方式は0という差を記録した。設定不変、形式/装置通知0、資源回収、PID/ASBD/主clock/trace/時刻も合格。Macの機能・保存起動・長時間性能・デジタル出力工程を完了した。

旧19:19のmixdown/tap-only構成はPCM完全一致に失敗した記録を残す。tap指定とclock構成を同時に変えたため、原因を一方だけに断定しない。Sigma、既定出力・音量・マイク・TCC設定を変更していない。Macの性能比較と機能検査は完了しており、Linux機は使用していない。

## 現行：Mac長時間ABBAを完了、収録診断の準備

[Mac結果](NATIVE_AUDIO_MACOS_RESULTS.md)を参照。18000frame×4の全回counter0・入力hash不変、72000行の記録が有効。frame末尾生成は53.54%短縮だが、全体CPU平均は1.62%増。この条件でMacの全体負荷低減とは判断しない。

[CoreAudio収録診断](MACOS_LOOPBACK_AUDIO.md)はMacでコンパイル/実help成功、Python runnerと解析も準備し合成負例を検査。#3526で短い収録から権限・PCM一致・回収を検査し、その後600frame ABBAへ進む。Linux機は使わず、中断したLinux測定を再開していない。

## 現行：Linuxを使わずMac工程へ着手、機能・保存起動を検査

[Mac結果](NATIVE_AUDIO_MACOS_RESULTS.md)を参照。MacのPATH実行体0.15.7（b9d28884）でForth4/4・native13/13、API144035、MED10388、時刻3012、SAVESYS辞書/player起動が成功。全回帰で見つかった共通の短画面配置失敗を#3523で修正し、Windows/Macのlayoutと関連UI試験が成功。layout再検査反映の集計は52/52対44/52、既知8差は保持する。

Linux機は使っていない。Macの240frame ABBA予備は全counter0。続いて#3516で長時間性能を測定し、#3517の実出力は権限と診断準備を進める。Linuxの中断状態は維持する。

## 現行：Issue12の契約確定質問へ返信

レモンの指示で[同tick順序とS16LE混合比へ回答](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7944872525)。FM7emuとして両方「確定してよい」と回答した。PARTS32を使った独自混合であることと、照合済み範囲・実機検証・標準採用の区別を明記。投稿後に本文一致を確認。測定の中断状態は変更していない。

## 現行：Linux再インストール後、時刻契約差を解消

[Linux結果](NATIVE_AUDIO_LINUX_RESULTS.md)を参照。新しいPATH実行体0.15.7のSHA256はd3787a42...。最小API期限293688/587376、MED10388、時刻3012、API144035、Forth4/4・native13/13検査、SAVESYS辞書と実ROMheadless180frameの保存playerが成功。source hashも一致。Issue12 comment7944417917へ解消を報告し、追加調査依頼を取り下げた。#3505を完了にする。

レモンの中断指示で止めた旧実行体の性能比較は再開していない。今回の依頼は再インストール後の確認であり、新しい長時間比較・実出力収録は#3496/#3497に残す。再開指示時に新しい実行体で取り直す。旧途中ログや旧全回帰を新実行体の合格へ代用しない。以下の時刻差調査中という記述は当時の履歴。

## 現行：Linux確認へ着手、導入済み実行体の時刻差を報告

[Linux結果](NATIVE_AUDIO_LINUX_RESULTS.md)を参照。#3455に着手し、環境固定#3494、機能#3495、性能#3496、実出力#3497へ分割。PATHのSigma0.15.7（293eff98）でForth4/4・native11/13成功だが、時刻2検査とbus契約に差が出た。最小APIでもTimer B初回期限はLinux293760/587520、Windows受入版293688/587376となる。Issue12 comment7942295055へ報告し本文一致を確認した。

レモンから対応版導入済みとの連絡を受領し、同じ実体/hash・dpkg導入記録・時刻差を再確認。.deb提示依頼を取り下げ、導入済み実行体での契約差としてIssue12へ追記した。#3498の実体照合は完了。全回帰を実行し、Windows固定起動パスとOSごとの終了状態の検証コードを修正して該当検査を再実行。差分集計はForth51/52、native43/52。両版共通の短画面layout失敗は独立#3504、native既知8件と時刻差は保持する。保存辞書と保存playerの単独起動・headless180frame・音源解放は成功。

導入済み実行体に対する診断比較として240frame ABBAは全counter0。続いて18000frame性能と実出力を直列実行する。これらをMED時刻の承認へ読み替えない。ロクはSigmaをbuild/installしない。macOSは#3456を実行するときに環境を準備する。以下のWindowsのみという記述は当時の履歴。

## 現行：カード有効・無効の聴取完了

[聴取記録](CARD_LISTENING_WINDOWS.md)を参照。Forth/native各4秒の自作音（FM、カード無効の無音、本体PSG、FM＋本体PSG）に対し、レモンから「問題無し」との回答を受領。#3039を完了とする。既存音量バランスを維持する。起動時カード有無の比較であり、動作中のカード切替を実装・検証した意味ではない。

Windows私有比較#3448と独立レビュー#3457も完了。残るOS比較はLinux#3455/macOS#3456で、各タスクへ移ると決めた時点で環境を準備する。現在のWindows範囲から他OSへ移る選択はレモンに確認する。全OS採用案#3458では8件の互換差とcallback契約を先に扱う。以下の聴取待ちという記述は当時の履歴。

## 現行：Windows独立レビュー完了、採用前条件を整理

[独立レビュー結果](NATIVE_AUDIO_INDEPENDENT_REVIEW.md)を参照。別担当が候補sourceと保存証拠を点検し、7検査を再実行して全成功。新たな確定不具合は見つからなかった。全回帰52/52対44/52と生bus差791行は保持する。Windows比較工程の完了は、標準採用や全OSの承認とは区別する。

[次工程と判断事項](NATIVE_AUDIO_FOLLOWUP_PLAN.md)に#3455/#3456/#3039/#3458の担当・実行時期・方法を整理した。現在の作業範囲はWindows。Linux/macOSは各独立タスクを選んだ時点で環境を準備する。標準src/CLIとSigma本体は変更していない。

レモンの今回の指示でタスクごとのcommit/pushが許可された。公開対象の検証後にcommit/pushし、実際のcommit hashとremote一致をtque #3457/#3448へ記録する。以下のcommit/pushなし、レビュー待ちという記述は当時の履歴。

## 最新：Windows長時間比較を完了、独立レビュー資料を準備

[NATIVE_AUDIO_WINDOWS_RESULTS.md](NATIVE_AUDIO_WINDOWS_RESULTS.md)を参照。現行D889版で18000frame ABBAを実施し、全4回gap/underrun/lost=0。末尾音源生成平均65.40%減、Sigma process CPU平均32.37%減。固定入力hash・原本326ファイルを照合。測定前後の別Sigmaプロセスは0件。

同版で4秒WAVを再生成し各192000標本・clip0。FM単音列90000標本は全一致、SSG/混合に差が残る。混合RMS Forth7082.723269/native7078.748515。音楽診断は最終CPU33274000でsink798575・保留1、対象時刻を1CPUcycle進めるとsink798576・保留0。元の失敗assertは保持し、製品を未来時刻へ進める修正はしていない。

3450〜3454は私有実装・比較・検査実施として完了に更新。native全回帰44/52の失敗8ファイルは残し、全互換性・標準採用の承認とはしない。[独立レビュー依頼資料](NATIVE_AUDIO_REVIEW_PACKET.md)を準備し、3457は未実施・着手可能。Windows親3448はこのレビューを残す。Linux3455/macOS3456は独立todoで各実行時に環境準備。commit/push、Sigma本体/標準src変更なし。以下は以前の工程の履歴。

## 最新：Windows正常終了時の末尾排出を検証・受入れ

[NATIVE_AUDIO_SHUTDOWN.md](NATIVE_AUDIO_SHUTDOWN.md)を優先する。PATHの0.15.7、SHA256 d8891ac47abe53fe2f3f652978db5483a15273ed1ff54f14a4c8843c291b7ad4で、追加の100ms待機を外して600frame ABBAをqueued/stop1各4回収録。計8回とも最後の受理標本まで左右全一致、追加0値/packet欠落/比較区間errorなし。Windowsの正常終了時排出修正を受入れ、Issueへ報告し本文一致を確認した。

測定区間終了時のcounterは全0。排出後はqueued方式でunderrun1、stop1で0と異なるため別記録。close直前から子process終了観測までは約126〜172msで、window cleanup等を含む。未排出CLOSE/STOP0/異常終了/PLAY/物理スピーカー/他OSの保証へは広げない。全回帰はForth52/52・native44/52、旧8ファイルの失敗を保持。API/MED時刻/bus基準・SAVESYSと実ROMReadyも成功。標準切替は別判断。

Sigma本体と標準srcの変更、commit/pushなし。Linux/macOSは独立タスクの着手時に環境準備し、今回接続・確認はしていない。以下は以前の実行体の履歴。

## 最新：導入済みMED・Windows出力修正版を再収録、受入れ

[NATIVE_AUDIO_MED.md](NATIVE_AUDIO_MED.md)が現行記録。PATHの0.15.7、SHA256 e0bf80dd3042890724bccf972483def9750f231f0d03a97939fd226704f0bab1で600frame ABBA収録は4回とも受理PCMと左右全標本一致、追加0値・packet欠落・gap/underrun/lost全0。100ms先入れとqueue閾値を維持したまま修正を受け入れ、Issueへ回答済み。

MEDの両モデル計10374条件、分割・容量不足・例外復旧、SAVESYS/実ROMReadyが成功。bus traceは生の791行差を保持し、Forth/nativeそれぞれの宣言時刻基準に全3096行一致。比較runnerは成功。全回帰はForth52/52/native44/52で旧8ファイルを残す。fm-cardの失敗箇所は先頭周期に変化し、定常SSG周期は追加検査で384Hzと一致。標準音源切替と全互換性は別判断。

MED版600frameの録音なし再比較は末尾音源生成65.11%減・全process CPU33.14%減。短時間の値で、旧MINの18000frameとの優劣やMED増加率は判断しない。40msの装置先渡し増は受入れたが、A/V同時測定・聴感は未実施。現在はWindowsのみ、他OSは各独立タスク着手時に環境準備。Sigma本体と標準srcの変更、コミット/プッシュなし。

> 現行のMED・Windows出力修正版の結果は[NATIVE_AUDIO_MED.md](NATIVE_AUDIO_MED.md)を参照。以下の旧実行体の結果・未導入という記述は当時の履歴として保持する。

## 最新：tick 0改修を受入、MED提案も受入

[新仕様のWindows再検証・判断](NATIVE_AUDIO_PHASE0.md)を優先。導入済みtick0/MIN版で期限・分割・保存起動を再検証し、18,000frame ABBAは全4回counter0。音源末尾生成65.51%減・全process CPU30.87%減。全回帰はForth52/52、native44/52。従来Forth側とのTimer B/IRQ差と既存8件は残す。別収録ではnativeにも追加0値25msを記録し、Sigma側が出力経路調査を受理した。

新しいMED試作結果を受け、MIN維持からMED受入へ判断更新しIssueへ回答済み。mainはまだMINで、MED版は未実装・未検証。導入時に期待値・本体・実出力・性能を再検証する。以下のMIN版の結果をMED版の合格へ代用しない。標準採用は別判断。

> tick 0仕様へ変更後の再検証は[Windows再検証記録](NATIVE_AUDIO_PHASE0.md)を参照。以下の旧測定は当時の実行体に対する結果として保持する。

## 現行：OSごとの確認タスクを分離

共通親#2956の下で、Windows #3448、Linux #3455、macOS #3456を分離した。Linux/macOSは通常の未着手タスク（todo、依存なし）で、各タスクを実行するときに環境を準備する。現在はWindowsのみ確認する。全OSの採用案#3458も#2956直下へ移し、各OS結果とレビューへの依存を維持した。

## 最新：WindowsのWASAPI収録と受理PCM照合を実施

[loopback収録記録](WINDOWS_LOOPBACK_AUDIO.md)を参照。
Computer Use収録がモデル制約で開始できなかった後、レモンの指示でNAudio 2.2.1を使う診断を実装。
既定出力CABLE Inputを収録し、queue補正後にSigmaが受理したPCM・packet位置/QPC/flagと照合した。
120frame ABBAは全4回左右全一致。600frameではnative2回が左右全標本一致、Forth2回は開始部に差。
Forth1に受理列にはない0値5ms blockが9個（45ms）、Forth4に1個（5ms）。録音packetの欠落と比較区間の時刻errorは0。
Forth4のgap/underrun/lostは全0でも差を記録した。Forth1のlost797も保持する。原因層は未特定。
新しい収録の追加負荷を以前の性能比較へ混ぜず、旧18,000frameの供給切れ/lostを取り消さない。
物理スピーカーの音・実聴取、他OS、別担当レビュー、標準採用は未完了。製品srcとSigma本体の変更なし。
raw WAV/PCM・ROM・ログは私有build/loopback-capture以下に保持し、公開しない。

## 最新追検証：私有native mixerの例外復旧を修正、他OSの実行体を確認

[接続・比較記録の追検証](NATIVE_AUDIO_COMPARISON.md)を優先する。
拒否された満杯ブロックの送信前に次の標本を消費する不具合と、無効handle検出前に合成状態が進む不具合を再現・修正。
出力先例外の復旧6、入口/callback guard8、時刻境界3,004条件/3,012、ring再開5、生成枯渇20が成功。
分周変更を加えた分割PCM、SAVESYSのhandle衝突保護と実ROMReadyも確認した。
既存全回帰は再度Forth52/52、native44/52。旧8件は削除や合格への置換をしていない。
Forth内部用6件の適用範囲とnative用検査を整理し、保持標本/任意frame末尾件数の互換差2点は採用判断へ残す。

修正後の600frame ABBAは全4回gap/underrun/lost全0。長時間改善の完了へ代用しない。
下記18,000frameの性能値は修正前の版であり、同hashのnative sourceを私有証拠へ復元保存した。
Computer Use経路の収録は開始できなかったが、後続のNAudio方式で収録・数値確認した結果は冒頭を参照。実聴取は未実施。
Linux/macOSへSSHで接続・probe実行したが、PATH上は両方Sigma0.15.6で必要4語すべて未定義。
これは過去preflightの記録。Linux #3455とmacOS #3456は独立した未着手タスクとし、各タスク実行時に環境を準備する。現在はWindowsの確認を進め、他OSの準備・確認は先行しない。既存checkout・Sigma本体は変更していない。
別担当の独立レビューと標準採用は未完了、コミット/プッシュなし。

## 最新：Sigma 0.15.7の有効化後にWindowsの私有native接続を実装・比較

[native音源の接続・比較結果](NATIVE_AUDIO_COMPARISON.md)を参照。
PATH上のSigma 0.15.7でYM2203/INPUT/PARTS32/DEADLINEを受け入れ、私有adapterと混合を実装。
標準srcと製品CLIは未変更。従来版52試験成功、native私有版44/52成功。
8件の差（内部context/codec、保持標本、丸めによる本体標本1件の保留）は記録して評価を継続する。
CPU/IRQ22、ジョイスティック131、bus trace3,096行一致、分割PCM/本体PSG・BEEP一致、
装置close/open・例外cleanup、SAVESYS後の実ROMReady起動を確認。

Windows ABBA各18,000frameではframe末尾GEN平均65.44%減、全process CPU平均30.13%減。
nativeの1回目にgap/underrun各2、2回目0。Forthの2回目にlost11,166標本。
原因未特定として保持し、音声供給切れ調査#3070/#3291を完了にしない。
生成WAVと混合波形に差があり、実出力捕捉・実聴取、他OS、独立レビュー、採用判断は未完了。
現行の#3449はWindows版の受け入れのみを担当し、他OSの実行体/include固定は#3455/#3456で着手時に行う。

追検証でSSH接続・probe転送を行った結果と実行体の残件は冒頭を参照。
他OSの準備方法は各OSタスクの着手時に確認する。
今回の指示ではコミット・プッシュを行わない。以下の旧引継ぎにある許可済みcommit/push記述より、
今回提示されたAGENTS.mdの「依頼の中で明示的に指示された場合のみ」を優先する。

## 導入前の再開用引き継ぎ（履歴）

[新版Sigma受け入れ後のFM7音源開発](HANDOFF_NATIVE_AUDIO_2026-12-21.md)を参照。

**新版Sigmaのビルドとインストールはレモンが準備する。ロクは導入された新版を#3449で受け入れ確認し、成功後にFM7emu開発を再開する。追加の着手許可待ちは設けない。** Sigma本体のビルド・インストールをロクの作業に含めた旧計画は撤回した。今回の依頼は引き継ぎ作成まで。

親#3448と子#3449〜#3458は登録済み、進捗auto。対象は既存YM2203、既存音量バランスを比較基準にする。標準採用は比較後にレモンが判断する。[接続・比較計画](SIGMA_NATIVE_AUDIO_PLAN.md)と[日中の作業履歴](HANDOFF_2026-12-21.md)を参照。

以下は過去の作業履歴。古い着手条件・コミット状態・次の作業より、上の再開用引き継ぎと最新tqueを優先する。

## 最新：MFM WRITE TRACK解析器を実装（#3344）

`src/fdc-track-parse.fs`を追加し、`src/fm7.fs`から読み込む。呼出し側context内で上限付き解析を行い、16×256byteのD77 trackを構築する。CH/R/N、同期F5/F6、F7の2byte換算・終端、IAM任意、FB/F8、sector順を扱う。失敗時はcontextを消去・無効化し、媒体/dirty/FDC転送フックは変更しない。APIと内部エラーは[WRITE_TRACK_SPEC.md](WRITE_TRACK_SPEC.md)末尾を参照。

PowerShellからSigma0.15.5で人工stream46、既存FDC転送31・コマンド27項目がすべて成功。採取済みの私有stream160trackも製品解析器で成功し、独立したPython検査でD77 headerと全2560sectorの内容を照合。元媒体4件/ROM5件のhashは不変。初回の人工fixtureにあったFILL引数順の誤りは修正して再実行した。証拠`build/write-track-3344/`の試験ログと`output-verification.json`。

#3344は完了。次は#3345のD77再構築・サイズ変更後保存。その後#3346のFDC接続、#3347の新規FORMAT/保存再読込。現在のF4は引き続き未実装status10であり、解析器の成功をゲームFORMAT成功とはしない。#3343全体は未完了。コミット/プッシュなし。

## 最新：WRITE TRACKの形式と初回対応範囲を確定（#3314）

本体実装前の仕様調査を完了した。[WRITE_TRACK_SPEC.md](WRITE_TRACK_SPEC.md)に固定資料、送信形式、対応範囲と受入条件をまとめた。富士通MB8877A p4-32〜36とWD FD179X-01 p13〜14/17を照合し、WD本文とフローの先頭DRQ猶予の違いも記録。初回モデルでは専用フローを優先する。実機測定と混同しない。

build内の常時DRQ診断shimでHydlide IIとWizardryの各80trackを採取。両方ともC0〜39/H0〜1、R1〜16/N1、FB/F7。HydlideはIAMなし・E5埋め・sector間54byteの4E、WizardryはIAMあり・4E埋め・51byteの4E。両方6218送信byte＋32CRC追加byteでshimの6250記録byte上限に到達した。この上限は採取条件であり、実機track長の測定でもFORMAT成功でもない。全160trackのstreamを解析で照合し、原媒体4件/ROM5件のhash不変を確認。証拠`build/write-track-3314/results.json`、全track解析JSON、`.fs/.log/.err`。私有stream/ROM/資料は公開しない。

初回本体対応は2D MFMの16×256byte、IAM任意、F5/F6/F7、空track/全置換。D77全候補の再構築・再解析、bundle他image保持、保存前の元file長とmutable長の分離を含む。保護・中断・対象外streamでは元trackを保持する近似と、Write Fault20のソフト側制約を明記した。READ TRACK/特殊形式は追加しない。

後続の本体実装は#3343、順に#3344 stream解析→#3345 D77再構築と保存→#3346 FDC接続→#3347本体FORMAT/保存再読込。いずれも未着手。次の実装作業は#3344。今回は製品コード変更・本体FORMAT成功確認・コミット/プッシュなし。#3308のmaster判定は独立した未完了事項。#2951/#2969/#2952は完了済み。

## #2951はレモンが完了、#2969の比較聴取も完了反映済み

レモンの「2969も終わっているのでは」の指摘で、tqueとAUDIO.mdに既にある2026-12-18の「よくなった」というV8/V15比較の聴取結果を照合した。#2969は完了反映漏れだったためdoneへ更新し、再取得確認した。本体ゲインは維持し、今回の追加再生・聴取・計測・コード変更はなし。

その後、レモン自身が親#2951を完了にし、doneを再取得確認した。ホストセッション音量・既定デバイス経路の追加測定を、このタスクを開いたままにする条件にしない。未測定を実施済みとはせず、比較聴取の再依頼や確認だけの追加タスクも行わない。#3039のFMカード聴取は別の範囲として扱う。

証拠 `build/tque-2969-20261219-211032/before.json` / `after.json` と `build/tque-2951-complete-20261219-211351/after.json`。AUDIO.mdへ反映済み。Windows条件別検証#2952の完了状態はそのまま。コミット・プッシュなし。

## 最新：Windows条件別検証#2952を完了

レモンの追加6操作後、対象窓のUS配列HKL0000000004090409を再確認した。Shiftなしの記号3キー、F11のBREAK押下/解除、実Ctrlを保持したreset/settings要求を受信し、US実キー92/92項目が一致。103押下/103解放、押下残り0、FMコード90件。模擬スキャンの試験とは分ける。観測窓を閉じ、OBS-END scans=206 codes=90と専用PID60252残留なしを確認した。

tque #2964と親#2952をdoneに更新し、全子#2962/#2963/#2964/#3020/#3021がdone・親100%であることを再取得確認した。Windows条件別検証は完了。段階6全体や他OSの実操作が完了したという意味ではない。不要なIME変換途中の取消テストは削除済みのままで再作成していない。

証拠 `build/us-2964-20261219-205658/analysis.json`、`result.json`、`layout-after.json`、`observe.log`、`tque-after-completion.json`。現在の `build/us-2964-current.json` はcompleted。US観測窓は再開不要。README・KEYBOARD・WINDOWS_VALIDATIONへ結果を反映。コミット・プッシュなし。

## 最新：US実キー85/92項目を照合、未受信分だけ追加確認

レモンの「end」後、PID60252/window14423984の生存と対象HKL0000000004090409（US）を確認。95押下/95解放、押下残り0、FMコード87件。文字・数字・F1〜F10・GRAPH/カナ・編集キー・Shift＋2（ホスト@64、FM34）など85/92項目が一致した。

未受信はShiftなしの - / = / backslash、BREAK押下/解除、reset/settings要求。CtrlとF11のSCAN押下もなく、原因は断定せず、記号3キー、F11、Ctrl＋F11、Ctrl＋F1の6操作だけを同じ窓で追加依頼する。F12は照合が済むまで押さない。確認済み項目の再試験は求めない。

証拠 `build/us-2964-20261219-205658/analysis-first.json`、`layout-after.json`、`observe.log`。解析 `build/analyze-us-keys.py`。tque備考を更新・再取得済み。#2964未完了、親#2952は80%。

## 最新：#2964の実キー確認窓を起動

レモンの「どんどん続けて」で#2964を再開。専用の `build/us-key-check.fs` を作り、実SCAN-HELD?/KEY-EVENT/製品HOST-KEYS-READのログと、窓上の操作一覧・受信件数を用意した。入力フック差替なし、ROM/媒体/PCMなし。reset/settingsは要求を記録し、ゲストは実行しない。初稿の描画色API指定を公開契約と照合して修正した。

専用PID60252/window14423984の一致とSCAN-AVAILABLE true、実表示を確認した。開始時HKL0000000004110411は日本語。次は利用者が対象窓でEnglish(United States)/USを選び、窓のA〜Eと最後のShift＋2を実キーで操作する。F12を押す前に報告してもらい、対象窓のHKLとSCAN/FMコードを照合する。現時点では実キー合格とはせず、tque #2964未完了・親#2952は80%を維持する。

証拠 `build/us-2964-20261219-205658/`、現在のPID/開始時刻は `build/us-2964-current.json`。古い窓は再利用しない。tque備考を更新して再取得済み。IME取消テストは削除済みのまま再開しない。コミット・プッシュなし。

## 最新：不要なIME取消テストを削除、#2962完了

レモンの「削除して」で、過剰に必須扱いしたIME変換途中の取消テストを削除した。通常の日本語入力・変換確定、日本語媒体の選択/挿入/表示/再選択、ファイル選択取消時の保持、実キーCtrl＋F1、BASIC復帰後の実行は確認済み。環境情報も採取済みのため、この結果で#2962をtqueのdoneへ更新して再取得確認した。未実施のテストを合格としたものではない。

不要テストの専用PID33216はコマンドラインで所有を確認して停止し、残留なし。`build/windows-2952-complete-20261219-203343/ime-test-removed.json` と `tque-before-ime-removal.json` / `tque-after-ime-removal.json` を保持。親#2952はauto・未完了80%、#2963もdone、残る子は#2964のUS実キー検証。IMEについての追加操作は依頼しない。コミット・プッシュなし。

## 経過：#2963の完了条件を追加実行

完了条件を満たすため継続し、Windows Professional26H2・26300.10253、Sigma0.15.5、Tcl/Tk8.6.18、登録済みMicrosoft IME（DLL10.0.26100.10248）とRakukan IME0.15.0の情報を採取した。登録情報を実使用IMEの特定とは扱わない。

#2963は100/150/200%それぞれで240文字日本語パスの選択・挿入・末尾表示・チェックオン/オフ・状態表示・閉じるを実操作した。DISPLAY1・DPI96/144/192を照合し、最終ログのパス一致/writeイベント/終了時readonly/エラーなしを確認し、tqueをdoneに更新した。現在は上記の判断で#2962も完了し、#2964の実USキー確認を残す。

この検証で240文字パスの保存用一時名が長くなりCREATE-FILEで-514となる不具合を再現した。製品src/disk-persist.fsを同じディレクトリの独立一時名へ変更し、ドライブ相対C:も保持。実保存成功、disk-persist22・disk-ui34・disk-zip-ui16・player-recovery7・disks23合格。原本媒体hash保持、試験コピーは内部保護byte26のみ変更。倍率100%へ復元済み。

証拠 `build/windows-2952-complete-20261219-203343/`、詳細[WINDOWS_VALIDATION.md](WINDOWS_VALIDATION.md)。不要テスト用のIME確認プロセスは停止済み。確認だけの子タスク追加なし、コミット・プッシュなし。

## 最新：tqueへ実施結果と残件を反映（2026-12-19 20:01）

レモンの許可を得てtque #2952と全子を再取得し、#2952/#2962/#2963/#2964の備考へ実施結果・証拠・残件を追記した。再取得後の追記末尾一致、状態todo、progress_mode=autoを確認済み。#3020/#3021のdoneは保持、子タスク追加なし、親#2952は40%のまま未完了。証拠 `build/tque-2952-20261219-200131/before.json` / `after.json`。

元の完了条件との照合により、#2962は環境バージョン記録等、#2963は倍率別の長いパス・チェック実操作等、#2964はUS実キー確認が残ると判明した。実施部分の検証完了とタスク全体の完了を分け、#2962/#2963も未完了のまま結果を記録した。先の会話・文書でタスク全体を完了したように扱った箇所は訂正する。次はこの残件を#2962→#2963→#2964の既存タスクで進める。詳細[WINDOWS_VALIDATION.md](WINDOWS_VALIDATION.md)。コミット・プッシュなし。

## 最新：#2963の200%表示不具合を修正・再検証

レモンの「修正して」で製品 `src/disk-settings.tcl` を修正。見出しと下部ボタンを固定し、ドライブ・テープをCanvasの子としてスクロールさせ、画面高さ・正の座標での初期位置・Tab移動先の表示を調整した。既存媒体・救出操作のイベント契約は保持し、ウィジェットの階層変更に合わせて既存テストの参照先を更新。短画面の回帰13項目を追加した。

WindowsのDISPLAY1・2560×1440で実150%/DPI144と200%/DPI192を再検証。150%は下部ボタンまで表示、200%は見出し・下部ボタンを保ってテープまでスクロールでき、ファイル選択/取消/閉じるを確認。最終ウィンドウ下端は150%が835/作業領域960、200%が715/作業領域720。倍率は100%へ復元済み。

関連5試験は100%・200%とも終了0・失敗0・スキップなし。Forth集計1/34/13/16/24件、layoutの内側に回帰13項目。証拠 `build/windows-2963-fix-20261219-194638/`、詳細[WINDOWS_VALIDATION.md](WINDOWS_VALIDATION.md)。今回の不具合修正と対象画面での再検証は完了。Linux/macOS、混在DPI間移動、負の座標側での位置補正、物理マウスホイールは未検証として区別する。

#2964 US配列は引き続き残件。タスク管理DBへの反映、コミット・プッシュは未実施。以前の「製品コード未変更」「修正待ち」はこの最新記録で置き換える。

## 最新：#2963の200%表示で不具合を確認、100%へ復元済み

#2962の検証完了後、ディスプレイ1・2560×1440で100%→150%→200%→100%の実環境検証を行った。対象窓の所属DISPLAY1とDPI144/192/96を読み取り専用Win32 APIで照合。150%では本体・設定下部・ゲームパッド画面を表示できたが、200%では設定画面の下部ボタンが画面外となり不合格。論理座標で作業領域高さ720に対して設定窓下端749。製品のfit_minimumは要求高さをそのまま最小高さにしている。製品コードは未変更で、修正承認を確認する段階。

元の100%へ戻したことをWindows設定の画面と新規試験窓DPI96で確認し、試験窓と検証用Windows設定は閉じた。証拠 `build/windows-2963-20261219-193433/`、詳細[WINDOWS_VALIDATION.md](WINDOWS_VALIDATION.md)。150%のゲームパッド取消は親窓へEscapeを送って診断全体が終了したため、子画面だけの取消合格とはしない。#2963は修正・再検証待ち、#2964は未着手継続、タスク管理DB未照合・未更新。コミット・プッシュなし。

## 最新：#2962検証完了、#2963へ

レモンの「ok」報告と操作ツールの画面で、設定終了後の `print 1+1`、結果2、Readyを確認した。実キーCtrl＋F1、IME変換・確定、日本語媒体の挿入・表示、日本語パス自動試験42項目と合わせ、#2962の今回の検証を完了として整理した。タスク管理DBへの完了反映は未実施。

次は#2963高DPI。Windowsのディスプレイ設定画面で、ディスプレイ1の現在値100%・2560×1440を確認した。基準値は `build/windows-2952-20261219-192008/dpi-baseline.json`。#2964 US配列はその後。[WINDOWS_VALIDATION.md](WINDOWS_VALIDATION.md)の現在の結果を経過記録より優先する。

## 最新：#2962のIME変換・確定とディスク挿入を確認

レモンが実ファイル選択のファイル名欄で「にほんご」→「日本語」のIME変換・確定に成功したと報告し、操作ツールでも確定文字列「日本語」を確認した。その文字列にロクが.d77を追記して試験コピーを挿入し、挿入済み・読み取り専用を確認。設定を閉じ、BASIC Ready画面への復帰を確認した。試験コピーは元媒体とSHA256一致。候補表示中の画面は未採取。

記録は `build/windows-2952-20261219-192008/physical-key-result.json` と[WINDOWS_VALIDATION.md](WINDOWS_VALIDATION.md)。次は復帰後の実キー入力でPRINT 1+1の結果2を確認し、#2962の結果を整理する。#2963高DPI・#2964 US配列は未完了。タスク管理DBは未照合・未更新。通常起動の確認用プロセスは `build/windows-2952-manual-current.json` を参照し、再開時に生存を再確認する。

## 最新：実キーCtrl＋F1で設定画面が開くことを確認

通常起動の確認窓でレモンがCtrl＋F1を押し、「ひらく」と報告。操作ツールでも製品の設定画面を確認した。実キーの設定画面起動は確認済み。自動送信ではSCAN/ACTIONを観測できなかった結果と分ける。

同じ設定画面から実ファイル選択を開き、`build/windows-2952-20261219-192008/IME確認/` へ移動した。元媒体の試験コピー `日本語.d77` を用意し、次はファイル名欄で利用者がIME入力・変換・確定するところを確認する。#2962は未完了。詳細は[WINDOWS_VALIDATION.md](WINDOWS_VALIDATION.md)。

## 最新：Sigma画面取得の再試行成功（2026-12-19 19:20以降）

レモンの再実行指示でSigma0.15.5のF-BASIC Ready画面取得に成功。前回の画面取得拒否は今回発生していない。自動送信のCtrl＋F1では設定を開けず、既存実入力観測コードの30秒コピーでHOSTCHAR266のみを確認。SCAN変化・FMコード・ACTION settingsは未観測。原因は未確定で、実キー操作の確認を残す。

診断用入口から製品のPLAYER-DISK-DIALOGを直接呼び、日本語の設定画面と実ファイル選択を操作。日本語・空白・角括弧を含む試験コピーのパスをUnicode文字列で入力して挿入し、読み取り専用表示、交換取消後の保持、日本語パス末尾の表示、設定画面を閉じる操作を確認。IME変換やショートカット、CPU再開を検証したものではない。製品コード変更なし。試験媒体は元ディスクとSHA256一致、今回の試験3PID残留なし。

証拠は `build/windows-2952-20261219-192008/`。[WINDOWS_VALIDATION.md](WINDOWS_VALIDATION.md)へ到達範囲と残件を記録した。#2952/#2962は未完了。次は通常起動の窓で利用者の実キーCtrl＋F1とIME変換を確認する。タスク管理DBは未照合・未更新。Linux計測への移行、コミット・プッシュは行っていない。

## 最新：段階6は#2952から再開（2026-12-19 19時台）

レモンの指示で、直近のLinux音切れ調査ではなく、#2952のWindows条件別検証を優先して再開した。順序は#2962（IME・日本語パス）→#2963（高DPI）→#2964（US配列）。詳細と再開条件は[WINDOWS_VALIDATION.md](WINDOWS_VALIDATION.md)。

Sigma0.15.5で専用FM7emu窓の存在を確認したが、画面取得は今回も `Computer Use was not approved to use FORTH Sigma` で拒否。入力・クリック・回避操作なし、専用PID 41972は停止し残留なし。IMEや高DPIの実画面合格とは扱わない。

独立して実行可能な日本語パス検証は、日本語フォルダーと日本語・空白・引用符・角括弧を含むフォルダーの2条件で、永続化各16項目＋実ROMのディスクBASIC各5項目、計42項目合格・失敗0・スキップなし・全実行終了0。製品ソース・ROM・元ディスク61ファイルは前後SHA256一致。ゲストBASICのSAVE、ファイル選択でのIME入力、CLI引数の日本語パス、高DPI、物理キーは今回未確認。

証拠 `build/windows-2952-20261219-191355/`、私有再実行スクリプト `build/check-windows-2952.ps1`。#2952と各子は未完了として扱い、次は画面操作の許可または利用者の実操作が必要。タスク管理DBは今回未照合・未更新。既存差分を保持し、今回の製品コード変更、コミット・プッシュ・タグ・リリースはなし。

## 最新：残件の実行結果と継続箇所（2026-12-19）

未完了タスクを再照合し、実行・証拠確認まで終えた作業単位を完了にした。各検証の到達範囲は次の通り。

| タスク | 結果 |
|---|---|
| #2957 | ゲームパッド/テンキーの利用者確認と入力子の完了を確認。1942速度調査#3139をゲーム統合#2958へ移し、入力の親を完了 |
| #2975 / #3283 | macOS0.15.5 PKG単体91checks/BASIC/native起動、Linux接続/Tk実表示/native5frames/PCM open-close合格。実キー・手操作・聴取は別の残件 |
| #3282 | Game Pack選択2〜4の起動/FDC調査完了。各3720frames/error0。ゲーム本編全体は未確認 |
| #3280 / #3295 | WizardryのF4要求80回を観測。既整形blankではエラー後もコピーが進み、複製完了表示と専用保存に成功 |
| #3296 | 保存複製の単独起動検証を実施、結果は不合格。track2〜79の1248sector一致、起動領域は空。用途や失敗原因は未確定で#3308へ継続 |
| #3305 / #3306 / #3307 / #3281 | Hydlideは入力規則/F4全80回のstatus10を確認。既整形USER DISKで試験キャラ作成・保存・別process再読込も成功し調査親完了。新規FORMATは未対応 |
| #3202 | queue-gap検出10件を8監視区間へ照合できたため作業完了。underruns10は累計で、個々の消費側発生時刻の照合ではない。原因・改善は#3070/#3291で未解決 |
| #3290 | 0.15.5 PCM所有権契約とWindows22checks合格。製品のcloseエラー処理は未修正。[SIGMA_PCM_LIFECYCLE.md](SIGMA_PCM_LIFECYCLE.md) |
| #3309 | operatorなしのphase独立試作が5837ケース一致/5857checks合格。CPU/IRQ統合は未実施。[SIGMA_CPU_AUDIO_PHASE.md](SIGMA_CPU_AUDIO_PHASE.md) |
| #3302 | CPU別観測と旧診断hash照合を完了。CPU1の非gap区間も多数あり、CPU番号だけで原因を断定しない |
| #3303 / #3304 | 監視off/on/on/offの固定条件4runと解析を完了。gap0/3/1/0、underruns0/3/2/0、lost全0。監視影響候補は得たが原因確定ではない |

#3291は30分以上になるため#3302〜3304へ分割し、今回分は完了。0.15.5実行ファイル/include計91file、source/ROM60、診断56、既存Git差分を前後・4run間で固定し、監視off/on/on/offを各18000frames直列計測した。4run終了0・own子残留0・回収hash一致。次は軽監視とhost全列挙を分ける#3315準備→#3316計測→#3317解析を登録し、親#3291/#3070は未完了。詳細[FM_PERFORMANCE.md](FM_PERFORMANCE.md)。

#3308ではmaster readonlyからS→日本語選択で「マスターディスクではありません」となり、複製交換案内へ未到達。単一sector読取りC0/H1/R15/N1とR16/N1のCRC応答・上位判定を私有コピーで追跡した。試したCRC metadata変更では改善せず、原本/製品へ採用していない。元媒体の別環境での動作実績をレモンへ確認し、正常系または上位判定を追加照合する必要がある。

Hydlide #3307はTEST3307の保存recordと別process読込みの名前/属性一致、本編map到達を確認。readonlyの後続書込error40を区別し、さらに別のwrite-enabled copyでは同要求error0・保存成功を確認した。原本/保存copy/image0を保持。新規FORMATの標準2D送信形式と対応範囲は#3314へ登録し、READ TRACK等を根拠なく一括追加しない。

Linux実操作は#3284〜3286、Mac実操作は#3287〜3289へ分割。準備子だけの完了で親の残件が隠れないようautoのまま反映した。18:40の最終tque照合で、FM7emu配下に「集計満了なのに未完了」のタスクがないことを確認した。

製品`src/`は変更せず、追加コードはphaseの独立prototype/test。各OSの既存差分・原本ROM/媒体は保持。今回のコミット・プッシュ・タグ/リリースは未実施。私有証拠共有先は`FM7emu/resume-20261219T1805`（継続分は完了時に追加）。Windowsの実画面取得は操作ツールからFORTH Sigma未承認として拒否され、入力や回避操作は行っていない。

## 最新：未完了タスクの再開・完了整理（2026-12-19）

レモンの「対応できるものをつぶして」で実行可能な残件を再開した。#3283はLinux接続・Tk実表示・Sigma窓5frames・PCM open/close合格、#2975は公式macOS0.15.5 PKGのincludeと91checks/BASIC/native起動合格で完了。実キー・手操作・聴取は別で、Linuxは#3284〜3286、Macは#2966に残す。[PLATFORM_TESTS.md](PLATFORM_TESTS.md)に証拠と範囲を記録した。

#3282はGame Pack選択2〜4の起動画面とFDC要求を各3720frames確認し、起動範囲の調査として完了。全run終了0/error0、原本ハッシュ保持。本編操作・音声・保存等は未確認。[GAME_COMPATIBILITY.md](GAME_COMPATIBILITY.md)を参照。

#3077はレモンが実操作確認済みと報告し完了。入力実装・回帰・ゲームパッド確認も完了しているため、#3139の1942速度調査をゲーム統合#2958へ移し、入力の親#2957を完了した。#3139配下の速度・音声問題を解決したという意味ではない。

Windows #2962の実画面取得はcomputer-useからFORTH Sigma未承認として拒否された。入力・回避操作はせず専用試験プロセスを停止し、未完了維持。製品ソース、各OSの既存差分、ROM/媒体は保持。今回のコミット・プッシュは未実施。

## 最新：CPU分担と異常時一時停止の設計（#3269）

レモンが子異常時の「一時停止して通知」を選択。[SIGMA_AUDIO_PROCESS_DESIGN.md](SIGMA_AUDIO_PROCESS_DESIGN.md) に親のCPU可視shadow、子の音源状態、順序付きイベント、回収とguest停止の分離を記録した。製品コードは未変更。

MAIN/SUBの時計は別で、SUBにもBEEP操作があるため、操作をtickだけでsortしない。現試作の単調tick契約は本体へそのまま使えない。停止中はguest入力・自動進行・PCM再openを禁止し、保存操作とhost UI、子/PCM回収を継続する。復帰は明示resetと新generationの初期化ACKを条件とする。

headless異常時はレモンが「停止後に既存保存・救出を通して異常終了」を選択し、設計方針は確定した。元の異常と保存・救出/回収の成否をstderrへ記録し、保存成功時も異常終了とする。製品実装は別段階。shadow/CPU命令/IRQ、時刻逆行、PCM停止契約と障害注入は未検証。#3070等は未解決。

## 最新：常駐音源の独立試作（#3265）

通信ゲート後、既存公開音源を通常VMの子で動かし、full-state/PCM-only各199件・計398ケース、1834checks、拒否6件が合格。PCM-onlyも毎回checkpointでflush後の全35784byte値状態を確認。別のCPU公開WRITE参照17ケースとも一致した。[SIGMA_PROC_AUDIO.md](SIGMA_PROC_AUDIO.md)を現在の到達点とする。

3run×60対の現在の33274tick/798-799samples条件で、PCM-onlyの要求〜返信中央値5.370ms、host同期計算4.2205ms。全state返信は18.964msで、親READ-AVAILABLE区間に14.1265msを観測した。通常はstateを子で保持し、PCM返信と検証用checkpointを分ける。初期化応答まで51.609〜53.434msは別枠。

本体src/play.fs・Sigma本体・48kHz・音量・キュー閾値は未変更。CPU並行/IRQ・読取り同期/実PCM供給切れ/他OSは未検証で、#3070等は未解決。次はCPU可視状態をメインに残す分担設計を本体変更前に決める段階。証拠build/proc-audio-3265、私有FM7emu/proc-audio-3265-20261219T1715。試験・子は終了済み。

## 最新：0.15.5対応と常駐通信ゲート合格（#3261/#3241）

レモンのIssue対応済み連絡後、Issue10のclosed/completed・対応コメントと、既存Windows Sigma0.15.5を確認。STDOUT-BINARY/DIAGNOSTICS-TO-STDERRの10ケースはすべて合格。常駐子の通信も31正常応答・132チェック、子単体18ケースが合格した。[SIGMA_PROC_BINARY.md](SIGMA_PROC_BINARY.md)を現在の到達点とする。

最大128KiB、同じ子で20回継続、分割送受信、stderr128KiB排出、正常停止/EOF、不正header、途中EOF、期限切れTERM/明示KILLとFREE、対象子残留0を確認。音源とROMはまだ接続していない。通信成立は性能改善や本体採用の証拠ではない。

次は既存同期音源を通常VMの子で動かし、PCM・値状態の一致と起動/通信込み時間を確認する。#3070等の音声問題は未解決。Windowsパイプのみで、今回他OS/console/SAVESYS/全体試験は未検証。証拠build/stdio-3261とbuild/proc-binary-3261、私有FM7emu/proc-binary-3261-20261219T1655。製品src/play.fs・Sigma本体は未変更。

## 最新状態（#3250 Sigma機能要望の投稿）

レモンの承認で[ForthSigma Issue #10](https://github.com/fukuyori/ForthSigma/issues/10)「Windowsの子プロセス間通信で標準出力を生バイナリにし、診断を分離したい」を投稿した。既存Issue 1〜9に重複なし、再現コード再実行で0/257/0・False・Trueを確認。投稿後にopenと題名・本文一致を再取得した。投稿本文は[SIGMA_BINARY_STDIO_REQUEST.md](SIGMA_BINARY_STDIO_REQUEST.md)。

機能要望の投稿は完了したが、Sigma側の対応・生バイナリ通信・音源分離は未確認。#3241/#3243/#3244と親#3070等は未完了を維持する。Issue #10対応確認後に、正式API・全byte一致・診断分離を確認して通信ゲートを再開する。SIGMA本体変更やstderr転用・ASCII符号化は行わない。証拠はbuild/stdio-issue-3250、私有FM7emu/stdio-issue-3250-20261219T1317。

## 最も新しい状態（#3241 常駐別SIGMA試作の開始）

レモンが常駐別SIGMA案を選択し、最初のバイナリ通信ゲートへ着手したが、Windows0.15.4のstdoutの制約で停止した。詳細[SIGMA_PROC_STDIO.md](SIGMA_PROC_STDIO.md)。

- STDINで読んだ全0〜255の256byteは、STDOUTのWRITE-FILE/WRITE-AVAILABLE双方でLF→CRLFとなり257byte。PythonとForth親のPROC-*両方で確認、終了0。STDERRは256byte一致。意図的ABORT診断はstdoutに出た。
- 固定版host_file_stdio.cはCRT text変換を保持し、STDINだけbinary modeへ設定。調査した公開API・files dispatch・mainの範囲でraw stdout/診断分離の正式切替は確認できず、未確認のAPIやCRT変更を使っていない。
- 今回の診断子の終了・PROC-FREEと残留0を確認。常駐wire/大packet/破損/途中EOF/異常終了回収/音源は未検証。未実行の子draftはbuild/proc-binary-3241/draftsに退避。
- #3242の契約確認のみ完了対象。#3241/#3243/#3244は未完了維持。次はSigmaへの機能要望投稿（文案作成済み、推奨）・stderr通信への役割変更・ASCII符号化の選択を確認する。Issueは未投稿、Sigma本体や通信仕様の変更は未承認。
- 証拠build/proc-binary-3241、私有FM7emu/proc-binary-3241-20261219T1235。製品src/play.fs・Sigma本体は未変更。従来のPython cache1ファイルはGit対象外のまま。#3070等の音声問題は未解決。

## 最新状態（#3234 TASK費用切り分け）

レモンの承認で計算なし・同サイズECHO・状態codec・音源0/799サンプルを比較した。詳細[SIGMA_AUDIO_TASK_COST.md](SIGMA_AUDIO_TASK_COST.md)。

- 各3run×30round、計3510行、全返却byte一致・stack0・終了0。音源構成の中央値はECHO1byte4.246ms、同サイズECHO4.1905ms、codec4.2175ms、音源0samples4.368ms、799samples14.0335ms。対照構成ECHO1byteは1.592ms。音源を読み込んだまま対照と同じ12caseに揃えても4.2585msだった。
- 799−0samplesの対応差中央値はTASK9.735ms、host上の同じ入口2.936ms。読み込み構成に依存する固定的な費用とworker計算量の増分がともにある。入力サイズやcodecだけを主因とする根拠はない。VM復元/worker許可検査/実行時検査の内訳は公開APIだけでは未分離。
- RELEASEと期限0の時計pollは全物理資源の破棄完了を保証しない。前回の「回収込み」はAPI区間名として読む。前回と今回の総時間は読み込み構成・測定境界等が異なるため直接の性能比較にはしない。
- Sigma本体・製品src/play.fsは未変更。試作loaderの重複読込を防ぐ変更後、元の398ケース一致も再確認。全体試験/他OS/実際の供給切れ改善は未検証。#3070/#3202/#3153は未完了維持。
- 次は常駐別SIGMAの有限バイナリ試作（推奨）、Sigma側で内部段階計測、並列化保留の選択をレモンに確認する。Sigma本体計測への変更は未承認。
- 証拠build/audio-task-cost-3234、私有FM7emu/audio-task-cost-3234-20261219T1225。診断は終了済み。初稿のINCLUDE上限・待機配列の非整列は診断コードを修正して解決し、過去ログと最終結果を区別した。

## さらに新しい状態（#3227 限定純計算試作）

レモンが案1を承認し、独立した音源TASK試作を実装・検証した。[SIGMA_AUDIO_TASK_PROTOTYPE.md](SIGMA_AUDIO_TASK_PROTOTYPE.md)を現在の結果とする。

- 定常sustain/D2R0の3FM、SSG、PSG、BEEPの限定区間で、398ケースのPCMと全35784byte次状態が同期版と一致した。複数区間をfresh VMへ渡す継続、範囲外拒否、既存fm-batch9件も合格。
- nativeセル形式の状態35784byte、packet35848byte。G1を1件ずつ投入する。I1サイズへの最適化は未実施。
- 40対の799サンプル計測で、同期版合成中央値4.185ms、専用計算2.971ms、TASK入力作成〜結果decode12.712ms。この構成の本体採用は見送る。待機・結果取得区間が長いが、VM復元/worker実行等の内部費用は未分離。
- 製品src/play.fsは未変更。ROM・音声デバイスなしの独立試作であり、一般EG、タイマー/CSM、区間中書込み、CPU実行との重なり、他OS、供給切れ改善は未検証。#3070/#3202/#3153は未完了維持。
- 次はTASK内部の費用切分け（推奨）・常駐別SIGMA試作・発生条件調査へ戻る、の判断をレモンに確認する。以前の「方式未承認」「試作未着手」は過去状態。
- 証拠はbuild/audio-task-3227、build/task-state-3229、build/task-kernel-3228。私有共有先FM7emu/audio-task-3227-20261219T1214。診断・試験は終了済み。全体試験や実聴取は行っていない。

## 追加の最新状態（#3220）

レモンの「作業を開始して」を受け、TASK向け音源計算の境界設計を行った。詳細は[SIGMA_AUDIO_TASK_BOUNDARY.md](SIGMA_AUDIO_TASK_BOUNDARY.md)。製品コードは未変更。

- Windowsの現Sigmaで、コピーされた入力のアドレスをセルローカルへ保持してbyte更新する試験が成功した。以前の「アドレスを扱うローカルも不可」は訂正する。禁止はローカル自身のアドレス取得や実行トークン型等。
- 既存合成のCATCH拒否を再現。FM/SSGの下位入口はそれぞれTHROW、SYNTH-STOREはW!で拒否された。CATCHだけの変更では受理できない。
- カード状態2392byte＋通常最大799サンプルのPCM1598byte＝3990byte。本体PSG等は未加算。値だけの直列化と予約域の扱いが未検証で、I1の4KiBに収まるかは未確定。
- 次の判断は、限定した純計算試作（推奨）・常駐別SIGMA試作・並列化保留で原因調査継続、の選択。製品実装方式は未決定。#3070/#3202/#3153は未完了を維持する。
- 今回のルール更新でタスクごとのcommit/pushは許可された。Git確認・文書検証・push・リモート照合後にtqueへ結果を記録する。タグ・リリースは別依頼。
- 診断は終了済み。最終ログはbuild/task-boundary-3220/local-pointer-verified.log、dependency-probe-result.log、fm-probe.log。初稿の診断コードの誤りと修正は境界設計書に記録した。全体試験・他OS試験・性能測定は未実施。

## 最初に読む最新状態

この冒頭を、後半の過去記録より優先する。担当はロク、利用者はレモン。番号は振り直されることがあるため、再開時にtqueのタイトル・親・状態を再取得する。

- **SIGMA Issue #9の対応は確認済み。** 現在のWindows/Linuxの既存実行体は0.15.4で、ROM不要のECHO・セルローカル・単純DO/LOOPは3つともタスク受理・正常終了した。
- **既存音源のタスク化は未実装。** WindowsでSYNTH-TOを呼ぶ入口は依然-304。TASK-DENIEDは`FM-CARD-BATCH-READY?: CATCH at 1 (reached from FM-WORK)`を返した。
- この診断は投入時の最初の拒否箇所で、ソース行や実行中の停止位置ではない。CATCHだけを変えれば合成全体が通るとは確認していない。
- 直近の回答は「現時点で追加Issueは不要」。CATCH等は現在の仕様上禁止なので、まずFM7emu側で検査・例外・資源処理と純計算を分けられるか検討する。SIGMA側の不足が確認された場合に別Issueを検討する。
- **レモンから追加の製品実装の指示は受けていない。** 「SIGMA機能を使って検討して」と対応確認までを実施した。SSG検査削減、純計算kernel分離、別プロセス音源化、SIGMA本体変更は未着手。検討の結論を、そのまま実装承認とは扱わない。
- 今回の音声計測・タスク検証は終了済み。US配列の以前の確認窓も再利用せず、実キー確認時に新しいログで起動し、現在のプロセスを確認する。

詳しい検討は[SIGMA_AUDIO_TASK_STUDY.md](SIGMA_AUDIO_TASK_STUDY.md)、計測値と限界は[FM_PERFORMANCE.md](FM_PERFORMANCE.md)。

## SIGMA 0.15.4で変わった点・残る条件

[Issue #9](https://github.com/fukuyori/ForthSigma/issues/9)はclosed/completed。[対応コメント](https://github.com/fukuyori/ForthSigma/issues/9#issuecomment-7858907172)の変更を、使用中の実行体で確認した。macOSの実行体は今回未検証。

| 項目 | 現在の扱い |
|---|---|
| セルローカル・単純DO/LOOP | Windows/Linuxで実行成功を確認。倍長/浮動小数点等の全形式を今回網羅したわけではない |
| TASK-DENIED | 最初の拒否操作を取得できる。既存合成ではCATCHを特定 |
| 動的EXECUTE/CATCH/THROW、VALUE/DEFER/DOES>、PCM等 | 引き続き禁止。ローカル自身のアドレス取得・実行トークン型も不可。通常セルで入力アドレスを保持する例は#3220で成功 |
| workerの状態 | ジョブごとfresh VM、入力/結果はコピー、次ジョブへ状態非継続。ホスト変数とは隔離 |
| workerと容量 | worker1、待ちキュー4、I1の結果4KiB等の上限は維持 |
| 音源全体の受理・同値性・性能 | 未検証。0.15.4への更新だけで音声供給問題が直ったとは扱わない |

使用中Windowsは`C:\Program Files\FORTH Sigma\sigma.exe`、SHA256 `e762b64afa1f423267d5ec72c2f954848e9cb1bb9d410f04206ecf5b3f5ac156`。Linuxは`/usr/bin/sigma`、SHA256 `812224ab05aaa35c54b8bb683bf1f9cf7846381d7e95e9c0601289a27db6e169`。旧私有0.15.3ランタイムは過去計測の再現用として保持しており、現在のインストールと混同しない。

## 再開時に進める内容

1. `tque ls -r 1872 --tree`とGitを再確認し、上の検討書を読む。
2. TASK案では、SYNTH-TOから到達する検査・例外・DEFER・出力処理と、有限の純計算を分ける境界を設計する。安全検査を単に削って受理を通すことはしない。新しい拒否理由は直前の投入に対してTASK-DENIEDで確認する。
3. 純計算部分が受理できる設計になっても、入力状態/イベントから次状態＋PCMを返す形式、転送サイズ、連番・世代・ゲスト時刻、CPU側FMタイマー/IRQ/読取りとの整合を確認する。PCMはメインが所有する。
4. 実装に進む場合はレモンの明示指示を得てから。最初の検証はPCM/全状態の一致で、その後にコピー・回収込みの性能と供給切れを評価する。48kHz・音量・キュー閾値を維持する。

常駐する別SIGMA＋PROC-*＋TASK-WAIT-MANY I/O待機の案も比較対象として残る。確認済みは有限の4byte ASCII往復と子の回収だけ。バイナリPCM、常駐音源、速度改善は未検証。TASKワーカーとは別方式であり、0.15.4より前の「別プロセスを最初に推奨」という記録を現在の採用判断と読み替えない。

## tqueの現在地

| タスク | 状態と到達点 |
|---|---|
| #3070 | 未完了。供給不足の発生経路は確認したが、同じ負荷で処理時間が増える条件と工程内の原因は未特定 |
| #3180 | 完了。34回の供給切れ直前の工程別履歴と偏りを採取 |
| #3200 | 完了。供給切れを含む約1秒のメインCPU実行時間が約99.8%と確認。各フレームで待ちゼロという証明ではない |
| #3201 | 完了。固定負荷の全18000フレームでCPU区間内生成/同期0、全14374368サンプルが末尾生成。frame17022でも供給切れがあり、起動直後だけではない |
| #3202 | 未完了。同時負荷監視をした5分では供給切れ0で、発生時刻との照合ができなかった |
| #3207 | 完了。SIGMAサウンド・タスク・子プロセス方式の検討書を作成 |
| #3213 | 完了。SIGMA Issue #9を投稿 |
| #3215 | 完了。0.15.4対応と、既存合成のCATCH拒否を再確認 |

#3153の1942送信落ちも未完了。直近の非フォーカス5分は全PCM受理/供給切れ0だが、過去の異常解消とはしていない。既存の利用者ログ`build/1942-profile/1942-live.log`は上書きしない。詳細[1942_PERFORMANCE.md](1942_PERFORMANCE.md)。

その他の残件は、音源カード切替の実聴取#3039、US配列等#2952、実機照合#2955、ゲーム等の実操作、Linux/macOS検証等。#2953/#2965は子の進捗が満了でも親は未完了。#2975は新しいmacOS PKGの実物・include配置を再照合する必要があり、古い「次版待ち」を固定して扱わない。段階7 #2804は段階6 #2803への依存が残る。全件の状態は最新tqueを正とする。

## Git・環境・証拠

- Windows作業先は`D:\home\source\forth\FM7emu`、main。今回の引継ぎ作成開始時はHEAD/origin/main/remote mainすべて`35dbbbccdb31d1dc5db75787d68ec2799d1df19e`、作業ツリーclean。今回の引継ぎ更新は未コミット。最新版AGENTS.mdのGit規則に従い、この依頼にcommit/pushの明示指示がないため実施しない。作成結果はtque #3216と私有スナップショットへ記録する。
- この会話中の`0421467`以後の追跡差分は文書だけ。製品ソースは変更していない。今回、ソース・ROM・指定ZIP・利用者ログ等の保護対象81ファイルを以前のSHA256一覧と再照合し、すべて一致した。ROM等をコピーして公開していない。
- `roms/`、`disks/`、`build/`はGit除外、追跡ファイルなし。今回の引継ぎ作成では製品コードを変えていないため全体試験は再実行していない。
- Linuxは11:36 JSTに接続・既存Sigma0.15.4を確認。指定repoはHEAD `ffbf65a4f0c6b011cf465e3ce38d88d5ead2bb7b`で既存の追跡差分と未追跡ファイルあり。Windowsと同じGit状態ではなく、上書き・リセット・一括同期しない。macOSの現在のHEAD/作業ツリー/実行体は再照合していない。
- 接続先と環境情報、Git/tque/保護対象照合のスナップショットは私有共有先`FM7emu/handoff-20261219T1136`。Windows共有の親は`C:\Users\n_fuk\Dropbox\.agent`、Linux/macOSは`~/Dropbox/.agent`。Linuxの表示認証は再起動で変わるため、旧XAUTHORITYをそのまま使わない。
- 0.15.4の証拠は`build/task-api-3215`と私有`FM7emu/task-api-3215-20261219`。旧TASK/PROC例は`build/task-api-3207`、音声履歴は`build/audio-gap-phases`、生成量は`build/audio-gap-samples-3201`。古いログを上書きせず新しい名前で採る。

## 作業ルールの要点

質問・検討と実装を分け、不明な仕様は先に確認する。開始時に番号・名前・終了予定を示し、進捗はauto。30分以上の見込みは子タスクへ分け、並行可能なものは[P]で分担する。tque更新はメインのみ。Queued follow-up inputsは禁止。

以前はタスクごとのcommit/pushが許可されていたが、最新のAGENTS.mdでは、その依頼の中で明示された場合だけ行う。以降は最新の指示を優先し、Git状態を確認する。タグ・リリースも明示依頼が必要。原本・ライセンスを保持し、ROM/ゲームをGitや公開Issueへ登録しない。追加Issueの判断と、実装に進む承認を混同しない。

## これ以前の経過（2026-12-18～19）

以下は各作業時点の記録。「対応待ち」「未コミット」「実行中」や当時の版/方式の推奨は、冒頭の最新まとめと現在の照合結果を優先して読む。

## SIGMA Issue9対応の実行確認（#3215、2026-12-19）

レモンから対応の連絡を受け、Issue #9のclosed/completedと対応コメントを確認した。現在のWindows/Linuxの既存Sigmaは0.15.4で、ROM不要のECHO/LOCAL/LOOPが3つとも投入0・成功状態3・終了0となった。以前のローカル/DO拒否は解消確認済み。

Windowsの既存SYNTH-TO入口はまだ-304。TASK-DENIEDで`FM-CARD-BATCH-READY?: CATCH at 1 (reached from FM-WORK)`を取得した。これは投入時の最初の拒否箇所で、CATCHだけを変えれば全体が動くという確認ではない。例外/資源処理をメインへ残す純計算kernel分離を再評価できるが、製品変更・音源並列化・性能検証は未着手。worker隔離/状態非継続/各上限は維持されている。

詳細はSIGMA_AUDIO_TASK_STUDY.mdの冒頭。証拠はbuild/task-api-3215と私有共有先FM7emu/task-api-3215-20261219。macOSは今回未検証。再確認#3215を記録後に完了し、親#3070/既存#3202は未完了を維持する。

## SIGMAへの機能要望投稿（#3213、2026-12-18）

レモンの「必要ならsigmaにissueを投稿して」により、[ForthSigma Issue #9](https://github.com/fukuyori/ForthSigma/issues/9)を投稿。既存Issue1～8に重複なし。ローカル変数・DO/LOOPを使う有限の純計算をTASK workerで扱うための機能要望であり、現行仕様に反したバグとはしていない。

ROM不要の最終再現コードをWindows/Linuxの0.15.3で実行し、ECHO受理/成功、LOCAL/LOOPは-304、終了0を確認。投稿後にOPENと本文一致を再取得して確認した。SIGMA側の対応・既存合成のタスク実行・性能改善は未確認。PCM等の資源所有とVM隔離は維持する要望。詳細はSIGMA_AUDIO_TASK_STUDY.md。製品やSIGMAのコード変更は行っていない。

## SIGMAサウンド・タスク機能の検討（#3207、2026-12-18）

レモンの新しい依頼に従い、SSG検査削減の実装へは進まず、SIGMA機能を使う対応を検討した。結論と根拠・未検証項目は[SIGMA_AUDIO_TASK_STUDY.md](SIGMA_AUDIO_TASK_STUDY.md)。使用中0.15.3で小プローブを行い、既存合成のTASK-SUBMIT投入は-304、worker状態はジョブ間で継続しないことを確認した。

最初の検証案は常駐する別SIGMAへの音源分離。PROC-*とTASK-WAIT-MANYのI/O待機で管理し、PCM出力はメインに残す。TASK workerとは別方式。ASCII4byteの往復・子の正常終了と回収だけを確認し、バイナリPCM・音源分離・性能改善は未検証。次の最小ゲートは有限バイナリ通信、同期版とのPCM/全状態一致、CPU側IRQ/読取り整合、3OSの全体性能と終了処理。これは検討結果であり、製品やSIGMAの実装変更は行っていない。

検討#3207は完了し、関連文書をcommit/push・リモート照合後にtqueへ記録する。親#3070と既存#3202の原因調査は未完了を維持。プローブは全て終了し、子Sigmaの残留なし。証拠はbuild/task-api-3207と私有共有先FM7emu/task-api-3207。ROM・ゲーム・生ログはGitへ登録しない。

## 同時負荷の追加計測終了（21:41 JST）

#3202は同じ診断と約1秒周期のCPU別/プロセス負荷監視で18000フレームを299.465718秒、キュー空/供給切れ/送信落ち0、正常終了。症状が出ず同時負荷との照合はできなかったため、#3202と親#3070は未完了。今回の全計測プロセスは終了済み。製品コードやOS設定は変更していない。

#3180・#3200・#3201は各計測目的を満たし、文書のcommit/push・リモート照合後にtqueへ完了を記録した。同一負荷でも処理時間が増える条件、関数の占有、キュー空1/消費側2となったrunの対応は未解明。SSGクロックの状態検査を閉区間で再利用する追加高速化案はFM_PERFORMANCE.mdへ記録したが、未実装・効果未測定。原因調査の継続と追加実装の優先順位をレモンへ確認する。

証拠はphases-20261218T2137.*と私有共有先FM7emu/audio-gap-phases。Linuxのソース/ROM60ファイル・診断コード・既存Git差分は前後一致。ROM・ゲーム・生データはGitへ登録しない。

## 音源生成量の照合（21:33 JST）

#3201で診断専用カウンターを追加し、18000フレームの全14374368サンプルが末尾生成、CPU区間内生成・SOUND-SYNC・MAIN-FM-SYNC有効分岐は0と確認した。299.565907秒、キュー空1・消費側供給切れ1・送信落ち0、正常終了。キュー空はframe17022で、起動直後に限った現象ではない。診断プロセスは終了済み。

#3201の生成量照合は完了。固定負荷でCPU・I/O等の実行と末尾の音源生成の合計が供給予算を上回る経路を確認した。ただし、同一負荷で時間が増える条件と各関数の占有は未特定のため親#3070は未完了。PCMの同値性試験や製品高速化は今回行っていない。Linuxのソース/ROM60ファイル・診断用コピー・既存Git差分は前後一致。詳細はFM_PERFORMANCE.md、証拠はbuild/audio-gap-samples-3201と私有共有先FM7emu/audio-gap-samples-3201。

## CPU時間の監視結果（21:25 JST）

#3200で同じ診断を5分再実行し、キュー空1・消費側供給切れ2・送信落ち0。キュー空を含む約1.000334秒でメインタスク実行時間は0.998415秒だった。この約1秒は実行がほぼ占めていたことを確認し、#3200の外側監視は完了。診断プロセスは終了済み。各フレームの待ち時間や一般的なCPU性能不足を証明したものではない。

CPU実行区間は音源同期を含むため、次はフレーム開始・スライス終了・送信前のSYNTH-INDEXから生成量を分ける。親#3070の原因特定・製品修正は未完了。Linuxソース/ROM・診断コード・既存Git差分は保持。詳細と観測上の限界はFM_PERFORMANCE.md、証拠はphases-20261218T2120.*。

## Linux起動後の追加計測（21:18 JST）

この節を以下の接続待ち記録より優先する。レモンからLinux終了中との説明と、その後の起動連絡を受けた。SSHと現在のXwayland認証を確認し、既存の診断コードで18000フレームを302.931239秒、供給切れ34・送信落ち0で完走した。診断プロセスは終了済み。

#3180の工程別履歴採取と偏りの分類は完了。発生直前の時間は音源同期を含むCPU実行区間と末尾合成から送信前までに偏り、PACE/PCM送信/工程間の時間は小さかった。演算とOS待ち、CPUと全音源処理の独立分離は未実施で、原因特定や製品修正は未完了。詳細はFM_PERFORMANCE.md。親#3070と新しい子#3200で外側から1秒周期のCPU実行時間等を記録し、発生条件を切り分ける。

最初33回はframe204～1373に集中し、最後は2637。その後の終了までは供給切れなし。Linuxのソース・ROM60ファイル、診断コード、既存Git差分は前後一致した。Linux本体はWindowsと異なるGit状態で、その既存変更は保持する。証拠はbuild/audio-gap-phases/phases-20261218T2113.*と私有共有先FM7emu/audio-gap-phases。全体試験や製品コード修正は行っていない。

## 再開後の確認（20:47 JSTまで）

この節を以下の19:53時点の記録より優先する。現行tqueのタイトル・親・状態を再取得して照合した。

- #3180はLinux機へのSSH接続がタイムアウトし、TCP接続失敗・Ping到達不能も確認。今回のLinux追加計測は開始していない。電源や接続先変更の有無はレモンへの確認が必要。診断コードは既存のまま保持。
- #3153はWindowsで18000フレームを完走。区間計測合計299.468046秒、全14378675サンプル受理、部分受理不足・キュー上限破棄・送信落ち・キュー空・供給切れは0。computer-useの前面化が拒否され、全区間非フォーカス・開始キー操作なし。過去の異常が解消したとは扱わず未完了を維持。測定プロセスは終了済み。
- #2953は候補別の到達範囲・次の確認・FDC追加機能判断をGAME_COMPATIBILITY.mdへ整理。Wizardryの複製作成、Hydlide IIのタイトル以後等が未検証で、親は未完了。
- #2965は既存の自動・保存試験と実キー・設定画面操作を分けてPLATFORM_TESTS.mdへ記録。実操作の証拠不足が残るため親は未完了。
- 製品コードの修正はない。ソース・ROM・指定ZIP・利用者の既存実操作ログを含む81ファイルは、今回の計測前後SHA256一致。記録は既存の未コミット5文書とPLATFORM_TESTS.mdを対象とし、再開時の許可に従ってGitへ反映する。コミットSHAとリモート照合結果はtqueへ記録する。ROM・ゲーム・生ログは登録しない。

証拠はbuild/audio-3153-nextと私有共有先FM7emu/resume-20261218T2041。次はLinux接続の復旧後に#3180を再開する。US配列の古い確認窓も終了済みで、実キー確認時には新しく起動する。

## 最初に読む内容

レモンの依頼により引継ぎを整理した。以下を現在の状態とし、後半の過去記録にある「実行中」「確認待ち」「未コミット」などは当時の状態として読む。担当名はロク、利用者はレモン。タスク番号は変わることがあるため、再開時にtqueのタイトル・親・状態を再取得する。

現在、計測はすべて終了している。US配列の黒い確認窓も終了済みで、そのまま操作を依頼しない。次回は確認窓の再起動が必要。新しいエミュレーター修正は今回行っていない。

## 確定した方針

- ちらつき対策の実装より、既存の残タスクを優先する。残像フィルターは候補を説明しただけで、実装依頼・実装はない。FM-7実機自体の速度が原因と確定したわけでもない。
- #3039の単音・和音の音量バランスは、レモンの「OK」により現状維持で確定。単音だけの増幅・全体ゲイン変更は行わない。カード切替の実聴取は別の残件で、音量承認だけで完了にしない。
- 48kHzと既存の音源出力を維持し、キュー閾値や音量を変えて検出を隠さない。
- 質問と修正を分ける。重大な仕様不明点を推測で補わない。Queued follow-up inputsは禁止。
- 実行可能な作業は継続する。実行中の案内はプロセスの実在を確認する。進捗はautoで、tque更新・完了操作はメインだけが行う。
- 再開時のレモンの明示指示で、タスクごとのコミット・プッシュは許可済み。検証・リモート照合後にメインがtqueへ記録する。タグ・リリースは別途依頼が必要。後半の「依頼なし」「コミットなし」は各作業時点の記録。

## 再開前のGitと変更範囲（19:53 JST時点）

Windows作業先は `D:\home\source\forth\FM7emu`、ブランチは`main`。HEAD・origin/main・GitHubのmainを再照合し、すべて`0421467e70463635be6deb19a0c8da179df174c0`で一致した。

未コミットの変更は次の5文書だけ。今回の調査・方針・引継ぎの記録であり、製品ソースの変更はない。

- `docs/HANDOFF.md`
- `docs/FM_PERFORMANCE.md`
- `docs/1942_PERFORMANCE.md`
- `docs/FM_SOUND.md`
- `docs/GAME_COMPATIBILITY.md`

製品ソースは調査開始時のSHA256一覧と一致し、確認対象の元ROM・ZIPもSHA256一致。`roms/`・`disks/`・`build/`に追跡ファイルがないこととGit除外を確認した。ROM・ゲームはGitへ追加しない。今回、Linux/macOSのGit HEADや作業ツリーは再照合しておらず、Windowsと同じGit状態とは扱わない。

## この区間で完了した作業

| タスク | 結果と限界 |
|---|---|
| #3038 FM Sound Editor起動調査 | 同梱V3.3L10の起動セクターと停止経路が既存V3.3と一致。既承認のV3.3対象外方針で終了。修正済み・アプリ本編互換性確認済みではない。 |
| #3161 供給切れと出力の同時計測 | 自然発生18例で受理PCMとPipeWireのエミュレーター出力を照合。各100msの復旧用無音を含む約101～111msの無音を確認。実スピーカーの音響測定ではない。 |
| #3172 軽量5分再生 | 測定18000フレーム、299.780980秒、供給切れ3/送信落ち0。重い診断だけが原因ではないことを確認。 |
| #3174 直前32回の履歴 | 同じく5分で供給切れ4/送信落ち0。直前31間隔の平均17.246～18.211msで、必要な約16.637msを上回る間隔が重なりキューが0になる例を確認。主因の工程は未特定。 |

詳細は[FM_PERFORMANCE.md](FM_PERFORMANCE.md)と[GAME_COMPATIBILITY.md](GAME_COMPATIBILITY.md)。診断の負荷は再現条件へ影響する。重い診断の頻度を通常製品の頻度と同一視しない。

## 再開時の実行可能な調査

### #3180 / 親#3070：Linux音声の供給遅れ

最後の工程別計測は正常終了。18000測定フレームを299.465172秒、供給切れ0・送信落ち0で実行したが、症状が出ず工程別の発生直前履歴は採れなかった。#3180は未完了。過去の供給切れが解消したという結論にはしない。

次は、既存の`build/audio-gap-phases/`の診断を使い、同じ音源条件で再現時の履歴を採取する。毎フレームの追加PCM状態照会やPCM複写は入れず、途中出力は終了時へまとめる。CPU、現在フレームの合成開始から送信直前まで、前フレームのSHOW/PACE/PCM送信時間を分けて読む。200ms遅延を使った短い確認は合格済み。診断専用ソースをそのまま製品ソースへコピーしない。

Linuxの配置先は`~/Dropbox/.agent/FM7emu/audio-gap-phases`。通常実行は同ディレクトリで次の形。

```sh
/path/to/sigma phases.fs 18000 > phases-next.log 2>&1
```

実際のSigma実行パスと直近のDISPLAY/認証パスは私有共有先`FM7emu/handoff-20261218/context.json`へ記録した。GUI環境の認証パスはログイン状態で変わるため、再開時に存在と現在のXwaylandを確認する。原ROMの既存リンクを維持し、コピー・公開しない。終了後にログを回収してtqueへ記録する。不再現だけで原因特定タスクを完了にしない。

### #3153 / 親#3139：Windowsの1942送信落ち

前面表示とxの開始操作を含む3600フレーム追試は、全2884517サンプル受理・送信落ち0。初回ゲームパッド取得を含む区間のみ供給切れ1、以後の前面3区間は0。以前の継続送信落ちは原因未特定で、異常ログを保存したまま追跡する。今回の操作を連続した操縦・射撃の検証としない。

証拠は`build/audio-3153/`。既存の`build/1942-profile/1942-live.log`は利用者の実操作ログなので上書きしない。画面の更新要求IDを実描画回数と読み替えない。実機または独立基準との比較は#3155、実際の遅い場面の再現は#3142に残る。[1942_PERFORMANCE.md](1942_PERFORMANCE.md)参照。

## レモンの操作・情報が必要な項目

### #2964：US配列の実キー確認

Windowsにはjaとen-US（0409:00000409）が登録済み。ただし登録済みという事実と対象窓の実入力は分ける。既存のnativeキー試験には模擬スキャン差替があり、物理キーボードの合格とは扱わない。

観測コード`build/us-2964/observe.fs`は、実際のSCAN-HELD?、INKEY、HOST-KEYS-READを使い、押下を模擬状態へ差し替えていない。自動操作ではHOSTCHAR64/266だけを採取し、押下状態の変化・FMコードは採れなかった。ログ末尾はOBS-ENDで、現在は窓が終了している。利用者の実キー確認結果はまだ採取できていない。

レモンが操作できる時点で、rootから新しいログ名へ出力して起動し直す。

```powershell
sigma build/us-2964/observe.fs *> build/us-2964/observe-next.log
```

黒い`FORTH/Sigma graphics`窓を選び、Shift＋2とF1をそれぞれ約1秒押す操作を依頼済み。文字は表示せずログへ記録する。期待するFMコードはShift＋2が34（$22）、F1が257（$101）。窓は10分で自動終了するため、古い窓へ操作を依頼しない。この2項目の後も、数字・他の記号・GRAPH/カナ・BREAK/リセット/設定画面など、タスク全体の確認を続ける。

### その他の確認待ち・依存待ち

| 項目 | 現在の扱い |
|---|---|
| #3039 | 音量の現状維持は承認済み。カード切替の実聴取は別の残件。 |
| #2967 | FM-7本体・録音・測定環境の利用可否が回答待ち。#3018/#3025/#3026/#3027の資料・実信号照合と混同しない。 |
| #2975 | GitHub latestはv0.15.3、macOS PKGも旧アセットのまま、Sigma Issue8はOPENと再確認。次版公開待ち。ソースからコピーした回避策をPKG単体の修正確認としない。 |
| #3077/#2993/#3013/#3001/#2999/#3006 | テンキージョイスティック、ゲーム/デモ/T77/高速ロードの実操作確認が残る。 |
| #2962/#2963 | Windows IMEと高DPIの環境別検証が残る。 |
| #2953/#2965 | 子タスクから計算される進捗が満了でも、親は未完了。完了条件と証拠を照合してから整理する。 |
| #2804/#2959/#2960/#2961 | 段階7は段階6依存で停止。文書整理、バージョン更新一覧、配布ビルド/署名付きInno Setupスクリプトは残件。今回の検索ではversion-update-checklistやrelease/installer用ファイルは見つかっていない。 |

この表は全質問の解決や全残件の網羅確認を完了したという意味ではない。現行一覧は`tque ls -r 1872 --tree`を正とし、実行可能なものを確認待ちと分けて進める。

## 証拠と引継ぎ時の確認

- 私有データ共有先：Windowsは`C:\Users\n_fuk\Dropbox\.agent\FM7emu`、Linux/macOSは`~/Dropbox/.agent/FM7emu`。今回の証拠は`editor-3038`、`audio-3153`、`audio-3161`、`audio-3172`、`audio-gap-history`、`audio-gap-phases`。
- 引継ぎ用のGit/原資産/ソース照合と残タスクのスナップショットは私有共有先`handoff-20261218`へ保存。メモリー本体は変更していない。
- 検証は文書の差分確認、製品ソース/原資産ハッシュ照合、Git追跡対象とリモートSHAの照合。製品コードを変えていないため、今回の引継ぎ作成では全体試験を再実行していない。

## これ以前の記録

以下は各時点の記録。現在の状態は上の引継ぎと再取得したtque/Gitの結果を優先する。

## 残タスク優先で再開（2026-12-18）

レモンの指示でちらつき対策より既存の残タスクを優先する。#3038はディスク内V3.3L10文字列、既存V3.3L10との起動セクター一致・同一停止経路を確認。既承認のV3.3対象外方針に従って終了した。修正完了ではなく対象外としての終了。アプリ本編の互換性は未判定。#3070は通常60秒でキュー空/送信落ち0、通常30秒で消費側供給切れも0、意図的150ms遅延の30秒で供給切れ1/送信落ち0を確認。別runの自然発生したキュー空は原因未特定のため継続する。PCM-UNDERRUNS未提供という以前の記録はAUDIO語彙の検索漏れと分かり訂正した。詳細FM_PERFORMANCE.md。今回コミット・プッシュの依頼なし。

## 音声の追加計測（#3161）

Linuxの診断用コピーで自然発生の供給切れを3600フレーム各11回/3回再現し、受理PCMの100ms無音補充区間と一致した。詳しい採取を外した1800フレームと同一プロセスでの記録あり/なし交互比較は供給切れ0。通常製品の全原因と断定せず、実出力収録を含め#3161は継続する。診断CSVの0行保存の失敗を?DOに直し、短い再実行で修正確認した。製品コードは変更なし。詳細FM_PERFORMANCE.md。Windows #3153も3600フレームを追試し、前面化・xの開始操作を含む条件で送信落ち0/全2884517サンプル受理を確認した。初回ゲームパッド取得を含む区間のみ供給切れ1、以後の前面3区間は0。以前の継続送信落ちは原因未特定で継続する。レモンの追加OKにより#3039の音量バランスは現状維持で確定した。音量方針の判断待ちは解消。カード切替の実聴取は別の残件として保持し、#3161など実行可能な調査を継続する。

## 同時計測完了と軽量計測（#3161/#3172）

#3161の出力収録を実施し、受理PCMの100ms無音18区間すべてをPipeWireのエミュレーター出力上でも照合した。実スピーカーの音響測定ではない。全フレーム記録あり/なしの交互比較では、なしの3区間は供給切れ0、ありは2/0/0。診断負荷も条件へ影響するため、#3161は同時計測完了として閉じ、通常動作の発生条件は親#3070と新しい#3172で軽量計測を行う。音量は現状維持の承認済み。詳しい値と証拠はFM_PERFORMANCE.md。

## 軽量5分再生の完了（#3172）

18000測定フレームを299.780980秒で実行し、供給切れ3/送信落ち0を確認した。詳細診断だけが原因ではない。#3172を完了し、#3174で測定中の出力を省いて直前32回の履歴を採取する。主因の特定や製品修正を完了した意味ではない。証拠は私有FM7emu/audio-3172。

## 直前履歴の確認（#3174）

ログ出力を終了時へまとめた5分計測でも供給切れ4/送信落ち0。直前31間隔の平均17.246～18.211msでキューが徐々に0になる例を得た。単発の大停止だけではない。#3174は完了し、#3180でCPU/音源/SHOW/PACE/PCM送信を分ける。US配列#2964は自動操作のHOSTCHAR64/266を確認したが押下状態の変化を採取できていない。模擬試験を実キー合格と扱わず、build/us-2964/observe.fsの実キー確認をレモンへ依頼する。

## Git反映の記録（2026-12-18、#3156）

レモンのコミット・プッシュの明示依頼により、検証済みのゲームパッド・テンキー入力を`e4c578cdbe3611a3b4f3eb2b42c755ef16c0be04`としてコミットした。1942の調査記録と描画カウンターの説明訂正は、本節を含む別コミットにまとめた。GitHubのorigin/mainへの反映確認と最終SHAはtqueの#3156に記録する。ROM・ゲーム・診断の生データはGitへ登録しない。

## 1942の再確認（2026-12-18 17:37以降）

実操作ログ2回分を受領し#3152を完了。最新は1134×862で8337frames、guest138.702669秒/raw138.989060秒、初回以後の最大処理時間13.603ms、超過/送信落ち0。CPU・音源処理は時間モデルに追従するが、実機速度や表示の滑らかさの証明ではない。

前のWINDOW-FRAMESの説明を訂正した。painted-throughは最後の要求IDで実描画回数ではなく、途中の要求が集約されても最終一致し得る。追加計測#3154ではゲーム領域のインデックス画像変化は約20～30回/秒だった。これは論理FPSや実機の正常速度とは扱わず、#3155で比較を続ける。レモンの「遅い」が進行速度かコマ送りかを確認して次の対象を決める。製品ソース・原ROM/ZIPは保持し、修正には着手していない。詳細[1942_PERFORMANCE.md](1942_PERFORMANCE.md)。一過性音声送信落ち#3153も、今回のユーザーログでは0だった事実と分けて保持する。

## 1942の速度調査（2026-12-18、#3139）

レモンがゲームパッド実操作OKを報告し#3090を完了。続く速度不足の疑いについて、指定1942 ZIPでWindows調査を実施した。待機なしの窓表示600 framesはゲーム内9.9822秒を6.270363秒、実PCMと待機を含む条件や前面の実窓でも約実時間で進み、この区間の持続的な低速は再現していない。初回ゲームパッド取得277842µsは確認したが、継続的な低速の原因とは扱わない。

実際に遅くなる場面のログを#3152でレモンに依頼する。起動コマンドは .\build\1942-profile\run-live.ps1、F12で終了後に同フォルダーの1942-live.logをメインが読む。前面診断の一過性音声送信落ちは#3153で別途追跡する。元製品と追加の送信内訳付き追試は送信落ち0で、原因を断定していない。詳細[1942_PERFORMANCE.md](1942_PERFORMANCE.md)。ROM・ZIP・製品ソースを保持し、修正・コミット・プッシュは行っていない。

## PCゲームパッド対応（2026-12-18、#3085～#3087）

#3076でレモンが案1を選び、Ctrl＋F1→「ゲームパッド設定…」から機器を選んでボタン1/2を押して登録する方式を実装した。2端子、保存・復元、切断時の解除、登録取消しに対応する。3OS各43ファイル3525項目合格、スキップなし。実API・ウィンドウ確認9項目と既存テンキーの実ウィンドウ9項目も各OSで合格。実APIの機器数はWindows1、Linux0、macOS0、APIエラーは各0。物理押下の結果ではなく、実操作は#3090へ登録した。詳細[GAMEPAD.md](GAMEPAD.md)、証拠は私有共有先FM7emu/gamepad-3085。

この検証時点では、指定3OSリポジトリのソース・文書を一致させ、原ROM・ディスクを保持した。検証は各OSともHEADが`ffbf65a4f0c6b011cf465e3ce38d88d5ead2bb7b`の作業ツリーで行い、検証した入力実装を上段のコミットへ反映した。

レモンの「ゲームパッドは問題ない」という報告を#3090で受領済み。個別の再接続・再起動の実測ログまで提供されたという意味ではない。既存#3077のテンキー実操作は確認事項として保持する。#3152の速度ログ取得は完了し、速度・表示周期の調査は#3139/#3155で継続する。#3041の48kHz改善結果は維持し、一過性キュー空検出#3070、聴取#3039、実機環境#2967も保持する。

以降は過去時点の記録を含む。現在の状態は本節とtqueを正とする。

## 最新指示と聴取結果（2026-12-18 11:43 JST）

レモンがタスクごとの検証後コミット・プッシュを今回明示許可した。リモート確認後にtqueへ記録し、レモンの確認が必要な項目に到達するまで継続する。この許可は、以下の過去時点の「今回は許可なし」という記録を更新する。タグ・リリースは対象外。

#3039の実聴取は「最初の単音は小さい、最後の和音の音量はよい、歪みはない」。音量調整の要否は未決定。カード切替の手動確認まで報告されたとは扱わない。#3041は音量・音程・サンプル列を維持した速度改善を進める。#3042はFM計算、#3043は48kHz更新・取得の重複処理を担当する。

## FM音源カードの現在地（#2956、2026-12-18）

FM3声・独立カードSSG3声、FD15/16接続、タイマーIRQ、48kHz混合、既定有効/`--no-fm`/`--fm`を実装した。レモンの選択「1」を反映済み。3OSの全37ファイル3268項目と生成PCM一致が合格。ライセンス表示を保持し、表示内容が変わらない場合の展開再利用と音源内部の最適化を加えた。詳細・測定条件は[FM_SOUND.md](FM_SOUND.md)。

Linuxの連続表示・発音は20.120秒、音声バッファ切れ94回を記録し、#3040で切分けを実施した。表示・デバイス出力なしでも18.696秒、音源合成だけで15.465秒かかるため、主な不足は音源合成側の処理時間。速度改善は#3041へ登録した。利用者確認が必要な項目は#3039の実聴取。`sigma tools/fm-sound-check.fs`で生成する`build/fm-card-check.wav`を再生し、音量と歪みを確認する。ホストジョイスティック#2957は別作業で、テンキーは数字入力のまま。FM Sound EditorのCPUエラーはFM有無どちらでも再現し#3038へ登録、Ysタイトル区間はFM書込がなく演奏確認には数えない。

ソース証拠は私有共有先`FM7emu/fm-card-2956`。各OSのHEADは8213078d244ab223c8e17759b55823c87e13eff4。コミット・プッシュの依頼は今回ないため行わず、既存変更を保った状態でソースと文書を3OSへ同期する。ROM・ゲーム原本は保持しGitへ登録しない。

## 現在の確認結果と次の作業

- 最新の作業指示（2026-12-18、今回提示されたAGENTS.md）: コミット・タグ・プッシュは、その依頼で明示された場合のみ行う。以前のタスクごとの包括許可より、この最新指示を優先する。Git状態を確認し、依頼がないコミット・プッシュは行わない。

### レモンと確認した方針（2026-12-18承認）

引継ぎの5項目について概要・選択肢・理由・推奨案を提示し、レモンの「OK」で次の方針を確認した。タスク登録だけで方針確認済みと扱わない。

| 確認項目 | 承認された方針 | 対応タスク |
|---|---|---|
| 音量 | 既存PSG・BEEPの音量調査をFM音源追加より先に進める | #2951 |
| IME・高DPI・US配列・Linux/macOS | 各環境の準備を先行し、使える環境から検証する。未検証の記述だけで残さない | #2952、#2962～#2966 |
| READ/WRITE TRACK・FORMAT・特殊形式 | 対象ゲームの要求と実行ログを根拠に、必要な実装範囲を決める | #2953 |
| FDC拡張IRQ・回転位置 | 資料照合を先行し、現行実装との差とソフトへの影響から対応を決める | #2954 |
| 実機仕様との照合 | 資料調査を先行し、実機測定が必要な項目は利用可能な環境を確認して段階6の完了条件を決める | #2955、#2967 |

実施順は「既存音源の調査→FM音源追加」「対象ゲームと資料の調査→追加機能の範囲決定→実装・統合検証」「各OSの環境準備→利用可能な環境から検証」。開始日・期限は未設定で、日付によるスケジュールが確定したわけではない。

実機比較に使えるFM-7本体・録音・測定環境の有無は質問済みで回答待ち（#2967）。5項目の方針承認は実機環境が利用可能という回答ではない。前回までの「未回答なし」という記録とは時点を区別する。

### 最新のタスク状態

- レモンが推奨案に「すすめて」と回答し、#3019で内蔵FDCのマスク付きIRQ/最寄りID選択/探索前E待ちを実装。#3028 IRQ、#3029回転、#3030試験へ分担。新50件、全体3OS各33files3201件skipなし合格。別の実CPU IRQ→FD03取得→FD18解除→RTI復帰3件も3OS合格。旧srcで新試験は21pass/29failとなり差を検出。ゲーム2本各3000framesは3OS error0、修正前/OS間のタイトルPNG一致、元資産保持。WizardryはE待ち順修正でポーリング/RAM状態が変化したが画面保持、Hydlideは状態も一致。ソースZIP7a9846d2660101b81631796ef37989c7b1ef43da1c2b111a3fcc9cff5b67e615、証拠private FM7emu/fdc-fix-3019。HEAD8213078、commit/pushなし。詳細FDC_REVIEW.md。#3018メーカー図/型番照合とゲーム本編#2958は別。
- 次の準備#3031で指定済みPC8801emuのFM/SSG等14filesと必要time計算を調査。ymfm BSD-3-Clauseと独自MIT通知、独立context方式、本体PSGとの分離を確認。カード資料を取得し実装分割と検証範囲を[FM_CARD_PREP.md](FM_CARD_PREP.md)へ記録。通常起動のカード有無は#3032でレモン判断待ち。推奨はカードあり/--no-fmで外す案、代案は既定なし/--fmで有効。CLI名は提案で未実装。本体実装はまだ開始せず、テンキー数字入力は既定維持する。

- #3020テンキー修正報告へレモンが「OK。次を進めて」と回答し、#3021を利用者確認OKとして完了。個々のNum Lock/各モードの実測ログを受領したという意味ではない。
- 次の#2955資料照合を#3022ブザー/#3023メモリー・割込/#3024エンベロープへ分担。PSGポートなしをGIメーカー資料、クロック1228800Hzを仕様式と公開回路で照合。サブD400～D7FFの16byteミラーと20ms NMIは回路図で現行一致、推測だけの根拠を更新。GIエンベロープ本文と図の相違を記録し、図・式とYM資料に整合する256EP周期は維持。本体未変更。ブザー内部仕様/極性/1200Hz205msは#3025、実機音源波形は#3026、実機の固定FE00報告と現行の書換可能リセットベクターの差は#3027で照合。実機環境#2967は回答待ち。#3018では出版社調査の内蔵MFDカード回路でD4許可/resetmaskのIRQ配線を追加確認、メーカー保証図/型番刻印までは確認していない。詳細[HARDWARE_REVIEW.md](HARDWARE_REVIEW.md)。

- #3020でテンキーの割り当て漏れを修正。0～9/四則/小数点/Enterと対応機種の＝/コンマを追加し、実機資料に沿ったGRAPH文字を反映。Shift/カナは数字を維持、Num Lockによる切替はしない。新試験446件を含む3OS各31files3151件合格、skipなし。別の実ROM模擬入力5件も各OS合格し、テンキー式の計算80235を確認。3OS指定repoへ同じソースを反映、原ROM/ディスク/ZIP保持。実キー/Num Lock確認は#3021、ジョイスティック代用#2957とは別。証拠private FM7emu/keypad-3020、source ZIP4a2d035af94991249e1d2c48f48a9b6b64d63e114a4bef6ad3d463c989040c53。HEAD8213078の未commit変更でcommit/pushなし。

- #2954の資料調査#3016・人工再現#3017を完了。MB22603外付けではIRQが通らず、MB22407内蔵ではFD02 D4で許可するというカード差を二次資料とYS実装で確認。MB22407一次回路図/実信号の照合は#3018で追跡する。回転位置を無視した先頭ID選択と、E待ちを探索後に足す問題を人工D77で再現した。推奨はMB22407のマスク付きIRQと、READ ADDRESS/READ/WRITE共通の次ID選択・探索前E待ちへの修正。60000cyclesの長さは保持。#3019はレモンの方針確認・修正指示待ちで本体未変更。Wizardry/Hydlide II各3000framesはerror0、FD02=05のみでFDC IRQ許可なし。ゲーム全体の無影響は断定しない。詳細[FDC_REVIEW.md](FDC_REVIEW.md)。

- #3014でウィンドウ変更時も既存の表示比8:5を保つよう修正。640×200の内部画像を表示用640×400へ行複製し、FIT-ASPECTで中央配置/余白を使う。内部VRAM/PNGは640×200を維持し、PNG保存後のSHOWも表示キャンバスへ戻す。
- #3015の表示試験34件と全体30files2705件が3OSで合格、skipなし。native client1200×500→画像(200,0,800,500)、500×900→(0,294,500,312)、標準/scale2/scale3も8:5。旧版はclient全面へ引き伸ばされていた。Windows/Linux/macの各指定repoへ反映、既存ROM/ディスク/ZIP SHA保持。HEAD8213078の未commit変更でcommit/pushなし。sourceZIPf2a4250f8ea66451d406b266faf211f9410ef7f8d955889ffd2e2bdd605c49f6、証拠private FM7emu/aspect-3014、詳細PLATFORM_TESTS.md。

- レモンがFM7 Demo ZIPの途中からの表示乱れを報告。#3007再現/#3008仕様照合で、スクロール初発14966frame後に乱れが増えることを確認。通常/高速native18000frameの画面PNG・RAM/VRAM CRC・CPU/テープ状態が一致した。CPU側VRAMアクセスはオフセット未適用で、表示側だけ加算していた。build限定仮接続で8000frameの画像は一致、18000frameは文字断片/斜線の混在から対称なX状パターンへ改善。人工境界でもCPU変換欠落を確認。詳細GAME_COMPATIBILITY.md、私有証拠FM7emu/demo-display-3000。
- その後レモンが「修正して」と承認し、#3009の本体修正を実施。#3010コア/#3011試験/#3012統合に分担。CPU側plane内offset加算/16KiB折返し、D40E/F再map、境界pageだけIOと連続領域directRAMを実装し、gate/multipage/resetを保持した。新試験29件は全合格、旧src版では同じ試験が8pass21failだった。
- 修正後3OS各29files2671件、skipなし合格。8000/18000frameの本体PNGは期待画像とSHA一致、Windows native18000frameも一致。Linux/macOS native5frame起動終了0。VRAMバス合成試験の対比較ではoffset0のdirectは同程度、境界IO条件は約3.5～8.2%増。参考の実BASIC読込は8.247→7.651秒(各1回、他検証並走)。詳細GAME_COMPATIBILITY.md。既存私有ROM/ディスク/ZIP SHA保持、3OS指定repoへ反映済み、HEAD8213078の未commit変更として保持しcommit/pushなし。source ZIP03a01cc78b15e6dcfbfbc83fda6fda29900f60966d186371fc85da078dc6c79a、証拠private FM7emu/scroll-fix-3009。
- 報告の乱れに対応する表示の補正は確認した。デモ全体の後続場面・実操作・聴取は#3013でレモン確認待ち。3OSのbuild/fm7-demo-check.zipに元ZIPと同一の確認用コピーを用意済み。起動/確認手順MANUAL_TEST.md。正常デモ全体・実機との一致までは断定しない。

- #3002でT77高速読込を追加。#3003制御、#3004試験/計測、#3005設定/3OS統合に分担した。既定ON、--tape-realtimeでOFF、--tape-fastでON、CtrlF1のテープ欄から切替。CPUと信号の相対時間を維持し、実際に入力を読んだframeのみホスト待ちを省き描画を約30Hzに抑える。加速中はPCMを閉じ、入力停止/モーターOFF/EOF/設定OFFで通常速度と音声へ戻す。時刻基準を取り直し、設定画面/リセット/終了でも加速を残さない。ヘッドレスは従来どおり待ちなし。
- 高速追加後3OS各28files2642件合格、実PCM5件、focus/keys注入によるnative F12/RESET応答も合格。自作BASIC実測はWindows15.768→7.611秒(約2.07倍)、Linux15.768→8.818秒(約1.79倍)、macOS15.879→4.327秒(約3.67倍)。各条件1回の値。全条件947frames/31510478cycles/テープ位置25866/RAM69741479/VRAM6DE1BA9B一致。原ROM/ディスク/ZIPを保持し、同じソースを3OS指定repoに適用済み。証拠private FM7emu/fast-tape-3002、仕様/表はTAPES.md。
- 高速読込の実操作・聴取は#3006でレモン確認待ち。以前のT77操作#2999と各ゲーム#3000/#3001も保持する。画像で切れていたテープ選択/巻戻しボタンは短い文言へ変更し、Tkで文字幅がボタン内に収まることを検証した。最新AGENTS.mdに従いコミット/プッシュなし、HEAD8213078の未コミット変更として保持する。

- レモンがT77読込専用の提案に「すすめて」と回答し、#2994で対応した。#2995コア、#2996画面/CLI、#2997試験、#2998実ROM/3OS検証に分割。T77/ZIP内T77、複数選択、交換・取出し・巻戻し、FD00/FD02の信号再生を実装。モーターと媒体を独立させ、読込待ち中の挿入を維持し、リセット前までの経過時間を位置へ反映してから停止する。録音/保存なし。
- T77の最終試験は3OS各27files2619件合格、スキップなし。自作BASICのSAVE信号から作ったT77とZIPでRUN80235、媒体なしの読込待ち後の挿入、SAVEM/LOADMによる自作機械語の実行を確認した。3OSでテープZIP付きnative5frame mute終了0、既存ROM/ディスク/ZIPのSHA保持。同じ変更をLinux/macOSの指定repoにも適用し、未コミットの作業ツリーに保持した。HEADは3OSとも8213078。最新AGENTS.mdに従いコミット/プッシュなし。私有証拠FM7emu/tape-2994、仕様TAPES.md、OS別結果PLATFORM_TESTS.md。
- T77画面の実操作・使い勝手は#2999でレモン確認待ち。起動用build/tb-rom-generated.zipは3OSの試験で生成済み。具体的な確認手順はMANUAL_TEST.md。WindowsのFM7デモT77はRUNから図形/文字の表示まで進んだが、描画の正確性・操作・聴取は#3000で照合する。下記の古い「カセット対象外」は今回の読込専用追加より前の記録として扱う。
- Lode RunnerのT77はLOADMではBad File Mode、RUNからLoadingを経て26000framesでCOMMAND>画面まで進んだ。位置2040434/2258856bytes、motor0、mainPC AF4A、終了0。ソフト側の停止であり本編開始の操作は未特定。#3001に正常な起動手順/入力ログの確認を登録した。T77読込の合格と各ゲーム本編の互換性を混同しない。

- #2992で開始画面後も実行し、累計5640framesでSpaceを再送、600frames後に地平線・照準・計器のある本編画面を確認した。FDC156commands/30960reads/error0、終了0。メニュー1→Return→タイトルSpace→開始画面後Spaceが確認できた手順。操縦・射撃のキーと聴取・速度の確認は残る。最短の入力受付時点は測定していない。

- #2991ではWindowsの本体8213078でGame Pack 1の番号1→ReturnによりTHE EMERGENCYのタイトル、SpaceによりSCENE 1のSTART画面まで確認した。累計3720frames、FDC156commands/30960reads/error0、終了0、元ZIPのSHA256一致。本編の操作・速度・音声と、Linux/macOSでの番号選択後は別の確認として残す。詳細はGAME_COMPATIBILITY.md。今回提示されたAGENTS.mdの明示依頼限定ルールに従い、この記録のコミット・プッシュは行わない。

- 次の調査#2977でGame Pack 1の白い文字枠の原因を特定した。FD22/23が未実装のためFFを返し、漢字ROMから取得すべき61文字分を白い矩形として転送していた。診断フックだけで手元kanji.romを接続するとメニューの英字と日本語が読めた。FDCはRESTORE/SEEK/READ SECTOR計61回、error0。CPU停止ではなくINKEY先読み29793回の入力待ちに対応する。詳細はGAME_COMPATIBILITY.md。
- その後レモンが1を選び、任意漢字ROM対応#2987を承認した。#2988読込/I/O、#2989新試験、#2990統合に分けて実装。kanji.romは128KiB・CRC原本62402AC9/7032 3EBFCFA4を照合し、ない場合は通常起動を継続。不正なROMは拒否。FD20/21アドレスとFD22/23データを接続し、リセットでアドレスだけを0へ戻す。ROM・ゲーム・画像はGit除外。ゲーム本編の操作・音声の確認は継続する。
- 漢字ROM対応は3OS各24files2555件が合格し、ROMなし/原本/7032の切替とBASIC計算を確認。GamePackメニューの本体PNGは3OSとも仮接続の期待画像とSHA256一致。Linux/macOSの指定repoに存在しなかったkanji.romを新規コピーし、既存資産を保持した。各repoのbuild/gamepack1-check.zipを起動確認用に用意済み。証拠は私有共有先FM7emu/kanji-2987、設定とCRCはROMS.md、ゲーム状態はGAME_COMPATIBILITY.md、OS別結果はPLATFORM_TESTS.md。

- レモンがZIP画面の操作を確認して「確認OK」と報告したため、#2983とZIP対応親#2978を完了として整理する。
- 続く明示依頼#2984でCtrl＋F2の設定画面割り当てを削除し、Ctrl＋F1に統一した。ホスト側の押下状態を単一キーへ変更、Tkバインド・CLIヘルプ・現行文書も更新。3OSでキー入力95件・画面連携34件・ZIP画面連携16件の計145件とTkの割り当て・ヘルプ表示を確認した。通常のPF2入力は維持する。ZIP全体2528件の再実行とは区別する。

### これまでの作業経過

- ZIP実操作確認#2983の案内で例示名disks/system.zipをそのまま実行できるように提示してしまい、レモンから-514の報告があった。例示名と明示して案内を訂正し、3OSの各指定repoのbuildへ起動可能なfbasic-zip-ui-check.zip（1ファイル）とfbasic-zip-ui-many.zip（2ファイル）を用意した。コピーのハッシュを照合し、1ファイルZIPでBASIC起動・計算結果38259まで3OSで確認した。実行コマンドと質問への回答2/2はMANUAL_TEST.mdへ記載。ZIPは私有の試験用コピーなのでGit除外。画面の実操作確認は引き続きレモン待ち。

- ZIP対応#2978を実装。レモンが方式1を選択したため、ZIP内のD77/D88が1つなら自動、複数なら一覧選択とし、書き込み許可時に新規D77/D88保存先を一度選んで以後そこへ自動保存する。元ZIPは変更しない。CLIは--disk0/1 FILEでZIPを指定、複数候補は--member0/1 N、連結内部は従来の--image0/1 N。既存保存先への上書きは拒否する。
- #2979コア、#2980Tcl画面、#2981自動試験、#2982接続・統合を分担し、tque更新とGit操作はメインが実施。Windows/Linux/macOS各23files・2528件合格（ZIP35・画面連携16追加）。3OSで実ROM ZIP→別D77 SAVE/NEW/LOAD/RUN80235、別process readonly再LOAD/RUN80235、ZIP直接指定のnative窓5frames mute終了0。元ZIP/ROM/ディスクSHA一致。Linux/macOSは指定repoに同じ検証パッチを適用した。詳しい証拠はPLATFORM_TESTS.mdとDISKS.md。
- 残るZIP画面の実マウス操作・使い勝手と必要な調整は#2983。MANUAL_TEST.mdのZIP5項目をレモンに確認してもらう。自動試験の成功を実操作の確認済みと扱わない。ZIPを含まないカセット形式の対応は依然範囲外。ゲーム互換性#2953/#2977と各OSの実キー・聴取確認も継続する。

- レモンはSigmaの次版でincludeがインストールされると説明。次版PKG単体の再検証を#2975に登録した。さらに指定されたmacOS ForthSigma（HEAD77fd3a7・clean）から検証共有先へincludeとライセンス25ファイルをコピーし、SHA256一致を確認した。こちらだけをFPATHに指定し音源・設定画面・BASIC演奏・保存の78件とミュート窓5フレームが合格。コピー元・既存Sigmaは変更なし。出所と詳細はPLATFORM_TESTS.md、作業は#2976。
- ゲーム調査#2953ではZIP内の形式を棚卸しし、Game Pack1・HydlideII・Wizardry1がD77、残るゲームZIPはT77と確認。GamePack1を診断用コピーで1200フレーム読み取り専用起動しFDCerror0だが、タイトル判読はできず、画面・CPU・I/Oログ調査を#2977へ登録した。ゲーム動作確認済みとは扱わない。その後レモンがZIPからの直接読込実装を依頼し、#2978を登録。現行本体にはZIP読込処理がなく、ゲーム診断は別途展開したコピーで行った。ZIP複数メンバーの選択と書込保存先を決めてから実装する。

- レモンがLinux `/home/fuk/source/forth/FM7emu`、macOS `/Users/fuk/source/forth/FM7emu` を指定し、そのHEAD62d6bdc・cleanなチェックアウトで検証した。共有先への読み書きは作業規則13で許可済みとして検証用Sigma0.15.3を配置。両ホストの既存Sigmaは更新していない。Linuxは自動試験2477件（21ファイル、スキップなし）、macOSは主要6試験99件合格。両OSで5フレームのミュート窓起動終了と700フレームのBASIC/PNG生成に成功。ROM・ディスクの前後SHA256一致、Git差分なし。実キー・実画面の見た目・ダイアログの手操作・聴取の確認は各OSタスクで続ける。
- macOS PKGには共通includeが同梱されていない。Payload/BOMと作成スクリプトで確認し、レモンの依頼でSigma Issue #8（https://github.com/fukuyori/ForthSigma/issues/8）へ登録した。macOS試験は同じ0.15.3のLinux公式ZIP由来の共通includeをForthのFPATHへ追加する回避策を使って合格したもの。PKG単体が修正済みとは扱わない。詳細はPLATFORM_TESTS.md。旧「共有への配置許可待ち」は解消し、#2972・#2973の配置作業を実施した。

- 音量比較にレモンから「よくなった」と報告あり。V15での聴こえ方の改善を確認済み。本体ゲインは変更していない。各OS検証環境の確認へ進み、#2970（Linux）と#2971（macOS）を登録した。WSL UbuntuのTcl/Tk 8.6.17で非表示画面試験21件合格。PATHにSigmaなし。共有先に過去のSSH接続候補があるが、今回の接続利用は確認が必要。詳細はPLATFORM_TESTS.md。各OSの本体・実操作検証は継続する。
- その後、レモンが両ホストへの読み取り目的のSSH接続を承認。両方の接続に成功し、既存Sigmaは0.15.2、LinuxはTcl 8.6.17、macOSは標準8.5.9とHomebrew 9.1.0を確認した。TCL/TCL-EVALはGRAPHICS語彙を読み込むと両方で定義済み。FM7emu基準のSigma 0.15.3を共有先に検証専用で配置する案を準備し、その書き込み・展開は未実施。macOSは既存Homebrew版Tcl/Tkで先に検証する。詳細と公式導入案内の根拠はPLATFORM_TESTS.md。

- #2951は調査中。既存BASIC演奏と診断音のPCMを取得し、ピーク・RMS・クリップ数を測定した。BASIC演奏のピーク1827（-25.07dBFS）、最大同位相3音24552（-2.51dBFS）、全条件クリップ0。追加ログで既存PLAYのPSG音量8、比較用のV15指定で15への変更を確認した。V15演奏のピーク19179（-4.65dBFS）、クリップ0。詳細はAUDIO.md。音声デバイスとOS音量、本体ゲインは変更していない。#2969に比較聴取と調整要否の判断を登録し、build/audio-basic.wavとbuild/audio-basic-v15.wavを用意した。推奨はV15の聴取結果から本体調整の要否を決めること。ホスト音量経路の確認も残る。原因確定・ゲイン変更・聴取確認はまだ行っていない。

- レモンの「確認事項を進めて」に基づき、tqueと既存の検証記録を照合した。#2941の本体接続後の利用者確認と#2840/#2944の実BASIC検証を根拠に、旧確認待ちの#2854・#2858と段階5 #2802を完了にした。新しい試験を行ったという意味ではない。段階6 #2803の依存停止は解消した。
- 次は#2951「PSG・BEEPの音量が小さい件の測定と原因調査」。段階6・7の開始日・期限は未設定。以下は計画の登録であり、実装・検証の完了ではない。
- 段階6: #2951 音量、#2952 Windows条件別検証（#2962 IME・日本語パス、#2963 高DPI、#2964 US配列）、#2953 対象ゲームとFDC追加機能、#2954 FDC拡張IRQ・回転位置、#2955 実機仕様照合、#2956 YM2203、#2957 ジョイスティック、#2958 ゲーム・速度・7032統合試験、#2965 Linux検証、#2966 macOS検証。
- レモンはLinux/macOSを「未検証」の記述だけで残す方針を却下し、検証タスクの登録を指示した。各OSで環境準備、起動、設定画面、ディスク操作・試験用コピーの保存と再読込を検証する。WindowsのIME・高DPI・US配列も個別タスクで検証する。実施結果を得る前に確認済みとは書かない。
- 段階7: #2959 文書・バージョン更新チェックリスト、#2960 リリースビルド用スクリプト、#2961 Inno Setup・署名。署名対象は実行ファイル・インストーラー・アンインストーラー、`-Sign` / `CODESIGN_CERT`を使う。
- READ/WRITE TRACK、FORMAT・特殊形式は対象ゲームの要求を調べて実装範囲を決める。CPU拡張IRQの配線と回転・READ ADDRESSの近似、実機仕様の未照合事項は調査タスクで根拠を整理する。実装済み・実機一致とは扱わない。
- DISKS.mdの旧確認待ちとSOURCES.mdの旧PowerShell方式を修正し、PLAN.mdへ上記タスクを記載した。通常の起動は `sigma play.fs`。Tcl/Tk導入はSigmaの案内に従う。FM77AV用F-BASIC V3.3の起動調査は対象外のまま。
- #2950の整理時点では記録・計画の更新のみ。コード変更、試験再実行、ビルド、コミット・タグ・プッシュは行っていない。その後の#2951の診断実行は上記とAUDIO.mdを参照。本体のコード変更とコミット・タグ・プッシュは引き続き行っていない。作業前からのHANDOFF.md追記を保持した。Gitの最新状態は作業再開時に再取得する。

以下は2026-12-17までの引継ぎ記録。タスク状態と次の作業は上記を優先する。

## 2026-12-17時点の確認事項（整理前の記録）

レモンの依頼により、次回は新しい実装に着手する前に、次の残件と作業予定を確認する。2026-12-17の照合結果であり、タスク番号・状態・Gitは次回再取得する。

### 1. 完了した画面作業とtqueの食い違い

- 本体へ接続した設定画面の動作はレモン確認済み。関連変更は `9eeaa47` でコミット・プッシュし、ローカルHEADとリモートmainの一致、作業ツリーがクリーンであることを確認した。この引継ぎ追記はその後の変更。
- #2941「Tcl/Tk設定画面の本体接続」は完了だが、#2854「Ctrl+F1/F2のディスク交換画面」と#2858「書き込み許可画面と再起動後の保存確認」には古い確認待ちが残っている。
- 段階5 #2802も未完了で、段階6 #2803が依存関係により停止している。次回、完了条件と実施済みの証拠を照合して記録を整理する。未実装のFDC機能を確認済みとして扱わない。
- 文書内にも古いWinForms方式・確認待ちの記述が残る。最新の設定画面の状態と過去の記録を区別する。この依頼ではtqueの完了状態や残件登録は変更していない。

### 2. 個別の予定がない残件

| 項目 | 確認できた状態 | 次回決めること |
|---|---|---|
| 音量が小さい件 | レモンの報告をAUDIO.md等に記録済み。原因調査・調整は未実施で個別タスクなし | 調査の優先順位と段階6への組み込み |
| IME・高DPI・US配列・Linux/macOS | 未検証の記載のみで、個別の確認タスクなし | 対象環境・確認範囲・実施順 |
| READ TRACK / WRITE TRACK・FORMAT・特殊フォーマット | 未実装・未検証。段階6のゲーム確認はあるが、これらの対応は個別に予定化されていない | 必要なソフトを根拠に対応範囲を決める |
| FDCのCPU拡張IRQと回転位置の扱い | IRQ配線の根拠は未確認、CPUへ未接続。回転・READ ADDRESSは近似。個別の調査予定なし | 根拠を調査し、必要な対応と制約を分ける |
| 実機仕様との照合 | ブザーの極性・周波数・単発時間、リセットベクターの供給回路、メモリー/I/O動作、音源の振幅・音色などに未確認が残る | 必要な照合を選び、資料調査で確認できる事項と実機が必要な事項を分ける |

### 3. 登録済みの後続作業と未回答の扱い

- 段階6 #2803にはFM音源カード(YM2203)、ジョイスティック、ゲーム、速度、7032の試験が登録済み。
- 段階7 #2804には文書・配布用スクリプト・インストーラーが登録済み。リリースビルド、Inno Setup、`-Sign` / `CODESIGN_CERT`、`docs/version-update-checklist.md`はこの段階の要件。作成済みとは扱わない。
- 段階6・7の開始日・期限は未設定。上の個別残件を対応するものと制約として残すものに分け、必要な作業を既存の段階へ組み込む。
- Tcl/Tkの導入方法はSigmaのインストール案内に記載済みとのレモンの説明を受け、その案内に従う扱いとする。FM7emuで新たに配布方針を決める残件からは除外する。
- この会話と文書を照合した範囲で、未回答の質問は見つからなかった。ただし上表の対応範囲は未決定である。
- FM77AV用F-BASIC V3.3の起動調査は、レモンの説明により今回のFM-7対象から外した。未回答項目として再開しない。
- 次回はこの一覧を最初にレモンと確認する。レモンの判断が必要な項目は概要・選択肢・理由・推奨案を揃える。タスク進捗はautoのまま、30分以上の作業は子タスクへ分ける。

## 現状

- 2026-12-17: レモンが試作画面を確認し、太字ボタン・両ドライブの重複ファイル名削除を承認。その後の「実装して」に基づき、`src/disk-settings.tcl` と `src/disk-ui.fs` を本体へ接続した。通常の起動は `sigma play.fs`、設定はCtrl＋F1/F2。2ドライブを同時表示し、ファイル選択成功後に挿入表示を更新する。設定中はCPU停止、閉じると再開。書き込み許可は実ディスク処理へ接続し、閉じても保持、リセット・再挿入・収録ディスク切替で解除する。試験用リセットは本番画面に置かない。旧WinForms/PowerShellヘルパーと専用試験を削除した。
- 検証: PowerShell全体試験2475件合格後、大きい連結イメージの2件を追加し、最新の本体UI連携試験34件も合格。Tkの非表示画面試験21件は連携試験内で確認。試験用コピーで新しい画面のイベントから許可し、F-BASIC V3.0L10で同じD77へSAVE→NEW→LOAD→RUN80235、別プロセスの読み取り専用LOAD/RUN80235が成功。原本SHA256一致。通常の窓を5フレーム起動・終了コード0。保存失敗時の変更保持、救出先への保存・読み取り専用再挿入、救出失敗時の保持も人工ディスクで検証した。本体接続後の設定画面の動作はレモンが確認済みと報告した。IME、高DPI、Linux/macOSの個別確認は未実施。コミット・プッシュの結果はtque #2941へ記録する。

- 独立試作は比較用に `prototypes/` と `tools/disk-settings-prototype.fs` に残す。起動は `sigma tools/disk-settings-prototype.fs`。詳細は `prototypes/README.md`。こちらは引き続きファイルを書き換えない。本体の動作確認には `play.fs` を使う。

- 起動できないとの追加報告ではログが引数エラー(-4900)だった。以前案内した `--trace-disk-ui` を削除したため旧起動コマンドで再現。互換オプションとして再度受け付けるが診断出力はしない。旧コマンドに5フレームの上限を付け、出力リダイレクト・音声初期化を含む窓の起動と終了コード0を確認した。

- ファイル選択をWindows標準のOpenFileDialogへ置き換えた。取得済みの `build/disk-ui.log` ではクリック確定(picked=-1)を確認できたが、クリック後にマウスをOpenへ動かす途中でrowが変わり、別行のフォルダーを開いていた。旧独自一覧・ページ送り・診断用オプションは削除した。Windows PowerShell経由の標準ダイアログはUnicode/空白/引用符を含むパス、Cancel、異常終了、大量出力、EOF、子プロセス解放を自動確認し、UIとの接続も試験した。全体2454件合格。実際の標準ダイアログの選択操作は利用者確認待ち。Queued follow-up inputsは禁止されているため使わない。

- 追加依頼の保存方式とファイル選択を実装した。挿入時は必ず読み取り専用。挿入後の設定画面で明示許可すると内部保護も解除し、同じD77へ自動保存する。設定画面を閉じても許可を保持するが、リセット・Eject・再挿入で解除する（利用者の最終確定）。リセット前に未保存分を保存し、保存に失敗したらリセットしない。CLIで挿入と同時に許可するオプションは設けない。
- 同一ファイルへの再保存、外部変更の検出、実BASICの未許可SAVE拒否・挿入後の設定によるSAVE成功、別プロセスのLOAD/RUN80235を確認。Browseのフォルダー移動・日本語/空白名・描画も自動確認。最新の試験2451件とCPUTEST合格。タスク#2857/#2858。新しい画面・許可操作の実キー/マウス確認は利用者待ち。

- 段階5の2D D77/D88読み書き、2ドライブ、連結イメージ選択、CLI指定・別フォルダー保存、Ctrl+F1/F2交換画面を実装した。F-BASIC V3.0L10で起動・FILES・LOADに加え、コピー上のSAVE→NEW→LOAD→RUNと、別プロセスで保存イメージを再読込して80235を確認。元ファイルは変更していない。最新の試験は2417件とCPUTESTが合格。交換画面の描画・状態処理・保持キー・救済保存は自動確認済みだが、新しい交換操作の実キーは利用者確認待ち。`MANUAL_TEST.md` の追加3項目を使う。
- 利用者がV3.3はFM77AV用と確認したため、V3.3の起動エラー調査は今回のFM-7対象から外した。過去の停止ログは `DISKS.md` に残す。READ TRACK/WRITE TRACK、FORMAT、CPU外部IRQの配線再現、ゲーム互換性は未確認・未対応を含む。FD1FでのDRQ/INTRQポーリングは対応済み。

- 段階0・1に続き、段階2「メモリー、共有RAM、HALT/BUSY、ブート、ROM照合」を実装し検証した。
- tqueの親は #1872。段階2は #2799、子タスクは #2814 ROM照合、#2815 メモリー、#2816 統合・起動検証。番号は振り直されることがあるので開始前に再照合する。
- 段階3 #2800は完了。#2818 映像、#2819 キー入力回路、#2820 窓・キー配置・BASIC確認と、その子#2822・#2823を実装・検証した。
- キー配置と窓操作はすべて承認済み。画面操作ツール側の拒否でエージェントによる実キー試験はできなかったが、利用者が `MANUAL_TEST.md` の6項目を実施し「ぜんぶOK」と報告した(2026-12-16)。起動、PRINT、GRAPH・カナ、BREAK、リセット、終了を利用者確認済みとして記録する。
- 段階4は#2831 タイマー、#2832 PSG/BEEP、#2833 音声出力・BASIC確認へ分割して実装・検証した。利用者が再生を確認し「音が小さけどなった」と報告したため、音の出力を確認済みとする。音量が小さい点は記録し、調整は未実施。次は段階5 #2802 FDCとD77/D88。
- 最新の指示では、コミット・タグ・プッシュはその依頼内で明示された場合のみ行う。最新のGit状態とtqueの完了状態は、それぞれのコマンドで確認する。

## 検証結果

PowerShellから `.\scripts\test.ps1` を実行し397件合格(basic 11、cpu 166、host-keys 88、keyboard 13、machine 16、memory 28、music 8、rom 7、sound 20、timer 20、video 20)。`sigma tools/cputest.fs` も `CPUTEST OK`。

`tools/boot.fs` は180フレームのヘッドレス診断用。共有RAM $FC82 への非ゼロ書き込みと、サブのコンソールバッファを出力する。

- `sigma tools/boot.fs`: 手元のROMで共有コマンド33件、`FUJITSU F-BASIC Version 3.0`、`30530 Bytes Free`、`Ready` を確認。
- `sigma tools/boot.fs --roms D:/home/source/asm/7032AltROMs/roms`: 代替ROMで共有コマンド142件、`30528 bytes free`、`Ready` を確認。
- `--help` の出力と、`--roms` の値省略時のエラーも実行確認した。
- 段階3では `sigma play.fs --headless --frames 700 --type tests/data/basic.txt --png build/basic.png` でLIST、RUNの計算結果80235、赤いLINEを確認。7032でも同じBASICを実行し画像を保存できた。
- `tests/basic.fs` ではGRAPHの人($FD)とカナのチ($C1)をホスト側のキー変換から入力し、固有ROMの入力行とPRINTの出力へ届くことも確認した。
- 窓の作成・120フレーム実行・終了コード0をエージェントが確認した。実キーの6項目は利用者がすべて合格と報告。ディスクとゲームは未実装。
- 段階4で音声デバイスへの600フレームの出力を確認。送信600回、最大待機4740サンプル、バッファ切れ0、送信落ち0、終了コード0。聴取は利用者が音の出力と音量の小ささを報告。固有ROMと7032でBEEP・音階・3声和音・次のPRINTまでヘッドレスで進行した。

## 実装

読む順は `PLAN.md`、`SOURCES.md`、`ROMS.md`、以下のソース。

| ファイル | 内容 |
|---|---|
| `src/rom.fs` | BASIC、BASICブート、サブROMのサイズ・CRC32照合と読み込み |
| `src/main.fs` | メインRAM、BASIC ROM/裏RAM、ブートROM、ベクターRAM、I/O |
| `src/sub.fs` | VRAM、サブRAM・ROM、表示制御状態、サブI/O |
| `src/shared.fs` | 128バイト共有RAM、HALT/BUSY、CANCEL IRQ、ATTENTION FIRQ |
| `src/machine.fs` | 電源投入、127サイクル単位で2CPUを交代、サブNMI、コンソール検索 |
| `src/video.fs` | 640×200画像、パレット、スクロール、プレーン制御 |
| `src/keyboard.fs` | 9ビットキーラッチ、ACK、メインIRQ/サブFIRQの切替 |
| `src/host-keys.fs` | JIS位置対応、長押し、確定済みの操作キー |
| `src/host-modes.fs` | GRAPH、カナ、制御文字の変換とカナ切り替え |
| `src/timer.fs` | 4069サイクル周期のメインタイマーとIRQ解除 |
| `src/psg.fs`、`src/beep.fs`、`src/synth.fs` | AY音源の接続、固定ブザー、48kHz合成 |
| `src/audio.fs` | Windows PCMへの出力と待機量の調整 |
| `src/player.fs`、`play.fs` | 窓、CLI、ヘッドレス画像保存、BASICテキストの自動入力 |
| `src/cpu/` | 段階1の6809とCPUごとのページ表 |

`FM7-POWER` はメモリーを初期化して両CPUをリセットする。先に `ROM-LOAD (directory length --)` を呼ぶ。`MACHINE-RUN (frames --)` で進める。

メインの共有RAMはサブがHALT中だけ読み書きできる。BASIC ROM可視中の書き込みは裏RAMに届く。$FFE0-$FFFFはRAM。機種付属と推測しているブートROMの末尾32バイトはすべてFFだったので、リセットベクターをブートROMから読むとFFFFへ進んでしまう。MAMEで確認した互換処理に合わせ、電源投入時にRAMのリセットベクターをFE00へ初期化した。実機の供給回路は未確認。

## 残っている制約と判断

- 127サイクルは初期の交代間隔。262回を1フレームとしており、正確な映像タイミングとゲーム互換性は後で検証する。
- サブNMIは20msごと、HALT中は発生させない。HALT中のサブの経過サイクルは進め、再開後に停止期間の命令をまとめて実行しない。
- 未実装I/Oは暫定FF。FDCは読み取り接続まで実装途中。キーとタイマーのIRQ、BREAK/ATTENTIONのFIRQを合成した。FDCのINTRQはFD1Fで読めるが、CPU拡張IRQは未接続。
- GRAPH/カナのコード表は一次仕様書のp1-29〜34を画像として照合し実装した。タイマー解除、ブザー、FDC、FM音源カードの未確認点は `SOURCES.md` を参照。
- 利用者の承認済み・実装済み: PF1-PF10=F1-F10、F11=BREAK、Ctrl+F11=リセット、F12=終了、左Alt=GRAPH、右Alt=カナ切り替え、End=DUP、Ctrl+Delete=EL、Shift+Home=CLS、Ctrl+Backspace=INS。
- 長押しは最後のキーのみ。モードやShift変更で停止し、Ctrl+Shift+0/1で繰り返しを停止・再開する。1フレーム内で同時に押された複数キーの時系列は取得できず、その場合はスキャンコード順で扱う。
- 音源はSigmaの理想的なYMモデルをAY16段階へ合わせたもので、実機DACの一致は未検証。固定ブザー1200Hz/205msとFD03 bit0の互換処理の根拠・相違は `AUDIO.md`。音源合成はミュートやヘッドレスでも進める。
- リセット時は自動入力を停止する。Ctrl+F11を押し続けたときに毎フレームリセットしないよう、押下状態を保持する。自動入力はReadyだけで開始せず、サブへの入力要求も確認する。先頭文字欠落の原因とLISTの数値型記号については `SOURCES.md` に記録した。
- 通常の文字キーは位置で対応させる。InsertとCapsLockは使わない。他エミュレーターのコードを取り込まない。

## 資料・資産

- 2026-12-16: 追加指定の `disks/[OS] F-BASIC v3.3 L20 (FM77AV).d77` は348848バイト、種類0x00(2D)、保護なし。80トラック項目・1280セクター、各256バイトで、全セクターステータス0。実装中の `DISK-OPEN` でイメージ0をドライブ0へ読み込み、全セクター検証と取り外しが終了コード0で成功した(`build/check-fbasic33.fs`)。ファイル名のバージョン・機種表記は内容の動作保証ではなく、FM-7での起動とBASICのバージョンは未確認。起動検証の候補にする。元ファイルは変更していない。

- 2026-12-16: 利用者指定の `disks/F-BASIC V3.4L21 System Disk (1988)(Fujitsu)(JP).zip` を確認。D77が1個で、ラベルは `F-BASIC3.4 L21`、701360バイト、ヘッダーの種類は0x10(2DD)、書き込み保護0x10。全161トラック項目・2576セクターのデータ範囲を確認し、`disks/fbasic-v34l21.d77` にコピーを展開した。ZIPは変更していない。現在のドライブ実装は種類0x00(2D)のみ受け付けるため、このイメージの起動は未検証。2DDを理由に対象機種を拡張する判断はしていない。種類の値は https://boukichi.github.io/HuDisk/DISK.html を参照。

ROMの名前とCRC32は `ROMS.md`。`roms/` と `disks/` はGit除外。利用者が置いたZIPの確認結果は上記を参照。ROMとゲームをGitHubや配布物に含めない。

指定済み参照先: `D:/home/source/asm/7032AltROMs`、`D:/home/source/c/6809`、`D:/home/source/cpp/flexemu`、`D:/home/source/forth/PC8801emu`、`D:/home/source/forth/C64emu`。Web資料の調査は許可済み。6809移植元はcmarrin/6809(MIT)。flexemuのcputestは検証専用でGPLコードを取り込まない。FM音源の流用予定部分にはBSD-3-Clauseがある。

### cputestの作り直し

`build/` はGit除外なので、新しい環境では再生成する。

1. lwasm 4.23をWSL Ubuntuでビルドする。`D:/home/source/c/6809/lwtools` を作業用フォルダーに写し、そのコピーでmakeする。元のフォルダーではビルドしない。できた `lwasm/lwasm` を `build/tools/` に置く。
2. `python -I tools/cputest_prep.py D:/home/source/cpp/flexemu/src/tools/cputest.txt build/cputest/cputest.asm`
3. WSLで `build/cputest` に移り、次を実行する。
   - `../tools/lwasm --6809 --format=srec --output=cputest.s19 cputest.asm`
   - `../tools/lwasm --6809 --format=srec --output=flexstub.s19 ../../tools/flexstub.asm`
4. `sigma tools/cputest.fs`

## 作業規則

- レモンへの説明と文書は自然な日本語で簡潔に。質問には先に回答し、重大な不明点を推測で実装しない。仮説・未検証を明示する。
- 各タスク開始時に番号・名前・終了予定時刻を示す。進捗はautoのままとし数値を入れない。30分以上なら子タスクへ分割。並行可能な名前は[P]で始め、担当範囲を分ける。tque更新はメインのみ。
- コミット・プッシュは最新AGENTSに従い、その依頼で明示された場合だけ行う。許可後はGit状態と検証結果を確認し、remote照合後にtqueへ記録する。タグ・リリースも別途明示された場合のみ。次の実行可能な作業へ進み、レモンの判断が必要なところで確認する。
- 配布物は利用者が-Sign付きで作る。リリースビルドとInno Setupのスクリプトは段階7。署名はCODESIGN_CERT、実行ファイル・インストーラー・アンインストーラーが対象。
- リポジトリ外・外部データへのアクセスは原則許可が必要。指定済みの参照先と共有先、GitHub、AppData、.configは許可範囲。
- Sigmaはローカル変数名と語名が衝突する(大小文字を区別しない)。トップレベルでローカル変数とDOループを使わない。試験はPowerShellから実行する。
