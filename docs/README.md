# WorldBox MOD開発ドキュメント

WorldBox MOD開発のための解析・仕様ドキュメント集です。ゲーム本体とNeoModLoaderの挙動を解析してまとめたもので、本体のコードやアセット自体は含みません。

このドキュメントは1つの統合ドキュメントとして構成しています。本体は仕様書全77冊（`worldbox-mod-specs/`、`00`〜`76`）で、フォルダ構成・ファイル分割・目次はそのまま保ちます。自作の解析・設計文書は、仕様書の該当冊と対応付けて下の話題別索引から辿れるようにしています。ファイルの移動や改名はしていません。

注意:
- `worldbox-mod-specs/` と `gemini/`、`gemini2/` はGemini（AI）生成の仕様書・資料です。未検証の主張を含むため、使うときは実コード・実画面と突き合わせてください
- クラス名・メソッド名などは解析時点（WorldBox 0.51.2 / NeoModLoader v1.2.1前後）のものです。更新後は再確認してください
- ライセンスはリポジトリ全体と同じMITです

クラス名・メソッド名・シグネチャは実コードで確認したもの。推測を含む箇所は各文書内で「推測」と明記している。ゲームやNMLの更新後は、逆コンパイルを取り直して内容を再確認すること。

## まず読むもの

1. [仕様書 00 全体構造](worldbox-mod-specs/00_overview_and_architecture.md) と [19 MOD開発完全リファレンス](worldbox-mod-specs/19_mod_development_complete_guide.md) で全体像を掴む
2. [nml-api.md](nml-api.md) でMODの作り方（フォルダ構成、mod.json、`BasicMod<T>` のライフサイクル、設定・ローカライズ、Harmony連携、最小MODサンプル）を確認する
3. 作りたいものに応じて下の話題別索引から該当冊を開く

## 話題別索引

| 話題 | 仕様書 | 自作解析・設計文書 |
|---|---|---|
| 全体構造・ファイル対応 | [00](worldbox-mod-specs/00_overview_and_architecture.md) / [01](worldbox-mod-specs/01_file_mapping.md) / [13](worldbox-mod-specs/13_backend_architecture_and_loop.md) | [game-core.md](game-core.md)（本体主要クラス） |
| MODの作り方・NML | [05](worldbox-mod-specs/05_mod_hook_and_nml_guide.md) / [19](worldbox-mod-specs/19_mod_development_complete_guide.md) / [41](worldbox-mod-specs/41_neo_mod_loader_and_core_apis.md) / [59](worldbox-mod-specs/59_startup_timeline_nml_build_and_resources.md) | [nml-api.md](nml-api.md) / [libraries.md](libraries.md)（Asset登録） |
| Harmony・パッチ | [27](worldbox-mod-specs/27_harmony_transpiler_and_reflection_reference.md) / [42](worldbox-mod-specs/42_harmony_hook_and_patch_cookbook.md) | [nml-api.md](nml-api.md) |
| UI全般・公式UIへの組み込み | [03](worldbox-mod-specs/03_official_ui_io_matrix.md) / [07](worldbox-mod-specs/07_ui_visual_and_ux.md) / [08](worldbox-mod-specs/08_ui_dimensions_and_layout.md) / [44](worldbox-mod-specs/44_ui_injection_and_mod_window_patterns.md) / [48](worldbox-mod-specs/48_ui_events_tween_scroll_and_prefab_hierarchy.md) / [75](worldbox-mod-specs/75_nml_components_sprites_fonts_and_detail_windows.md) | [native-ui.md](native-ui.md) / [ui-and-windows.md](ui-and-windows.md) / [prefab-structure.md](prefab-structure.md) / [other-mods-ui.md](other-mods-ui.md) |
| 詳細画面・編集UI | [46](worldbox-mod-specs/46_editors_lifecycle_and_trait_tools_deep.md) / [47](worldbox-mod-specs/47_gene_editor_and_chromosome_deep.md) / [49](worldbox-mod-specs/49_detail_windows_stats_and_render_pipeline.md) / [51](worldbox-mod-specs/51_editors_ui_rebuild_rain_and_world_laws_deep.md) / [52](worldbox-mod-specs/52_gene_editor_ui_dnd_hover_tween_and_prefab.md) / [53](worldbox-mod-specs/53_detail_windows_tabs_toolbar_and_layout_components.md) / [54](worldbox-mod-specs/54_stats_elements_city_res_render_tooltips_and_lists.md) | [native-display-elements.md](native-display-elements.md) / [native-editable-inventory.md](native-editable-inventory.md) / [alleditor-ui-design.md](alleditor-ui-design.md) / [current-menu-structure.md](current-menu-structure.md) |
| 時計UI・速度・入力・HUD | [73](worldbox-mod-specs/73_clock_speed_input_and_hud_deep.md) / [66](worldbox-mod-specs/66_input_godpower_and_possession.md) | [debug-items.md](debug-items.md) |
| 建物配置・ブラシ・農場 | [74](worldbox-mod-specs/74_building_placement_brushes_and_farms.md) / [33](worldbox-mod-specs/33_buildings_and_architecture_catalog.md) / [34](worldbox-mod-specs/34_god_powers_drops_and_terraforming.md) | — |
| ユニット・亜種・特性・遺伝子 | [17](worldbox-mod-specs/17_combat_stats_traits_and_systems.md) / [20](worldbox-mod-specs/20_base_stats_parameters_detailed.md) / [21](worldbox-mod-specs/21_actor_and_subspecies_traits_catalog.md) / [22](worldbox-mod-specs/22_meta_traits_genes_and_statuses_catalog.md) / [32](worldbox-mod-specs/32_actor_assets_and_species_catalog.md) | [parameters.md](parameters.md) / [parameters-parts/](parameters-parts/01-unit-subspecies.md)（分割版） |
| メタ系（王国・都市・文化等） | [14](worldbox-mod-specs/14_entities_and_meta_managers.md) / [31](worldbox-mod-specs/31_meta_lifecycle_succession_and_ai_transitions.md) / [37](worldbox-mod-specs/37_kingdoms_sim_globals_and_achievements.md) / [69](worldbox-mod-specs/69_custom_metatype_mapmodes_and_zones.md) | [game-core.md](game-core.md) |
| セーブ・進行データ | [16](worldbox-mod-specs/16_persistence_db_and_mod_hooks.md) / [39](worldbox-mod-specs/39_save_data_schema_complete.md) / [45](worldbox-mod-specs/45_data_persistence_interop_and_diagnostics.md) / [55](worldbox-mod-specs/55_save_load_equipment_null_parallel_and_edge_audit.md) | [save-and-progress.md](save-and-progress.md) |
| 解放・ロック | [23](worldbox-mod-specs/23_system_only_flags_and_locks.md) / [24](worldbox-mod-specs/24_ui_lock_mechanisms_and_unlock_flow.md) | — |
| 補助UI・Workshop・デバッグ | [76](worldbox-mod-specs/76_auxiliary_ui_overlays_workshop_and_debug.md) / [68](worldbox-mod-specs/68_vanilla_mod_loader_console_and_platforms.md) | [debug-items.md](debug-items.md) / [devbridge-and-verification.md](devbridge-and-verification.md) |
| 検証基盤・公開前チェック | — | [devbridge-and-verification.md](devbridge-and-verification.md)（DevBridge: ファイルキュー＋MCPで本体APIを直接叩く方式、実画面検証手順、公開前監査の教訓） |
| 外部資料 | — | [external-resources.md](external-resources.md)（GameBanana、公式Discord、NML公式GitBook等） |

