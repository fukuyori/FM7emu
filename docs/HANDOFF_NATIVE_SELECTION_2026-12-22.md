# native選択式の中断時引き継ぎ

2026-12-22 22:00 JST。レモンの「作業を中断して、引き継ぎを作成して」により、実装・検証を停止した。実行中のコマンドと子担当の作業はない。再開指示を受けるまで新しい試験・ビルド・実装を始めない。

## 現在の状態

音源選択、IRQ接続修正、配布スクリプトは実装済み。IRQ修正後の最終検査も成功した。残るのは主に最終結果の既存文書への反映とtqueの完了記録である。親#3550はまだ完了にしていない。

- リポジトリ：`D:\home\source\forth\FM7emu`、branch `main`。
- 中断前のコードHEAD：`ed5c5d9c0663674d05ba2e94f971d0cd07777886`。push済みでremoteとの一致を確認した。
- 作業treeはコード変更なし。既存のuntracked `tools/__pycache__/`は削除・登録しない。
- この引き継ぎのcommitは上記HEADの後に作成する。コードの基準は引き続き`ed5c5d9`。

## レモンの決定・制約

- 「推奨で」により、Forthを既定に残すnative選択式を承認済み。起動時に`--fm-engine forth|native`を指定する。
- Mac/Linuxへのアクセスは許可済み。その後「windowsのsigmaを使用してよい」と更新され、WindowsのPATH Sigmaも使用可能になった。
- Sigma本体のbuild/installは行わない。利用者が導入したPATHの実行体を使う。
- tqueは進捗auto、更新・完了操作はメインだけ。各タスクの検証後commit/pushは承認済み、remoteを確認して記録する。
- Queued follow-up inputsを使わない。タグ・リリース公開は別途指示が必要。
- `roms/`、`disks/`、`build/`はGit除外。ROM・媒体・生PCM・保存実行体をGitHubへ登録しない。
- 私有共有先はWindows `C:\Users\n_fuk\Dropbox\.agent`、Mac/Linux `~/Dropbox/.agent`。
- 配布版番号は利用者が`-Version`で指定する。動作確認用の`0.0.0`を正式版番号として採用しない。

## 実装とcommit

| commit | 内容 |
|---|---|
| `0128962` | `src/fm-engine.fs`にnative adapter/mixerとdefer接続。起動CLI、正常drain、失敗時cleanup、保存入口、回帰試験 |
| `5372253` | release-build、Inno、署名支援、PE版情報、配布説明とversion checklist |
| `7f38d22` | 最初の製品検査結果と採用記録。この後のIRQ修正・最終取り直しはまだ同文書へ反映していない |
| `ed5c5d9` | CPU IRQ callbackの読込順を修正し、両方式のguest IRQ回帰を追加 |

主なファイル：`src/fm7.fs`、`src/fm-engine.fs`、`src/player.fs`、`src/audio.fs`、`src/product-entry.fs`、`tests/fm-engine.fs`、`tests/fm-engine-unavailable.fs`、`tests/audio-start.fs`。従来Forthの`fm-card.fs`/`synth.fs`の算法と、私有prototypeの算法は変えていない。

native chipはreset時に作成する。保存入口は保存済みhandle番号を捨て、別所有者を破壊しない。正常終了はSTOP mode1を上限2秒で待ちCLOSE、実行/排出/cleanup失敗でもnative解放を試み、先のエラーを保持する。途中状態を旧Forth codecへ保存する機能はnativeへ追加していない。

Sigmaの読込source上限64に当たるため、native/dispatchは1つの`src/fm-engine.fs`にまとめた。安易にINCLUDE先を増やさない。

### IRQ修正を取り消さないこと

追加のnative CPU接続試験で4項目が失敗した。`MAIN-CARD-IRQ?`がdispatch定義前にコンパイルされ、旧ForthのIRQ関数を固定参照していたことが原因だった。`src/fm7.fs`でsynth/engineを先に読み、callbackを後から定義する順へ変更した。

