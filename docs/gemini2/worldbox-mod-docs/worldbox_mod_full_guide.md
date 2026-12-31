---
title: WorldBox MOD Development Reference (LLM Context)
game_version: 0.50 / 0.51 (Monolith+)
loader: NeoModLoader (NML)
sources:
  - decompiled.zip (Assembly-CSharp 2141 files, NeoModLoader 259 files)
  - arurion/WorldBoxMods (HEAD 3882922 / AllEditor 15 files / 15214 lines)
  - WorldBoxOpenMods/PowerBox
  - WorldBoxOpenMods/ModExample
  - WorldBoxOpenMods/ChineseName
---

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


---

# 01. WorldBox 詳細仕様（NML / 染色体・DNA / データ / 言語）

対象: WorldBox PC/Steam版 + NeoModLoader (NML)

## NML ライフサイクルと Harmony 適用・互換ルール

NeoModLoader（259ファイル）の実際のローダー挙動と、WorldBox 0.50 / 0.51 でのパッチ設計の標準パターンです。

### BasicMod<T> / IStagedLoad / IReloadable
- 関連シンボル: `NeoModLoader.api/BasicMod.cs`

BasicMod<T>.OnLoad() は ModConfig の MergeWith() を完了してから OnModLoad() を呼び、続けて ModFeatureManager.InstantiateFeatures() を実行します。その後 SmoothLoader 経由で全MODの Init() → PostInit() が順に呼ばれます。IReloadable 実装時はリロードボタン押下で OnModLoad() ではなく Reload() が呼ばれます。

```csharp
public class Main : BasicMod<Main>
{
    protected override void OnModLoad()
    {
        var harmony = new Harmony(GetDeclaration().UID);
        foreach (var type in Assembly.GetExecutingAssembly().GetTypes())
        {
            if (type.GetCustomAttributes(typeof(HarmonyPatch), false).Length == 0) continue;
            try { harmony.CreateClassProcessor(type).Patch(); }
            catch (Exception e) { LogError("Patch failed " + type.Name + ": " + e); }
        }
    }
    public override void PostInit() { base.PostInit(); /* 後段初期化 */ }
}
```

### Transpiler の置換0件検出
- 関連シンボル: `AllEditor LockUnlock.cs · ReplacePremiumCheck`

ゲーム更新で Config.hasPremium がフィールド化や別ヘルパー化された場合、Transpiler が静かに 0 件置換で通るとロック解除が無言で死にます。arurion の LockUnlock は instructions を List に実体化して置換件数を数え、0件なら LogError を出します。

### MonoBehaviour メソッドへの [Hotfixable] 禁止
- 関連シンボル: `ModExample · ExampleAutoLayoutWindow.cs`

[Hotfixable] は Unity が直接呼ぶ Awake / Start / Update 等には適用されません。ホットリロードさせたいロジックは Update() から別の update() メソッドへ委譲します。

### タブ管理の NML パッチ前提
- 関連シンボル: `NeoModLoader.General.UI.Tab/TabManager.cs`

NML 自身は PowerTabController.getNext / getPrev を Harmony Prefix で置き換え、tab_count_each_line=14、default_tab_width=43f、default_tab_height=18f、shrink_coef=0.79f で下部タブを自動縮小しています。TabManager._checkNewTabs() は initialized_successfully 後に 1秒間隔で監視します。

## Chromosome / GeneLibrary / DNA 相乗計算の内部仕様

WorldBox 0.50 (Monolith) の目玉機能である遺伝子系は、固定列幅・特殊座位・DNA文字初期化のルールが厳密に組み込まれています。

### 格子座標は横 6 列固定
- 関連シンボル: `Chromosome.cs:738 getXYFromIndex / _columns`

getXYFromIndex(pIndex) は (pIndex % 6, pIndex / 6) を返し、コンストラクタでは _columns = amount_loci / 6 です。公式の座数は 12 / 18 / 24 / 30（2〜5行）であり、6の倍数以外を入れると座標と行数が破綻します。AllEditor では 6〜60 座（6刻み）で load / cloneFrom をパッチして整合を取っています。

```csharp
public (int, int) getXYFromIndex(int pIndex)
{
    int x = pIndex % 6;
    int y = pIndex / 6;
    return (x, y);
}
```

### recalculate() の 4 系統 BaseStats と半減ルール
- 関連シンボル: `Chromosome.cs:390-480`

_dirty フラグが true の時だけ再計算し、_merged_base_stats / _merged_base_stats_meta / _merged_base_stats_male / _merged_base_stats_female を構築します。void 座はスキップ。bad 遺伝子の隣接 4 方向（isNextToBad）は強制的に full synergy を消し、整数値を Floor(value * 0.5f) で半減させます。

### 空・特殊遺伝子の "\0" クラッシュ機構
- 関連シンボル: `GeneLibrary.cs:367 / NucleobaseHelper.cs`

GeneLibrary.regenerateBasicDNACodesWithLifeSeed() は show_genepool_nucleobases == true の遺伝子にしか generateDNA() を呼びません。empty / bad / bonus_male / bonus_female / mutagenic 等は genetic_code_* が "\0" のまま残ります。そのまま Chromosome.getSynergyTooltipText() から NucleobaseHelper.getFullNucleobaseName("\0") を呼ぶと空ID→空文字となり例外（ArgumentOutOfRangeException）を起こします。

### セーブ・クローン時の構造
- 関連シンボル: `Chromosome.cs:260 load / 275 getDataForSave / 767 cloneFrom`

ChromosomeData は loci (List<string>), super_loci (List<int>), void_loci (List<int>), chromosome_type を保持します。load() は AssetManager.gene_library.get(item) が null だとスキップするため、MOD遺伝子が外れたセーブでは loci 長が縮んで後続インデックスがズレる点に注意が必要です。

## AssetManager・BaseUnlockableAsset・CustomData・SaveManager

永続データの保存先、アンロック判定の4メソッドの違い、そして他MODとの衝突を避けるためのルールです。

### BaseUnlockableAsset の 4 つの判定の違い
- 関連シンボル: `BaseUnlockableAsset.cs`

isUnlocked() はデバッグ全解放＋呪いの世界（world_law_cursed_world）を含めます。isAvailable() はさらに unlocked_with_achievement と !needs_to_be_explored を見ます。isUnlockedByPlayer() はデバッグ・呪いを除外した純粋なプレイヤー進捗です。unlock() は isAvailable() == true で早期 return します。

### CustomDataContainer<T> のプール寿命
- 関連シンボル: `CustomDataContainer.cs`

内部の Dictionary<string, TType> は UnsafeCollectionPool から取得されており、Dispose() されると Clear() → Release() → dict = null になります。TooltipData.Dispose() などから解放された後に参照すると即 NullReferenceException になります。

### internal メンバー（GameProgress.data 等）と $ テンプレート
- 関連シンボル: `UnlockAll Main.cs / AssetLibrary.list`

GameProgress.data は internal です。publicized アセンブリに依存しないなら BindingFlags.NonPublic リフレクションか AccessTools.FieldRefAccess を使います。また AssetLibrary.list 走査時は id.StartsWith("$") のテンプレートを必ず除外してください。

### エンティティ生存確認と SaveManager パス
- 関連シンボル: `NanoObject.isRekt() / SaveManager.cs`

Actor・Kingdom・City・Subspecies 等は null チェックだけでは足りず .isRekt() で破棄/死亡判定を行います。CustomData に書いた値（例: AllEditor の alleditor_stat_*）は MOD を外してもセーブに残るため、プレフィックス衝突を避けて命名します。

## LocalizedTextManager・NML WindowCreator・MultiTabWindow

日本語フォント・未翻訳定数・NMLのウィンドウ固定寸法など、UI実装で必ず参照する数値とパスです。

### フォント・未翻訳キー・言語切替追従
- 関連シンボル: `LocalizedTextManager.cs`

default_font は Fonts/Roboto-Bold、japanese_font は Fonts/MPLUSRounded1c-Medium、未翻訳は "LOC_ER"。動的生成した Text は LocalizedTextManager.current_font を指定し、言語切替に追従させるなら LocalizedText.autoField = true にして addTextField() へ登録します。

### WindowCreator.CreateEmptyWindow() の実測固定値
- 関連シンボル: `NeoModLoader.General/WindowCreator.cs`

Resources.Load<ScrollWindow>("windows/empty") を CanvasMain.instance.transformWindows 配下に生成し、Scroll View の sizeDelta を (232f, 270f)、localPosition を (0, -6)、Viewport の sizeDelta を (30f, 0f)、localPosition を (-131f, 135f) に固定します。

### TabManager の Hierarchy パス
- 関連シンボル: `NeoModLoader.General.UI.Tab/TabManager.cs`

タブボタン親は CanvasBottom/BottomElements/BottomElementsMover/TabsButtons、タブ中身親は CanvasBottom/BottomElements/BottomElementsMover/CanvasScrollView/Scroll View/Viewport/Content/Power Tabs。GridLayoutGroup の startCorner は LowerLeft に強制変更されます。


---

# 02. 公式UIコンポーネント詳細分析

## 実測・定数リファレンス

| 項目 | 値 | 備考 |
|---|---|---|
| KeyValueField 偶数行 | `#30322B` | 奇数行は透明（RGBA 0） |
| KeyValueField ホバー | `#111111` | ColorTint ではなく色差替 |
| ラベル / 値テキスト | `#ADADAD / #FFBC66` | color_text_grey / pumpkin_light |
| アイコン 選択 / 未選択 / 未解禁 | `1.0 / 0.7 / 0.0` | Toolbox.color_augmentation_* |
| 警告色 (color_log_warning) | `#FF8686` | 付与不可だが所持中の枠など |
| 詳細画面タブ列 実測 | `高さ 225 / セル 22×22` | 有効タブ10件でほぼ上限 |
| Tooltip 基本幅 / 余白 | `113px / 25px` | Tooltip.cs 定数 |
| NML EmptyWindow 内寸 | `232 × 270` | Viewport (-131, 135) |

## ScrollWindow
- ソース: `Assembly-CSharp/ScrollWindow.cs`
- 役割: すべてのポップアップ画面の基底。履歴・開閉アニメ・スクロールバー制御を担当。
- ライフサイクル: `Awake(init) → OnEnable(WorldTip.hideNow) → Start(create) → Update(scrollbar/右クリック戻る)`

### 主要メンバー
- `screen_id / _all_windows / _current_window`
- `scrollRect / transform_content / transform_viewport`
- `tabs (WindowMetaTabButtonsContainer)`
- `isWindowActive() / isAnimationActive()`
- `resetScroll() / showWindow(id, skipAnim, blockSame)`
- `checkWindowID(): "worldnet*" -> "not_found"`

### 流用・拡張の指針
画面表示は ScrollWindow.showWindow() 経由に統一。アニメーション中（isAnimationActive()）は Tooltip 表示や重複オープンが抑止されます。右クリック戻りは WindowHistory.clickBack() が呼ばれます。

### 注意点・落とし穴
SCROLLBAR_POSITION_HIDE = -17.2f、非表示コルーチン 0.25s 待機、アクティブ色 #E75340 / 非アクティブ #545454。pWindowID が "worldnet" 始まりだと強制的に "not_found" へ変換されます。

```csharp
// WindowCreator 内部の登録フロー
ScrollWindow._all_windows[pWindowID] = scrollWindow;
scrollWindow.create(true);
AssetManager.window_library.add(new WindowAsset {
    id = pWindowID, icon_path = pWindowIcon
});
```

