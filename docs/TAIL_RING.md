# 長時間対照の分離計時リング（#3388）

レモンが選んだ案1を、準備#3390・実測#3391・照合#3392へ分割して進める。32行の有限リングに「直前31完了frame＋イベント完了frame」を残し、音声供給切れ前のGEN/FLUSH/CPU/SHOWを同じframeへ対応付ける。

## 準備と実行

保存済み診断から私有control/timedコピーを作る。元の製品・診断・ROM、48kHz・音量・OS・CPU配置の設定は変更しない。

```sh
python3 tools/prepare-tail-ring.py \
  --base "$HOME/Dropbox/.agent/FM7emu/audio-gap-phases" \
  --output "$HOME/Dropbox/.agent/FM7emu/tail-ring-new" \
  --roms /path/to/FM7emu/roms \
  --codec /path/to/FM7emu/prototypes/audio-task-state.fs
python3 tools/run-tail-probe.py \
  --repo /path/to/FM7emu \
  --probe "$HOME/Dropbox/.agent/FM7emu/tail-ring-new" \
  --output "$HOME/Dropbox/.agent/FM7emu/tail-ring-run-new" \
  --frames 18000 --deadline 360 --host-scan
```

非計時→計時→計時→非計時を直列実行する。前回0.15.6の1件が出た全process列挙監視を、今回は全4runへ共通に入れる。比較差はGEN/FLUSHの計時有無で、サンプルごとの時刻取得は追加しない。これは以前の軽監視だけの600frame測定とは別の条件として読む。

## リングの位置と上限

元GHログはPCM送信前、TPリングはMACHINE-FRAME・SHOW・PACEが戻った後に記録する。このため完了frameはGHのframe番号+1。両番号と、GHが既に取得している供給時刻を保存する。イベントframeのFLUSHにはAUDIO-FILL等の回復処理が入るので、直前31完了frameの費用と分けて評価する。

GH-SAVEはイベント件数とpending件数を増やし、フレーム完了後にpending各件を通番付きで保存する。最大128イベント、超過数はdroppedへ記録する。32行リングとイベント領域の前後に16byteのcanaryを置く。計測開始時に位置・pending・集計・GH統計を初期化し、終了時にcanaryを検査する。

全フレームのGEN/FLUSH/CPU/SHOW/PACE/WRITEのsum/min/max、CPU区間/全frameの生成sample数、queue読取合計・最大・複数回だったframe数も集計する。音声デバイスと窓を閉じた後に履歴を出力する。イベント時のリングコピー自体も両条件共通の追加負荷であり、次frameへの影響を過去イベントの履歴とともに読む。

`RING-ROW`の14列は、完了frame、GH frame、SYNTH-INDEX、CPU生成sample数、全frame生成sample数、GEN μs、FLUSH μs、CPU μs、SHOW μs、PACE μs、直近PCM-WRITE μs、送信前queue、同frameのqueue読取回数、最後のGH供給時刻μs。初回primeはqueue=-1・読取回数0・供給時刻0で表す。複数回読んだframeのqueue/時刻は最後の値なので、解析器は今回の固定負荷に対しmax-reads=1・multi-frames=0を必須条件とする。

## 準備の検証

Linux Sigma0.15.6の600frameゲートで、control/timed/前回ゲートのPCM479146sample（958292byte）と音源状態35784byteが全byte一致した。人工pendingを1/33/600回目へ入れて初回・折返し・長い位置の時系列を検査。130件で保存128/超過2、同一frameの2件で通番1/2・同じ完了frame、両領域のcanary保持を確認した。人工pendingはgate.fsだけにあり、実測phases.fsには入らない。

別のfaultコピーへ61回目の実行前に250ms停止を入れ、queue-gap/underrun各1・lost0を発生させた。TP完了frame241とGH frame240、queue0、同じ供給時刻が対応し、保存1/超過0。人工遅延はfaultコピーだけの検査刺激で、本測定には入らない。軽監視の短いABBA各120frameも全終了0・入力保持・後始末成功。

本測定と同じ全列挙共通の短いABBA各120frameも、全終了0・入力保持・後始末成功。各120行相当の集計、生成95829sample、queue読取119回・最大1回/frameを照合した。

