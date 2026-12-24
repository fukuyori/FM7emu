# 閉区間rendererの検査削減（#3434）

2026-12-24、レモンの指示で[SSG読み取りとphaseの私有比較](FIXED_SYNTH_READ_PHASE_BENCH.md)の2候補を併用し、製品の閉区間へ接続した。以前の3CLOCK候補はこの変更へ含めていない。

## 製品経路

`SYNTH-TO`の最初の通常sampleと既存の`SYNTH-BATCH-READY?`／`FM-CARD-BATCH-CHECK`を通った後だけ、次の経路を使う。

- `FM-CARD-RENDER-INNER`は従来のevent loopと同じ演算・更新順を保ち、native deadlineの重複するphase CHECKだけを省く。内部の距離計算、時刻上限、index wrap、`FM-CARD-PHASE-COMMIT`のticks飽和fallbackは保持する。
- `FM-CARD-RENDER-SSG-SAMPLE`はnoise/envelopeの読取りCHECKだけを省く。volumeゼロの早期終了、envelopeのholding state clamp、mixer、振幅・加算順は保持する。

公開の`FM-CARD-TO`／通常sample、`OPH-NEXT-NATIVE@`、`SSG-ENVELOPE-VOLUME`の定義は保持する。閉区間はactive timer・未処理PSG event・bufferを越えるsink呼出しを入口で排除するため、その途中で外部callbackがcontextを変更する経路へ検査省略を広げない。timer処理やFM feedbackの検査は削減していない。

内部版の演算本体は公開版と照合できる形で残す。BSD由来コードのlicense noticeも保持する。

## 接続と同値性（#3436）

- 私有併用版で774条件、不正マーカー3条件、追加202境界条件、phaseの36条件が一致し、各実行は終了0。実測seedで内部rendererへ798回到達した。
- 製品7定義は、名前とコメントを除いたForth token列が私有併用候補と一致する。公開・通常側の6定義はtoken列が変更前と同じで、`src/synth.fs`の本体も変更していない。
- Linuxのデバイスなし600frameを計時記録なし／ありで照合し、生成PCM・音源状態・両CPU・RAMは変更前のgateと全hashが一致した。固定入力と時刻境界も成立した。
- 生成PCM 958292byteのSHA256は`ced550527b5b0fa1f5a3e4a630d0c23035ecb37c7e35e47dd0425e8899eaf4c8`。音源状態35784byteは`2eee8c37cde43ac7c2d87fc5e95aff85877b0a58c012f5058bd624caa2347ab2`。

## 3OS回帰（#3437）

導入済みSigma 0.15.7で、Windows・Linux・macOSそれぞれ全57試験ファイルが成功した。実行体hashは[製品接続検査の実行体表](NATIVE_AUDIO_PRODUCT_RESULTS.md)と一致した。元ソースと試験データの134ファイルも3OS間で一致し、各実行前後の保護入力hashは不変だった。

新しい`tests/fm-render-guards.fs`は230項目で、envelopeのclampと状態、noiseの状態、phaseのindex wrap／時刻上限、公開入口の不正phase検出を照合する。既存の`fm-batch.fs`はcallbackやbuffer境界と例外時の部分更新を引き続き検査する。

Linux初回はSSHにDISPLAYがなく、Tk関連7ファイルが実行できなかった。失敗・skipログを残し、現行XwaylandのDISPLAYと認証ファイルを使ってその7ファイルを再実行して成功した。初回成功50ファイルと再実行7ファイルを区別して保持し、前後の入力が同一であることも照合した。

## Linux実デバイス対照（#3438）

`tools/bench-render-linux.py`は既存の`prototypes/native-audio/bench.fs`を通常版と製品版へ同じ形で展開する。生成PCM・音源・CPU/RAMの600frame事前gateが一致した場合だけ、通常／製品／製品／通常の直列対照を開始する。sudoとperfは不要で、OS設定・音量・mute・queueは変更しない。

20frameの4runでrunnerの動作を確認した。全run終了0、gap/underrun/lost=0、音源の論理状態・両CPU/RAMが一致し、入力・音量を保持して資源を回収した。

本対照は各18000frameの4runで、実窓とPCMを使用する。1秒の主task監視を全run共通で行い、host全列挙は行わない。末尾状態の保存は計時区間と正常終了の後に行う。時刻・PCM排出数の全18000行、固定入力・終了・資源を照合する。子process CPUには起動・180frame warmup・終了等も含み、CPU区間にはguest実行中の音源同期も含む。

