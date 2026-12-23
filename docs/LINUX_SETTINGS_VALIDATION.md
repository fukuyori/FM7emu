# Linux設定画面の実操作検証（#3285）

## 操作と観測の契約（#3609、2026-12-23）

実画面でのBASIC入力・表示・聴取は[#3284の記録](LINUX_MANUAL_VALIDATION.md)で完了した。本検証では、原本から作った試験用D77のA/Bを使い、次を確認する。書き込み許可と保存・再読込は#3286で別に行う。

1. Ctrl＋F1で設定画面を開く。
2. ドライブ0へAを挿入し、読み取り専用と名前の表示を確認する。
3. Bを選びかけて取り消し、挿入中のAが保持されることを確認する。
4. Bへ交換し、表示がBへ変わることを確認する。
5. 取り出しで未挿入へ戻り、設定を閉じた後のBASIC入力・CPU再開を確認する。

停止の指標は`MACHINE-FRAMES`と`MACHINE-CYCLES`とする。設定loopはTclイベント・gamepad設定・ホストのFRAME待ちを処理し、ゲストのMACHINE-SLICE/FRAMEは呼ばないため、設定を開く前後と各操作時の値を照合する。選択CPUのレジスタである`CYCLES`を、CPU-SWITCHして読む観測は加えない。

私有copyの観測wrapperは、元の`DISK-TK-ACCEPT`直後・DRAIN/POLLのコンパイル前と、元の`PLAYER-DISK-DIALOG`直後・後続利用のコンパイル前へ置く。元xtへそのまま委譲し、イベント文字列とpathは元wordがbufferを変える前後に記録する。ACCEPTは内部エラーを表示して正常returnする場合があるため、returnだけで成功とせず、path・挿入状態・書込可否・generation・実表示・エラーログを照合する。

file pickerの取消はForth側へinsertイベントを送らない。レモンの実操作報告と媒体状態保持に加え、私有Tcl observerで実`tk_getOpenFile`の戻り値をファイルへ記録する。模擬pickerへは差し替えない。標準の初期フォルダーは挿入中pathのdirname、未挿入ならCWD/disksがあればその場所である。

取り出し後は挿入なし・path空・書込不可で評価する。`FDC-PRESENT=false`は期待条件にしない。機能検査・実操作・観測の準備結果は、以降の節へ分けて記録する。

## 実操作の準備（#3608）

原本のF-BASIC D77を全byteコピーした`操作確認A.d77`、`操作確認B.d77`を、新しい専用copyのdisksフォルダーへ置いた。原本のSHA256は`fc09980daa3045224db1c485b53fe79792755434061bc8f6d8d59f0b1b0133f6`。試験用copyだけを選び、読み取り専用表示と取消時の保持を実操作で確認する。

製品src60ファイルの元hashを保存し、私有copyのdisk-ui.fsとdisk-settings.tclだけに観測wrapperを追加した。Forth側は元xtへ委譲する前後にguest frame/cycle・path・挿入/書込/dirty/generationを記録し、Tcl側は実pickerへ委譲して戻り値を私有ファイルへ記録する。模擬入力・模擬pickerに差し替えていない。

修正後のhelp検査と、設定画面の初期化・後始末の小probeが終了0で成功した。元wordを観測wrapperで再定義するための同名警告2件は、意図したものとして区別する。設定の実操作結果を、この準備probeの成功で代用しない。

Sigma 0.15.7のForth音源で新しく起動し、640×400・IsViewableを確認した。guardianを親として保持し、アプリ終了後にwaitの終了コード、所有process回収、固定211ファイルのhashと音声設定を保存する。私有証拠は指定共有先の`FM7emu/linux-settings-3285-20261223-1155/`へ置く。
