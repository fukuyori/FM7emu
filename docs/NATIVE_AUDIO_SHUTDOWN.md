# Windows正常終了時の音声排出を再検証（2026-12-22）

[Sigma Issue #12の終了時修正報告](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7940097059)を受け、
レモンが導入したPATH上の対応版で確認した。実行体は
`C:\Program Files\FORTH Sigma\sigma.exe`、版表示0.15.7、SHA256は
`d8891ac47abe53fe2f3f652978db5483a15273ed1ff54f14a4c8843c291b7ad4`。
Sigma本体の変更・ビルド・インストールは行っていない。

以前の[MED・Windows出力の検証](NATIVE_AUDIO_MED.md)は排出後100ms待っていた。
今回の修正はエンジン消費後の装置側の残りを正常終了時に排出するものなので、この追加待機を外して検証した。

## 2種類の正常終了経路

[収録runner](../tools/record-native-audio.py)に終了方式を追加した。

| exit-mode | 排出と終了 | 追加の100ms待機 |
|---|---|---|
| queued | QUEUED=0を上限2秒で待ち、CLOSE・window cleanup・BYE | なし |
| stop1 | `1 2000 pcm SND-PCM-STOP`の成功を確認し、CLOSE・window cleanup・BYE | なし |
| wait100 | 以前と同じqueue排出＋100ms後にcleanup | あり（旧収録再現用・省略時の既定値） |

queued/stop1は受理PCMファイルとtraceを**排出・closeより前**に書き出す。
close後にファイル出力が待ち時間を作る経路を避け、close後にアプリが固定時間待つ処理は入れていない。
排出失敗・timeoutは試験失敗とする。標準srcと製品CLIの終了処理は変更していない。

## 600frame ABBAの収録結果

NAudio.Wasapi 2.2.1、既定CABLE Input、48kHz stereo float32のWASAPI loopback。
先入れ100ms、アプリのqueue閾値、ウィンドウとframeごとの表示更新を含む負荷は維持した。
各終了方式でForth/native/native/Forthの600frameを直列収録した。

| 終了方式 | run | backend | 受理標本＝左右それぞれの一致標本数 |
|---|---:|---|---:|
| queued | 1 | Forth | 483,929 |
| queued | 2 | native | 483,822 |
| queued | 3 | native | 483,836 |
| queued | 4 | Forth | 483,858 |
| stop1 | 1 | Forth | 483,901 |
| stop1 | 2 | native | 483,829 |
| stop1 | 3 | native | 483,889 |
| stop1 | 4 | Forth | 483,915 |

**全8回で、最後の受理標本まで左右の全標本一致、gain=1・残差RMS=0。**
追加0値区間、packet位置の欠落、比較区間のdiscontinuity/timestamp errorは全0。
volume/mute・endpoint・既定出力と固定入力hashも前後一致した。
旧PCMの流用や、未観測時間を0で埋める処理は使っていない。

解析器へ、末尾80msを0にした数値コピーの負例を追加した。
位置合わせをやり直しても全標本一致にならないことを確認し、原録音は変更していない。
5ms未満を許容する判定ではなく、36/80標本の0値を検出する確認も維持した。

## カウンターの取得時点

測定区間終了時（排出前）のgap/underrun/lostは全8回0/0/0だった。
今回、排出後のqueued/underrunも別に記録した。

| 終了方式 | 排出後queued | 排出後underrun |
|---|---:|---:|
| queued | 全4回0 | 全4回1 |
| stop1 | 全4回0 | 全4回0 |

QUEUEDの自然排出は意図したdrainを宣言しないため、空になった終端でunderrunが数えられる。
mode1はdrainingを宣言するため、この終端の空きを数えない。SigmaのStream.sampleの実装と整合する。
どちらも受理列内の追加無音・末尾欠落はなく、排出前の値と終端の値を同一視しない。

## 終了までの時間

| 終了方式 | エンジン排出時間 | close直前→子process終了の観測 |
|---|---:|---:|
| queued | 106.056〜128.099ms | 154.429〜172.394ms |
| stop1 | 133.819〜149.844ms | 126.073〜156.320ms |

後者はwindow cleanupとSigma全体の正常終了を含む。
収録器の2ms polling、UTC/QPC校正の誤差もあるため、PCM-CLOSE単体やSigma内部の待機時間そのものとはしない。
以前の実行体との同一条件の終了時間差は測定していない。

## 範囲と記録

この実行体で全回帰も再実行し、Forth52/52、native44/52だった。失敗8ファイルの集合は前回と同じ。
API・MED時刻・SSG定常周期・分割/容量不足再開・例外復旧・寿命とbus時刻基準の個別検査は成功した。
SAVESYS辞書と実ROMheadless180frameのReady・handle破棄も再確認した。

Windowsでエンジンを排出した後のPCM正常終了について、今回の修正を受け入れた。
未排出CLOSE、STOP mode0、Ctrl+C・異常終了、PLAY、物理スピーカーや他OSの確認へは広げない。
Linux/macOSの確認は各独立タスクの着手時に環境を準備し、今回は実行していない。

[Issueへ8回の結果を報告](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7940345213)し、投稿後の本文一致を確認した。
私有証拠は `build/native-audio-shutdown-20261222/`、
`build/loopback-capture/shutdown-queued-600-20261222/`、
`build/loopback-capture/shutdown-stop1-600-20261222/`。生PCM/WAV/ROM/ログはGitやIssueへ公開添付しない。

```powershell
python tools/prepare-native-audio.py --with-media
python tools/record-native-audio.py --frames 600 --label new-shutdown-stop1 --exit-mode stop1
python tools/analyze-loopback-audio.py build/loopback-capture/new-shutdown-stop1 --require-exact
```

queued経路の再現は`--exit-mode queued`を指定し、labelは別名にする。

[全回帰と保存起動の結果も追記](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7940446694)し、本文一致を確認した。コミット・プッシュは行っていない。