## WindowMetaTab / ButtonsContainer
- ソース: `WindowMetaTab.cs / WindowMetaTabButtonsContainer.cs`
- 役割: UnitWindow 等の上下/側面に並ぶタブボタン群とコンテンツ切替を管理。
- ライフサイクル: `Awake(init) → OnEnable(refillTabsWithContent + initialTabAction) → OnDisable(hideAllTabContent)`

### 主要メンバー
- `tab_default / _tabs / _tabs_with_content / _tab_last`
- `tab_elements (List<Transform>)`
- `toggleActive(bool) (CanvasGroup alpha/interactable/blocksRaycasts)`
- `addTabContent() / startTabAction() / reloadActiveTab()`
- `addTabShowCallback() / addTabHideCallback()`

### 流用・拡張の指針
タブへ中身を紐づけるなら addTabContent() を使い、表示可否は gameObject.SetActive と toggleActive() の両方を揃えます。スプライトは ui/tab_button_vertical_selected / ui/tab_button_vertical。

### 注意点・落とし穴
init() は Awake() で1回だけ _initialized=true になり、その時点の子要素しか _tabs に集めません。公式タブ列は高さ225・セル22×22（有効タブ10件でほぼ上限）のため、11件目を足すと枠外へはみ出します。

```csharp
if (tab.gameObject.activeSelf && tab.getState() && tab.tab_elements.Count != 0)
{
    _tabs_with_content.Add(tab);
}
```

## StatsWindow / StatsRowsContainer
- ソース: `StatsWindow.cs / StatsRowsContainer.cs`
- 役割: ユニット・王国・都市・亜種などメタ画面の情報表示と行生成プールを担当。
- ライフサイクル: `Awake(init) → OnEnable(showStats + StartCoroutine(showRows)) → OnDisable(clear)`

### 主要メンバー
- `meta_type (override 必須)`
- `stats_rows_container (FindRecursive("content_stats"))`
- `showStatRow(id, value, color, metaType, metaId, ...)`
- `tryToShowMetaKingdom / tryToShowActor / tryToShowMetaSpecies`
- `ObjectPoolGenericMono<KeyValueField> ("ui/KeyValueFieldStats")`

### 流用・拡張の指針
標準的な情報行を増やすなら showStatRow() に合わせると、ホバー詳細やクリック遷移までバニラと同じ操作感になります。

### 注意点・落とし穴
showRows() は毎フレーム1行ずつ SetActive(true) するコルーチンです。OnEnable 直後のフレームでは後続行がまだ非アクティブです。OnDisable() で _stats_pool.clear() と stats_rows.Clear() が走ります。

```csharp
private IEnumerator showRows() {
    foreach (KeyValueField stats_row in stats_rows) {
        stats_row.gameObject.SetActive(true);
        yield return CoroutineHelper.wait_for_next_frame;
    }
}
```

## KeyValueField
- ソース: `Assembly-CSharp/KeyValueField.cs`
- 役割: 統計テーブルやメタ画面の1行UI（交互背景色・ホバー強調・値クリック）。
- ライフサイクル: `Awake(listener登録) → OnEnable(言語チェック・偶奇色) → OnDisable(コールバック全消去)`

### 主要メンバー
- `even_color (#30322B) / odd_color (透明) / highlight_color (#111111)`
- `name_text / value / icon / icon_secondary / background`
- `on_hover_value / on_hover_value_out / on_click_value`
- `setMetaForTooltip(metaType, metaId, tooltipId, dataGetter)`

### 流用・拡張の指針
独自UIをバニラ色へ馴染ませる実測値：偶数行 #30322B、ホバー #111111、ラベル #ADADAD、値 #FFBC66。偶数/奇数は 0 始まりで index % 2 != 0 が偶数色。

### 注意点・落とし穴
OnDisable() で on_hover_value / on_hover_value_out / on_click_value をすべて null クリアします！初回生成時に1回だけ代入すると、ウィンドウ再オープン時に反応しません。

```csharp
private void OnDisable() {
    on_hover_value = null;
    on_hover_value_out = null;
    on_click_value = null;
}
```

## AugmentationsEditor / TraitsEditor
- ソース: `BaseAugmentationsEditor.cs / AugmentationsEditor.cs / TraitsEditor.cs`
- 役割: 特性・装備・計画・レイン編集のジェネリック基底クラス群。
- ライフサイクル: `Awake(create) → OnEnable(reloadButtons → checkEnabledGroups → updateStats)`

### 主要メンバー
- `_groups_initialized (groupsBuilder は初回1回のみ)`
- `dict_groups / all_augmentation_buttons`
- `rain_editor / rain_editor_state`
- `editorButtonClick() / metaAugmentationClick() / rainAugmentationClick()`
- `filter_traits / filter_trait_groups / edited_marker_augmentation`

### 流用・拡張の指針
Harmony で editorButtonClick を狙う場合、具象クラスから閉じた AugmentationsEditor<,,,,,,> を辿って重複排除します（ActorTraitsEditor と SubspeciesBirthTraitsEditor が同一基底を共有）。

### 注意点・落とし穴
editorButtonClick は !Config.hasPremium で premium_menu へ飛ばし、can_be_given=false を弾きます。show_in_meta_editor を動的に変えたら _dirtyEditors 方式で遅延再構築し、直後に ReapplyTraitFilter -> checkEnabledGroups を呼ぶ必要があります。

```csharp
if (!Config.hasPremium) {
    ScrollWindow.showWindow("premium_menu");
} else if (pButton.augmentation_button.getElementAsset().can_be_given) {
    if (rain_editor) rainAugmentationClick(pButton);
    else metaAugmentationClick(pButton);
    reloadButtons();
}
```

## AugmentationButton<T>
- ソース: `Assembly-CSharp/AugmentationButton.cs`
- 役割: 特性・装備・計画などのアイコンボタン共通基底。選択・ロック・ドラッグ対応。
- ライフサイクル: `Awake(create + DraggableLayoutElement 連結) → load(asset)`

### 主要メンバー
- `augmentation_asset / is_editor_button`
- `transform.Find("TiltEffect/icon") / locked_bg`
- `Toolbox.color_augmentation_selected (白) / unselected (0.7) / black`
- `Toolbox.color_log_warning (#FF8686)`
- `DraggableLayoutElement.start_being_dragged`

### 流用・拡張の指針
公式の色規律（選択中=白、未選択=0.7、未解禁=黒、警告枠=#FF8686、通常選択枠=#7FFF75AA、強制除去枠=#FF182AAA）を流用すると視認性が揃います。

### 注意点・落とし穴
子要素パス "TiltEffect/icon" と "TiltEffect/locked_bg" を決め打ちで Find() しています。独自Prefab化時は階層名を完全一致させる必要があります。

```csharp
image = transform.Find("TiltEffect/icon").GetComponent<Image>();
locked_bg = transform.Find("TiltEffect/locked_bg").GetComponent<Image>();
locked_bg.gameObject.SetActive(false);
```

## GeneEditor / ChromosomeElement
- ソース: `GeneEditor.cs / ChromosomeElement.cs`
- 役割: 亜種ウィンドウ内の染色体・座位（Locus）・遺伝子プール編集画面。
- ライフサイクル: `OnEnable(load) → init(プール作成・全遺伝子ボタン生成) → OnDisable(clear)`

### 主要メンバー
- `_pool_elements_chromosomes / _pool_elements_loci`
- `_dictionary_gene_buttons / _selected_locus / _selected_chromosome`
- `clickChromosome() / clickGeneAssetAction() / chromosomeUpdatedEvent()`
- `selection_locus / selection_gene_asset`

### 流用・拡張の指針
遺伝子編集後の更新順は setDirty() → recalculate() → genesChangedEvent() → eventGMO() → showGenes() を守ります。

### 注意点・落とし穴
バニラ本体の GeneEditor.Update() は getCurrentGeneAssetButton() が null を返し得るのに無チェックで .transform.position を参照します。さらに '\0' の genetic_code_* を持つ空遺伝子でツールチップ例外も起きます。

```csharp
GeneButton currentGeneAssetButton = getCurrentGeneAssetButton();
selection_gene_asset.gameObject.transform.position =
    currentGeneAssetButton.transform.position;
```

## Tooltip / TooltipData
- ソース: `Tooltip.cs / TooltipData.cs`
- 役割: 全UI共通のツールチッププール・レイアウト計算・寿命管理。
- ライフサイクル: `Tooltip.show() → clear() → asset.callback → ForceRebuildLayoutImmediate → hide(data.Dispose)`

### 主要メンバー
- `_dict_tooltips (種別IDごとの静的キャッシュ)`
- `TooltipData : IDisposable（hide時に全参照を null 化）`
- `_last_object / _clear_timeout (0.2s)`
- `pool_traits_actor / pool_icons / pool_equipments_actor`
- `TOOLTIP_WIDTH = 113 / CURSOR_MARGIN = 25`

### 流用・拡張の指針
カスタムツールチップは AssetManager.tooltips に登録し、表示時には必ず毎回 new TooltipData { ... } を渡します。

### 注意点・落とし穴
Tooltip.hide() が data?.Dispose() を呼んで全フィールドを null 化（CustomDataContainer も Release）します。使い回すと2回目ホバーから空表示または NRE で落ちます。

```csharp
public void hide() {
    clearHideTimer();
    gameObject.SetActive(false);
    _clear_timeout = 0f;
    _sim_tooltip = false;
    data?.Dispose();
    data = null;
}
```

## ObjectPoolGenericMono<T>
- ソース: `Assembly-CSharp/ObjectPoolGenericMono.cs`
- 役割: StatsRowsContainer・GeneEditor・Tooltip 内部で多用される汎用 MonoBehaviour プール。
- ライフサイクル: `new ObjectPoolGenericMono(prefab, parent) → getNext() → clear() / release()`

### 主要メンバー
- `_elements_total / _elements_inactive (Queue<T>)`
- `getNext() / release(el, pDisable)`
- `clear(pDisable) / sortElements()`
- `getFirstActive() / getListTotal()`

### 流用・拡張の指針
Instantiate / Destroy の繰り返しを避け、ObjectPoolGenericMono<T> を使えば GC 負荷とレイアウト乱れを抑制できます。

### 注意点・落とし穴
release() は _parent_transform.gameObject.activeInHierarchy が true のときだけ SetAsLastSibling() を実行します。また getFirstActive() は境界チェック無しで _elements_total[0] を返します。

```csharp
public void release(T pElement, bool pDisable = true) {
    if (_parent_transform.gameObject.activeInHierarchy) {
        pElement.transform.SetAsLastSibling();
    }
    if (!_elements_inactive.Contains(pElement))
        _elements_inactive.Enqueue(pElement);
}
```

## PowerButton / PowersTab / ScrollableButton
- ソース: `PowerButton.cs / PowersTab.cs / ScrollableButton.cs`
- 役割: 下部ツールバー・左ウィンドウ一覧・スクロール内ボタンの入力とドラッグ制御。
- ライフサイクル: `PowerButton.OnEnable(init) → PowersTab.Start(findNeighbours) → OnDestroy(リスト解除)`

### 主要メンバー
- `type (Active / Special / Shop) / drag_power_bar`
- `PowerButton.power_buttons / toggle_buttons / actor_spawn_buttons`
- `OnScroll() は draggingBarEnabled() 時のみ転送`
- `ScrollableButton は Start() で親 ScrollRect/ScrollRectExtended を取得`

### 流用・拡張の指針
スクロールビュー内に自作ボタンを並べる場合は本体部品 ScrollableButton を AddComponent すると、ホイール転送とドラッグ中の誤クリック防止が得られます。

