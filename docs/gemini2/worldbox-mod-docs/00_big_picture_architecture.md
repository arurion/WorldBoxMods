# 00. WorldBox 全体構造・起動順・シミュレーション大枠

## Assembly-CSharp (2,141 ファイル) 分類内訳

| パターン | ファイル数 | 主な役割 |
|---|---:|---|
| `*Library` | 137 | AssetLibrary派生。全ゲームデータ定義・リンク処理 |
| `*Asset` | 112 | 特性・生物・装備・法則・UI等の定義オブジェクト |
| `*Element` | 99 | UI行・遺伝子座・アバター等の最小描画部品 |
| `Beh*` | 99 | AIビヘイビアノード（BehaviourActionActor等） |
| `*Window` | 79 | ScrollWindow派生・各種詳細/一覧/カスタマイズ画面 |
| `*Button` | 71 | PowerButton・TraitButton・TabButton等 |
| `*Action(s)` | 69 | ワールドアクション・攻撃/スキル/ツールチップ処理 |
| `*Data` | 66 | セーブ対象データ（ActorData, ChromosomeData等） |
| `*Container` | 63 | StatsRowsContainer・CustomDataContainer等 |
| `Tester*` | 58 | 公式の自動テスト・スクリーンショット検証用 |
| `*Manager` | 52 | ActorManager・KingdomManager・SaveManager等 |
| `*Meta*` | 48 | MetaType・MetaObject・WindowMetaTab等 |
| `Tooltip*` | 23 | Tooltip本体・TooltipLibrary・各行ビルダー |
| `Window*` | 21 | WindowHistory・WindowToolbar・WindowMetaTab等 |
| `*Editor` | 20 | TraitsEditor・EquipmentEditor・GeneEditor等 |
| `*Banner / Ui*` | 30 | 旗・紋章描画（15）と UiUnitAvatarElement 等（15） |
| `Batch*` | 3 | Actor並列/バッチ更新用（c_stats_dirty等） |
| `Other` | 1091 | Actor, MapBox, BaseStats, Chromosome, Toolbox 等の中核 |

## WorldBox 全体クラス階層と 4 Canvas 構成

Assembly-CSharp（2,141ファイル）は「定義（AssetLibrary）」「実行・永続（Manager / NanoObject / Data）」「UI（CanvasMain / ScrollWindow / PowersTab）」の3層に分かれています。MODはこのどこへ差し込むかを最初に決めるのが鉄則です。

```text
[1. 定義層: AssetManager (137 *Library / 112 *Asset)]
  Asset
   └── BaseUnlockableAsset (isAvailable / isUnlocked / isCheatEnabled / unlock)
        └── BaseAugmentationAsset (can_be_given / can_be_removed / show_in_meta_editor)
             ├── BaseTrait<T> (Actor/Subspecies/Culture/Religion/Clan/Language/Kingdom)
             ├── EquipmentAsset (武器・防具・アクセ・default_attack)
             ├── PlotAsset (計画・check_can_be_forced / canBeDoneByRole)
             └── GeneAsset (遺伝子・genetic_code_* / show_genepool_nucleobases)

[2. 実行・永続層: MapBox (World.world) / 52 *Manager]
  BaseSystemManager
   ├── SystemManager<TObject, TData>
   │    └── SimSystemManager<TObject, TData>  (ActorManager, BuildingManager)
   └── CoreSystemManager<TObject, TData>
        └── MetaSystemManager<TObject, TData> (Subspecies, Family, Language, Culture,
                                               Religion, Clan, City, Kingdom, Alliance,
                                               War, Plot, Army)
  NanoObject (id, exists, _alive, stats_dirty_version, isRekt())
   ├── BaseSimObject (Actor, Building)
   └── MetaObject<TData> (王国・都市・亜種・文化・宗教・言語・氏族 等)

  MetaType enum (18種):
    None, Subspecies, Family, Language, Culture, Religion, Clan,
    City, Kingdom, Alliance, War, Plot, Unit, Building, Item, World, Special, Army

[3. UI層: CanvasMain.instance]
  ├── canvas_ui         (下部パワータブ: PowerTabController / 左ツールバー: WindowToolbar)
  ├── canvas_windows    (全ポップアップ: ScrollWindow._all_windows / transformWindows)
  ├── canvas_map_names  (マップ上の名前プレート: NameplateManager)
  └── canvas_tooltip    (Tooltip._dict_tooltips プール)
```

