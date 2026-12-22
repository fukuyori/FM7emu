# macOSの既定出力を変えないデジタル音声収録の調査

2026-12-22、#3518。SDKと公開サンプルで確認したAPI契約、および次に行う診断操作を記録する。

## 結論と現在の到達点

第一候補はCoreAudio process tap。既定出力を変更するAPIを使わず、既存出力device UID/streamを対象とするtapを作成できる。`CATapUnmuted`は収録とhardwareへの再生を両立する契約である。ただし本調査ではtap作成・収録・権限要求を実行していない。メイン担当が性能測定後にコンパイルし、収録実行の判断後に、収録可否と受理PCMとの完全一致を検査する。

本工程で行ったMac操作は、SSH経由でのSDKヘッダの読み取りのみ。Linux機には接続していない。既定デバイス、音量、TCC設定、Sigmaを変更していない。後述の公開サンプルでSwift名を確認し、診断ソースを準備した。Mac上でのtypecheck・コンパイルはメイン担当が性能測定後に行う。収録実行は権限要求を含めて判断した後に行う。

作業引き継ぎ時の環境情報はmacOS 27.2.1/arm64、既定出力は内蔵スピーカー48 kHz/stereo、BlackHole 2chはインストール済みだが既定出力ではない。この情報は本調査で再取得していない。

## 一次資料

接続先の`xcrun --show-sdk-path`は`/Library/Developer/CommandLineTools/SDKs/MacOSX.sdk`。以下の表はそのSDK内の宣言・説明を2026-12-22に読んだ結果。後述のSwift診断は公開サンプルも参照し、その表示条件を保持した。Appleヘッダの実装コードは転載していない。

| ヘッダ（各frameworkのHeaders内） | 確認した契約 |
| --- | --- |
| CoreAudio/AudioHardwareTapping.h | `AudioHardwareCreateProcessTap`/`AudioHardwareDestroyProcessTap`はmacOS 14.2以降 |
| CoreAudio/CATapDescription.h | process選択、stereo/mono mixdown、device UIDとstream指定、private、mute behavior |
| CoreAudio/AudioHardware.h | PIDからprocess objectへの変換、tapのASBD、private aggregate/tap構成、IOProcとtimestamp |
| ScreenCaptureKit/SCStream.h | audio output type、capturesAudio、sampleRate、channelCount、captureMicrophone |

## CoreAudioで準備する診断の設計

1. 収録前に既定outputのobject ID/UID、stream index/ASBD、音量とmuteの読取値を記録する。設定値は書き換えない。
2. 再生するSigmaのPIDを`kAudioHardwarePropertyTranslatePIDToProcessObject`のqualifierへ`pid_t`として渡す。返る`kAudioObjectUnknown`はエラーなしでも起こる契約なので、その場合は収録を開始しない。PIDは音声子プロセスを含め、実際にHALへ出力しているプロセスを確認する。
3. process、既定出力のdevice UID、streamを指定した`CATapDescription`を構成する。`privateTap`を有効、mute behaviorを`CATapUnmuted`とする。device stream指定のtapは、そのstreamのformatに一致する契約。mono/stereo mixdown版は変換を挟むため、まずdevice stream指定を検討する。
4. tap作成後、`kAudioTapPropertyUID`と`kAudioTapPropertyFormat`を読む。formatは`AudioStreamBasicDescription`であり、float32/stereoであることを決め打ちしない。
5. `AudioHardwareCreateAggregateDevice`でprivate aggregateを作成し、`kAudioAggregateDeviceTapListKey`でtap UIDを登録する。`AudioDeviceCreateIOProcIDWithBlock`または`AudioDeviceCreateIOProcID`でそのaggregateにIOProcを接続し、`AudioDeviceStart`で開始する。`kAudioSubTapDriftCompensationKey`は0とし、実際のformatとrateを記録する。既定output/inputのsetterや、物理出力deviceへの再生IOProcは使用しない。メイン担当が短い既知PCMの診断で、tapだけのaggregateの作成・開始結果を記録する。
6. 入力`AudioBufferList`を元のbuffer構成・byte列のまま保存し、各callbackのbyte数、累積frame位置、`inNow`/`inInputTime`の全値とvalid flagsを記録する。NULL bufferやformat変更、欠落、overflowは診断失敗とし、黙って補間しない。IO callbackから直接ファイル書込を行わず、事前確保した領域へ退避する設計にする。
7. 停止時は`AudioDeviceStop`、`AudioDeviceDestroyIOProcID`、`AudioHardwareDestroyAggregateDevice`、`AudioHardwareDestroyProcessTap`の順に回収し、各OSStatusを記録する。途中失敗でも作成済み資源を回収する。既定output/inputと音量/muteを再読し、開始前と照合する。

