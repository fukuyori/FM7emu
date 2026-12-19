# 常駐子による音源計算の独立試作

2026-12-19、#3265（子・操作実行部 #3266、同値性 #3267、計測 #3268）。通信ゲート#3241合格後の継続作業。

## 到達点

**通常VMの常駐子で既存の音源を計算し、PCMと値状態の一致を確認した。** PCMだけを返す経路の往復時間は、Windowsの今回条件で中央値5.370msだった。同じ区間の同期計算は4.221ms。実際のCPU処理と重ねたアプリ全体の速度や、供給切れ改善はまだ確認していない。

製品src/play.fs・Sigma本体・48kHz・音量・PCMキュー閾値は変更していない。ROM・窓・PCMデバイスを使わず、同じ既存Sigma 0.15.5で実行する独立試作。初期stateは8byteセルの固定layoutで、版や異なる処理系の間の互換形式ではない。

## 状態と通信

子は`STDOUT-BINARY`と`DIAGNOSTICS-TO-STDERR`を起動直後に設定し、FM7-POWERで確保済みCPU領域を初期化する。ROM-LOADは呼ばない。値codecで音源stateを復元し、既存SYNTH-TO、FMカード、PSG、BEEPの公開APIを使う。TASKの許可制約向けkernelは使わず、通常のenvelope・タイマー・CSM・prescaleを計算できる。

子に状態を保持させるので、毎回の入力に全stateをコピーする必要はない。操作と確定時刻を送り、PCMを受け取る。全stateを返す方式は同値性確認用として別に保持した。

| 操作 | 入力payload | 返却payload |
|---|---|---|
| 1 INIT | 初期値状態35784byte | 復元後の値状態35784byte |
| 2 STOP | 空 | 空、応答後終了 |
| 3 APPLY_STATE | 時刻付き操作列 | PCMを含む値状態35784byte |
| 4 APPLY_PCM | 同じ操作列 | 生成PCMのみ |
| 5 CHECKPOINT | 空、現在時刻を指定 | flush後の値状態35784byte |

ヘッダーは通信試作と同じ32byte。汎用framerは操作1〜5を許容し、echo子自身は従来どおり1〜3だけを許可する。音源子は専用の受信処理で操作を検証する。

操作列は1記録16byteのuint32 LE（種類・guest tick・register・value）。種類はsync、FM書込み、本体PSG書込み、BEEP制御、カードaddress選択。最大64記録・800新規サンプル、時刻上限20億tick。YMのslowモードと未処理イベントqueueは今回対象外とし、明示的な操作列を使う。全操作の時刻・引数を先に検査してから実行する。

INITは新しい世代を要求し、以降は世代一致・連番増加を検査する。初期guest時刻とSYNTH-INDEX、PSG/カード時計・期限cache等の整合も検査する。reset相当は新しい世代のINITで行う。不正な要求は診断と終了1にし、結果frameとして受理しない。異常時に途中の状態を本体へ適用したり、同期処理へ自動復帰したりする実装はない。

APPLYの応答はflush前のPCM/状態を返し、送信後にSYNTH-FLUSHする。次の要求ではcount0から継続する。CHECKPOINTはそのflush後の状態で、host側も同じ境界で比較する。PCMデバイスのIDやhostのpointer/xtを転送しない。

## 実装と再実行

| ファイル | 内容 |
|---|---|
| `prototypes/proc-audio-core.fs` | 初期stateの検証、有限の操作列と既存公開APIの実行 |
| `prototypes/proc-audio-child.fs` | 通常VMの常駐子、世代・連番・応答形式 |
| `tests/proc-audio.fs` | full/PCM両応答の一致、reset・継続・拒否条件 |
| `tests/proc-audio-reference.fs` | 共有操作処理を参照側で使わない公開CPU WRITE経路との比較 |
| `tools/proc-audio-bench.fs` | 同期計算と要求〜返信の時間、受信/送信/待機呼出し区間 |
| `tools/proc-audio-summary.py` | 完了・行数・時刻・サンプル数・時間区間の検証と集計 |

リポジトリのルートでPowerShellから実行する。起動するSigmaは現在のWindowsインストールパスを使用する。

```powershell
sigma tests/proc-audio.fs
sigma tests/proc-audio-reference.fs
sigma tools/proc-audio-bench.fs > build/proc-audio-bench.log
python tools/proc-audio-summary.py build/proc-audio-bench.log --output build/proc-audio-summary.json
```

## 同値性

最終試験は正常398ケース・1834チェック、非無音を確認、拒否試験6件、終了0。

- FM8アルゴリズム×カードSSGの4形状（0/4/8/12）×3分周×2連続区間が基本matrix。16形状すべてを今回網羅したものではない。
- 0/1/800サンプル、遷移中envelope、SSG-EG、タイマー/CSM、同時刻key off/on、prescale変更、BEEP、カード無効を別ケースで確認。
- full-state応答199ケースで、PCMと全35784byteの値状態がhost同期処理と一致。
- PCM-only応答199ケースでもPCMが一致。各応答後にCHECKPOINTを取得し、flush後の全値状態も一致した。
- 世代不一致・連番再送・時刻逆行を両modeで拒否し、stdoutの結果frameなし・stderr診断・終了1・FREEを確認。