- **NML層の位置**: NeoModLoader（259ファイル）は BepInEx 互換スタブ、NCMS互換層、ModCompileLoadService、General.UI（WindowCreator/TabManager/Prefabs）を載せた中間フレームワーク。
- **データと表示の分離**: 永続データは *Data（BaseObjectData / MetaObjectData / CustomDataContainer<T>）に入り、*Object が保持し、*Window が SelectedUnit / SelectedMetas を参照して描画する。
- **WORLD_SAVE_VERSION**: Config.WORLD_SAVE_VERSION = 17。CustomDataContainer は JsonConverter 経由でセーブ JSON に書き出され、MODを外してもセーブ内にキーと値が残る。

## 起動から MOD PostInit までの厳密な実行順

「なぜ OnModLoad で UI 要素が見つからないのか」「なぜ Asset が null なのか」は、WorldBox 本体と NeoModLoader の SmoothLoader キュー順を理解すると一発で解決します。

```text
1. WorldBox 本体起動
   ├── AssetManager.init() -> _instance.initLibs()
   │     (traits, subspecies_traits, items, plots_library, actor_library,
   │      buildings, powers, tiles, world_behaviours, gene_library, ...)
   └── Config.game_loaded = true

2. NeoModLoader.WorldBoxMod.Start()
   ├── LogService.Init()
   ├── UnityExplorerFix() (Assembly.LoadFrom を ReversePatch)
   └── fileSystemInitialize() (Mods / CompiledMods / mods_config / NMLAssemblies)

3. NeoModLoader.WorldBoxMod.Update()  ※Config.game_loaded == true を待機
   ├── HarmonyUtils._init()
   ├── NML自身パッチ: LM, ResourcesPatch, CustomAudioManager
   └── SmoothLoader キュー登録:
       [Step A] "Initialize NeoModLoader"
         ResourcesPatch.Initialize -> LoadLocales -> LM.ApplyLocale
         -> TabManager._init() -> WindowCreator.init() -> WrappedPowersTab._init()
         -> NCMSCompatibleLayer.PreInit() -> InitializeModCompileCache -> PCInputSystem.Init()
       [Step B] "Load Mods Info And Prepare Mods"
         loadInfoOfBepInExPlugins -> findAndPrepareMods
         -> ModDepenSolveService.InitializeGraph -> BuildStartupEnablePlan
       [Step C] "Compile Mods And Load resources"
         ModCompileLoadService.CompileModNodes(mod_nodes)
         -> MODごとに GameResources / AdditionalResources / AssetBundles を読込
       [Step D] "Load Mods"
         ModCompileLoadService.loadMods()  ← ここで BasicMod.OnLoad() -> OnModLoad()
         -> Linker.AddAssets() -> Commit/Rollback EnablePlan -> SaveModRecords
         -> NCMSCompatibleLayer.Init()
         -> IStagedLoad.Init()       (全MOD順)
         -> IStagedLoad.PostInit()   (全MOD順)
       [Step E] "NeoModLoader Post Initialize"
         ModWorkshopService.Init() -> UIManager.init()
         -> DealWithBepInExModLinkRequests() -> LM.ApplyLocale()
         -> initialized_successfully = true (以降 TabManager._checkNewTabs() が稼働)
       [Step F] ExternalModInstallService.CheckExternalModInstall
```

- **OnModLoad() で可能なこと**: Harmony適用、AssetManager へのアセット追加、SingleAutoLayoutWindow.CreateWindow など。ただし他MODの登録内容や UIManager はまだ揃っていない。
- **PostInit() へ寄せること**: 他MOD連携、Tooltip登録、設定UIの追加、他アセットへの参照リンク（ChineseName が採用）。
- **依存失敗時の挙動**: RequestedRoots が全てロードされなければ ModDepenSolveService.RollbackEnablePlan() が走る。

## MapBox.updateSimulation(pElapsed) の処理順序

シミュレーション系MOD（AI・外交・経済・災害・統計）で Harmony パッチや Update フックを書くとき、1フレーム内のどのタイミングで各マネージャーが更新されるかが決まっています。

