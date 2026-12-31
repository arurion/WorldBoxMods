# WorldBox MOD 技術解析ドキュメント（LLMコンテキスト用）

このアーカイブは WorldBox（0.50 / 0.51 Monolith 以降・PC/Steam版）の MOD 開発向けに、
デコンパイル済みソースコードと既存オープンソースMODを実読して構造化した Markdown 資料群です。

## 収録ソース
- `decompiled.zip`（`Assembly-CSharp` 2,141ファイル / `NeoModLoader` 259ファイル）
- `arurion/WorldBoxMods`（HEAD `3882922` · AllEditor 全15ファイル 15,214行 / SandboxScrollFix / UnlockAll / DebugLocale）
- `WorldBoxOpenMods/PowerBox`（v1.5.1）
- `WorldBoxOpenMods/ModExample`（NML公式テンプレート）
- `WorldBoxOpenMods/ChineseName`（v2.5.3）

## ファイル一覧
1. `00_big_picture_architecture.md` — 全体構造・2,141ファイル分類・起動順・MapBox更新順・Actor.updateStats 17段階
2. `01_worldbox_specs.md` — NML/Harmony・染色体/DNA相乗・データ/セーブ・言語/フォント仕様
3. `02_official_ui_components.md` — 公式UIコンポーネント10クラスの詳細仕様と実測カラー/寸法定数
4. `03_pitfalls_do_not_do.md` — そのままやってはいけない14の地雷・アンチパターン（NG/OK例付き）
5. `04_mod_architecture_comparison.md` — AllEditor ファイル構成と既存MOD 4系統の実装比較
6. `05_community_and_loaders.md` — コミュニティ拠点・ローダー比較・OS別配置パス・0.50+互換注意点
7. `06_alleditor_vanilla_alignment.md` — AllEditor×公式突き合わせ（実寸/Prefab境界・タブ列・ボタン流用・食い違い・本家必須仕様）
8. `07_algorithms_and_ui_bugs.md` — 遺伝子メニューのフォーカス固着原因・細かいUIバグ・Chromosome/StatPatchアルゴリズム解析
9. `08_force_edit_official_ui_blueprint.md` — 全編集マーカー対策・公式GeneEditor直接強制編集・画面別トグル・公式UI活用マップ
10. `09_b41074e_integration_guide.md` — `b41074e` 時点の 5 ステップ統合手順（`3882922` で反映済・参照用）
11. `10_menu_restructure_and_kingdom_ui.md` — メニュー4系統→2系統整理案・死にページ4件・公式 `ListWindow` / `KingdomListElement` 流用仕様（`3882922` 基準）
12. `patches/ForceEditState.cs` — 画面別「強制編集する」トグル状態管理 & UI注入（C#完全版）
13. `patches/GeneHoverFocusFix.cs` — 公式 GeneEditor / GeneButton フォーカス固着修正（C#完全版）
14. `patches/OfficialMetaListPicker.cs` — 公式 `ListWindow` 行プレハブ流用ピッカー & `BuildHome()` 未選択ガード（C#完全版）
15. `worldbox_mod_full_guide.md` — 上記 Markdown を1ファイルに統合したコンテキスト用ファイル

## LLMへの推奨渡し方
- 全体把握・設計レビュー・実装依頼を一括で行う場合: `worldbox_mod_full_guide.md` を添付
- コンテキストを節約したい場合: 必要な章のファイルのみを選択して添付
