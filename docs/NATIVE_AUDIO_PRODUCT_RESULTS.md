# 選択式音源の製品統合検査（#3550）

2026-12-22、レモンの承認でForth既定・native選択式を実装した。既存の私有比較コピーとは別に、製品の起動・終了経路を検査した。検査開始時に全OSの導入済みSigmaが更新されていたため、今回の実行体を別に固定した。Sigmaのbuild/installは行っていない。2026-12-23に保存済み証拠を照合し、以下をIRQ修正後の最終結果へ更新した。今回、新しい試験・録音・ビルドは行っていない。

| OS | PATH上の実行体 | 今回のSigma 0.15.7 SHA256 |
|---|---|---|
| Windows | `C:\Program Files\FORTH Sigma\sigma.exe` | `3f05e55279792401a860b7c43530c593164a699b999a33e084912607a6e2041a` |
| Linux | `/usr/bin/sigma` | `10f27b3bab34c450ab40d484fc0a7183403a3b1c74e5a35e42158df59bbeb5c0` |
| macOS | `/usr/local/bin/sigma` | `6250a875cb37814367c04a2bc97153b2360d9624860b8df65e788ff47c08a790` |

## 起動・回帰・寿命

- IRQ接続修正（`ed5c5d9`）後の最終sourceで、Windows/Linux/macOSそれぞれ全54試験ファイルを再実行し、全成功・skipなし。初回の53本＋私有ディスク補充後の1本という集計とは別の最終結果である。
- 3OSでnative CPU接続22項目、音源選択53項目、API語欠落模擬9項目、排出を含むmock出力34項目が成功。sourceと保存実行体のForth/native各180frameがReadyへ進み、実help・不正CLI拒否・SAVESYSも成功した。検査時のruntimeと入力hashの照合記録を保持する。
- 保存実行体のnative CPU IRQも3OSで成功し、ISRの1回実行・IRQ解除・PC=$1000への復帰を確認した。Linux/Macの最初の補助probeは実行時INCLUDEDでsource数上限に当たったため、失敗記録を保持する。builder内へ最小ISRと検査をinline compileする最終方式で成功し、製品の保存起動失敗とは扱わない。
- Windowsの単体実行体は、IRQ修正後の配布script生成と版リソース追加の後にも実helpと両方式各180frameのReadyが成功し、実行前後のexe hashも一致した。native chipがliveの辞書を別途SAVESYSし、その保存実行体からForth/native各180frameのReadyも確認した。
- 製品起動途中の媒体エラーとPCM排出エラーを起こす検査では、native/PCM handleが0へ戻り、その後の再実行も成功した。保存handleと衝突する別所有者を破壊しない検査も保持する。

既定Forthの回帰を維持し、nativeの既知8互換差を試験削除や期待値変更で消していない。API欠落は実srcへ与える検出結果を模擬した試験であり、実際のYMFM無効ビルドを導入した検査ではない。

IRQ修正前は`MAIN-CARD-IRQ?`が音源dispatchより先にコンパイルされ、旧Forth IRQ関数を参照していた。読込順の修正でnative CPU接続試験は18成功/4失敗から22成功/0失敗となった。両方式の117cycle・118cycle・clear後のcallbackとCPU IRQ線を検査する9assertを恒久試験へ追加した。この4件は既知8互換差とは別の、修正済み接続不具合である。

## 製品入口のWindows音声収録（#3556）

実際の`src/product-entry.fs`→`FM7-START`→player→正常排出→cleanupを通し、Forth/nativeのソース起動と保存実行体を600frameずつ収録した。受理traceの記録だけを私有コピーへ加え、音源と終了の算法は変更していない。自作の長いBASIC音階を使い、末尾80msに非0音声が残ることも要求した。最初の短い曲は末尾が無音で末尾検査の前提を満たさなかったため、合格証拠には使っていない。

| run | 起動 | 方式 | 受理標本＝左右それぞれの一致標本 |
|---|---|---|---:|
| 1 | source | Forth | 483946 |
| 2 | source | native | 483941 |
| 3 | SAVESYS | native | 483945 |
| 4 | SAVESYS | Forth | 483946 |

IRQ修正後の最終収録4回で最後の受理標本まで完全一致し、gain=1・残差RMS=0。測定中gap/underrun/lost=0、排出後queued/underrun=0、録音packetの位置飛び・比較区間のdiscontinuity/timestamp error=0。受理区間前後の非0標本も0で、末尾後を27,805〜29,345frame収録した。既定endpoint・音量/muteと固定入力hashは前後一致した。尾部切断などの既存負例も検出した。これはデジタル出力の検査であり、聴感・物理スピーカー・A/V同期の判定ではない。

