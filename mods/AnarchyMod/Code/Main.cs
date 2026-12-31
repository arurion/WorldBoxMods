using System;
using System.Collections.Generic;
using System.Reflection;
using ai.behaviours;
using HarmonyLib;
using NeoModLoader.api;
using tools;

namespace AnarchyMod
{
    /// <summary>
    /// Cities: Skylines の Anarchy MOD と同じ考え方で、配置ルールを
    /// 必要なときだけ・ルールごとに緩める。既定ではプレイヤー配置の
    /// 重なりと近接間隔だけを無効化し、都市AIの建築は通常どおり。
    ///
    /// 本体の配置判定は主に3か所にある。
    /// 1. WorldTile.canBuildOn: タイル占有（既存建物・廃墟・優先度）と地形
    /// 2. BuildingManager.canBuildFrom: 基礎範囲全体の走査、都市・島・
    ///    バイオーム・液体、近接建物間隔 (isBuildingNearby)。
    ///    植物はここで追加判定があり、非植物の上・同等以下の植物の上は
    ///    弾かれる（大きい植物が小さい植物を置き換える生態系ルール）
    /// 3. Building.setBuildingTile: 生成時に既存建物を破壊して占有を奪う
    /// 判定だけ緩めても 3 で古い建物が壊れるため、重ね置き時は
    /// 破壊せずにタイル参照だけ最新へ移し、重なりを台帳で保持する。
    ///
    /// 茂み等の植物も同じ仕組みで重ねられる。ただし自然発生・繁殖・
    /// 農民の作付けは文脈で区別して本体どおりにし、プレイヤー配置
    /// （果物の茂み・肥料・小麦ドロップ、建物コンストラクタ等）だけを
    /// 緩める。建物の上に植物は stack_flora、植物の上に建物は
    /// stack_buildings が担当する。
    /// </summary>
    public class Main : BasicMod<Main>
    {
        protected override void OnModLoad()
        {
            // PatchAll は1件失敗すると残りも止まるため、クラス単位で適用する
            Harmony harmony = new Harmony(GetDeclaration().UID);
            foreach (Type type in Assembly.GetExecutingAssembly().GetTypes())
            {
                if (type.GetCustomAttributes(typeof(HarmonyPatch), false).Length == 0)
                {
                    continue;
                }
                try
                {
                    harmony.CreateClassProcessor(type).Patch();
                }
                catch (Exception e)
                {
                    LogError("Failed to apply AnarchyMod patch " + type.Name + ": " + e);
                }
            }

            try
            {
                AnarchyTools.Init();
            }
            catch (Exception e)
            {
                LogError("Failed to init AnarchyMod tools: " + e);
            }
        }

        public override void PostInit()
        {
            base.PostInit();
            AssetTweaks.Refresh();
        }

        private float _nextTweakCheck;

        private void Update()
        {
            if (UnityEngine.Time.unscaledTime < _nextTweakCheck)
            {
                return;
            }
            _nextTweakCheck = UnityEngine.Time.unscaledTime + 1f;
            AssetTweaks.Refresh();
        }
    }

    internal static class AnarchyConfig
    {
        private const string Group = "anarchy";

        public static bool Enabled => Get("anarchy_enabled", true);
        public static bool Stack => Enabled && Get("stack_buildings", true);
        public static bool StackFlora => Enabled && Get("stack_flora", true);
        public static bool IgnoreSpacing => Enabled && Get("ignore_spacing", true);
        public static bool IgnoreTerrain => Enabled && Get("ignore_terrain", false);
        public static bool IgnoreBiome => Enabled && Get("ignore_biome_limits", false);
        public static bool IgnoreTerritory => Enabled && Get("ignore_territory_limits", false);
        public static bool IgnoreZoneLimits => Enabled && Get("ignore_zone_limits", false);
        public static bool IgnoreGlobalLimits => Enabled && Get("ignore_global_limits", false);
        public static bool TerraformProtect => Enabled && Get("terraform_protect_buildings", false);
        public static bool IgnoreGaia => Enabled && Get("ignore_gaia_covenant", false);
        public static bool IgnorePopulation => Enabled && Get("ignore_population_limits", false);
        public static bool IgnoreClickInterval => Enabled && Get("ignore_click_interval", false);
        public static bool InstantConstruction => Enabled && Get("instant_construction", false);
        public static bool UnlockBrushes => Enabled && Get("unlock_brushes", false);
        public static bool IgnoreForceBrush => Enabled && Get("ignore_force_brush", false);
        public static bool HoldToRepeat => Enabled && Get("hold_to_repeat", false);
        public static bool DropAnarchy => Enabled && Get("drop_anarchy", false);
        public static bool EraserAnarchy => Enabled && Get("eraser_anarchy", false);
        public static bool ShovelInstant => Enabled && Get("shovel_instant", false);
        public static bool SpeedAnarchy => Enabled && Get("speed_anarchy", false);
        public static bool AiStacking => Get("ai_stacking", false);

