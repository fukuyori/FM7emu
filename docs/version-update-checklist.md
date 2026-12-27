# バージョン更新時の確認対象

製品バージョンは利用者が配布作成時に`-Version`で指定する。既定値やVERSIONファイルは設けていない。スクリプトの動作確認に使った`0.0.0`は検証用で、製品版番号として採用した値ではない。SigmaのバージョンとFM7emuの製品バージョンを混同しない。

| ファイル・対象 | 更新時の扱い |
|---|---|
| `README.md` | 必要なSigma版、起動方法、製品として提供する機能の説明を確認する |
| `LICENSE` | 本体のMIT許諾と著作権表示（Copyright (c) 2026 fukuyori）を保持し、配布rootへ全文同梱する。第三者の通知と分け、版更新だけで年を自動変更しない |
| `docs/SIGMA_NATIVE_AUDIO_PLAN.md` | native採用方式と必要APIを採用後の実装に合わせる |
| `docs/NATIVE_AUDIO_SELECTION.md`、`docs/NATIVE_AUDIO_PRODUCT_RESULTS.md`、`docs/PLATFORM_TESTS.md` | 製品の起動条件とOS別の結果・検査範囲を揃える。必要APIの有無を版番号だけで判定しない |
| `docs/SOURCES.md`、`docs/THIRD_PARTY_NOTICES.md`、`licenses/` | 移植元・同梱runtime・native音源の出所と通知を確認する。通知を削除せず、配布scriptの明示リストとの一致を確認する |
| `docs/HANDOFF.md` | 採用・検証結果と実際のcommitを引き継ぐ |
| `src/player.fs`、`src/product-entry.fs` | 選択引数・実help・単体実行体の入口を確認する。音源の既定はForth |
| `scripts/release-build.ps1` | 必須の`-Version`をPE情報・manifest・出力名に渡す。PATH上Sigmaを使用し、その版とhashを記録する |
| `scripts/7032-layout.ps1`、`scripts/7032-hashes.json`、`licenses/7032AltROMs/` | 7032 Alternative ROMsの版を確認する。更新時は上流の `SHA256SUMS`、機種別の配置名、著作権表示と漢字フォントを含む3文書の原文を照合する |
| `docs/ROMS.md`、`src/rom.fs` | 代替ROMのCRC32と許可値、配布版とソース版の既定フォルダー、`--roms` による切り替えを確認する |
| `scripts/SetProductVersion.cs` | FileVersion/ProductVersionの文字列・固定数値を揃える。SAVESYSの辞書bytesを保持し、変更後のbase長をfooterへ反映する。署名前だけ使用する |
| `scripts/build-installer.ps1`、`installer/FM7emu.iss` | manifestと指定版の一致、setup版情報、出力名を揃える。`-Sign`でアプリ・installer・uninstallerを署名する |
| `scripts/sign-artifact.ps1` | CODESIGN_CERT、SHA256、任意のtimestamp指定、署名検証を確認する。署名後のアプリ起動検査も通す |
| `installer/BUILD.md`、`installer/INSTALL-NOTES.txt`、`docs/NATIVE_AUDIO_SELECTION.md` | 実際の配置・起動条件・署名手順・対応範囲を揃える。ROMは許可した7032代替ROMだけを同梱する |
| タグ・リリース説明 | 別途指示を受けた時だけ作成し、実際のGit・build状態を確認する |

生成物の`build-manifest.json`（version、Sigma版・hash、signed、同梱30ファイルのhash）、`FM7emu.exe`とsetupのFileVersion/ProductVersionは、同じ`-Version`で生成して照合する。内訳は本体の`LICENSE`を含む従来の12点、FM-7用ROM 5点、FM77AV20EX用ROM 10点、7032のライセンス文書3点。これらは生成対象であり手編集しない。出力先は既存成果物を上書きしない新しいディレクトリを指定する。過去の検査記録は当時の構成のまま保持する。

検証文書内の過去のSigma版・SHA256は測定条件なので、新しい版へ一括置換しない。機種付属ROM・ゲーム・私有収録データは配布対象に含めない。代替ROMを含むすべてのROMをGit管理外に保つ。