### 注意点・落とし穴
PowerButton.OnEnable() は type == Active かつ名前に "Button" を含むと色とアイコンを強制的に灰色 (0.5, 0.5, 0.5) に落とします。また drag_power_bar=false のとき OnScroll がホイールを吸収します。

```csharp
if (type == PowerButtonType.Active && godPower != null) {
    if (gameObject.name.Contains("Button")) {
        Color color = new Color(0.5f, 0.5f, 0.5f, 1f);
        _image.color = color;
        icon.color = color;
    }
}
```


---

# 03. そのままやってはいけないこと（14の地雷・アンチパターン）

本体コード（Assembly-CSharp）および既存MOD（AllEditor / PowerBox / SandboxScrollFix / ModExample / ChineseName）の実読に基づく注意点一覧。

## 01. [クラッシュ・例外] TooltipData インスタンスを使い回す
- 根拠ソース: `Tooltip.cs:713 / AllEditor OfficialUi.cs`
- 現象: 1回目のホバーは正常だが、2回目以降が空表示になり、showGene 等で NullReferenceException が発生する。
- 原因: Tooltip.hide() が data?.Dispose() を呼び、中の gene / trait / actor / locus / CustomDataContainer をすべて null 化・プール返却するため。
- 回避策: hoverAction のラムダ内で毎回 new TooltipData { ... } を生成して渡す。

NG 例:
```csharp
var data = new TooltipData { gene = g };
tip.setHoverAction(() => Tooltip.show(this, "gene", data));
```

OK 例:
```csharp
tip.setHoverAction(() => Tooltip.show(this, "gene", new TooltipData { gene = g }));
```

## 02. [副作用・波及] Config.hasPremium をグローバルに true へ書き換える
- 根拠ソース: `AllEditor LockUnlock.cs / AugmentationsEditor.cs`
- 現象: UI編集ロック解除のつもりでも、神パワー・広告タイマー・マップ生成テンプレート・呪いの世界の実績判定まで全系統に波及する。
- 原因: Config.hasPremium は UI 以外でもゲーム中の至るところで参照されているグローバルフラグだから。
- 回避策: Harmony Transpiler で対象クリック経路の get_hasPremium 呼び出しだけを差し替え、置換件数 0 件時は LogError を出す。

## 03. [静かに壊れる] PowerButton の GameObject 名に "Button" を含める
- 根拠ソース: `PowerButton.cs`
- 現象: Active タイプのカスタムボタンだけアイコンと背景が勝手に暗い灰色になる。
- 原因: PowerButton.OnEnable() に gameObject.name.Contains("Button") で色を (0.5, 0.5, 0.5, 1) に落とす分岐がハードコードされているため。
- 回避策: PowerButton（特に Active）の GameObject 名（＝godPower.id）には "Button" を含めない。

## 04. [静かに壊れる] KeyValueField のイベントを初回生成時に1回だけ代入する
- 根拠ソース: `KeyValueField.cs`
- 現象: ウィンドウを閉じて開き直すと、ホバーツールチップやクリック処理が一切発火しなくなる。
- 原因: KeyValueField.OnDisable() が on_hover_value / on_hover_value_out / on_click_value を毎回 null クリアするため。
- 回避策: OnEnable() または毎回の行バインドでイベントを張り直す。

## 05. [クラッシュ・例外] Harmony.PatchAll() で全パッチを一括適用する
- 根拠ソース: `AllEditor Main.cs / ChineseName ModClass.cs`
- 現象: ゲーム更新で1つのメソッド名が変わった瞬間、他の無関係なパッチまで全滅する。
- 原因: PatchAll() は途中で例外を投げると後続のパッチ適用処理を中断してしまう。
- 回避策: パッチクラスごとにループし、try/catch 内で harmony.CreateClassProcessor(type).Patch() を実行する。

## 06. [クラッシュ・例外] GeneEditor や空遺伝子のツールチップ例外を放置する
- 根拠ソース: `GeneEditor.cs / NucleobaseHelper.cs / AllEditor RenderGuard.cs`
- 現象: 空遺伝子や特殊座位を触ると GeneEditor.Update() の NRE、または NucleobaseHelper.getFullNucleobaseName('\0') 由来の ArgumentOutOfRangeException で落ちる。
- 原因: getCurrentGeneAssetButton() 無チェック参照と、show_genepool_nucleobases=false の遺伝子で genetic_code_* が '\0' のまま残る仕様による。
- 回避策: null ガード・locus_index 範囲検証・NucleobaseHelper での異常文字フォールバックを常時入れておく。

## 07. [クラッシュ・例外] 非アクティブUI上のコンポーネントの Awake() 完了を仮定する
- 根拠ソース: `SandboxScrollFix Main.cs (Sandbox.UI.ForcedGeneInput)`
- 現象: 別タブを一度も開かずに操作すると、そのタブ内の static 参照が null のままで NRE になる。
- 原因: Unity は非アクティブな GameObject に付いたコンポーネントの Awake() を、初めてアクティブになるまで遅延するため。
- 回避策: タブをまたいで参照されるコンポーネントは遅延初期化（未初期化なら明示的に Init()）か、Awake 依存を排除する。

## 08. [設計アンチパターン] content.transform.DetachChildren() で中身を張り替える
- 根拠ソース: `PowerBox EditResourcesWindow.cs`
- 現象: ウィンドウを開くたびに Unity オブジェクトがシーンに残り続け、メモリリークと処理落ちを起こす。
- 原因: DetachChildren() は親子関係を外すだけで Destroy() やプール返却をしないため。
- 回避策: ObjectPoolGenericMono<T> を再利用するか、確実に Destroy() して管理する。

## 09. [設計アンチパターン] Update() の固定フレーム待ちで他MODとの干渉を避ける
- 根拠ソース: `PowerBox PowerBox.cs (_lateInitCounter++ == 120)`
- 現象: フレームレートやPCスペック・ロード順によって初期化タイミングがずれたり位置が崩れる。
- 原因: 120フレーム待機というマジックナンバーで他MOD（CollectionMod）のボタン生成を待っているため。
- 回避策: PostInit() や対象ウィンドウの Start / OnEnable / Harmony Postfix、LayoutGroup による相対配置で解決する。

## 10. [設計アンチパターン] GameObject.Find() で他画面のPrefabを拾ってくる
- 根拠ソース: `PowerBox EditResourcesWindow.cs`
- 現象: 対象オブジェクトが非アクティブだったり名前変更された瞬間に null になり、ウィンドウ構築が失敗する。
- 原因: GameObject.Find("NameInputElement") はアクティブなシーン全体から文字列一致で探す脆弱なAPI。
- 回避策: Resources.Load<T>() や NML の ResourcesFinder / Prefab ライブラリ、明確なコンポーネント参照から取得する。

## 11. [静かに壊れる] WindowMetaTabButtonsContainer へ Awake 後にタブを素追加する
- 根拠ソース: `WindowMetaTabButtonsContainer.cs / AllEditor TabLayoutFix.cs`
- 現象: タブ切替時に非表示にならない・11個目のタブがウィンドウ枠の下へはみ出す。
- 原因: Awake() の init() が1回きりで _tabs を確定させ、公式コンテナも高さ225・セル22×22（10件上限付近）の固定レイアウトなため。
- 回避策: タブ登録時に _tabs と container の整合を取り、件数増加時はセル高さを有効件数へ合わせる。

## 12. [静かに壊れる] ObjectPoolGenericMono を非アクティブ解放 / 境界未確認で getFirstActive()
- 根拠ソース: `ObjectPoolGenericMono.cs`
- 現象: 再表示したときに並び順が狂う、または 0 件時に IndexOutOfRangeException で落ちる。
- 原因: release() は activeInHierarchy が true のときだけ SetAsLastSibling() を実行し（非アクティブ解放ではスキップ）、getFirstActive() は _elements_total[0] を無検査で返すため。
- 回避策: 要素数を確認してから取得し、並び順が重要なプールは表示中に再配置するか SetSiblingIndex する。

## 13. [副作用・波及] BaseUnlockableAsset.isAvailable() や反対特性解除を常時ONにする
- 根拠ソース: `AllEditor LockUnlock.cs / BaseUnlockableAsset.cs`
- 現象: unlock() が早期 return して正規の解禁進捗が保存されなくなる。さらに反対特性解除が自律シミュレーションまで壊す。
- 原因: UI判定とシミュレーション判定が同じメソッド（isAvailable / hasOppositeTraits / canAddTrait）を共用しているため。
- 回避策: EditorClickDepth / SuppressAvailableDepth のような深度カウンタを Prefix/Finalizer で立て、エディタ操作中・非unlock中だけに限定する。

## 14. [静かに壊れる] ScrollableButton 付け忘れ / MonoBehaviour.Update() への [Hotfixable] / has_locales=false 装備
- 根拠ソース: `PowerButton.cs / ScrollableButton.cs / ModExample / LockUnlock.cs`
- 現象: ホイールが詰まる / ホットリロードが効かない / 隠し装備ホバーで ArgumentNullException。
- 原因: OnScroll は drag_power_bar=false で親へ転送せず、NMLホットフィックスは Unity 呼び出し非対応。has_locales=false 装備は getLocaleID() が null。
- 回避策: スクロール内ボタンには ScrollableButton を付与し、ホットリロード処理は別メソッドへ分離、ロケールIDは null フォールバックを入れる。


---

# 04. 既存MODの実装比較（arurion氏 AllEditor 全構成＋他3系統）

## AllEditor 全12ファイル構成（計 13,487 行）

| ファイル | 行数 | 役割 | 主な対象クラス・手法 |
|---|---:|---|---|
| `Main.cs` | 116 | エントリー・パッチ個別適用・EditorWindow作成 | `BasicMod<Main>, CreateClassProcessor, WindowToolbar` |
| `EditorWindow.cs` | 458 | SingleAutoLayoutWindow ベースの独自編集画面 | `SingleAutoLayoutWindow<EditorWindow>` |
| `WindowButtons.cs` | 348 | 公式詳細ウィンドウへの編集タブ/ボタン差し込み | `UnitWindow, SubspeciesWindow 等` |
| `MetaPages.cs` | 2780 | 王国・都市・文化・宗教・言語・氏族・同盟・時代ページと維持パッチ | `MetaTrait*, Alliance.checkActive, WorldAgeManager, Kingdom/City/Clan lock` |
| `UnitPages.cs` | 2620 | ユニット・亜種・装備6枠・修飾子・染色体サイズ編集と維持パッチ | `Chromosome.load/cloneFrom, Actor.canUseItems/canEditEquipment, ActorEquipmentSlot` |
| `NativeInject.cs` | 2552 | EditorRowButton 等の公式色準拠コンポーネント＆ネイティブ注入 | `KeyValueField色, ScrollableButton, iconArrowDOWN, windowInnerSliced` |
| `LockUnlock.cs` | 1492 | プレミアム/未解禁/フィルタ/反対特性/編集マーカーの局所解除 | `Transpiler(hasPremium), BaseUnlockableAsset, _dirtyEditors, EditorClickDepth` |
| `NativeDirect.cs` | 1330 | 公式詳細画面上の数値行/アイコンのダブルクリック直接編集 | `NativeDirectClick, NativeDirectOverlay, StatsRowsContainer` |
| `RenderGuard.cs` | 567 | アバター描画・空遺伝子ツールチップ等のバニラ例外ガード | `UnitAvatarLoader(FieldRefAccess), NucleobaseHelper, TooltipLibrary.showGene` |
| `OfficialUi.cs` | 543 | 公式アイコン明度・選択枠色・TooltipData生成ヘルパー | `Toolbox.color_augmentation_*, FrameColor` |
| `TabLayoutFix.cs` | 439 | 公式タブ列11件目のはみ出し縮小＆WindowToolbarドラッグ転送 | `TabCellFitUpdater, WindowToolbar, PowerButton.On*Drag` |
| `StatPatch.cs` | 242 | custom_data_float を使った個体/亜種ステータス補正デルタ永続化 | `Actor.data.custom_data_float, forceRecalcBaseStats` |

