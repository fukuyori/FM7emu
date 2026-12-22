# native音源 Windows 独立レビュー（tque #3457）

2026-12-22。主担当とは別のレビュー担当が、依頼資料からsourceと保存証拠を読み、短い再検査を行った。結論は、**今回点検した範囲で、新たな確定不具合は見つからなかった**。Windows私有候補の実装・測定記録を支持するが、標準採用、完全互換、全OS、聴感の合格判定ではない。

## 対象と独立検査

- `prototypes/native-audio/fm-card.fs`、`synth.fs`、entry/lifetime/guard/recovery/timing/ring/allocation/phase0/ssg/mixer/save関係、`tools/native_bus_contract.py`、check/regress/prepare/record/loopback解析runner、標準の同期・混合・GPIO接続を読んだ。
- PATH実行体のSHA256を今回計算し、指定の `d8891ac47abe53fe2f3f652978db5483a15273ed1ff54f14a4c8843c291b7ad4` と一致した。
- adapter/mixerについて、現在の候補、shutdown保存source、windows-final保存source、実行用私有treeの4者のhash一致を今回確認した。
- 既存のguard/recovery/timing/ring/entry/allocation/ssg-periodを私有treeで直列再実行。7検査ともexit=0、failed=0。既存source・試験は変更していない。寿命試験の装置open/close、全52試験、長時間性能、再録音は今回繰り返していない。これらは保存証拠の照合として区別した。
- bus保存traceをモデルへ再入力し、各版3,096行、差791行を保持したまま契約一致、errors=0。今回の結果と短い再検査ログは私有 `build/native-audio-independent-review/` にある。

## 重大度順の判断事項

### 採用判断を止める互換範囲（既知差・機能境界）

保存された全回帰JSONはForth52/52、native44/52。8件を成功へ読み替えない。保存された失敗ログのFM-CARD-PHASE/FM-CARD-TIMER参照と、`tools/regress-native-audio.py:13` の独自成功マーカーも点検した。単に全ログへ「failed 0」を検索すると、専用マーカーを使う成功試験を誤分類するので、exitとrunnerの判定規則を併せて読む必要がある。

- `audio-task-prototype.fs`、`cpu-audio-phase.fs`、`fm-batch.fs`、`fm-phase.fs`、`proc-audio-reference.fs`、`proc-audio.fs`：旧context/phase/timer/codecへの依存。内部構造の違いという整理は妥当。ただしnativeで途中状態保存や旧並列プロトコルが動く証拠にはならない。#3458着手時に、製品で提供する範囲と旧試作機能の扱いを決めること。
- `fm-card.fs`：先頭周期5,160 CPU cycleと旧期待5,200〜5,220の互換差は残る。定常384Hzの合格では先頭周期差は解消しない。実機基準を採るか旧挙動を要求するかは#3458の判断事項。変更する場合は先頭と定常の両方を再検査すること。
- `music.fs`：保存診断のCPU=33,274,000、本体798,576/native798,575/保留1、1cycle後の保留0を確認。`synth.fs:48`以降と`fm-card.fs:57`以降の二重floorに整合する。未来のI/Oに先行してchipを進めないための境界であり、これだけから標本喪失とは判断しない。#3458でsink件数の公開契約を明記すること。時刻を先へずらすだけの期待値変更は採用条件にしない。

### 中程度：callbackの保証範囲を採用前に明記する

`synth.fs:14` のSYNTH-FLUSHはsink復帰後にcountを0にし、`synth.fs:23`以降の内部flush経路ではNS-CHECK/NC-LIVEとqueue再判定を行う。guardは閉じられたownerを次のpair消費前に検出し、recoveryは2回目のsink拒否から9600標本を全byte一致で復旧した。今回も両検査が成功した。

sinkの正常復帰は、呼出元のchunkをすべて処理・消費したという論理的完了を意味し、hostが全sampleを受理した意味とは区別する。`src/audio.fs:24`以降のAUDIO-WRITEはqueue補正・意図的drop・部分受理を扱い、欠落分をAUDIO-LOSTへ計上して正常復帰する。例外後にchunk全体を再送できるのは、そのchunkに対する受理・状態変更等の副作用がない場合に限る。部分受理後のTHROWや、sink内からSYNTH-TO/SYNTH-FLUSHへ再入する場合まで現検査は保証しない。#3458着手時に、この論理的完了、例外時の副作用、非再入の境界を明記すること。現行製品sinkの新たな不具合が再現したという指摘ではない。保証範囲を広げる場合はgeneration/再入guardとreset中callbackの専用検査が必要。

