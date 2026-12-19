# 常駐音源とCPUの分担設計（#3269）

2026-12-19。レモンは子異常時の「一時停止して通知する」を選択した。この文書はその選択に基づく設計であり、製品コードには未反映。既存試作の結果は [SIGMA_PROC_AUDIO.md](SIGMA_PROC_AUDIO.md) に分けて記録する。

## 到達点と採用条件

確認済みなのは、通常VMの常駐子による398ケースのPCM/値状態一致、公開WRITE経路を参照した17ケース、Windowsパイプの有限送受信・回収である。CPU命令を含む分離動作、実PCM供給、長時間運転は未検証。PCM返信中央値5.370msは本体の高速化を示す値ではない。

設計は、親がCPU可視状態を所有し、子が波形を計算する方式とする。CPUのport読取りを子の返信待ちにしない。親がCPUを進めている間に、子は確定済みの前区間を計算する。音声障害で同期合成へ自動復帰しない。

## 状態の所有者

| 状態 | 所有者と処理 |
|---|---|
| CPU、RAM/VRAM、guest入力、FDC/tape、各CPU時計 | 親。子にアドレスや実行トークンを渡さない |
| FMカード有無、command/data/address、prescale、BUSY、SSGレジスタ、入出力port | 親。読取りとホスト入力callbackを親で完結させる |
| timer A/B期限、status、IRQ、native tick履歴・grid | 親がCPU可視状態の正本を持つ。子にも波形再演用の独立コピーを置き、子のIRQはCPUへ通知しない |
| 本体PSGのdata/command/select、読取り用レジスタ、BEEP制御 | 親。波形用状態とは分け、操作を順序付きで子へ記録する |
| FM operator/EG/feedback/CSM-live、DAC、SSG tone/noise/envelope、PSG発振、BEEP波形 | 子。通常の音源モデルを独立して進める |
| sample index、DC/filter、生成済みPCM | 子。親は受信したPCMを検証し、ホスト出力へ渡す |
| PCMデバイスID、部分受理の未送信PCM、子/pipeの所有ID | 親。失敗しても所有権を捨てない |

根拠：`src/audio/opn-io.fs:92-104` の読取りはレジスタ/入力port/status/BUSYで完結する。FM内部のoperator状態をCPUへ返す経路ではない。入力callbackは `src/host-joystick.fs:33-42`、IRQ合成は `src/keyboard.fs:11-14` と `src/fm7.fs:28-30`。

親では既存OPT/FM-WRITEのguardとレジスタ参照を保つため、フルFM領域をbackingとして残す案を使う。ただしoperator等は進めないので、これは完全な音源状態ではない。親shadowを再開用snapshotとして子へ転送しない。子の全状態返信を親へdecodeしてCPU可視状態を上書きすることも禁止する。比較ではCPU可視状態と子の完全音源状態を別に扱う。

親のtimerは `OPT-ADVANCE/WRITE/SCALE!` の公開guardを利用する。MMIO時だけでなく、現在のMAIN-RUN-TO同様にFM-CARD-NEXTをCPU実行目標へ含め、命令終了後に期限を処理する（`src/machine.fs:23-30`）。timer発火のCSM-live操作は親のbackingにも残り得るが、波形の正解には使わない。子自身が同じ書込み・timer時刻を再演してCSMを処理する。

## 呼出し順と時刻

現在の順序を保存する。カードへのアクセスは、先行する音声同期→カード時刻更新→bus操作の順。同時刻はtimer→native FM→SSG、timer A/B同時はA→B。CSMはその時刻のnative FM計算より先に反映する。prescaleは処理済みgridを再処理せず、timer B初回期間に使うnative tickの下位4bitも一致させる。

根拠：`src/main.fs:5-10`、`src/fm-card.fs:85-113,174-190`、`src/audio/opn-timer.fs:90-105`、`src/audio/timer-time.fs:21-23`。