| run | 経路 | 測定時間s | gap / underrun | lost | 子process CPU秒 |
|---|---|---:|---:|---:|---:|
| 1 | 通常 | 301.892050 | 23 / 23 | 0 | 320.376855 |
| 2 | 製品 | 301.690619 | 21 / 21 | 0 | 313.816607 |
| 3 | 製品 | 300.717605 | 12 / 12 | 0 | 309.220950 |
| 4 | 通常 | 300.275497 | 7 / 7 | 0 | 318.149627 |

全run終了0、固定入力・音量/mute不変、期限超過なし、主task読取りエラー0、所有子とsink inputの残留なし。生成した排出標本数は各14374368で、末尾の論理音源状態・両CPU・RAMも全runで一致した。生ログの全72000行を別の解析器で再計算し、保存された集計値と一致した。

| 指標 | 通常2本平均 | 製品2本平均 | 差 |
|---|---:|---:|---:|
| 末尾生成GENのwall時間µs/frame | 9616.762583 | 9293.722806 | 3.359132%減 |
| CPU区間のwall時間µs/frame | 5967.089917 | 5912.494000 | 0.914950%減 |
| 子process CPU秒 | 319.263241 | 311.518779 | 2.425729%減 |
| 全区間wall時間µs/frame | 16725.831694 | 16732.661194 | 0.040832%増 |

生成費用と子process CPUは小幅に減ったが、PACEの待機時間が増え、全区間時間の短縮は得られなかった。供給切れは全runに残り、通常版同士でも23回／7回とばらついた。この4runから供給切れの改善や退行の一般的な率は結論せず、原因解消として扱わない。

上の長時間対照は供給切れcounterと処理費用の比較で、録音は加えていない。その後に同じ既存600frameベンチを通常／製品／製品／通常で別途録音し、受理PCMと左右のmonitor標本を照合した。性能値には混ぜない。

| run | 経路 | gap / underrun | lost | 受理標本数 | 左右録音 | 最初の不一致位置 |
|---|---|---:|---:|---:|---|---:|
| 1 | 通常 | 12 / 12 | 0 | 542014 | 不一致 | 43166 |
| 2 | 製品 | 4 / 4 | 0 | 503622 | 不一致 | 38380 |
| 3 | 製品 | 7 / 7 | 0 | 517880 | 不一致 | 28785 |
| 4 | 通常 | 11 / 11 | 0 | 537222 | 不一致 | 33580 |

全run終了0、一般ユーザー実行、固定入力・音量/mute・資源回収・生成PCMとCPU/RAMの事前gate・時刻境界が成立した。受理traceの各書込みのior/件数/累積位置とファイル長も一致した。生成PCMは全runで同じ958292byte／SHA256で、論理音源状態と両CPU/RAMも一致した。左右とも位置合わせのanchorを一意に照合でき、比較範囲の末尾欠落は0だったが、全4runで録音標本列が一致しなかった。

不一致標本数を欠落した標本数とは扱わない。raw monitorにはpacket時刻がないため、装置が空になった瞬間を直接特定する資料にはならない。今回の2候補は費用削減として接続を維持し、供給切れと録音不一致の解消としては扱わない。原因調査#3548とIssue #1は継続する。

後続#3803で[34観測窓とPACEを保存ログから分析](LINUX_SUPPLY_BUDGET_2026-12-24.md)した。観測前の最大31frameはPACEを除いた区間だけで予算を20.607〜105.389ms超え、PACE合計は33〜55µsだった。再基準化の実際のframeは記録項目にないため確定せず、製品のPACEを変更する根拠にはしていない。

解析は`tools/analyze-render-linux.py`で長時間ログの全行と末尾状態を再計算し、`tools/analyze-render-capture.py`で録音と受理PCMを照合する。LinuxにはNumPyがないため、録音解析は導入済みNumPyのあるWindowsで行った。Linux側へ依存物を追加していない。ROMを省いた回収アーカイブには`--roms /authorized/local/roms`を指定し、参照ROMのhashも元のmanifestと照合する。

生ログ・状態・入力manifest・回帰記録は指定私有共有先の`render-product-3434-20261224/`と`fixed-synth-3436-20261224/`へ保持する。回収アーカイブ`render-guard-3434-final-20261224.tar.gz`のLinux/Windows SHA256は`c1a4330fdc8f1c56b8725091e4074eea53ef93547d774406eb50938cdd7c5c6d`で一致し、長時間対照は両OSで同じ集計値を得た。ROM・私有ディスク本体はアーカイブへ含めていない。commit/push・タグ・リリース・外部Issueへの投稿は行っていない。
