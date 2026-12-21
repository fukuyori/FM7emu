# Linuxの監視負荷比較

`tools/linux-monitor-abba.py`は、同じ音声診断に対する軽監視Aと全プロセス列挙を加えるBを直列で比較する。使用版は利用者が0.15.5に固定したものではない。2026-12-21の準備・試走では、当日インストール済みのSigma 0.15.6を用いた。旧0.15.5の測定結果との直接の性能比較には使わない。

## 実行

Linuxの既存デスクトップ・音声セッションで実行する。`--diagnostic`は保存済み`phases.fs`と診断用`src/`がある専用ディレクトリー。ROMや製品ソースを新しく展開・更新する処理はない。`--output`は存在しない保存先を指定する。私有データはLinuxの`~/Dropbox/.agent`、Windowsへ回収する場合は`C:\Users\n_fuk\Dropbox\.agent`を使う。

```sh
python3 tools/linux-monitor-abba.py \
  --repo /path/to/FM7emu \
  --diagnostic "$HOME/Dropbox/.agent/FM7emu/audio-gap-phases" \
  --output "$HOME/Dropbox/.agent/FM7emu/monitor-comparison-new" \
  --runtime /usr/bin/sigma --include /usr/lib/sigma/include \
  --conditions ABBA --frames 18000 --deadline 360
```

事前検査だけなら`--preflight`、短い試走なら`--conditions AB --frames 120 --deadline 30`を指定する。引数は`--help`で確認できる。CPU負荷の比較測定は他の診断と並走させない。既存の製品・OS・affinity・音量・他アプリの設定を変えない。

## 共通処理と差分

A/Bとも、絶対時刻を基準に1秒ごとにメインタスクの`/proc/PID/task/PID/stat`と`schedstat`、CPU番号・その時点の周波数を採る。プロセス合計のutime/stimeと区別する。対象プロセスの子孫をたどる処理も共通。Bだけが`/proc/stat`と全processのstatを追加で読む。コマンドライン・アプリ内容は読まない。

主snapshot・host列挙・子追跡それぞれの開始/終了monotonic時刻、読み取り失敗、取り逃した1秒周期を記録する。監視の実測間隔を解析の分母に使う。周波数は瞬時値であり、その1秒の実効周波数や途中のCPU移動を表さない。kernel schedstatsが無効な場合、小さい待ち時間値だけで待ちなしと判断しない。

manifestは最初の子の起動前、各runのsample JSONはその子とown子孫の終了・回収後に出力する。ログの書込み条件は同じ。起動込みの外側時間と、診断BLOCKの測定時間は分けて読む。各run前後・全run間でruntime/include、製品src/ROM、診断一式、ランナー、Git HEAD/status/diffのハッシュを照合する。変化・実行失敗・期限切れ・後始末失敗があれば後続runを実行しない。

ランナー自身をsubreaperにして各runを新しいprocess groupで開始する。通常終了・期限切れ・例外時にown groupを回収し、別sessionへ移ったown子孫もPID/start_ticksを照合して回収する。開始時にランナーの既存子があれば測定を中止し、既存子へ触れない。これは専用CLIの所有範囲を明確にするための制約であり、ホスト全体のプロセスを終了する処理ではない。

## 準備の検証（#3315）

LinuxでPython試験10件に成功。main-taskとprocess合計の区別、A/Bのhost呼出し差分、読み取り競合、1秒周期、非ゼロ終了コード、期限切れ/例外、別sessionへ移る子の回収、既存子がいる場合の中止を確認した。

Sigma 0.15.6のA/B各120測定frame試走は終了0、入力ハッシュ/Git差分不変、own group残留なし、main読み取り失敗0。各条件5sampleで、host sampleはA=0、B=5。短い試走を供給切れの解消や監視の影響の結論には使わない。#3316の18000frame×ABBA計測と、#3317のEVENT/BLOCK照合は別タスク。

証拠は私有`FM7emu/light-monitor-3315/`。テストはLinuxで次のように実行する。

```sh
python3 tests/test_linux_monitor_abba.py -v
```