        /// <summary>プレイヤー配置か、都市AI適用が許可された文脈か。</summary>
        public static bool AppliesToContext =>
            !PlacementContext.InAi || AiStacking;

        private static bool Get(string itemId, bool fallback)
        {
            try
            {
                if (Main.Instance != null)
                {
                    return Main.Instance.GetConfig()[Group][itemId].BoolVal;
                }
            }
            catch (Exception)
            {
                // 設定未ロード時は既定値として扱う
            }
            return fallback;
        }
    }

    /// <summary>
    /// 配置の文脈。都市AIの建築とセーブ読込を、プレイヤー配置と
    /// 区別するために深さカウンタで保持する。
    /// </summary>
    internal static class PlacementContext
    {
        [ThreadStatic] private static int _aiDepth;
        [ThreadStatic] private static int _loadDepth;
        [ThreadStatic] private static int _playerFloraDepth;
        [ThreadStatic] private static int _naturalDepth;
        [ThreadStatic] private static int _terraformProtectDepth;

        public static bool InAi => _aiDepth > 0;
        public static bool InLoad => _loadDepth > 0;
        public static bool InPlayerFlora => _playerFloraDepth > 0;
        public static bool InNatural => _naturalDepth > 0;
        public static bool InTerraformProtect => _terraformProtectDepth > 0;

        public static void EnterAi() => _aiDepth++;
        public static void ExitAi() => _aiDepth = Math.Max(0, _aiDepth - 1);
        public static void EnterLoad() => _loadDepth++;
        public static void ExitLoad() => _loadDepth = Math.Max(0, _loadDepth - 1);
        public static void EnterPlayerFlora() => _playerFloraDepth++;
        public static void ExitPlayerFlora() => _playerFloraDepth = Math.Max(0, _playerFloraDepth - 1);
        public static void EnterNatural() => _naturalDepth++;
        public static void ExitNatural() => _naturalDepth = Math.Max(0, _naturalDepth - 1);
        public static void EnterTerraformProtect() => _terraformProtectDepth++;
        public static void ExitTerraformProtect() =>
            _terraformProtectDepth = Math.Max(0, _terraformProtectDepth - 1);

        /// <summary>
        /// 重ね置きを許可する文脈か。読込時は、設定がOFFでも
        /// 重なったセーブの建物を失わないよう常に許可する。
        /// 都市AIは ai_stacking がONのときだけ許可する。
        /// </summary>
        public static bool StackingAllowed =>
            InLoad || (AnarchyConfig.Stack && (!InAi || AnarchyConfig.AiStacking));

        /// <summary>
        /// 植物の重ね置きを許可する文脈か。自然発生・繁殖・作付け
        /// （InNatural）は本体の生態系ロジックのままにし、プレイヤーの
        /// 植物配置（肥料ドロップは自然発生と同じ関数を通るため
        /// InPlayerFlora を優先する）と、文脈の付かない直接配置
        /// （建物コンストラクタ等）だけを緩める。読込時は常に許可する。
        /// </summary>
        public static bool FloraStackingAllowed =>
            InLoad || (AnarchyConfig.StackFlora && !InAi &&
                       (InPlayerFlora || !InNatural));
    }

