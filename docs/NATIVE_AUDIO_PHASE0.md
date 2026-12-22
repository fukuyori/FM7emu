# tick 0仕様変更後のWindows検証（2026-12-22）

> 現行のMED・Windows出力修正版の結果は[NATIVE_AUDIO_MED.md](NATIVE_AUDIO_MED.md)を参照。以下の旧実行体の結果・未導入という記述は当時の履歴として保持する。

[Issue #12の変更](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7934460068)、
[コミット17f0f2f](https://github.com/fukuyori/ForthSigma/commit/17f0f2f48694f0080de5c5c1835dc5d1fd41e00f)を確認し、
レモンが反映したPATH上の `C:\Program Files\FORTH Sigma\sigma.exe` を使用した。
版表示は0.15.7、SHA256は `c4c687e42e77955d1ce44b3bc1b0cfb4487b9b28fa389d3daf4fdf1276651fcb`。
旧収録時の実行体hashとは異なるため、版表示だけで測定をまとめない。
Sigma本体の変更・ビルド・インストールは行っていない。

## 変更と検査の更新

内部標本の開始は作成・RESET直後のtick 0になった。PCMの公開標本数の契約やAPIの引数順、MIN fidelityは変わらない。
Timer Bの初回期限とそれに続く絶対時刻、PCMの値が変わる。

- [phase0-check.fs](../prototypes/native-audio/phase0-check.fs)は開始tick 0〜1152とプリスケーラー6/3/2の3,459条件を、新しいMIN生成時刻から求めた初回期限と照合する。
  作成直後とRESET、Timer B初回満了の直前/同tickの状態・IRQと次周期、Timer A、YM2608の作成・RESETも検査する。
- プリスケーラー3では、MINのFM時刻0/24/72/96…と均等36tickの式が192条件で異なることを明示的に検査する。
  この差を暗黙の許容値で吸収しない。
- [timing-check.fs](../prototypes/native-audio/timing-check.fs)の旧SSG期待値は、音量0の書込み後に1/3の残りが出るという旧位相を固定していた。
  改修後の実測は保持値10,921の次が0。生成開始tickの変更とMIN 2:3リサンプラーの位相を確認し、この1件を更新した。
  CPU41/42で本体1標本が待ち、43で消費できること、3,004時刻条件と標本数の検査は維持した。

## 従来Forth版との違い

bus traceは両版とも3,096 data行と12 case行を出力し、791 data行が異なった。
CPU時刻とchip時刻の列は全行一致するが、Timer Bを有効にするケースで期限・status・IRQが異なる。
例として既定プリスケーラー6、Timer B値255、開始CPU0では、次期限はForthのCPU1,875に対してnativeがCPU1,758だった。

FM7emuのForth側 `OPH-BEFORE` は時刻0のbus操作前にはFM計算を進めず、Timer Bへ渡す初回計算回数は0。
新native側は同tickの書込みより先にtick 0のFM計算を行うので1回となり、初回期限は72chip clock短くなる。
これはPC8001emu側との一致という報告を、FM7emuのForth側の全一致へ流用できないことを示す。
全scaleでTimer Aのみのケースは一致。Timer Bを単独で有効にするケースは257行ずつ期限列が異なり、
A/B同時有効では最短期限列がAで一致する区間にも、Bのstatus差が残る。

比較runnerは差を削除せず `bus-trace.log DIFFERENT` と終了1を返す。
旧実行体でのbus trace一致は履歴であり、現在の互換性の合格へ読み替えない。
標準srcのForth実装やnative adapterの時刻変換・混合式は変更していない。

## 機能・保存起動の再検証

native用12検査はすべて成功。tick 0の検査は3,471成功/0失敗、従来の時刻境界は3,012成功/0失敗。
API受け入れの一括/分割・容量不足再開も成功した。
全回帰はForth52/52、native44/52で、失敗8件の集合は以前と同じ。
SAVESYS後の辞書検査と実ROM・headless180frame起動は成功し、Readyと終了後のhandle破棄を確認した。
本体PSG/BEEPのみのPCMはForth/nativeで一致。nativeカード混合PCMは旧実行体の96,000byteとは異なる。
異なる実行体のPCM一致を要求せず、同じ新実行体での分割一致を維持する。

## 新実行体での600frame実出力収録

旧収録と同じNAudio.Wasapi 2.2.1、既定CABLE Inputを使用し、新しい私有コピーでABBA収録した。

| run | backend | 受理標本 | 左右それぞれの一致標本数 | gap / underrun / lost |
|---|---|---:|---:|---|
| 1 | Forth | 483,423 | 483,423 | 0 / 0 / 0 |
| 2 | native | 483,350 | 478,794 | 0 / 0 / 0 |
| 3 | native | 483,349 | 483,349 | 0 / 0 / 0 |
| 4 | Forth | 483,350 | 483,350 | 0 / 0 / 0 |

run2では、開始部に受理列の次の非ゼロ音声blockに対応しない0値blockが5個（240標本×5、25ms）挟まった。
位置合わせ後のblock番号20–21、23、31、33に相当する。実データ対応でunknown blockは0。
全runで録音packet位置は連続し、比較区間のdiscontinuity/timestamp errorは0。
ほか3回は左右全標本一致、gain1・残差RMS0だった。

旧実行体の収録ではForth側に45ms/5msを観測し、今回はnative側にも観測した。
特定backendのみの現象とは扱わず、tick 0変更が原因とも断定しない。受理PCMからこのendpointまでの原因層は未特定。
アプリ側カウンター0を実出力の連続性の証明へ読み替えない。旧記録も保持する。
収録・traceの追加負荷を非計測版の性能値へ混ぜない。

証拠は `build/loopback-capture/phase0-600-20261222/`。
[Issue #12へ報告](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7934695752)し、投稿後の本文一致を確認した。

## 受け入れ判断と追加要望

レモンの指示で検証結果から判断し、**Sigmaのtick 0改修を受け入れた**。
新しいMIN時刻モデルに一致し、RESET・タイマー・分割・保存起動を確認したため。
旧PCMへの復帰やAPIの巻き戻しは求めない。プリスケーラー3の192条件の差は明示して保持し、現時点でMAX fidelity化は要望しない。
この判断と、FM7emuの標準音源への切替・従来Forth版との全互換性の合格は分ける。

追加要望はPCM受理後から実出力までの開始部の追加0値区間の調査に絞った。
意図した起動処理か、どの段階で挿入されるか、既存カウンターが0のままになる理由を確認し、
意図しない挿入なら修正、意図した挙動なら条件とカウンターの意味の文書化を求めた。
特定backendやSigma単独の不具合とは断定していない。
[判断と追加要望をIssueへ回答](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7934990056)し、投稿後に本文一致を確認した。

## 新実行体の18,000frame ABBA

録音・traceを動かさず、同じ固定入力でForth/native/native/Forthを各18,000frame実行した。
全4回ともgap/underrun/lostは0/0/0、14,374,368標本を送出し、前後の入力hashも一致した。

| 指標（各backend 2回平均） | Forth | native | 変化 |
|---|---:|---:|---:|
| frame末尾の音源生成 | 4.193254ms | 1.446349ms | 65.51%減 |
| 全process CPU時間 | 160.031250秒 | 110.632813秒 | 30.87%減 |

全process CPUは起動・180frame準備・終了を含む。frame末尾の生成時間にはguest I/O内の同期をすべて含めていない。
両版のframe全体は速度制御込みで平均約16.636msであり、CPU削減率をFPS向上率へ読み替えない。
これは音源をSND-CHIPへ接続した私有版の効果で、Sigmaを更新しただけの従来Forth音源へ自動適用されるものではない。
証拠 `build/native-audio-compare/bench-phase0-windows-18000/`。
収録ではnative側の開始部に追加0値区間があったため、カウンター0だけで実出力問題の解消とは判断しない。

## 後続のMED提案への判断

[Sigma側のMED試作報告](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7935012325)で、
音源単独MIN比約20%増でprescale6/3/2すべてが基準式と一致することが新たに示された。
この結果を受け、MIN維持からMED受け入れへ判断を更新し、
[FM7emuとして回答](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7935111605)した。投稿後の本文一致も確認した。
tick 0の基準は(a)で確定し、Sigma側の質問2は取り下げられた。
追加0値区間の調査依頼もSigma側が受理した。

この時点ではmainの動作はまだMINのままで、MEDは提案・試作段階。
上記機能・回帰・収録・長時間性能はMIN版の結果であり、MED版の合格へ代用しない。
MED版が導入されたら、位相を固定した期待値の理由を確認して更新し、標本数・分割一致・Timer B・IRQ・本体回帰・実出力と性能を再検証する。
単独音源の20%増を、そのままFM7emu全体の増加率とはしない。YM2608の本体・性能も未検証。
現在のMIN専用phase0検査はprescale3のMIN時刻と192条件の差を明示的に検査しているため、MED版の導入前に先行して期待値を変えない。

## 追加0値区間：Sigma側の調査と質問A・Bへの回答

[Sigma側の再現報告](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7935303817)では、
浅いキューで25ms/5msの0値区間を再現し、エンジンのキュー枯渇が原因だった。装置側のbuffer枯渇はなく、
再現したすべての実行でunderrunが増えたと報告されている。
これはSigma側の再現条件に対する原因特定で、FM7emuのcounter0の収録の原因まで確定した結果ではない。

保存済みtraceと実装を確認し、[質問A・Bへ回答](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7935364843)した。
最終RESULTのunderrunはPCM-UNDERRUNSの生値で、測定ループ直後・排出待ちとcloseより前に取得する。
現在のPATH実行体でSEEを行い、この語がSND-PCM-UNDERRUNSを呼ぶ定義であることを確認した。
各WRITE直前のtraceは直接SND-PCM-UNDERRUNSを呼び、以下3回の全599/600/600件で0。
アプリは測定中にclose/openやSTOPを行わず、traceのhandleは全行1だった。減算・独自集計はしていない。

最初の受理は3回とも5,599frame（先入れ無音4,800frame=100ms＋音声799frame）。
最初のWRITE直前のqueued=0は未入力時の値で、2回目以降の記録に0はない。

| 追加0値を観測した収録 | WRITE件数 | 2回目以降のWRITE直前queued最小〜最大 |
|---|---:|---:|
| 旧accepted-600 Forth1・45ms | 599 | 5,035〜9,335（104.896〜194.479ms） |
| 旧accepted-600 Forth4・5ms | 600 | 5,119〜7,695（106.646〜160.313ms） |
| 新phase0-600 native2・25ms | 600 | 5,035〜8,787（104.896〜183.063ms） |

最初のWRITEから500ms以内の2回目以降の最小値も同じ。
通常サイズの送信ではqueued4,000未満で1標本追加、5,600超で1標本削減の補正を行うが、
これらはキューの下限・上限を保証する値ではない。
観測はWRITE直前に限られ、消費スレッド内で0が出た瞬間のキュー深さを示すものではない。

100ms先入れ済みのため、60ms先入れで成功したSigma側の試作だけでは今回の条件を説明できない。
先入れ量・閾値やSigma本体は変更せず、API counter0の条件で残る経路の調査を求めた。
必要ならWindowsの計測版で、受理・エンジン消費・waveOut送信/完了とWASAPI収録を照合する。
案A/B/Cを原因解消として選ぶ判断は、この食い違いを確認してから行う。
回答は投稿後に再取得して本文一致を確認。集計は私有 `issue12-questions-ab-data.json` に保存した。

## 証拠と作業範囲

旧の共通比較ログ・PCM/WAV・JSONは `build/native-audio-phase0-20261222/previous/` に保存してから再検証した。
新しい実行体の識別情報と差の一覧・case別集計も同じ専用ディレクトリーへ保存する。
旧のloopback収録 `build/loopback-capture/accepted-600/` は変更しない。
生PCM・WAV・ROM・ログはGit/Issueへ添付しない。

現在はWindowsのみ。Linux #3455・macOS #3456は独立した未着手タスクで、各タスクを実行するときに環境を準備する。
標準採用、実機位相との照合、物理スピーカーの出力・聴感評価はこの検証結果へ含めない。
