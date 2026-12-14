# PULSE DRIFT

ハイスピード・ネオン回廊ニアミス加速ランナー（Unity 6 / URP）。

## 起動方法
1. Unity Editor で `Assets/Scenes/PulseDrift.unity` を開く（またはメニュー `PulseDrift > Build & Open Scene`）。
2. Play ボタンを押すだけで即座にライブ背景のタイトル画面が起動します。

## 操作方法
- **スタート / 即リトライ**: `Space` / `Enter` / `左クリック` / `A・D` / `矢印キー`
- **左右移動**: `A` / `D` または `←` / `→`
- **ジャンプ**: `Space` / `W` / `↑`（コヨーテタイム＆先行入力対応）
- **急降下スラム**: 空中で `S` / `↓`
- **OVERDRIVE 発動（無敵＋障害物粉砕）**: ゲージ100%時に `Shift` / `E` / `右クリック`
  - ※ゲージ100%時にうっかり障害物へ衝突した場合は **AUTO-GUARD OVERDRIVE** が自動発動して障害物を粉砕します。
- **オーディオミュート切替**: `M` キー または 画面右上の `AUDIO` ボタン

## 主な仕様
- **ニアミス（GRAZE）加速ループ**: 障害物のギリギリを通過すると火花・上昇ペンタトニック音・FOVパンチとともに倍率が `x1 → x2 → ... → MAX x32` へ上昇し、OVERDRIVEゲージが高速チャージされます。
- **プロシージャル無限回廊 & 4ゾーン進化**: 距離に応じて速度とネオンカラーが `NEON ENTRY → HYPER LANE → LASER STORM → SINGULARITY` へ段階進化。
- **プロシージャルシンセ音響**: 128 BPM シンセウェーブBGM（OVERDRIVE中はハイパーレイヤーが重畳）＋ペンタトニック連動SEをランタイム生成。
- **URPポストプロセス**: ACES トーンマッピング・Bloom・Chromatic Aberration・Vignette が速度・ニアミス・粉砕に連動。

## 使用アセット・クレジット
- **Star Sparrow Modular Spaceship (`StarSparrow29`)** — Unity Asset Store（無料 / URP バリアント、`unity assetlibrary` 経由でインポート）
  - Pack URL: https://assetstore.unity.com/packages/slug/73167