仕様書全77冊の目次は [worldbox-mod-specs/README.md](worldbox-mod-specs/README.md) にあります。

## 最初に押さえる注意点

- エントリポイントは `BasicMod` ではなくジェネリックな `BasicMod<T>` で、実装必須は `protected abstract void OnModLoad()` のみ。`IMod` 実装型が複数あっても最初に見つかった1型だけが使われる。
- `.cs` は `Code\` 配下限定ではなく、MODフォルダ全体が再帰検索される。MOD直下に `*.dll` があるとプリコンパイル扱いになりソースコンパイルがスキップされる。
- Harmonyパッチは自動適用されない。MOD側で `new Harmony(UID).PatchAll()` が必要。
- `UsePublicizedAssembly` は既定trueで、ゲーム本体の private / internal メンバー（`Actor.data`、`City.kingdom` 等）に直接アクセスできる前提になっている。
- 本体の初期化（`init() → post_init() → linkAssets()`）はMOD読み込みより前に完了しているため、後付け登録したAssetにはアイコン補完・リンク解決・プール追加などが自動適用されない。手動補完が必要（[libraries.md](libraries.md)）。
- GodPowerを登録しただけではUIに出ない。`PowerButtonCreator` でボタンを作ってタブへ追加する必要がある。
- 同IDのAsset登録は例外ではなく上書き。セーブにはID文字列が保存されるため、公開後のID変更はセーブ互換を壊す。
- `Locales\en.json` が事実上必須（enフォールバック前提）。
- NCMS互換レイヤーは `[Obsolete]` 明記で将来削除予定。新規MODはNML APIを使う。

## フォルダ構成

| フォルダ | 内容 |
|---|---|
| [worldbox-mod-specs/](worldbox-mod-specs/README.md) | 仕様書全77冊（`00`〜`76` + README）。このドキュメントの本体。構造はそのまま保つ |
| （直下） | 自作の解析・設計文書。話題別索引から仕様書の該当冊と対応付けて辿る |
| [gemini/](gemini/docs/README.md) | Gemini生成の開発ガイド（補助資料） |
| [gemini2/worldbox-mod-docs/](gemini2/worldbox-mod-docs/00_README.md) | AI Studio Buildで作成した資料とパッチ案（補助資料） |
| [parameters-parts/](parameters-parts/01-unit-subspecies.md) | パラメータ一覧の分割版 |
| [workshop-descriptions/](workshop-descriptions/README.md) | Workshop言語別説明文の保存先 |

直下の `*-workshop-description.md` は各MODのWorkshop説明文案です。