**操作をguest tickだけでsortしない。** `CYCLES` はCPU固有で、MAIN→SUBの実行順になっている。SUBの$D403読取り（下位4bit=3のI/Oミラー）もBEEPをtriggerする。MAIN命令が目標時刻を超えた後、より小さいSUB tickの操作が到着し得る。元の実行順の連番、CPU識別、元のtickを保存する。

`SYNTH-TO` は既生成sampleを戻さず、PSG時計はMAXを使い、`FM-CARD-TO` も過去時刻には戻らない。一方BEEP期限はその操作の元tickから求める。この違いを一律のMAX変換で消さず、既存公開経路の順序と各時計の規則を再演する。現在の試作PA-APPLYの「操作tickは単調」という契約を、そのまま本体へ採用しない。

根拠：`src/cpu/bus.fs:5-18,41-47`、`src/sub.fs:10`、`src/beep.fs:8-13`、`src/synth.fs:35-69`、`src/fm-card.fs:114-126`。

`RUN-UNTIL` は命令単位で目標を超える（`src/cpu/6809.fs:409-413`）。nominal frame endだけを操作の上限にしない。区間は「この実行順位置まで確定した操作列」と「そこまでの実際の音声cursor」で閉じる。区間間でも元tickの逆行を許容して同じ再演規則を維持する。PCMのsample範囲と生成数は単調にし、重複・欠落を検査する。

親PHASEはoperator計算なしでnative tickを数える必要がある。`FM-CARD-PHASE-COMMIT` は全native訪問済みを前提にしているため単独流用しない。`OPH-BEFORE` と必要時の `OPH-SAMPLE` を使う候補は、その後#3309の独立試作で通常カードのphaseと5837ケース一致、全5857チェック合格。[試作の範囲](SIGMA_CPU_AUDIO_PHASE.md)を参照。CPU timer/IRQ等との統合は未確認で、timerのないbatch用guardをtimer稼働中の親へ流用しない。

## 通信と並行区間

- 起動/resetごとに新generationを割り当て、初期状態のACK確認後にguest実行を許可する。診断stderr化とstdout binary化は子の起動直後に行う。
- 通常は処理中1区間と親が構築中1区間に制限する。返信にはgeneration、連番、処理済み操作位置、sample開始/終了、byte数、statusを持たせる。
- 親は送受信位置を保持し、stdout/stderrを交互に排出する。PCM部分受理も未送信位置を保持し、欠落した分を成功扱いしない。
- 容量に達した場合はguestを境界で待たせ、操作/PCMを捨てずにhost操作と通信を進める。応答期限切れはfaultへ移す。通常の待ちと異常停止を区別する。
- 試作の64操作/800samples、u32 tick、20億tick上限は検証用。製品用には64bit guest時刻/操作連番/generationと、長時間運転・上限時の明示的拒否を定義する。wire変更はversionを分ける。
- FM register書込みだけでなく、PSGのbus latch/command、SUB BEEP、読取りに伴う同期とOPN NOW更新も含める。子でhost入力callbackを実行しない。

製品wireのフィールド配置と区間分割コードは未実装。最大操作数をゲームへの無根拠な固定値として決めず、有限上限とbackpressureを境界試作で検証する。48kHz、音量、PCMキュー閾値は変更対象にしない。

## 異常時の状態遷移

```mermaid
stateDiagram-v2
    RUNNING --> FAULT_PAUSED: 最初の子・通信・PCM異常
    FAULT_PAUSED --> RESETTING: 明示resetと旧資源の回収完了
    RESETTING --> RUNNING: 新generationの初期化ACK
    RESETTING --> FAULT_PAUSED: 初期化失敗
    FAULT_PAUSED --> EXITING: 明示終了
    EXITING --> FAULT_PAUSED: 保存できず終了を取消
```

fault確定と資源回収は別状態とする。最初のfaultで新要求と旧generationのPCM適用を禁止し、guest停止を確定する。回収の期限を待ってからguestを止める方式にはしない。連続する二次エラーで元の原因を上書きせず、回収結果を追記する。

