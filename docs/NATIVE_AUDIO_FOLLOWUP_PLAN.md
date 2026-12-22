# native音源の次工程と判断事項

2026-12-22。Windowsの私有比較と[独立レビュー](NATIVE_AUDIO_INDEPENDENT_REVIEW.md)を終えた時点の計画。製品の標準音源は既存Forth版を維持する。

| タスク | 担当・開始条件 | 対応方法 |
|---|---|---|
| #3455 Linux比較 | 比較・検証工程完了。[Linux結果](NATIVE_AUDIO_LINUX_RESULTS.md) | CPU43.92%減、native本収録4回全標本一致。Forth側3回の音声不一致を[Issue1](https://github.com/fukuyori/FM7emu/issues/1)/#3548に分離し、全体合格にはしていない |
| #3456 macOS比較 | 完了。機能・保存起動・layout修正・長時間性能・デジタル出力の結果は[Mac結果](NATIVE_AUDIO_MACOS_RESULTS.md) | 600frame×8回が全標本一致・尾部欠落0。末尾GEN53.54%短縮、全体CPU1.62%増。既知8回帰差は維持して#3458へ渡す |
| #3039 カード有効・無効の聴取 | 完了。2026-12-22、レモンが両版を聴取して「問題無し」と回答 | [聴取記録](CARD_LISTENING_WINDOWS.md)。起動時カード有無の4区間比較。既存の単音・和音の音量バランスとゲインを維持する |
| #3458 全OSの採用案 | [採用案](NATIVE_AUDIO_ADOPTION_PROPOSAL.md)を作成。レモンが反映方式を決定 | Forth既定・native選択式を推奨。既知8互換差とLinux Forth新課題を区別し、方針決定後に製品への実装手順を具体化する |

## 採用時に先に決めること

- 旧context/phase/timer/codecへ依存する6試験の機能を製品として提供するか。SAVESYSで検証した起動時のhandle再生成と、途中状態の保存・復元を分ける。
- SSG先頭周期の基準と、二重floorにより本体より1標本遅れる場合のsink件数契約。単に期待値を緩めたりguest時刻を先へ進めたりしない。
- sink正常復帰はchunkの論理的処理完了を意味する。hostの全標本受理とは区別し、意図的dropはAUDIO-LOSTへ記録する。例外後の全chunk再送は副作用がない場合に限定し、sinkからの再入は保証範囲に含めない。

方式の候補は、既存Forthを既定にしたnative選択式、nativeを既定にしたForth選択式、比較候補のまま継続の3つ。現時点の推奨は既存Forthを既定にした選択式。WindowsではCPU負荷改善を測定できた一方、既知の互換差が残るため。全OS結果の集約前に標準採用を確定しない。

採用後は実際の製品entry/cleanupで回帰、drain、保存起動を検査し、CLIの実helpと説明書を揃える。release-buildとInno Setupのスクリプトは採用後の製品entry・配置を基に実装し、`-Sign`と`CODESIGN_CERT`で実行体・installer・uninstallerを署名する。更新対象は[version checklist](version-update-checklist.md)に記録する。タグ・リリース公開は別途指示を受ける。

## 現在の収録で判断できる範囲

Windowsの収録はCABLE Inputのデジタル出力。物理スピーカーの音と画面を同時に収録したものではない。物理出力・A/V同期の合否を必要とする場合は、#3458で目的と判定基準を決め、入力機器と映像・音声の時刻を揃える測定タスクを登録してから実行する。現在のloopback結果だけでは判定できない。新たなゲーム動作確認を必須条件には加えない。
