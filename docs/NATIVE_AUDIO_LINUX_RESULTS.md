# Linux native音源の検証記録（#3455）

2026-12-23追記：供給切れ#3548の保存ログを再解析した。600frame収録の全14eventとframe時間・補充無音・録音ずれの対応は[調査結果](LINUX_FORTH_UNDERRUN.md)を参照。新しいLinux接続や計測は行っていない。旧実行体で得た以下の性能・音声結果はそのまま保持する。

## 再開時の設定画面検査（#3504）

2026-12-22 20:11、Mac/Linuxへの再アクセス許可を受け、WindowsのSigmaを起動せずLinux工程を再開した。PATH実行体のSHA256は下記の再インストール後の値と一致し、既存Sigmaプロセスなし。Macで修正した`src/disk-settings.tcl`をLinuxの専用比較コピーへ反映した。

初回はSSH環境からDISPLAY=:0だけを指定し、Xwayland認証エラーでTkへ接続できなかった。layout等の`passed 0 failed 0`はスキップであり、成功に数えていない。同じ利用者の稼働XwaylandプロセスからDISPLAY/XAUTHORITY/XDG_RUNTIME_DIRを読み取り、既存GUIセッションへ正しく接続して再検査した。認証設定やXサーバーのアクセス制御は変更していない。

Forth/native両版でdisk-layout（13条件を含む1試験）、disk-ui34、disk-zip-ui16、tape-ui13、gamepad-ui24項目がすべて成功した。設定画面の短画面検査#3504を完了。これは修正箇所と関連試験の再検査であり、再インストール後に全52本を繰り返した結果ではない。音源候補の既知8回帰差の期待値は変更していない。

## 再開後の18000frame ABBA（#3496）

同じ導入済み実行体で、新label `linux-resume-18000-20261222-2013`を使いForth/native/native/Forthの順に直列測定した。性能測定中に同じLinux上で機能検査や録音を動かしていない。全4runがexit0、入力hash不変、各14,374,368標本を送出した。別担当が保存4ログとmanifestを独立照合し、各18,000行・計72,000行、時間6列の負数0、emitted単調増加、RESULT整合を確認した。

| run | 版 | process CPU秒 | gap / underrun / lost |
|---|---|---:|---|
| 1 | Forth | 310.048863 | 5 / 5 / 0 |
| 2 | native | 176.000491 | 0 / 0 / 0 |
| 3 | native | 176.461245 | 0 / 0 / 0 |
| 4 | Forth | 318.505007 | 18 / 18 / 0 |

| 2回の平均 | Forth | native | nativeの変化 |
|---|---:|---:|---:|
| process CPU秒 | 314.276935 | 176.230868 | -43.92% |
| frame末尾の音源生成ms | 9.527743 | 2.297572 | -75.89% |
| pace込みframe全体ms | 16.711315 | 16.635986 | -0.45% |

このLinux・負荷ではnativeのCPU負荷低減を測定できた。Forthで記録した供給切れを削除せず、原因や一般的な発生率をこの2回ずつの比較だけで確定しない。音源生成の短縮率をゲーム全体の高速化率とは扱わない。process CPUはRUSAGE_CHILDRENの差分で、起動・180frame warmup・終了と回収済み子孫を含み得る。WindowsのCPU秒数とは直接比較せず、OS内の相対差として扱う。前回中断した測定は今回の値へ混ぜていない。

## 実出力と正常終了（#3497）

最初の60frame ABBAは受理列が非0なのに録音が全0だった。録音中のpactl情報で、parecの既定fragment384,000byte・latency2秒を確認。終了後0.5秒で録音器を止める手順では末尾側の音声を回収できなかった。Sigmaの最小プローブはSND-DEVICE=-1、straceではpacatの起動を確認した。起動2秒後のstream列挙はForthの準備中だったため、再生経路不在の証拠とはしない。

parecの実helpにある録音streamのlatency20ms/process-time10msを指定すると、実fragmentは3,840byteとなり、短い4runが左右全標本一致した。設定・Sigmaは変更していない。録音側の不具合をSigmaの問題とは扱わない。

本収録labelは`linux-queued-600-20261222-2038`と`linux-stop1-600-20261222-2038`。各600frame ABBAを性能測定後に直列実行した。

| 方式 | run | 版 | 受理標本 | 測定gap / underrun | 左右全標本一致 |
|---|---:|---|---:|---|---|
| queued | 1 | Forth | 513229 | 6 / 6 | 失敗 |
| queued | 2 | native | 483946 | 0 / 0 | 成功 |
| queued | 3 | native | 483850 | 0 / 0 | 成功 |
| queued | 4 | Forth | 498433 | 3 / 3 | 失敗 |
| stop1 | 1 | Forth | 508237 | 5 / 5 | 失敗 |
| stop1 | 2 | native | 483622 | 0 / 0 | 成功 |
| stop1 | 3 | native | 483950 | 0 / 0 | 成功 |
| stop1 | 4 | Forth | 483876 | 0 / 0 | 成功 |