native選択の既存`fm-integration`は修正前18成功/4失敗、修正後22成功/0失敗。恒久試験に117cycle・118cycle・clear後のcallbackとCPU IRQ線を両方式で検査する9assertを加え、`tests/fm-engine.fs`は44から53項目になった。この4件は既知8互換差とは別で、修正済みの接続不具合である。

## 最終検査の実行体

すべてSigma 0.15.7。前工程の性能測定時から実行体が更新されていたため別に固定した。過去の長時間性能・録音をこの新実行体の証拠へ流用しない。

| OS | PATH | SHA256 |
|---|---|---|
| Windows | `C:\Program Files\FORTH Sigma\sigma.exe` | `3f05e55279792401a860b7c43530c593164a699b999a33e084912607a6e2041a` |
| Linux | `/usr/bin/sigma` | `10f27b3bab34c450ab40d484fc0a7183403a3b1c74e5a35e42158df59bbeb5c0` |
| Mac | `/usr/local/bin/sigma` | `6250a875cb37814367c04a2bc97153b2360d9624860b8df65e788ff47c08a790` |

## IRQ修正後の最終結果

- **3OSとも全54ファイル成功、skipなし。** 前の初回53成功＋私有ディスク補充後の1本という集計とは別に、IRQ修正後の最終sourceで全54を取り直した。
- 3OSでsource/saved両方式のReady、help、不正CLI拒否、SAVESYSが成功。native CPU接続22項目、engine53項目、API欠落模擬9項目、出力mock34項目が成功。実YMFM無効実行体を導入した検査ではなく、API語欠落を模擬した条件分岐検査である。
- 保存実行体のnative CPU IRQも3OSで成功。ISRが1回実行され、IRQ解除、PC=$1000への復帰を確認した。
- Linux/Macの最初の補助保存probeは実行時INCLUDEDでsource上限に当たった。補助方式の失敗として保持し、builder内へ最小ISR/試験をinline compileする最終方式で成功した。製品の保存起動失敗とは扱わない。
- Windowsではnative chipがliveの辞書をIRQ修正後にSAVESYSし、保存実行体のForth/native各180frame Readyも成功した。
- 製品起動途中の媒体エラー、PCM排出エラーでhandleが解放され、再実行が成功した記録もある。

### 最終Windows実出力

`build/product-entry-capture-20261222-2151-irqfix/`。製品入口→player→正常排出→cleanupを通し、受理traceのみを私有sourceへ追加した。長い自作BASIC音階を使い、末尾80msの非0音声を要求した。

| run | 起動 | 方式 | 左右それぞれの完全一致標本 |
|---|---|---|---:|
| 1 | source | Forth | 483946 |
| 2 | source | native | 483941 |
| 3 | SAVESYS | native | 483945 |
| 4 | SAVESYS | Forth | 483946 |

全回gain=1、残差RMS=0、末尾欠落0、測定gap/underrun/lost=0、排出後queued/underrun=0。packet位置飛び・比較区間のdiscontinuity/timestamp error=0。受理区間前後の非0標本0、末尾後を27,805〜29,345frameまで収録した。endpoint・音量/mute・固定入力hashは前後一致。これはデジタル出力であり聴感・物理スピーカー・A/V同期の判定ではない。

### 最終短時間性能

`build/product-selection-bench-20261222-2153-irqfix/`。240frame ABBA、全4回counter0・入力hash不変・各191658標本。平均末尾生成はForth4.144600ms/native1.422825ms、process CPUは3.828125秒/2.937500秒。CPU各回はForth3.812500/3.843750、native2.859375/3.015625秒。4秒ずつで起動・180frame準備を含むため、長時間の改善率やFPSの証明には使わない。

## 私有証拠と接続先

| 内容 | 場所 |
|---|---|
| 最終Windows全54/起動/saved/native CPU | `build/final-validation/results.json`と同folderのlog |
| 最終Linux | `build/native-product-integration-20261222/linux-irqfix/`（results、73log、saved exe、inline IRQ probe） |
| 最終Mac | `build/native-product-integration-20261222/macos-irqfix/build/final-validation/`、同copyの`build/saved-irq` |
| 保存native CPUのWin/Mac | `build/native-product-integration-20261222/saved-irq-final/` |
| live状態から保存し直した最終Win | `build/native-product-integration-20261222/saved-live-final-irqfix/` |
| 最終版情報付きpayload | `build/distribution-script-final-irqfix-20261222/` |
| 最終unsigned Inno test | `build/distribution-installer-final-irqfix-20261222/` |

