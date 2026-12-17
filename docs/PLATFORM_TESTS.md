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

許可済み共有先に以前の別プロジェクトのSSH接続先と応答記録があり、レモンの承認後に読み取り目的で接続した。現在の調査結果は下記を参照する。本体起動・設定画面・試験用ディスクコピーの保存と再読込はこれから検証する。

## SSH環境確認の結果（2026-12-18）

両方へBatchMode・接続時間制限・StrictHostKeyChecking付きで接続成功。OS・実行ファイル・表示環境の読み取りと、Sigmaへの標準入力による語の定義有無の確認を行った。インストールや既存ファイルの変更はしていない。接続先はtqueと共有内の記録を参照し、公開文書には記載しない。

| 項目 | Linuxホスト | macOSホスト |
|---|---|---|
| OS/CPU | Linux 7.0.0-48-generic、x86_64 | Darwin 27.2.0、arm64 |
| Sigma | `~/bin/sigma`、0.15.2 | `/usr/local/bin/sigma`、0.15.2 |
| SSHのPATH | Sigmaの配置先を含まない | Sigmaの配置先を含まない |
| Tcl/Tk候補 | `/usr/bin/tclsh`・`wish`、Tcl 8.6.17 | 標準Tcl 8.5.9、Homebrew Tcl/Tk 9.1.0 |
| 表示・音声の前提 | X11ソケットX0/X1、WaylandとPulseのソケットあり。Xvfbも配置済み | consoleログインあり。Homebrewのwish9.1あり |
| SSHの表示用環境変数 | DISPLAY/WAYLAND_DISPLAY/PULSE_SERVERは空 | 同左 |

`--version`でSigmaの版を確認した。`--help`は両方ともファイル名として扱われ失敗したため、以後は公式文書を参照した。`REQUIRE-GRAPHICS ALSO GRAPHICS REQUIRE-EXTENSION ALSO EXTENSION`後の`[DEFINED] TCL`と`[DEFINED] TCL-EVAL`は両方とも真。先にEXTENSIONだけで調べたときの未定義は語彙の不足によるもので、Tcl連携が無いことの証拠にはしない。語の存在と実際のTclプロセス連携は別の検証事項。

ソケットやログインの存在だけではGUI・音声の利用可能性を確定できない。Linuxホストでの実表示や音声、macOSのTkプロセス起動はまだ実行していない。WSLで合格した21件を、SSH先Linuxホストで合格した結果として扱わない。

## 次の準備案

FM7emuの基準はSigma 0.15.3全部入り。両ホストの既存版を置き換える前に、許可済み共有先のFM7emu専用フォルダーへ検証用ランタイムとソースを分けて配置する案を推奨する。Linuxは全部入りZIP、macOSは公式PKGの内容を検証用に展開する方法を準備し、既存配置へのインストールは別に判断する。ランタイム・ソースの配置は読み取り目的の環境調査とは別の作業なので、実施前にレモンへ確認する。

[Sigma 0.15.3の公式配布物](https://github.com/fukuyori/ForthSigma/releases/tag/v0.15.3)にはLinux x86_64の全部入りZIPとmacOS universal PKGがある。[同版の導入案内](https://github.com/fukuyori/ForthSigma/blob/v0.15.3/README.ja.md)はmacOSでHomebrewのTcl/Tkを使い、システムの8.5を避けるよう説明している。既存の9.1.0で検証してから追加導入の要否を決める。FM7emuのREADMEの8.6表記は、9.1.0で動作確認した結果を得てから見直す。
