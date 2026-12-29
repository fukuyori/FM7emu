# 標準2D WRITE TRACKの対応仕様（#3314）

2026-12-19に対応仕様を確定し、2026-12-21にD77再構築（#3345）とFDC接続（#3346）を実装した。`src/fdc-write-track.fs`が標準2D MFMのWRITE TRACKを扱う。#3347でゲームの新規FORMAT・保存再読込を確認した（末尾）。以下には実装前の採取記録も残している。

## 根拠と区別

- 富士通MB8876A/MB8877Aデータシート、冊子p4-31〜4-36（私有コピー`references/mb8877.pdf`、PDF p5〜10）。コマンド、status表、MFM形式をページ画像で確認した。SHA256 `72edc220771ba2d3bdd91b0ed95b84a1cb376485889e220245781131855383b2`。
- Western Digital [FD179X-01 Data Sheet, October 1979](https://bitsavers.trailing-edge.com/components/westernDigital/FD179X-01_Data_Sheet_Oct1979.pdf)、p14のWRITE TRACKと制御バイト表、p17のMFM送信例。互換コントローラーの補助資料であり、FM-7実機の測定結果ではない。私有コピー`references/fd179x-3017.pdf`、SHA256 `e51aef0933d88e7705f6f774ffb3238e8e8096bd9b9d774a985d95ef5766e3ce`。
- 通常の製品コードで採ったWizardry/Hydlide IIのF4各80回・status10の既存ログ。[GAME_COMPATIBILITY.md](GAME_COMPATIBILITY.md)を参照。
- 送信内容の採取には別の診断shimを使う。常時DRQを供給し、F7を2記録バイトとして数え、6250記録バイトで仮完了する。これは送信内容を引き出す刺激であり、実コントローラーのタイミング、取りこぼし、FORMAT成功を検証するものではない。`build/write-track-3314/`に限定し、本体への組込み・媒体へのWRITE TRACK反映・保存を行わない。

資料や他エミュレーターのコードは取り込まない。ROM、ゲーム媒体、送信バイナリー、資料PDFと画像は公開しない。

## コントローラーの送受信

WRITE TRACKはType III、コマンドF0/F4（Eなし/あり）。F4のbit2はE待ちであり、WRITE SECTORのフラグとして解釈しない。富士通p4-32の15msは2MHz条件で、現行の1MHz FDCモデルでは30ms（メインCPU60000cycles）に相当する。

WD資料p14本文は先頭DRQを直ちに発生させ、indexまでに先頭データがなければLost Dataで終了すると説明する。一方、p13のWRITE TRACK専用フローはhead待ち→protect確認→先頭DRQ→3バイト時間後の供給確認→index待ちの順である。本文とフローにはこの違いがある。初回モデルは具体的なp13フローを優先し、E付きでは現行のhead待ちを適用後、先頭DRQの3バイト時間以内の供給を要求する。WRITE SECTORからの推測ではなく、WRITE TRACKフローにも同じ猶予が明記されていることを根拠とする。実機でこの順序を確認した結果ではない。途中の供給不足ではLost Dataを立て、0を記録してindexまで継続する。

現行モデルの300rpm、MFM 32µs/記録バイトを維持すると、1回転200ms＝6250記録バイト、メインCPUでは64cycles/記録バイトとなる。この値は既存の近似モデルからの換算であり、FM-7実機の回転数・クロック測定ではない。コマンドを受けた瞬間から6250回DRQを出して終了する方式にはしない。index待ちと記録期間を区別する。

| MPUが送る値（MFM） | 記録される内容 | 消費する記録バイト時間 |
|---|---|---:|
| F5 | missing clock付きA1、CRC初期化 | 1 |
| F6 | missing clock付きC2 | 1 |
| F7 | コントローラーが生成するCRC上位・下位 | 2 |
| その他 | 通常MFMの同値バイト | 1 |

`F5 F5 F5 FE C H R N F7`がID、`F5 F5 F5 FB payload F7`が通常データ、F8ならdeleted dataである。F5/F6を通常のA1/C2と混同しない。データ部でもF5/F6/F7は制御値として解釈されるため、単純に「Nで決まる数の生バイト」を切り取る実装にはしない。通常のF8〜FEはMFMでは素通しで、同期列のないFE/FBを新しいID/data markとしない。

富士通p4-36のMFM例は先頭`4E×80, 00×12, F6×3, FC, 4E×50`、各IDとデータの前は`00×12, F5×3`。例は26×256byte/trackであり、そのセクター数をFM-7標準2Dの16と取り違えない。ゲームのギャップ長がこの例と同じであるとは仮定しない。

Type III WRITE TRACKのstatusはbit7 Not Ready、6 Write Protect、5 Write Fault、2 Lost Data、1 DRQ、0 Busy。bit4/3は0（富士通p4-33）。実装前の未実装status10は互換動作を表す値ではなく、当時のコードの拒否結果である。

## ゲーム送信の採取結果

同じWindows Sigma0.15.5から、専用コピーを使い両ゲームを別processで起動した。各80コマンドの採取後に診断用例外`-4991`で停止し、sector copyなどの後続処理へ進めずにbufferを破棄した。両方ともdrive1、F4、物理C=0〜39/H=0〜1の順で、各trackに一致するCH、R=1〜16、N=1を持つ16組のID/dataを採取した。解析したsector数は各1280。

| 送信内容 | Hydlide II | Wizardry |
|---|---|---|
| 先頭 | 4E×32、00×12 | 4E×80、00×12、F6×3、FC、4E×50、00×12 |
| IAM | なし | F6×3、FCあり |
| ID | F5×3、FE、C/H/R/01、F7 | 同左 |
| ID終端からdata同期の前 | 4E×22、00×12 | 同左 |
| data | F5×3、FB、E5×256、F7 | F5×3、FB、4E×256、F7 |
| 次のIDまで（最後のsectorを除く） | 4E×54、00×12 | 4E×51、00×12 |
| ID開始間隔（MPU送信バイト） | 370 | 367 |
| 仮完了までのMPU送信数 | 6218/track | 6218/track |
| F5 / F6 / F7 | 96 / 0 / 32 | 96 / 3 / 32 |

上表の形式は各80trackすべてで一致した。6218＋F7による追加32＝6250だが、6250はshimが課した停止条件であり、ゲームが自発的に選んだtrack長の測定ではない。最後の完全なdata終端までのMPU送信数はHydlide5898、Wizardry5967で、残りは末尾ギャップ。実際のDRQ間隔で送信を維持できるかは本体実装後の検証に残る。

証拠は`build/write-track-3314/{hydlide,wizardry}.fs/.log/.err`、共通shim `capture-common.fs`、私有stream、`analyze.py`、`{hydlide,wizardry}-analysis.json`、`results.json`。解析は全trackのCHRN、ID/data対、payload長・埋め値、F5/F7数、展開数を検査した。元ゲーム媒体4件とROM5件のSHA256は開始前後一致。製品コードで採った既存status10ログとは区別する。

## 初回実装の範囲

対象はD77/D88の2D媒体、MFM、物理C=0〜39/H=0〜1、1trackにR=1〜16の一意な16sector、N=1の256byte、CHが対象の物理位置に一致する形式とする。送信順は保持し、R昇順に並べ替えない。空のトラック表エントリーへの新規作成と、既存トラックの全置換を含める。新規USER DISKのFORMATが目的なので、既存の16sectorにデータだけ上書きする実装では不足する。

完全なID/data/CRC終端を16組受け取った後、indexまでのギャップを許容する。IAMの有無とギャップ長は、同期・完全なsector・記録時間の条件を満たす範囲で許容し、富士通の一例の長さに固定しない。正常なF7によるCRC生成とFB/F8を扱い、D77のdensity=0、deleted=0/10、status=0、data length=256、sector count=16へ変換する。

READ TRACK、FM単密度、2DD/2HD、N混在、重複/欠落ID、CH不一致、意図的CRC異常、トラックをまたぐID/data、弱ビット、flux・厳密なギャップ長の保存は初回対象外。これらをゲーム全体で不要と判断したものではない。

## 保護・中断・不正データ

開始前と記録中に媒体の世代、ドライブ、面、物理位置、書込み許可を確認する。readonly/内部protect/ZIPは既存ポリシーに従い媒体を変更しない。Write Protectは40、Not Readyは80、取りこぼしは04で区別する。FDCのForce InterruptでDRQとBusyを解除し、既存のIRQ条件を維持する。

解析用の作業バッファに一周分を上限付きで収め、完全な受入形式とD77候補を検証するまでは搭載媒体へ交換しない。不正/対象外のstream、途中中断、媒体交換、確保失敗では候補を破棄し、元トラックと既存dirty状態を保持する。16sector未満でも成功0を返す方式は採用しない。

この「一周単位で交換する」方式はD77を壊さないためのエミュレーター側の制約であり、実媒体で途中まで書き潰す動作の再現ではない。対象外形式・候補作成失敗の通知はWrite Fault20とし、実チップが構文を判定して20を返すと説明しない。途中でlost dataが起きた場合は04を残し、初回対応では候補を反映しない。RNF10やCRC08をWRITE TRACKの構文エラーへ流用しない。

## D77再構築と保存

トラックサイズが変わるため、現在のsector bufferの直接更新だけでは対応できない。選択したimageの対象trackを16byte header＋256byte dataの16組へ置換し、後続track offsetとimage sizeを差分更新する。未使用offsetは0を維持する。ラベル、予約領域、対象外トラックの生バイト、同じbundleの前後imageは保持する。現パーサーは非昇順offsetと複数trackの同一offsetも受け入れるため、トラック番号だけで置換範囲を計算しない。共有offsetは元領域を保持したまま新trackをimage末尾へ追加し、対象エントリーだけを更新する。全長上限`DISK-MAX-BYTES`と整数の範囲を確保前に検査する。imageの配置変更後にbundle/selected contextを再解析し、全sector検証の成功後にbuffer/context/lengthをまとめて交換する。世代を更新し、古いsectorポインターを次の転送へ持ち越さない。

保存前の外部更新検出では、「最後に読み込んだ/同一パスへ保存した時点の元ファイル長」と「現在のbuffer長」を分離する。実装前の`DISK-CHECK-SOURCE`は可変buffer長`DISK>LENGTH`を元ファイルの長さとして比較していたため、FORMATで正当に長さが変わると誤ってconflictになった。#3345で元長を独立させ、元ファイルCRCと元ファイル長の組を検査し、成功した同一パス保存後に両方更新する。`DISK-SAVE-INTO`等で別ファイルを書いたことを元パスの保存成功と扱わない。

既存の同一ディレクトリー一時ファイル、flush、再検査、renameの経路を使う。書込み/rename失敗では元ファイルを保持し、dirtyを残して再試行または別名保存できること。保存後に開き直して各sector、選択image、bundleの他imageを照合する。原ROM/ゲーム媒体は使わず専用コピーで行う。

## D77再構築API（2026-12-21、#3345）

`DISK-REPLACE-TRACK ( address bytes track drive -- )`は解析済みの16×256byte D77 track（4352byte）を受け取り、標準2Dのtrack 0〜79を追加・全置換する。CH/R/N、sector数・実長、密度、status、deleted markを検査し、不正な入力は例外にする。`WT-PARSE-TRACK`の結果を直接渡せる。入力は呼出し中だけ借用する。候補bufferでbundle全headerと選択imageの全sectorを再解析後に媒体・context・長さを交換して世代を更新する。対象外imageのsector検証は既存mount契約どおり行わず、生バイトを保持する。成功時はdirty、失敗時は搭載媒体・世代・既存dirtyを保持する。ファイル保存やFDC接続はこのAPIでは行わない。

`DISK>SOURCE-LENGTH`は最後の読込/同一パス保存時の長さ、`DISK>LENGTH`は現在のbuffer長。外部更新検査は元長と元CRCを用い、同一パス保存成功後だけ両方を更新する。ZIPからの`DISK-SAVE-AS`成功時は新しいraw保存先の長さを登録する。別directoryへの`DISK-SAVE-INTO`は元パスの検査基準を更新しない。

人工媒体の`tests/disk-track.fs`は43項目成功。増減/同サイズ、非昇順/共有offset、空track/空image、bundle前後image・対象外track・label/予約byteの保持、世代更新、再解析失敗のrollback、上限拒否、サイズ変更後の保存/再読込/再保存、export後保存、外部の内容変更/切詰めconflict、読み取り専用拒否を確認した。関連15試験すべて終了0・失敗0、証拠`build/write-track-3345/results.json`。この結果は本体FORMATの成功を示さない。

## 実装を完了とする検証

1. 人工streamでF5/F6/F7、通常A1/C2、FB/F8、F7の2バイト時間、index境界、E待ち、先頭/途中DRQ不足、Force Interruptを確認する。
2. 空trackの作成、既存trackの同サイズ/増減、非昇順/共有offsetを人工D77で確認する。前後trackとbundleの他imageはバイト単位で不変とし、全offset/size/sector countを再解析する。
3. readonly、ZIP、内部protect、途中の媒体/面/ドライブ変更、不正/欠落/超過stream、確保/保存失敗で元データ保持と非成功statusを確認する。
4. サイズ変更後の同一パス保存・再読込と、外部ファイル更新時のconflictを確認する。FORMAT以前のsector書込み、保存、bundle選択の既存試験も実行する。
5. 本体実装でHydlide IIの新規USER DISK FORMAT→キャラ作成→保存→終了→再起動後の再読込を確認する。既整形USER DISKで成功した#3307をこの代用にしない。Wizardryの新規媒体FORMAT/sector copyは確認するが、独立したmaster判定問題#3308の解決とは混同しない。

診断shimのログを通しても1〜5の本体検証を終えたとはしない。調査#3314と本体実装#3343の完了は分けて記録する。実装順は#3344（stream解析）、#3345（D77再構築/保存）、#3346（FDC接続）、#3347（本体とゲームで検証）。

## 解析器の実装（#3344完了、2026-12-19）

`src/fdc-track-parse.fs`を`src/fm7.fs`から読み込む。解析器自体は媒体・dirty・保存状態を変更せず、呼出し側が用意した独立context内へD77の16sector（4352byte）を作る。2026-12-21に#3346でFDCからの呼出しを接続した。

```forth
CREATE FORMAT-CONTEXT WT-PARSE-CONTEXT-BYTES ALLOT
\ Input and context must not overlap.
\ ( stream length cylinder side context -- error|0 )
stream length cylinder side FORMAT-CONTEXT WT-PARSE
\ On success only: ( context -- track-address track-bytes )
FORMAT-CONTEXT WT-PARSE-TRACK
```

入力長は最大6250byte、F7を2byteとして展開した記録長は6250byteちょうど。CHとN、一意なR1〜16、F5×3の同期、F7終端、256byteのpayload、IAM任意、FB/F8を検査する。順序とpayloadの通常A1/C2・F8〜FEは保持する。F5/F6/F7がCHRNやpayload内にある形式は初回対象外として拒否する。

失敗時はcontext全体を無効化・消去し、以前の解析結果を再利用させない。形式エラーは`WT-PARSE-FORMAT-ERROR`（-4680）、入力長/記録長は`WT-PARSE-LENGTH-ERROR`（-4681）。無効contextへの`WT-PARSE-TRACK`は`WT-PARSE-STATE-ERROR`（-4682）をthrowする。これらは解析器の内部エラーで、FDC statusではない。結果の所有者はcontextであり、次回parse/resetまで有効。

人工streamの`tests/fdc-track-parse.fs`は46項目成功。順序保持、IAM有無、deleted data、通常A1/C2、CRC制御、重複/欠落/不正ID、同期異常、打切り、長さ上限、無効化、独立context、前後guardを確認した。既存`tests/fdc-transfer.fs`は31、`tests/fdc-command.fs`は27項目成功。

私有の採取済みstream各80trackも同じ製品解析器で処理し、160件すべて成功。別のPython検査で出力D77 headerと全2560sectorのpayloadを照合した。媒体4件・ROM5件のhash不変。証拠は`build/write-track-3344/`の各`.log/.err`、`capture-check.fs`、`verify-output.py`、`output-verification.json`。この解析器単体の検証では実DRQ/indexのタイミングと新規FORMAT成功を扱っていない。

## FDC接続（#3346完了、2026-12-21）

`src/fdc-write-track.fs`を媒体転送層から読み込む。F0/F4ではE待ち後に先頭DRQを出し、192 CPU cycles以内の先頭byte供給を要求する。先頭byteを保持して次のindexまで待ち、400000 CPU cyclesの1回転で記録する。通常byteは64 cycles、F7は128 cycles。後続DRQは固定した回転clockを基準に出し、MPUが応答した時刻で記録位置をずらさない。最後のbyte/CRCが回転末尾を越えるstreamは成功にしない。

最初の供給不足は04で終了。記録中の供給不足は0を作業bufferへ記録してindexまで継続し、04を保持して媒体へ反映しない。完全なstreamだけを`WT-PARSE`→`DISK-REPLACE-TRACK`へ渡す。解析/確保/再構築の失敗はWrite Fault20。保護40とNot Ready80を区別し、WRITE TRACKにRNF10/CRC08を使わない。

Force Interrupt/resetでは入力と解析contextを消去する。FD1C/FD1Dの面・drive・motor変更は即時に有効性を検査し、元の値へ戻しても中断を取り消さない。tick/data経路でも媒体の世代・ready・物理位置・面・密度・保護を再検査する。候補交換に成功した後だけ媒体をdirtyにし、後続sector転送は更新された世代/contextを取得する。

`tests/fdc-write-track.fs`の37項目と関連9試験がすべて終了0・失敗0。E/先頭猶予/index/1回転、F7、欠落DRQ、status、既存dirty保持、候補失敗、中断と各条件変更、IAM/side1/空trackをレジスター経由で検証した。証拠`build/write-track-3346/results.json`。これは実機測定ではない。

## 本体FORMAT・保存再読込（#3347、2026-12-21）

Windows/PowerShellの製品コードで、トラック表を全0にした688byteの空2D imageを専用コピーとして用意した。Hydlide IIは元bundleのゲームimageを保持し、USER DISK imageだけを空imageへ置換。Wizardryは単独の空imageを使用した。診断は通常のIO/event処理をそのまま呼び出して観測し、DRQ/status/streamを差し替えていない。入力はゲストのキーラッチへの送信で、実キー・実聴取・実機測定ではない。

- Hydlide II：18240frames、F4全80trackが6218送信byte/6250記録byte、error0、Lost Data0。後続A0書込3回もerror0。SET UPへの復帰画面を確認し、同一パス保存成功、dirty=false。bundle全体は349536→697696byte。保存D77は80track/1280sector、初期化された3sector以外はE5埋めで、元ゲームimageは全byte一致した。
- この新規FORMAT済みコピーでキャラ`FMT03347`を作成。9720frames、F4なし、A0書込4回error0、同一パス保存成功。保存recordは512byte、属性13/12/12、変更529byte、ゲームimage不変。
- 別Sigma processで7200frames実行し、NAME LISTからキャラを選択して本編mapへ到達。RAMの名前と属性13/12/12が保存recordに一致。読取専用での後続write要求1回は拒否され、dirty=false・保存ファイルSHA256不変。ゲーム全体の互換性や全RAMの同一性を示すものではない。
- Wizardry：31040frames、F4全80trackが6218送信byte/6250記録byte、error0、Lost Data0。続くA0/A4計1248回もerror0で、複製完了画面と同一パス保存を確認。保存D77は348848byte、80track/1280sector。track0/1の32sectorはFORMATの4E埋め、track2〜79の1248sectorは元媒体payloadと全byte一致。独立したmaster判定#3308は未解決のまま。

独立Python検査で全header/offset/sector構造・payloadを照合した。参照媒体2件とROM5件は実行前後のSHA256が一致。PowerShellの全自動試験は52ファイル成功（共通ハーネス9515項目、ほか補助4試験の専用成功marker）、終了0・stderr空。既存集計が補助4試験の成功markerを認識しない問題も修正し、再実行した。

証拠は私有`build/write-track-3347/`の`format-results.json`、`media-verification.json`、`hash-verification.json`、`regression-summary.json`、各runの`.fs/.log/.err/.png`。ROM・媒体・RAM dump・ゲーム画面を配布物へ含めない。READ TRACK/特殊形式・FM単密度は対象外のまま。コミット・プッシュなし。
