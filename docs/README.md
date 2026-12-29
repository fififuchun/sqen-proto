# docs

ポーカー×カードローグライク（仮称「イカサマポーカー×ローグライク」）の仕様置き場

## このフォルダについて

- リポジトリのルートには `docs` だけを置き、あとから同じ階層に `xxx-client` や `xxx-server` などのフォルダを並べる予定（モノリポ構成）
- ここにまとめているのは 2026-12-28 時点でチームの資料に書かれている内容
  - 出典：システム概要PDF（v4）、v4 アイテム・カード一覧（スプレッドシート）、ブラウザ版の試作版 v4、コンテスト公式サイト
  - かびさんとはまだすり合わせていないので、ここでの「確定」は「資料に書かれていて、資料どうしで食い違いがない」という意味
- 資料どうしで食い違う点、どこにも書かれていない点は [open-questions.md](open-questions.md) にまとめた
- 表の中の ⚠ は open-questions.md に関連する確認事項があることを示す

## 目次

| ファイル | 内容 |
| --- | --- |
| [contest.md](contest.md) | SQUARE ENIX GAME CONTEST 2026 の締め切り・提出物・規約 |
| [game-flow.md](game-flow.md) | 1ランの流れ、マップ、各マス |
| [battle.md](battle.md) | バトルの流れ、役と基礎ダメージ、主人公 |
| [special-cards.md](special-cards.md) | 特殊カード 20種＋素材1種 |
| [synthesis.md](synthesis.md) | 特殊カードの合成とカード生成の確率 |
| [enemies.md](enemies.md) | 1面・2面の敵 |
| [items.md](items.md) | アイテム 4種 |
| [open-questions.md](open-questions.md) | まだ決まっていないこと・食い違い |

## 開発の前提

- エンジン：Unity 6000.7.0f1 を予定（バージョンの表記は要確認）
- コンテストへの提出：Windows 11 で動くスタンドアロンの .exe とデータ一式を ZIP（PC 作品の場合）
- 数値はあとで調整しやすいよう、一覧表の値をデータとして外から読み込める形にする方針
