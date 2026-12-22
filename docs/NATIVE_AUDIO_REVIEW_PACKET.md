# native音源・Windows独立レビュー依頼資料

この資料はメイン担当ロクが準備したレビュー依頼時の資料。対象はtque #3457。
2026-12-22に別担当のレビューが完了した。[独立レビュー結果](NATIVE_AUDIO_INDEPENDENT_REVIEW.md)を参照。
新たな確定不具合は見つからず、7検査の再実行も成功した。既知の8件の差と採用前条件は保持する。

## 固定した対象

- 私有adapter：[fm-card.fs](../prototypes/native-audio/fm-card.fs)
- 私有mixer：[synth.fs](../prototypes/native-audio/synth.fs)
- 時刻・比較モデル：[native_bus_contract.py](../tools/native_bus_contract.py)
- 実行体：PATHのSigma0.15.7、SHA256 `d8891ac47abe53fe2f3f652978db5483a15273ed1ff54f14a4c8843c291b7ad4`
- root HEAD：`de3f49c6dde430911c63e340f31f1c95fc2c3caf`。標準src・CLIは未変更。

測定時のsrcは私有 `build/native-audio-windows-final-20261222/source/` に保存。
新しい実行体・sourceへ置き換えた場合、この資料の測定結果をそのまま合格証拠へ流用しない。

## 読む資料と証拠

| 内容 | 記録 |
|---|---|
| 最新の長時間性能・MED波形・8件の分類 | [Windows比較結果](NATIVE_AUDIO_WINDOWS_RESULTS.md) |
| 追加待機なしの正常終了、600frame×8回の全標本一致 | [終了時排出検証](NATIVE_AUDIO_SHUTDOWN.md) |
| MED時刻、SSG、bus契約、短時間性能 | [MED検証](NATIVE_AUDIO_MED.md) |
| 以前の例外復旧不具合と修正 | [接続・比較記録](NATIVE_AUDIO_COMPARISON.md) |
| 全体計画とOSの分離 | [接続・比較計画](SIGMA_NATIVE_AUDIO_PLAN.md) |

主な私有データは `build/native-audio-windows-final-20261222/` と
`build/native-audio-shutdown-20261222/`、正常終了時の2つのloopback campaignに保存する。
全回帰の生の結果52/52・44/52と、8ファイルの失敗を確認すること。

## レビュー観点

1. **時刻とCPU/IRQ接続**：CPU→chipのfloor、deadline→CPUのceil、同tickの処理順を確認。
   RUN・READ・WRITE・INPUTの順と、未来のguest I/Oより先に生成しない設計を確認する。
   実6809のIRQ試験とTimer B/CSMの観測列で、必要な接続範囲を確認できているか評価する。
2. **FIFO・標本時刻**：16byteのYM2203 PARTS32、容量と再開、card/baseのordinal対応を確認。
   保留1標本の理由と境界検査が妥当か、FIFO枯渇・エラー時の進捗を見落としていないか確認する。
3. **混合**：SSG平均化、DC除去、FM/SSGゲイン、本体PSG/BEEP、飽和順を原実装と照合。
   同じ式を維持することと、異なる合成方式の音量・波形が同じであることを同一視しない。
4. **GPIO**：PB方向/出力shadowとPA入力、コールバック時刻、read時の外部入力を確認。
5. **所有権と寿命**：生成・破棄・失敗・ABORT、reset、音声装置再開、SAVESYS起動時のhandle置換を確認。
   guest resetと装置close/openを区別し、無関係な所有者のhandleを破棄しないことを確認する。
6. **例外とcallback**：sink拒否時に次標本を消費しないこと、callback後のlive/ring検査、reset時の挙動を確認。
   現行検査で何を許容しているかを読み、無制限な再入可能性まで保証した扱いにしない。
7. **比較の独立性**：busモデルは自作fixture専用で、各版のtimer位相を明示している。
   非timer statusは両版一致を要求し、IRQ/期限/BUSY/時計の負例を検出する。差を隠す期待値更新になっていないか確認する。
8. **結果の範囲**：長時間カウンター、loopback全標本一致、WAV差分、聴感・A/V同期を分けて評価する。

## 残る8ファイルと判断事項

6件は旧Forthのphase/timer/context/codecを直接利用する試作・内部検査。
nativeに同じ内部状態保存や旧並列音源プロトコルが実装されたという証拠にはしない。
2件は先頭SSG周期と任意時刻のsink件数。診断値・根拠はWindows比較結果に記載した。

これらを削除・skipせず、意味の違いが妥当か、標準採用前に何を追加確認すべきか判断する。
SAVESYSの起動時再生成を、native chipの途中状態保存・復元と混同しない。
正常終了時排出の証拠は明示したengine drain後の終了経路であり、未排出CLOSEや強制終了の保証ではない。

## 実施上の条件

source・保存ログを主に確認し、必要な再現試験は性能測定と重ねない。
Sigma本体の変更・ビルド・インストール、標準src/CLIへの反映、commit/tag/push、他OSの準備・実行は行わない。
ROM・生PCM/WAV・ログは公開しない。tque更新と外部Issueへの投稿はメイン担当へ戻す。

報告は、確認した範囲、具体的な指摘と根拠、追加検査の必要性、残る不確実性を分ける。
指摘なしの場合も、標準採用や全OS・聴感の合格を意味するとは書かない。
