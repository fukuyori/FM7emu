# Windows native音源の比較結果（2026-12-22）

Windowsの私有YM2203実装について、現在のMED・終了時排出修正版で長時間測定と波形比較を完了した。
標準src・製品CLIは変更していない。標準採用は別判断。

実行体はPATHの `C:\Program Files\FORTH Sigma\sigma.exe`、版表示0.15.7、SHA256
`d8891ac47abe53fe2f3f652978db5483a15273ed1ff54f14a4c8843c291b7ad4`。
リポジトリHEADは `de3f49c6dde430911c63e340f31f1c95fc2c3caf`。
Sigma本体のビルド・インストールは行っていない。

## 18,000frame ABBA

別のSigma音声試験が動作していた最初の開始試行は、preflightで止めた。
別のSigmaプロセスがない状態を確認してから開始し、終了後も0件だった。
測定中に追加試験や実装編集は行わず、各run前後でruntime・src・ROM・benchmarkのhashを照合した。

| run | backend | frame | process CPU | gap / underrun / lost |
|---|---|---:|---:|---|
| 1 | Forth | 18,000 | 158.281250秒 | 0 / 0 / 0 |
| 2 | native | 18,000 | 111.937500秒 | 0 / 0 / 0 |
| 3 | native | 18,000 | 106.109375秒 | 0 / 0 / 0 |
| 4 | Forth | 18,000 | 164.140625秒 | 0 / 0 / 0 |

全runの測定区間の送出標本は14,374,368。全72,000行の時刻データがそろい、負の区間時間はなかった。

| 指標（各backend 2回平均） | Forth | native | 変化 |
|---|---:|---:|---:|
| frame末尾の音源生成 | 4.196569ms | 1.452123ms | 65.40%減 |
| Sigma process CPU時間 | 161.210938秒 | 109.023438秒 | 32.37%減 |
| 速度制御込みframe全体 | 16.636323ms | 16.636234ms | ほぼ同じ |

process CPUは起動・180frame準備・終了を含み、PC全体のCPU使用率ではない。
末尾生成時間はguest I/O中の音源同期をすべて含む値ではない。FPS向上率でもない。
CPU動作周波数を固定・連続測定した比較ではなく、このWindows機・負荷・観測条件の結果である。
別時刻に測った旧MIN版や600frame版との差から、MED化単独の増減率を求めない。

この長時間測定は録音器・受理traceを動かしていない。カウンターはcleanup前の値であり、
実出力の全標本一致や末尾までの排出は別の[収録結果](NATIVE_AUDIO_SHUTDOWN.md)で確認した。
過去のgap/underrun/lostの記録は削除せず、今回の成功で取り消さない。

## MED版で4秒WAVを再生成

自作列 `tools/fm-sound-check.fs` を両版で実行した。両方とも48kHz mono S16LE、192,000標本、クリップ0。
共有ディレクトリーにあった旧WAVと集計は退避し、新しいruntimeの結果を別保存した。

| 区間 | Forth RMS | native RMS | 差分RMS | 異なる標本数 |
|---|---:|---:|---:|---:|
| FM単音列・間の無音（90,000標本） | 646.485266 | 646.485266 | 0 | 0 |
| カードSSG列（54,000標本） | 342.743677 | 341.815371 | 28.341954 | 22,996 |
| 全音源混合（48,000標本） | 7,082.723269 | 7,078.748515 | 49.105993 | 47,668 |

このFM列は全標本一致した。SSG・混合には差が残る。
旧MIN版で記録した大きな混合RMS差を、現在のMED版の値へ流用しない。
この数値から聴感の同一性や許容差を決めず、ゲインの自動変更・正規化もしていない。

## 8ファイルの失敗の整理

既存全回帰の結果はForth52/52、native44/52のまま保存する。
同一runtimeと実装hashを確認し、[前工程の回帰・保存起動結果](NATIVE_AUDIO_SHUTDOWN.md)を参照した。
この工程で全52試験を再実行したという扱いにはしない。

| ファイル | 区別 | 実際に確認した内容 |
|---|---|---|
| audio-task-prototype.fs | Forth内部構造 | audio-task-stateがFM-CARD-TIMERへ依存 |
| cpu-audio-phase.fs | Forth内部構造 | FM-CARD-PHASEとOPH内部フィールドへ依存 |
| fm-batch.fs | Forth内部構造 | 旧context破壊時の部分更新・例外順序とFM-CARD-PHASEへ依存 |
| fm-phase.fs | Forth内部構造 | FM-CARD-PHASEへ依存 |
| proc-audio-reference.fs | Forth内部構造 | audio-task-stateの旧状態保存形式へ依存 |
| proc-audio.fs | Forth内部構造 | audio-task-stateの旧状態保存形式へ依存 |
| fm-card.fs | 公開動作の差 | 先頭SSG周期5,160 CPU cycle、旧期待5,200〜5,220の範囲外 |
| music.fs | 公開動作の差 | 最終時刻のsink標本数が旧期待より1件少ない |

内部構造の6件をnativeの状態保存・並列音源に対応済みとはしない。
旧codecをnative handleへ当てはめたり、旧試験を削除・skip・成功へ置換したりしていない。
SAVESYSで検証したのは起動時のchip再生成であり、音源内部の途中状態を保存・復元する機能とは異なる。

music.fsを元にした私有診断では、元の失敗assertを残して次の値を記録した。

| 観測 | 値 |
|---|---:|
| 最終CPU時刻 | 33,274,000 |
| 本体生成標本 | 798,576 |
| native生成・消費・sink標本 | 各798,575 |
| 本体保留 | 1 |
| 診断で対象時刻を1 CPU cycle先へ進めた後 | sink798,576・本体保留0 |

native件数は `floor(floor(cpu×1228800/2000000)×48000/1228800)` に一致する。
診断で時刻を進めたことを製品の修正とはせず、guest I/Oより未来の音を生成しない実装を維持した。
SSG先頭周期も私有診断で5,160 cycle・8遷移を再確認した。
定常周期は既存native検査で384Hzに一致するが、先頭の互換差を解消した扱いにはしない。

## 記録・次の工程

私有証拠は `build/native-audio-windows-final-20261222/` と
`build/native-audio-compare/bench-windows-med-final-18000-20261222/`。
raw source、各runログ・JSON、WAV、診断source・ログ、hashを保存した。
生PCM/WAV/ROM/ログは公開添付しない。公開対象は候補source・検証ツール・結果文書に限定する。

実装・比較・検査の実施結果と、8件を含む全互換性・標準採用の判定を分ける。
[独立レビュー](NATIVE_AUDIO_INDEPENDENT_REVIEW.md)は完了。新たな確定不具合は見つからず、7検査の再実行も成功した。
8件の差とcallback契約を含む採用前条件は[次工程](NATIVE_AUDIO_FOLLOWUP_PLAN.md)へ引き継ぐ。
Linux/macOSは独立した確認タスクとし、そのタスク実行時に環境を準備する。
