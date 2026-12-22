# 再開用引き継ぎ：Sigma新版受け入れ後のFM7音源開発

> 2026-12-22更新：以下は導入前の履歴。現在の構成は[計画の現行方針](SIGMA_NATIVE_AUDIO_PLAN.md)と[最新引き継ぎ](HANDOFF.md)を優先する。Linux #3455、macOS #3456は#2956直下の独立した未着手タスクで、環境準備は各タスクを実行するときに行う。現在はWindowsの確認を進める。

**2026-12-22追記**：WindowsのSigma 0.15.7有効化後、受け入れ・私有接続・比較を実施した。
現在の結果と残件は[NATIVE_AUDIO_COMPARISON.md](NATIVE_AUDIO_COMPARISON.md)を優先する。
標準切替と各OSでの受け入れ完了は未決定。今回のコミット・プッシュ指示はなく、以下の旧許可記述を適用しない。

2026-12-21 22時台。担当はロク、利用者はレモン。作業場所は`D:\home\source\forth\FM7emu`、PowerShell。この文書を過去の引き継ぎ・計画の着手条件より優先する。

## 最後に決まった分担と再開条件

**新版Sigmaのビルドとインストールはレモンが準備している。ロクは、導入された新版を#3449で受け入れ確認し、成功後にFM7emuの開発を再開する。** この流れはレモンから指示済みなので、改めて同じ着手許可を求めない。現在は新版の導入後に受け入れを始める段階で、今回の依頼は引き継ぎ作成まで。

Sigma本体のソース変更・ビルド・インストール・配布をロクの担当へ含めない。以前の計画に入れた「専用Sigma実行体の確保／必要ならビルド」は撤回し、tqueと計画書を修正した。今回Sigmaについて行った操作は、既存exeの版と語の存在の確認である。

## まず行う作業：#3449

1. レモンが導入した新版のexeパス・版・識別情報を記録する。版番号は推測で指定しない。現在のGitとtque、Issue #12の最新API契約も読み直す。
2. 新版で、YM2203生成・破棄、INPUT、PARTS32、RUN、READ/WRITE、TIME/STATE/DEADLINEを小さな自作列で動作検査する。版番号だけでAPI利用可否を判定しない。
3. Windows/Linux/macOSで使う提供済み実行体・実行方法と比較条件を固定し、runtime/include・FM7 source・ROM・診断のhash、環境とログを私有共有先へ保存する。Sigma側の準備は代行しない。
4. API不足や動作差が出たら、失敗箇所のログ、対応方法と時期の案をそろえてレモンへ判断を求める。推測でAPIを補ったり、Sigma側を独断で変更したりしない。
5. 受け入れ成功後は#3450/#3451へ進む。各タスク開始時に番号・名前・終了予定を知らせ、進捗はautoのまま扱う。

**受け入れ前の記録**：22:17時点の`C:\Program Files\FORTH Sigma\sigma.exe`は0.15.6で、YM2203定数・INPUT・PARTS32・DEADLINEの語存在結果はすべて0だった。これは新版導入前の記録であり、新版の状態として流用しない。probeは`build/native-audio-plan/api.fs`、出力は`handoff-api-result.txt`。

## タスク構成

親#3448は#2956（FM音源カード接続）の配下。新版の準備時間を除き約3〜4時間の見積もり。各子は30分未満に分割済み。tqueの登録・依存・担当を再取得し、全タスクが開始前、進捗autoであることを確認した。

| ID | 作業 | 依存 |
|---|---|---|
| #3449 | レモンが導入する新版の受け入れ・比較条件固定 | 新版導入後 |
| #3450 | 私有adapter：bus・時刻・IRQ・ジョイスティック | 3449 |
| #3451 | [P] PARTS32取得・本体PSG/BEEPとの混合 | 3449 |
| #3452 | 自作列のI/O・時刻・IRQ・PCM差分 | 3450、3451 |
| #3453 | 私有本体接続・寿命・再開・SAVESYS起動・全回帰 | 3452 |
| #3454 | Windowsの本体込み性能・実出力 | 3453 |
| #3455 | Linuxの本体込み性能・実出力 | 3454 |
| #3456 | macOSの本体接続・性能・音声再開 | 3455 |
| #3457 | [P] 時刻・所有権・比較証拠の独立レビュー | 3453 |
| #3458 | 比較結果から標準採用・選択式・継続調査を提案 | 3454〜3457 |

#3450/#3451は担当ファイルを分けて並行できる。#3457は保存ログとsourceを読み、計測ホストで追加processを起動しない。サブ担当はtque参照と結果報告のみ、更新・進捗変更・完了はメインが行う。性能対照は各OSの同じ負荷・監視条件で直列実行する。

詳細は[SIGMA_NATIVE_AUDIO_PLAN.md](SIGMA_NATIVE_AUDIO_PLAN.md)。実聴取・カード切替は既存#3039へ集約し、以前了承された音量比較や普段の利用状況の報告を再び開始条件にしない。

## 範囲と技術上の要点