MMIO中の検出はflagを立て `STOP-RUN` で現在の命令を終え、命令途中のTHROWでguest状態を切断しない。実装ではMAIN/SUB双方の実行後にflagを確認し、その命令終了時刻までの既存peripheral更新を一度だけ整合させてから、次のCPU/スライスへ進まない。以後timer/FDC/NMI、frame数、tape、TYPE-FEED、自動disk同期、fast-tapeを進めない。CPUごとの時刻差を無理にそろえない。

これは停止境界の設計条件であり、既存MACHINE-SLICE/FRAMEが既にこの動作をするという意味ではない。`STOP-RUN` は `src/cpu/6809.fs:414`、現在の進行処理は `src/machine.fs:23-48` と `src/player.fs:189-203`。

RAM/VRAM、dirty diskとそのflag、tape/FDC、TYPE-FEED位置を保持する。pauseへ入るだけでRESET、CLEANUP、export/rescue/discardを呼ばない。最上位のFM7-PLAYER CATCHは必ずCLEANUPへ進むため、通常のfault pauseには使わない（`src/player.fs:207-230`）。

## 停止中も続ける処理

親のhost loopでwindowイベント、host制御キー、非同期通知、pipe排出、子終了確認、PCM停止/closeを有限待ちで進める。guest時刻に依存するPLAYER-PACEは使わない。最後に提示済みの画面を維持し、pause中の再描画でguest実行やVIDEO-RENDERを要求しない。実際のwindow再描画・入力pump動作は統合時に確認する。

入力はhost制御専用経路へ分ける。現在のHOST-KEYS-READにはjoystick/BREAK/文字/repeatが混在するため、そのまま呼ばない。pause中の文字を後からguestへ投入せず、held-keyを同期する。Ctrl+F11はreset、F12/window closeは終了、ディスク画面では保存・救出を継続できるようにする。停止中の媒体挿入/取り外し/書込設定変更は許可せず、保存操作と参照に絞る。

既存保存UIをそのまますべて許可する意味ではない。DISK-TK-RESCUEは保存後にDISK-OPENで媒体を開き直し、DISK-SAVE-ASはpath/ZIP/write/dirty等も変更する（`src/disk-ui.fs:137-142`、`src/disk-save-as.fs:27-31`）。pause中にはguest側のmounted stateを変更しない保存専用経路を用意し、既存RECOVERY-DRIVE/DISK-SAVE-INTOの利用条件を確認する。保存後もmounted側のdirtyを維持し、保存完了記録を別に持つ。既存の開き直し・書込許可化を通さず、明示reset/終了時は保存保護を省略しない。

通知は既存Sigma Tcl/ttkの非同期toplevelとTCL-EVENT経路を使う案とする（`src/disk-settings.tcl:198` 以降、`src/disk-ui.fs:210-244`）。通知は異常ごとに一度とし、回収を止める同期messageBox待ちを作らない。表示内容は原因・停止中であること・保存/リセット/終了操作とし、同じ状態からの再開は案内しない。

ディスク画面終了時のAUDIO-OPENとPLAYER-DISK-SAVE-FAILEDのAUDIO-OPENにもpause条件を追加する必要がある（`src/disk-ui.fs:247-266`）。既存DISK-TK-LOOP中も回収を進める。PLAYER-RECOVERINGは保存保護の状態なのでpauseの代用にしない。終了を取り消した場合はpauseへ戻る。

ディスク画面の現行案内「閉じると再開します」もfault pauseでは表示しない（`src/disk-settings.tcl:276`）。閉じても停止が続くことを明示する。

## PCM停止・子回収・reset

旧generationのPCM、prime、silence補給を停止する。既queued PCMも停止対象。AUDIO-WRITEは空queueへsilenceを追加するのでpause中に呼ばない。現AUDIO-CLOSEはエラーを捨てIDを消すため、停止/close失敗・期限切れではIDを保持する構造が必要（`src/audio.fs:11-40`）。

