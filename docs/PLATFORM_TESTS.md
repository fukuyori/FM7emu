# OS別検証の進捗

## renderer検査削減後の回帰（2026-12-24、#3434）

SSG読み取り・phaseの閉区間経路を接続し、導入済みSigma 0.15.7でWindows/Linux/macOSそれぞれ全57試験が成功した。Linuxの画面環境がない初回7件はログを保持し、現行Xwayland接続で再実行して成功。元ソースと試験データ134ファイルの3OS一致、各run前後の入力hash保持も照合した。[製品接続と実デバイス対照](RENDER_GUARD_INTEGRATION.md)を参照。供給切れと録音不一致は残るため#3548/Issue #1は継続する。以下は各時点の検証記録。

## 現行の製品接続（2026-12-22、#3550）

Sigma 0.15.7の各OS導入済み実行体で、IRQ修正後の製品sourceを検査した。2026-12-23に保存済み結果を照合し、本節を反映した。今回、新しいOS接続や試験は行っていない。

| 確認 | Windows / Linux / macOS |
|---|---|
| 既定Forthの全回帰 | 各54試験ファイル成功、skipなし |
| 追加の音源接続検査 | 各engine53、native CPU22、API欠落模擬9、出力mock34項目成功 |
| 製品起動とSAVESYS | source・保存実行体のForth/native各180frame Ready、実help・不正CLI拒否が成功 |
| 保存native CPU IRQ | ISR1回、IRQ解除、PC=$1000へ復帰 |

Windowsの製品入口を通す音声収録は、source/savedのForth/native計4回すべて左右全標本一致、末尾欠落・測定gap/underrun/lost=0。実行体hash、3OSの証拠場所、IRQ修正の経緯は[製品検査結果](NATIVE_AUDIO_PRODUCT_RESULTS.md)を参照。これはnativeの既知8互換差の解消や、実キー・ダイアログの手操作・聴感・A/V同期をすべて保証する結果ではない。Linux Forth供給切れのIssue #1/#3548は、旧実行体の長時間検査・収録で発生した別課題として保持する。

利用者によるテンキージョイスティック#3077、PCゲームパッド#3090の操作確認と、Forth/nativeのカード有効・無効の聴取#3039は完了記録がある。聴取は起動時構成の比較で、動作中にカードを切り替える機能の確認ではない。[再確認用の手順](MANUAL_TEST.md)、[聴取結果](CARD_LISTENING_WINDOWS.md)を参照。

WindowsのIME・日本語パス#2962、100/150/200%表示倍率#2963、US配列の実キー#2964も2026-12-19の結果で完了している。[Windows検証結果](WINDOWS_VALIDATION.md)を参照。Linuxの実キー・表示・聴取#3284は2026-12-23にレモンと実施し、BASIC計算・GRAPH/カナ・BREAK/reset・focus復帰・F12終了と聴取を確認した。[実操作と記録照合](LINUX_MANUAL_VALIDATION.md)を参照。Linuxの設定画面#3285と保存・再読込#3286も、同日に試験用コピーでレモンの実操作と記録を照合して完了した。リセット/再挿入での許可解除、別processのreadonly読込80235、原本保持と資源回収も確認し、親#2965を完了した。長時間音声供給切れ#3548は別課題として継続する。

macOSの実キー・表示・聴取#3287と設定画面#3288、保存・再読込#3289はレモンと実施して完了した。初期のキー割当からMac profileの確定までの経過、最終ログ/hash/終了照合は[macOS実操作記録](MACOS_MANUAL_VALIDATION.md)、保存操作と別process読込は[保存検証](MACOS_SAVE_VALIDATION_2026-12-24.md)を参照。自動回帰の成功と実操作の結果は区別する。

以下は各日付時点の履歴。古いSigma版、試験数、準備段階の記述を現行環境の状態へ読み替えない。macOS 0.15.3のinclude回避策は、後述の0.15.5 PKG再検証で不要になっている。

## PCゲームパッド対応（2026-12-18、#3085～#3087）

