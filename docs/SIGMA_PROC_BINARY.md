# Sigma 0.15.5の標準ストリームと常駐バイナリ通信

2026-12-19、Issue #10再確認 #3261、通信 #3241/#3243/#3244。

音源の独立試作も#3265で実施した。[最新の同値性・計測結果](SIGMA_PROC_AUDIO.md)を参照。音源版は操作4（PCM返信）と5（checkpoint）を追加し、汎用framerは1〜5を扱う。以下のecho子は引き続き1〜3のみで、ここでのゲート合格は通信部分の記録である。

## 結果

**Windowsの既存Sigma 0.15.5で、全byte出力と診断分離を確認し、常駐子との有限バイナリ通信ゲートが合格した。** 音源・ROM・PCMデバイスはまだ接続していない。

[Issue #10](https://github.com/fukuyori/ForthSigma/issues/10)はclosed/completed。[対応コメント](https://github.com/fukuyori/ForthSigma/issues/10#issuecomment-7862004128)の正式APIを使用した。

```forth
REQUIRE-EXTENSION ALSO EXTENSION
TRUE DIAGNOSTICS-TO-STDERR
TRUE STDOUT-BINARY THROW
```

診断先を先に設定してから、raw出力へ切り替える。子の起動ごと、定義や通信の前に実行する。設定はイメージへ保存されないという契約であり、過去のsnapshotやSAVESYSに設定済みの状態が残るとは扱わない。

実行体は`C:/Program Files/FORTH Sigma/sigma.exe`、SHA256 `cea07fdd634718dd5123e11d9dd42cfecb57646b1713542a0f9385a5d6f03e9e`。Windowsのパイプでの確認であり、今回Linux/macOS・直接コンソール・SAVESYSを実行したものではない。

## 標準ストリーム10ケース

`tools/verify-stdio-modes.py`で、子のstdout/stderrをbyteとして捕捉した。10ケースすべて合格、runner終了0、対象子の残留0。

- rawモードのWRITE-FILE、WRITE-AVAILABLE＋FLUSH、TYPE、EMITは、全0〜255の256byteと完全一致。
- モードを呼ばない既定のtext出力は従来どおり257byte。binary→textの切り戻しも期待列と一致。
- ABORT、未定義語、警告はstdoutが空でstderrが非空。診断設定を解除すると既定のstdout診断へ戻る。
- CLIのhelp、必須output省略時の終了2を確認した。既存の証拠ディレクトリを上書きしない。

```powershell
python tools/verify-stdio-modes.py --output build/stdio-new-run
```

デフォルトのSigmaパスを変える場合は`--sigma`で指定する。試験のtext期待値はWindows用。

## 通信形式と所有

`prototypes/proc-binary-wire.fs`は32byteヘッダーと最大128KiB payloadを定義する。ヘッダーは8個のuint32 LEで、magic、版、操作、連番、世代、ゲスト時刻、payload長、status。今回の操作はecho、停止、stderr負荷付きechoの3つ。連番・世代・時刻の範囲を検査し、返却時に照合する。

この時刻幅・操作は有限通信試験用であり、最終音源イベント形式の決定ではない。echo子は渡されたmetadataを保存して返すが、エミュレーターの世代や時刻の意味を実装したものではない。

`prototypes/proc-binary-parent.fs`は一度に1件を扱う。送信位置・受信位置を保存し、WRITE-AVAILABLEとREAD-AVAILABLEの部分件数を先に反映する。stdoutのヘッダーを32byteまで読み、その内容と期待長を検証してからbodyへ進む。送信中もstdout/stderrを同時に排出し、進まないときだけTASK-WAIT-MANYでread/write/時計を待つ。

stderrは全量を排出して件数を数え、保存は先頭4KiBに制限する。正常停止は応答後にパイプEOFと子の終了を確認してPROC-FREE。例外時は所有する子だけへTERM、期限付き待ち、必要ならKILLと再待ちを行う。回収に失敗したらIDを保持し、成功と扱わない。

`prototypes/proc-binary-child.fs`はREAD-FILEでheader/bodyを受信し、同じ子で応答を繰り返す。不正header・長さ超過・途中EOFは診断をstderrへ出して終了1。header境界のEOFと正常停止は終了0。

## 通信試験

```powershell
sigma tests/proc-binary.fs
```

親子とも現在のWindows用Sigmaパスを使用し、リポジトリのルートをCWDにする。親試験は31件の正常応答・132チェック、終了0。WRITE-AVAILABLEの0件受理を実際に2回観測し、再試行を通った。通常応答には0/1/256/1598/35848/131072byte、同じ子での20回継続を含む。

- 1byteや7byteの送信、1byteや11byte等の受信上限で分割処理を確認。
- stdout応答と同時にstderrへ128KiBを出し、全量排出・保存4KiB・payload一致を確認。
- ヘッダーの連番・世代・時刻・長さ不一致を拒否。
- 停止操作とstdinの境界EOFは、子の状態2・終了0、強制停止なしでFREE。
- 不正要求はstdoutにframeが出ず、stderr診断・終了1。
- 宣言16byteに対し4byteだけ返すfixtureを途中EOFとして拒否。
- 応答を遅らせた子は全体期限で失敗し、TERM後に状態2・終了143・FREE。
- 明示KILLは状態2・終了137・FREE。
- 試験終了時の所有ID0と、対象子プロセスの残留0を確認。

子単体の18ケースも合格。最大128KiB、20frame継続、stderr負荷、正常EOF、不正magic/version/status/op/長さ、途中header/bodyを確認した。

親の初稿には、遅延fixtureでトップレベルIFを使った誤りと、試験用ヘッダー組み立ての余分な値があった。stderrのCOMPILE MODE ERRORと最終stack検査で特定し、修正後に再実行した。製品やSigmaの不具合とは扱わない。

## 限界と次の作業

通信ゲートは完了したが、音源のPCM・全状態一致、入力イベント、CPU側IRQ/読取り、実際の供給切れ、追加遅延、全体性能は未確認。OS資源不足やハンドル取得失敗の故障注入、TERMで止まらない場合のKILLフォールバックは今回実行していない。別OSのシグナル終了も未検証。

次は既存の同期音源を通常VMの子で動かし、同じ入力に対するPCM・値状態・処理時間を確認する。通信成立を速度改善や本体採用と読み替えない。製品src/play.fs、Sigma本体、48kHz・音量・PCMキュー閾値は変更しない。

証拠は`build/stdio-3261/`と`build/proc-binary-3261/`（parent-verified.log、child-results.json等）。私有共有先は`FM7emu/proc-binary-3261-20261219T1655`。ROM・ゲームは含めない。
