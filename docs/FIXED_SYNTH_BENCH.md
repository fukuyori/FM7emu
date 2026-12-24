# 固定状態の音源生成ベンチ（#3389）

レモンの案A選択に基づき、製品を変更せず私有コピーで3つのSSG CLOCK先頭検査を省く候補を比較した。公開API・最初の通常sampleは元のまま。既存の`SYNTH-BATCH-READY? → FM-CARD-BATCH-CHECK`を通ったfast閉区間だけ、検査済みcontextを使う内部CLOCKへ接続する。

## 変更範囲と成立条件

`tools/prepare-fixed-synth-bench.py`は保存済み診断から別フォルダーへコピーし、SSG-TONE/NOISE/ENVELOPE-CLOCKの先頭CHECKだけを省いた内部語を作る。private CARD inner → private render → candidate SYNTH-TOの順に定義する。演算・更新順、volume=0でも進むcounter、envelope wrap、phase、timer、FM feedback検査は変更しない。BSD由来の元ファイルのnoticeは保持する。

入口がtone/noise/envelopeのcontextを検査し、閉区間のCLOCKはCOUNT/STATEだけを更新する。MARK/REGSは変えず、3CLOCK内部にcallbackもない。未処理PSG eventなし、inactive timer、PCM buffer内に残りsampleが収まるという既存入口条件を維持する。公開APIや任意のcallbackを含む区間へ検査省略を広げない。

## 手順

```sh
python3 tools/prepare-fixed-synth-bench.py \
  --base /private/saved-phases --output /private/fixed-synth-new \
  --roms /path/to/FM7emu/roms --codec prototypes/audio-task-state.fs
python3 tools/run-fixed-synth-bench.py \
  --repo /path/to/FM7emu --base /private/saved-phases \
  --probe /private/fixed-synth-new --output /private/fixed-results-new --reps 1000
```

Linux Sigma 0.15.6、デバイスなし。保存診断の180frame warmup/F48-PATCH後、次の262 CPU sliceを進めた時点を音源状態codecへ保存する。seedのSYNTH-INDEXは143743、target CPU cycleは6022594、生成は799sample。毎回35784byteの同じseedを復元し、復元後のSYNTH-TO呼び出しだけをUTIMEで挟む。state復元・比較・出力は呼び出し時間の外。両経路を先に同じ回数検査し、対象経路を10回warmupする。

通常/候補/候補/通常各1000回を直列実行。環境照会はループ前に一度だけ行い共通環境を使う。各runのCPU値はRUSAGE_CHILDREN差分で、起動/warmup/state復元/比較/ログ出力/補助子を含む。生成呼び出しの純CPU時間ではない。main-taskの軽い1秒監視は全run共通、host全列挙は入れない。

実行前後のruntime/include・src/ROM・元診断・生成source・codec/generator・runner・Git HEAD/status/diffを固定比較する。締切/終了/子回収/読取失敗も検査する。私有のstate/PCM/ログをGitへ入れない。

## 同値性と到達の検査

計時コピーと別の`--reachability`コピーにだけ到達カウンターを入れる。`--fixtures tests/audio-task-prototype.fs --reachability`でmatrixも生成する。fixtureは自作の音源設定だけを抽出し、workerを起動しない。runnerはこの計数コピーを計時入力として拒否する。

- 2sample・1frame（799sample）・3195sample（今回seedでの実生成数）のbaseline/candidate終了状態全35784byte一致。
- algorithm 8 × shape 16 × prescale 3 × period 0/1の768条件、silent-volumeと5種類のfallbackを加えた774条件で終了状態全byte一致。通常条件ではprivate rendererへ到達し、FM無効/buffer4095/YM-SLOW/予約済みPSG event/active timerでは到達0。
- tone/noise/envelopeのMARKをそれぞれ壊す3条件で、両経路とも公開first sampleから同じ-9070例外。
- 実測と同じseedの別proofで、799sampleのうちfirst sample以外の798回がprivate rendererへ到達。
- 全4runのseed/state各35784byteとPCM799sample/1598byteが全byte一致。

予約event検査の初版は即時`YM-WRITE`を用いたため到達条件で失敗した。ログとSigma include実装を照合し、予約API`YM-EVENT!`へ修正して774条件を通した。source includeを一段増やした初版のnesting errorも、matrixへのlibrary直接展開で解消した。いずれもproofの準備上の問題で、下の計時sourceへ人工eventや到達カウンターを入れていない。

## 結果（2026-12-21）

| run | 経路 | 呼出し平均μs | 中央値μs | 全process CPU秒 |
|---|---|---:|---:|---:|
| 1 | 通常 | 9169.894 | 9072.5 | 11.500492 |
| 2 | 候補 | 8955.211 | 8852.5 | 11.249629 |
| 3 | 候補 | 8894.748 | 8817.0 | 11.167149 |
| 4 | 通常 | 9068.359 | 8986.0 | 11.333186 |

通常2本平均9119.1265μs、候補8924.9795μsで**2.129009%減（194.147μs）**。全process CPU平均11.416839秒/11.208389秒で**1.825812%減**。環境照会を各run内で行った先行試走でも約2%の呼出し短縮が出たが、CPU照会の混入を避けた上表を最終結果とする。

全終了0・deadlineなし・固定入力保持・子残留なし・main読取error0。回収21ファイルのremote/local SHA256一致。各1000行の連続番号/TOTAL和、4runのblob一致を解析器で検査した。TIME欠落・state破損・計数copy偽入力は拒否された。独立担当#3433も生log/meta/blobから同じ平均/比率を計算した。

開始/終了stateとPCMのhash、各runの最小/最大、入力固定の詳細は私有`build/tail-bench-3389/`の`analysis-final/results.json`、`review-results.json`、`parser-negative.json`、`proof/`、`seed-proof/`に保持。共有先は`FM7emu/fixed-synth-results-3389-final/`等。実際に計時した生成sourceは`fixed-synth-results-3389-final-source.tar.gz`へ保存した（ROMなし）。

結果はこの固定seed・各経路2run・デバイスなしの比較に限定する。3CHECK群を省いた候補の差であり、各CHECKの単独費用や通常プレイ全体の速度向上、音声供給切れの解消を示さない。codecはCPU/RAM、host device、callback XTなどを比較しないため、製品反映時には公開例外/fallbackと全回帰、実デバイス対照を改めて実行する。

## 次の判断

- **A：#3434 製品反映と回帰・実デバイス対照（約40分、推奨）**。小幅ながら一致を保った短縮が2本ずつで得られたため、3CLOCKだけの候補を接続する。実装#3436→回帰#3437→実デバイス対照#3438へ分割済み。途切れへの影響は対照結果から評価する。
- **B：#3435 別候補の私有比較（約20分）**。SSG sample取得とphaseの重複CHECKを別々に比較し、追加の削減余地を先に探る。clamp副作用・範囲検査・wrap・飽和fallback・公開APIは維持する。

どちらもレモンの選択後に開始する。選択済み#3389は私有ベンチと比較までを完了し、製品ソースは変更していない。

2026-12-24追記：レモンが#3435を選択し、Linux Sigma 0.15.7で[SSG読み取りとphaseの個別私有比較](FIXED_SYNTH_READ_PHASE_BENCH.md)を完了した。上表は0.15.6の3CLOCK候補の結果のまま保持し、新しい結果と混ぜない。その後の継続指示により、今回の2候補の[製品接続と検証](RENDER_GUARD_INTEGRATION.md)を#3434で進めた。
