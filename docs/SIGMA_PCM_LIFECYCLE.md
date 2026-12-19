# PCM停止・closeの所有権（#3290）

2026-12-19。Sigma0.15.5固定版の公開実装とWindows実APIを確認した。常駐音源のfault pause設計に用いる契約で、製品コードへの反映は未実施。

## 確認した契約

| API/状態 | 意味 |
|---|---|
| `PCM-STOP ( mode ms id -- ready ior )` | mode0は未消費PCMを破棄して切離し、mode1はqueue排出後に切離す |
| STOPの0ms照会 | `ready=0, ior=0`は未完了。同じIDで再試行する。readyを確認せず停止完了としない |
| STOP完了 | consumerがrender境界で切離しをACKし、旧transportを読まなくなった状態。queueは0になるが、OS/デバイスへ渡った音が瞬時に消える保証ではない |
| `PCM-WAIT` | queueの空き容量待ち。再生終了待ちではない |
| `PCM-CLOSE ( id -- ior )` | 内部期限1000msで待つ。呼出し側が短い期限を渡す引数はない |
| CLOSE期限切れ/割込み | -528/-516。IDとclosing状態は保持され、同じIDでCLOSEを再試行する。成功したcloseだけが所有権を解放する |
| stopped/closing | WRITE/WAITは-534で拒否。stoppedでもIDは所有中でありCLOSEが必要。closingへ入った後はSTOPで代替せずCLOSEを再試行する |
| close成功後 | 古いIDは無効（-521）。旧所有が残る間、新OPENで置き換えない |

mode1のdrain中、切離し要求をpublishする前の期限切れ・割込みはdrainingを戻すため、再びwrite可能な状態が残り得る。publish後の期限切れは切離し要求を取り消さない。したがってfault確定時にはAPIの状態とは別に、親のflagで新規PCM送信・prime・silence補給を即禁止する。

出典は固定版の[PCM語実装](https://github.com/fukuyori/ForthSigma/blob/v0.15.5/src/core/words_pcm.zig#L82-L152)、[session所有権](https://github.com/fukuyori/ForthSigma/blob/v0.15.5/src/core/sound_stream_session.zig#L36-L76)、[consumer切離し](https://github.com/fukuyori/ForthSigma/blob/v0.15.5/src/core/sound_stream.zig#L114-L147)。公開source treeは`c08ed05f8794174b58def4927ab95ba82027abb3`。

## 親の回収経路へ反映する条件

fault時はmode0 STOPを0msまたは短い期限でpollし、UI/pipe回収を続ける。ready確認後にCLOSEする。STOP完了後のCLOSEは通常すぐcommitできるが、非zero iorやTHROWではIDと回収状態を保持する。CLOSEそのものを短いhost-loop pollとして毎回呼ぶと、内部期限まで最大1秒待つ可能性がある。

現在の`src/audio.fs:11-12`はCLOSEエラーを捨てIDを消すため、この失敗時所有権の条件を満たさない。停止flag、STOP進行状態、closing、close成功を分ける製品実装が必要。今回は契約確認であり、修正済みとは扱わない。

## 実APIで確認した範囲

Windows installed0.15.5で48kHz mono・容量16384・silence4800framesを使い、22チェック、stack0、終了0。

- discard/drain双方でOPEN/WRITE、空き容量WAIT、0ms STOPの未完了、10ms STOP再試行によるACK、queue0を確認。
- stoppedでの再STOP、停止後のWAIT/WRITE拒否、CLOSE成功、旧ID拒否を確認。
- 音量・出力設定は変更せず、silence以外の波形は送っていない。

実際の1000ms timeout、割込み、host故障は注入していない。それらの契約は実装と[上流テスト](https://github.com/fukuyori/ForthSigma/blob/v0.15.5/src/tests/pcm_words_test.zig#L132-L200)の読取りで確認した。上流テスト自体は今回再実行していない。他OS、デバイスの可聴停止時間、player全体のfault pauseは未検証。

証拠は`build/pcm-contract-3290/RESULTS.md`、`check.fs`、`check.log`、`runtime.txt`、固定版`source/`。