propertyの読取、tap作成、aggregate作成、IOProc登録、IO開始・停止、各資源の破棄について、それぞれ`noErr`を成功条件とする。失敗はAPI名、OSStatusの符号付き数値・hex（印字可能ならFourCCも）、作成済みobject IDを記録する。非zeroを一律に権限エラーとは解釈しない。`noErr`でもprocess objectがunknown、入力bufferが来ない、継続的にゼロ、期待formatと違う場合は収録成功ではない。

private tapは作成clientだけに可視という契約。private aggregateも一時的なHAL objectの作成であり、システムに一切影響しない処理とは扱わない。tap/aggregate作成とIO開始によるCPU負荷、バッファリング、対象processとの相互作用は実測が必要。`kAudioAggregateDeviceTapAutoStartKey`を非zeroにした場合、aggregateのstartはtapが最初の音声を受けるまで待つ契約で、private指定も必須。無音時の開始待ちを考慮する必要がある。

## 時刻と比較の限界

IOProcの`inInputTime`は入力先頭frameの取得時刻を表す。valid flagsを確認せずsample timeやhost timeを使用しない。これをSigmaの送信packet IDやDACでの提示時刻と同一とは扱わない。packetとの対応は既存の受理PCMログと内容・順序を比較して決める。

tapの観測点はデジタル音声経路であり、スピーカーの音響出力を測るものではない。また今回読んだ宣言だけでは、hardware volumeや後段の変換に対する厳密な観測位置までは確定しない。Sigmaの受理mono16 PCMを左右両chと比較し、尾部欠落・挿入・重複・左右差を報告する。floatが得られた場合も元のfloat値を保持する。任意の許容誤差で一致と判定しない。完全一致しなければ、形式変換・rate変換・tap観測点を追加調査し、原因を確定するまで合格にしない。

## 権限とScreenCaptureKitの位置付け

現SDKにAPIがあることと、SSH起動した診断が音声収録を許可されることは別である。**権限の可否は、まだ実行で確認していない。** 今回のヘッダ確認では、CoreAudio process tapのTCC状態、署名やCLI起動元への権限帰属は確定していない。`NSAudioCaptureUsageDescription`は後述の公開サンプルで実使用を確認して診断用Info.plistへ追加した。これはApple公式宣言の証拠とは区別する。

本工程では収録APIを呼ばず、権限promptを起こしていない。許可を確認するために実収録を試す操作は、本調査では行わない。メイン担当が診断toolを用意して実行する段階で権限の可否を確認する。診断実行に進む前に、権限要求を伴う操作について別途判断する。

ScreenCaptureKitも候補として残る。SDK上は`SCStreamOutputTypeAudio`でCMSampleBuffer内のAudioBufferListを受け取り、`capturesAudio=true`、`sampleRate=48000`、`channelCount=2`を指定できる。`captureMicrophone`は既定falseであり、明示的にもfalseとする。`excludesCurrentProcessAudio`は収録プロセス自身の除外で、Sigma PID指定の代用ではない。画面/アプリのfilter、権限、buffer timestampと実出力の対応は追加確認が必要。今回ScreenCaptureKitの起動や画面共有対象の列挙は実施していない。

BlackHoleを既定にする方法やmulti-output deviceへの切替は、今回の「既定出力を変えない」条件には採用しない。既定inputのマイク収録も目的のデジタルPCM比較には使用しない。

## 次の判断

process tapを優先する。準備した最小診断をメイン担当が性能測定後にコンパイルし、Swift importと公開APIだけを使う構成を確認する。収録は長時間性能測定と分離し、最初は短い既知PCMで形式・時刻・回収・設定不変を確認する。成功後に既存`prototypes/native-audio/bench.fs`と`loopback-trace.fs`の受理PCM・尾部比較へ進む。#3518ではこの後に実収録と受理PCMの比較を行うため、本資料の作成で完了とはしない。

## 準備した最小診断と性能測定後の確認

