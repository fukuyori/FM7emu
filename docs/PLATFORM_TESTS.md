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

FM7emuの基準はSigma 0.15.3全部入り。作業規則13で共有先の読み書きは許可済みのため、その範囲で検証専用ランタイムを配置した。Linuxは全部入りZIPとSHA256を照合して展開、macOSは公式PKGをインストールせず展開した。両方の実行ファイルで0.15.3を確認。既存のインストールは変更していない。実際の試験は、その後レモンが指定した各OSのFM7emuチェックアウトで実施した。

[Sigma 0.15.3の公式配布物](https://github.com/fukuyori/ForthSigma/releases/tag/v0.15.3)にはLinux x86_64の全部入りZIPとmacOS universal PKGがある。[同版の導入案内](https://github.com/fukuyori/ForthSigma/blob/v0.15.3/README.ja.md)はmacOSでHomebrewのTcl/Tkを使い、システムの8.5を避けるよう説明している。既存の9.1.0で検証してから追加導入の要否を決める。FM7emuのREADMEの8.6表記は、9.1.0で動作確認した結果を得てから見直す。

## 指定チェックアウトでの検証結果

両方のチェックアウトは開始時HEAD `62d6bdc`、Git差分なし。既存のROM・ディスクはなかったため、Git除外を確認し、私有共有先から検証用コピーを配置した。原本を上書きしていない。試験後もGit差分なし、使用したROM・ディスクの前後SHA256一致。

| 検証 | Linux | macOS |
|---|---|---|
| 検証用Sigma | 0.15.3 | 0.15.3、共通includeを別途指定する回避策あり |
| Tcl/Tk | 8.6.17 | Homebrew 9.1.0 |
| 自動試験 | tests内21ファイル・2477件合格、スキップなし | 音源20、設定画面連携34、マシン16、BASIC演奏8、ディスクBASIC5、保存16の計99件合格 |
| Tk単独の非表示画面試験 | WSLで21件。ホストでは上記連携試験に含まれる | 21件合格 |
| ネイティブ窓 | 5フレーム・ミュートで起動終了、終了0・stderr空 | 同左 |
| BASICヘッドレス | 700フレーム、LIST・RUN80235・LINE後のReady、PNG生成 | 同左 |

Linuxの自動試験はXvfbを使用。ネイティブ窓の試験はログインセッションのDISPLAY/XAUTHORITY等を取得して実行し、Xvfbでの合格と区別した。両OSのPNGは各384293バイト。PNGの生成と、実画面の見た目・物理キー・ダイアログの手操作・聴取の確認は別の検証であり、後者は各OSの検証タスクで続ける。

ライブラリの検索設定は環境変数FPATHではなく、Forthの `FPATH PATH+ ディレクトリ` を使う。実行は `<sigma> -e 'FPATH PATH+ <同版include>' tests/sound.fs` のように行った。標準入力方式では読み込みエラーでも終了0になる場合があったため、最終試験はファイル引数と合格件数の出力で判定した。初期診断の検索設定失敗を最終合格には数えていない。

証拠は私有共有先FM7emu/fm7-20261218T044109配下のlinux/validation.json、linux/player-results.json、macos/final-test-results.json、macos/player-results.jsonと各ログ。ROM・ディスク・生成画像はGitに含めない。

## macOS PKGのライブラリ未同梱

公式PKGのPayloadとBOMには実行ファイルと文書しかなく、`include/ym2149.fs` は存在しなかった。[v0.15.3のPKG作成スクリプト](https://github.com/fukuyori/ForthSigma/blob/v0.15.3/scripts/sign-and-notarize-macos.sh#L265-L280)も実行ファイルと文書だけをコピーしており、includeの配置処理がない。同版のLinux公式ZIPの共通includeを検索パスに加えることで上記試験を実行できた。macOS PKG単体の問題が解消したとは扱わない。

レモンの依頼により、原因・再現結果・回避策・配布物での受入試験案を[Sigma Issue #8](https://github.com/fukuyori/ForthSigma/issues/8)へ登録した。Sigma本体や配布処理の修正は今回行っていない。

その後、レモンから「次のバージョンではインストールされます」と説明があった。次版のPKG単体でincludeの配置と読み込みを再検証するタスク#2975を登録した。次版の公開・インストール完了を確認した結果ではない。

## 指定されたmacOSソースからライブラリをコピー（#2976）

レモンの指示で、macOSのForthSigma作業ツリー（HEAD `77fd3a73136f2636afa42274c7ceba9cdcc8c4a2`、Git差分なし）から、検証用共有先の `macos/source-library/` へinclude全体・LICENSE・THIRD_PARTY_NOTICES.mdの計25ファイルをコピーした。全ファイルのコピー元とのSHA256一致を確認し、出所とハッシュは `source-library/provenance.json` に保存した。コピー元とグローバルインストールは変更していない。

以降のmacOS追加試験では、このコピー先だけをFPATHへ追加し、Linux ZIPのincludeは指定していない。音源20・設定画面連携34・BASIC演奏8・保存16の計78件合格、ミュート窓5フレームも終了0。ROM・ディスクの前後SHA256一致、指定FM7emuとコピー元のGit状態・HEADは不変。`ym2149.fs` と `ym2149-levels.fs` は先のLinux ZIP由来と同一だった。

証拠は共有内 `macos/source-library-results.json` と各 `source-library-*.log`。これもライブラリを別途配置した回避策での結果であり、次版PKG単体の受入結果とは区別する。

## ZIP対応の統合検証（#2978）

WindowsでZIP読込・保存の変更を用意し、パッチと私有の試験入力を共有先へ渡した。Linux/macOSではレモン指定のチェックアウトがHEAD62d6bdcで変更なしであること、共有manifestとパッチのSHA256が一致することを確認してから、関連変更だけを適用した。ソース側の追加修正はせず、同じパッチで検証した。

| 確認 | Windows | Linux | macOS |
|---|---|---|---|
| 全体試験 | 23ファイル・2528件合格 | 同左、スキップなし | 同左、スキップなし |
| ZIP固有 | コア35件＋画面連携16件 | 同左 | 同左 |
| 実BASIC保存 | ZIP→別D77→SAVE/NEW/LOAD/RUN80235 | 同左 | 同左 |
| 別プロセス再読込 | 読み取り専用LOAD/RUN80235 | 同左 | 同左 |
| ZIP直接指定の窓 | ミュート5フレーム、終了0 | ネイティブ表示で同左 | 同左 |
| 原本保持 | ZIP・D77のSHA256不変 | ZIP・ROM・ディスク不変 | 同左、再読込時の保存D77も不変 |

macOSは引き続き、指定されたForthSigma作業ツリーからコピーしたincludeとTcl/Tk9.1.0を使用。Linuxは専用0.15.3とTcl/Tk8.6.17を使用。Linuxの全体試験はXvfb、ネイティブ窓は実セッションの表示環境を使い分けた。3環境とも音量設定・既存ランタイムは変更していない。

Windowsでは実際のGame Pack 1のZIPも読み取り専用で1200フレーム実行し、以前に別途展開したD77と最終PNGのSHA256が一致した。ZIP読込の同一性の確認であり、ゲームの起動・操作が合格したという結果ではない。

証拠は私有共有先 `FM7emu/zip-2978-20261218T0549` のmanifest・zip.patchとlinux/macosの試験結果JSON・ログ。実マウスでの一覧選択・保存先選択と使い勝手は#2983で確認し、必要な調整を行う。

その後レモンが「確認OK」と報告し、ZIP画面操作#2983を確認済みとした。

## 設定画面の起動キー統一（#2984）

レモンの依頼でCtrl＋F2のホスト操作検出とTkバインドを削除し、Ctrl＋F1で両ドライブの設定画面を開く方式に統一した。押下状態も単一キーとして管理する。ヘルプと現行の操作説明を更新した。

Windows・Linux・macOSそれぞれで、既存キー入力95件・設定画面連携34件・ZIP画面連携16件の計145件が合格。Ctrl＋F1の長押し防止・画面終了後の保持キー同期、Ctrl＋F2で設定画面要求が出ないこととPF2入力を確認した。TkでControl-F1の割り当てがありControl-F2が空であること、実行した--helpからCtrl＋F2が除かれたことも確認した。ZIP全体試験2528件を再実行した結果とは区別する。

Linux/macOSは変更なしのHEAD888c02cへ同一パッチを適用し、指定ランタイムとincludeで検証した。証拠は共有先 `FM7emu/ctrl-f1-2984` のパッチ・manifestと各OSのresults.json・ログ。

## 任意の漢字ROM対応（#2987）

同じ実装パッチでWindows・Linux・macOSを検証した。Linux/macOSは指定チェックアウトのHEADbda2b5f・変更なしを確認し、共有manifestとパッチSHA256を照合してから適用した。

| 確認 | 3OSの結果 |
|---|---|
| 全体試験 | 各24ファイル・2555件合格、スキップなし。漢字ROM試験27件を追加 |
| 原本の漢字ROM | present=true、CRC62402AC9、リセット後ラッチ0 |
| 漢字ROMなし | present=false、既存ROM状態を残さず起動 |
| 7032の漢字ROM | present=true、CRC3EBFCFA4、ラッチ0 |
| BASIC | 漢字ROMなし・7032の両方で700フレーム、RUN80235 |
| Game Pack 1 | 1200フレームのメニューPNGが仮接続診断の期待画像とSHA256一致 |
| ネイティブ窓 | Linux/macOSで5フレーム・ミュート起動終了、終了0 |

Linux/macOSのcanonical roms/fm7にはkanji.romがなかったため、既存ファイルへ上書きせず原本の私有コピーを新規配置した。配置前からあったROM・ディスクは前後SHA256一致。Windowsの原本も変更していない。確認用ZIPは各repoのbuild/gamepack1-check.zipへ配置した。既存のSigma・音量設定は変更していない。

独立レビューでも読込順序・不正ROM時の古い状態の消去・I/O境界に不整合は見つからなかった。権限エラー・CLOSE失敗の経路はコード上の確認であり、実際に権限やデバイス故障を発生させた試験ではない。実ゲームの操作・音声は今回のメニュー描画の確認と区別する。

証拠は私有共有先 `FM7emu/kanji-2987` のmanifest・kanji.patch・各OSの結果JSONとログ。原本/漢字ROMなし/7032の試験ROMセットと期待画像もこの私有共有先だけに置き、Gitには含めない。