## 4系統の設計比較

### AllEditor / SandboxScrollFix / UnlockAll
- 作者: arurion
- 主な参照ファイル: `LockUnlock.cs / TabLayoutFix.cs / RenderGuard.cs / OfficialUi.cs / StatPatch.cs`
- 入口・構成: BasicMod<Main> + SingleAutoLayoutWindow<EditorWindow>（全12ファイル・13,487行）
- Harmony方針: クラス単位 try/catch の CreateClassProcessor() + Transpiler（置換0件検知）+ 深度カウンタ（EditorClickDepth / SuppressAvailableDepth）
- UI戦略: 公式色実測値（KeyValueField / AugmentationButton）＋ ScrollableButton ＋ TabCellFitUpdater ＋ TooltipData毎回新規生成
- 真似したい良い設計: 副作用スコープの切り分け、OFF時の元値復元、バニラ自身のバグガード（GeneEditor / NucleobaseHelper / UnitAvatarLoader）が極めて丁寧。
- そのままコピーすべきでない点: Config / アセットフラグ書き換えや 13,000行規模の維持パッチは強力だが、通常の新規コンテンツMODには過剰。必要な技法だけ切り出すべき。

### PowerBox (v1.5.1)
- 作者: Keymasterer, IFailedLife, don_nikon
- 主な参照ファイル: `PowerBox.cs / PowerboxTab.cs / EditResourcesWindow.cs / PreventSettingActorToNullInUiUnitAvatarOnDisablePatch.cs`
- 入口・構成: BasicMod<PowerBox> + ModFeature / ModPowerTabFeature / ModObjectFeature
- Harmony方針: ModFeature 経由でパッチ管理。UiUnitAvatarElement.OnDisable を Transpiler で防ぐなど高度な手法も併用
- UI戦略: TabManager.CreateTab + セクション切替ボタン、独自 WindowBase<T> の手動座標配置（StartXPos / XStep）
- 真似したい良い設計: 多数の GodPower・カスタムボタン・アクターを ModFeature 単位で整理しており、大規模コンテンツ追加MODのディレクトリ設計として見通しが良い。
- そのままコピーすべきでない点: Update() の 120フレーム待機による他MOD位置調整、DetachChildren() によるリーク、GameObject.Find("NameInputElement")、Postfix内での自己 Unpatch は真似すべきでない。

### ModExample
- 作者: Inmny (WorldBoxOpenMods)
- 主な参照ファイル: `ExampleModCode.cs / ExampleAutoLayoutWindow.cs / ExampleTab.cs`
- 入口・構成: BasicMod<ExampleModMain>, IReloadable, IUnloadable
- Harmony方針: イベントハンドラ・NML公式API中心（最小パッチ）
- UI戦略: AutoLayoutWindow<T> / AbstractWideWindow<T> / BeginHoriGroup・BeginVertGroup・BeginGridGroup + TabManager.SetLayout()
- 真似したい良い設計: NML作者自身のリファレンス。[Hotfixable] 制約、LocalizedText の autoField 登録、Prefabライブラリ分離など公式推奨の型が揃っている。
- そのままコピーすべきでない点: 公式画面への大規模注入や 0.50+ 固有のタブ溢れ・TooltipData.Dispose 対策・遺伝子バグガードは含まないため、出発点として読むのが適切。

### ChineseName (v2.5.3)
- 作者: 一米 (WorldBoxOpenMods)
- 主な参照ファイル: `Source/ModClass.cs / NativeOnomastics / NativeNamingTab`
- 入口・構成: BasicMod<ModClass> + OnModLoad() / PostInit() の明確な二段初期化
- Harmony方針: 50超のパッチクラスを配列に列挙し、1つずつ try/catch で CreateClassProcessor().Patch()
- UI戦略: 公式 OnomasticsEditor へのネイティブ拡張、PreparePooledGlyph によるプール再利用対策
- 真似したい良い設計: 長期運用する大規模MODの模範。パッチ失敗時のフォールバックログ、PostInit へのUI・設定分離、自動テストスクリプト（.tests/）の充実度が高い。
- そのままコピーすべきでない点: 命名エンジン規模の抽象化を小規模MODにそのまま持ち込むと過剰設計になる。パッチ分離と二段初期化のエッセンスだけ採用するのが現実的。


---

# 05. コミュニティ・ローダー比較・0.50以降の注意点

## 主要コミュニティ拠点

