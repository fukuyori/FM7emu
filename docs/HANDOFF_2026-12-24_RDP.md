# 引き継ぎ：Linux音声供給切れ（2026-12-24）

ロクから次の担当へ。利用者はレモン。今回は引き継ぎ作成で作業を区切る。再開指示後の最初の作業は#3853。

## 現在の結論とレモンの指示

RDPを閉じた600frame計測でも供給切れが5回発生した。RDPがなくても症状は起きる。レモンから「RDP関係なかったでしょ」「RDPが関係してると考えるのは、おかしい」と指摘された。**RDPの調査は終了し、接続・切断の追加対照は進めない。** 過去ログのSMT同時実行との相関を、供給切れの原因の確定やRDP試験を続ける根拠に使わない。

残る対象は、CPU・音声生成の処理時間が増える条件と、音声供給切れ・録音不一致。#3291、#3548は継続中。[GitHub Issue #1](https://github.com/fukuyori/FM7emu/issues/1)も作成時点でOPENを確認した。RDP単発試験の完了を、問題全体の完了としない。

## 最新の実測（#3851完了）

レモンの「RDPを閉じて測ればいい」「とじた」に従い、SSHから一般ユーザーで600frameを1回実行した。perfは追加していない。RDPの接続数は採取前後と終了後の照合で0。採取中の連続監視は行う方式ではなかった。

- gap/underrunは5/5、観測frameは85、163、222、300、396。
- CPU平均6.847505ms、GEN平均9.822912ms。CPU+GEN+FLUSH+SHOW平均17.558705msは公称予算16.637msを超え、PACE平均は0.093092ms。
- 600frame区間10.591937s。保存接続中のperfなし1-A/4-Aは処理平均15.655768/15.596308ms、gap0/1。別時刻の単発比較なので、切断の因果効果を推定した結果ではない。
- 生成PCMは479146標本、958292bytes。SHA256は`ced550527b5b0fa1f5a3e4a630d0c23035ecb37c7e35e47dd0425e8899eaf4c8`。保存基準と一致し、両CPU/RAM・音源論理状態も一致。
- 実write受理は508199標本で、生成PCMとは別の記録。左右録音とも414364標本不一致、予期しない0が3302標本、末尾欠落0。別のscalar整数比較と一致。
- 終了0、timelineと相対時間一致、全writeのior0・位置連続、349入力/16コードの前後gate、固有181入力の再hash、保存runとの共通95入力hash一致、音量64%/mute/sink保持、所有資源の回収が成功した。

詳細：[RDP切断状態の実測結果](RDP_DISCONNECTED_RESULT.md)。`tools/run-rdp-disconnected.py`の保護5条件はWindows/Linuxで成功し、実際に使用したwrapperのSHA256は`c96d69ac83387c37f1cabc58d74c8c974fb8d67145e197d0767dc60d37c1af41`。

## 再開時の作業：#3853

「RDP切断runの5供給窓とCPU・GEN費用推移を保存データで照合する」を#3291の子、依存#3851、担当ロク、進捗autoで登録した。この引き継ぎの作成中には着手していない。

1. Git状態と`tque show 3853`、下記JSON・実測結果を読む。採取や回帰試験を最初からやり直さない。
2. 保存600frameのCPU/GEN/SHOW、直前31frameの予算、累積時間、queue・受理write・録音anchorを、5供給窓について照合する。既存`single-run-comparison.json`には`underrun_events`と直前区間の資料がある。
3. frame位置と費用増加・queue減少の対応を事実として整理する。今回のrunにはperfがないため、frame単位のon-CPU、IRQ、SMT相手の活動は復元できない。推測で補わない。
4. 保存データで進められる調査を続ける。新しい採取や実装判断が必要になったら、目的・方法・必要な操作を具体化してからレモンへ説明する。RDP接続切替案は再提案しない。

## 保存先と環境

計測資料は、WindowsとLinuxで共有する非公開フォルダ内の `FM7emu/rdp-disconnected-3851-20261224` に保存した。再開時には接続先と権限を改めて確認する。

主な資料は`measurement-1/1-disconnected/child.log`、`work/build/timeline.bin`、`run-result.json`、`capture.raw`、`single-run-comparison.json`、`independent-verification.json`、`input-rehash.json`。解析スクリプトも同じ共有先にある。

元の回収archive `rdp-disconnected-3851-evidence.tar.gz`のSHA256は`f865f6c6b86e9671ab6fe37a3373cef235b7eece29c0f4067dc02688765e883e`。解析・試験込み`rdp-disconnected-3851-complete.tar.gz`は`1688c2b24b005e4073fdc17e7307c3dd2a365f5b03d90bfd4f8de34be82607cf`。両host一致を確認し、引き継ぎ作成時もWindows側complete archiveのhashを照合した。

Linuxの導入済みSigmaは計測時0.15.7、hash `10f27b3bab34c450ab40d484fc0a7183403a3b1c74e5a35e42158df59bbeb5c0`。Sigmaのbuild/installはレモンが担当する。新thread CPU時計API案は採用しない。

## Git・タスク・操作ルール

引き継ぎ作成前のHEADとorigin/mainは`bbdf6ffc3b41bae99a86036dd1793c0db91f6158`で一致。#3848（`853e8d5`）、#3849（`ef7c310`）、#3850、#3851（`bbdf6ff`）は完了。今回の引き継ぎは#3852。既存の非追跡`tools/__pycache__/`は残してある。

今回の依頼は引き継ぎ作成なので、新しいコミット・プッシュは行わず、引き継ぎ文書を作業ツリーへ保存する。次の担当は最新のGit状態と、その依頼での明示的なGit操作指示を確認する。タグ・リリースは別途指示がある場合だけ行う。

作業開始時は番号・名前・終了予定時刻を伝え、tqueの進捗はauto、更新はメインのみ。Queued follow-up inputsは使わない。ROM・媒体・生PCM・perf・cacheはGitに登録しない。音量/mute、OS、CPU配置、他process、queue/PACEを勝手に変えない。発生回数や相関を、測っていない原因の断定へ置き換えない。
