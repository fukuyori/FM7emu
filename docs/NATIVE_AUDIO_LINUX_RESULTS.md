# Linux native音源の環境準備と時刻差（#3455）

2026-12-22。レモンの「すすめて」によりWindows工程からLinux工程へ移り、このタスク内で環境を準備した。macOSには接続していない。

## 固定した環境

- Linux x86_64、PATH `/usr/bin/sigma`、版表示0.15.7。SHA256 `293eff98d04afb64a9810f65bcb58d6a56e5dc8497a2a978b47f78a18a8d84fa`。
- YM2203、INPUT、PARTS32、DEADLINEの語が存在することを実行して確認。
- PipeWire 1.6.2のPulseAudio互換サービスへ接続できた。既定sinkはHDMI stereo、monitorは48kHz stereo。既定装置と音量は変更していない。
- SSH sessionはtty。GUI sessionからDISPLAY=:0、WaylandとXauthorityを読み、検査processへ渡した。既存Sigma processは開始時0件。
- 専用コピーはLinuxの `~/Dropbox/.agent/FM7emu/native-linux-20261222-1655/`。既存checkout・導入済みSigmaを変更しない。source、試験、ツール、私有FM7 ROMをここへ転送。adapter/mixerは転送元・実行用コピーのSHA256一致を確認した。ROMはGitに含めない。

## 機能検査の結果

`python3 tools/check-native-audio.py` はexit1。Forth側4/4、native側11/13ファイルは成功。本体PSG/BEEPのbase.pcmは両版96000byte全一致。

| 検査 | Linux結果 |
|---|---|
| native時刻・標本保持 | 3011合格、1失敗 |
| MED/tick0位相 | 4040合格、6348失敗 |
| bus時刻 | 両版3096行は全一致。受け入れ済みnative契約との不一致791行 |

bus列の一致を成功とは判定しない。受け入れ済みnative契約ではForthとTimer Bの初回位相が異なるため。期待値をLinuxの挙動へ合わせる変更はしていない。

FM7emuを読み込まない[最小APIプローブ](../prototypes/native-audio/runtime-phase-probe.fs)でも同じ時刻差が出た。LinuxとWindowsで今回同じレジスター列を実行し、両方exit0、期限active=true。

| 実行体 | YM2203 4MHzの初回期限 | YM2608 8MHzの初回期限 |
|---|---:|---:|
| Linux（上記SHA256） | 293760 | 587520 |
| Windows受け入れ版（D889） | 293688 | 587376 |

単位はチップクロック。WindowsのSHA256は `d8891ac47abe53fe2f3f652978db5483a15273ed1ff54f14a4c8843c291b7ad4`。Linuxの導入物がMED/tick0変更を含むかは、レモンが導入元・ビルド由来を照合する。今回の差だけでSigma現在mainの不具合とは断定しない。

[Issue #12へ最小再現と結果を報告](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7942295055)し、再取得して本文一致を確認した。Sigmaの変更・ビルド・インストールは行っていない。

## 再開手順

環境の固定は#3494、機能検査は#3495、長時間性能は#3496、受理PCMと実出力・末尾照合は#3497へ分割した。時刻契約が揃わない状態では、長時間性能・実出力の結果を受け入れ版の証拠にできないため、両測定はまだ開始していない。全回帰・保存起動の残りも、対応する実行体で#3495から続ける。

レモンから対応版は「入っている」との連絡を受領。再インストールの依頼には進まず、#3498で導入物の照合を続ける。

17:15以降に再取得した結果、通常・ログイン・対話シェルのすべてで `/usr/bin/sigma` → `/usr/lib/sigma/sigma` を使用し、上記SHA256と最小プローブの時刻差も変わらない。dpkg記録は本日13:02:45に0.15.7を導入済み。実体は静的リンクELFで、別の動的ymfmライブラリを参照する実行体ではない。実体の更新時刻は09:12:20。

許可済み参照checkout `D:\home\source\zig\forthz` の時刻変更は、tick0が `17f0f2f`（11:28:25）、MEDが `981d06a`（12:36:55）。現在のsourceと試験はWindowsの期限293688/587376を定義している。ただしファイル更新時刻だけでは、導入済みELFの元commitやビルド条件を確定できない。次はレモンからインストールに使った `.deb` の場所を受け取り、ロクがその中の実行体と導入済み実体のhash・内容を照合する。Sigmaをbuild/installする作業は含めない。

対応する実行体の時刻契約が確認できた後、同じ候補の機能検査→全回帰・保存起動→性能ABBA→実出力の順に続行する。各工程の終了予定は再開時に更新する。

私有証拠はWindowsの `build/native-audio-linux-20261222/` とLinux専用コピー。API/session記録、機能検査JSON、時刻失敗ログ、bus列、最小プローブを保存した。生ログ・ROMは公開しない。
