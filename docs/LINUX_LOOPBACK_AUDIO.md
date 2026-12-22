# Linux monitor収録と受理PCMの照合

FM7emuの私有診断。既存の`pactl`と`parec`を使用する。SigmaはPATHから取得し、既定sink・音量・muteを読み取る。設定変更や追加packageのインストールは行わない。

GUIと音声サービスへ接続できる利用者sessionで、私有比較treeを用意して実行する。ROMは利用者の私有コピーに限る。

```sh
python3 tools/prepare-native-audio.py --with-media
python3 tools/record-linux-native-audio.py --frames 600 --label unique-queued --exit-mode queued
python3 tools/record-linux-native-audio.py --frames 600 --label unique-stop1 --exit-mode stop1
```

各campaignはForth/native/native/Forthの4回。source・ROM・実行体・runnerのhashを前後照合し、各runは専用コピーで実行する。出力は`build/linux-native-capture/LABEL/`。既存labelへの上書きは拒否する。既存の音声sink inputやSigma processがあれば、他の処理を停止せず開始を拒否する。

既定sinkのmonitorを48kHz・stereo・S16LEのraw PCMで収録する。録音器を先に開始し、Sigma正常終了の後も0.5秒収録して停止する。Sigma側には排出後の固定待機を加えず、受理PCMの書出しをdrainより前に置く。queued方式は残量0を上限2秒で待ち、stop1方式はSND-PCM-STOP mode1の成功を要求する。

録音側は`parec --latency-msec=20 --process-time-msec=10`を指定する。実機の既定値はfragment384,000byte（48kHz stereo S16で2秒）で、短い収録の音声がstdoutへ出る前に終了する問題を記録した。明示指定後はfragment3,840byte（20ms）となり、同じ終了後0.5秒の手順で短い4runの左右全標本を回収できた。これは録音streamのbuffer指定であり、既定sinkや音量の変更ではない。

受理列はqueue補正後にSND-PCM-WRITEが返した件数を保存する。解析はNumPyを使用し、Windows側へcampaignを取り出して実行できる。

```powershell
python tools/analyze-linux-native-audio.py build/linux-native-capture/unique-queued
python tools/analyze-linux-native-audio.py --self-test
```

左右それぞれを受理mono列へ整列し、全標本一致と同一の整列位置を要求する。受理traceのior、連続offset、合計件数、排出後queued=0、campaign完了、入力hashとsink状態の前後一致も成功条件に含める。任意の振幅許容差は設けない。中断campaignを成功へ読み替えない。

解析器の`exact`は受理列の区間に対する判定であり、区間外の余剰音声は含まない。今回の実機検査では別途、整列位置より前と受理列末尾より後の各channelについて、標本数と非0件数も集計する。測定中と排出後のgap/lost/underrunも個別に読み、`exact`だけで全条件の合格とは扱わない。

`parec`のraw出力にはpacket位置・時刻・欠落flagがない。全標本一致でデジタルmonitorの受理列と末尾を照合できるが、無音中のtransport連続性までは証明できない。予期しない0値は標本差として検出し、それだけで原因を決めない。物理スピーカーの出力と聴感はこの収録では判定できない。

準備段階では構文検査、合成PCMの完全一致・末尾欠落・0値置換・挿入、正常campaignと中断・状態変更・入力変更・traceエラーの拒否を検査した。Linux実収録は#3497で行い、[Linux結果](NATIVE_AUDIO_LINUX_RESULTS.md)へ記録する。
