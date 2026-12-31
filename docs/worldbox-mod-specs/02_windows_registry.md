# WindowLibrary 全99ウィンドウID・階層・対応表

`WindowLibrary.cs` に登録されている全 **99件** の `WindowAsset` を網羅した一覧です。  
親ウィンドウ（`related_parent_window`）が指定されている場合、戻る操作やウィンドウ階層表示でその親と紐付きます。

- `preload`: `true` の場合は起動時・事前読込対象（`WindowPreloader`）。
- `toolbar`: `false` の場合はウィンドウ表示中に `WindowToolbar` を非表示にします（モーダル・確認系・Steam系など）。

---

## 1. 全99ウィンドウ登録一覧（`WindowLibrary.cs`）

| # | Window ID | 親ウィンドウ (`related_parent_window`) | アイコン (`icon_path`) | preload | toolbar |
| ---: | :--- | :--- | :--- | :---: | :---: |
| 01 | `achievements` | - | `iconAchievements2` | true | true |
| 02 | `actor_asset` | - | `iconDebug` | false | true |
| 03 | `ad_loading_error` | - | `iconDeleteWorld` | false | true |
| 04 | `alliance` | `list_alliances` | `iconAlliance` | true | true |
| 05 | `alliance_customize` | `list_alliances` | `iconColorCustomization` | false | true |
| 06 | `auto_saves_browse` | - | `actor_traits/iconBlessing` | false | true |
| 07 | `brushes` | - | `iconColorCirlce2` | true | true |
| 08 | `building_asset` | - | `iconBuildings` | false | true |
| 09 | `chart_comparer` | - | `iconCompareStatistics` | false | true |
| 10 | `city` | `list_cities` | `iconCity` | true | true |
| 11 | `army` | `list_armies` | `iconArmy` | true | true |
| 12 | `clan` | `list_clans` | `iconClan` | true | true |
| 13 | `clan_customize` | `list_clans` | `iconColorCustomization` | false | true |
| 14 | `community_links` | - | `actor_traits/iconCommunity` | false | true |
| 15 | `credits` | - | `iconCoffee` | false | false |
| 16 | `credits_community` | - | `actor_traits/iconStrong` | false | true |
| 17 | `culture` | `list_cultures` | `iconCulture` | true | true |
| 18 | `culture_customize` | `list_cultures` | `iconColorCustomization` | false | true |
| 19 | `debug` | - | `iconDebug` | false | true |
| 20 | `debug_avatars` | - | `iconDebug` | false | true |
| 21 | `empty` | - | `iconEmptyLocus` | false | true |
| 22 | `equipment_rain_editor` | - | `iconCraftAdamantine` | true | true |
| 23 | `error_happened` | - | `iconDeleteWorld` | false | true |
| 24 | `error_with_reason` | - | `iconDeleteWorld` | false | true |
| 25 | `family` | `list_families` | `iconFamily` | true | true |
| 26 | `family_customize` | `list_families` | `iconColorCustomization` | false | true |
| 27 | `item` | `list_favorite_items` | `iconFavoriteWeapon` | true | true |
| 28 | `kingdom` | `list_kingdoms` | `iconCrown` | true | true |
| 29 | `kingdom_customize` | `list_kingdoms` | `iconColorCustomization` | false | true |
| 30 | `language` | `list_languages` | `iconLanguage` | true | true |
| 31 | `language_customize` | `list_languages` | `iconColorCustomization` | false | true |
| 32 | `list_alliances` | - | `iconAllianceList` | true | true |
| 33 | `list_cities` | - | `iconCityList` | true | true |
| 34 | `list_clans` | - | `iconClanList` | true | true |
| 35 | `list_armies` | - | `iconArmy` | true | true |
| 36 | `list_cultures` | - | `iconCultureList` | true | true |
| 37 | `list_families` | - | `iconFamilyList` | true | true |
| 38 | `list_favorite_items` | - | `iconFavoriteItemsList` | true | true |
| 39 | `list_favorite_units` | - | `iconFavoritesList` | true | true |
| 40 | `list_kingdoms` | - | `iconKingdomList` | true | true |
| 41 | `list_languages` | - | `iconLanguageList` | true | true |
| 42 | `list_knowledge` | - | `iconKnowledge` | true | true |
| 43 | `list_plots` | - | `iconPlotList` | true | true |
| 44 | `list_religions` | - | `iconReligionList` | true | true |
| 45 | `list_subspecies` | - | `iconSubspeciesList` | true | true |
| 46 | `list_wars` | - | `iconWarList` | true | true |
| 47 | `load_world` | - | `iconSaveLocal` | true | false |
| 48 | `moonbox_promo` | - | `iconMoonBox` | false | false |
| 49 | `new_world_templates` | - | `iconBrowse` | true | true |
| 50 | `new_world_templates_2` | `new_world_templates` | `iconBrowse` | false | true |
| 51 | `news` | - | `iconDocument` | false | false |
| 52 | `not_found` | - | `iconDebug` | false | false |
| 53 | `other` | - | `iconOptions` | false | true |
| 54 | `patch_log` | - | `iconDocument` | false | false |
| 55 | `plot` | `list_plots` | `iconPlot` | false | true |
| 56 | `premium_menu` | - | `iconPremium` | false | false |
| 57 | `premium_help` | - | `iconPremium` | false | false |
| 58 | `premium_purchase_error` | - | `iconDeleteWorld` | false | false |
| 59 | `premium_unlocked` | - | `iconPremium` | false | false |
| 60 | `quit_game` | - | `iconClose` | false | false |
| 61 | `rate_us` | - | `iconHealth` | false | false |
| 62 | `rate_us_no` | - | `iconCloudRain` | false | false |
| 63 | `rate_us_yes` | - | `iconHealth` | false | false |
| 64 | `religion` | `list_religions` | `iconReligion` | true | true |
| 65 | `religion_customize` | `list_religions` | `iconColorCustomization` | false | true |
| 66 | `reward_ads` | - | `iconAdReward` | false | false |
| 67 | `reward_ads_power` | - | `iconAdReward` | false | false |
| 68 | `reward_ads_received` | - | `iconAdReward` | false | false |
| 69 | `reward_ads_saveslot` | - | `iconAdReward` | false | false |
| 70 | `save_delete_confirm` | `saves_list` | `iconDeleteWorld` | false | false |
| 71 | `save_load_confirm` | `saves_list` | `iconBox` | false | false |
| 72 | `save_slot` | `saves_list` | `iconSaveLocal` | false | true |
| 73 | `save_slot_new` | `saves_list` | `iconSaveLocal` | false | true |
| 74 | `save_world_confirm` | `saves_list` | `iconSaveLocal` | false | false |
| 75 | `saves_list` | - | `iconBrowse` | true | true |
| 76 | `settings` | `other` | `iconOptions` | false | true |
| 77 | `settings_old` | - | `iconOptions` | false | true |
| 78 | `statistics` | - | `iconStatistics` | false | true |
| 79 | `steam` | - | `iconSteam` | false | false |
| 80 | `steam_workshop_browse` | `steam` | `iconSteam` | false | false |
| 81 | `steam_workshop_empty` | `steam` | `iconSteam` | false | false |
| 82 | `steam_workshop_main` | `steam` | `iconSteam` | false | false |
| 83 | `steam_workshop_play_world` | `steam` | `iconSteam` | false | false |
| 84 | `steam_workshop_upload_world` | `steam` | `iconSteam` | false | false |
| 85 | `steam_workshop_uploading` | `steam` | `iconSteam` | false | false |
| 86 | `subspecies` | `list_subspecies` | `iconSpecies` | true | true |
| 87 | `subspecies_customize` | `list_subspecies` | `iconColorCustomization` | false | true |
| 88 | `thanks_for_testing` | - | `actor_traits/iconEyePatch` | false | false |
| 89 | `trait_rain_editor` | - | `actor_traits/iconDivineScar` | false | true |
| 90 | `under_development` | - | `iconDebug` | false | true |
| 91 | `unit` | `list_favorite_units` | `iconInspect` | true | true |
| 92 | `update_available` | - | `iconCrit` | false | false |
| 93 | `war` | `list_wars` | `iconWar` | true | true |
| 94 | `welcome` | - | `iconAye` | true | false |
| 95 | `world_ages` | - | `iconAges` | true | true |
| 96 | `world_history` | - | `iconWorldLog` | true | true |
| 97 | `world_info` | - | `iconWorldInfo` | true | true |
| 98 | `world_languages` | `other` | `iconLanguage` | false | true |
| 99 | `world_laws` | - | `iconWorldLaws` | true | true |

