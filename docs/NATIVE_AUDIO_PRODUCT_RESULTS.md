# 選択式音源の製品統合検査（#3550）

2026-12-22、レモンの承認でForth既定・native選択式を実装した。既存の私有比較コピーとは別に、製品の起動・終了経路を検査した。検査開始時に全OSの導入済みSigmaが更新されていたため、今回の実行体を別に固定した。Sigmaのbuild/installは行っていない。

| OS | PATH上の実行体 | 今回のSigma 0.15.7 SHA256 |
|---|---|---|
| Windows | `C:\Program Files\FORTH Sigma\sigma.exe` | `3f05e55279792401a860b7c43530c593164a699b999a33e084912607a6e2041a` |
| Linux | `/usr/bin/sigma` | `10f27b3bab34c450ab40d484fc0a7183403a3b1c74e5a35e42158df59bbeb5c0` |
| macOS | `/usr/local/bin/sigma` | `6250a875cb37814367c04a2bc97153b2360d9624860b8df65e788ff47c08a790` |

## 起動・回帰・寿命

- Windowsは全53ファイルが成功し、後から追加したAPI欠落模擬1ファイルも9項目成功した。追加の音源選択試験は44項目、排出を含むmock出力試験は34項目が成功。CLIのForth/native各180frameがReadyへ進み、不正引数と引数欠落を拒否した。
- LinuxとMacは新しい専用コピーで全54ファイルを検査。初回はdisk-basicだけ私有ディスク不足でスキップしたため成功に数えず、指定ディスクを共有先へコピーして該当1本を再実行し、5項目成功を確認した。他53本と合わせ54本すべての実行成功が揃った。全54本をもう一度繰り返した集計ではない。
- Linux/MacともSAVESYSが成功し、保存実行体の実help・Forth/native各180frameのReady・不正CLI拒否を確認した。両OSの実行体hashは検査前後一致。Macのsource/testsも前後一致し、検査後は両OSのsrc全60ファイルが転送元と一致することを照合した。終了後のSigma残存processなし。
- Windowsの単体実行体は、配布scriptによる生成と版リソース追加の後にも実helpが成功した。native chipがliveの辞書を別途SAVESYSし、その保存実行体からForth/native各180frameのReadyも確認した。
- 製品起動途中の媒体エラーとPCM排出エラーを起こす検査では、native/PCM handleが0へ戻り、その後の再実行も成功した。保存handleと衝突する別所有者を破壊しない検査も保持する。

既定Forthの回帰を維持し、nativeの既知8互換差を試験削除や期待値変更で消していない。API欠落は実srcへ与える検出結果を模擬した試験であり、実際のYMFM無効ビルドを導入した検査ではない。

## 製品入口のWindows音声収録（#3556）

実際の`src/product-entry.fs`→`FM7-START`→player→正常排出→cleanupを通し、Forth/nativeのソース起動と保存実行体を600frameずつ収録した。受理traceの記録だけを私有コピーへ加え、音源と終了の算法は変更していない。自作の長いBASIC音階を使い、末尾80msに非0音声が残ることも要求した。最初の短い曲は末尾が無音で末尾検査の前提を満たさなかったため、合格証拠には使っていない。

| run | 起動 | 方式 | 受理標本＝左右それぞれの一致標本 |
|---|---|---|---:|
| 1 | source | Forth | 483953 |
| 2 | source | native | 483945 |
| 3 | SAVESYS | native | 483944 |
| 4 | SAVESYS | Forth | 483948 |

全4回で最後の受理標本まで完全一致し、gain=1・残差RMS=0。測定中gap/underrun/lost=0、排出後queued/underrun=0、録音packetの位置飛び・比較区間のdiscontinuity/timestamp error=0。受理区間前後の非0標本も0で、末尾後を27,959〜28,920frame収録した。既定endpoint・音量/muteと固定入力hashは前後一致した。尾部切断などの既存負例も検出した。これはデジタル出力の検査であり、聴感・物理スピーカー・A/V同期の判定ではない。

## 製品接続層を含む短い性能確認

同じ自己作成負荷を現行sourceの選択層で240frame ABBA実行。全4回counter0、入力hash不変、各191,658標本。平均frame末尾生成はForth4.071448ms/native1.414367ms、process CPUは3.210938秒/2.882813秒だった。短時間で起動・180frame準備を含み、native側CPUも2.484375秒/3.281250秒とばらついたため、長時間の改善率として使わない。

[採用案](NATIVE_AUDIO_ADOPTION_PROPOSAL.md)の長時間値は、そこで示した過去の実行体・私有接続の測定結果として保持する。今回の新しい実行体と製品接続へ値を流用しない。Linux Forth供給切れの[Issue1](https://github.com/fukuyori/FM7emu/issues/1)も、記録した条件を維持し、今回の機能回帰を根拠に解決とは扱わない。

## 配布用スクリプト（#3552）

`release-build.ps1`、`build-installer.ps1`を用意。必須の`-Version`でexe/setupのFileVersion/ProductVersionを揃え、SAVESYS辞書bytesを保ったままPEの版情報を付ける。独立点検で辞書2,135,342byteの一致を確認した。ROM・媒体・compilerログは同梱しない。payloadは明示した11ファイルと生成manifestに限定する。

検証用`0.0.0`で最新sourceのSAVESYS、版情報、実help、unsigned Inno compileが成功。末尾区切り付きpayload path、drive rootを含む包含判定、版不一致、証明書未指定の`-Sign`拒否を検査した。証明書がなければ出力を作らず停止する。

署名用には`-Sign`/`CODESIGN_CERT`を接続し、アプリ・installer・uninstallerの署名、SignTool検証、署名後のSAVESYS起動確認を必須にしている。実証明書による署名と実導入・削除は、配布作成・導入の指示時にこの経路で検査する。今回のスクリプト動作確認ではテスト用unsigned成果物だけを作成し、タグ・公開リリースは作成していない。

私有証拠は`build/native-product-integration-20261222/`、`build/product-entry-capture-20261222-2132/`、`build/product-selection-bench-20261222-2133/`と各OS専用共有コピーへ保持する。ROM・PCM・保存実行体はGitへ含めない。
