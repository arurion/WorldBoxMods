using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using NeoModLoader.api;

namespace WorldLawCustom
{
    /// <summary>
    /// 世界法則「ガイアの契約」(world_law_gaias_covenant) がまとめて
    /// 抑えている要素を、要素ごとに個別ON/OFFできるようにするMOD。
    ///
    /// 本体で誓約を参照している箇所は次のとおり (decompiled確認済み)。
    /// 1. MapAction.checkTileDamageGaiaCovenant: 地形ダメージ
    ///    (decreaseTile / increaseTile の pDamage 経路。地震・竜巻・
    ///     反物質爆弾・熱の上層除去・落石などもここを通る。
    ///     life / explodable タイルは本体でも例外でダメージが通る)
    /// 2. WorldBehaviourActionFire.updateFire: 火災の延焼
    /// 3. GreyGooLayer.checkAroundTiles: 灰色粘液の拡散
    /// 4. Heat.addTile (heat &gt; 30 以降): 熱による砂化・溶岩化
    /// 5. LavaHelper.putOut: 最下段溶岩の丘への固化
    ///    (world_law_forever_lava と共通の条件)
    /// 6. ActionLibrary.castSpawnGrassSeeds: 草の種の魔法
    /// 7. PlotsLibrary.afterRiteWorldTransform: 宗教儀式の世界変容
    /// 8. MusicBoxLibrary の GreyGoo 音楽条件 (拡散抑制中は画面内に
    ///    灰色粘液が見えるときだけ鳴る)。これは 3 に連動させる。
    ///
    /// 既定では何も変えない。マスタースイッチ
    /// (gaia_custom_enabled, 既定OFF) がOFFの間は全パッチが本体の
    /// 判定をそのまま通す。ONの間は世界法則の状態の代わりに
    /// 要素ごとの「抑制」スイッチが効く。各要素スイッチの既定はON
    /// (= 誓約ONと同じ組み合わせ) なので、マスターをONにして
    /// 例外にしたい要素だけOFFにする使い方を想定している。
    /// 逆に誓約OFFのまま1要素だけ抑えることもできる
    /// (マスターON + その要素以外OFF)。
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
                    LogError("Failed to apply WorldLawCustom patch " + type.Name + ": " + e);
                }
            }

            try
            {
                GreyGooMusic.Install();
            }
            catch (Exception e)
            {
                LogError("Failed to install WorldLawCustom grey goo music: " + e);
            }
        }

        public override void PostInit()
        {
            base.PostInit();
            try
            {
                GreyGooMusic.Install();
            }
            catch (Exception e)
            {
                LogError("Failed to install WorldLawCustom grey goo music: " + e);
            }
        }
    }

    internal static class GaiaConfig
    {
        private const string Group = "gaia_covenant_custom";

        /// <summary>細分指定のマスター。OFFなら本体どおり。</summary>
        public static bool CustomEnabled => Get("gaia_custom_enabled", false);

        public static bool SuppressTerrainDamage =>
            Get("gaia_suppress_terrain_damage", true);
        public static bool SuppressFireSpread =>
            Get("gaia_suppress_fire_spread", true);
        public static bool SuppressGreyGoo =>
            Get("gaia_suppress_grey_goo", true);
        public static bool SuppressHeatTerrain =>
            Get("gaia_suppress_heat_terrain", true);
        public static bool SuppressLavaPutOut =>
            Get("gaia_suppress_lava_put_out", true);
        public static bool SuppressGrassSeeds =>
            Get("gaia_suppress_grass_seeds", true);
        public static bool SuppressRiteTransform =>
            Get("gaia_suppress_rite_transform", true);

        /// <summary>
        /// 要素が現在抑制されているか。マスターOFFなら誓約の状態、
        /// ONなら要素スイッチの値。
        /// </summary>
        public static bool EffectiveSuppress(bool elementSwitch)
        {
            if (!CustomEnabled)
            {
                WorldLawAsset law = WorldLawLibrary.world_law_gaias_covenant;
                return law != null && law.isEnabled();
            }
            return elementSwitch;
        }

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
    /// 本体メソッドの内部で誓約の isEnabled() を直接読んでいる箇所
    /// (延焼・灰色粘液・熱・儀式変容) 用に、メソッド実行中だけ
    /// 誓約のキャッシュ済み有効フラグを要素スイッチの値へ差し替える。
    /// 終了時 (例外時含む) に必ず元の値へ戻す。
    ///
    /// 差し替え中に呼ばれる地形ダメージ判定は専用パッチが設定値から
    /// 直接計算するため、この差し替えの影響を受けない。それ以外の
    /// 誓約参照は上記メソッドの内部からは呼ばれないことを
    /// decompiled ソースで確認済み。
    /// </summary>
    internal static class GaiaFlip
    {
        private static readonly AccessTools.FieldRef<WorldLawAsset, bool> CachedEnabled =
            AccessTools.FieldRefAccess<WorldLawAsset, bool>("_cached_enabled");

        internal struct State
        {
            public bool Applied;
            public bool Previous;
        }

        public static State Enter(bool elementSwitch)
        {
            State state = new State();
            if (!GaiaConfig.CustomEnabled)
            {
                return state;
            }
            WorldLawAsset law = WorldLawLibrary.world_law_gaias_covenant;
            if (law == null)
            {
                return state;
            }
            state.Previous = CachedEnabled(law);
            CachedEnabled(law) = elementSwitch;
            state.Applied = true;
            return state;
        }

        public static void Exit(State state)
        {
            if (!state.Applied)
            {
                return;
            }
            WorldLawAsset law = WorldLawLibrary.world_law_gaias_covenant;
            if (law != null)
            {
                CachedEnabled(law) = state.Previous;
            }
        }
    }

    /// <summary>
    /// 灰色粘液の音楽条件 (MusicBoxLibrary の GreyGoo アセットの
    /// special_delegate_units) を、灰色粘液拡散スイッチに連動させる。
    /// 本体の条件は「誓約OFF、またはミニマップ表示中なら無条件で鳴り、
    /// 誓約ONなら画面内のゾーンに灰色粘液があるときだけ鳴る」。
    /// ここでは誓約の代わりに拡散抑制の実効値を読む版へ差し替える。
    /// マスターOFF時は実効値が誓約の状態そのものなので本体どおり。
    /// </summary>
    internal static class GreyGooMusic
    {
        private static bool _installed;

        public static void Install()
        {
            if (_installed || AssetManager.music_box == null)
            {
                return;
            }
            MusicAsset asset = AssetManager.music_box.get("GreyGoo");
            if (asset == null)
            {
                return;
            }
            asset.special_delegate_units = container =>
            {
                if (!World.world.grey_goo_layer.isActive())
                {
                    return;
                }
                if (!GaiaConfig.EffectiveSuppress(GaiaConfig.SuppressGreyGoo) ||
                    MapBox.isRenderMiniMap())
                {
                    container.units = 1;
                    return;
                }
                List<TileZone> visibleZones =
                    World.world.zone_camera.getVisibleZones();
                for (int i = 0; i < visibleZones.Count; i++)
                {
                    if (visibleZones[i].hasTilesOfType(TileLibrary.grey_goo))
                    {
                        container.units = 1;
                        break;
                    }
                }
            };
            _installed = true;
        }
    }
}