その後#3290で0.15.5契約とWindows実API22チェックを確認した。mode0 PCM-STOPを短い期限でpollしreadyを確認してからCLOSEする。CLOSEには内部固定1000msの待ちがあり、短いpollの代用にしない。-528/-516やTHROWではID/closingを保持し、同じIDでCLOSEを再試行する。WAITは空き容量待ちであり再生完了待ちではない。詳細と故障注入未実施の範囲は[SIGMA_PCM_LIFECYCLE.md](SIGMA_PCM_LIFECYCLE.md)。

子はTERM→期限付き待ち→必要ならKILL→再待ちとし、終了/pipe EOF/所有資源の解放を区別する。旧返信は回収用に排出してもguestへ適用しない。終了未確認のIDを消さず、競合する新しい子を起動しない。stderrは有限量を保存し、残りも排出する。generation、操作位置、元tick、CPU識別、header、終了codeと各deadlineをログに残す。

復帰は明示resetによる新generation開始とする。旧子とPCMの回収が確認できるまでpauseを解除しない。既存resetの保存保護を通し、FM7-POWERによる初期状態を子へ渡してACKを確認する。失敗すればpauseに留まる。成功時にPLAYER-REBASEで壁時計を合わせ、停止時間をguestに取り戻させない。これは保持していたRAMからの再開ではない。reset前に保存操作ができる状態を保つ。

## headless異常時の確定方針

レモンは「guest停止後、既存の保存・救出を実行して異常終了する」を選択した。画面なしの実行では無期限のpauseや新しい操作口を設けない。

最初のfaultでguest進行と旧generationの結果適用を止め、既存の保存・救出保護を通して終了する。子/PCM回収も有限の期限で行い、回収失敗によって保存・救出が実行されなくなる構造にしない。元の異常、保存・救出の成否と保存先、回収結果を区別してstderrへ記録し、保存に成功しても終了codeは異常を示す。保存や回収に失敗した場合も成功扱いせず、未回収の所有IDを含めて記録する。実際の終了codeと失敗経路は実装時の障害注入で確認する。

GUIでは確定済みの「一時停止して通知」を維持する。今回の回答で設計上の利用者判断はそろった。製品実装は別段階とする。

## 実装前後の検証段階

| 段階 | 必須の比較・失敗注入 |
|---|---|
| CPU側shadow単独 | 既存同期版と同一命令列でstatus/BUSY/port、timer期限/IRQ、IRQ mask/解除、CWAI/SYNCを一致させる。timer A/B同時、CSM、prescale、timer B初回、grid同時刻、時刻0、index wrap/overflowを含む |
| 順序付き再演 | MAIN/SUB時刻逆行、SUB BEEP、命令のframe超過、read同期、区間跨ぎ、容量境界。子PCM/完全状態と親CPU可視状態を各参照へ別々に比較する |
| 並行・出力 | 1処理中＋1構築中、分割/ゼロbyte転送、stderr圧、PCM部分受理、backpressure。sample重複・欠落と未送信領域の保持を確認する |
| 異常停止 | 子死亡/途中EOF/不正返信/旧generation/期限切れ、PCM停止・close失敗。guest各時計/RAM/dirty保持、入力非投入、子ID保持、window操作継続、disk UI後の音声非再開、終了取消、reset失敗/成功を確認する。headlessは保存・救出の成功/失敗、回収失敗でも保存を試みること、stderrと異常終了codeを確認する |
| 本体採用判断 | 同条件の同期版とCPU並行時間を比較し、実デバイスの長時間供給切れ・実聴取を確認する。性能・音質改善を確認するまで#3070/#3153を解決扱いにしない。#3202はその後、queue-gap時刻と負荷の照合を達成して作業完了、原因未解明部分は#3291へ分離した。音声問題の解決とは区別する |

今回はソースに基づく設計のみ。上表の新規試験、製品変更、Sigma変更、パッケージ作成、タグ/リリースは実施していない。