> **MOD作成時の重要ヒント**: `empty`（#21）は `NeoModLoader.General.WindowCreator.CreateEmptyWindow()` が内部で複製して使うテンプレートウィンドウです。既存IDを誤って上書きしないよう、MODのウィンドウIDには `<mod_id>_<name>` のプレフィックスを付けるのが安全です。

---

## 2. 主要ウィンドウのクラス継承・実装インターフェース・アクセス先

| ウィンドウクラス | 継承 / 実装インターフェース | 主なアクセス先 (`World.world.*` / `Selected*` / `AssetManager.*`) |
| :--- | :--- | :--- |
| `UnitWindow` | `StatsWindow`, `ITraitWindow<ActorTrait, ActorTraitButton>`, `IAugmentationsWindow<ITraitsEditor<ActorTrait>>`, `IEquipmentWindow`, `IAugmentationsWindow<IEquipmentEditor>`, `IPlotsWindow`, `IAugmentationsWindow<IPlotsEditor>` | `SelectedUnit`, `alliances`, `armies`, `books`, `cities`, `clans`, `cultures`, `families`, `items`, `kingdoms`, `languages`, `plots`, `religions`, `wars`, `locatePosition()` |
| `CityWindow` | `WindowMetaGeneric<City, CityData>`, `IBooksWindow` | `SelectedMetas`, `books`, `clans`, `cultures`, `families`, `languages`, `religions` |
| `KingdomWindow` | `WindowMetaGeneric<Kingdom, KingdomData>`, `ITraitWindow<KingdomTrait, ...>`, `IAugmentationsWindow<...>` | `SelectedMetas`, `alliances`, `armies`, `books`, `clans`, `cultures`, `families`, `items` |
| `AllianceWindow` | `WindowMetaGeneric<Alliance, AllianceData>` | `SelectedMetas` |
| `ArmyWindow` | `WindowMetaGeneric<Army, ArmyData>` | `SelectedMetas` |
| `ClanWindow` | `WindowMetaGeneric<Clan, ClanData>`, `ITraitWindow<ClanTrait, ...>`, `IAugmentationsWindow<...>` | `SelectedMetas`, `books`, `cultures`, `languages`, `religions` |
| `CultureWindow` | `WindowMetaGeneric<Culture, CultureData>`, `ITraitWindow<CultureTrait, ...>`, `IAugmentationsWindow<...>`, `IBooksWindow` | `SelectedMetas`, `books` |
| `FamilyWindow` | `WindowMetaGeneric<Family, FamilyData>` | `SelectedMetas` |
| `LanguageWindow` | `WindowMetaGeneric<Language, LanguageData>`, `ITraitWindow<LanguageTrait, ...>`, `IAugmentationsWindow<...>`, `IBooksWindow` | `SelectedMetas`, `books` |
| `ReligionWindow` | `WindowMetaGeneric<Religion, ReligionData>`, `ITraitWindow<ReligionTrait, ...>`, `IAugmentationsWindow<...>`, `IBooksWindow` | `SelectedMetas`, `books` |
| `SubspeciesWindow` | `WindowMetaGeneric<Subspecies, SubspeciesData>`, `ITraitWindow<SubspeciesTrait, ...>`, `IAugmentationsWindow<...>` | `SelectedMetas`, `clans`, `cultures`, `families`, `languages`, `religions`, `subspecies` |
| `WarWindow` | `WindowMetaGeneric<War, WarData>` | `SelectedMetas` |
| `PlotWindow` | `WindowMetaGeneric<Plot, PlotData>` | `SelectedMetas` |
| `ItemWindow` | `WindowMetaGeneric<Item, ItemData>` | `SelectedMetas`（`clickReforge`, `clickCursed`, `clickEternal`, `clickTransmutation` で直接更新） |
| `WorldWindow` | `TabbedWindow`, `IInterestingPeopleWindow` | `World.world.map_stats`, `World.world.units` |
| `WorldLawsWindow` | `TabbedWindow` | `WorldLawsEditor` / `AssetManager.world_laws` |
| `WorldAgesWindow` | `MonoBehaviour` | `AssetManager.era_library`, `World.world.era_manager`, `World.world.map_stats` |
| `WorldLogWindow` | `MonoBehaviour` | `AssetManager.history_groups`, DB履歴ログ |
| `StatsWindow` | `TabbedWindow` | `AssetManager.actor_library`, `AssetManager.meta_type_library`, `SelectedObjects`, 全メタマネージャー |
| `SettingsWindow` | `TabbedWindow` | `AssetManager.options_library`, `PlayerConfig` |
| `KnowledgeWindow` | `TabbedWindow` | `AssetManager.knowledge_library` |
| `AchievementWindow` | `MonoBehaviour` | `AssetManager.achievement_groups`, `AssetManager.achievements` |
| `GraphCompareWindow` | `MonoBehaviour` | `AssetManager.history_meta_data_library`, `AssetManager.meta_type_library` |
| `WorldTemplatesWindow` | `MonoBehaviour` | `AssetManager.map_gen_settings`, `AssetManager.map_gen_templates`, `AssetManager.map_sizes` |
| `BrushWindow` | `MonoBehaviour` | `AssetManager.brush_library` |
| `ActorAssetWindow` | `BaseDebugAssetWindow<ActorAsset, ActorDebugAssetElement>` | `AssetManager.actor_library`（デバッグ閲覧・検証） |
| `BuildingAssetWindow` | `BaseDebugAssetWindow<BuildingAsset, BuildingDebugAssetElement>` | `AssetManager.buildings`（デバッグ閲覧・検証） |
