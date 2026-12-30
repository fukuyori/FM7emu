# SIGMA STORM(FM77AV 版・試作)

FORTH-SIGMA AV で動く縦スクロールシューティング。FORTH/Sigma の `examples/shmup-c64.fs` を FM77AV 向けに作り直したもので、1面とボス1体までを収める。画面は 320×200、背景・機体・弾の3層を使う。

## 遊び方

必要なものは `sigma`、FM77AV20EX の ROM(`roms/`)、FM7emu。ROM は同梱していない。ディスク `sigma-storm.d88` を入れて起動するとゲームが始まる。FM7emu のルートで次のどちらかを実行する。

```
sigma play.fs --model fm77av20ex --disk0 examples/sigma-storm/sigma-storm.d88
sigma play.fs --script examples/sigma-storm/sigma-storm.boot
```

`Q` で終了すると FORTH に戻る。`STORM` と入力すると再び始まる。

| キー | 動作 |
|---|---|
| テンキー 1〜9、W A S D、矢印 | 移動。押した向きに進み続ける |
| テンキー 5、スペース | 停止 |
| X または B | ボム |
| C | 低速移動の切替 |
| F | 自動射撃の切替 |
| Q | 終了 |

題名画面でスペースかゲームパッドのボタン1を押すと始まる。放置すると自動操縦のデモになる。

ゲームパッドは FM 音源カードのジョイスティック端子1で使う。FM7emu の Ctrl+F1 から「ゲームパッド設定…」を開き、端子1に機器を選ぶ。

| ゲームパッド | 動作 |
|---|---|
| 十字キー、左スティック | 移動。離すと止まる |
| ボタン1 | ボム |
| ボタン2 | 押している間だけ低速移動 |

## ビルド

遊ぶだけならビルドは要らない。FORTH 本体(`roms/forth-sigma/os9/forth`)と道具(`roms/forth-sigma/tools/os9`)はリポジトリに含まれないため、リポジトリの内容だけではビルドできない。両方がそろった環境では、lwasm を `roms/forth-sigma/tools/os9` の手順で用意し、FM7emu のルートで実行する。

```
python -B examples/sigma-storm/build.py examples/sigma-storm/sigma-storm.d88
```

`roms/forth-sigma/os9/forth` を `build/sigma-storm` に写し、`fm7/fm/av.asm` をこのフォルダの `engine.asm` に差し替えてアセンブルする。元のファイルは変更しない。

続けて画面なしの FM7emu で3本のソースを読み込み、`SFORTH STORM` で辞書をディスクに保存する。`SFORTH` は FORTH-SIGMA AV の語で、保存した辞書は次の起動時に戻り、指定した語が自動で実行される。

| ファイル | 内容 |
|---|---|
| `sigma-storm.d88`、`sigma-storm.boot` | 起動するとゲームが始まるディスクと、その起動スクリプト |
| `data.py` | 絵、背景、曲。`python -B examples/sigma-storm/data.py 一覧.png` で絵の一覧を作る |
| `engine.asm`、`engine.def` | 6809 の描画、敵の動き、当たり判定と、Forth の語の対応 |
| `stage.fs` | 1面の出現表とボスの攻撃 |
| `score.fs` | 得点、パネル、撃破とアイテムの処理 |
| `game.fs` | キー、進行、題名画面 |
| `check.py` | 画面なしの実行。状態と更新速度を記録し、PNG を保存する |

## ライセンス

MIT License。Copyright (c) 2026 fukuyori。全文は `LICENSE` にある。
