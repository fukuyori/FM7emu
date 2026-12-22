# MED・Windows出力修正版の再検証（2026-12-22）

> 現行D889版の18,000frame比較と再生成WAVは[NATIVE_AUDIO_WINDOWS_RESULTS.md](NATIVE_AUDIO_WINDOWS_RESULTS.md)を参照。以下の「18,000frame未実施」は当時の工程の記録。

> 最新のWindows終了時排出修正版は[NATIVE_AUDIO_SHUTDOWN.md](NATIVE_AUDIO_SHUTDOWN.md)を参照。以下の100ms追加待機付き収録は旧実行体の記録として保持する。

レモンがインストールした対応版をPATHから使用した。
実行体は `C:\Program Files\FORTH Sigma\sigma.exe`、版表示0.15.7、SHA256は
`e0bf80dd3042890724bccf972483def9750f231f0d03a97939fd226704f0bab1`。
Sigma本体の変更・ビルド・インストールは行っていない。標準srcと製品CLIも変更していない。

[MED化](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7936024862)と
[WindowsのwaveOut出力修正](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7936485002)を受けた再検証。
以前のMIN版の結果は[NATIVE_AUDIO_PHASE0.md](NATIVE_AUDIO_PHASE0.md)に保持する。

## MEDへの追従

[phase0-check.fs](../prototypes/native-audio/phase0-check.fs)の期待時刻を、
MINのプリスケーラー3の不等間隔から、全プリスケーラーで均等なMED時刻へ変更した。
YM2203はFM計算がtick 0から12×prescaleごと、YM2608は24×prescaleごと。
期限は始動tickと、それまでのFM計算回数から求め、API戻り値だけを補正する実装にはしていない。

- YM2203の開始tick 0〜1152 × prescale6/3/2、計3,459条件が一致。
- YM2608の開始tick 0〜2304 × prescale6/3/2、計6,915条件が一致。
- tick14でprescale3、tick496でTimer B値1、tick532で始動する再現は、期限146872、tick146928でstatus=2とIRQを確認。
- 作成・RESET、Timer B初回満了直前/同tickと次周期、Timer Aも含め、10,388成功/0失敗。
- 時刻境界3,004条件・3,012検査、API受け入れ144,035検査、その他の分割・容量不足・例外復旧・再開も成功。

全回帰はForth52/52、native44/52。失敗8ファイルの集合はMIN版と同じで、検査の削除や成功への置換はしていない。
SAVESYS後の辞書検査と実ROM・headless180frame起動も成功し、Readyと終了後のhandle破棄を確認した。

ただしfm-card.fs内の失敗箇所は変わった。旧MINでは音量書込み直後の保持標本、新MEDでは先頭周期の範囲検査が失敗した。
新MEDの診断値は先頭周期5,160 CPU cycle・8遷移、旧Forth用期待範囲は5,200〜5,220 cycle。
「同じ8ファイル」を、内部の失敗箇所まで同じという意味にはしていない。
[native用SSG周期検査](../prototypes/native-audio/ssg-period-check.fs)を追加し、公開PCMの定常周期を独立に確認した。
1秒48,000frameのSSG Aから立上り385個を記録。初期3立上りを除いた全379区間で、3周期が375frameと厳密一致した。
これは定常384Hz（tone値100、入力1,228,800Hz）の式と一致する。先頭周期の互換差は残し、legacy検査を成功へ置き換えていない。

## bus traceの判定基準

受け入れ済みのtick0順序(a)へ、比較期待値を合わせた。標準Forth実装は変更していない。
[比較モデル](../tools/native_bus_contract.py)は、自作bus-trace.fsの全12case・各258行を対象に、
CPU→chip時刻、Timer A/Bの期限・status・IRQを整数式から求める。
従来Forth側はtick0書込み前のFM計算回数0、native側は1として、それぞれ全3,096行を検査する。
BUSY等の非タイマーstatusは両版での一致を引き続き要求する。

生の差791行はJSONとログへそのまま残した。両方の明示した時刻基準には全行一致し、
IRQ・期限・BUSY・chip時計をそれぞれ1か所変えた負例では不一致を検出した。
比較runnerは全個別検査とこの基準照合の成功で終了0となった。
この判定変更は、理由を確認せずに差を無視するものではなく、採用したtick0基準への期待値の更新である。

[timing-check.fs](../prototypes/native-audio/timing-check.fs)は、MEDの4:3 SSGリサンプラーへ説明を更新した。
最初の公開PCMはchip tick26で取得可能になる契約と、書込み前の保持標本は変わらないこと、
次の公開PCMが0に整定する検査はそのまま成功した。
MIN版の192条件の差を許容する検査は、MEDの期待値へ置き換えた。旧検査source・結果は私有証拠に保存している。

## 600frame ABBA実出力収録

NAudio.Wasapi 2.2.1、既定CABLE Input、48kHz stereo float32のWASAPI loopbackを使用した。
ウィンドウと各frameの表示更新を含む既存benchmark経路でForth/native/native/Forthを直列実行。
先入れ100msとアプリのキュー閾値は変更していない。各runで実際に受理したPCMを比較基準とした。