#3076でレモンが案1を選び、Ctrl＋F1→「ゲームパッド設定…」から機器を選んでボタン1/2を押して登録する方式を実装した。2端子、保存・復元、切断時の解除、登録取消しに対応する。3OS各43ファイル3525項目合格、スキップなし。実API・ウィンドウ確認9項目と既存テンキーの実ウィンドウ9項目も各OSで合格。実APIの機器数はWindows1、Linux0、macOS0、APIエラーは各0。物理押下の結果ではなく、実操作は#3090へ登録した。詳細[GAMEPAD.md](GAMEPAD.md)、証拠は私有共有先FM7emu/gamepad-3085。

## テンキージョイスティック対応（2026-12-18、#3073）

`--keypad-joystick`で承認済みの割当をFMカードの端子1へ接続した。既定の数字入力は維持する。3OS各41ファイル3447項目合格、スキップなし。別の実ウィンドウ入力試験9項目と実help表示も各OSで合格。キー・フォーカスは模擬状態で、実操作の確認は#3077。ROM・ディスク原本を保持し、同一ソースを指定3OSリポジトリへ反映済み。詳細[KEYBOARD.md](KEYBOARD.md)、証拠は私有共有先`FM7emu/keypad-3073`。

当初はPCゲームパッドの割当方法を#3076で判断待ちとしていたが、上記の案1を実装し、#3090でレモンから登録・実操作に「問題ない」との報告を受領した。個別のフォーカス・再接続・再起動まで結果を受領したとは扱わない。

## 速度改善後の状態（2026-12-18）

レモンが選択した48kHzを維持し、3OS各40files3316項目合格、生成PCMは改善前と完全一致。最終の30秒相当再生は3OSともキュー空検出/送信落ち0だった。起動時の最初のPCM投入も修正した。キュー空検出は可聴音切れ回数と同義ではなく、私有runの一過性1検出は#3070で追跡する。詳細[FM_PERFORMANCE.md](FM_PERFORMANCE.md)。

以下には改善前の記録も含む。

## FM音源カード（#2956、2026-12-18）

3OSで各37ファイル3268項目合格、スキップなし。私有ROM・ディスク原本のハッシュを保持し、ソースの一致も照合した。Linux/macOSは私有展開したSigma 0.15.3を使い、既存インストールを変更していない。

| 項目 | Windows | Linux | macOS |
|---|---:|---:|---:|
| 自作4秒WAVのサンプル数 | 192000 | 192000 | 192000 |
| 飽和サンプル | 0 | 0 | 0 |
| デバイス受付 / 未排出サンプル | 192000 / 0 | 192000 / 0 | 192000 / 0 |
| 600フレームの実行秒数 | 9.991103 | 20.119808 | 9.981485 |
| 音声バッファ切れ / 送信落ち | 0 / 0 | 94 / 0 | 0 / 0 |
| 実際のCLI helpでFM切替を確認 | 済 | 済 | 済 |

WAV SHA256は全OS `276fd46c650ca8069000385b5ed32ae5b7f8671f6d9ba3bbb33d041c2954f53e`。600フレームはBASIC起動後の静止画面でFM3声・カードSSG3声を有効にし、窓表示と音声出力を続けた値。ゲスト時間は約9.98秒。Linuxの切分け#3040では、表示・PCM出力なし18.696秒、表示のみ20.593秒、PCM出力のみ18.621秒だった。CPU実行を除いた合成だけでも15.465秒かかり、主な不足は音源合成の処理時間。改善は#3041へ登録した。聴感と実機音色比較は未完了で、それぞれ#3039/#2967で追跡する。詳細[FM_SOUND.md](FM_SOUND.md)。


2026-12-18の実行結果。環境準備を先行し、利用可能な環境から検証する承認済み方針に基づく。検証結果を得るまでタスクを追跡する。

## FDCの内蔵カードIRQと回転位置（#3019、2026-12-18）

Windows/Linux/macOSとも33ファイル3201件合格、skipなし。新しいIRQ21件・回転29件を含む。旧srcの別ツリーでは同じ50件中29件が失敗し、修正後は全件合格した。別のCPU診断3件も各OSで合格し、FDC完了→CPU IRQ→FD03取得→FD18解除→RTIで元のPC/スタックへ戻った。

Wizardry/Hydlide IIを各3000frames読み取り専用で比較し、3OSのコマンド回数・画面PNGが一致、FDC error0。PNGは修正前とも一致。WizardryではE待ち順の補正によりポーリングとRAM状態が変わり、Hydlideは同じ状態となった。両者は観察範囲でFD02=05、FDC IRQ未許可のため、ゲームでIRQ処理まで動いたという検証ではない。

