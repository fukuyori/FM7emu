# RDP切断状態の600frame計測（#3850／#3851）

2026-12-26追記。保存記録から[5回の供給切れと録音のずれ](LINUX_SUPPLY_3853.md)を照合した。キューから算出した無音を加えると左右の録音に一致した。供給切れ自体は残っている。

2026-12-24、レモンの「RDPを閉じて測ればいい」「とじた」に従い、接続・切断を交互に行う案を取り下げた。SSH経由で切断状態の600frameを1回だけ採取した。一般ユーザーで既存のSigma・monitor録音手順を実行し、追加perf、再接続、CPU固定、OS・他process・音量・queue/PACE・製品の変更は行っていない。

## 結果

**切断状態でも供給切れが5回発生した。RDPを閉じるだけでは今回の症状は解消しなかった。** 過去の接続中のperfなし2runと比較すると、次の通りだった。

| 条件 | 600frame区間s | CPU平均ms | GEN平均ms | CPU+GEN+FLUSH+SHOW平均ms | gap / underrun |
|---|---:|---:|---:|---:|---:|
| 接続中・保存1-A | 9.981443 | 5.858 | 8.949 | 15.656 | 0 / 0 |
| 接続中・保存4-A | 10.083908 | 5.801 | 8.922 | 15.596 | 1 / 1 |
| 今回の切断状態 | 10.591937 | 6.848 | 9.823 | 17.559 | 5 / 5 |

公称frame予算は16.637ms。切断状態の処理合計平均はこれを超え、PACE平均も0.093092msだった。供給切れの観測frameは85、163、222、300、396。これらはcounter読取り位置であり、装置が空になった正確な時刻ではない。

左右monitor録音は受理PCMと不一致。各channelの比較508199標本中414364標本が異なり、最初の不一致は76742番、予期しない0は3302標本、末尾欠落0だった。左右で同じ集計となり、別のscalar整数比較でも全件一致した。

生成PCMは479146標本／958292bytesで、SHA256 `ced550527b5b0fa1f5a3e4a630d0c23035ecb37c7e35e47dd0425e8899eaf4c8`。保存gateと一致し、両CPU state/RAMと音源の論理状態も一致した。「生成PCM」と実際にwriteで受理された508199標本は別の記録であり、混同しない。

## 比較の限界

同じruntime、製品、入力、sink、音量/muteであることを照合したが、別時刻の過去2runと新しい1runの比較である。今回の方が遅かったことから、切断が遅延を引き起こしたとも、RDPが一切影響しないとも結論しない。以前の[SMT同時実行との関連](LINUX_SMT_ACTIVITY.md)を否定する試験でもない。

RDPの既知listener（TCP3390）の接続は採取前後および終了後の照合で0だった。採取中ずっと切断していたことを連続したnetwork監視で証明する方式ではない。今回はperfを記録していないため、frame単位のSMT相手稼働、runnable待ち、IRQ寄与をこのrunから分離することはできない。CPU/GEN費用増加の要因を特定する資料には不足し、#3291/#3548/Issue1は解消として完了しない。

## 検証・保存先

既存ready checkerの349入力・16コード・kernel/runtime hashは採取前後で全一致。導入済みSigma 0.15.7のhashは`10f27b3bab34c450ab40d484fc0a7183403a3b1c74e5a35e42158df59bbeb5c0`。run固有181入力も終了後に再hashして一致し、保存1-A/4-Aと共通95入力のhashも一致した。

終了0、全600frameのtimelineと相対時間が一致、全writeのior0・受理位置連続、lost counter0、sink/音量64%/mute保持、Sigma・録音・所有process group・sink inputの回収に成功した。lost counter0をperfイベント欠落0の意味では使わない。

私有共有先は`FM7emu/rdp-disconnected-3851-20261224`。`measurement-1`、`single-run-comparison.json`、`independent-verification.json`、`input-rehash.json`、解析スクリプトを保存した。回収archive `rdp-disconnected-3851-evidence.tar.gz`はLinux/WindowsともSHA256 `f865f6c6b86e9671ab6fe37a3373cef235b7eece29c0f4067dc02688765e883e`。媒体・PCM・録音はGitへ登録しない。

## 実行手順の記録

採取に使用した[wrapper](../tools/run-rdp-disconnected.py)は、既存frozen packageのcheckerを実行し、接続中の保存runとsink/音量/muteが同じこと、RDP接続0、他の再生・Sigmaなしを検査してから、既存runnerを1回だけ起動する。既存出力への上書き・再試行はしない。実採取に加え、接続あり／sink変更／既存出力の拒否、正常時1回のみ、採取後再接続時の失敗を、外部processを起動しない5条件で検査した。`--help`も確認した。

以下はLinuxの一般ユーザー用の手順例。新しい採取を自動的に許可するコマンドではない。今回の`measurement-1`は再利用できない。

```sh
python3 tools/run-rdp-disconnected.py \
  --package ~/Dropbox/.agent/FM7emu/linux-irq-sched-3819-20261224 \
  --baseline ~/Dropbox/.agent/FM7emu/linux-irq-sched-3819-20261224/campaign-bMMrX6/1-A/run-result.json \
  --output /private/new-disconnected-measurement
```