    /// <summary>
    /// タイルごとの重なり台帳。本体は WorldTile.building に1件しか
    /// 保持できないため、重なった建物をここで覚えておき、
    /// 片方が消えたときに残りへタイル参照を戻す。
    /// </summary>
    internal static class StackRegistry
    {
        private static readonly Dictionary<WorldTile, List<Building>> Stacks =
            new Dictionary<WorldTile, List<Building>>();

        public static void Register(WorldTile tile, Building building)
        {
            if (tile == null || building == null)
            {
                return;
            }
            if (!Stacks.TryGetValue(tile, out List<Building> list))
            {
                list = new List<Building>();
                Stacks[tile] = list;
            }
            if (!list.Contains(building))
            {
                list.Add(building);
            }
        }

        public static bool Contains(WorldTile tile, Building building)
        {
            return tile != null && building != null &&
                   Stacks.TryGetValue(tile, out List<Building> list) &&
                   list.Contains(building);
        }

        /// <summary>タイルに重なっている建物を置かれた順に返す。</summary>
        public static List<Building> Snapshot(WorldTile tile)
        {
            if (tile != null && Stacks.TryGetValue(tile, out List<Building> list))
            {
                return new List<Building>(list);
            }
            return new List<Building>();
        }

        /// <summary>建物を台帳から外し、タイルに残る建物を返す（無ければ null）。</summary>
        public static Building Unregister(WorldTile tile, Building building)
        {
            if (tile == null || !Stacks.TryGetValue(tile, out List<Building> list))
            {
                return null;
            }
            list.Remove(building);
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (list[i] == null || !list[i].isAlive())
                {
                    list.RemoveAt(i);
                }
            }
            if (list.Count == 0)
            {
                Stacks.Remove(tile);
                return null;
            }
            return list[list.Count - 1];
        }
    }

    // ---- 文脈の出入り ----

    [HarmonyPatch(typeof(BuildingManager), "canBuildFrom")]
    internal static class CanBuildFromContextPatch
    {
        internal sealed class ContextState
        {
            public bool EnteredAi;
            public bool EnteredLoad;
        }

        private static int _suppressedErrors;

        // 本体の基礎範囲走査を、ルールごとに緩められる形で再実装する。
        // 旧実装は植物判定の間だけタイル参照を外していたが、本体側で
        // 例外が起きると参照と文脈カウンタが戻らず、NREが連鎖した。
        // ここでは参照を書き換えず、文脈は Finalizer で必ず戻し、
        // 本体由来の例外も配置不可として吸収して連鎖を断つ。
        private static bool Prefix(WorldTile pTile, BuildingAsset pNewBuildingAsset,
            City pCity, BuildPlacingType pType, bool pFloraGrowth,
            ref bool __result, out ContextState __state)
        {
            __state = new ContextState();
            if (pCity != null)
            {
                PlacementContext.EnterAi();
                __state.EnteredAi = true;
            }
            if (pType == BuildPlacingType.Load)
            {
                PlacementContext.EnterLoad();
                __state.EnteredLoad = true;
            }

            if (pTile == null || pNewBuildingAsset == null ||
                pNewBuildingAsset.fundament == null || World.world == null)
            {
                __result = false;
                return false;
            }

            // 自然発生・繁殖・作付けは本体の生態系ロジックのまま
            if (pNewBuildingAsset.flora && PlacementContext.InNatural &&
                !PlacementContext.InPlayerFlora && !PlacementContext.InLoad)
            {
                return true;
            }
            if (!AnarchyConfig.Enabled && !PlacementContext.InLoad)
            {
                return true;
            }

            __result = Check(pTile, pNewBuildingAsset, pCity, pType, pFloraGrowth);
            return false;
        }

        private static Exception Finalizer(Exception __exception, ContextState __state,
            ref bool __result)
        {
            if (__state != null)
            {
                if (__state.EnteredAi)
                {
                    PlacementContext.ExitAi();
                }
                if (__state.EnteredLoad)
                {
                    PlacementContext.ExitLoad();
                }
            }
            if (__exception != null)
            {
                __result = false;
                if (_suppressedErrors < 5)
                {
                    _suppressedErrors++;
                    Main.LogError("AnarchyMod: canBuildFrom error suppressed: " +
                                  __exception);
                }
                return null;
            }
            return null;
        }

        private static bool Check(WorldTile pTile, BuildingAsset asset, City pCity,
            BuildPlacingType pType, bool pFloraGrowth)
        {
            bool load = PlacementContext.InLoad;
            bool applies = AnarchyConfig.AppliesToContext;
            bool ignoreTerrain = load || (applies && AnarchyConfig.IgnoreTerrain);
            bool ignoreBiome = load || (applies && AnarchyConfig.IgnoreBiome);
            bool ignoreTerritory = load ||
                (applies && AnarchyConfig.IgnoreTerritory);
            bool ignoreSpacing = load ||
                (applies && AnarchyConfig.IgnoreSpacing);

            Subspecies subspecies = pCity != null ? pCity.getMainSubspecies() : null;
            bool adaptation = subspecies != null && asset.city_building &&
                              asset.check_for_adaptation_tags && !ignoreBiome;
            if (adaptation && pTile.Type != null && pTile.Type.is_biome)
            {
                string tag = pTile.Type.only_allowed_to_build_with_tag;
                if (tag != null && !subspecies.hasMetaTag(tag))
                {
                    return false;
                }
            }

            BuildingFundament fundament = asset.fundament;
            int originX = pTile.x - fundament.left;
            int originY = pTile.y - fundament.bottom;
            WorldTile cityTile = pCity != null ? pCity.getTile() : null;
            if (pCity != null && cityTile == null && !ignoreTerritory)
            {
                return false;
            }
            bool rootsWithoutBorders = false;
            try
            {
                rootsWithoutBorders =
                    WorldLawLibrary.world_law_roots_without_borders.isEnabled();
            }
            catch (Exception)
            {
                // 世界法則が未初期化の間は通常判定として扱う
            }
            bool tinyFloraChance = pType == BuildPlacingType.New &&
                                   Randy.randomChance(0.1f);
            bool dockOcean = false;
            bool dockGround = false;
            List<WorldTile> tiles = new List<WorldTile>();

            for (int i = 0; i < fundament.width; i++)
            {
                for (int j = 0; j < fundament.height; j++)
                {
                    WorldTile tile = World.world.GetTile(originX + i, originY + j);
                    if (tile == null || tile.Type == null)
                    {
                        return false;
                    }
                    tiles.Add(tile);
                    TileTypeBase type = tile.Type;
                    Building building = tile.building;

                    if (adaptation)
                    {
                        string tag = type.only_allowed_to_build_with_tag;
                        if (tag != null && !subspecies.hasMetaTag(tag))
                        {
                            return false;
                        }
                    }
                    if (asset.docks)
                    {
                        if (type.ocean && OceanHelper.goodForNewDock(tile))
                        {
                            dockOcean = true;
                        }
                        if (type.ground)
                        {
                            dockGround = true;
                        }
                    }
                    if (pCity != null && !ignoreTerritory)
                    {
                        if (!asset.docks && cityTile != null &&
                            !tile.isSameIsland(cityTile))
                        {
                            return false;
                        }
                        if (!tile.isSameCityHere(pCity))
                        {
                            return false;
                        }
                        if (asset.only_build_tiles && !type.can_build_on)
                        {
                            return false;
                        }
                    }
                    if (!ignoreBiome && !rootsWithoutBorders)
                    {
                        bool frozenLoad = pType == BuildPlacingType.Load &&
                            (type.id == "frozen_low" || type.id == "frozen_high");
                        if (!frozenLoad && !asset.isOverlaysBiomeTags(type))
                        {
                            if (!pFloraGrowth)
                            {
                                return false;
                            }
                            if (!asset.isOverlaysBiomeSpreadTags(type))
                            {
                                return false;
                            }
                        }
                    }
                    if (asset.flora && building != null &&
                        !PlacementContext.FloraStackingAllowed)
                    {
                        if (building.asset == null || !building.asset.flora)
                        {
                            return false;
                        }
                        if (asset.flora_size <= building.asset.flora_size)
                        {
                            if (tinyFloraChance &&
                                building.asset.flora_size == FloraSize.Tiny &&
                                building.asset.flora_size == asset.flora_size)
                            {
                                if (building.asset == asset)
                                {
                                    return false;
                                }
                            }
                            else if (!building.isRuin())
                            {
                                return false;
                            }
                        }
                        if (!tile.canGrow())
                        {
                            return false;
                        }
                    }
                    if (!ignoreTerrain)
                    {
                        if (type.liquid && !asset.can_be_placed_on_liquid)
                        {
                            return false;
                        }
                        if (asset.destroy_on_liquid && type.ocean)
                        {
                            return false;
                        }
                    }
                    if (!tile.canBuildOn(asset))
                    {
                        return false;
                    }
                    if (!ignoreSpacing && asset.check_for_close_building &&
                        pType == BuildPlacingType.New)
                    {
                        if (i == 0 && IsBuildingNearby(tile.tile_left))
                        {
                            return false;
                        }
                        if (i == fundament.width - 1 &&
                            IsBuildingNearby(tile.tile_right))
                        {
                            return false;
                        }
                        if (j == 0)
                        {
                            if (IsBuildingNearby(tile.tile_down))
                            {
                                return false;
                            }
                            if (tile.has_tile_down && tile.tile_down != null &&
                                IsBuildingNearby(tile.tile_down.tile_down))
                            {
                                return false;
                            }
                        }
                        if (j == fundament.height - 1)
                        {
                            if (IsBuildingNearby(tile.tile_up))
                            {
                                return false;
                            }
                            if (tile.has_tile_up && tile.tile_up != null &&
                                IsBuildingNearby(tile.tile_up.tile_up))
                            {
                                return false;
                            }
                        }
                    }
                }
            }

            if (asset.docks && pType == BuildPlacingType.New && !ignoreTerrain)
            {
                if (dockOcean && !dockGround)
                {
                    foreach (WorldTile tile in tiles)
                    {
                        if (tile.neighbours == null)
                        {
                            continue;
                        }
                        foreach (WorldTile neighbour in tile.neighbours)
                        {
                            if (neighbour != null && neighbour.Type != null &&
                                neighbour.Type.ground &&
                                neighbour.region != null && tile.region != null &&
                                neighbour.region.island == tile.region.island)
                            {
                                return true;
                            }
                        }
                    }
                }
                return false;
            }
            return true;
        }

        private static bool IsBuildingNearby(WorldTile pTile)
        {
            if (pTile == null)
            {
                return true;
            }
            Building building = pTile.building;
            return building != null && building.asset != null &&
                   building.isUsable() && building.asset.city_building;
        }
    }

    [HarmonyPatch(typeof(BuildingManager), nameof(BuildingManager.loadObject))]
    internal static class LoadObjectContextPatch
    {
        private static void Prefix() => PlacementContext.EnterLoad();
        private static void Finalizer() => PlacementContext.ExitLoad();
    }

    // 都市AIの実際の配置。canBuildFrom を通らない経路でも文脈が分かるようにする
    [HarmonyPatch(typeof(CityBehBuild), nameof(CityBehBuild.tryToBuild))]
    internal static class CityTryToBuildContextPatch
    {
        private static void Prefix() => PlacementContext.EnterAi();
        private static void Finalizer() => PlacementContext.ExitAi();
    }

    // プレイヤーの植物配置（ドロップ）。肥料は自然発生と同じ
    // tryGrowVegetationRandom を通るため、ここで文脈を付ける
    [HarmonyPatch(typeof(DropsLibrary), nameof(DropsLibrary.action_fruit_bush))]
    internal static class FruitBushContextPatch
    {
        private static void Prefix() => PlacementContext.EnterPlayerFlora();
        private static void Finalizer() => PlacementContext.ExitPlayerFlora();
    }

    [HarmonyPatch(typeof(DropsLibrary), nameof(DropsLibrary.action_fertilizer_plants))]
    internal static class FertilizerPlantsContextPatch
    {
        private static void Prefix() => PlacementContext.EnterPlayerFlora();
        private static void Finalizer() => PlacementContext.ExitPlayerFlora();
    }

    [HarmonyPatch(typeof(DropsLibrary), nameof(DropsLibrary.action_fertilizer_trees))]
    internal static class FertilizerTreesContextPatch
    {
        private static void Prefix() => PlacementContext.EnterPlayerFlora();
        private static void Finalizer() => PlacementContext.ExitPlayerFlora();
    }

    // 自然発生・繁殖・作付けは本体の生態系ロジックのままにする
    [HarmonyPatch(typeof(WorldBehaviourActions), nameof(WorldBehaviourActions.tryGrowVegetation))]
    internal static class NaturalSpreadContextPatch
    {
        private static void Prefix() => PlacementContext.EnterNatural();
        private static void Finalizer() => PlacementContext.ExitNatural();
    }

    [HarmonyPatch(typeof(Building), nameof(Building.checkVegetationSpread))]
    internal static class VegetationSpreadContextPatch
    {
        private static void Prefix() => PlacementContext.EnterNatural();
        private static void Finalizer() => PlacementContext.ExitNatural();
    }

    [HarmonyPatch(typeof(BehPlantCrops), nameof(BehPlantCrops.execute))]
    internal static class PlantCropsContextPatch
    {
        private static void Prefix() => PlacementContext.EnterNatural();
        private static void Finalizer() => PlacementContext.ExitNatural();
    }

    // 植物の生成入口。自然発生は文脈を付けて本体どおりにし、
    // プレイヤー配置のときはゾーン上限（茂みは1ゾーン1個等）も外して
    // 同じ箇所へ何個でも置けるようにする
    [HarmonyPatch(typeof(BuildingActions), nameof(BuildingActions.tryGrowVegetationRandom))]
    internal static class TryGrowVegetationRandomPatch
    {
        private static bool Prefix(WorldTile pTile, VegetationType pType)
        {
            PlacementContext.EnterNatural();
            if (!PlacementContext.InPlayerFlora || !PlacementContext.FloraStackingAllowed)
            {
                return true;
            }
            BiomeAsset biome = pTile.Type.biome_asset;
            if (biome == null || !biome.grow_vegetation_auto)
            {
                return false;
            }
            BuildingAsset asset = null;
            switch (pType)
            {
                case VegetationType.Plants:
                    if (biome.grow_type_selector_plants != null)
                    {
                        asset = biome.grow_type_selector_plants(pTile);
                    }
                    break;
                case VegetationType.Trees:
                    if (biome.grow_type_selector_trees != null)
                    {
                        asset = biome.grow_type_selector_trees(pTile);
                    }
                    break;
                case VegetationType.Bushes:
                    if (biome.grow_type_selector_bushes != null)
                    {
                        asset = biome.grow_type_selector_bushes(pTile);
                    }
                    break;
            }
            if (asset != null && World.world.buildings.canBuildFrom(pTile, asset, null))
            {
                World.world.buildings.addBuilding(asset, pTile);
                CountFloraGrown(asset);
                if (asset.has_sound_spawn)
                {
                    MusicBox.playSound(asset.sound_spawn, pTile,
                        pGameViewOnly: true, pVisibleOnly: true);
                }
            }
            return false;
        }

        private static void Finalizer() => PlacementContext.ExitNatural();

        internal static void CountFloraGrown(BuildingAsset asset)
        {
            if (asset.flora_type == FloraType.Tree)
            {
                World.world.game_stats.data.treesGrown++;
            }
            else if (asset.flora_type == FloraType.Plant ||
                     asset.flora_type == FloraType.Fungi)
            {
                World.world.game_stats.data.floraGrown++;
            }
        }
    }

    // 果物の茂みドロップの入口。本体は既存の建物があると即座に諦める
    [HarmonyPatch(typeof(BuildingActions), nameof(BuildingActions.tryGrowVegetation))]
    internal static class TryGrowVegetationPatch
    {
        private static bool Prefix(WorldTile pTile, string pTemplateID, bool pSfx,
            bool pCheckLimit, ref Building __result)
        {
            if (!PlacementContext.FloraStackingAllowed)
            {
                return true;
            }
            BuildingAsset asset = AssetManager.buildings.get(pTemplateID);
            if (asset == null)
            {
                __result = null;
                return false;
            }
            if (!PlacementContext.InPlayerFlora && pCheckLimit &&
                pTile.zone.hasReachedBuildingLimit(pTile, asset))
            {
                __result = null;
                return false;
            }
            if (!World.world.buildings.canBuildFrom(pTile, asset, null))
            {
                __result = null;
                return false;
            }
            __result = World.world.buildings.addBuilding(asset, pTile,
                pCheckForBuild: false, pSfx);
            World.world.game_stats.data.floraGrown++;
            return false;
        }
    }

    // 小麦ドロップ。本体は建物が無い農地にしか生えない
    [HarmonyPatch(typeof(DropsLibrary), nameof(DropsLibrary.tryToGrowWheat))]
    internal static class TryToGrowWheatPatch
    {
        private static bool Prefix(WorldTile pTile)
        {
            PlacementContext.EnterPlayerFlora();
            if (!PlacementContext.FloraStackingAllowed)
            {
                return true;
            }
            if (pTile.Type.farm_field)
            {
                World.world.buildings.addBuilding("wheat", pTile);
            }
            return false;
        }

        private static void Finalizer() => PlacementContext.ExitPlayerFlora();
    }

    // ---- 配置判定 ----

    [HarmonyPatch(typeof(WorldTile), nameof(WorldTile.canBuildOn))]
    internal static class CanBuildOnPatch
    {
        private static bool Prefix(WorldTile __instance, BuildingAsset pNewTemplate, ref bool __result)
        {
            // 植物の自然発生・繁殖は本体の生態系ロジックに任せる
            if (pNewTemplate.flora && PlacementContext.InNatural &&
                !PlacementContext.InPlayerFlora && !PlacementContext.InLoad)
            {
                return true;
            }
            bool stacking = pNewTemplate.flora
                ? PlacementContext.FloraStackingAllowed
                : PlacementContext.StackingAllowed;
            // 読込時は、地形無視で置いたものも失わないよう地形判定も外す
            bool terrain = PlacementContext.InLoad ||
                           (AnarchyConfig.IgnoreTerrain &&
                            (!PlacementContext.InAi || AnarchyConfig.AiStacking));
            if (!stacking && !terrain)
            {
                return true;
            }

            if (!terrain)
            {
                if (pNewTemplate.needs_farms_ground && !__instance.main_type.can_be_farm)
                {
                    __result = false;
                    return false;
                }
                if (__instance.Type.liquid && !pNewTemplate.can_be_placed_on_liquid)
                {
                    __result = false;
                    return false;
                }
                if (pNewTemplate.burnable && __instance.isOnFire())
                {
                    __result = false;
                    return false;
                }
                if (pNewTemplate.affected_by_lava && __instance.Type.lava)
                {
                    __result = false;
                    return false;
                }
                if (!pNewTemplate.can_be_placed_on_blocks && __instance.Type.block)
                {
                    __result = false;
                    return false;
                }
            }

            if (!stacking)
            {
                // 地形だけ緩める場合は占有判定を本体どおりに行う
                Building building = __instance.building;
                if (building != null && !building.isUsable() && !building.asset.flora &&
                    !pNewTemplate.remove_ruins)
                {
                    __result = false;
                    return false;
                }
                if (building != null && building.isUsable() &&
                    pNewTemplate.ignore_same_building_id && building.asset == pNewTemplate)
                {
                    __result = false;
                    return false;
                }
                if (!pNewTemplate.ignore_buildings && building != null && building.isUsable() &&
                    !building.asset.ignored_by_cities)
                {
                    __result = false;
                    return false;
                }
                if (pNewTemplate.remove_buildings_when_dropped && building != null &&
                    !pNewTemplate.remove_civ_buildings && building.asset.city_building)
                {
                    __result = false;
                    return false;
                }
                if (!pNewTemplate.ignore_buildings && building != null &&
                    building.asset.city_building && building.isUsable() &&
                    building.asset.priority >= pNewTemplate.priority)
                {
                    __result = false;
                    return false;
                }
            }

            __result = true;
            return false;
        }
    }

    // 近接建物間隔（check_for_close_building の建物同士を離す判定）
    [HarmonyPatch(typeof(BuildingManager), "isBuildingNearby")]
    internal static class IsBuildingNearbyPatch
    {
        private static void Postfix(ref bool __result)
        {
            if (!__result || PlacementContext.InLoad)
            {
                return;
            }
            if (AnarchyConfig.IgnoreSpacing &&
                (!PlacementContext.InAi || AnarchyConfig.AiStacking))
            {
                __result = false;
            }
        }
    }

    // ---- 生成時の占有 ----

    [HarmonyPatch(typeof(Building), "setBuildingTile")]
    internal static class SetBuildingTilePatch
    {
        private static bool Prefix(Building __instance, WorldTile pTile, int pX, int pY)
        {
            Building existing = pTile.building;
            if (existing == null || existing == __instance)
            {
                return true;
            }
            // 植物を重ねる側は stack_flora、建物を重ねる側（植物の上も含む）は
            // stack_buildings が担当する。自然発生・都市AI・伐採などの
            // 置き換えは文脈が許可しないため本体どおり壊して置き換える。
            bool allowed = __instance.asset.flora
                ? PlacementContext.FloraStackingAllowed
                : PlacementContext.StackingAllowed;
            // 既に重なっている建物同士では、設定OFFでも破壊を連鎖させない
            // （取り壊し時の廃墟化で fillTiles が再占有する経路など）
            if (!allowed && StackRegistry.Contains(pTile, existing) &&
                StackRegistry.Contains(pTile, __instance))
            {
                allowed = true;
            }
            if (!allowed)
            {
                return true;
            }

            // 本体はここで既存建物を startDestroyBuilding する。
            // 重ね置きでは破壊せず、台帳へ両方を登録して参照だけ移す。
            StackRegistry.Register(pTile, existing);
            StackRegistry.Register(pTile, __instance);
            pTile.building = __instance;
            pTile.minimap_building_x = pX;
            pTile.minimap_building_y = pY;
            if (!__instance.tiles.Contains(pTile))
            {
                __instance.tiles.Add(pTile);
                if (!__instance.zones.Contains(pTile.zone))
                {
                    __instance.zones.Add(pTile.zone);
                }
            }
            TerraformTileLikeVanilla(__instance, pTile);
            return false;
        }

        private static void TerraformTileLikeVanilla(Building building, WorldTile pTile)
        {
            TileType tileType = null;
            TopTileType topTileType = null;
            if (building.asset.transform_tiles_to_tile_type != null)
            {
                tileType = AssetManager.tiles.get(building.asset.transform_tiles_to_tile_type);
            }
            if (building.asset.transform_tiles_to_top_tiles != null)
            {
                topTileType = AssetManager.top_tiles.get(building.asset.transform_tiles_to_top_tiles);
            }
            if (tileType == null && topTileType == null)
            {
                return;
            }
            if (tileType == null)
            {
                tileType = pTile.main_type;
            }
            if (tileType.can_be_biome)
            {
                MapAction.terraformTile(pTile, tileType, topTileType, TerraformLibrary.nothing);
            }
        }
    }

    [HarmonyPatch(typeof(Building), nameof(Building.clearTiles))]
    internal static class ClearTilesPatch
    {
        private static void Prefix(Building __instance, out List<WorldTile> __state)
        {
            __state = new List<WorldTile>(__instance.tiles);
        }

        private static void Postfix(Building __instance, List<WorldTile> __state)
        {
            // 本体は全タイルの building を null にする。重なって残る
            // 建物があれば、タイル参照をそちらへ戻す。
            foreach (WorldTile tile in __state)
            {
                Building remaining = StackRegistry.Unregister(tile, __instance);
                if (remaining != null)
                {
                    tile.building = remaining;
                }
            }
        }
    }
}