| run | backend | 受理標本 | 左右それぞれの一致標本数 | gap / underrun / lost |
|---|---|---:|---:|---|
| 1 | Forth | 483,867 | 483,867 | 0 / 0 / 0 |
| 2 | native | 483,836 | 483,836 | 0 / 0 / 0 |
| 3 | native | 483,837 | 483,837 | 0 / 0 / 0 |
| 4 | Forth | 483,875 | 483,875 | 0 / 0 / 0 |

**4回とも左右の全標本一致、gain=1、残差RMS=0。非ゼロ音声block間の追加0値区間は0。**
packet位置の欠落と比較区間のdiscontinuity/timestamp errorも全0。
endpoint・既定出力・volume/muteは前後一致し、実行体・source等の固定入力hashも前後一致した。
旧MIN版のPCMは流用していない。受理標本数には先入れとキュー補正が含まれるため、run間の件数一致は要求しない。

解析器は元から全標本一致で判定する。今回、1標本以上の0値区間も一覧へ追加し、
36標本と80標本の0値区間を数値コピーへ入れる検出確認を加えた。両方を検出した。
既存の5ms以上の一覧は表示用であり、短い差を許容する閾値にはしていない。

エンジンqueued=0を上限付きで待ってから100ms待つ排出手順で、最後の受理標本まで一致した。
排出待ちなしのcloseや他負荷での末尾欠落まで解消した扱いにはしない。
収録直前に別のSigma試験プロセス1個が存在したことを条件として保存した。
録音・trace負荷を含むため、この収録を非計測の性能比較へ流用しない。

## 出力遅延の扱い

Sigma側は10ms×8個を先渡しし、一時停止中に8個を渡してから再生する形へ変更した。
設計上、装置先渡しは40msから80msへ増える。QUEUEDに装置側80msは含まれない。
データの連続性を回復するこの変更は受け入れた。アプリ側の先入れ量・閾値は維持した。

UTC書込み時刻とpacketのQPC位置を使い、最初の1秒を除くWRITEから対応する最初の標本が
CABLE出力点へ届くまでの時間を求めた。run別中央値は次のとおり。

| run | backend | WRITE→CABLE出力の中央値 |
|---|---|---:|
| 1 | Forth | 267.367ms |
| 2 | native | 272.839ms |
| 3 | native | 260.621ms |
| 4 | Forth | 269.283ms |

この値はエンジンキュー待ち・Windows出力・CABLE経路を含む。
旧40ms版の全標本一致runの中央値261.394〜281.087msと範囲が重なり、
この比較から装置先渡しの40ms増だけを独立に確認したとは言えない。
WRITE直前のQUEUEDを差し引いた参考値も私有JSONへ保存したが、同時刻の消費側の値ではなく、装置遅延そのものではない。
映像提示との同時測定、物理スピーカー、操作感・聴感は未検証。A/V同期に問題がないとは断定しない。

## MED版の短時間性能比較

録音器・受理traceを動かさない600frame ABBAを実行した。
最初の試行では前後で別のSigma試験が終了していたため、条件変化のある参考記録として残した。
その後、前後に別のSigmaプロセスがない状態で再測定した結果が以下。

| 指標（各backend 2回平均） | Forth | native | 変化 |
|---|---:|---:|---:|
| frame末尾の音源生成 | 4.076143ms | 1.422032ms | 65.11%減 |
| 全process CPU時間 | 6.812500秒 | 4.554688秒 | 33.14%減 |

4回すべてgap/underrun/lost=0。固定入力hashは前後一致。
CPU時間は起動・180frame準備・終了を含む短時間の値で、MIN版の18,000frame測定の30.87%減との優劣や、
MED化による増減率は判断しない。FPSの向上率でもない。MED版の18,000frame計測は今回実施していない。
証拠 `build/native-audio-compare/bench-med-waveout80-windows-600-clean/`。
条件変化のあった初回は `bench-med-waveout80-windows-600/` に分けて保持した。

## 記録と再現

[Issue #12へ再収録結果と受入れを報告](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7936671284)し、投稿後の本文一致を確認した。
私有証拠は `build/native-audio-med-20261222/` と
`build/loopback-capture/med-waveout80-600-20261222/`。生PCM/WAV/ROM/ログは公開添付しない。

```powershell
python tools/prepare-native-audio.py --with-media
python tools/check-native-audio.py
python tools/record-native-audio.py --frames 600 --label unique-med-waveout
python tools/analyze-loopback-audio.py build/loopback-capture/unique-med-waveout --require-exact
```

比較runnerは生のbus traceの差を保存し、どちらかの宣言した時刻基準と異なれば終了1を返す。
従来Forth版のtick0での書込み順との互換差は保持し、全回帰44/52を全成功へ置き換えない。
標準音源への切替は別判断。現在はWindowsのみ確認し、Linux/macOSの環境は各独立タスクの着手時に準備する。

[全回帰・SSG・bus基準・短時間性能もIssueへ追記](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7936884933)し、本文一致を確認した。コミット・プッシュは行っていない。
