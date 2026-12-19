# 常駐子の試作を止めた標準出力の制約

2026-12-19、#3241（契約確認 #3242、親側 #3243、子側 #3244）。レモンの案1選択で着手。

**0.15.5で対応を実行確認済み。** #3261で正式なSTDOUT-BINARY/DIAGNOSTICS-TO-STDERRを確認し、#3241の常駐バイナリ通信ゲートも合格した。[最新結果](SIGMA_PROC_BINARY.md)を現在の到達点とする。以下の停止・未確認は0.15.4時点の記録であり、現在の標準ストリーム制約とは扱わない。

その後レモンの承認により、#3250で[ForthSigma Issue #10](https://github.com/fukuyori/ForthSigma/issues/10)を投稿した。既存Issue 1〜9に重複なし、再現コードを再実行し、投稿後のopen・本文一致を確認済み。下の選択肢1は投稿まで実施済みで、Sigma側の対応確認を待つ。常駐通信と音源分離は未完了のまま。

## 0.15.4時点の判断

**Windowsの既存Sigma 0.15.4では、予定した「stdin/stdoutに生バイナリ、stderrに診断」の最初のゲートを満たせず、常駐通信の実装を止めた。** stdoutへ0〜255の256byteを送ると、0Aが0D 0Aへ変換され257byteになる。通常のWRITE-FILEとWRITE-AVAILABLEの両方で確認した。

さらに、意図的なABORTの通常診断はstdoutに出た。診断がstderrに隔離されることも前提にできない。共通wire・常駐通信・音源分離は未実装/未検証。製品やSigma本体は変更していない。

## 実行確認

| 確認 | 結果 |
|---|---|
| STDIN→STDOUT WRITE-FILE→FLUSH | 入力256byte、出力257byte、LF→CRLF変換後の列と全byte一致、終了0 |
| STDIN→STDOUT WRITE-AVAILABLE→FLUSH | 同上、終了0 |
| STDIN→STDERR WRITE-FILE→FLUSH | stderr256byteが入力と完全一致、stdout0byte、終了0 |
| 意図的なABORT | 終了1、stdout148byte、stderr0byte。長さはこの再現ファイル名・内容に対する値 |
| Forth親のPROC-*経由 | 上のstdout2方式とも入力256/出力257、変換列一致、子の状態2・終了0、PROC-FREE成功 |
| 再現子の残留確認 | 今回の再現スクリプトに合致するsigma.exeは0件 |

Pythonのsubprocessによるbyte捕捉と、実際のPROC-*経路の双方で再現した。親のPROC経路は最大7byteずつ送信し、stdout/stderrを各最大11byteずつ読み進めた。TASK-WAIT-MANYの配列をALIGNし、全体期限5秒と終了確認後のPROC-FREEを使う。これは診断用の有限往復であり、長さ付き常駐protocolの試験に合格した結果ではない。

## 原因と調査範囲

`STDIN`、`STDOUT`、`STDERR`は公開されたFILE ID取得語。整数IDを仮定したりEKEY/EMITでbyte通信を代用したりしていない。

[0.15.4 host_file_stdio.c](https://github.com/fukuyori/ForthSigma/blob/v0.15.4/src/host_file_stdio.c#L1-L20)は、CRTのtext変換を保持すると明記し、stdoutへfwriteする。[main.zigの通常FILE出力](https://github.com/fukuyori/ForthSigma/blob/v0.15.4/src/main.zig#L912-L925)と非同期stdout writerの双方がこの経路へ到達する。STDINにはbinary modeの設定がある。

取得した0.15.4ワードリファレンス、files dispatch、main実装の調査範囲では、stdoutのbinary modeと診断先を切り替える正式なAPIを確認できなかった。未確認の切替語やCRT設定をアプリへ組み込んでいない。CRT変換を保持する現在の実装意図と矛盾するため、現象を直ちに仕様違反のバグとは扱わず、必要機能の不足として整理する。

## 再実行

リポジトリのルートで、既存のWindows版Sigmaを使用する。

```powershell
sigma tools/proc-stdio-check.fs
```

親の起動パスは現在検証した`C:/Program Files/FORTH Sigma/sigma.exe`を明示している。別のインストール先や他OSは今回未検証。子の作業ディレクトリはリポジトリのルート。

再現子は`prototypes/proc-stdio-child.fs`と`prototypes/proc-stdio-available-child.fs`。診断CLIは、256byteがそのまま返ればRAW-STDOUT-OK、257byteで変換列と一致すればSTDOUT-CRLF-CONFIRMEDを表示する。**終了0は診断が完走した意味であり、生バイナリ条件の合格とは限らない。** 今回はraw_cases=0、translated_cases=2だった。

## 保存したもの・残る作業

証拠は`build/proc-binary-3241/`。全byte入力と出力原本、stdio-results.json、stdio-main-verified.log、proc-stdio-first.log、固定版ソースを保持。子の常駐ループと途中EOF fixtureの未実行draftはdrafts/へ退避し、実行用のprototypes/testsには残していない。共通wireは作成していない。

投稿文案のコードも抽出して実行確認した。初稿のECHOという語名は既存名と衝突してstdoutへ警告を追加したため、名前だけの短い再現で原因を確認し、固有名へ変更した。最終版は終了0・出力257byte・LF変換後の列一致を確認した（issue-draft-final.log）。

私有共有先は`FM7emu/proc-binary-3241-20261219T1235`。ROM・ゲームは含めない。

#3242の契約確認は完了。#3241/#3243/#3244は、常駐通信・大きいpacket・破損header・途中EOF・異常終了時の回収等が未検証なので未完了を維持する。#3070等の音声供給問題も未解決。

## レモンに確認する選択肢

1. **Sigmaへの機能要望を投稿する（選択・投稿済み）**：明示的なraw標準出力と診断分離があれば、予定したstdout通信・stderr診断の構成を保てる。[投稿本文](SIGMA_BINARY_STDIO_REQUEST.md)を記録した。Issue #10の対応確認後に通信ゲートを再開する。
2. **stderrを通信、stdoutを診断に使う**：STDERRへの256byte一致は確認済み。ストリームの役割を変更し、異常時の混入や途中EOF等を新たに検証する。常駐通信の成立や性能はまだ未検証。
3. **HEX等のASCII符号化を使う**：改行変換に依存しない形式へ変更する。転送量とencode/decodeの費用が増えるため、同値性と時間を測り直す必要がある。

Sigma本体や通信形式は変更していない。Issue投稿のみ承認後に実施した。対応後のAPI確認・全byte一致・診断分離を確認するまで、生バイナリ通信が成立したとは扱わない。
