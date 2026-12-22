# Sigma Issue #12：FM7emuへの接続・比較計画

## 2026-12-22：Sigma共通契約の確定への回答

[Issue #12の追加質問へ回答](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7944872525)し、FM7emuとして次の2点を「確定してよい」とした。

- 同tickのTimer A満了→Timer B満了（mode/CSM/IRQを含む）→標本生成→呼出し順のWRITE/READ/INPUT。これまでの照合範囲では順序変更を求めない。実チップ内部の全順序を検証した意味ではない。
- SND-CHIP-S16LEの提示されたYM2203/YM2608混合式。FM7emuのnative候補はYM2203/PARTS32を使い、SSG平均・DC除去・既存ゲイン・本体PSG/BEEPとの混合を自分で行うため、S16LE混合比の変更を求めない。YM2608の実機音量比やPC8001emuの用途をFM7emuとして検証した意味ではない。

この回答はレモンの指示に基づく。標準音源の採用・既存回帰差・残るOS測定は別工程として保持する。

> 現行のMED・Windows出力修正版の結果は[NATIVE_AUDIO_MED.md](NATIVE_AUDIO_MED.md)を参照。以下の旧実行体の結果・未導入という記述は当時の履歴として保持する。

## 現行のタスク構成（2026-12-22）

Windows #3448と聴取#3039は完了。Linux #3455では再インストール後に時刻契約差が解消し、#3505の再検査が成功。[Linux結果](NATIVE_AUDIO_LINUX_RESULTS.md)を参照。中断した長時間性能#3496・実出力#3497は、再開指示時に新実行体で実行する。macOS #3456は独立タスクで、その実行時に環境を準備する。各OSとWindowsの直列依存は設けない。

全OSの結果から採用案をまとめる#3458も#2956直下に置き、依存#3454/#3455/#3456/#3457を維持する。Windows作業の完了と全OSの採用判断を分ける。過去のpreflightは履歴として保持し、各OSの着手時に環境を再確認する。各OSの環境準備を含む見積もりは着手時に見直す。以下の導入前記述より、この現行方針と最新tqueを優先する。

2026-12-21。レモンの「対応するタスクを検討して」に対する計画。新版Sigmaのビルドとインストールはレモンが準備中。ロクは導入された新版を#3449で受け入れ確認し、成功後にFM7emuの開発を再開する。この流れは指示済みなので追加の着手許可待ちは設けない。Sigma本体のソース変更・ビルド・インストール・配布はロクの担当へ含めない。親はtque #3448、FMカード接続#2956の配下に置く。原因調査#3070/#3291とは、改善効果の検証と原因特定を区別する。

## 確認した前提

- [Issue #12の追加対応](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7911399667)で外部INPUTとPARTS32が実装され、[YM2608追加](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7912674085)後もYM2203の契約を維持すると報告されている。現行の[日本語手引き](https://github.com/fukuyori/ForthSigma/blob/main/docs/GRAPHICS_AND_SOUND.ja.md#音源チップ)とwords_ymfm.zigも照合した。
- FM7既存カードはYM2203、入力1,228,800Hz、CPU2MHz、出力48kHz。YM2203 PARTS32は16byte/frame（FM、SSG A/B/C）。YM2608の12byte形式は今回使わない。
- 新版導入前、22:17時点のWindowsの`C:\Program Files\FORTH Sigma\sigma.exe --version`は0.15.6。語存在probeでYM2203定数・INPUT・PARTS32・DEADLINEはすべて0だった。この既存exeを別ビルドで補う計画は撤回した。新版が提供された後、そのexeの機能と版・識別子を確認する。証拠`build/native-audio-plan/api.fs`。
- `MAIN-RUN-TO`は`FM-CARD-NEXT`でCPU実行を区切り、割込み状態を更新する。frame末尾で音だけ生成する置換ではこの接続を満たさない。
- playerのreset、設定画面、テープ高速化、cleanupに音声デバイスのclose/openがある。guest音源のresetと装置の停止・再開を分ける必要がある。
- `scripts/`には現状test.ps1がある。[version checklist](version-update-checklist.md)を作成した。リリースbuild/インストーラー作成スクリプトは、採用後に製品entry・配置を確定して実装する。今回リリースやパッケージは作らない。

## 今回の範囲

私有コピーでFMカードのFM/SSGだけをnativeへ接続する。本体PSG/BEEP、既存のSSG平均化・DC除去・ゲイン、48kHz、queue閾値、OSとシステム音量を保つ。既存Forth版を比較基準に残す。YM2608、標準音源の切替、製品CLI変更、タグ/リリースはこの比較段階へ含めない。

## 実作業と依存

目安は約3〜4時間（新版待ち時間を含めない）。各実作業は30分未満に分けた。提供された新版で必要APIを使えない場合は、ログ・対応方法・時期の案を示してレモンへ判断を求める。開始日時・終了予定は着手時に決め、進捗はautoを使用する。

| ID | 作業 | 目安 | 依存 |
|---|---|---|---|
| #3449 | レモンが導入する新版の受け入れ・比較条件固定 | 15分 | レモンによる新版導入完了後 |
| #3450 | 私有adapterのbus・時刻・IRQ・ジョイスティック接続 | 25分 | 3449 |
| #3451 | [P] PARTS32取得・既存PSG/BEEPとの混合 | 25分 | 3449 |
| #3452 | 自作列の時刻・I/O・IRQ・PCM差分検査 | 25分 | 3450、3451 |
| #3453 | 私有本体接続、寿命・reset/reopen・SAVESYS起動・全回帰 | 25分 | 3452 |
| #3454 | Windowsの本体込み直列対照・実出力 | 25分 | 3453 |
| #3455 | Linuxの環境準備・本体込み比較・実出力 | 着手時に見直す | なし |
| #3456 | macOSの環境準備・本体接続・性能・音声再開 | 着手時に見直す | なし |
| #3457 | [P] 時刻・所有権・比較証拠の独立レビュー | 15分 | 3453 |
| #3458 | 結果比較と採用・選択式・継続調査の案をまとめる | 15分 | 3454〜3457 |

#3450と#3451は別ファイルを担当して並行できる。#3457は保存データとsourceの読取を担当し、性能測定ホストへ追加processを起動しない。子担当はtque参照のみ、更新・完了はメインが行う。性能測定中は同じホストで追加試験やsource編集を行わない。

## 接続時に守る契約

CPU→chipは絶対時刻を整数比で変換し、chip deadline→CPUは切上げ変換して期限を飛び越えない。READ/WRITE/INPUT前の同期、BUSY、Timer A/B、CSM、IRQ、prescale変更と同tick順序を比較する。将来のguestレジスター操作を見越して生成しない。

ジョイスティックのPB方向・出力ラッチと端子選択はForth側が担当し、PA読出し時刻の外部入力をnativeへ渡す。PARTS32の容量と取得件数はframe単位で扱い、部分進行・容量0/1/3・0進行・FIFO回収と再開を検査する。

音源の初期化、失敗・終了時の破棄、ABORT後の残存と二重破棄を扱う。音声装置close/open・pause/rebaseでguest音源をresetしない。FM7emuのSAVESYS検証には提供されたSigmaを使用し、Sigma本体はビルドしない。SAVESYS起動後はchipを再生成し、保存されたハンドル変数を置き換える。CPU/RAM・callback・host pointerを音源codecで保存した扱いにはしない。

## 判定方法

- 同じnative backendの同じ操作列は、一括/不規則分割/容量不足再開で連結PCM全byte、時刻・観測可能状態が一致すること。1秒で48,000標本を検査する。
- Forth/native間は、時刻・IRQ・BUSY・期限・I/O・標本数を個別に判定する。波形/音量差はMIN fidelity・変換・混合の差と対応付ける。異なるbackendへ無条件のPCM bit一致を要求せず、既存35784byte codecも流用しない。
- 各OSでForth/nativeの同じ負荷をABBA各18000frameで直列対照する。生成単独とCPU/表示/PCM送信を含む全体を分け、elapsed・CPU・frame分布・queue-gap・underrun・送信落ちを保存する。追加監視は両条件共通にする。
- queue-gap、消費側underrun、受理PCMと実出力の無音、実聴取を同一視しない。実聴取・カード切替は既存#3039へ集約し、過去の音量比較や普段の利用報告を再び条件にしない。
- Windows結果をLinux/macOSへ代用しない。各OSの独立タスクに着手した時点で環境を準備し、その環境で確認する。
- 数値の根拠がない波形許容差や性能余裕を実装へ埋め込まない。実測と差の理由をそろえ、#3458で標準切替・選択式・継続調査の選択肢をレモンへ示す。

## 既存案と採用後

#3434/#3435は従来Forthの検査削減案として残し、今回のnative比較と混ぜない。#3430の追加再現採取も選択なしに開始しない。親#3291/#3070の原因特定をnative化だけで完了にしない。

採用後の実作業は、標準/選択式とfeature無効時の動作、CLI/実help/manual、3OS製品回帰、SAVESYS単独起動、release-buildとInno Setup作成スクリプト、`-Sign`/`CODESIGN_CERT`による実行体・installer・uninstaller署名、`docs/version-update-checklist.md`を具体化する。バージョン値はレモンの指定なしに決めない。タグと公開releaseは別の明示指示で扱う。

2026-12-22のレモンの指示で、各タスクの検証後のコミット・プッシュは許可済み。remote一致を確認してtqueへ記録する。タグ・リリースは別の明示指示で扱う。生PCM・state・ROM・ゲームはGitへ含めず、私有共有先Dropbox/.agentを使う。
