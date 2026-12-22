# Windows loopback diagnostic

FM7emuの比較用診断。NAudio.Wasapi 2.2.1を固定して使用する（MIT、[著作権表示](LICENSE.NAudio.txt)）。
製品backendや音声設定は変更しない。ビルド中間物・依存package・実行体は`build/`へ出力する。

```powershell
& tools/audio-loopback/build.ps1
dotnet build/audio-loopback/bin/LoopbackCapture.dll --help
python tools/prepare-native-audio.py --with-media
python tools/record-native-audio.py --frames 600 --label unique-run-name --exit-mode stop1
python tools/analyze-loopback-audio.py build/loopback-capture/unique-run-name
```

Python解析はNumPyを使用する。labelは未使用名を指定する。
終了時排出修正版の検査は `--exit-mode stop1`（SND-PCM-STOP mode1）か `queued`（QUEUED=0待ち）を指定する。
どちらも排出後に追加の100ms待機を入れず、PCM/traceの書出しをclose前に済ませる。
`wait100`は旧収録の再現用で、従来の排出後100ms待機を残す（省略時の既定値もwait100）。
`--require-exact`を解析へ付けると、位置合わせ後の全標本が一致せず、または収録の連続性等が成立しない場合に終了1を返す。
既定の解析は数値・差を記録する。振幅差などを許容する未知の閾値は置かない。

既定のrender endpointをWASAPI共有loopbackで収録する。Console/Multimediaの選択先、開始/終了時のvolume/mute、
終了時の既定endpointを記録する。録音は選択したendpoint全体であり、他のアプリ音も含み得る。
マイク収録ではない。システム音量やmuteのsetterは使用しない。
現在の48kHz endpointの解析に対応し、異なるrateを暗黙に再標本化しない。

`capture.wav`は取得したpacketのdataを連結する。位置が飛んでも架空の無音を埋めない。
`packets.jsonl`にdevice位置、WASAPIのQPC時刻（100ns）、読出しQPC/UTC、欠落/無音/時刻エラーフラグを残す。
解析では隣接packetのdevice位置から未観測区間を独立に確認する。

専用コピーの`src/audio.fs`にtrace wrapperを接続し、SND-PCM-WRITEが返した受理件数・UTC開始/終了時刻・queue/underrunと、
実際に受理されたmono S16LE列を保存する。既存queue補正後のdataであり、合成標本数とは区別する。
最大1,048,576標本・1,024writeに制限し、容量超過を黙って切り捨てない。
終了時の排出は上限付き。`wait100`だけが追加の100ms待機を行う。
RESULTカウンターは排出前の測定区間で、`queued`/`stop1`は排出後のqueued/underrunも別に記録する。
終了マーカーと収録器の子process終了観測時刻から、排出時間とclose後の正常終了時間を求める。

録音とtraceの追加負荷があるため、非計測版の性能比較へ流用しない。
raw WAV/PCM・ROM・ログは私有の`build/loopback-capture/`内に保持する。

API参照:

- [NAudio AudioCaptureClient（固定tag）](https://github.com/naudio/NAudio/blob/v2.2.1/NAudio.Wasapi/CoreAudioApi/AudioCaptureClient.cs)
- [NAudio buffer flags（固定tag）](https://github.com/naudio/NAudio/blob/v2.2.1/NAudio.Wasapi/CoreAudioApi/AudioClientBufferFlags.cs)
- [Microsoft GetBufferの位置・時刻の契約](https://github.com/MicrosoftDocs/sdk-api/blob/docs/sdk-api-src/content/audioclient/nf-audioclient-iaudiocaptureclient-getbuffer.md)