## 製品接続層を含む短い性能確認

同じ自己作成負荷をIRQ修正後の最終sourceの選択層で240frame ABBA実行。全4回counter0、入力hash不変、各191,658標本。平均frame末尾生成はForth4.144600ms/native1.422825ms、process CPUは3.828125秒/2.937500秒だった。CPU各回はForth3.812500/3.843750秒、native2.859375/3.015625秒。約4秒ずつで起動・180frame準備を含むため、長時間の改善率やFPSの証明には使わない。

[採用案](NATIVE_AUDIO_ADOPTION_PROPOSAL.md)の長時間値は、そこで示した過去の実行体・私有接続の測定結果として保持する。今回の新しい実行体と製品接続へ値を流用しない。Linux Forth供給切れの[Issue1](https://github.com/fukuyori/FM7emu/issues/1)も、記録した条件を維持し、今回の機能回帰を根拠に解決とは扱わない。

## 配布用スクリプト（#3552）

`release-build.ps1`、`build-installer.ps1`を用意。必須の`-Version`でexe/setupのFileVersion/ProductVersionを揃え、SAVESYS辞書bytesを保ったままPEの版情報を付ける。独立点検で辞書2,135,342byteの一致を確認した。ROM・媒体・compilerログは同梱しない。payloadは明示した11ファイルと生成manifestに限定する。

検証用`0.0.0`でIRQ修正後の最終sourceのSAVESYS、版情報、実help、版情報追加後exeの両方式各180frame Ready、unsigned Inno compileが成功。末尾区切り付きpayload path、drive rootを含む包含判定、版不一致、証明書未指定の`-Sign`拒否を検査した。証明書がなければ出力を作らず停止する。

署名用には`-Sign`/`CODESIGN_CERT`を接続し、アプリ・installer・uninstallerの署名、SignTool検証、署名後のSAVESYS起動確認を必須にしている。実証明書による署名と実導入・削除は、配布作成・導入の指示時にこの経路で検査する。今回のスクリプト動作確認ではテスト用unsigned成果物だけを作成し、タグ・公開リリースは作成していない。

最終の私有証拠は以下へ保持する。旧2132/2133と初回の検査ログも履歴として残し、最終結果へ混ぜない。ROM・PCM・保存実行体はGitへ含めない。

| 内容 | 場所 |
|---|---|
| Windows全54・起動・保存起動 | `build/final-validation/` |
| Linux全54・保存IRQ | `build/native-product-integration-20261222/linux-irqfix/` |
| Mac全54・保存起動 | `build/native-product-integration-20261222/macos-irqfix/build/final-validation/` |
| Windows/Mac保存IRQ・Windows live辞書の保存起動 | `build/native-product-integration-20261222/saved-irq-final/`、`saved-live-final-irqfix/` |
| Windows製品入口の最終収録・短時間性能 | `build/product-entry-capture-20261222-2151-irqfix/`、`build/product-selection-bench-20261222-2153-irqfix/` |
| 最終版情報付きpayload・unsigned installer | `build/distribution-script-final-irqfix-20261222/`、`build/distribution-installer-final-irqfix-20261222/` |

## 本体LICENSE同梱後のscript動作確認（2026-12-23、#3568）

上記の11ファイル検査後、レモンの承認で本体のMIT [LICENSE](../LICENSE)（Copyright (c) 2026 fukuyori）を追加し、配布rootへ同梱した。現行payloadは12ファイル＋manifestである。

新しい`build/license-distribution-20261223/`で検証用`0.0.0`のunsigned release/installerを生成した。LICENSEの全文hash一致、全12ファイルのhash、manifestとInno対象の一致、exe/setup版、保存実行体の実helpが成功した。Innoログでroot LICENSEの圧縮を確認した。root LICENSE欠落、manifestからLICENSE除外、LICENSE内容改変の3条件を試験用コピーで与え、出力作成前の拒否も確認した。入力と旧成果物・導入済みSigmaの前後hashは全一致し、Sigma残存processは0だった。

証拠は同folderの`results.json`、`positive-checks.json`、`negative-checks.json`とbuildログ。製品source・音源・署名経路は変更していないため、3OS回帰・録音は今回繰り返していない。実署名・実導入の確認は配布作成・導入の指示時に行う。
