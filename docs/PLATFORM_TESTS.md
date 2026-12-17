# OS別検証の進捗

2026-12-18の実行結果。環境準備を先行し、利用可能な環境から検証する承認済み方針に基づく。検証結果を得るまでタスクを追跡する。

## Linux（#2965、環境確認#2970）

ローカルWSLのUbuntuは実行中、WSLバージョン2。`command -v sigma`ではSigmaを検出できなかった。`wish`と`tclsh`はそれぞれ`/usr/bin/wish`、`/usr/bin/tclsh`。Tcl/Tkはともに8.6.17。DISPLAY、WAYLAND_DISPLAY、PULSE_SERVERはWSLg用の値が設定されていた。設定されていることと、FM7emuの映像・音声の動作確認は区別する。

リポジトリ内から次を実行した。

```powershell
wsl -d Ubuntu --exec wish build/tk-linux-check.tcl
```

診断用ラッパーでルート窓を非表示にし、`src/disk-settings.tcl`と既存の`tests/data/tk-production-view-check.tcl`を読み込んだ。出力は`view-checks 21`、Tcl/Tk 8.6.17、Linux。終了コード0。ラッパーはGit除外のbuild内にある。

これはTkのウィジェットとイベントモデルの21件の合格であり、Sigma本体との連携・実ディスク操作・保存・実キー操作・表示倍率・音声を確認したものではない。次は使用するSigma実行環境を特定する。

## macOS（#2966、環境確認#2971）

許可済み共有先に以前の別プロジェクトのSSH接続先と応答記録があった。今回そのホストへは接続していない。記録中のOS・接続可否・Sigma/Tcl-Tkの利用可否を現在の状態として扱わない。接続先の利用確認後、環境・本体起動・設定画面・試験用ディスクコピーの保存と再読込を検証する。

## 次に確認するアクセス範囲

候補のLinux/macOSホストへ読み取り目的のSSH接続を行い、OS、Sigma/Tcl-Tk、表示・音声の検証前提を確認する。共有先以外のファイル変更、インストール、既存チェックアウトの更新は先行しない。接続先は私有情報なのでtqueと共有内の記録を参照し、公開文書には記載しない。