全8runが正常終了、固定入力hash・sink状態不変、lost=0、排出後queued=0。native全4runとstop1 Forth最終runは不一致・末尾欠落0、左右offset一致、受理区間前後の非0標本も0。nativeの受理列後を各26,426〜27,186frameまで収録した。queuedの排出後underrunは測定値から各1増加、stop1は増加なし。

Forthの失敗3回は最初の不一致frame73539/356158/219655で、その直後の128標本anchorが381/2/185frame後ろに見つかる。初回underrunのtrace位置はそれぞれ68739/351358/214855で、4800標本の補充後の位置と対応する。供給切れとの対応を確認したが、CPU・表示・backend待機のどれが原因かはこの記録だけで確定しない。Forth全回を合格へ置換せず、[FM7emu Issue #1](https://github.com/fukuyori/FM7emu/issues/1)へ再現条件と結果を投稿・再取得本文一致確認。原因の切り分けは#3548へ分離した。Sigma Issue12へ新しい修正依頼は出していない。

Linuxの比較・検証工程は結果と失敗を記録して完了する。nativeの検査成功、Forth側の新課題、既知8互換差を区別して採用案へ渡す。WindowsのSigmaは起動していない。終了後Sigma/parec/pacatの残存processなしを確認した。生PCM・ROM・straceは私有領域に保持しGitへ含めない。

## 再インストール後に時刻差を解消（#3505）

2026-12-22 17:59、レモンの再インストール後にPATHの実行体を確認。`/usr/bin/sigma` → `/usr/lib/sigma/sigma`、版表示0.15.7、SHA256 `d3787a42d6ffe0d65336e9f7ebb37bb5b760724cf8f21e3096f94ac1f8d98640`。同じ最小APIの期限はYM2203が293688、YM2608が587376で、両方active=true。Windows受け入れ版の時刻と一致した。

- Forth側4/4、native側13/13の比較検査が成功。
- MED/tick0位相10388項目、時刻・標本保持3012項目、API受け入れ144035項目が失敗0。
- bus各3096行はそれぞれの宣言時刻契約に全一致。Forth/native間の生差791行は保持した。期待値は変更していない。
- SSG定常周期は385立上り・379区間の3周期375frame一致を含む382項目が成功。
- 同実行体でSAVESYS辞書とplayerを作成し直し、単独起動が成功。辞書は48000標本の生成・混合、別所有者保護、二重close。playerは私有実ROMのheadless180frameとcleanup後の音源解放を確認。
- adapter/mixerは転送元と実行用コピーのSHA256一致を照合した。

[Issue #12へ解消を報告](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7944417917)し、この時刻差の追加調査依頼を取り下げた。以前の293eff98版の結果と新しい実行体の結果を区別する。今回、全52本の回帰を再度実行した値ではない。

旧実行体の長時間比較はレモンの指示で中断し、そのrunnerと子Sigma/pacatの停止を確認した。新しい実行体で長時間性能や実出力収録を再開する指示は今回受けていない。#3496/#3497に作業を残し、再開時は新しい固有labelで入力hashから固定し直す。旧実行体の途中ログを新実行体の性能結果へ流用しない。

新しい私有証拠はWindowsの `build/native-audio-linux-reinstalled-20261222/` と、Linux専用コピー内の `reinstalled-20261222-1759/`。以下は旧実行体の履歴。

2026-12-22。レモンの「すすめて」によりWindows工程からLinux工程へ移り、このタスク内で環境を準備した。macOSには接続していない。

## 固定した環境

- Linux x86_64、PATH `/usr/bin/sigma`、版表示0.15.7。SHA256 `293eff98d04afb64a9810f65bcb58d6a56e5dc8497a2a978b47f78a18a8d84fa`。
- YM2203、INPUT、PARTS32、DEADLINEの語が存在することを実行して確認。
- PipeWire 1.6.2のPulseAudio互換サービスへ接続できた。既定sinkはHDMI stereo、monitorは48kHz stereo。既定装置と音量は変更していない。
- SSH sessionはtty。GUI sessionからDISPLAY=:0、WaylandとXauthorityを読み、検査processへ渡した。既存Sigma processは開始時0件。
- 専用コピーはLinuxの `~/Dropbox/.agent/FM7emu/native-linux-20261222-1655/`。既存checkout・導入済みSigmaを変更しない。source、試験、ツール、私有FM7 ROMをここへ転送。adapter/mixerは転送元・実行用コピーのSHA256一致を確認した。ROMはGitに含めない。

## 機能検査の結果

`python3 tools/check-native-audio.py` はexit1。Forth側4/4、native側11/13ファイルは成功。本体PSG/BEEPのbase.pcmは両版96000byte全一致。

| 検査 | Linux結果 |
|---|---|
| native時刻・標本保持 | 3011合格、1失敗 |
| MED/tick0位相 | 4040合格、6348失敗 |
| bus時刻 | 両版3096行は全一致。受け入れ済みnative契約との不一致791行 |

bus列の一致を成功とは判定しない。受け入れ済みnative契約ではForthとTimer Bの初回位相が異なるため。期待値をLinuxの挙動へ合わせる変更はしていない。

FM7emuを読み込まない[最小APIプローブ](../prototypes/native-audio/runtime-phase-probe.fs)でも同じ時刻差が出た。LinuxとWindowsで今回同じレジスター列を実行し、両方exit0、期限active=true。

| 実行体 | YM2203 4MHzの初回期限 | YM2608 8MHzの初回期限 |
|---|---:|---:|
| Linux（上記SHA256） | 293760 | 587520 |
| Windows受け入れ版（D889） | 293688 | 587376 |

単位はチップクロック。WindowsのSHA256は `d8891ac47abe53fe2f3f652978db5483a15273ed1ff54f14a4c8843c291b7ad4`。今回の差だけでSigma現在mainの不具合とは断定しない。導入済みLinux実行体での時刻契約差としてSigma側へ調査を依頼した。

[Issue #12へ最小再現と結果を報告](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7942295055)し、再取得して本文一致を確認した。Sigmaの変更・ビルド・インストールは行っていない。

## 全回帰・保存起動と検証コードの修正

同じ実行体で全52ファイルを両版に実行。最初はForth49/52、native42/52だった。保存辞書と保存playerはbuild・単独起動ともexit0。辞書では別所有者とのhandle衝突を避けて48000標本の生成・混合・二重closeが成功。保存playerは私有実ROMでheadless180frame実行し、cleanup後のhandle解放も成功した。

追加失敗のうち、`prototypes/proc-binary-parent.fs`の子起動先がWindows絶対パスに固定されていたため、`sigma`をPATHで探索するよう修正。`tools/proc-stdio-check.fs`も同じ修正をした。さらに`tests/proc-binary.fs`はWindowsの終了状態だけを期待していた。Sigmaの公開契約どおり、Windowsはstate2/code143・137、Linux/macOSはstate3/signal15・9を検査する形に修正した。終了状態の検査を削除したものではない。

修正後に該当試験を再実行し、Windowsでproc-binary132項目、proc-audio1834項目とstdio確認が成功。Linuxは両版のproc-binary132項目、Forthのproc-audio1834項目とraw stdio確認が成功した。全52本を再度繰り返した値とは分け、最初の全回帰へ該当結果を反映した集計はForth51/52、native43/52。

残るForth側の1件は`disk-layout.fs`。native側はそれに既知の8件を加えた9件。TCL-ERROR$を取得すると、両版とも短画面の`rooty + height <= screenHeight`検査で失敗する。音源候補に固有の失敗ではない。製品の配置かWMとの同期かを切り分ける独立タスク#3504を登録した。既知の8件と時刻検査の期待値は変更していない。

## 続行方針

環境の固定は#3494、機能検査は#3495、長時間性能は#3496、受理PCMと実出力・末尾照合は#3497へ分割した。時刻差は採用前条件として残し、導入済み実行体に対する診断比較を進める。性能・実出力の成功をMED時刻の承認へ読み替えない。

レモンから対応版は「入っている」との連絡を受領。再インストールを前提にしない。.deb提示の依頼は取り下げた。#3498の通常・ログイン・対話シェルの実体照合は完了し、[Issue #12へ追記](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7943426008)して再取得本文一致を確認した。実行体の時刻差の調査をSigma側へ依頼し、こちらの独立した検査を続ける。

17:15以降に再取得した結果、通常・ログイン・対話シェルのすべてで `/usr/bin/sigma` → `/usr/lib/sigma/sigma` を使用し、上記SHA256と最小プローブの時刻差も変わらない。dpkg記録は本日13:02:45に0.15.7を導入済み。実体は静的リンクELFで、別の動的ymfmライブラリを参照する実行体ではない。実体の更新時刻は09:12:20。

許可済み参照checkout `D:\home\source\zig\forthz` の時刻変更は、tick0が `17f0f2f`（11:28:25）、MEDが `981d06a`（12:36:55）。現在のsourceと試験はWindowsの期限293688/587376を定義している。ただしファイル更新時刻だけでは、導入済みELFの元commitやビルド条件を確定できない。Sigmaをbuild/installする作業は含めない。

240frame ABBAの予備測定は全4回gap/underrun/lost=0、emitted191658。これから同じ固定入力で18000frame ABBAと実出力を順に測定する。実行体が変わった場合はhashと最小時刻検査から再取得する。

私有証拠はWindowsの `build/native-audio-linux-20261222/` とLinux専用コピー。API/session記録、機能検査JSON、時刻失敗ログ、bus列、最小プローブを保存した。生ログ・ROMは公開しない。
