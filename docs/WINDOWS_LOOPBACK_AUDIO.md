# Windows実出力のloopback収録（2026-12-22）

> 現行のMED・Windows出力修正版の結果は[NATIVE_AUDIO_MED.md](NATIVE_AUDIO_MED.md)を参照。以下の旧実行体の結果・未導入という記述は当時の履歴として保持する。

> tick 0仕様へ変更後の再検証は[Windows再検証記録](NATIVE_AUDIO_PHASE0.md)を参照。以下の旧測定は当時の実行体に対する結果として保持する。

音声入力非対応モデルでComputer Useの収録を開始できなかったため、レモンの指示でWindows側の
NAudio/WASAPI収録器を作成して実行した。録音と数値解析は実施済み。聴感評価は未実施。

収録点は既定render endpointの **CABLE Input (VB-Audio Virtual Cable)**。
Console/Multimediaは同じendpointだった。volume=1/mute=falseが開始・終了で一致し、既定endpointも維持された。
音量・mute・出力先を変更する処理は使用していない。
これはこのデジタル出力点の検査であり、AudioLens等を経由した先や物理スピーカーの音の証明にはしない。

## 方法

- PATHからSigma 0.15.7を使用。収録後のversion取得時にも、実行体hashが両campaignの固定値と同じことを確認。
- NAudio.Wasapi **2.2.1**を固定。ライブラリの[ライセンス](../tools/audio-loopback/LICENSE.NAudio.txt)を保持。
- `IAudioCaptureClient.GetBuffer`のdevice位置・QPC時刻（100ns）・flagをpacketごとに保存。
  wavへは取得したdataだけを書き、未観測時間を架空の無音で補完しない。
- 専用コピーのaudio出力をtraceし、queue補正後に`SND-PCM-WRITE`が返した受理件数・受理PCM・UTC時刻・queue/underrunを保存。
  生の合成標本数と受理標本数を区別する。
- 本体CPU・表示・PCM送信を含む自作FM3音/SSG3音を、Forth/nativeのABBAで直列実行。
  受理PCMとloopback録音を位置合わせし、48kHz mono S16LEと、録音の48kHz stereo float32を数値として照合。
  raw source・実行体・recorder DLL等は各run前後のhash一致を確認した。
- 解析の正例として、数値コピーへ100msの0値区間を入れた場合と、packet一覧から1packetを取り除いた場合を確認。
  前者は信号の差、後者は未観測区間として検出した。元の録音は変更していない。

コードと手順は[収録器README](../tools/audio-loopback/README.md)、
[記録runner](../tools/record-native-audio.py)、[解析器](../tools/analyze-loopback-audio.py)を参照。
このtrace/収録には追加負荷がある。以前の非計測版の性能比較へ流用しない。

## 120frameの試走

全4回で受理PCMと録音左右の全標本が一致した。
受理標本数は順に100,512 / 100,516 / 100,520 / 100,628。
queue補正後の値なので、run間で同じ数を要求しない。
packet位置の欠落、比較区間のdiscontinuityとtimestamp errorはいずれも0。
証拠`build/loopback-capture/accepted-smoke/`。

## 600frameの収録

| 順 | backend | 受理標本 | 左右それぞれの全一致標本数 | 受理列との照合結果 | gap / underrun / lost |
|---|---|---:|---:|---|---|
| 1 | Forth | 482,552 | 473,194 | PCM出力開始部に差 | 0 / 0 / 797 |
| 2 | native | 483,396 | 483,396 | 全標本一致 | 0 / 0 / 0 |
| 3 | native | 483,393 | 483,393 | 全標本一致 | 0 / 0 / 0 |
| 4 | Forth | 483,349 | 481,910 | PCM出力開始部に差 | 0 / 0 / 0 |

カウンターは排出待ちに入る前の測定区間の値。
全4回ともpacket device位置は連続し、比較対象区間の録音discontinuity/timestamp errorは0だった。
nativeの相関は丸めて1.0、推定gain=1、残差RMS=0で、左右の各標本が受理列と完全一致した。
これをForth/native間の音源波形一致や、長時間の音切れ解消へ読み替えない。

### Forth版で記録した差

非ゼロの音声が始まった後を240標本（5ms）単位の**実データ一致**で追跡した。
Forth1では受理列の次の音声blockに対応しない0値blockが9個（合計45ms）、
Forth4では1個（5ms）挟まっていた。非ゼロblockは受理列の順に対応し、unknown blockは0だった。
先頭の意図した無音はblockの出所が曖昧なため、そこへ無理にsource番号を割り当てない。

| run | steady部の位置合わせ後の0値block位置 | 合計 |
|---|---|---:|
| Forth1 | 16–17、26–27、36–37、39、47、51（各block=5ms） | 45ms |
| Forth4 | 24 | 5ms |

差は位置合わせ後の先頭約0.26秒までに観測され、それ以降の標本は一致した。
これは一定の時刻差だけでは説明できない開始部の差として記録する。
単一の相関やfit gainだけを音量変更と解釈せず、全標本一致・block対応と併記する。
追加0値の前後でもpacket位置は連続していた。録音側の欠落を無音として埋めた結果ではない。
一方、受理PCMからこの出力点までのどの層が原因かは未特定であり、SigmaやVB-Cable単独の原因と断定しない。

Forth4はアプリ側のgap/underrun/lostが全0でも出力差を記録した。
PCM queueのカウンターだけを実出力の無音や不連続の証明にはできない。
Forth1のlost797標本も保持する。今回のnative2回の成功で、以前の18,000frameの供給切れ等を取り消さない。
#3070/#3291の原因調査は継続する。

## 証拠と再現

私有証拠は`build/loopback-capture/accepted-600/`。
各runの`capture.wav`、`packets.jsonl`、`accepted.pcm`、`child.log`、`capture.json`を保持した。
`analysis.json`は全一致件数・0値区間・block対応・packet連続性・UTC/QPC対応を含む。
`manifest.json`は固定入力hashとrun結果を保存し、収録時の実行体・sourceは`frozen-recorder/`に保持した。
WAV/PCM/ROM/生ログをGitやIssueへ添付しない。

```powershell
& tools/audio-loopback/build.ps1
python tools/prepare-native-audio.py --with-media
python tools/record-native-audio.py --frames 600 --label new-loopback
python tools/analyze-loopback-audio.py build/loopback-capture/new-loopback
```

`--require-exact`を解析へ付けると、今回のForth2回のような不一致を終了1として検出できる。
音質の許容閾値は新設していない。

結果は[Sigma Issue #12へ報告](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7933992326)し、投稿後に本文を再取得して照合した。