Linux/macOSに元ゲームZIPがなかったため、既存disksへ追加せず私有共有先`FM7emu/fdc-fix-3019/games`に検証用コピーを配置した。元ZIPとコピーのSHA256を照合し、3OS既存ROM/ディスク/ZIPも保持した。ソース/文書は同じhashを確認して各指定repoへ反映。HEAD8213078、commit/pushなし。証拠は同共有先のmanifest/source.zipと各OSのresults.json/extra-results.json/log。詳しい仕様と差は[FDC_REVIEW.md](FDC_REVIEW.md)。

## テンキー入力（#3020、2026-12-18）

HOST-NORMALの割り当て漏れを修正し、0～9、四則記号、小数点、Enter、＝・コンマを既存の入力経路へ接続した。実機仕様p1-31/33のGRAPH罫線も独自転記した。

| 確認 | Windows / Linux / macOS |
|---|---|
| 新しいテンキー試験 | 各446件合格。通常・左右Shift・カナ・GRAPH・Num Lock押下・Ctrl・長押し・解除・フォーカス |
| 全体試験 | 各31ファイル3151件合格、スキップなし |
| 実ROMへの模擬テンキー入力 | 別試験各5件合格。`PRINT 12345+67890*2/2-0.0`→80235、＝・コンマ・Enterも入力 |
| 既存表示の追加確認 | Linux/macOSのnative表示34件も合格 |

修正報告にレモンが「OK。次を進めて」と回答し、#3021を利用者確認OKとして完了した。物理キーボードのNum Lock ON/OFFなど個別の実測ログは受領しておらず、模擬スキャンからキーラッチ・ROMまで通った結果と区別する。ジョイスティック代用#2957は今回の範囲に含まない。

3OSの指定repoへ同じソースを反映し、既存ROM・ディスク・ZIPのSHA256保持を確認した。HEAD8213078、未コミット変更として保持し、最新AGENTS.mdに従いcommit/pushなし。私有証拠`FM7emu/keypad-3020`のmanifest・source.zip・各OSのresults.jsonとログを参照。ソースZIPのSHA256は`4a2d035af94991249e1d2c48f48a9b6b64d63e114a4bef6ad3d463c989040c53`。

## ウィンドウの縦横比維持（#3014、2026-12-18）

既存の表示比率8:5をリサイズ時も保つように変更した。表示用に各行を2行へ複製して640×400を作り、SigmaのFIT-ASPECTを使う。内部VRAM・PNGは640×200を維持する。PNG保存後の次のSHOWで表示用キャンバスへ戻す。

3OSとも30ファイル2705件、スキップなしで合格。追加の`player-display.fs`34件で行複製・元画像CRC・実client/画像矩形・scale 1～3・PNGヘッダー・保存後のSHOWを検証した。LinuxはXvfbでの全体試験に加え、実際のユーザーセッションでも34件を実行した。macOSもnative窓で確認した。

3OSのnative実測は共通。client640×400→画像(0,0,640,400)、1200×500→(200,0,800,500)、500×900→(0,294,500,312)。scale2は1280×800、scale3は1920×1200で画像が全面に収まった。表示34件は要求サイズそのものの一致を条件にせず、実測clientに対する比率・余白・中央配置を検証する。Windowsの旧版は1200×500/500×900の両方で画像がclient全面に引き伸ばされていた。

元のROM・ディスク・ZIPはSHA256一致。同じソースを各指定repoへ適用した。ソースZIP SHA256は`f2a4250f8ea66451d406b266faf211f9410ef7f8d955889ffd2e2bdd605c49f6`。HEAD8213078の未コミット変更として保持し、最新AGENTS.mdに従いコミット・プッシュなし。証拠は私有共有先`FM7emu/aspect-3014`のOS別results、player-display/native-displayログとWindowsのbefore/after記録。

## VRAMスクロール修正（#3009、2026-12-18）

Windows・Linux・macOSで各29ファイル2671件、スキップなしで合格した。追加の`video-scroll.fs`29件は旧video/subの別試験ツリーで8件合格/21件失敗、修正後は全件合格。既存BASIC、ディスク、T77/高速読込、漢字ROM、映像等の回帰も合格した。

