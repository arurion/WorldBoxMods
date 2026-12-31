using HarmonyLib;

namespace WorldLawCustom
{
    /// <summary>
    /// 要素ごとのパッチ。どれもマスターOFF時は本体の判定をそのまま
    /// 通し、ON時のみ要素スイッチで上書きする。
    /// </summary>

    // 1. 地形ダメージ。decreaseTile / increaseTile の pDamage 経路と、
    //    地震・竜巻・反物質爆弾の直接判定がここを通る。
    //    life / explodable タイルの例外は本体どおり残す。
    [HarmonyPatch(typeof(MapAction), nameof(MapAction.checkTileDamageGaiaCovenant))]
    internal static class TerrainDamagePatch
    {
        private static bool Prefix(WorldTile pTile, bool pDamage, ref bool __result)
        {
            if (!GaiaConfig.CustomEnabled)
            {
                return true;
            }
            bool exempt = pTile.Type.life || pTile.Type.explodable;
            __result = !(pDamage && GaiaConfig.SuppressTerrainDamage && !exempt);
            return false;
        }
    }

    // 2. 火災の延焼。updateFire 内で誓約が延焼フラグを落としている。
    //    燃焼・消火・火の精霊スポーン判定は本体どおり。
    [HarmonyPatch(typeof(WorldBehaviourActionFire),
        nameof(WorldBehaviourActionFire.updateFire))]
    internal static class FireSpreadPatch
    {
        private static void Prefix(out GaiaFlip.State __state)
        {
            __state = GaiaFlip.Enter(GaiaConfig.SuppressFireSpread);
        }

        private static void Finalizer(GaiaFlip.State __state)
        {
            GaiaFlip.Exit(__state);
        }
    }

    // 3. 灰色粘液の拡散。checkAroundTiles が誓約ONで即 return する。
    //    既存の粘液がタイルを食べて深海化する処理は本体でも止まらない。
    [HarmonyPatch(typeof(GreyGooLayer), "checkAroundTiles")]
    internal static class GreyGooSpreadPatch
    {
        private static void Prefix(out GaiaFlip.State __state)
        {
            __state = GaiaFlip.Enter(GaiaConfig.SuppressGreyGoo);
        }

        private static void Finalizer(GaiaFlip.State __state)
        {
            GaiaFlip.Exit(__state);
        }
    }

    // 4. 熱による地形変化 (heat > 30 の砂化・溶岩化、> 100 / > 160 の
    //    溶岩化)。それ未満の発火・建物/ユニットへの熱ダメージは
    //    本体でも誓約で止まらないため、そのまま残る。
    //    内部の decreaseTile (上層除去) は地形ダメージ側のパッチが
    //    設定値から直接判定するので、ここでの差し替えに影響されない。
    [HarmonyPatch(typeof(Heat), "addTile")]
    internal static class HeatTerrainPatch
    {
        private static void Prefix(out GaiaFlip.State __state)
        {
            __state = GaiaFlip.Enter(GaiaConfig.SuppressHeatTerrain);
        }

        private static void Finalizer(GaiaFlip.State __state)
        {
            GaiaFlip.Exit(__state);
        }
    }

    // 5. 溶岩の固化。最下段 (lava0) が冷やされる/水をかけられると
    //    丘へ変わる処理を止める。lava3→lava0 の段階冷却は本体でも
    //    止まらない。「永遠の溶岩」法則は別条件としてそのまま残す。
    [HarmonyPatch(typeof(LavaHelper), nameof(LavaHelper.putOut))]
    internal static class LavaPutOutPatch
    {
        private static bool Prefix(WorldTile pTile)
        {
            if (!GaiaConfig.CustomEnabled)
            {
                return true;
            }
            if (!WorldLawLibrary.world_law_forever_lava.isEnabled() &&
                !GaiaConfig.SuppressLavaPutOut)
            {
                MapAction.increaseTile(pTile, pDamage: false);
            }
            return false;
        }
    }

    // 6. 草の種の魔法 (cast_grass_seeds)。本体は誓約ONで不発になる。
    //    許可側は本体の本文をそのまま再現する。
    [HarmonyPatch(typeof(ActionLibrary), nameof(ActionLibrary.castSpawnGrassSeeds))]
    internal static class GrassSeedsPatch
    {
        private static bool Prefix(BaseSimObject pTarget, WorldTile pTile,
            ref bool __result)
        {
            if (!GaiaConfig.CustomEnabled)
            {
                return true;
            }
            if (GaiaConfig.SuppressGrassSeeds)
            {
                __result = false;
                return false;
            }
            if (pTile == null && pTarget != null)
            {
                pTile = pTarget.current_tile;
            }
            if (pTile == null)
            {
                __result = false;
                return false;
            }
            World.world.drop_manager.spawn(pTile, "seeds_grass", 15f, -1f, -1L);
            __result = true;
            return false;
        }
    }

    // 7. 宗教儀式の世界変容。afterRiteWorldTransform が誓約ONで
    //    即 return する (変容バイオームの拡散が起きない)。
    [HarmonyPatch(typeof(PlotsLibrary), "afterRiteWorldTransform")]
    internal static class RiteTransformPatch
    {
        private static void Prefix(out GaiaFlip.State __state)
        {
            __state = GaiaFlip.Enter(GaiaConfig.SuppressRiteTransform);
        }

        private static void Finalizer(GaiaFlip.State __state)
        {
            GaiaFlip.Exit(__state);
        }
    }
}
