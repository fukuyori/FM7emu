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
