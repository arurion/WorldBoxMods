using HarmonyLib;

namespace BrushQoL
{
    // シャベル1回で高度が1段変わる（タイルhealthのゲートを外す）。
    // 本体は health が残っている間は減らすだけで高度を変えないため、
    // 適用前に health を0にして即座に増減させる。
    [HarmonyPatch(typeof(PowerLibrary), "drawShovelPlus")]
    internal static class ShovelPlusPatch
    {
        private static void Prefix(WorldTile pTile)
        {
            if (BrushQoLConfig.ShovelInstant && pTile != null)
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
            if (BrushQoLConfig.ShovelInstant && pTile != null)
            {
                pTile.health = 0;
            }
        }
    }
}
