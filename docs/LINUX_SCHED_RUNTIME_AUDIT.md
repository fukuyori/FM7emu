# 保存済みruntimeイベントの検査（#3817）

2026-12-24、#3776/#3777で保存した`campaign-bXXVbi`の2-B／3-Bを再解析した。新しいperf記録やAPI、OS設定変更はない。

## 利用できた値

主TID 16598／16623の`sched_stat_runtime`は13078／13913件、累積12398809637／12516377158nsだった。payloadのpidで対象を選び、イベント発行元pidとは区別する。今回の対象イベントは全件発行元も主TIDだった。

保存済みの各13個、計26個の`/proc/PID/schedstat` runtime値が、イベントの先頭からの累積値と全て整数で完全一致した。対応イベントはsnapshot読取り終了以前にあり、読取り開始に対する経過は最大912155ns。一つは読取り開始より35794ns後、読取り終了より前に発行されていた。snapshotを一点の瞬間として扱わない検査も加えた。

全イベント数とraw sample件数、報告LOST=0、全属性のmonotonic時計を再検査した。WindowsとLinuxで8つの境界・由来検査が成功し、保存実データの解析結果も入力hashを含めて一致した（絶対パスのOS差を除く）。

## 供給窓への対応と限界

既知の8供給観測窓へ、発行済みcounterの変化を対応付けた。UTIMEのµs丸めと保存済み時計オフセット範囲を両方保持する。これは、その区間内に発行された会計値の差であり、連続的に読んだCPU時計ではない。

| 窓 | scheduler on-CPU ms | 発行済みcounter差 ms |
|---|---:|---:|
| 2-B 1 | 15.802000 | 15.999906 |
| 2-B 2 | 20.244000 | 19.999786 |
| 2-B 3 | 20.133000 | 19.999762 |
| 2-B 4 | 15.502000 | 15.999771 |
| 3-B 1 | 18.339000 | 17.999979 |
| 3-B 2 | 18.067000 | 18.000568 |
| 3-B 3 | 22.008000 | 21.999267 |
| 3-B 4 | 17.897178 | 17.991905 |

境界直後のbucketは999646〜1001119ns、約1ms分だった。counter差がon-CPU時間より大きい窓もあり、差は−339021〜+497771ns。合計の差が小さくても、これをIRQ時間やIRQ時間の厳密な上下限としない。解析JSONにもこの制約を記録する。

## カーネルの会計方式

保存headerと現在のreleaseはいずれも`7.0.0-56-generic`。現在の`/boot/config-7.0.0-56-generic`はSHA256 `48a75643d29a1ca173c8b20af86c14c87e6dcd4f291b362feb54d5276a00eb38`で、`CONFIG_VIRT_CPU_ACCOUNTING_GEN=y`、`CONFIG_SCHEDSTATS=y`、`CONFIG_IRQ_TIME_ACCOUNTING`と`CONFIG_PARAVIRT_TIME_ACCOUNTING`は無効。現在のschedstats設定は0、clocksourceはtscだった。

公開v7.0の[実行時間更新](https://github.com/torvalds/linux/blob/v7.0/kernel/sched/fair.c#L1232)ではrunqueue task clockの差をruntimeイベントへ出す。[task clock更新](https://github.com/torvalds/linux/blob/v7.0/kernel/sched/core.c#L786)のIRQ差引きは`CONFIG_IRQ_TIME_ACCOUNTING`等の条件付きである。これは公開実装の参照であり、配布版の全patchが同じという主張ではない。今回の設定・記録から、runtimeイベントをIRQを除いた厳密な主thread CPU時間として採用する根拠は得られない。

従来の「on-CPUには割込み等を含み得る」という制約を撤回しない。新APIやカーネル設定変更へ移らず、割込み寄与まで調べる場合はschedとIRQ/softirq、x86のlocal timer等を別イベントで併記する追加計測が必要になる。前回の最大4runは終了済みなので自動追加しない。

## 再現と証拠

```sh
python3 tools/test-sched-runtime.py
python3 tools/analyze-sched-runtime.py /private/campaign-bXXVbi \
  --output /private/new-runtime-analysis.json
```

出力先は保存入力の外に新規作成する。指定私有共有先`FM7emu/sched-runtime-3817-20261224`へ解析器、両OSの解析JSON、現在のkernel設定読取り結果を保持した。元のperfデータは既存の保存先のまま保持し、再採取・媒体更新・製品変更はない。
