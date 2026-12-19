# Sigmaへの機能要望（Issue #10投稿済み）

追記：Issue #10はclosed/completed。Windowsの既存0.15.5で正式APIの全byte一致・診断分離を確認し、常駐通信ゲートを再開して合格した。[確認結果](SIGMA_PROC_BINARY.md)。以下の投稿本文は当時の再現・要望として保持する。

2026-12-19、#3250。レモンの承認により[ForthSigma Issue #10](https://github.com/fukuyori/ForthSigma/issues/10)へ投稿した。既存Issue 1〜9と検索結果に重複なし。投稿後にopenと題名・本文一致を再取得して確認した。以下は投稿本文の記録。Sigma側の対応と常駐バイナリ通信の成立は未確認。

## 題名

Windowsの子プロセス間通信で標準出力を生バイナリにし、診断を分離したい

## 投稿本文

FM7emuで常駐する別Sigmaへ音源計算を分ける検討をしています。最初のゲートとして、音源やROMを載せず、stdin/stdoutのパイプで有限のバイナリを往復させたい用途です。

Windowsの既存Sigma 0.15.4では、STDINで受けた0〜255の256byteをSTDOUTへWRITE-FILEすると、0Aが0D 0Aへ変換され257byteになりました。WRITE-AVAILABLE＋FLUSH-FILEでも同じ結果です。Python subprocessのbyte捕捉と、Forth親のPROC-*の両経路で確認しました。両方式とも子の終了は0です。

最小の子は次のとおりです。

```forth
CREATE STDIO-DATA 256 ALLOT
: STDIO-CHECK-ECHO { | received -- }
 0 TO received
 BEGIN received 256 < WHILE
  STDIO-DATA received + 256 received - STDIN READ-FILE THROW
  DUP 0= ABORT" early eof" received + TO received
 REPEAT
 STDIO-DATA 256 STDOUT WRITE-FILE THROW STDOUT FLUSH-FILE THROW ;
STDIO-CHECK-ECHO BYE
```

この子を`stdio-echo.fs`として保存し、byteのまま捕捉すると再現します。

```python
import subprocess
payload = bytes(range(256))
r = subprocess.run(["sigma", "stdio-echo.fs"], input=payload,
                   capture_output=True, timeout=5)
print(r.returncode, len(r.stdout), len(r.stderr))
print(r.stdout == payload)
print(r.stdout == payload.replace(b"\n", b"\r\n"))
```

今回の結果は`0 257 0`、`False`、`True`でした。参考としてSTDERRへ同じデータをWRITE-FILEした場合は256byte完全一致でした。また、意図的なABORTの通常診断がstdoutへ出ることも確認し、stdoutを通信専用とするには診断の分離も必要になっています。

0.15.4の[host_file_stdio.c](https://github.com/fukuyori/ForthSigma/blob/v0.15.4/src/host_file_stdio.c#L1-L20)はCRTのtext変換を保持する意図を示しているため、現在の挙動をそのままバグとする報告ではありません。現行の端末向け動作を維持しながら、IPC用として明示的に選べる機能を希望します。

希望する条件は次のとおりです。

- パイプへstdoutを生byteで書ける明示的な方法。WRITE-FILE/WRITE-AVAILABLEの両経路で、全byte値を保存できること。
- stdoutを通信に使用する場合、通常診断を混ぜず、stderr等へ分離する明示的な方法。
- 既存の部分受理・FLUSH・close・失敗時の所有権契約を保つこと。
- 通常の対話端末・既存アプリのtext出力を無断で変更しないこと。

未確認のAPI名やCLIオプションを前提にした要望ではありません。既存の正式な方法がある場合は、その手順をご教示いただきたいです。音源の速度改善や全OSでの動作をこの再現から主張するものでもありません。再現にはROM・ゲーム・実機資産を含みません。
