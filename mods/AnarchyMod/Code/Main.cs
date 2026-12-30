using System;
using System.Collections.Generic;
using System.Reflection;
using ai.behaviours;
using HarmonyLib;
using NeoModLoader.api;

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
    ///    バイオーム・液体、近接建物間隔 (isBuildingNearby)
    /// 3. Building.setBuildingTile: 生成時に既存建物を破壊して占有を奪う
    /// 判定だけ緩めても 3 で古い建物が壊れるため、重ね置き時は
    /// 破壊せずにタイル参照だけ最新へ移し、重なりを台帳で保持する。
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
        }
    }

    internal static class AnarchyConfig
    {
        private const string Group = "anarchy";

        public static bool Enabled => Get("anarchy_enabled", true);
        public static bool Stack => Enabled && Get("stack_buildings", true);
        public static bool IgnoreSpacing => Enabled && Get("ignore_spacing", true);
        public static bool IgnoreTerrain => Enabled && Get("ignore_terrain", false);
        public static bool AiStacking => Get("ai_stacking", false);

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

        public static bool InAi => _aiDepth > 0;
        public static bool InLoad => _loadDepth > 0;

        public static void EnterAi() => _aiDepth++;
        public static void ExitAi() => _aiDepth--;
        public static void EnterLoad() => _loadDepth++;
        public static void ExitLoad() => _loadDepth--;

        /// <summary>
        /// 重ね置きを許可する文脈か。読込時は、設定がOFFでも
        /// 重なったセーブの建物を失わないよう常に許可する。
        /// 都市AIは ai_stacking がONのときだけ許可する。
        /// </summary>
        public static bool StackingAllowed =>
            InLoad || (AnarchyConfig.Stack && (!InAi || AnarchyConfig.AiStacking));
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
        private static void Prefix(City pCity, BuildPlacingType pType)
        {
            if (pCity != null)
            {
                PlacementContext.EnterAi();
            }
            if (pType == BuildPlacingType.Load)
            {
                PlacementContext.EnterLoad();
            }
        }

        private static void Postfix(City pCity, BuildPlacingType pType)
        {
            if (pCity != null)
            {
                PlacementContext.ExitAi();
            }
            if (pType == BuildPlacingType.Load)
            {
                PlacementContext.ExitLoad();
            }
        }
    }

    [HarmonyPatch(typeof(BuildingManager), nameof(BuildingManager.loadObject))]
    internal static class LoadObjectContextPatch
    {
        private static void Prefix() => PlacementContext.EnterLoad();
        private static void Postfix() => PlacementContext.ExitLoad();
    }

    // 都市AIの実際の配置。canBuildFrom を通らない経路でも文脈が分かるようにする
    [HarmonyPatch(typeof(CityBehBuild), nameof(CityBehBuild.tryToBuild))]
    internal static class CityTryToBuildContextPatch
    {
        private static void Prefix() => PlacementContext.EnterAi();
        private static void Postfix() => PlacementContext.ExitAi();
    }

    // ---- 配置判定 ----

    [HarmonyPatch(typeof(WorldTile), nameof(WorldTile.canBuildOn))]
    internal static class CanBuildOnPatch
    {
        private static bool Prefix(WorldTile __instance, BuildingAsset pNewTemplate, ref bool __result)
        {
            bool stacking = PlacementContext.StackingAllowed;
            bool terrain = AnarchyConfig.IgnoreTerrain &&
                           (!PlacementContext.InAi || AnarchyConfig.AiStacking);
            if (!stacking && !terrain)
            {
                return true;
            }
            // 植物の成長・置き換えは本体の生態系ロジックに任せる
            if (pNewTemplate.flora)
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
            // 植物との置き換えは本体どおり（成長・伐採の生態系を壊さない）
            if (__instance.asset.flora || existing.asset.flora)
            {
                return true;
            }
            if (!PlacementContext.StackingAllowed)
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