[AudioCap README](https://github.com/insidegui/AudioCap/blob/6f609e8ad1b1e11fa0e8edbe91864cb099f00de3/README.md)、[ProcessTap.swift](https://github.com/insidegui/AudioCap/blob/6f609e8ad1b1e11fa0e8edbe91864cb099f00de3/AudioCap/ProcessTap/ProcessTap.swift)、[CoreAudioUtils.swift](https://github.com/insidegui/AudioCap/blob/6f609e8ad1b1e11fa0e8edbe91864cb099f00de3/AudioCap/ProcessTap/CoreAudioUtils.swift)、[Info.plist](https://github.com/insidegui/AudioCap/blob/6f609e8ad1b1e11fa0e8edbe91864cb099f00de3/AudioCap/Info.plist)を固定commitで参照した。READMEは公開の権限check/request APIがなく、私用TCC APIを無効にすれば初回収録開始時に権限を要求すると説明している。今回の診断は私用TCCを使わず、この説明を現環境で実証したとも扱わない。sampleが述べる導入版14.4と、SDK宣言の14.2は区別する。

[LICENSE](https://github.com/insidegui/AudioCap/blob/6f609e8ad1b1e11fa0e8edbe91864cb099f00de3/LICENSE)を確認した。Swiftソース先頭へ著作権・再配布条件・免責を保持した。診断バイナリを配布する場合も、その条件に従い同じ表示を付属文書等へ保持する。

`tools/macos-audio-tap.swift`と`tools/macos-audio-tap-Info.plist`を準備し、Macの性能測定終了後に次の構成でコンパイルと実際の`--help`表示を確認した。exit0、コンパイル診断なし。収録APIの実行と権限の確認は、短い収録検査で別に行う。

```sh
xcrun swiftc -swift-version 5 -module-cache-path build/swift-module-cache tools/macos-audio-tap.swift \
  -framework AudioToolbox -framework CoreAudio \
  -Xlinker -sectcreate -Xlinker __TEXT -Xlinker __info_plist \
  -Xlinker tools/macos-audio-tap-Info.plist -o build/macos-audio-tap
build/macos-audio-tap --help
```

引数は`--pid PID --seconds SECONDS --output NEW_DIRECTORY`。`--help`と引数検査は収録APIを呼ばない。実収録はこの段階では実行しない。最大30秒、事前確保64 MiBと65536 buffer recordの上限があり、overflowを記録し非zero終了する。SIGINT/SIGTERMでは停止・回収・記録へ進む。SIGKILLや異常終了での回収は保証しない。

sampleでSwift名を確認できた`stereoMixdownOfProcesses`を使用し、指定PIDのHAL objectだけを対象にする。前述のdevice stream指定方式は将来の比較候補であり、現在の実装には含めていない。tap-only private aggregateを使い、物理input deviceは追加しない。sampleの物理outputをaggregateへ含める構成からは意図的に差があり、tap-only構成で開始できることは現地確認が必要。

callbackではraw byteと各bufferのindex/channel数/byte数/連結ファイル内offset、およびcallbackのnow/input/output timestampを事前確保領域へ記録する。終了後に`buffers.raw`と`capture.json`を新規ディレクトリへ書く。rawの並びはcallback順、その中のbuffer順。ASBDは開始・終了時に保存し、差があれば失敗とする。format変更が途中で起きて元へ戻るケースやtimestampの連続性は自動判定せず、後段の検査に残る。生のhostTime/wordClockTimeはJSON数値精度を失わないよう10進文字列で保持する。

収録完了判定は無入力・NULL/空buffer・overflow・終了時format差・回収失敗・既定input/output差の検出までである。全ゼロ音声、frame時刻の連続性、左右PCMの完全一致、volume/muteの不変は自動検証していない。ソースにvolume/mute/default setterはないが、これを実測の不変確認とは扱わない。processが実際の音声出力子PIDであるかの確認も実行側の責任。内容一致の判定には既存受理PCMログとの比較が別途必要。

## 収録runnerと解析

`tools/record-macos-native-audio.py`は専用コピーでSigmaを起動し、AUDIO-OPEN後にtapの開始を待つ。ゲスト時刻とPCMを先へ進めず、tap開始後にpaceの基準を設定して通常の先入れと測定を始める。指定PIDをhelperへ渡し、終了後0.5秒を収録してTERMでhelperを正常回収する。受理PCMの保存はdrainより前、排出後の固定待機はSigmaへ加えない。既定装置・音量/muteと入力hashを前後照合する。

```sh
python3 tools/record-macos-native-audio.py --frames 60 --label macos-probe-unique --exit-mode stop1
```

初回の音声録音許可が必要な場合はMac側で利用者が操作する。許可操作が30秒のready期限を超えるとそのcampaignは失敗として保存し、許可後に新しいlabelで再実行する。本測定とは分け、まず短い検査で経路を確かめる。

`tools/analyze-macos-native-audio.py`はWindows上でASBDとbuffer配置を検証し、48kHz stereoの各channelをS16受理列と厳密比較する。sampleTime/hostTimeはvalid flagを確認し、sampleTimeが有効な区間のframe連続性を検査する。timestampをDAC時刻とは扱わない。PID、完了状態、hash記録、trace、排出後queued、設定不変も成功条件に含める。

```powershell
python tools/analyze-macos-native-audio.py build/macos-native-capture/macos-probe-unique
python tools/analyze-macos-native-audio.py --self-test
```

Pythonの構文、実help、Forthのready word、解析の合成正例・末尾欠落・0値挿入・format破損・時刻飛び・PID不一致・中断campaignの拒否を検査した。実際の受理PCM一致は#3526で確認する。

## 短い実収録の結果とローカル実行

2026-12-22、SSHから60frame stop1 ABBAを試行した。最初はSMPTETimeの型をJSONに直接渡してNSInvalidArgumentExceptionとなった。SDKの実型を確認し、type/flagsをrawValueで保存するよう修正。Swiftのmetadata self-testとJSONの妥当性検査も追加し、再コンパイル後のself-testが成功した。最初の失敗記録は保持する。

新しいlabelで再試行した4runは終了・回収・設定不変まで成功したが、tapの全標本が0値で、非0の受理PCMと一致しなかった。合格にはしていない。OSの公開ログに、起動元`com.apple.sshd-keygen-wrapper`について`access to kTCCServiceAudioCapture denied`、`Policy disallows prompt`が記録された。権限確認のために私用TCC APIや設定DBの変更は行っていない。

SSHからの再収録は続けず、MacのローカルTerminalで利用者が明示的に起動・許可する。起動ファイルは`tools/run-macos-audio-capture.command`。既定の`probe`は60frame stop1 ABBAだけを収録する。保存データをメイン担当が解析し、経路が合格した後に`full`でqueued/stop1各600frame ABBAへ進む。

```sh
cd ~/Dropbox/.agent/FM7emu/native-macos-20261222-1821
./tools/run-macos-audio-capture.command probe
```

起動ファイルはSSH環境からの実行を拒否し、許可のない起動元を別の方法で偽装しない。Linux機も使用しない。

### ローカルprobeの解析（2026-12-22 19:19）

利用者のローカル実行で`macos-local-probe-20261222-191907-8686`を取得した。4runとも非0音声を保存し、終了・回収・設定不変、trace、sampleTime連続性、hostTimeの順序は正常。gap・underrun・lostはすべて0だった。ただし、左右の完全一致anchorは全runで0件となり、受理PCMとの完全一致には合格していない。600frame収録はこの短い検査の合格後に進める。

tapは48kHz float32を報告するが、値はS16を32768で割った格子に一致しない。既定出力のnominal/actual rateはともに48000。形式変換・クロック・tap観測点のどこで差が生じたかは、これらの値だけでは確定できない。#3535で実streamのASBDとクロック構成を確認する。相関係数や任意の誤差で合格基準を緩めない。

起動時の`existing Sigma process; refusing capture`は、他のSigmaまで拒否するrunnerのチェックによるものだった。runnerは同じ作業フォルダーの収録だけをファイルロックで排他するよう変更した。別のSigmaを停止せず、収録対象はrunnerが起動した子PIDで指定する。Macで別Sigmaの継続、重複収録の拒否、正常終了・例外後のロック再取得を確認した。この検査では収録APIを呼んでいない。

### device streamと出力クロックを明示する比較診断

#3535では、`CATapDescription(processes:deviceUID:stream:)`で既定出力のstream 0と対象PIDを指定する。公開SDKは、このtapが指定streamと同じ形式になると規定している。private aggregateには既定出力をsubdeviceとして加え、`kAudioAggregateDeviceMainSubDeviceKey`へそのUIDを指定する。このキーはaggregateの時刻源を選ぶ契約であり、AudioClockDevice用のキーとは異なる。tapとsubdeviceのdrift compensationは無効にする。

既定出力に物理input streamがあれば開始前に拒否する。aggregateの物理output bufferは常に0で埋め、Sigmaの元の再生はunmutedのままにする。既定装置や音量のsetterは使用しない。tapとaggregate入力のvirtual ASBDが異なれば収録を拒否し、開始終了のstream一覧・virtual/physical ASBD・nominal/actual rateをmetadataへ残す。解析器もaggregate入力とtap形式の一致を検査する。

tap形式、出力とaggregate入力のvirtual/physical形式、nominal rate、stream一覧、主clock、既定装置の変更通知も、IOと同じserial queueで監視する。通知があれば失敗扱いとし、停止・listener解除・資源破棄・queue drainの後に結果を読む。通知登録・解除の失敗も成功として扱わない。開始終了のASBD照合だけでは、途中の変更と復元を検出できないためである。

Macで全文の型チェック、収録APIを呼ばないmetadata保存・合成outputゼロ化のself-test、実helpが成功した。主担当が同じ共有先でコンパイルし、旧helperを残して新helperを配置した。ソースSHA256は`bcc70b16a020a9bef990b600e5561ba3ae41e5c7e391261d04bdbf1c7d52962c`、実行ファイルは`ffd165d6acfb125cb5f7884445c941b75833fc72d0bf89a2586d1ad211d87820`。

これは原因を切り分けるための比較構成であり、PCM差を解消したという結論ではない。新構成での実収録とlistenerの登録・解除は、次のローカルprobeで検査する。設定不変・資源回収・時刻・左右PCMを照合してから結果を判断する。同じ`probe`コマンドを使い、旧収録データは残す。

### 出力clock明示版probeの結果（2026-12-22 19:40）

利用者がローカルで再収録した`macos-local-probe-20261222-194048-8963`を取得し、解析器で合格した。Forth/native/native/Forthの4runすべて、左右各52,715標本が受理PCMと完全一致。不一致・末尾欠落は0、左右の開始offsetも各run内で一致した。先頭offsetは順に5201、5201、5233、4689 frameであり、固定値を仮定していない。許容誤差・正規化・resamplingは使っていない。

48kHz stereo float32、tapとaggregate入力のASBD一致、主clock UID一致、sampleTime連続性とhostTime順序、PID、入力hash不変、trace、終了排出まで検査した。各runのgap・underrun・lost、format/device変更通知、回収エラーはすべて0。既定入出力、音量/muteも前後で一致した。

旧構成は完全一致に失敗し、新比較構成は成功した。ただしtap指定とclock構成を同時に変えたため、どちらが差を生んだか単独では確定していない。Sigmaの変更は行っていない。この結果で短い収録経路を合格とし、次はローカルで`./tools/run-macos-audio-capture.command full`を実行してqueued/stop1各600frame ABBAを取得・解析する。これはデジタルtapの検査であり、スピーカーの音響出力の評価ではない。

### 600frame本収録の結果（2026-12-22 20:01）

利用者のローカル実行による`macos-local-queued-20261222-200153-9202`と`macos-local-stop1-20261222-200153-9202`を取得した。各方式ともForth/native/native/Forthの4run、合計8runが解析に合格。左右それぞれの全受理標本が完全一致し、不一致・末尾欠落0、左右offset一致。queuedは全run483,946標本、stop1は順に483,946・483,946・483,947・483,946標本で、各run自身の受理列と比較した。

全8runで600frameの測定中gap/underrun/lost=0、排出後queued=0。queued方式は測定後から排出後の照会までにunderrunが各1増え、stop1方式は排出後も0だった。測定中の供給不足と排出後の値を混同しない。queued方式は残量だけをポーリングし、stop1方式は明示的な排出停止を要求する。参照Sigmaソースでも、draining中は空リングのunderrun加算を抑制する構造になっており、この方式差と整合する。受理音声は両方式とも最後まで完全一致している。

入力hash、PID、48kHz stereoのtap/aggregate ASBD、主clock、sampleTime連続性、hostTime順序、trace、終了回収、設定不変がすべて合格。形式/装置変更通知0、cleanupErrorsなし、子とhelperは全回exit0。排出後の固定待機をSigmaに追加せず、受理ファイルは排出前に保存した。診断helperの終了後0.5秒の収録はSigma側の待機とは区別する。#3517/#3526/#3528/#3537のMac収録工程を完了とする。Linux機には接続していない。