同じ共有操作処理をhostと子が使うだけでは、その処理の誤りが隠れる可能性がある。そのため、参照側は既存CPUの公開WRITE経路でFM/PSG/BEEP/address操作を再生する別試験を追加した。FM8アルゴリズム×タイマー有無の16件とカード無効1件で、全値状態・PCMが一致（17ケース・18チェック、終了0）。これはCPU命令を実行した試験ではなく、guest時刻を設定した公開port経路の比較である。

参照の最終境界はSOUND-SYNC→MAIN-FM-SYNC。初稿はMAIN-FM-SYNCだけだったため、カード無効時に末尾合成が行われず差が出た。カード専用同期とフレーム音源生成を区別し、参照だけを正しい境界へ合わせた。PAや製品の処理は変更していない。

通信基盤も再確認し、31正常応答・132チェック、期限/途中EOF/TERM/KILL/FREEの回帰は合格。対象子の残留と所有IDが0であることを確認した。

## 処理時間

安定した3FM＋3カードSSG＋3本体PSG＋連続BEEPを使い、同じ子を保持した。現在のMACHINE-QUANTUM×262＝33274 CPU tickごとに進め、実際に798/799サンプルを生成する。タイマー・SSG-EGを使う機能試験と、固定負荷の時間測定は分けた。

3run×60対、各mode180件。full/PCMを交互にし、host先行/子先行も交互。両modeは安定patchで連続する別区間であり、同じ初期stateへ巻き戻した再実行ではない。各区間のhostと子は同じ前状態・操作で計算する。各返却PCM/状態の比較と最終CHECKPOINTは計測外で確認した。

単位はμs。UTIMEの壁時計値で、CPU占有時間ではない。

| mode | host PA-APPLY中央値 | 要求作成〜返信中央値 | 返信p95 | 返信最小〜最大 |
|---|---:|---:|---:|---:|
| 全状態返信 | 4211.5 | 18964 | 19845 | 17924〜25884 |
| PCMのみ返信 | 4220.5 | 5370 | 5843 | 4752〜6198 |

hostのencode/flushまで含む中央値は、それぞれ4220.5/4228.5μs。要求〜返信にはheader生成・操作payloadコピー・pipe送信・子の計算と返信・親の受信を含む。比較assertは含めない。通常PCM経路には毎回の全state返信を含めず、状態は子で保持する。

空の操作列なら要求は32byte。全状態返信は35816byte、通常PCM返信はheader込み1628/1630byte。初期の35784byte転送はINITだけ。PROC-START APIは3988〜4240μs、OPEN開始〜初回INIT応答確認は51609〜53434μsで、各run初回の別値。

## 返信サイズと受信区間

| mode | 明示的WAIT呼出し中央値 | stdout READ-AVAILABLE呼出し合計の中央値 |
|---|---:|---:|
| 全状態返信 | 4716 | 14126.5 |
| PCMのみ返信 | 4629 | 635.5 |

大きな返信で増える時間は、親の受信API呼出し区間で観測した。区間の中央値の和が全体中央値と一致する必要はない。READ-AVAILABLEの内部のlock・copy・待ち等を分けた測定ではない。

0.15.5の[fileReadAvailable](https://github.com/fukuyori/ForthSigma/blob/v0.15.5/src/main.zig#L1479-L1518)はbyteごとにfilePollByteを呼ぶ。managed readerではreader.read(1byte)へ入り、そのたびにlock、リング更新、SetEvent等を行う。[readerの処理](https://github.com/fukuyori/ForthSigma/blob/v0.15.5/src/host_file_reader.zig#L187-L197)を確認した。background readerは最大4KiBのburstも使うので、「OSのReadFileを毎byte呼ぶ」とは説明しない。

この実装はサイズに伴う受信区間の増加と整合するが、lock等の内部占有は未分離。Sigmaの改変や新しい性能Issueの投稿は行っていない。以前のTASK試作とはruntime・処理・計測境界が違い、倍率を直接比較しない。

## 限界と次の設計

本体への反映はしていない。CPUの次フレームと子の音源計算を重ねる構成、CPU側のFMタイマー/IRQ/status/BUSY/port読取り、停止/reset時の未完了返信、実デバイスの部分PCM受理、長時間の供給切れ、他OSは未検証。今回一致した値状態はpointer/xt・CPUのINT-LINES等を含むVM全体ではない。

次の設計対象は、メイン側に残すCPU可視の時刻・タイマー・IRQ・読取りと、子が持つ音源計算状態の分担である。子への結果待ちをI/Oごとに入れる方式と、CPU可視状態をメインで更新して操作列を子へ送る方式では、実装量と並列性が異なる。既存の音源状態を丸ごと子へ移すだけではCPU整合を保証できない。

その後、レモンがGUIの子異常時は「一時停止して通知」、headlessでは「停止後に既存保存・救出を通して異常終了」を選択した。分担・順序・停止/reset/回収と検証段階は [SIGMA_AUDIO_PROCESS_DESIGN.md](SIGMA_AUDIO_PROCESS_DESIGN.md) に記録した。SUBのBEEPとCPU命令超過により元tickが逆行し得るため、今回の単調tick試作をそのまま本体へ移さない。設計方針は確定したが、製品変更には未着手。今回の5.370msだけをアプリ高速化の実証や本体採用の根拠にしない。

証拠は`build/proc-audio-3265/`。equality-final.log、reference-final.log、binary-regression.log、bench-run1〜3.log、results.json、summary-negative.log、固定版source/を保存した。私有共有先は`FM7emu/proc-audio-3265-20261219T1715`。ROM・ゲームは含めない。