| 名前 | 分類 | 言語 | 役割 | URL |
|---|---|---|---|---|
| 公式 WorldBox Discord | 開発・情報源 | 英語中心 | リアルタイム相談・最新不具合情報 | https://discord.gg/worldbox |
| WorldBoxOpenMods (GitHub) | 開発・情報源 | 英語・中国語 | NeoModLoader本体・公式サンプル | https://github.com/WorldBoxOpenMods |
| GameBanana (WorldBox) | 配布・共有 | 英語 | コードMOD・テクスチャの主配布場 | https://gamebanana.com/games/8894 |
| Reddit (r/Worldbox) | 配布・共有 | 英語 | 導入トラブル・作品紹介・トレンド | https://www.reddit.com/r/Worldbox/ |
| Steam ワークショップ | 配布・共有 | 多言語 | カスタムマップ・セーブデータ中心 | https://steamcommunity.com/app/1206560/workshop/ |
| WorldBox Wiki (Fandom) | 開発・情報源 | 英語 | 導入手順・ゲーム仕様の基礎資料 | https://the-official-worldbox-wiki.fandom.com/wiki/Modding |
| 日本語Wiki・note・X (#WorldBox) | 日本語圏 | 日本語 | 日本語化情報・導入解説・プレイ事例 | https://note.com/search?q=WorldBox%20MOD&context=note |

### 各拠点の補足

- **公式 WorldBox Discord**: 開発者・ベテランMOD制作者が集まる最前線の場です。大型アップデート直後のAPI変更やHarmonyパッチの書き方は、#modding-talk チャンネルが一番早く共有されます。（参加後に #modding-talk を確認。質問時はゲーム版数とエラーログを添えるのが定番です。）
- **WorldBoxOpenMods (GitHub)**: 現行の主流ローダー NeoModLoader (ModLoader) をはじめ、PowerBoxのソースコードや ModExample テンプレートがオープンソースで公開されている最重要リポジトリ群です。（Releases から最新の NeoModLoader.dll を取得し、ModExample でフォルダ構成を確認できます。）
- **GameBanana (WorldBox)**: WorldBoxの実行系MOD（.dll / ソースMOD）、UI改善、リソースパックが最も整理されて集まっている配布サイトです。対応ゲーム版数や依存ローダーの確認にも使えます。（公開直後のコメント欄で、0.50 / 0.51 での動作報告や互換パッチの有無を確かめられます。）
- **Reddit (r/Worldbox)**: 世界最大のWorldBoxコミュニティです。人気MODの組み合わせ、バニラ更新時の破損報告、初心者向けの導入トラブル解決スレッドが豊富に蓄積されています。（「NeoModLoader」「BepInEx」「mod help」などの検索で過去の不具合事例を拾えます。）
- **Steam ワークショップ**: 基本的にマップやワールドデータの共有が中心です。NeoModLoader自体も登録されていますが、前提手動設定や更新遅延で古いファイルが混ざる点には注意が必要です。（コードMODの配布・検証は GitHub または GameBanana を優先するのがコミュニティの定石です。）
- **WorldBox Wiki (Fandom)**: ゲーム本体のデータ仕様（特性・種族・文化・ワールド法則）と、ローダー移行の経緯や基本導入手順を俯瞰して把握するのに役立ちます。（バニラ側の内部構造と用語を英語名で押さえておくと、逆コンパイル調査が格段に速くなります。）
- **日本語Wiki・note・X (#WorldBox)**: 日本国内ではMOD開発記事はまだ少数ですが、人気MODの導入手順や日本語化ファイルの共有、X（旧Twitter）上でのMOD環境紹介が見られます。（開発そのものの一次情報は英語圏（Discord / GitHub）にあるため、日本語圏は配布・利用側の視点確認に有効です。）

## ローダー比較

| ローダー | 位置づけ | ランタイム | 配置パス |
|---|---|---|---|
| NeoModLoader (NML) | 主流・推奨 | WorldBox特化（.NET / C#） | `worldbox_Data/StreamingAssets/mods/NeoModLoader.dll` |
| NCMS | 旧世代・非推奨 | 旧WorldBox特化 | `旧構成（削除推奨）` |
| BepInEx | 特殊用途・補助 | 汎用Unityフレームワーク | `BepInEx/plugins/*.dll` |

### 特徴と留意点

- **NeoModLoader (NML)**: 現在の標準ローダー。ソースコードの実行時コンパイル、mod.json管理、多言語辞書（Locales）、ゲーム内MOD管理UI、Harmony対応、旧NCMS製MODの一部互換を備えています。 / 注意: 実験モード（Experimental Mode）が必須。旧NCMSファイルが残っていると競合して読み込まれません。
- **NCMS**: 過去の定番ローダーであり、PowerBoxなど歴史的な名作MODの多くがこの時代の設計思想をベースに作られています。 / 注意: 最新の0.50以降では動作せず実質的に保守終了。既存ファイル（NCMS_memload.dll 等）は必ず削除してください。
- **BepInEx**: Unityゲーム全般で使われる低レイヤー基盤。Runtime Unity Editor などのデバッグツールや、純粋なHarmony注入プラグインで利用されることがあります。 / 注意: 0.50以降はUI構造変更の影響でNMLと競合する場合あり。通常のコンテンツ追加MODはNML前提が一般的です。

## NeoModLoader 配置パス（OS別）

- **Windows (Steam)**: `C:\Program Files (x86)\Steam\steamapps\common\worldbox\worldbox_Data\StreamingAssets\mods\` — Steamの「管理 → ローカルファイルを閲覧」から開くと確実です。NML初回起動後、ルート直下にも Mods フォルダが生成されます。
- **macOS**: `worldbox.app/Contents/Resources/Data/StreamingAssets/mods/` — アプリを右クリックし「パッケージの内容を表示」から辿ります。
- **Linux / Steam Deck**: `$HOME/.local/share/Steam/steamapps/common/worldbox/worldbox_Data/StreamingAssets/mods/` — 隠しディレクトリ（.local）配下にあるため、端末または隠しファイル表示を有効にして確認します。

## 0.50 / 0.51（Monolith）以降の注意点

- **[互換性注意] 0.50 / 0.51（Monolith系）での内部仕様変更**: 進化・特性・UIレイアウト・ユニット状態管理などの内部クラスやメソッドシグネチャが大きく刷新されました。0.50未満向けにコンパイルされた古い .dll は例外やUI崩れを起こしやすいため、必ず最新のNMLと対象版数対応の実装を参照してください。
- **[導入必須] 実験モード（Experimental Mode）の再確認**: WorldBoxはゲーム内の「Settings → Experimental Mode」がオンになっていないとMODを読み込みません。大型アップデート後に設定が自動でオフに戻ることがあるため、起動しない時の最初の確認ポイントです。
- **[競合注意] NCMSとの混在禁止**: NeoModLoaderは古い NCMS_memload.dll や旧NCMSフォルダが残っていると正常に起動・ロードできません。新規に開発を始める場合はNML単体のクリーンな環境を前提にしてください。
- **[対象環境] PC（Steam版）が前提**: モバイル版はネイティブなMOD実行が強く制限されており、安定した開発・検証環境はPC版（Steam）に限定されます。Steamの自動更新で環境が壊れないよう、開発中はバックアップを取る習慣が推奨されています。

## 代表的な参考MOD

- **PowerBox** (WorldBoxOpenMods / NeoModLoader): 新しいタブを追加して多数の神の力・災害・王国管理コマンドを拡張する定番MOD。オープンソースで保守されており、UIタブ追加やボタン登録の実装例として最も参照しやすい存在です。 学びどころ: 独自UIタブ、カスタムパワー、既存UIへのボタン組み込み方の学習に向いています。 (https://github.com/WorldBoxOpenMods/PowerBox)
- **CollectionMod Remake** (元作: Dej / 移植: Kideuz / NeoModLoader): レベルや家系図、ユニット直接操作など、WorldBoxをRPG寄りへ大規模に拡張する人気作。NML向けの移植版を追うことで、既存MODを現行バージョンへ適合させる勘所が見えてきます。 学びどころ: カスタムデータの保持、ユニット行動フック、王家・家系データの扱い方の参考になります。 (https://gamebanana.com/mods/search?_sSearchString=CollectionMod)
- **ModernBox 系** (コミュニティ有志 / NeoModLoader / 旧NCMS): 中世ファンタジー前提のWorldBoxに現代兵器・乗り物・建物ツリーを追加する代表格。スプライト差し替えやカスタムアイテム・建築物アセット追加の規模感を知るのに適しています。 学びどころ: 大量アセットの読み込み、AssetManagerへの登録、独自建築・装備ツリーの設計参考になります。 (https://gamebanana.com/games/8894)

---

# 06. AllEditor × 公式コード突き合わせ解析

## 1. 実寸・階層・タブ列マトリクス（C#確定値 vs Prefab記録値）

| 項目 | 公式（C#確定 / Prefab記録） | AllEditor 現行 | 状態 | 備考 |
|---|---|---|---|---|
| decompiled.zip 内の資産範囲 | .cs 2,656件 / .dll 25件 / .png 13件 / .json 3件（.prefab / .unity なし） | NativeInject.cs 等のコメントに Prefab 実測値を記録 | Prefab由来 | RectTransform 実寸の再実測には AssetRipper や UnityExplorer の実行時ダンプが別途必要。 |
| グループ見出しと高さ加算 | AugmentationCategory.LateUpdate: height.y = grid.sizeDelta.y + 15f | AddCategoryHeader(PanelWidth=210, h=15) + EndTileGrid() で手動高さ設定 | 食い違い | 公式は LateUpdate で自動追従。AllEditor は構築時1回計算。 |
| 見出し / カウンター（Prefab実測） | AllEditor 記録: 幅210・高さ15・中央 fontSize5(1-9) / 右端 43.2×14.8 灰0.706 fontSize5(1-8) | 同じ値で再現 | Prefab由来 | C#コード単体では裏取り不可。Prefab 由来定数として扱うこと。 |
| グリッドレイアウト部品 | GridLayoutGroupExtended（rectTransform.sizeDelta = cellSize を強制） | 標準 GridLayoutGroup + 固定 sizeDelta / LayoutElement | 食い違い | 公式独自拡張の座標キャッシュや ShowLayoutGroupGrid デバッグ枠の挙動は標準と異なる。 |
| 特徴9列 / 遺伝子座6列 / 候補8列 | 9列: 19×19, gap 4×4, pad(3,3,4,4) / 6列: 25×25, gap 6×5, pad(0,0,5,5) / 8列: 25×25, gap 0.8×0, pad(0,0,2,0) | BeginTileGrid(9 / 6 / 8) で一致させる設計 | Prefab由来 | 9列時は 9×19+8×4=203 ≤ 内寸204。ボタン内アイコン 22.4×22.4 はセルからはみ出す。 |
| WindowCreator EmptyWindow | Scroll View = 232×270 / Viewport = sizeDelta(30,0), localPos(-131,135) | EditorWindow.Init() で VLG spacing=2.6, padTop/Bottom=10, UpperCenter, childControlWidth=false | 一致/対策済 | WindowCreator.cs の実測コード確定値。 |
| タブ列（高さ・セル・上限） | WindowMetaTabButtonsContainer は縮小処理なし（高さ225・セル22×22 で10件上限） | TabCellFitUpdater が LateUpdate で有効子数に合わせ cellSize.y を切捨縮小 | 一致/対策済 | 11件で 11×22=242 > 225 になり下端がはみ出す。 |
| WindowToolbar（左2列一覧） | Viewport の端揃えなし。scrollToButton() のみ DOTween 制御 | TabLayoutFix.EnsureWindowToolbar で effectiveHeight % pitch 分だけ下端を詰める | 一致/対策済 | drag_power_bar=false の PowerButton はドラッグを親へ転送しないため Prefix 転送が必要。 |

## 2. AllEditor 現行UIで公式と食い違っている箇所・流用落とし穴

### 1. 未解禁×所持中アイコンの色判定が公式と違う
- 根拠: `OfficialUi.cs:35 vs AugmentationButton.cs (updateIconColor)`

公式は !getElementAsset().isAvailable() なら pSelected に関わらず無条件で Toolbox.color_black に落とす。AllEditor の IconColor() は !available && !selected のため、未解禁でも所持中は白（IconSelected）になり公式より明るい。

### 2. OfficialUi.cs の ui/selector 未確認コメントと用途混同
- 根拠: `OfficialUi.cs:385 vs LayoutGroupExt/LayoutGroupExtended.cs:336`

AllEditor は「本体コードに ui/selector の参照は無く実在は未確認」と記述しているが、実際は LayoutGroupExtended.DebugInit() が Resources.Load<RectTransform>("ui/selector") を呼んでいる（ShowLayoutGroupGrid デバッグ用）。公式エディタの選択枠自体は AugmentationEditorButton.selected_icon であり、フォールバックの ui/special/windowInnerSliced とは別物。

### 3. CreateTile / AddToggleTile の二重 Button 構成とスケールズレ
- 根拠: `NativeInject.cs:1498-1502, 1547-1573 vs AugmentationButton.cs:showTooltip`

外側 tile（透明 Button）の内側に公式ボタン official.Object（独自 Button）を ignoreLayout=true で入れ、同じ onClick/toggle を双方の Button.onClick に登録している。さらに公式の showTooltip() はボタン自身を DOScale(0.8f) させるため、親側にある AllEditorTileFrameContainer とサイズ・位置がずれる。

### 4. 選択枠寸法が _tileCell + 4f の一律計算
- 根拠: `NativeInject.cs:1589 vs AugmentationEditorButton.cs`

9列（19px）では 23×23 だが、6列・8列（25px）では 29×29 に一律拡大される。中の公式 TiltEffect/icon は 22.4×22.4 のままのため、列数ごとに余白比が公式の selected_icon と一致しない。

### 5. 行ボタン・押下色・矢印・色直値ハードコード
- 根拠: `NativeInject.cs:24-39, 80-86, 133-152, 1169 vs ColorStyleAsset.cs / KeyValueField.cs`

公式 KeyValueField に押下色 #262822 や windowInnerSliced 枠は無い。また LabelColor/ValueColor は ColorStyleLibrary.m null 回避のため直値固定（#ADADAD/#FFBC66 は一致）。AddButton() は文字列 ">" を渡すが EditorRowButton.Create() が 90°回転した iconArrowDOWN（10×10）へ差し替える。

### 6. 公式ボタン流用時の必須無効化（クリック遷移・EventTrigger・自動解禁）
- 根拠: `EquipmentButton.cs:initTooltip / TipButton.cs:Start / AugmentationButton.cs:showTooltip`

EquipmentButton は TipButton.clickAction に openItemWindow() を足すため Start() 前に showOnClick=false と clickAction=null が必須。TipButton.Start() が EventTrigger を付けるため ScrollableButton を同 GameObject に足さないとホイール/ドラッグが止まる。is_editor_button=true を load() 前に立てないとホバーだけで unlockElement() が勝手に走る。

## 3. AllEditor が必要とする本家コードの仕様

| 領域 | 本家シンボル | 挙動 | 実装上の含意 |
|---|---|---|---|
| ロック・編集制限 | `BaseUnlockableAsset / AugmentationsEditor.editorButtonClick / TraitsEditor.metaAugmentationClick` | isUnlocked()はデバッグ＋呪いの世界込み、isAvailable()は＋実績・探索不要、unlock()はisAvailable()で早期return。editorButtonClickは!Config.hasPremiumでpremium_menuへ飛ばし、can_be_given==falseを拒否。TraitsEditorはcan_be_removed==falseを弾き、付与時にopposite_traitsを除去。 | グローバルに hasPremium や isAvailable() を true にすると他系統・正規解禁を壊す。Transpiler局所置換＋深度カウンタ（EditorClickDepth / SuppressAvailableDepth）が必要。 |
| 編集済みマーカー | `*TraitsEditor.edited_marker_augmentation` | Actor/Birth: "scar_of_divinity"、Subspecies: "gmo"、Clan: "geb"、Language: "divine_encryption"、Culture: "ethno_sculpted"、Religion: "divine_insight"。Kingdom / Equipment / Plot は null。 | onNanoWasModified() 経由で自動付与されるため、マーカーを出したくない編集や除去機能では個別フックが必須。 |
| 装備6枠・修飾子 | `Actor.canUseItems / canEditEquipment / ActorEquipmentSlot / EquipmentEditor.addAugmentation` | canUseItems()・canEditEquipment() はどちらも return asset.use_items; のみ。ActorEquipmentSlot.canChangeSlot() は !getItem().isCursed()、setItem() は既存を takeAwayItem() 後に setUnitHasIt() と setStatsDirty()。公式 EquipmentEditor は生成時に item.addMod("divine_rune") を付与。 | 呪い装備差し替え・非装備種族への装着・純粋な修飾子なし付与を行うにはそれぞれ個別制御が必要。 |
| 個体・亜種ステータス | `Actor.updateStats / Subspecies.recalcBaseStats` | checkMultipliers() は加算合成 T*(1+m)。Subspecies.recalcBaseStats() は health/damage/lifespan/speed >= 1f の最低値クランプ、_cached_metabolic_rate、calculateAgeRelatedStats()（private）を末尾で実行。 | Postfix の乗算デルタは T*(1+m)*(1+d) の複利差が出る。亜種 base_stats 変更時は最低値・代謝キャッシュ・age_adult/age_breeding を meta デルタより前に再計算する必要がある。 |
| 染色体・遺伝子 | `Chromosome.load / GeneEditor.Update / NucleobaseHelper.getFullNucleobaseName` | getXYFromIndex = (i % 6, i / 6)。load() は存在しないMOD遺伝子をスキップし配列が縮む。getFullNucleobaseName() は A/C/G/T 以外で空ID→空文字。GeneEditor.Update() は getCurrentGeneAssetButton() 無チェックで .transform.position 参照。 | 6〜60座の可変サイズ維持・空/特殊遺伝子ツールチップ例外ガード・GeneEditor nullガードが必須。 |
| アバター・描画ガード | `Actor.checkHasRenderedItem / ItemRendering.getItemMainSpriteFrame / UnitAvatarLoader` | getItemMainSpriteFrame() は sprites.Length <= 1 で sprites[0] を無チェック返却。UnitAvatarLoader は _item_sprites[idx] / _item_show_frames[_last_frame_index] を境界未確認参照。checkHasRenderedItem() は !canUseItems() || _is_in_liquid || isEgg() で false。 | 任意装備を任意種族へ着せるMODでは、空スプライト・フレーム数不一致による NRE / IndexOutOfRangeException ガードが不可欠。 |
| 同盟・時代維持 | `Alliance.checkActive / WorldAgeManager.checkAge` | Alliance.checkActive() は生存王国数が 2 未満で false（解散）。WorldAgeManager.checkAge() は id == "age_unknown" のとき list_only_normal.GetRandom() に置換する。 | 1王国同盟や時代固定を保つには、これら判定メソッドへの介入とセーブ読込時の復元が必要。 |


---

# 07. アルゴリズム解析と細かいUIバグ（遺伝子メニューのフォーカス固着原因）

## 1. 遺伝子メニューでカーソルがフォーカス後に戻らない原因と修正

### 01 最有力: showTooltip() と clickAnimation() の Tween 競合 & _default_scale 未同期（本家 + AllEditor）
- 根拠: `AugmentationButton.cs:87-93,125-142 / TipButton.cs:41-48,77-84,131-142 / OfficialUi.cs:351-358`
- 機構: AugmentationButton.initTooltip() は setHoverAction(showTooltip) を pAddAnimation=true（既定）で呼ぶため、ホバー時に showTooltip() と clickAnimation() の両方が連続実行される。showTooltip() が localScale=1 → transform.DOKill() → transform.DOScale(0.8f, 0.1f) を開始した直後、clickAnimation() が localScale=_default_scale*1.1f へ飛ばし、_scale_anim.Kill()（直前の 0.8f Tween は未保持なので消えない）のあと DOScale(_default_scale, 0.1f) を同時実行する。さらに AllEditor の OfficialUi.CreateAugmentationButton() は Instantiate()（ここで TipButton.Awake() が元スケールを _default_scale に記録）の後に localScale=Vector3.one だけ上書きし、tip.setDefaultScale(Vector3.one) を呼ばない（本家 LocusElement.cs:155 は呼んでいる）。OnHoverOut 側にはスケール復帰処理がない。
- 修正: Instantiate 後に tip.setDefaultScale(Vector3.one) を呼ぶ。さらに GeneButton のホバー縮拡の競合を避けるには、tip.setHoverAction(btn.showTooltip, pAddAnimation: false) として clickAnimation を外すか、OnPointerExit / OnDisable で transform.DOKill() して localScale = Vector3.one に戻す。

```csharp
// OfficialUi.CreateAugmentationButton (修正案)
button.transform.localScale = Vector3.one;
if (tip != null) {
    tip.setDefaultScale(Vector3.one);
    tip.showOnClick = false;
    tip.clickAction = null;
    // 競合する clickAnimation を外す（または OnPointerExit で復帰）
    tip.setHoverAction(button.showTooltip, false);
}
```

### 02 有力: 公式 Button の Navigation.Automatic / Transition が未解除（Selected 残留）（AllEditor）
- 根拠: `NativeInject.cs:1529,1547-1573 / OfficialUi.cs:341-378`
- 機構: AllEditor/Code/ 全体で navigation や EventSystem.current.SetSelectedGameObject(null) を呼ぶ箇所が 0 件。外側の tile.Button（NativeInject.cs:1529）だけは transition = None だが、内側の official.Button（GeneButton 等）はプレハブの Navigation / Transition をそのまま引き継ぐため、一度フォーカス・クリックすると EventSystem.currentSelectedGameObject に残り続け、見た目上「フォーカス状態」から抜けないことがある。
- 修正: CreateAugmentationButton() 内で official.Button の navigation を Mode.None に設定し、必要なら transition = Selectable.Transition.None に揃える。クリック直後または Rebuild() 前に currentSelectedGameObject が破棄対象配下なら SetSelectedGameObject(null) で明示解除する。

```csharp
var btn = button.button ?? button.GetComponent<Button>();
if (btn != null) {
    btn.navigation = new Navigation { mode = Navigation.Mode.None };
    btn.transition = Selectable.Transition.None;
}
```

### 03 確定: official != null で TooltipHover 不付与 + TipButton に OnDisable なし + Rebuild で未非表示（AllEditor + 本家）
- 根拠: `NativeInject.cs:768-796,1684 / TipButton.cs:144-158 / UnitPages.cs:2000,2081`
- 機構: NativeInject.CreateTile() は if (official == null) のときだけ OnDisable() で Tooltip.hideTooltip() を呼ぶ TooltipHover を付ける。遺伝子タイルは official != null なので TipButton が担当するが、TipButton.cs には OnDisable() が無く OnDestroy() でも _scale_anim.Kill() のみ。UnitPages.BuildGenes() が座や候補のクリック直後に w.Rebuild() を呼ぶと、NativeInject.Rebuild() は Tooltip.hideTooltipNow() を呼ばず child.SetParent(null); Destroy(child.gameObject); を実行する。Unity は破棄時に PointerExit を送らないため、ツールチップと _last_object（破棄済み参照）が残留する。
- 修正: NativeInject.Rebuild() の子破棄ループ前に Tooltip.hideTooltipNow() を呼ぶ。加えて official タイルにも最小の OnDisable ガード（ホバー中なら hideTooltip + scale 復帰）を足す。

### 04 本家側: GeneEditor.Update() の null 未チェック & empty 遺伝子不在（本家）
- 根拠: `GeneEditor.cs:124-139,233-251 / LockUnlock.cs:1306-1375`
- 機構: 本家 GeneEditor.loadGeneButtons() は item.is_empty を辞書 _dictionary_gene_buttons から除外するにもかかわらず、Update() は currentGeneAssetButton.transform.position を null チェック無しで毎フレーム参照するため、空座を選ぶと毎フレーム NRE になり選択枠更新が壊れる。AllEditor は LockUnlockGeneEditorUpdateGuardPatch で回避済み。
- 修正: AllEditor の既存ガードパッチは有効。本家 GeneEditor を直接触る他MODでも必ず getCurrentGeneAssetButton() の null ガードを入れる。

## 2. その他の細かいUIバグ

| 対象 | 問題 | 根拠 | 修正 |
|---|---|---|---|
| AllEditor | 外側 tile.Button と内側 official.Button への二重リスナー登録 — AddToggleTile() / CreateTile() の双方で、外枠 Button と内側 official.Button の両方に同じ toggle / onClick を登録している。通常は内側が raycast を吸うが、配置ズレや透過状態の変化で二重発火するリスクがある（トグルの場合は2回反転して無反応に見える）。 | `NativeInject.cs:1498-1502, 1565-1572` | official != null の場合は内側 official.Button のみに登録し、外側 tile.Button.interactable = false（または raycastTarget = false）にする。 |
| 本家 | Tooltip.show() の中クリック判定ミス（Button(1) 重複） — Input.GetMouseButton(0) || Input.GetMouseButton(1) || Input.GetMouseButton(1) と記述されており、中クリック（2）のドラッグ中にツールチップ表示を抑制できていない。 | `Tooltip.cs:176` | 本家不具合として認識し、中ドラッグ操作を伴うカスタムUIでは独自に Tooltip.hideTooltipNow() を呼ぶ。 |
| 本家 | Tooltip.getDirection() 非タッチ時の上下フリップが死んでいる — tooltipDirection = ((!flag2) ? (tooltipDirection | TooltipDirection.Down) : (tooltipDirection | TooltipDirection.Down)); と両分岐が Down になっているため、画面上端でも非タッチ時は上に反転しない。 | `Tooltip.cs:438` | 画面上端に近い自作要素のツールチップ位置ズレは本家由来の仕様として扱うか、必要なら Harmony で補正する。 |
| AllEditor | 「最後の染色体を削除」後に選択インデックスが残る — sub.nucleus.chromosomes.RemoveAt(...) 後に _geneChromIndex / _geneLocusIndex を -1 に戻さない。描画時は >= Count ガード（:2030）で落ちないが、直後に「染色体を追加」すると以前の選択座が勝手に復活する。 | `UnitPages.cs:2020-2025` | 最後の染色体を削除したときに _geneChromIndex >= Count なら _geneChromIndex = -1; _geneLocusIndex = -1; にリセットする。 |
| AllEditor | 空虚座へ変換しても裏の genes[locus] が残る — SetLocusType(Empty) は _loci_empty へ追加するだけで chrom.genes[locus] を "empty" にクリアしない。後で通常座へ戻すと、以前入っていた遺伝子がサイレントに復活する。また SetLocusTypeRaw は AccessTools.Field を毎回検索している（ChromosomeColumnsField はキャッシュ済みなのに不統一）。 | `UnitPages.cs:2115-2147` | 空虚座変換時に意図どおりクリアするかUI注記を明示する。_loci_amplifiers / _loci_empty の FieldInfo は static readonly でキャッシュする。 |
| AllEditor | StatPatch Postfix の空 catch による例外黙殺 — 並行ジョブ対策として空 catch (Exception) で全例外を握り潰しているため、統計キー不正やアセット未登録が起きてもログに出ず原因追跡が困難。 | `StatPatch.cs:221-224, 237-240` | 少なくとも初回・一定回数制限付きで Debug.LogWarning を出す（またはデバッグフラグ時のみ出力）。 |

## 3. アルゴリズム解析とバグ・設計差

| 領域 | 種別 | 項目 | 根拠 | 要旨 | 含意 |
|---|---|---|---|---|---|
| Chromosome (本家) | 重大な挙動差 | combineBonusesForSides() が累積 pBaseStatsMain 全体を半減する | `Chromosome.cs:426-446` | is_bonus_male / is_bonus_female 座が isNextToBad のとき、その座に隣接する4座のボーナスだけでなく、同じ染色体でそれまでに合算された pBaseStatsMain 全体を 0.5 倍（整数は Floor）してしまう。 | 遺伝子の並び順（前の座か後の座か）で最終ステータスが変わる。AllEditor のプレビューや最適化アルゴリズムを自作する際は本家どおりの走査順を再現する必要がある。 |
| Chromosome (本家) | 仕様 quirks | getBonusesFromGene() のフル相乗2倍化と bad 相殺 | `Chromosome.cs:457-497` | isNextToBad のときはフル相乗が取り消され getHalfStats() / getHalfStatsMeta() のみ加算。非 bad かつ hasFullSynergy && !synergy_sides_always のときは base_stats と base_stats_meta を 2 回 merge（×2）。 | 増幅座（synergy_sides_always）自体は2倍にならないが、周囲4方向の強制接続を成立させるために機能する。 |
| Chromosome (本家) | 仕様 quirks | 増幅座 / 常時相乗遺伝子どうしは互いに接続しない | `Chromosome.cs:1040-1043` | hasSynergyConnection() 内の if (!flag2 & flag & flag3) return false; により、両方とも増幅座または synergy_sides_always の場合は（どちらかが is_bad でない限り）接続が拒否される。 | 増幅座を2つ隣接させても相乗チェーンは増えない。配置エディタや自動最適化ツールはこの制約を前提に設計する。 |
| Chromosome (本家) | デッドコード | canBeConnectedTo() は常に false を返すスタブ | `Chromosome.cs:891-904` | if (!geneAt.is_empty) { _ = geneAt2.is_empty; } return false; と書かれており、常に false。接続判定には必ず hasSynergyConnection() 系を使うこと。 | メソッド名から流用すると完全に無力化される。 |
| Chromosome (本家) | データ破損リスク | load() で未登録 MOD 遺伝子をスキップすると座番号がずれる | `Chromosome.cs:260-273` | AssetManager.gene_library.get(item) が null だと genes.Add() を飛ばす一方、_loci_amplifiers / _loci_empty は元のインデックスのまま AddRange するため、削除した MOD 遺伝子の後ろの座種別がすべてズレる。 | カスタム遺伝子 MOD を外したセーブでは empty へ置換する保護パッチがないと配置が壊れる。 |
| Chromosome (本家) | クラッシュ | mutateRandomGene() は全座特殊座だと空プールで GetRandom() | `Chromosome.cs:775-789` | 通常座だけを listPool に集め、Count == 0 チェック無しで listPool.GetRandom() を呼ぶ。AllEditor 等で全座を増幅座・空虚座にできる環境では突然変異時にクラッシュする。 | 突然変異の可能性がある種では通常座を最低1つ残すか、Prefix で listPool 相当が空ならスキップする。 |
| Chromosome (本家) | クラッシュ | getNotConnectedText() の Length 0 例外 | `Chromosome.cs:718-731` | 剰余計算 (pTime + pChar * 100) * 8.0 % fullNucleobaseName.Length を実行。空文字（"\0" 等）が返るとゼロ除算 / IndexOutOfRangeException になる。 | AllEditor の RenderGuard（NucleobaseNameGuardPatch / GeneTooltipGuardPatch）がこの事故を防いでいる。 |
| Chromosome (本家) | 固定制約 | 格子幅は 6 列固定・isForcedSynergyAt は null 非安全 | `Chromosome.cs:127-138, 733-743` | getIndexFrom は pX + pY * 6、getXYFromIndex は % 6 / / 6 がハードコード。isForcedSynergyAt は getGeneAt(pX, pY).synergy_sides_always を null チェック無しで読む。 | AllEditor の ResizeChromosome() が 6 刻み（6〜60）に丸め、SyncChromosomeColumns() で _columns = genes.Count / 6 に同期しているのはこのため。 |
| StatPatch (AllEditor) | 数式差 | 2パス適用と本家 checkMultipliers() との複利差 | `StatPatch.cs:61-136` | pass 0 で乗算デルタ（actor.stats[target] += actor.stats[target] * v）、pass 1 で加算デルタを適用し辞書順の不定性を排除。ただし本家加算乗算 T*(1+m) に対し Postfix は複利 T*(1+m)*(1+d) になる。 | 逆算（SetActorStat）は Postfix 後の値を前提に整合する設計。Subspecies 側は base_stats → clamp(>=1f) → _cached_metabolic_rate → calculateAgeRelatedStats() → base_stats_meta の順を守り、年齢派生値の上書き消失を防いでいる。 |
| UnitPages (AllEditor) | 最適化設計 | GenesChanged() は本家 genesChangedEvent() を回避 | `UnitPages.cs:2256-2262` | 本家の genesChangedEvent() は所属ユニット全回復＋混乱を走らせて重いため、AllEditor は sub.nucleus.setDirty(); sub.forceRecalcBaseStats(); のみを呼ぶ。 | 編集レスポンスは快適だが、eventGMO()・実績チェック・一部の再構築副作用は発火しない。必要なら手動で呼ぶ。 |
| LockUnlock (AllEditor) | 安全設計 | 参照カウント + Harmony Finalizer による共有アセット退避復元 | `LockUnlock.cs:1123-1175` | ActorTrait は全個体共有シングルトンのため、相反特性バイパスや traits_to_remove 無効化を EditorClickDepth > 0 中だけ有効にし、再入カウント付き・例外時も走る Finalizer で復元する。 | AssetManager 配下の共有オブジェクトを一時的に書き換える MOD にそのまま応用できる優良パターン。 |


---

# 08. 強制編集トグル設計・全マーカー対策・公式UI直接活用マップ

## 1. 「神代の傷痕」以外の編集マーカー自動付与（全9経路）

| エディタ | 経路 | 自動付与されるもの | 根拠 | 現行AllEditor | 備考 |
|---|---|---|---|---|---|
| `ActorTraitsEditor` | edited_marker_augmentation | `scar_of_divinity（神代の傷痕）` | `ActorTraitsEditor.cs:11 / LockUnlock.cs (4f0a744)` | 4f0a744 対策済 | force 時だけ getter が null を返すため自動付与が止まる。 |
| `SubspeciesBirthTraitsEditor` | edited_marker_augmentation | `scar_of_divinity（神代の傷痕）` | `SubspeciesBirthTraitsEditor.cs:11 / LockUnlock.cs (4f0a744)` | 4f0a744 対策済 | ActorTraitsEditor と同じパッチ対象に入っている。 |
| `SubspeciesTraitsEditor` | edited_marker_augmentation | `gmo（遺伝子組換マーカー）` | `SubspeciesTraitsEditor.cs:11 / LockUnlockEventGmoPatch (4f0a744)` | 4f0a744 対策済 | LockUnlockSubspeciesMarkerPatch と LockUnlockEventGmoPatch の両方で停止済。 |
| `ClanTraitsEditor` | edited_marker_augmentation | `geb（氏族編集マーカー）` | `ClanTraitsEditor.cs:11 / LockUnlockClanMarkerPatch (4f0a744)` | 4f0a744 対策済 | 4f0a744 で氏族マーカーとして正しく停止済。 |
| `CultureTraitsEditor` | edited_marker_augmentation | `ethno_sculpted（文化編集マーカー）` | `CultureTraitsEditor.cs:11 / LockUnlockCultureMarkerPatch (4f0a744)` | 4f0a744 対策済 | LockUnlockCultureMarkerPatch で force 時に停止済。 |
| `LanguageTraitsEditor` | edited_marker_augmentation | `divine_encryption（言語編集マーカー）` | `LanguageTraitsEditor.cs:11 / LockUnlockLanguageMarkerPatch (4f0a744)` | 4f0a744 対策済 | LockUnlockLanguageMarkerPatch で force 時に停止済。 |
| `ReligionTraitsEditor` | edited_marker_augmentation | `divine_insight（宗教編集マーカー）` | `ReligionTraitsEditor.cs:11 / LockUnlockReligionMarkerPatch (4f0a744)` | 4f0a744 対策済 | LockUnlockReligionMarkerPatch で force 時に停止済。 |
| `EquipmentEditor / ItemWindow` | ハードコード addMod | `divine_rune（神聖ルーン）` | `EquipmentEditor.cs:172 / ItemWindow.cs:36,43,57,71,78 / LockUnlock (4f0a744)` | 4f0a744 対策済 | LockUnlock.AddModUnlessForce() への Transpiler 差し替えで停止済（画面別トグル接続だけ未対応）。 |
| `PlotsEditor` | ハードコード addStatusEffect | `voices_in_my_head` | `PlotsEditor.cs:65 / LockUnlock (4f0a744)` | 4f0a744 対策済 | LockUnlock.AddStatusUnlessForce() への Transpiler 差し替えで停止済（画面別トグル接続だけ未対応）。 |

## 2. 本物の公式 GeneEditor 上で直接強制編集できない7つの壁

| 箇所 | 本家の制限 | 現行AllEditor | 公式UI直結パッチ案 |
|---|---|---|---|
| `LocusElement.cs:372` | `if (pEventData.pointerDrag == null || isAmplifier()) return;` | HEAD (b41074e) では c52914d が Revert 済で未適用。 | git checkout c52914d -- mods/AllEditor/Code/OfficialGeneForce.cs で復活し ForceScope.SubspeciesGenes でゲート。 |
| `LocusElement.cs:387 / GeneAsset.cs:12` | `if (elementAsset.can_drop_and_grab)` | HEAD では can_drop_and_grab 未解除。 | OfficialGeneForce.DropGene Prefix で一括バイパス。 |
| `LocusElement.cs:81` | `if (gene.can_drop_and_grab)` | HEAD では未解除。 | OfficialGeneForce.ClickLocus Prefix でバイパス。 |
| `LocusElement.cs:395 / GeneEditor.cs:192` | `空虚座に setGene() しても _loci_empty から外れない。` | 独自ページ（UnitPages.ForceSetGene）のみで変換。 | OfficialGeneForce.ConvertVoidIfNeeded を公式 OnDrop / clickGeneAssetAction へ接続。 |
| `LocusElement.cs:136-146` | `if (flag | flag2) _gene_button.gameObject.SetActive(false);` | 特殊座に入れた遺伝子アイコンが非表示。 | OfficialGeneForce.ShowSpecialLocusGene (checkSprite Postfix) で再表示。 |
| `GeneEditor.cs:128` | `loadGeneButtons() が if (!item.is_empty) で空遺伝子ボタンを作らない。` | 公式UIから遺伝子を外す（空にする）手段が無い。 | OfficialGeneForce.EnsureEmptyButton で先頭へ empty を追加＋GeneHoverFocusFix 適用。 |
| `GeneEditor.cs:201-202` | `_meta_object.genesChangedEvent(); _meta_object.eventGMO();` | 4f0a744 で eventGMO は停止済だが、全回復＋混乱（genesChangedEvent）は HEAD でそのまま走る。 | OfficialGeneForce.SuppressSideEffectsDepth で genesChangedEvent() / eventGMO() 両方を抑止。 |

## 3. 各画面に置く「強制編集する」トグル設計（ForceScope方式）

| スコープ | 対象UI | ボタン配置先 | 制御対象 |
|---|---|---|---|
| `ActorTraits` | UnitWindow > Traits タブ（ActorTraitsEditor） | editors / content_trait_editor 上部 | can_be_given/removed・isAvailable・相反・traits_to_remove・scar_of_divinity 自動付与 |
| `SubspeciesBirthTraits` | SubspeciesWindow > Birth Traits（SubspeciesBirthTraitsEditor） | 同エディタ上部 | can_be_given/removed・isAvailable・相反・scar_of_divinity 自動付与 |
| `SubspeciesTraits` | SubspeciesWindow > Traits（SubspeciesTraitsEditor） | 同エディタ上部 | filter_traits/groups・canAddTrait・相反・gmo 自動付与 |
| `SubspeciesGenes` | SubspeciesWindow > Genetics（GeneEditor） | content_gene_editor タイトル直下（別ページ遷移を置換） | OfficialGeneForce（empty・増幅座・空虚座・未解放・座操作バー・genesChangedEvent/eventGMO） |
| `Equipment` | UnitWindow > Equipment（EquipmentEditor） | content_equipment_editor ヘッダー直下 | show_in_meta_editor・canEditItem・can_be_given・canChangeSlot・AddModUnlessForce(divine_rune) |
| `Plots` | UnitWindow > Plots（PlotsEditor） | content_plots_editor ヘッダー直下 | show_in_meta_editor・canBeDoneByRole・check_can_be_forced・AddStatusUnlessForce(voices_in_my_head) |
| `MetaTraits (4種)` | Culture / Language / Clan / Religion 各 TraitsEditor | 各 TraitsEditor 上部（共通ヘルパー 1 箇所で注入） | ethno_sculpted / divine_encryption / geb / divine_insight 自動付与 + 相反・制限解除 |
| `WorldLaws` | WorldLawsWindow | ウィンドウ上部 | requires_premium・isWorldReadyForCURSE |

```csharp
// 最新 HEAD (b41074e) への安全な適用方針:
// 1) git checkout c52914d -- mods/AllEditor/Code/OfficialGeneForce.cs
//    ※ NativeInject.cs / WindowButtons.cs / EditorWindow.cs は絶対に触らない（独自メニュー入口を維持！）
// 2) ForceEditState.cs / GeneHoverFocusFix.cs を追加
// 3) OfficialGeneForce 内の LockUnlock.Force() を ForceEditState.IsOn(ForceScope.SubspeciesGenes) へ置換

public enum ForceScope {
    Global,
    ActorTraits, SubspeciesBirthTraits, SubspeciesTraits,
    SubspeciesGenes, Equipment, Plots,
    CultureTraits, LanguageTraits, ClanTraits, ReligionTraits,
    WorldLaws,
}

public static class ForceEditState {
    private static readonly Dictionary<ForceScope, bool> Overrides
        = new Dictionary<ForceScope, bool>();

    public static bool IsOn(ForceScope scope) {
        if (scope != ForceScope.Global && Overrides.TryGetValue(scope, out bool v)) return v;
        return LockUnlock.Force();
    }

    public static bool Toggle(ForceScope scope, MonoBehaviour editor = null) {
        bool next = !IsOn(scope);
        Overrides[scope] = next;
        RefreshEditor(scope, editor);
        return next;
    }
}
```

## 4. 公式UIの直接活用拡大マップ

| 領域 | 公式クラス | 活用度 | パッチ対象 | 独自UIに残す最小要素 |
|---|---|---|---|---|
| 個体 / 亜種 / 4メタ特性 | `TraitsEditor<...>` | 公式UI完結 | 4f0a744 で全マーカー停止済。判定を ForceEditState.IsOn(scope) に接続し上部へトグルを配置。 | 特性強制ロック（自動付与防止フラグ）の可視化のみ独自メニュー/バッジに残す。 |
| 遺伝子（座配置・置換・削除） | `GeneEditor / LocusElement / GeneButton` | OfficialGeneForce復活 | c52914d の OfficialGeneForce.cs のみ取り出し、ForceScope.SubspeciesGenes と GeneHoverFocusFix を接続。 | 染色体の追加/削除・座数リサイズは公式ヘッダー下1行＋従来独自メニューの両対応。 |
| 装備スロット付与 | `EquipmentEditor` | パッチで公式完結 | 4f0a744 の AddModUnlessForce("divine_rune") を ForceScope.Equipment に接続し上部へトグルを配置。 | 装備個別の修飾子（ItemModifier）編集・ランク/耐久値編集は独自メニューに残す。 |
| 計画（プロット）強制開始 | `PlotsEditor` | 公式UI完結 | 4f0a744 の AddStatusUnlessForce("voices_in_my_head") を ForceScope.Plots に接続し上部へトグルを配置。 | 進行度や任意ターゲット指定が必要なときだけ独自メニューに残す。 |
| 世界法則・禁断の知識 | `WorldLawsWindow` | 公式UI完結 | requires_premium / isWorldReadyForCURSE を ForceScope.WorldLaws で切替。 | 不要（公式画面で完結）。 |
| 外観・旗・色・紋章 | `GenericCustomizeWindow 各種` | 公式UI完結 | そのまま公式のカスタマイズ画面を開くだけ。 | 不要（自作ウィンドウは不要）。 |
| 数値直接編集・所持品・外交 | `公式エディタ無し` | 独自メニュー必須（維持） | 編集タブ・鉛筆ボタンの入口は絶対に消さない。NativeDirect / StatPatch を維持。 | 個体/亜種のステータスデルタ・所持品追加/削除・同盟強制加入・戦争操作。 |


---

# 10. メニュー構造整理と公式国一覧UI（ListWindow）流用設計

検証基準: `arurion/WorldBoxMods` HEAD **`3882922`**（`AllEditor` 全15ファイル / 15,214行）および `decompiled.zip`（`Assembly-CSharp`）実測。

> **HEAD `3882922` の確認結果**
> `git pull` 済。`3882922`（`AllEditor: 強制編集トグルを公式画面内へ組み込む`）には既に **`ForceEditState.cs`（342行）・`GeneHoverFocusFix.cs`（115行）・`OfficialGeneForce.cs`（698行）** が入り、独自メニュー入口も残っています。

---

## 1. 現状の4系統がごちゃついている原因（実測）

| 系統 | 現状の導線 | 問題点 |
|---|---|---|
| **A. 公式画面内** | `NativeDirect`（ダブルクリック）+ `ForceEditState`（12スコープ） | 問題なし（そのまま維持） |
| **B. 鉛筆タブ → 独自ウィンドウ** | 詳細画面の鉛筆タブ → カテゴリ一覧（`NativeInject.BuildFor`）→ 押すと `EditorWindow.OpenDirect` | 鉛筆タブ内に編集行が無く、**押した先でまた分岐**する。公式エディタと重複する「特徴（強制）」「装備（強制）」「遺伝子（強制）」が先頭に並ぶ |
| **C. 都市の `+` ボタン** | `EnsureCityPlusButtons`（`NativeInject.cs:2458-2479`） | 資源・食料欄の両方が同じ `meta:city:resources` へ飛ぶ。**Sandbox の `+` と位置が重なる** |
| **D. 独自ウィンドウのホーム** | 左のウィンドウ一覧 + 全ページ共通の「ホーム」ボタン（`EditorWindow.cs:271-278`） | `BuildHome()`（`:392-398`）が**対象未選択チェックなしで全ボタン有効**。古い階層が放置され、メタ系は**最大6段**（ホーム→メタ→一覧→詳細→カテゴリ→所属サブ） |

### 到達不能な死にページ（削除候補 4件）

`EditorWindow.cs` の `switch (_page)` に残っているが、現在どこからも遷移しないページ:
- `unit_attributes`（`EditorWindow.cs:297`）
- `unit_stats`（`EditorWindow.cs:300`）
- `subspecies_stats`（`EditorWindow.cs:327`）
- `world_forced_laws`（`EditorWindow.cs:351`）

→ 数値編集は `NativeDirect`、世界法則の強制は公式エディタ＋トグルへ移行済みのため、呼び出し経路と不要分岐を削除してよい。

---

## 2. 整理後の「2系統」メニュー構成

```text
[軸1: 主軸] 公式UIの中で直接編集（そのまま維持）
  ├─ 数値・名声・年齢・能力値      → 詳細画面でダブルクリック（NativeDirect）
  └─ 特徴 / 装備 / 計画 / 遺伝子 /
     メタ特徴 / 世界法則           → 公式エディタ上部「強制編集する: ON / OFF」

[軸2: 補助軸] 公式UIが無い編集だけ「鉛筆タブ」から開く
  ├─ ユニット鉛筆: 所属・職業 / インベントリ / その他（性別・好物・頭・表現型） / 亜種へ
  ├─ 亜種鉛筆:     （強制編集トグルで賄えない項目だけ）
  ├─ 国・メタ鉛筆: 所属・王・首都・同盟（→公式 ListWindow ピッカー） / 資源・食料 / 保護・基本設定 / 累計統計（末尾）
  └─ ワールド鉛筆: 時代 / ワールド名・説明・プレイヤー名・気分
```

### 具体的に変える5つのルール

1. **「ホーム」ボタンを全ページから外す（侵入経路の制限）**
   - `EditorWindow.OpenDirect(...)` で公式詳細画面の鉛筆タブから開いた場合、上部の「ホーム」を出さず「戻る（履歴がある場合のみ）」「対象の詳細へ戻る」だけにする。
   - 左ウィンドウ一覧から直接開いた `BuildHome()` だけホーム扱いとし、**未選択の項目は押せない（または非選択注記を表示）** ようにする（`patches/OfficialMetaListPicker.cs` 内の `HomeNavigationGuard.BuildSafeHome` 参照）。
2. **鉛筆タブの重複整理（分岐を揃える）**
   - 特徴・装備・遺伝子・メタ特徴は公式エディタ＋強制トグルへ集約済みなので、鉛筆タブの先頭から外し（必要なら「公式エディタを開く」ショートカット1行か末尾の補助欄へ）、**所属・職業・インベントリ・資源・保護・時代**が同じ深さ（1クリック）で開く構造に揃える。
3. **`MetaPages.CategoriesOf` の並び順と名前を修正（`MetaPages.cs:1000-1055`）**
   - 全種類で先頭に来ている `"stats"`（累計統計）を**末尾**へ移動。
   - `"basic"` の表示名を実態に合わせて変更：
     - 既定: `"削除防止"` → **`"保護・基本設定"`**（名声・年齢はダブルクリック編集にある旨をページ上部1行で案内）
     - `culture`: **`"保護・名前テンプレート"`**
     - `alliance`: **`"解散防止・強制同盟タイプ"`**
4. **都市の `+` 重複を解消（`NativeInject.cs:2458-2479`）**
   - 資源欄・食料欄の両方にオーバーレイ `+` を出すのをやめ、**1か所（または Sandbox 未導入時のみ）**に限定。Sandbox の `+` と重なる位置（右上 `-2, -2`）を避け、理想は都市鉛筆タブの「資源・食料の在庫」または資源欄ヘッダー横へ移動。
5. **王国・都市・文化などの選択リストを公式 `ListWindow` UI に統一**
   - 独自テキストボタン一覧をやめ、公式の `KingdomListElement` / `CityListElement` / `CultureListElement` 等をそのまま流用（バナー・種族アイコン・国名色・王アバター・人口/都市/軍勢を1行で表示）。
   - `ホーム → メタ → 一覧 → 詳細 → カテゴリ → 所属サブ` の6段を、**「対象詳細 → 所属ピッカー（公式行UI）」の2段**まで短縮。

---

## 3. 公式 `ListWindow` / `KingdomListElement` 流用仕様と4つの落とし穴

### 取得元（`ListWindowLibrary.cs` & `ListWindow.cs:74`）

| `kind` | 公式 `ListWindow` ID | 行クラス |
|---|---|---|
| `kingdom` | `list_kingdoms` | `KingdomListElement` |
| `city` | `list_cities` | `CityListElement` |
| `culture` | `list_cultures` | `CultureListElement` |
| `religion` | `list_religions` | `ReligionListElement` |
| `clan` | `list_clans` | `ClanListElement` |
| `language` | `list_languages` | `LanguageListElement` |
| `subspecies` | `list_subspecies` | `SubspeciesListElement` |
| `alliance` | `list_alliances` | `AllianceListElement` |
| `army` | `list_armies` | `ArmyListElement` |
| `family` / `war` / `plot` | `list_families` / `list_wars` / `list_plots` | 各 `*ListElement` |

`ListWindow` の private フィールド `_list_element_prefab`（`ListWindow.cs:74`）に本体プレハブが入っています。
ウィンドウをまだ開いていなくても **`Resources.Load<ScrollWindow>("windows/" + windowId)`** → `GetComponent<ListWindow>()` で無駄な `Instantiate` を避けつつ安全に取得できます。

### 流用時に必ず踏む4つの落とし穴（すべて `OfficialMetaListPicker.cs` で対策済）

1. **`WindowListElementBase.OnDisable()`（`:100-103`）が `meta_object = null` に消去する**
   - 非表示→再表示やタブ切替で中身が空になる。`OnEnable()` で `show(meta)` を再実行する `RebindGuard` を付ける。
2. **`WindowListElementBase.click()`（`:55-69`）が強制的に詳細ウィンドウへ飛ぶ**
   - `ScrollWindow.showWindow(asset.window_name)` が直書きされている。ルートの `Button.onClick` を `new Button.ButtonClickedEvent()` でクリアしてピッカー用コールバックへ差し替える。
3. **`KingdomListElement` の子ボタン `buttonCapital` / `buttonKing`（`:20-22`）がクリックを奪う**
   - 王や首都アイコンを押すと行選択ではなく別ウィンドウへ遷移する。子 `Button.interactable = false` かつ `Graphic.raycastTarget = false` で見た目を残したまま無効化する。
4. **`OnPointerMove()`（`:105-111`）のツールチップ残留**
   - `!Tooltip.anyActive()` 条件でホバーツールチップが出るため、行クリック・再構築・非表示時に必ず `Tooltip.hideTooltip()` を呼ぶ。
