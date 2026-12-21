# フレーム末尾の生成・出力費用の分離

再現済みの音声供給切れを起点に、約10msだった末尾区間を音源生成と出力処理へ分ける。私有の保存済みphases診断からcontrol/timedコピーを作り、製品・元診断・ROM・音量・48kHz設定を変えずに調べる。

## 準備と同値検査（#3378/#3379）

`tools/prepare-tail-probe.py`は元`SYNTH-FRAME`が`SYNTH-TO → SYNTH-FLUSH`であることを検査する。両コピーはCPU区間とフレーム全体の生成sample数を数え、timedだけframe末尾の2呼出しをそれぞれUTIMEで挟む（追加4回/frame）。sampleごとの時刻取得は追加しない。制御版は元のSYNTH-FRAME呼出しを保持する。

```sh
python3 tools/prepare-tail-probe.py \
  --base "$HOME/Dropbox/.agent/FM7emu/audio-gap-phases" \
  --output "$HOME/Dropbox/.agent/FM7emu/tail-probe-new" \
  --roms /path/to/FM7emu/roms \
  --codec /path/to/FM7emu/prototypes/audio-task-state.fs
```

各コピーの`gate.fs`は、準備180frame後の600frameをデバイスなしで実行し、`gate.pcm`と音源codecの`gate.state`を保存する。CPU/RAMやhost状態を含めた比較に広げず、音源・PSG/BEEP・PCM backing stateを対象とする。gateのファイル書込みと時間は性能結果に使わない。

2026-12-21、Linux Sigma0.15.6で両gateが終了0。479146sample/958292byteのPCMと35784byteの合成状態が全byte一致し、SYNTH-INDEX=622889、SYNTH-COUNT=0。元診断・runtime/include・製品src/ROMは保存済みhashと一致した。最終生成器の生成物114ファイルも、gate実行版とbyte一致を確認した。

独立レビューで呼出し順序、snapshot範囲、計時位置を照合した。初稿gateで語彙検索順が上限を超えたため、phase定義が追加した4語彙を戻してからcodecを読み込む形へ修正し、上記gateで成功した。非計時/計時/計時/非計時の各120frame試走も全終了0、入力不変、後始末エラーなし。

## 直列測定

`tools/run-tail-probe.py`と`tools/linux-monitor-abba.py`を同じtoolsディレクトリーに置き、次を実行する。出力先は存在しない別ディレクトリーを指定する。

```sh
python3 tools/run-tail-probe.py \
  --repo /path/to/FM7emu \
  --probe "$HOME/Dropbox/.agent/FM7emu/tail-probe-new" \
  --output "$HOME/Dropbox/.agent/FM7emu/tail-cost-new" \
  --frames 600 --deadline 60
```

全runで同じ軽監視を使用し、追加host全列挙は行わない。source/runtime/ROM/Git差分、元診断、preparedコピー、orchestratorを前後で照合する。試走用frame数は1〜1200。実行失敗・期限切れ・入力変化・後始末エラーで後続runを止める。測定時のPCMは通常sinkへ送り、capture用ファイルを書かない。

`TAIL`行の10列は順に、完了frame番号・SYNTH-INDEX・CPU区間の生成sample数・フレーム全体の生成sample数・生成時間μs・FLUSH時間μs・CPU区間μs・SHOW時間μs・PACE時間μs・直近PCM-WRITE時間μs。末尾の生成sample数は4列目−3列目。FLUSHにはqueue照会・補正・PCM送信等が入り、PCM-WRITE単体時間と区別する。行の出力は音声/窓の終了後だけ行う。

owned_children_cpu_user/system_secondsは、測定したSigmaと回収したown子のCPU時間であり、メインタスクだけの値ではない。監視Python自身のCPU時間は含めない。`clock-cost.fs`のUTIME反復は参考値で、変数操作・展開・共通row記録を含む観測負荷全体の補正には使わない。

証拠は私有共有先`FM7emu/tail-probe-3378/`と`build/tail-probe-3378/`。ROM・PCM・状態blob・元診断コピーはGit/配布物へ含めない。

## 600frame直列実測（#3380、2026-12-21）