`tools/analyze-tail-ring.py`はGH HISTORYの行数・連続frame・隣接時刻差、TP/GHの同frameと供給時刻、範囲・件数・生成数、metaの固定条件を照合する。供給切れの正例、1frameずれ、HISTORY途中行削除、drop改変、run外frameを試し、正例だけを受け入れることを確認した。

## 回収と照合

測定終了後にremoteの各ファイルSHA256を回収し、ローカルコピーと照合する。解析は保存済みデータに対して行う。

```sh
python3 tools/analyze-tail-ring.py --data /private/run-data \
  --output /private/analysis-new --hash-manifest /private/remote-sha256.txt
```

最大4runの記録を評価し、追加が必要な場合は対応方法・時期・判断事項をレモンへ示し、実作業をtqueへ登録する。PCM・状態blob・元診断・生ログは私有共有先に保持し、Git/配布物へ含めない。準備の証拠は`FM7emu/tail-ring-3390/`と`build/tail-ring-3390/`。

## 長時間測定（#3391、2026-12-21）

Linux既存Sigma 0.15.6で、全列挙監視を共通とした各18000frameのABBAを実行した。

| run | 条件 | 測定区間μs | gap / underrun / lost | event保存 / 超過 |
|---|---|---:|---|---|
| 1 | 非計時 | 299465343 | 0 / 0 / 0 | 0 / 0 |
| 2 | 計時 | 299465519 | 0 / 0 / 0 | 0 / 0 |
| 3 | 計時 | 299465739 | 0 / 0 / 0 | 0 / 0 |
| 4 | 非計時 | 299465400 | 0 / 0 / 0 | 0 / 0 |

全終了0、deadlineなし、入力固定、own子残留なし、main読取エラー0。各runの生成14374368sample、CPU区間生成0、queue読取17999・最大1回/frame・複数回frame0。全6区間の18000件集計と末尾32行が解析器の照合に通った。回収9ファイルはremote/local SHA256一致。固定比較には元診断/prepared/generator/runtime/include/src/ROM/Git/orchestratorを含む。

生データは私有共有先`FM7emu/tail-ring-3390/experiment-3391-20261221T1922/`、Windows回収・hash一覧・照合結果は`build/tail-ring-3391/`。4runで途切れは発生しておらず、発生直前のGEN/FLUSH対応についての判断材料は増えていない。費用内訳と次の対応は#3392で評価する。

## 費用の照合と次の判断（#3392）

全18000frame集計から求めた各区間の平均。controlのGEN/FLUSH欄は時計を追加しないため0固定であり、費用0の観測値ではない。

| run | GEN ms | FLUSH ms | CPU ms | SHOW ms | PACE ms | own子CPU秒 |
|---|---:|---:|---:|---:|---:|---:|
| 1 非計時 | — | — | 5.486170 | 0.797404 | 0.970129 | 301.466761 |
| 2 計時 | 9.440137 | 0.005330 | 5.538782 | 0.801305 | 0.848241 | 303.937270 |
| 3 計時 | 9.365751 | 0.005257 | 5.466557 | 0.800840 | 0.995291 | 301.176546 |
| 4 非計時 | — | — | 5.494286 | 0.800312 | 0.946028 | 302.485178 |

計時36000frameのGEN平均9.402943944ms、FLUSH平均0.005293389ms、両区間合計のGEN比99.943736656%。GENの最大はrun2で16.341ms、run3で17.341ms。単一frameの生成時間が増えても、今回の実行ではgapへ至っていない。最大値だけを途切れの原因・安全な上限へ読み替えない。

own子CPUは計時2本で非計時2本より合計1.161877秒多いが、同じ条件内でも差があり、4runだけで追加時計の純費用に割り当てない。この値はrun中の補助子を含むRUSAGE_CHILDRENで、main threadのCPU費用とは異なる。各区間はwall時計の経過時間であり、純CPU時間ではない。

今回の72000frameはgap0なので、以前のgap直前のGEN/FLUSH内訳はこのデータから求められない。計時の有無による発生率や恒久的な改善も結論にしない。製品ソース・音量・48kHz・OS設定は変更せず、親#3291/#3070の原因調査を継続する。

次の実作業を登録した。いずれもレモンが選んだ後に開始する。