Linuxは`fuk@192.168.12.12`、専用copy `~/Dropbox/.agent/FM7emu/native-product-linux-20261222-2147-irqfix`。DISPLAY=:0、実XwaylandのXAUTHORITYを読み取って指定する（今回`/run/user/1000/.mutter-Xwaylandauth.S3YX03`）。Macは`fuk@192.168.12.16`（macintosh25.local）、専用copy `~/Dropbox/.agent/FM7emu/native-product-macos-20261222-2148-irqfix`。login PATHを使う。接続先/runtimeは再開時に確認し、変わった条件を混ぜない。

古い専用copy・録音・失敗ログは保持している。今回の検査終了後、子担当は全員終了し、コマンドsessionも残っていない。

## 配布スクリプトの状態

`scripts/release-build.ps1`、`build-installer.ps1`、`sign-artifact.ps1`、`SetProductVersion.cs`、`installer/FM7emu.iss`等をcommit済み。

- `-Version`必須。PEのFileVersion/ProductVersion、manifest、setup版情報を揃える。
- 版リソースは署名前のcopyに追加。SAVESYS辞書bytesを保持し、PEのbase長に合わせfooterを更新する。元Sigmaと元saved exeは変更しない。
- payloadは明示11ファイルとmanifestだけ。ROM・媒体・compilerログを含めない。
- `-Sign`/`CODESIGN_CERT`でexe/installer/uninstallerへ署名し、SignTool検証と署名後のSAVESYS help確認を要求する。
- 独立点検で見つかったpayload path末尾区切りの誤拒否はGetRelativePathにより修正。drive root・外部path・版不一致・証明書なしの拒否も検査した。
- IRQ修正後の最終sourceで、検証用0.0.0の生成、PE版情報、help、**版情報追加後exeの両方式180frame Ready**、unsigned Inno compileが成功した。exeは実行後もhash不変。
- 実証明書での署名・実導入・削除は、配布作成/導入の指示時にその経路で検査する。今回のテストはunsigned作成まで。タグ/公開releaseは作成していない。

## 再開時に行うこと

1. この中断を解除する指示を受けてから再開する。Git/remote/tqueとruntimeを読み取り確認する。
2. `docs/NATIVE_AUDIO_PRODUCT_RESULTS.md`、`NATIVE_AUDIO_SELECTION.md`、`HANDOFF.md`の最終結果を本書へ合わせる。現在そこにはIRQ修正前のengine44、初回53＋1集計、録音2132、性能2133の値が残る。**最終値は本書と2151/2153-irqfix・final-validationを優先**する。
3. tqueは#3551のみ修正後に完了済み。#3552/#3553/#3554/#3555/#3556/#3557は成果・検証が揃っているが、メインの最終note/完了操作がまだ残る。証拠の読み取りとremote一致確認後に記録し、親#3550を閉じる。既存#2960/#2961は同じscript実装に関連するので状態を整える。#2959は文書整理全体の範囲を読んでから扱う。
4. 新しい失敗やsource変更がなければ、成功済みの全54・録音・buildをむやみに繰り返さない。最終成果の案内は`--fm-engine native`と、既定がForthであることを中心にする。
5. Linux Forth供給切れの[Issue #1](https://github.com/fukuyori/FM7emu/issues/1)/#3548は別課題。旧d3787...の長時間・録音で発生した記録を保持し、今回の新runtime機能回帰で解決とみなさない。nativeの既知8互換差も削除・期待値緩和で消さない。

参考：旧長時間値はWindows d889...でCPU32.37%減、Linux d3787...で43.92%減、Mac b9d...で1.62%増。いずれも条件を記した過去の私有比較であり、今回の更新済みruntime/製品接続の値ではない。
