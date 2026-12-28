# 資料とライセンス

## FM音源カードの接続（#3033、2026-12-18）

[YSの実物調査記事](https://ysflight.in.coocan.jp/FM/fm7_ym2203/e.html)と[再作成回路図](https://ysflight.in.coocan.jp/FM/fm7_ym2203/FM7_YM2203C_Schematic.pdf)を照合した。メーカー原図ではない。M9Aの2分周から1.2288MHz、未結線デコーダー出力からFD15/FD17読取FF・FD17書込無視、EIRQ配線からFD02のFDCマスクと独立したIRQを実装する。[KtJのジョイスティック手順](https://ktjdragon.com/nb/misc/atari_fm7)でFD15=3/2/9とFD16、YM I/Oの実用手順を照合した。FM77AVのFD17状態ポートやクロックを外付けカードの仕様へ転用しない。

音源中核は許可されたPC8801emuのForth版を移植した。由来・固定版・通知は[THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。接続・自動試験と実機音色比較の範囲を[FM_SOUND.md](FM_SOUND.md)で区別する。

## native選択式と配布時の通知（2026-12-23照合）

Forth音源を既定とし、`--fm-engine native`ではSigmaが提供するYM2203 APIを使用する。FM7emuへSigma本体やC++版ymfmのソースを取り込む方式ではない。必要APIと既知互換差は[音源の選択](NATIVE_AUDIO_SELECTION.md)、3OSの最終結果は[製品検査](NATIVE_AUDIO_PRODUCT_RESULTS.md)を参照する。実機音色・物理スピーカー・A/V同期との一致を、このデジタル出力検査から断定しない。

## Windows配布物と7032代替ROM（2026-12-28）

`build-manifest.json` に記録する30ファイルのうち、12点はアプリ、SDL3.dll、2つのTcl資源、導入説明、本体の`LICENSE`と以下の通知。残り18点は7032の代替ROMとライセンス文書である。マニフェスト自体はこの30点に含まない。

本体の[MIT License](../LICENSE)（Copyright (c) 2026 fukuyori）は配布先の直下へ複製する。`licenses/cmarrin-6809-MIT.txt`、`PC8801emu-MIT.txt`、`ymfm-BSD-3-Clause.txt`は本リポジトリから、`licenses/Sigma/LICENSE`、`SDL3-LICENSE.txt`、`THIRD_PARTY_NOTICES.md`は使用するSigmaの導入先から複製する。

7032 Alternative ROMs v1.0.13の `docs/SETUP.md` §2.5・§4 と `docs/LEGAL.md` §1・§9・§10 を参照。配布時に[配置一覧](../scripts/7032-layout.ps1)と[SHA256](../scripts/7032-hashes.json)に従い、10種類の代替ROMをFM-7用に5点、FM77AV20EX用に10点配置する。AV20EXの起動には7032の `src/initiate/initiate.s` と `avboot.s` で確認したブートRAMの書き込み許可、イニシエータ解除、ディスク待機の手順を利用した。[ライセンス文書3点](THIRD_PARTY_NOTICES.md)は漢字ROMに使われる第三者の字形の説明も含めて保持する。

機種付属ROM・ゲーム・媒体、GPLのCPU検証資料とアセンブラー、NAudioによる私有収録診断は配布物に含めない。Tcl/Tk本体も同梱せず、導入はSigmaの案内に従う。配布条件と署名手順は[配布手順](../installer/BUILD.md)を参照する。

## 一次資料

[SS] 富士通『FM-7 ユーザーズマニュアル システム仕様』(1982 年 10 月)のスキャン。 https://archive.org/details/FM7SystemSpecifications

ページ画像を直接読んで確かめた。OCR のテキストは日本語の部分が崩れていて使えない。ページ番号はマニュアルの頁番号である。PDF の頁番号に直すと、第 1 章はマニュアル頁 +14、第 2 章の 2-n は PDF の 88+n になる。

## 補助資料

一次資料に記載が無いか、食い違うときだけ使う。

| 略号 | 資料 |
|---|---|
| [DC] | Data Crystal, "User:Trap15/fm7sub". https://datacrystal.tcrf.net/wiki/User:Trap15/fm7sub |
| [CA] | ChibiAkumas, "6809 Assembly programming for the Fujitsu FM-7". https://chibiakumas.com/6809/fm7.php |
| [MAME] | MAME `src/mame/fujitsu/fm7.cpp`, `fm7_v.cpp`。動作の事実を確かめるためだけに読み、コードは取り込まない。 https://github.com/mamedev/mame |
| [D88] | D88 形式の説明。 https://pc98.org/project/doc/d88.html |
| [YS] | ysflight, FM-7 の YM2203 カードとディスク BIOS の記事。 https://ysflight.in.coocan.jp/FM/fm7_ym2203/e.html 、 https://ysflight.in.coocan.jp/FM/RS232CDiskBios_e.html |
| [7032] | 7032 Alternative ROMs の `docs/BUILD.md` とソースの I/O 定義。配布対象とライセンスは上記の「Windows配布物と7032代替ROM」を参照 |
| [T77] | XM7関連ツールの `t772wav.cpp`。16バイトヘッダー、極性と15ビット長、9µs単位の事実だけを参照。https://github.com/yas-sim/xm7-related-tools/blob/main/t772wav/t772wav.cpp |
| [YS-VRAM] | 77AVEMUのCPU側VRAMアドレス変換。通常640×200では色平面を保ってオフセット加算・16KiB内折返し。事実だけを参照。https://github.com/captainys/77AVEMU/blob/master/src/fm77av/crtc/fm77avcrtc.h |

## 確かめた事実

### クロック [SS p.1-24]

- メインとサブは、どちらも 8.0 MHz の入力で 2 MHz で動く。
- 背面のディップスイッチで低速(メイン 1.2 MHz、サブ 1.0 MHz。FM-8 互換)にできる。メインとサブは同時に切り替わり、ソフトウェアからは切り替えられない。
- 状態は $FD00 の読み出しの bit0 で分かる(0 が 1.2 MHz、1 が 2 MHz)。

### メインの I/O [SS p.1-8〜1-10, p.1-28, p.1-29, p.1-46, p.1-47]

| 番地 | R/W | 内容 |
|---|---|---|
| $FD00 | R | bit7 キーデータ D8、bit0 クロック |
| $FD00 | W | bit1 カセットのリレー、bit0 カセット出力、bit7/6 プリンター |
| $FD01 | R | キーデータ D7〜D0。読むとキー割り込みの要求が解ける |
| $FD02 | R | bit7 カセット入力、bit5〜0 プリンターの状態 |
| $FD02 | W | IRQ のマスク(1 で許可)。bit2 タイマー、bit1 プリンター、bit0 キー。電源投入時は $00 |
| $FD03 | R | IRQ の要因(0 であり)。bit3 拡張、bit2 タイマー、bit1 プリンター、bit0 キー |
| $FD03 | W | ブザー。bit7 連続、bit6 単発、bit0 スピーカー(0 で ON)。bit7/6 の読み取りはスキャンの解像度が低く、ほぼ確実という程度 |
| $FD04 | R | FIRQ の要因(0 であり)。bit1 BREAK キー、bit0 ATTENTION |
| $FD05 | R | bit7 サブの BUSY(1 でビジー)、bit0 拡張の検出 |
| $FD05 | W | bit7 サブの HALT、bit6 CANCEL(サブへの IRQ)、bit0 Z80 への切り替え |
| $FD0D | W | PSG のコマンド(下位 2 ビット) |
| $FD0E | R/W | PSG のデータ |
| $FD0F | R/W | 読み出しで ROM、書き込みで RAM |
| $FD18〜$FD1D | R/W | FDC のステータス / コマンド、トラック、セクター、データ、ヘッド、ドライブ |
| $FD1F | R | bit7 DRQ、bit6 IRQ |
| $FD20 / $FD21 | W | 漢字ROMの16ビット行アドレスの上位 / 下位 |
| $FD22 / $FD23 | R | 指定行の左 / 右8ドット。ROM内のバイト位置は行アドレス×2 / ×2+1 |
| $FD37 | W | マルチページ。bit6〜4 表示の禁止(G/R/B)、bit2〜0 書き込みの禁止(G/R/B)。禁止したプレーンを読むと $FF |
| $FD38〜$FD3F | R/W | デジタルパレット8本。[XM7](https://github.com/cjo666/XM7-English/blob/54aba345a08da61a01866661ebc93ee3d9df5953/VM/ttlpalet.c#L50-L120)を参考に下位4ビットを保持し、読み出し時は上位4ビットを1にする。表示はbit2 G、bit1 R、bit0 B。初期値は色番号に8を加えた値 |

漢字ROMポートは、7032AltROMs `src/7tbasic3/common/7t_deffn.inc` の説明と[MAMEのFM-7ポート説明](https://github.com/mamedev/mame/blob/master/src/mame/fujitsu/fm7.cpp#L1045-L1096)で追加照合した。128KiBを16ビットの行アドレスで参照し、左右を読んでもアドレスを加算しない。FM7emuでは任意のROMファイルを読み、リセットでラッチを0に戻す。MAMEのコードは取り込んでいない。

カセット読込は2026-12-18の追加承認で接続した。FD00書込みbit1のモーターとFD02読込みbit7を使う。T77の時間は[T77]に従い1単位9µs＝メインCPU18サイクルとする。[MAME]の`src/lib/formats/fm7_cas.cpp`は同じビット構成だが時間を110250Hzで扱うため、その数値は採用していない。未挿入・停止時の入力highは[MAME]のポート処理と照合した。コードは転用せず、プリンター側の下位7ビットは従来のFFを保持する。仕様差と検証手順は[TAPES.md](TAPES.md)を参照。

### PSG [SS p.1-47, p.1-49〜1-51]

- AY-3-8913 型。レジスターの選択は、番号を $FD0E に書き、$FD0D に $03、続けて $00 を書く。書き込みは、データを $FD0E に書き、$FD0D に $02、続けて $00 を書く。読み出しは、$FD0D に $01 を書いて $FD0E を読み、$FD0D に $00 を書く。
- 仕様書 1.13.8 は $FD0D と $FD0E を逆に書いている。1.13.2 の表と [CA] から、誤植と判断した。
- 入力クロック1228800Hzは、仕様書の式「f = 76800 / D」とGIメーカー資料の16分周から導出した。公開回路図の4.9152MHz÷4とPSG pin20接続も整合する。測定公差を確認した結果とは区別する。[照合結果](HARDWARE_REVIEW.md)。

### 割り込み [SS p.1-18〜1-21, p.1-28]

| CPU | 線 | 要因 |
|---|---|---|
| メイン | IRQ | キー、プリンター、タイマー(2.03 ms ごと)、拡張(FDC など) |
| メイン | FIRQ | サブからの ATTENTION、BREAK キー |
| サブ | FIRQ | キーボード |
| サブ | IRQ | メインからの CANCEL |
| サブ | NMI | タイマー(周期は [MAME] で 20 ms。HALT 中は起きない) |

- キーの割り込みは、電源投入時はサブの FIRQ に入る。メインの $FD02 bit0 を 1 にすると、メインの IRQ に切り替わる。
- 仕様書は、ATTENTION を p.1-51 で「メインへの IRQ」と書き、$FD04 の表と p.1-28 では FIRQ としている。表と [MAME] に合わせて FIRQ とする。
- サブのNMIとCANCELはp1-18/p1-19の図が食い違うが、I/O 1983年4月号の回路図p287/p289で20ms出力からNMIへの接続を照合した。現行のタイマーNMI・CANCEL IRQを維持する。[照合結果](HARDWARE_REVIEW.md)。
- メインには VSYNC の割り込みも NMI の要因も無い。

### サブの I/O [DC] [CA] [MAME]

仕様書には、サブの I/O の表が無い。

| 番地 | R/W | 内容 |
|---|---|---|
| $D400 | R | キーデータ bit8(bit7 に出る) |
| $D401 | R | キーデータ bit0〜7。読むとキー割り込みの要求が解ける([SS p.1-28]) |
| $D402 | R | CANCEL の応答。サブの IRQ を解く |
| $D403 | R | ブザーを 1 回鳴らす |
| $D404 | R | メインへ ATTENTION を出す |
| $D408 | R/W | 読み出しで表示 ON、書き込みで OFF |
| $D409 | R/W | 読み出しで VRAM のアクセスを許可、書き込みで禁止 |
| $D40A | R/W | 読み出しで BUSY を解き、書き込みで BUSY にする。リセット時は BUSY |
| $D40D | R/W | 読み出しで INS の LED を点け、書き込みで消す |
| $D40E / $D40F | W | VRAM オフセットの上位(下位 6 ビット)と下位(上位 3 ビット)。32 バイト単位、各プレーンの 16 KB の中で折り返す |

- サブI/OはD400～D7FF内で下位4ビットにより選択する。I/O 1983年4月号回路図p290でSAB4～9をレジスター選択に使わないことを照合し、従来[DC]参照だった16バイトミラーの根拠を補強した。[照合結果](HARDWARE_REVIEW.md)。
- VSYNC と HSYNC の状態のビットは無い。

### 表示 [SS p.1-23, p.1-25, p.1-34〜1-36]

- 水平 15.75 kHz(16.128 MHz / 1024、1 ラインは 63.49 µs)。垂直 60.1145 Hz(262 ライン。うち表示は 200 ライン)。
- VRAM は B が $0000、R が $4000、G が $8000。1 バイトが 8 ドットで、最上位ビットが左([MAME])。

VRAMオフセットは、CPU側の読書きと表示側に共通して適用する。CPU側は色平面を維持し、`(平面内アドレス + オフセット) & 3FFF`で各16KiB内を折り返す。[MAME]の`fm7_v.cpp`と[YS-VRAM]で照合し、FM7 Demoの診断で従来のCPU側変換欠落が表示乱れに影響することを確認した。このCPU側仕様を一次資料の確認済み項目として扱ってはいない。参照コードは転用していない。

FM7emuでは連続部分を直接RAMへ割り当て、32バイト単位のオフセットにより256バイトのCPUページ内で折り返すページだけをI/O経由にする。D40E/Fの値が変わると再マッピングする。ゲートとMULTIPAGEのアクセス禁止・表示禁止はそれぞれ維持する。新しい境界試験は`tests/video-scroll.fs`。
- 色番号は G×4 + R×2 + B。

### キーボード [SS p.1-4, p.1-21, p.1-28〜1-34]

- 98 キー。MB88401 がスキャンして 9 ビットのキーコードにする。
- PF キー以外はオートリピートする(0.7 秒後から 0.07 秒間隔)。
- キーを離したときのコードは、仕様書に記載が無い。[MAME] では、FM-7 は押したときだけコードを送る。
- 特殊キーのコード: $05 EL、$08 BS、$09 TAB、$0B HOME、$0C CLS、$0D リターン、$11 DUP、$12 INS、$1B ESC、$1C →、$1D ←、$1E ↑、$1F ↓、$7F DEL。PF1〜PF10 は bit8 が 1 の $01〜$0A。CTRL は表示文字のコードから $40 を引いた値。
- BREAK はコードを持たない。メインの FIRQ に直結し、$FD04 bit1 に出る。
- 配列とGRAPH・カナの文字コードはp.1-29〜1-34の図と表を画像として照合した。確認した項目と変換の対応は `KEYBOARD.md` を参照。

### ディスク [SS p.1-5, p.1-9, p.1-73, p.1-74], [D88], [YS]

- FDC はオプションのカード。MB22407内蔵カードはFD02 bit4の許可によってメインIRQの拡張要因(FD03 bit3)になる。MB22603外付けカードとの違いと根拠は[FDC_REVIEW.md](FDC_REVIEW.md)。
- $FD1C は bit0 が面の選択。$FD1D は bit0〜1 がドライブ番号、bit7 がモーター([MAME]。極性は要確認)。
- 1 セクター 256 バイト、1 トラック 16 セクター。起動はトラック 0、面 0、セクター 1 を $0100 に読む([YS])。
- D77 は D88 と同じ形式である(拡張子と対象機種だけが違う)。ヘッダーは $2B0 バイトで、$20 からトラックのオフセット表(4 バイト × 164)。各セクターは 16 バイトのヘッダー(C、H、R、N、セクター数、密度、削除マーク、ステータス、データ長)を持つ。

### ジョイスティック [SS p.1-47], [YS], [CA]

- AY-3-8913にはI/Oポートがないことを[GIメーカー資料p5-19](https://www.synfo.nl/datasheets/AY-3-8910.pdf#page=2)で確認した。本体PSG経由ではジョイスティックを読めない。
- FM 音源カードは YM2203C と MSX 形式のジョイスティック端子 2 つを持ち、ジョイスティックは YM2203C の I/O ポートで読む([YS])。
- アクセスは $FD15(コマンド)と $FD16(データ)。R15 でスティックを選び、R14 を読む。#3074でYS外付けカードの配線とKtJの操作手順を照合し、PA0～5のアクティブLow入力、PB6の端子選択、PB4/5のcommon、PB0～3のボタン強制Lowを確認した。詳細[KEYBOARD.md](KEYBOARD.md)。メーカー原図・実機測定とは区別する。

## 未確認の事項

- ブザーの周波数と単発時間の一次資料による裏付け、FD03 bit0の極性の資料間の相違。
- $FD1C と $FD1D のビットの仕様書による裏付け、2D ドライブのトラック数。
- FM 音源カードのジョイスティックの読み方(一次資料)。

## 段階2で確認したメモリーと起動(2026-12-16)

- 現行のメイン実装は`$FE00～$FFDF`をブートROM、`$FFE0～$FFEF`をBIOSワークRAM、`$FFF0～$FFFF`をベクターRAMとする。[MAME]と[7032]を参照していたが、追加調査#3023ではFFFE/FFFFが書込後もFE00固定という他者実機報告との差を確認した。供給回路と機種条件は#3027で照合する。[調査結果](HARDWARE_REVIEW.md)。
- 手元の `boot_bas.rom` は末尾32バイトがすべて `$FF` だった。[MAME] `MACHINE_START_MEMBER(fm7_state,fm7)` は、リセットベクターRAMを `$FE00` に初期化している。本実装もこの互換処理を行う。実機でリセット時の値を供給する回路は未確認であり、再現できたとは扱わない。
- BASIC ROMが見えている間の書き込みは裏RAMに届く。メインの共有RAMはサブがHALT中だけ読み書きでき、それ以外は読み出し `$FF`、書き込み無効。`$FD04` の読み出しでATTENTIONを解除する。[MAME] `fm7_mem`、`main_shared_r/w`、`fd04_r` から動作の事実を確認した。コードは取り込んでいない。
- 参照したファイル: [MAME fm7.cpp](https://github.com/mamedev/mame/blob/master/src/mame/fujitsu/fm7.cpp)。一次資料での上記動作の照合は未実施。
- [7032] `src/subsys_c/subsys.s` はコンソール文字領域を `$C000～$C7CF`、属性領域を `$C7D0～$CF9F` と定義している。今回、手元のROMでも文字領域から起動メッセージと `Ready` を読み取れた。

未実装I/Oの読み値 `$FF`、VRAMアクセスの初期禁止状態、127サイクルごとの交互実行は現段階の実装であり、すべての実機動作との一致を検証したものではない。

## 段階3で確認した入出力(2026-12-16)

- パレットは256セルの `$RRGGBB` をSigmaの `GFX-INDEXED` に渡す。内部画像は640×200。窓表示用には各行を2行にした640×400を作り、Sigmaの`FIT-ASPECT WINDOW-FIT`で8:5を保って配置する。ウィンドウを変形したときは余白を入れ、PNGは内部の640×200を保存する。表示禁止中は予約色8を使って黒で描画する方針で、消灯中の電気的な出力は未検証。
- 自動入力の調査で、手元のROMは `Ready` を55フレーム目に書き、コンソール入力コマンド `$04` を59フレーム目に要求することをログで確認した。受け付け前に送った先頭文字が後続文字で置き換わったため、送信側はコマンド書き込みを監視し、入力要求中かつBUSYのときに送る。フレーム末の共有RAMコマンド欄はすでにゼロへ戻っているので、その値だけでは判定できない。[7032] `docs/BUILD.md` も `$04` をコンソール入力GETと記載している。
- 固有ROMの `LIST` で `67890!` と表示された。数値を変えて比較し、ROMの `$C277` にある `LDA #'!'` が数値型 `B=4` の場合に実行されることを命令ログで確認した。実機との比較は未実施。
- 段階3時点のIRQはキーのみだったが、段階4でタイマーとの合成へ更新した。

## 段階4で確認したタイマーと音源(2026-12-16)

- タイマー要因はFD03の読み出しで解除する。[MAME] `irq_cause_r`。`timer_irq` はFD02 bit2の許可中だけ要求を立てる。既に立った要求はマスク変更だけでは消えない。キーとタイマーを合成する実装へ更新した。
- 仕様書p1-8のブザー制御表を画像で再確認し、bit7=連続、bit6=単発、bit0=0でスピーカーONという記載を確認した。ただし7032の `src/7tbasic3/common/7t_color_video.inc` はBEEPON=$81/BEEPOF=$00であり、MAMEもbit0=1を有効としている。固有ROMの初期化でFD03へ1を書くログも取得した。実装は1を有効にする互換処理とし、表との相違を残す。
- BEEPの1200Hz、単発205msはMAME設定を根拠にする。実機計測や一次資料での裏付けは未実施。固有ROMと7032ではBASIC BEEPが使う音源経路にも違いがあるため、単独BEEPと固定ブザーの試験を分ける。
- AYとYMのエンベロープ、PCM合成、測定結果と未確認点は `AUDIO.md` に記載する。

## 移植元と検証用の資料

現在の設定画面とファイル選択はSigma標準のTcl/Tk連携とttkを使う。実装は `src/disk-settings.tcl` と `src/disk-ui.fs`。Tcl/Tkの導入はSigmaのインストール案内に従う。旧方式では[MicrosoftのOpenFileDialog資料](https://learn.microsoft.com/en-us/dotnet/desktop/winforms/controls/openfiledialog-component-overview-windows-forms)を参照しWindows PowerShellから呼び出していたが、2026-12-17の本体接続でそのヘルパーと専用試験は削除した。この旧方式の資料は参照履歴として残す。

段階5のFDC転送はMB8876A/77Aデータシートを参照した。先頭の書き込みDRQを3バイト時間以内に処理しない場合の中止と、途中で取り逃したバイトを0にする詳細は、互換コントローラーの[WD FD179X-01、1979年10月](https://bitsavers.trailing-edge.com/components/westernDigital/FD179X-01_Data_Sheet_Oct1979.pdf)のWRITE SECTOR手順を参考にした。実機一致を検証したものではなく、回転ギャップとwrite gateはセクター等間隔の近似に含まれる。

#3314では富士通MB8876A/77A p4-32〜4-36のコマンド・status・MFM送信例を画像で再照合し、WD資料p13〜14のWRITE TRACKフロー・本文・制御バイト表とp17を補助参照した。先頭DRQ猶予についてWD本文とフローの違いも記録した。資料の固定ハッシュ、採取した両ゲームの形式、初回実装の近似と検証範囲は[WRITE_TRACK_SPEC.md](WRITE_TRACK_SPEC.md)。資料・私有streamはGitへ含めず、他エミュレーターのコードは取り込んでいない。

CPU拡張IRQは段階5で保留したが、#2954でFD02 bit4/MFDとFD03 bit3、カード比較、YS、出版社調査の内蔵MFDカード回路を照合した。その後の承認で#3019にマスク付きIRQと回転位置修正を実装。FD03はFDCを解除せずFD18で解除、READ ADDRESS/READ/WRITEは探索開始後の最寄りIDを選ぶ。E待ちは開始時に一度。メーカー回路資料・型番の追加照合は#3018。[具体的な根拠・実装・検証](FDC_REVIEW.md)。

D88パーサーは指定済みのPC8801emuからMIT表示を維持して移植した。`licenses/PC8801emu-MIT.txt` を同梱する。MAMEやQUASI88は形式上の事実の参照であり、C/C++コードは取り込んでいない。

| 資料 | ライセンス | 使い方 |
|---|---|---|
| Chris Marrin `cmarrin/6809` の `MC6809.cpp`, `MC6809.h` | MIT | 6809 の移植のもと。表示は `licenses/cmarrin-6809-MIT.txt` |
| W. Schwotzer flexemu の `src/tools/cputest.txt` | GPL-2.0 | 6809 の検証専用。`tools/cputest_prep.py` で lwasm の書式に直し、`build/` でアセンブルする。原本と結果はリポジトリに含めない |
| lwtools 4.23(lwasm) | GPL-3.0 | 試験用のアセンブラー。WSL でビルドして `build/tools/` に置く。配布物には含めない |
| Sigma 0.15.3 `include/ym2149.fs` | MIT | PSG |