3OSで実ROMと私有FM7 Demo ZIPを使い、本体の8000/18000フレームのPNGを診断期待画像と照合し、両方のSHA256が一致した。8000は9524fb7d…、18000は49fc15fd…（完全値はGAME_COMPATIBILITY.md）。Linuxのヘッドレス18000フレームは138.903秒、macOSは58.469秒で完了した。Windowsはnative窓18000フレームでも同じPNG・VRAM C5D8AEE9を確認。Linux/macOSはZIP指定native窓5フレーム、終了0も確認した。実操作と聴取は#3013で確認する。

VRAMバスの同一プロセス内の対比較と実BASIC読込の参考値はGAME_COMPATIBILITY.mdに記録した。元ROM・ディスク・ZIP SHA256は保持した。3OSの指定repoへ同一ソースを適用し、HEAD8213078の未コミット変更として保持。ソースZIP SHA256は`03a01cc78b15e6dcfbfbc83fda6fda29900f60966d186371fc85da078dc6c79a`。最新AGENTS.mdに従いコミット・プッシュなし。証拠は私有共有先`FM7emu/scroll-fix-3009`のOS別results、PNG/logとWindows回帰・性能ログ。

## T77高速読込（#3002、2026-12-18）

3OSとも28ファイル2642件、スキップなしで合格。高速判定/復帰/信号タイミング19件、画面切替13件（内側Tk22項目）を含む。既存の実ROMによるBASIC・機械語のT77読込も合格した。Windows全体試験後に入力診断用のフォーカス差替口を追加し、高速19件・キー95件とnative入力診断を追加検証した。通常時のフォーカス判定は既存のWINDOW-FOCUSED?を使う。

実製品ループ・native窓・ミュートで同じ自作BASICの80235到達まで計測した。Windowsは通常15.767971秒/高速7.611125秒、Linuxは15.768380秒/8.818152秒、macOSは15.879274秒/4.326623秒。3OS全条件で947frames/31510478cycles/テープ位置25866/RAM69741479/VRAM6DE1BA9Bが一致した。各条件1回の値。初回Windows測定は15.772348秒/7.493697秒で、最終ソースの値とは区別する。

3OSの実音声デバイスで追加5件が合格し、高速中のPCM停止・キュー破棄・設定画面相当の再OPEN抑止・通常復帰時のOPENと新規キューを確認した。デバイスの音量は変更していない。フォーカス/キー注入を使うnative製品ループでF12・Ctrl＋F11応答も合格した。実際のキー操作と聴取は#3006で確認する。

既存のROM・ディスク・ZIPはSHA256一致。前回の未コミットT77実装を保持して差分を適用した。ソースZIPのSHA256は`2ec461d3dfe1fad6fffc2545ed1802898df80487e8271dd4afa3f3502e7bc23d`。HEADは引き続き8213078で、最新AGENTS.mdに従いコミット・プッシュなし。証拠は私有共有先`FM7emu/fast-tape-3002`のOS別results・benchmark・fast-input・audio-checkログ。

## T77対応（#2994、2026-12-18）

Windowsの作業フォルダー、Linux `/home/fuk/source/forth/FM7emu`、macOS `/Users/fuk/source/forth/FM7emu`で同一のソースと試験を実行した。3OSとも27ファイル・2619件、スキップなしで合格。追加の信号/形式47件、実ROM8件、画面連携9件を含む。その後、テープZIPの選択見出しを修正し、3OSで画面連携9件（内側Tk15項目）と既存ZIP画面連携16件を再試験して合格した。実ROM試験は自作BASICをSAVEした信号のT77/ZIP読込でRUN80235、媒体なしの読込待ちから挿入、SAVEMした自作機械語をLOADM実行してRAMへの5A書込みを確認する。

3OSともZIPテープ付きのミュート窓を5フレーム起動して終了0、実際の`--help`にT77の引数を表示した。Linux/macOSはCLIの不正引数のエラー終了も検証した。既存のROM・ディスク・ZIPのSHA256は一致した。T77画面の手操作は#2999で確認する。