```text
MapBox.updateSimulation(float pElapsed)
  ├── 1. updateDirtyMetaContainersAndCleanup()
  ├── 2. explosion_checker.update(pElapsed)
  ├── 3. city_zone_helper.update(pElapsed)
  ├── [if !isPaused()]
  │     ├── updateTimerNutrition(pElapsed)
  │     ├── map_stats.updateWorldTime(pElapsed)
  │     ├── TaxiManager.update(pElapsed)
  │     └── updateMetaHistory()  ※Config.graphs && !disable_db && Month==12 (年1回)
  ├── 4. AnimationHelper.updateTime / EnemiesFinder.clear / ControllableUnit.update
  ├── 5. updateMapLayers / updateCities / updateActors / updateBuildings
  ├── 6. drop_manager / cultures / stack_effects / resource_throw_manager
  ├── 7. updateWorldBehaviours
  ├── 8. armies -> kingdoms -> diplomacy -> subspecies -> plots
  ├── 9. clans -> alliances -> wars -> languages -> religions
  └── 10. projectiles -> statuses -> era_manager
```

- **EnemiesFinder.clear()**: 毎フレーム updateActors の前に敵探索キャッシュがリセットされる。
- **一時停止中でも走る**: updateActors / updateBuildings / cities / diplomacy 等は if (!isPaused()) の外で呼ばれており、内部で停止フラグを個別に見ている。
- **年次履歴のタイミング**: updateMetaHistory() は 12月（Date.getCurrentMonth() == 12）かつ年替わりの1回だけ list_all_sim_managers の startCollectHistoryData() -> clearLastYearStats() を呼ぶ。

## Actor.updateStats() の正確な 17 段階マージ順

ステータス補正MODやエディタを作るとき、乗算（multiplier_*）・レベル・知力/戦争力・赤ん坊半減の前後関係を知らないと値が確実にズレます。以下は Actor.cs 1755–2070行の実処理順です。

```text
Actor.updateStats()  ※isStatsDirty() が false なら即 return
  1. stats.clear() / clearCombatActions() / clearSpells() / 特殊効果クリア
  2. hasSubspecies() ? subspecies.(base_stats + male/female) : asset.base_stats
  3. clan.(base_stats + male/female) -> language.base_stats -> culture.base_stats
  4. stats["diplomacy/stewardship/intelligence/warfare"] += data[...]
  5. statuses (base_stats / removed_on_damage キャッシュ / decision_id 登録)
  6. 武器未所持時: AssetManager.items.get(asset.default_attack).base_stats
  7. traits (only_active_on_era_flag と era_active_moon/night 判定 -> action_get_hit 連結)
  8. status "budding" 保持時: diplomacy/stewardship/intelligence/warfare を各 ×2
  9. isSapient() && (isKing()||isCityLeader()): personality(balanced/diplomat/administrator/militarist)
 10. level 補正: health/mana/stamina += data.level * SimGlobals.m.level_mod_bonus_* * 現在値
 11. skill_combat += floor(warfare/5)*0.01 / skill_spell += floor(intelligence/5)*0.01 (Lv>5で各+0.1)
 12. 特殊効果・Meta由来アクション・CombatActions・Spells・Decisions 再構築
 13. canUseItems(): 装備6スロット＆modifier マージ（isBroken() なら pMultiplier = 0.5f）
 14. asset.only_melee_attack なら range を asset.base_stats["range"] で上書き
 15. stats.normalize()
     -> cities += (int)stewardship/6 + 1
     -> bonus_towers += (int)(warfare/10)
     -> mana += (int)(intelligence * SimGlobals.m.MANA_PER_INTELLIGENCE)
 16. stats.checkMultipliers()  ※加算合成: container.value += container.value * mult
     -> range_weapons_multiplier (hasRangeAttack時)
     -> damage += warfare / 5
     -> if (isBaby()) damage *= 0.5f; health *= 0.5f;
 17. stats.normalize() -> HP/幸福/スタミナ/マナの上限クランプ -> target_scale = stats["scale"]
```

- **加算合成 vs 複利**: 本体 checkMultipliers() は T*(1+m) の加算合成。AllEditor の StatPatch は Postfix で掛けるため T*(1+m)*(1+d) の複利差が出る（StatPatch.cs に明記）。
- **hasSubspecies() の罠**: 亜種を持つ個体は asset.base_stats ではなく subspecies.base_stats を起点にする。種族ベース値を書き換えても亜種あり個体には効かない場合がある。
- **BaseStats.set の自動削除**: pAmount == 0f かつ !baseStatAsset.normalize だと、エントリ自体が _stats_dict / _stats_list / _multipliers_list から除去される。
