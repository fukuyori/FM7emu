# 外部コードの表示

プロジェクト本体は[MIT License](../LICENSE)（Copyright (c) 2026 fukuyori）。本体の`LICENSE`は配布rootにも同梱する。取り込んだ部分には、それぞれのライセンスと元の著作権表示を適用し、`licenses/`の通知を保持する。

## YM2203 FM・独立SSG

`src/audio/`は、指定された[fukuyori/PC8801emu](https://github.com/fukuyori/PC8801emu)のForth実装から移植した。FM中核に使われる[ymfm固定版7c14828549bcfc0fde5347aa32518eb25386d68b](https://github.com/aaronsgiles/ymfm/tree/7c14828549bcfc0fde5347aa32518eb25386d68b)はAaron GilesのBSD-3-Clause。ライセンス全文は[ymfm-BSD-3-Clause.txt](../licenses/ymfm-BSD-3-Clause.txt)、PC8801emuのMIT表示は[PC8801emu-MIT.txt](../licenses/PC8801emu-MIT.txt)。各ファイルの元ヘッダーも保持した。

FM7emu側では相対include、CPU固有定数の除去、位相境界処理、位相増分キャッシュ、無音時の出力計算省略、検証済み内部経路の呼出し削減を施した。これは参照した作業ツリーからの移植であり、その作業ツリー全体がymfm固定版と同一という意味ではない。既定のForth音源はC++版ymfmを実行時に必要としない。

`--fm-engine native`はSigmaのYMFM APIを使う。配布scriptは導入済みSigmaのSAVESYSとSDL3を使い、同実行体に付属する`LICENSE`、`THIRD_PARTY_NOTICES.md`、`SDL3-LICENSE.txt`を`licenses/Sigma/`へ同梱する。以前のForth移植元の固定版と、Sigma内のYMFM実装を同一版と断定しない。配布対象と通知一覧は[配布手順](../installer/BUILD.md)および[SOURCES.md](SOURCES.md)を参照。

FM-7のカード接続、IRQ合成、PCM混合は本プロジェクトのMIT部分。MAMEのコードは取り込んでいない。

## その他

6809移植元の表示は[cmarrin-6809-MIT.txt](../licenses/cmarrin-6809-MIT.txt)。その他の出所と検証資料は[SOURCES.md](SOURCES.md)および[PLAN.md](PLAN.md)を参照。