コミット前HEADは3OSとも8213078。最新AGENTS.mdの明示依頼限定ルールに従い、コミット・プッシュは行っていない。Linux/macOSへはcleanを確認してからパッチを適用し、検証済みの変更を作業ツリーに保持した。最終の実装/試験パッチのSHA256は`b4e9dba19a67ff7d33be3951c8d8dce29a5af22ec45b10d2b19e3e145578d7d6`。全体試験時のパッチは`a39b4cd6fb1652f0d19ab342857f3702b8e74c6b1d8be380fba1144ea6c6427b`で、差分は上記の見出しとその試験のみ。私有共有先`FM7emu/tape-2994`のmanifest・OS別results/logとui-final.jsonに証拠を残した。検証用SigmaとmacOS共通ライブラリの指定は前回と同じで、グローバルインストールを変更していない。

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

## Linux接続・macOS PKGの再検証（2026-12-19）

#3283でLinuxへのSSH接続を再確認した。現在のSigmaは`/usr/bin/sigma`の0.15.5。実セッションのDISPLAY/Wayland/Pulse経路でTk8.6.17がmapped/viewableとも1（4480×1440）、Sigmaの窓5フレーム・ミュート起動とPCM open/closeが終了0、stderr空で成功した。PCM試験のstackは0。ソース・ROM/ディスクのハッシュとGit差分は前後で一致。接続・表示・デバイス利用の準備として#3283を完了した。

指定LinuxチェックアウトはHEAD `ffbf65a4`に既存変更がある状態で、そのまま保持した。Windowsの最新HEADと同じ製品コードを検証した結果ではない。証拠は`build/linux-3283/`。物理キー、設定画面の手操作、SAVE/LOAD操作、実聴取は未確認で、#3284→#3285→#3286を残す。準備完了を#2965全体の完了にはしない。

#2975ではmacOSの既存Sigmaも0.15.5であることを確認し、公式arm64 PKGを共有専用先へ展開した。PKGのSHA256は`21fe5b0c35efc4dac8bf90d907179dc2364179ba77e2630b5c9a0b43b9d25736`で配布assetのdigestと一致。PKG内に`usr/local/lib/sigma/include/ym2149.fs`があり、展開exe・既存インストールの両方でFPATH追加なしのINCLUDEが成功した。旧Linux includeを借りる回避策は不要になった。PKGのインストールや既存環境の置換はしていない。

PKG includeを使った隔離コピーではsound20、disk-ui34、disk-basic5、disk-persist16、machine16の計91チェックが合格。初回disk-basicはfixtureの配置先が合わずskipしたため、配置後の最終5チェック合格を個別ログで確認した。BASIC700フレームのRUN80235とnative窓5フレーム・ミュートも終了0、stderr空。元ROM・媒体6ファイルと試験後コピーのハッシュ一致、指定Macチェックアウトの既存差分保持を確認した。証拠は`build/mac-pkg-2975-next/`。#2975は完了、GUI実キー・表示/音声は#3287、設定画面操作は#3288、実画面からの保存/読込は#3289へ分割し、親#2966に残す。これらを未完了・autoで集計し、準備子の完了だけで親の残件が隠れないようにした。

#2962のWindows実画面試験は、所有する専用Sigma窓を選択したが、computer-useの画面取得が`Computer Use was not approved to use FORTH Sigma`で拒否された。入力や回避操作は行わず、専用試験プロセスを終了した。IME合格とは扱わない。

## Linux検証の残件照合（#2965、2026-12-18）

tqueの親#2965と完了済みの子#2970・#2972を、本書の既存結果と照合した。子は環境準備と検証用配置の完了であり、#2972も実キー・見た目・手操作・聴取を親で継続すると記録している。子の進捗が満了でも、親#2965は未完了を維持する。今回、新たなGUI試験は行っていない。

確認済みの記録は、Linuxの自動試験2477件、実セッションでのミュート窓5フレーム起動・正常終了、ヘッドレスBASICのRUN80235・PNG生成。その後のZIP統合検証では、試験用コピーへのSAVE/NEW/LOAD/RUN80235と別プロセスでの読み取り専用LOAD/RUN80235、原本ハッシュ保持も確認している。これらは物理キー入力や設定画面の手操作の合格とは区別する。

再開時はLinuxの実画面でBASICへのキー入力、Ctrl＋F1による設定画面の表示、選択・取消・挿入・取り出し・閉じる・CPU再開を確認する。書込許可とSAVE/LOAD・再起動後の読込・リセットや再挿入による許可解除は試験用コピーで確認し、原本を保持する。Linux個別の見た目・聴取の結果も記録する。本書とtqueの既存記録では、これらを一通り実操作した証拠は確認できていない。
