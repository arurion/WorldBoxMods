using System;
using System.Reflection;
using HarmonyLib;

namespace AnarchyMod
{
    /// <summary>
    /// 配置以外の制限解除。Cities: Skylines の Anarchy が項目ごとに
    /// エラー判定を切れる形に合わせ、どれも既定OFFのルール別トグル。
    /// プレイヤー配置に効くものが中心で、都市AIへ広げるものは
    /// ai_stacking がONのときだけにする。
    /// </summary>

    // ゾーン上限（茂みは1ゾーン数個、半径内1個など）。
    // 自然発生・繁殖・作付けは生態系として残し、プレイヤー配置と
    // 建物コンストラクタだけを緩める。
    [HarmonyPatch(typeof(TileZone), nameof(TileZone.hasReachedBuildingLimit))]
    internal static class ZoneLimitPatch
    {
        private static bool Prefix(ref bool __result)
        {
            if (!AnarchyConfig.IgnoreZoneLimits ||
                (PlacementContext.InNatural &&
                 !PlacementContext.InPlayerFlora) ||
                !AnarchyConfig.AppliesToContext)
            {
                return true;
            }
            __result = false;
            return false;
        }
    }

    // 全体上限（limit_global）。上限超過で古いものが自動破壊される
    // 仕組みを止め、ユニーク建物も何個でも置けるようにする。
    [HarmonyPatch(typeof(BuildingAsset), nameof(BuildingAsset.checkLimits))]
    internal static class GlobalLimitPatch
    {
        private static bool Prefix()
        {
            return !AnarchyConfig.IgnoreGlobalLimits;
        }
    }

    // 地形改変で建物が廃墟化・破壊される判定からの保護。
    // 爆発・破壊系オプション（destroy_buildings / make_ruins）は
    // 意図した破壊なので保護しない。
    [HarmonyPatch(typeof(MapAction), nameof(MapAction.terraformTile))]
    internal static class TerraformProtectPatch
    {
        private static bool Prefix(TerraformOptions pOptions, out bool __state)
        {
            __state = AnarchyConfig.TerraformProtect &&
                      (pOptions == null ||
                       (!pOptions.destroy_buildings && !pOptions.make_ruins));
            if (__state)
            {
                PlacementContext.EnterTerraformProtect();
            }
            return true;
        }

        private static void Finalizer(bool __state)
        {
            if (__state)
            {
                PlacementContext.ExitTerraformProtect();
            }
        }
    }

    [HarmonyPatch(typeof(MapAction), nameof(MapAction.checkTileState))]
    internal static class CheckTileStateProtectPatch
    {
        private static bool Prefix(out bool __state)
        {
            __state = AnarchyConfig.TerraformProtect;
            if (__state)
            {
                PlacementContext.EnterTerraformProtect();
            }
            return true;
        }

        private static void Finalizer(bool __state)
        {
            if (__state)
            {
                PlacementContext.ExitTerraformProtect();
            }
        }
    }

    [HarmonyPatch(typeof(Building), nameof(Building.startDestroyBuilding))]
    internal static class TerraformDestroyProtectPatch
    {
        private static bool Prefix()
        {
            return !PlacementContext.InTerraformProtect;
        }
    }

    [HarmonyPatch(typeof(Building), nameof(Building.startMakingRuins))]
    internal static class TerraformRuinProtectPatch
    {
        private static bool Prefix()
        {
            return !PlacementContext.InTerraformProtect;
        }
    }

    // ガイアの誓約（地形ダメージ禁止の世界法則）を無視する
    [HarmonyPatch(typeof(MapAction), nameof(MapAction.checkTileDamageGaiaCovenant))]
    internal static class GaiaCovenantPatch
    {
        private static void Postfix(ref bool __result)
        {
            if (AnarchyConfig.IgnoreGaia)
            {
                __result = true;
            }
        }
    }

    // 人口上限（亜種の limit_population と、人口100人法則）
    [HarmonyPatch(typeof(Subspecies), nameof(Subspecies.hasReachedPopulationLimit))]
    internal static class PopulationLimitPatch
    {
        private static void Postfix(ref bool __result)
        {
            if (AnarchyConfig.IgnorePopulation)
            {
                __result = false;
            }
        }
    }

    [HarmonyPatch(typeof(City), nameof(City.hasReachedWorldLawLimit))]
    internal static class CityPopulationLimitPatch
    {
        private static void Postfix(ref bool __result)
        {
            if (AnarchyConfig.IgnorePopulation)
            {
                __result = false;
            }
        }
    }

    // 神の力のクリック間隔（click_interval）を無効化する
    [HarmonyPatch(typeof(PlayerControl), "clickedFinal")]
    internal static class ClickIntervalPatch
    {
        private static readonly FieldInfo ClickTimerField =
            AccessTools.Field(typeof(PlayerControl), "_click_timer");

        private static void Prefix(PlayerControl __instance)
        {
            if (!AnarchyConfig.IgnoreClickInterval || ClickTimerField == null)
            {
                return;
            }
            try
            {
                ClickTimerField.SetValue(__instance, -1f);
            }
            catch (Exception)
            {
                // 間隔が残るだけなので本体どおりに任せる
            }
        }
    }

    // 建設を即時完了にする（工事中状態に入らない）
    [HarmonyPatch(typeof(Building), nameof(Building.setUnderConstruction))]
    internal static class InstantConstructionPatch
    {
        private static bool Prefix()
        {
            return !AnarchyConfig.InstantConstruction;
        }
    }

    // 住宅空きによる出生制限も人口上限としてまとめて外す
    [HarmonyPatch(typeof(City), nameof(City.hasFreeHouseSlots))]
    internal static class HousingLimitPatch
    {
        private static void Postfix(ref bool __result)
        {
            if (AnarchyConfig.IgnorePopulation)
            {
                __result = true;
            }
        }
    }

    // シャベル1回で高度が1段変わる（タイルhealthのゲートを外す）
    [HarmonyPatch(typeof(PowerLibrary), "drawShovelPlus")]
    internal static class ShovelPlusPatch
    {
        private static void Prefix(WorldTile pTile)
        {
            if (AnarchyConfig.ShovelInstant && pTile != null)
            {
                pTile.health = 0;
            }
        }
    }

    [HarmonyPatch(typeof(PowerLibrary), "drawShovelMinus")]
    internal static class ShovelMinusPatch
    {
        private static void Prefix(WorldTile pTile)
        {
            if (AnarchyConfig.ShovelInstant && pTile != null)
            {
                pTile.health = 0;
            }
        }
    }

    // 速度サイクルの上限を外し、デバッグ専用のx40まで回せるようにする
    [HarmonyPatch(typeof(WorldTimeScaleAsset), nameof(WorldTimeScaleAsset.getNext))]
    internal static class SpeedAnarchyPatch
    {
        private static bool Prefix(WorldTimeScaleAsset __instance, bool pCycle,
            ref WorldTimeScaleAsset __result)
        {
            if (!AnarchyConfig.SpeedAnarchy)
            {
                return true;
            }
            var list = AssetManager.time_scales.list;
            int index = list.IndexOf(__instance) + 1;
            if (index >= list.Count)
            {
                if (!pCycle)
                {
                    __result = __instance;
                    return false;
                }
                index = 0;
            }
            __result = list[index];
            return false;
        }
    }
}