### 小程度：独立性と証拠の射程

`tools/native_bus_contract.py:5`以降はtick0固定書込みfixtureをモデル化し、Timer Bの初回位相を両版で明示する。非timer statusは両版一致を要求する一方、BUSY自体の正しさを独立した第三基準から証明するモデルではない。CPU/時計/IRQ/期限の式はtraceと照合できるが、このfixtureの合格を任意のbus列の証明に拡張しない。#3458で対象列を拡張するなら、時間の異なる再ロード・prescale変更・GPIO入力列を追加し、実CPU IRQ検査と併用すること。

## 実装の点検結果

- CPU→chipはfloor、期限→CPUは余りがあれば+1。`src/main.fs:5`の同期がguest read/write前に呼ばれ、`src/machine.fs:23`以降で期限をCPU実行境界へ渡す。候補が未来のguest I/Oを越えて生成する経路は今回の読解では見つからなかった。
- PARTS32は16byte、FMと3SSGをsigned32で読む。容量は空き以下に制限し、produced-consumed=countを検査する。容量不足からの再開・ring周回は再検査でraw全byte一致。保留本体標本とcard標本はordinalで対応する。
- 混合は旧実装のSSG3平均、DC更新、FM/SSG各1/8、本体PSG3/4、BEEP加算、最後のS16飽和を保持する。式の一致はSSG波形一致を意味しない。保存WAV集計にもSSG/混合の差が残る。
- レジスタ7/15のshadowはnative書込み成功後に更新される。`src/host-joystick.fs:35`以降が方向/PB出力shadowを参照し、native read直前の両port入力が現在のchip時刻で渡される。保存keypad試験成功と整合する。
- closeは自ownerのhandleだけを先に0へして破棄し、二重closeを許す。RESETはhandleを保ち、装置close/openとguest resetを区別する。entryは開始処理例外時にもcloseする。slot枯渇再検査で他所有者のhandleは保持された。
- NC-RECREATEは保存handle値を捨てて作り直す起動専用経路であり、途中状態復元ではない（`fm-card.fs:80`、`save-player.fs:6`）。一般のlive状態から呼ぶAPIとして扱わない。

## Windows測定・終了記録の評価

`NATIVE_AUDIO_WINDOWS_RESULTS.md`と`NATIVE_AUDIO_SHUTDOWN.md`を主張として読み、対応する保存JSON/診断ログ/sourceを照合した。

- 長時間結果の18,000frame×4、72,000行、CPUとframe末尾生成の改善は保存集計と整合する。レビューでは72,000行からの統計再生成や性能再測定をしていないため、性能の独立再現値とは呼ばない。
- shutdownのqueued/stop1各4回の保存解析を読み、受理件数、左右全標本一致、残差RMS=0が表と一致した。runnerのqueued/stop1はファイル出力をdrain前に置き、drain失敗を失敗扱いにする。解析器は全標本の一致を要求し、末尾80ms切落とし等の負例を持つ。記録上のengine drain後の正常終了を支持する。
- レビューで録音を新規取得したわけではない。既存の解析結果の点検とsource読解を、録音の独立再現とは区別する。未排出CLOSE・強制終了・物理出力の保証へは広げない。

## 次工程と採用前条件

#3458の標準採用検討時に、8件の契約判断、callback契約、途中状態保存と起動再生成の区別を先に決める。標準src/CLIへ反映した後は、その実際のentry/cleanup経路で回帰・drain・保存起動を検査すること。今回の私有runnerの成功を製品終了経路へ流用しない。

Mac/Linuxはこのレビューでは環境を準備せず実行もしていない。#3455/#3456着手時に各OSのruntime/endpointを固定し、同じ機能境界と終了時排出を現地実行する。聴感・A/V同期は数値比較から結論を出せない。#3039の既存範囲に沿って、自作WAVの聴取手順と既存の利用者確認を整理する。新たなゲーム動作確認を必須項目として追加するものではない。この範囲に関する不足や採否は主担当へ戻す。

Sigmaの変更/build/install、標準src/CLIや既存試験の編集、commit/tag/push、tque更新、外部投稿はこのレビュー担当では行っていない。