- **A：#3389 固定開始状態の生成反復ベンチ（約20分、推奨）**。支配的なGENを対象に、閉区間重複検査の削減候補を私有コピーで比較する。PCM/音源状態の全byte一致とCPU費用を検査し、製品反映は結果から別途判断する。途切れの発生を待たずに削減余地を評価できる。
- **B：#3430 同一条件の長時間リング対照を追加4run（約30分）**。設定を変えず同じABBAを一度だけ追加し、発生した場合に直前31完了frameを照合する。再現を保証せず、追加4runで打ち切る。再現記録を優先する場合の案。

選択済み#3388の範囲は最大4runの準備・採取・評価までであり、A/Bは自動開始しない。私有解析証拠は`build/tail-ring-3392/`。完了記録には独立計算の照合とcommit/remoteを追記する。

#3427は生log/metaから別計算し、4runのBLOCK/RING・全6区間sum/min/max・GEN/FLUSH合算が主解析と一致した。監視は各302sample・skip0。WRITEはFLUSHに内包されるため加算しない。照合結果は`build/tail-ring-3392/review.json`と`crosscheck.json`。

#3389の固定状態ベンチを完了。3SSG CLOCK先頭検査だけをfast閉区間専用の私有経路で省いた候補は、通常9.1191265ms→候補8.9249795ms（2.129009%減）。4runのPCM/音源状態全byte一致、774条件とMARK3例外、実測seedの798fast呼出しを検査した。次の判断は[FIXED_SYNTH_BENCH.md](FIXED_SYNTH_BENCH.md)：推奨A #3434製品反映＋回帰/実デバイス対照40分、B #3435追加候補の私有比較20分。製品反映はこのベンチの完了には含めない。

## 追加4回の準備（#3430・#3982、2026-12-27）

レモンが #3430 を選択。今回の目的は #3391 の条件で供給切れ前の記録を得ること。現在の製品版やSigma 0.15.10の性能評価は含めない。

Linuxに導入済みのSigmaを変更せず、ForthSigma v0.15.6 の公式配布物 sigma_0.15.6_amd64.deb（SHA256 d40b9653cd3ebbc1a0ae7827da368b69aa1bd61055e75e6abbffd46423ea92cc）を私有共有先に展開した。配置先の違いを除き、実行ファイルとinclude計91ファイルのハッシュは #3391 と一致した。診断用コピー、生成元、実行・監視スクリプト、Linux側のソースとROM、Gitの先端・作業状態・差分のハッシュも前回の記録と照合した。画面認証ファイルのパスは現在のセッションのものを使う。

非計時・計時それぞれの検査用コピーで600フレームを実行し、展開先のincludeを読み込むことを確認した。生成PCM 479,146標本と音源状態35,784バイトがいずれも前回と全バイト一致した。ファイル参照の追跡は事前検査だけで使用する。#3983 は前回の検証済みコピーを使い、全プロセスの列挙を共通条件として非計時・計時・計時・非計時の順に各18,000フレーム実行する。#3984 で記録を回収し、途切れがあれば直前31フレームを調べる。

## 追加4回の採取結果（#3983、2026-12-27）

各回180フレームの準備後、18,000フレームを測定した。非計時では音声生成と出力の個別の計時を省く。キュー残量は次のPCMを送る直前に読み取る。

|順番|条件|測定区間（秒）|キュー残量ゼロ|アンダーラン|送信落ち標本|保存件数|
|---|---|---:|---:|---:|---:|---:|
|1|非計時|302.501939|29|29|0|29|
|2|計時|303.211849|36|36|0|36|
|3|計時|301.690558|21|20|0|21|
|4|非計時|307.226513|74|74|0|74|

4回とも終了コード0。制限時間超過、入力変化、監視対象の読み取りエラー、子プロセス残留、記録の容量超過はなかった。既定HDMI出力・音量・ミュートは開始前と一致し、終了後に再生ストリームは残っていない。各回の生成は14,374,368標本、キュー読取は17,999回。3回目は二つの計数が異なったため、キュー残量ゼロ160件と出力側のアンダーラン159回を分けて扱う。

Linuxの私有共有先は FM7emu/tail-ring-3430/experiment-3983、Windowsの回収先は build/verify-3982/experiment-3983。全9ファイルのSHA256が一致した。測定は予定の4回で終了した。
