# 包絡率getterの製品接続（#3811）

2026-12-24、[#3808の私有比較](ZERO_RATE_BENCH.md)で採用した改訂案を`src/audio/fm-envelope.fs`へ接続した。AR/DR/SRの率0ではpacked周波数の範囲検査を保ってkey scale計算を省き、非0では上流で値域が保証された有効率計算を展開する。公開`FM-EG-EFFECTIVE-RATE`とrelease率getterは変更していない。

製品3getterと周波数検査helperのtoken列を、検証済み私有候補と照合して一致した。差はhelper名とコメント。公開2定義は接続前と同じだった。

## 常設試験

`tests/fm-zero-rate.fs`は変更前のgetter計算をoracleとして保持する。417864条件の値・例外とgetter前後の全FM状態を比較し、公開有効率関数の範囲外例外と境界も検査する。単体835735検査。試験作成時にoracleのCASE分岐でselectorを引数に混ぜる誤りを検出し、実行tokenを先に選ぶ形へ修正してから全回帰へ進めた。

Windows・Linux・macOSの導入済みSigma 0.15.7で、各58試験が終了0、各845731検査が成功、スキップなし。4つの専用成功markerも成立した。各試験の固定source・tests・ROM・媒体・runtimeのhashは前後一致し、3OSが試験したsource/test 135ファイルは現在の製品と一致した。

## 600frameの接続検査

既存のデバイスなし600frame workloadを製品sourceから生成し、時刻記録の有無で比較した。両run終了0、固定入力不変、時刻列の逆行なし。生成PCM958292byte、音源状態35784byte、各CPU状態152byte、各RAM65536byteが全byte一致し、以前の保存済み製品接続前gateともhashが全て一致した。

- 生成PCM：`ced550527b5b0fa1f5a3e4a630d0c23035ecb37c7e35e47dd0425e8899eaf4c8`
- 音源状態：`2eee8c37cde43ac7c2d87fc5e95aff85877b0a58c012f5058bd624caa2347ab2`

この検査は音声デバイスへの供給や録音を含まない。#3808の費用削減結果も単一固定状態の結果であり、長時間の供給切れ解消へ代用しない。#3548/#3291とIssue #1は継続する。

後続の[実デバイス600frame対照](ZERO_RATE_LINUX_CAPTURE.md)では、供給切れが通常3／2回、反映後5／6回で、全runに録音不一致が残った。固定状態の短縮を音切れ改善として扱わない。

## 証拠の保存先

指定私有共有先の`FM7emu/zero-rate-product-3811-20261224`にsource archive、3OS回帰ログ、製品token照合、600frame gateと保存基準照合を保持する。ROM・ディスク本体はGitへ登録しない。LinuxとmacOSの試験コピーは別名にする。初回macOSの共通名コピーではDropbox同期によってROM参照がLinuxの絶対パスへ置き換わり、7試験がスキップされたため、その記録を保持してmacOS専用コピーで全試験をやり直した。媒体本体は変更していない。