Sigma0.15.6で非計時/計時/計時/非計時を各600測定frame、同じ軽監視で直列実行した。全4runが終了0、各600行のTAIL、準備込み780frame、生成479146sample、SYNTH-INDEX=622889。queue-gap/underrun/lostはいずれも全0。元診断・preparedコピー・orchestrator・runtime/include・製品src/ROM・Git差分は各run前後で一致し、own子の後始末も成功した。

| run | BLOCK測定秒 | 起動込み秒 | own子CPU合計秒 |
|---|---:|---:|---:|
| 1 非計時 | 9.981992 | 12.264582 | 12.057362 |
| 2 計時 | 9.982313 | 12.264690 | 12.058075 |
| 3 計時 | 9.981238 | 12.264481 | 12.067043 |
| 4 非計時 | 9.981917 | 12.264474 | 12.564297 |

own子CPU合計にはSigmaの補助thread/processも入り、壁時計より大きくなる場合がある。この表だけで計時追加の費用を確定せず、行内訳と共通処理を#3381で照合する。費用測定を目的とした短いrunの検出0は、供給切れへの対策の成否を示すものではない。

回収9ファイルのremote/local SHA256一致とTAILのframe/生成数/計時欄を検査した。証拠は私有`FM7emu/tail-probe-3378/cost-3380/`、`build/tail-cost-3380/verified.json`と`verify.py`。

## 費用の照合と次の対応（#3381、2026-12-21）

全4runでCPU区間の生成sample数は0、末尾の生成数は479146sampleだった。計時2runの1200行を合わせた結果は次のとおり（壁時計時間）。

| 区間 | 平均μs | 中央値μs | 最大μs |
|---|---:|---:|---:|
| SYNTH-TO | 9415.8575 | 9372 | 14140 |
| SYNTH-FLUSH/sink | 5.6542 | 5 | 29 |
| CPU実行区間 | 5488.4283 | 5411 | 8851 |
| SHOW | 809.2583 | 689 | 3984 |

この固定負荷では、GEN/FLUSH合計の99.939987%をSYNTH-TOが占めた。合成器内部の関数別割合や、過去のEVENTの発生原因へこの値を直接割り当てない。controlのGEN/FLUSH欄は時計を追加せず0固定とする仕様で、時間0の観測値ではない。

非計時1本目のCPU区間平均5433.8667μsに対し、4本目は6096.3833μsだった。own子CPU合計にも12.057362〜12.564297秒の幅があり、計時2runの12.058075/12.067043秒との差を時計4回の費用へ帰属させない。UTIME反復の参考値は空loopを引いて約0.034〜0.049μs/回だが、共通記録やコード配置等の費用を引き去る補正値には使わない。

独立担当が生データから別計算し、600行の連続性、生成数、各区間の集計と解釈範囲が一致した。解析は保存済みデータのWindows上での読取りだけで行った。証拠`build/tail-cost-3380/analysis/results.json`と`analyze.py`、私有共有先`FM7emu/tail-probe-3378/analysis-3381/`。

次はレモンへ優先順位の判断を求める。いずれも実作業としてtqueへ登録した。

- **案1（推奨）、#3388**：着手から約50分。32frameの有限リングへGEN/FLUSHを記録し、18000frame×ABBAでEVENT直前と同じframeへ対応付ける。準備20分・実測20分・照合10分に子分割。再現した供給切れと処理増加を直接結び付ける調査を先にする。最大4runの範囲で判定し、追加回数が必要なら方法・時期・判断事項を改めて提示する。
- **案2、#3389**：着手から約20分。固定開始状態・デバイスなしの生成反復ベンチで、合成器内部の費用と閉区間の重複検査削減候補を比較する。PCM/状態全byte一致とCPU費用を判定条件とし、改善余地の調査を先にする。製品反映は計測結果から別に判断する。

選択後に着手する。利用状況の報告や聴取のやり直しを開始条件にはしない。

選択結果：レモンは案1を選択。長時間リングの手順と対応関係は[TAIL_RING.md](TAIL_RING.md)。前回1件が出た全process列挙監視を全4runで共通にし、GEN/FLUSH計時だけを変える条件で進める。
