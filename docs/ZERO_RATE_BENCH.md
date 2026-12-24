# 包絡率getterの私有比較（#3808）

2026-12-24、Linuxの導入済みSigma 0.15.7で比較した。製品へ接続する前の候補評価であり、音声デバイス・perfは使用しない。実行体・OS設定・音量・queueは変更していない。

## 候補と互換性

AR/DR/SR getterはraw率0でもpacked周波数を検査し、不正値では−8902を返す。候補はこの検査を保ち、率0でkey scale計算だけを省く。非0側ではrawのマスクと周波数検査で値域が保証された後の計算を`+ 63 MIN`へ展開する。raw×2は0〜62、keycodeは0〜31、KSRのshift量は0〜3なので、従来の有効率関数の範囲検査に失敗する入力はここへ届かない。公開`FM-EG-EFFECTIVE-RATE`とrelease率getterは変更しない。

別processの通常版と候補版で次を照合した。getter前後のFM状態2024byteも不変だった。

- getter 417864条件：率0でpacked全16bit×3getter、各channel/slot・4mode・全raw率・4KSR・予約bit・周波数境界、負を含む不正channel/slot。
- 完全状態774条件（各35784byte、fast 769／fallback 5）とmarker guard 3条件。
- clamp、wrap、飽和、不正状態等の202境界条件。

getterの返値・例外列10028736byteは両版で一致し、SHA256は`3445222fbbad6362da311cae09fadcbac3491fdda69fb07d5a2cbbd2386991ef`。状態列27709200byteも一致し、`2fa273fe08bb164b6671cc194097849d9c39e3f44984e4dcb88fc049e83b64f9`。別のPython照合でも全getter列の期待値・例外と状態列の件数・経路を検査した。改訂後にも全proofを再実行し、同じhashを得た。

## 費用

保存済みfixed seedを毎回復元し、通常／候補／候補／通常で各1000回。計時には状態復元・ログ出力を含めない。もう一つは既存patchの全operatorのsustain raw率だけを1にした条件。初案では率0が5.4734%短縮した一方、率1は0.2269%増だったため、上記の値域保証を使う改訂案も全proofとABBAを採り直した。

| 改訂案の条件 | 通常平均µs/call | 候補平均µs/call | call wall短縮 | 子process CPU短縮 |
|---|---:|---:|---:|---:|
| 保存seed、sustain率0 | 9069.6385 | 8548.1635 | 5.749678% | 4.584331% |
| 同patch、sustain率1 | 8978.6630 | 8932.8990 | 0.509697% | 0.319051% |

率0の各run平均は9008.577／8617.212／8479.115／9130.700µs、率1は8993.498／8910.272／8955.526／8963.828µs。率1の差は小さく、この結果から広い負荷条件での改善を断定しない。wallはスケジューリングを含み、子process CPUは起動・復元・検査・出力も含む。音切れ改善の根拠にはしない。

全run終了0、入力hash不変、所有process残留なし。各条件の開始／終了状態・PCMは通常／候補で全byte一致。率0は#3435保存基準とも一致する。PCM hashは両条件とも`d5abc34827760a64e0122af4bd23920d42303cd6bdd7979d8fe971e8273f68a9`。率1の開始／終了状態hashは`8a3bedf08b8a8b189133c8dccb2680d3cf2e5b02acda2912753cea08b8d3a20a`／`2e0f79d4537048eb8330e51ecfe9dd14b644b0734d80bc634f382c336199e8ce`。

## 再現・証拠と採否

`prepare-zero-rate-probe.py`は`--project`、保存`--phases`、新規`--output`、`--role baseline|candidate`を指定する。改訂候補には`--inline-effective`、率1条件には両版へ`--nonzero-sustain`を指定する。`--proof`は返値列・完全状態列・境界用コピーを作る。proof用の計数を入れたコピーは計時runnerが拒否する。

`run-fixed-synth-bench.py`の`--candidate-probe`で別コピーを指定できる。省略時の既存同一コピー動作も各1回のABBAで成功し、proof候補の拒否も確認した。解析は`analyze-fixed-synth-bench.py`を使い、回収後Windowsで再集計した値もLinuxの値と一致した。

両共有先の`FM7emu/zero-rate-3808-20261224`、`zero-rate-3808-nonzero-20261224`、`zero-rate-3808-v3-20261224`へ初案と改訂案を分けて保持した。アーカイブ`zero-rate-3808-results-20261224.tar.gz`はROMを含めず、SHA256は両側で`1a4f68a2cc376c7f856edf88345e26ed60dd8317e491c1e7005ff0e9ed0f06c2`。回収展開先はWindows共有先の`zero-rate-3808-final-evidence-20261224`。

同値性と費用の結果から改訂案を製品反映の対象にする。製品接続後に常設回帰試験と実際の接続を検証する。#3548の供給切れ／録音不一致は継続課題。
