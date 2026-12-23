# FM音源の選択

既定は従来のForth音源。起動時に`--fm-engine forth`または`--fm-engine native`で選択する。単体実行ファイルも同じ引数を使う。

```powershell
sigma play.fs --fm-engine native
sigma play.fs --fm-engine forth
```

nativeにはYMFMの必要APIを有効にしたSigma 0.15.7を使う。`--fm`/`--no-fm`はカードの有無、`--fm-engine`は実装方式の選択であり独立している。本体PSG・BEEP、48kHz出力、既存のゲイン・飽和順は維持する。実行中の画面には方式変更の操作を加えず、選択は起動引数で行う。

## 接続と資源

`src/fm-engine.fs`に、検証したnative adapter/mixerと選択用deferをまとめた。従来の`fm-card.fs`/`synth.fs`の算法は変えていない。カードの共有変数、GPIO callback、出力buffer/sinkを両方式で使い、各方式の内部関数は自分の実装を直接呼ぶ。必要API語が揃わなければnative部を読み込まず、選択をエラーにしてForthを維持する。自動的な方式変更で起動指定を隠さない。

native chipは選択だけでは生成せず、resetで作成する。方式選択は前の方式の資源を閉じる。製品の起動入口は保存済みhost handleの番号を引き継がず、引数から選び直す。正常終了・実行失敗・排出失敗では、通常cleanupの成否にかかわらずnative chipの解放を試み、実行側の最初のエラーを保持する。正常終了はPCMのSTOP mode1を上限2秒で待ち、その後CLOSEする。設定画面の一時停止や装置再開でguest chipを初期化する処理は加えていない。

SAVESYSの製品入口は`src/product-entry.fs`。これは新しい起動時の再初期化を行うもので、native chipの途中状態を旧Forth codecへ保存・復元する機能ではない。先頭SSG周期や任意時刻のsink件数の違いを含む[既知8差](NATIVE_AUDIO_ADOPTION_PROPOSAL.md)を維持する。sinkの正常復帰はchunkの論理的処理完了、意図的dropはAUDIO-LOSTへ記録する。副作用のある失敗後の無条件再送や、sinkからの任意再入を保証するものではない。

## 検証記録

IRQ接続修正後の最終sourceでWindows/Linux/macOSそれぞれ全54試験ファイルが成功し、skipはなかった。選択・reset・register・Timer境界・CPU IRQ・不正選択・二重close・別所有者保護は53項目、native CPU接続は22項目、出力開始/正常排出のmock検査は34項目が成功。API語欠落の検査は9項目成功した。実際に異なるYMFM無効実行体を導入した検査ではなく、実srcを読む際に1つのAPI語欠落を模擬して条件分岐を検査した。

3OSで実ROMを用いる製品CLIと保存実行体のForth/native各180frameはReady・正常終了が成功し、保存実行体のnative CPU IRQも成功した。引数欠落/不正値の拒否、起動途中の媒体エラー、排出時の不正handleエラーでもnative handleとPCM handleが解放され、再実行も成功した。Windows製品入口の最終音声収録4回は左右全標本一致・末尾欠落なし。[3OS・保存実行体・実出力・配布scriptの結果](NATIVE_AUDIO_PRODUCT_RESULTS.md)へ記録した。2026-12-23の文書更新は保存済み証拠の照合であり、試験の再実行ではない。
