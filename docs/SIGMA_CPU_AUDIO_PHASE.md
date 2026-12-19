# CPU側phase計数の独立試作（#3309）

2026-12-19。[分担設計](SIGMA_AUDIO_PROCESS_DESIGN.md)で未検証だった、operator計算なしのnative tick計数を独立して照合した。製品playerには接続していない。

## 試作の範囲

`prototypes/cpu-audio-phase.fs`は既存の公開`OPH-BEFORE`と`OPH-SAMPLE`を使い、指定master tickまでのgrid/index/native tickをまとめて進める。FM operator、SSG clock、PCM生成を呼ばない。時刻の単位はOPN master tickで、CPU tickの換算やbusのレジスタ解釈は呼出し側の責任とする。

`CPU-PHASE-SCALE!`はFM bus用の「旧scaleで指定時刻のsampleまで消費→未来のscaleを変更」という意味。未消費sampleより前にscaleを変える一般の`OPH-SCALE!`の置換ではない。同時刻に処理済みのsampleは再処理しない。

公開APIのguardを使い、scratchへコピーして全処理に成功したときだけ元の5値を更新する。MARKは呼出し側の自己参照を保持する。範囲外やoverflowでは元状態を変えない。scratchと同一・前後に重なるphase引数は、MARKを読む前に拒否する。

この試作は単一owner・非再入の静的scratchを使う。workspaceと補助語は内部用で、他threadやcallbackからの再入・共有は対象外。本体向けのowner管理やAPI公開範囲は別段階とする。

## 照合結果

Windows Sigma0.15.5で`tests/cpu-audio-phase.fs`を実行し、既存の通常`FM-CARD-TO`が更新するphaseとの**5837ケース**一致を含む**5857チェック、失敗0、stack0、終了0**。

- 時刻0、同時刻の再同期、grid内外、同時刻prescale切替を比較。
- 6→3→2と戻り・同じ指定を含む連続区間を比較。prescale decoder自体の独立試験ではない。
- indexを2^32−1/−2/−17へ設定した人工状態でwrap境界を比較。実時間で2^32sampleを運転した試験ではない。
- 負時刻、時刻逆行、不正scale、NULL、最大時刻・native count overflow、次grid加算overflow、scratch aliasを拒否。
- advance途中で失敗する場合も、元phaseの全byteが保持されることを確認。

参照側は通常のカード更新を使い、試作の一括計数を参照側へ流用していない。レビューでFM bus専用の意味とscratch aliasの条件を指摘され、説明と重複拒否を追加した後に最終試験を再実行した。

```powershell
sigma tests/cpu-audio-phase.fs
```

初稿の語彙順/語彙名の誤りは修正し、失敗ログと最終合格ログを分けた。最終証拠は`build/cpu-audio-phase-3309/check-guard-final.log`と`.err`。

## 未確認

CPU可視timer/IRQ/BUSY/portのshadow、timerとnative同時刻の全体順序、CSM、CPU命令実行、MAIN/SUBイベント再演、子との並行、host音声停止は未統合。phase計数の一致はこれらの合格を意味しない。性能測定・高速化の実証もしていない。製品`src/`、Sigma、音量・48kHz・キュー閾値は未変更。
