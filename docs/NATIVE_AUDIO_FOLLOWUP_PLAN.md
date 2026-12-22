# native音源の次工程と判断事項

2026-12-22。比較と[独立レビュー](NATIVE_AUDIO_INDEPENDENT_REVIEW.md)を経て、レモンがForth既定・native選択式を承認。#3550で製品へ反映し、[製品統合結果](NATIVE_AUDIO_PRODUCT_RESULTS.md)へ記録した。Linux Forth供給切れの#3548/Issue1は別課題として残す。

| タスク | 担当・開始条件 | 対応方法 |
|---|---|---|
| #3455 Linux比較 | 比較・検証工程完了。[Linux結果](NATIVE_AUDIO_LINUX_RESULTS.md) | CPU43.92%減、native本収録4回全標本一致。Forth側3回の音声不一致を[Issue1](https://github.com/fukuyori/FM7emu/issues/1)/#3548に分離し、全体合格にはしていない |
| #3456 macOS比較 | 完了。機能・保存起動・layout修正・長時間性能・デジタル出力の結果は[Mac結果](NATIVE_AUDIO_MACOS_RESULTS.md) | 600frame×8回が全標本一致・尾部欠落0。末尾GEN53.54%短縮、全体CPU1.62%増。既知8回帰差は維持して#3458へ渡す |
| #3039 カード有効・無効の聴取 | 完了。2026-12-22、レモンが両版を聴取して「問題無し」と回答 | [聴取記録](CARD_LISTENING_WINDOWS.md)。起動時カード有無の4区間比較。既存の単音・和音の音量バランスとゲインを維持する |
| #3458 全OSの採用案 | [採用案](NATIVE_AUDIO_ADOPTION_PROPOSAL.md)の推奨を#3549で承認 | #3550で起動時選択を実装。既知8互換差とLinux Forth新課題を区別し、3OSの製品検査とWindows実出力を確認した |

## 選択式で維持する互換範囲

- 旧context/phase/timer/codecへ依存する6試験はForth方式で維持する。nativeには同じ内部状態保存や旧並列プロトコルを追加せず、SAVESYS起動時のhandle再生成と途中状態保存を分ける。
- nativeの先頭SSG周期と任意時刻のsink件数の差は既知の境界として保持する。chipの有効時刻に達していない1標本を保留し、単に期待値を緩めたりguest時刻を先へ進めたりしない。
- sink正常復帰はchunkの論理的処理完了を意味する。hostの全標本受理とは区別し、意図的dropはAUDIO-LOSTへ記録する。例外後の全chunk再送は副作用がない場合に限定し、sinkからの再入は保証範囲に含めない。

方式は既存Forthを既定にしたnative選択式で確定した。nativeを既定に切り替えたものではない。使い方と内部境界は[音源の選択](NATIVE_AUDIO_SELECTION.md)を参照。

製品entry/cleanup・回帰・drain・保存起動・CLI実helpの結果は[製品統合結果](NATIVE_AUDIO_PRODUCT_RESULTS.md)、release-buildとInno Setup・署名のスクリプトは[配布手順](../installer/BUILD.md)へ記録した。更新対象は[version checklist](version-update-checklist.md)に記録する。タグ・リリース公開は別途指示を受ける。

## 現在の収録で判断できる範囲

Windowsの収録はCABLE Inputのデジタル出力。物理スピーカーの音と画面を同時に収録したものではない。物理出力・A/V同期の合否を必要とする場合は、#3458で目的と判定基準を決め、入力機器と映像・音声の時刻を揃える測定タスクを登録してから実行する。現在のloopback結果だけでは判定できない。新たなゲーム動作確認を必須条件には加えない。