- 今回はFM7emuの既存カードYM2203を接続する。Sigmaで追加されたYM2608をFM7emuへ追加する計画ではない。入力1,228,800Hz、CPU2MHz、出力48kHz。YM2203 PARTS32は16byte/frame（FM、SSG A/B/C）。YM2608の12byte配置と混同しない。
- 本体PSG/BEEPは既存経路を保ち、カードSSGの平均化・DC除去・ゲインと従来の音量バランスを比較基準にする。native化で同じ音量になると断定しない。差の理由を調べ、変更が必要ならレモンに判断を求める。
- `src/machine.fs`のMAIN-RUN-TOは次のFMタイマー期限でCPU実行を区切る。frame末尾の音生成だけを置き換えない。CPU→chipは絶対時刻の整数比、deadline→CPUは切上げを用い、同tickのI/O、BUSY、Timer A/B、CSM、IRQを比較する。
- PA入力のジョイスティック値とPBの方向・出力ラッチ・端子選択はForth側で扱う。音声装置のclose/open・pause/rebaseとguest音源resetを区別する。
- SAVESYSは提供されたSigmaでFM7emuを検証する。起動後にchipを再生成し保存ハンドルを置き換える。Sigma本体のビルドは含めない。
- 同じnative backendの一括／分割／容量不足再開は連結PCM全byteと観測状態を一致させる。Forth/native間は時刻・I/O・IRQ・標本数と、合成方式・混合による波形差を別に評価する。既存35784byteのForth音源codecはnativeへ流用しない。
- 標準音源への切替、波形・音量差の許容、選択式への変更は#3458の比較結果からレモンが判断する。OS設定・システム音量・queue閾値は変えない。

主な接続箇所は`src/fm-card.fs`、`src/synth.fs`、`src/psg.fs`、`src/beep.fs`、`src/machine.fs`、`src/fm7.fs`、`src/host-joystick.fs`、`src/player.fs`、`src/audio.fs`。

## Issue #12の到達点

- [外部入力と成分出力の実装報告](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7911399667)：`7cc337b`、文書`2df5271`。INPUTとPARTS32を追加。
- [FM7側からの要望](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7910800731)と[返信した比較方針](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7911494447)は投稿を再取得して一致確認済み。
- 22:17に読んだ[最新報告](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7912674085)はYM2608追加（`844db6e`、`4edf941`、例`28df7ca`）。全15語、YM2203のAPI・PCMは保持との報告。Sigma側の3OS試験・実再生報告を、FM7emuの受け入れ結果へ代用しない。

## 完了した作業と残す課題

- 標準2D WRITE TRACKは`d4e073e`で送信済み。全52試験、Hydlide II/Wizardry各80track FORMAT、保存・再読込等の証拠は[当日の履歴](HANDOFF_2026-12-21.md)。#3308 Wizardry master判定は別課題として保持する。
- #3388の有限リング18000frame×4はgap/underrun/lost全0。GEN平均9.402944ms、FLUSH平均0.005293ms。過去の供給切れ原因をこの結果だけで確定しない。[TAIL_RING.md](TAIL_RING.md)。
- #3389の私有固定state比較は、呼出し2.129009%減、全process CPU1.825812%減。PCM/state一致・774条件・MARK3例外・到達確認、独立計算一致。[FIXED_SYNTH_BENCH.md](FIXED_SYNTH_BENCH.md)、`b26745a`。
- 旧Forth削減案#3434/#3435と追加採取#3430は別候補のまま。native比較へ混ぜず、勝手に並行開始しない。音声供給切れの原因調査#3070/#3291をnative化だけで完了にしない。

## Git・証拠・運用

作成前のbranchはmain、HEADとremote mainは`da9706d4322ce045931f3f2d8ef7f772aedf4470`で一致。追跡ファイルの差分はなく、既存の未追跡`tools/__pycache__/`だけがあった。削除・stageしない。引き継ぎ文書の送信結果はtque #3448へ追記する。

私有証拠は`build/native-audio-plan/`、`build/tail-bench-3389/`、`build/tail-ring-3391/`。共有先はWindows `C:\Users\n_fuk\Dropbox\.agent`、Linux/macOS `~/Dropbox/.agent`。過去のLinux診断先は`/home/fuk/Dropbox/.agent/FM7emu/`、接続先は`fuk@192.168.12.12`だった。再開時は接続とGitを読み直し、既存checkoutを無断更新/resetしない。

各実作業の検証後のcommit/pushは許可済み。remote一致を確認しtqueへ記録する。タグ/公開releaseは別指示。ROM・ゲーム・生PCM・stateはGitへ入れない。ユーザーへ質問が必要な場面では課題・選択肢・説明・推奨をそろえ、Queued follow-up inputsを使わない。確認できない点を状態ラベルだけで閉じず、方法・時期・判断事項と実作業を登録する。

採用後の配布整備には、FM7emuのrelease-buildとInno Setup作成script、`-Sign`/`CODESIGN_CERT`で実行体・installer・uninstaller署名、`docs/version-update-checklist.md`を含める。Sigma本体のbuild/installとは別の担当範囲である。
