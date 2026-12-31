using System;
using System.Collections.Generic;
using NeoModLoader.General;
using NeoModLoader.General.UI.Tab;
using NeoModLoader.General.UI.Window;
using NeoModLoader.General.UI.Window.Layout;
using NeoModLoader.General.UI.Window.Utils.Extensions;
using UnityEngine;
using UnityEngine.UI;

namespace AnarchyMod
{
    /// <summary>
    /// 建造物などを自由に建てるツールと、種類を選んで取り壊すツール。
    ///
    /// 入口は神の力タブ列の専用タブ「アナーキー」に置き、ボタンから
    /// アイコン格子の選択ウィンドウを開く。種類を選ぶとその種類専用の
    /// 神の力が選択され、マップをクリックしたタイルへ配置／取り壊しが
    /// 行われる。名前はツールチップで出す。
    ///
    /// 配置は本体の BuildingManager.addBuilding(pCheckForBuild: true) を
    /// 通すため、重ね置き・近接間隔・地形制限の各設定がそのまま効く
    /// （設定OFFのルールは本体判定に戻る）。植物はプレイヤー配置の
    /// 文脈で置くため stack_flora が担当する。
    ///
    /// 所属都市は本体仕様でタイルのゾーンから決まる（Building.city は
    /// current_tile.zone.city）。都市のゾーン内に置けばその都市の建物に
    /// なり、ゾーン外では無所属になる。保存される所属フィールドは
    /// 無いため、設定での切り替えは設けていない。
    ///
    /// 取り壊しは種類（建物アセット）で絞れる。重なっている場合は
    /// タイル参照の建物だけでなく重なり台帳の全件から該当種類を探し、
    /// 一番上に置かれたものから1クリックに1件ずつ取り壊す。
    /// 「すべて」「建物のみ」「植物のみ」「都市建物のみ」は
    /// そのタイルの該当分をまとめて取り壊す。
    /// </summary>
    internal static class AnarchyTools
    {
        internal const string BuildPrefix = "anarchy_build_";
        internal const string DemolishPrefix = "anarchy_demolish_";
        private const string BuildWindowId = "anarchy_build_window";
        private const string DemolishWindowId = "anarchy_demolish_window";

        internal static void Init()
        {
            // 1件失敗しても残りのウィンドウ・ボタン・タブまで止めない
            TryInit(() => BuildSelectorWindow.CreateWindow(
                BuildWindowId, "anarchy_build_tool"));
            TryInit(() => DemolishSelectorWindow.CreateWindow(
                DemolishWindowId, "anarchy_demolish_tool"));

            PowerButton buildButton = null;
            PowerButton demolishButton = null;
            PowerButton moveButton = null;
            PowerButton roadButton = null;
            TryInit(() => buildButton = PowerButtonCreator.CreateWindowButton(
                "anarchy_build_tool", BuildWindowId, Icon("ui/Icons/iconCity")));
            TryInit(() => demolishButton = PowerButtonCreator.CreateWindowButton(
                "anarchy_demolish_tool", DemolishWindowId, Icon("ui/Icons/iconAxe")));
            TryInit(() =>
            {
                EnsurePower("anarchy_move_tool",
                    LocText("anarchy_move_tool", "Move building"),
                    LocText("anarchy_move_tool_description",
                        "Click a building or flora to pick it up, then click a tile to move it there."),
                    MoveBuilding);
                moveButton = PowerButtonCreator.CreateGodPowerButton(
                    "anarchy_move_tool", Icon("ui/Icons/iconGodFinger"));
            });
            TryInit(() =>
            {
                GodPower roadPower = EnsurePower("anarchy_road_tool",
                    LocText("anarchy_road_tool", "Road brush"),
                    LocText("anarchy_road_tool_description",
                        "Paint road tiles anywhere, including over water and mountains."),
                    PaintRoad);
                roadPower.force_brush = null;
                roadPower.show_tool_sizes = true;
                roadPower.hold_action = true;
                roadButton = PowerButtonCreator.CreateGodPowerButton(
                    "anarchy_road_tool", Icon("ui/Icons/citizen_jobs/iconCitizenJobRoadBuilder"));
            });
            try
            {
                PowersTab tab = TabManager.CreateTab("anarchy", "anarchy_tab",
                    "anarchy_tab_description", Icon("ui/Icons/iconCity"));
                tab.SetLayout(new List<string> { "anarchy_tools" });
                if (buildButton != null)
                {
                    tab.AddPowerButton("anarchy_tools", buildButton);
                }
                if (demolishButton != null)
                {
                    tab.AddPowerButton("anarchy_tools", demolishButton);
                }
                if (moveButton != null)
                {
                    tab.AddPowerButton("anarchy_tools", moveButton);
                }
                if (roadButton != null)
                {
                    tab.AddPowerButton("anarchy_tools", roadButton);
                }
                tab.UpdateLayout();
            }
            catch (Exception)
            {
                // 専用タブを作れない環境では「その他」タブ末尾へ置く
                PowersTab other = PowerButtonCreator.GetTab("other");
                if (other != null)
                {
                    if (buildButton != null)
                    {
                        PowerButtonCreator.AddButtonToTab(buildButton, other);
                    }
                    if (demolishButton != null)
                    {
                        PowerButtonCreator.AddButtonToTab(demolishButton, other);
                    }
                    if (moveButton != null)
                    {
                        PowerButtonCreator.AddButtonToTab(moveButton, other);
                    }
                    if (roadButton != null)
                    {
                        PowerButtonCreator.AddButtonToTab(roadButton, other);
                    }
                }
            }
        }

        private static void TryInit(Action action)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                Debug.LogError("[AnarchyMod] Failed to init tool part: " + e);
            }
        }

        internal static Sprite Icon(string path)
        {
            try
            {
                Sprite sprite = SpriteTextureLoader.getSprite(path);
                if (sprite != null)
                {
                    return sprite;
                }
            }
            catch (Exception)
            {
                // フォールバックへ
            }
            try
            {
                return SpriteTextureLoader.getSprite("ui/icons/iconQuestionMark");
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>選択肢に出す建物アセット（テンプレートを除く）。</summary>
        internal static List<BuildingAsset> SelectableAssets()
        {
            List<BuildingAsset> assets = new List<BuildingAsset>();
            foreach (BuildingAsset asset in AssetManager.buildings.list)
            {
                if (asset == null || string.IsNullOrEmpty(asset.id) ||
                    asset.id.StartsWith("$"))
                {
                    continue;
                }
                assets.Add(asset);
            }
            assets.Sort((a, b) =>
            {
                int group = GroupOf(a).CompareTo(GroupOf(b));
                return group != 0 ? group : string.CompareOrdinal(a.id, b.id);
            });
            return assets;
        }

        private static int GroupOf(BuildingAsset asset)
        {
            if (asset.city_building)
            {
                return 0;
            }
            return asset.flora ? 1 : 2;
        }

        internal static string DisplayName(BuildingAsset asset)
        {
            foreach (string key in new[] { "building_" + asset.id, asset.id })
            {
                try
                {
                    if (LocalizedTextManager.stringExists(key))
                    {
                        string text = LocalizedTextManager.getText(key);
                        if (!string.IsNullOrEmpty(text) && text != key)
                        {
                            return text;
                        }
                    }
                }
                catch (Exception)
                {
                    // 次の候補へ
                }
            }
            return asset.id.Replace('_', ' ');
        }

        internal static Sprite AssetIcon(BuildingAsset asset)
        {
            try
            {
                Sprite[] sprites = asset.loadBuildingSpriteList();
                if (sprites != null)
                {
                    foreach (Sprite sprite in sprites)
                    {
                        if (sprite == null)
                        {
                            continue;
                        }
                        string name = sprite.name.ToLowerInvariant();
                        if (name.Contains("ruin") || name.Contains("construction") ||
                            name.Contains("spawn") || name.Contains("mini") ||
                            name.Contains("shadow") || name.Contains("disabled"))
                        {
                            continue;
                        }
                        return sprite;
                    }
                    if (sprites.Length > 0 && sprites[0] != null)
                    {
                        return sprites[0];
                    }
                }
            }
            catch (Exception)
            {
                // フォールバックへ
            }
            return Icon("ui/icons/iconQuestionMark");
        }

        /// <summary>
        /// 種類専用の神の力を登録する（未登録のときだけ）。
        /// ツールチップ名は name をキーとして引かれるため、
        /// 表示名をロケールへ動的に登録しておく。
        /// </summary>
        internal static GodPower EnsurePower(string powerId, string displayName,
            string description, PowerAction action)
        {
            GodPower existing = AssetManager.powers.getSimple(powerId);
            if (existing != null)
            {
                return existing;
            }
            try
            {
                if (!LocalizedTextManager.stringExists(powerId))
                {
                    LocalizedTextManager.add(powerId, displayName);
                }
                if (!LocalizedTextManager.stringExists(powerId + "_description"))
                {
                    LocalizedTextManager.add(powerId + "_description", description);
                }
            }
            catch (Exception)
            {
                // ツールチップ名が引けなくても配置自体は動く
            }
            GodPower power = new GodPower
            {
                id = powerId,
                name = powerId,
                type = PowerActionType.PowerSpecial,
                force_brush = "circ_1",
                mouse_hold_animation = MouseHoldAnimation.Sprinkle,
                set_used_camera_drag_on_long_move = true,
                click_power_action = action
            };
            AssetManager.powers.add(power);
            return power;
        }

        // ---- 配置 ----

        internal static bool PlaceBuilding(WorldTile tile, GodPower power)
        {
            if (tile == null || power == null ||
                !power.id.StartsWith(BuildPrefix))
            {
                return false;
            }
            BuildingAsset asset = AssetManager.buildings.getSimple(
                power.id.Substring(BuildPrefix.Length));
            if (asset == null)
            {
                return false;
            }
            bool flora = asset.flora;
            if (flora)
            {
                PlacementContext.EnterPlayerFlora();
            }
            try
            {
                Building building = World.world.buildings.addBuilding(
                    asset, tile, pCheckForBuild: true, pSfx: true);
                if (building == null)
                {
                    EffectsLibrary.spawnAtTile("fx_bad_place", tile, 0.25f);
                    return false;
                }
                asset.checkLimits(building);
                return true;
            }
            finally
            {
                if (flora)
                {
                    PlacementContext.ExitPlayerFlora();
                }
            }
        }

        internal static string LocText(string key, string fallback)
        {
            try
            {
                if (LocalizedTextManager.stringExists(key))
                {
                    string text = LocalizedTextManager.getText(key);
                    if (!string.IsNullOrEmpty(text) && text != key)
                    {
                        return text;
                    }
                }
            }
            catch (Exception)
            {
                // フォールバックを使う
            }
            return fallback;
        }

        // ---- 移動（Move It 相当） ----

        private static Building _pickedBuilding;

        /// <summary>
        /// 1回目のクリックで一番上の建物・植物を持ち上げ、2回目の
        /// クリックでそのタイルへ移す。所属都市は移動先のゾーンから
        /// 決まる本体仕様どおりに変わる。重ね置きがOFFのときは
        /// 移動先の既存建物が本体どおり壊れる。
        /// </summary>
        internal static bool MoveBuilding(WorldTile tile, GodPower power)
        {
            if (tile == null)
            {
                return false;
            }
            if (_pickedBuilding == null || !_pickedBuilding.isAlive() ||
                _pickedBuilding.isOnRemove())
            {
                List<Building> candidates = BuildingsOnTile(tile);
                if (candidates.Count == 0)
                {
                    EffectsLibrary.spawnAtTile("fx_bad_place", tile, 0.25f);
                    return false;
                }
                _pickedBuilding = candidates[candidates.Count - 1];
                EffectsLibrary.spawnAtTile("fx_spawn", tile, 0.25f);
                return true;
            }

            Building building = _pickedBuilding;
            _pickedBuilding = null;
            if (building.current_tile == tile)
            {
                return true;
            }
            BuildingFundament fundament = building.asset.fundament;
            for (int i = 0; i < fundament.width; i++)
            {
                for (int j = 0; j < fundament.height; j++)
                {
                    if (World.world.GetTile(tile.x - fundament.left + i,
                            tile.y - fundament.bottom + j) == null)
                    {
                        EffectsLibrary.spawnAtTile("fx_bad_place", tile, 0.25f);
                        return false;
                    }
                }
            }

            bool flora = building.asset.flora;
            if (flora)
            {
                PlacementContext.EnterPlayerFlora();
            }
            try
            {
                building.current_tile.zone.removeBuildingMain(building);
                building.clearTiles();
                building.zones.Clear();
                building.current_tile = tile;
                building.data.mainX = tile.pos.x;
                building.data.mainY = tile.pos.y;
                tile.zone.addBuildingMain(building);
                System.Reflection.MethodInfo fillTiles =
                    typeof(Building).GetMethod("fillTiles",
                        System.Reflection.BindingFlags.NonPublic |
                        System.Reflection.BindingFlags.Instance);
                if (fillTiles != null)
                {
                    fillTiles.Invoke(building, null);
                }
                building.current_position = tile.pos;
                building.setPositionDirty();
                building.updatePosition();
                if (tile.zone_city != null && tile.zone_city.kingdom != null)
                {
                    building.setKingdom(tile.zone_city.kingdom);
                }
                EffectsLibrary.spawnAtTile("fx_spawn", tile, 0.25f);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("[AnarchyMod] Failed to move building: " + e);
                return false;
            }
            finally
            {
                if (flora)
                {
                    PlacementContext.ExitPlayerFlora();
                }
            }
        }

        // ---- 道路ブラシ ----

        /// <summary>
        /// 本体にプレイヤー用道路パワーが無いため新設する。道路は
        /// topタイルなので、水上・山・建物の上にも引ける。
        /// </summary>
        internal static bool PaintRoad(WorldTile tile, GodPower power)
        {
            if (tile == null)
            {
                return false;
            }
            MapAction.createRoadTile(tile);
            return false;
        }

        // ---- 取り壊し ----

        internal static bool Demolish(WorldTile tile, GodPower power)
        {
            if (tile == null || power == null ||
                !power.id.StartsWith(DemolishPrefix))
            {
                return false;
            }
            string key = power.id.Substring(DemolishPrefix.Length);
            List<Building> candidates = BuildingsOnTile(tile);
            List<Building> targets = new List<Building>();

            if (key.StartsWith("_"))
            {
                // カテゴリ指定は該当分をまとめて取り壊す
                foreach (Building building in candidates)
                {
                    if (MatchesCategory(building, key))
                    {
                        targets.Add(building);
                    }
                }
            }
            else
            {
                // 種類指定は一番上に置かれた該当種類を1件だけ取り壊す
                for (int i = candidates.Count - 1; i >= 0; i--)
                {
                    if (candidates[i].asset.id == key)
                    {
                        targets.Add(candidates[i]);
                        break;
                    }
                }
            }

            if (targets.Count == 0)
            {
                EffectsLibrary.spawnAtTile("fx_bad_place", tile, 0.25f);
                return false;
            }
            foreach (Building building in targets)
            {
                if (building.isAlive() && !building.isOnRemove())
                {
                    building.startDestroyBuilding();
                }
            }
            return true;
        }

        private static bool MatchesCategory(Building building, string key)
        {
            switch (key)
            {
                case "_all":
                    return true;
                case "_buildings":
                    return !building.asset.flora;
                case "_flora":
                    return building.asset.flora;
                case "_city":
                    return building.asset.city_building;
                default:
                    return false;
            }
        }

        /// <summary>
        /// タイル上の建物を下から置かれた順に返す。タイル参照は
        /// 最後に置いた1件しか指さないため、重なり台帳と合わせる。
        /// </summary>
        private static List<Building> BuildingsOnTile(WorldTile tile)
        {
            List<Building> result = StackRegistry.Snapshot(tile);
            Building current = tile.building;
            if (current != null && !result.Contains(current))
            {
                result.Add(current);
            }
            result.RemoveAll(b => b == null || !b.isAlive() || b.isOnRemove());
            return result;
        }
    }

    /// <summary>アイコン格子の選択ウィンドウ共通部。</summary>
    internal abstract class SelectorWindowBase<T> : AutoLayoutWindow<T>
        where T : SelectorWindowBase<T>
    {
        private AutoGridLayoutGroup _grid;
        private int _builtAssetCount = -1;

        protected abstract bool DemolishMode { get; }

        protected override void Init()
        {
            // BeginSubGroup は ContentSizeFitter を付けないため、そのまま
            // AutoGridLayoutGroup.Setup を呼ぶと fitter 参照でNREになる
            // （Setup はプレハブ側に fitter がある前提）。NML自身の
            // BeginGridGroup 拡張は fitter を足してから設定する正規経路。
            // 公式PowerButton実寸32x32、間隔3、6列で幅207（内容幅210に収まる）
            _grid = this.BeginGridGroup(6,
                GridLayoutGroup.Constraint.FixedColumnCount,
                default(Vector2), new Vector2(32f, 32f), new Vector2(3f, 3f));
        }

        public override void OnNormalEnable()
        {
            RebuildIfNeeded();
        }

        private void RebuildIfNeeded()
        {
            if (_grid == null)
            {
                return;
            }
            List<BuildingAsset> assets = AnarchyTools.SelectableAssets();
            if (_builtAssetCount == assets.Count)
            {
                return;
            }
            _builtAssetCount = assets.Count;

            for (int i = _grid.transform.childCount - 1; i >= 0; i--)
            {
                Destroy(_grid.transform.GetChild(i).gameObject);
            }

            if (DemolishMode)
            {
                AddCategoryButton("_all", "anarchy_demolish_all",
                    "ui/Icons/iconAxe");
                AddCategoryButton("_buildings", "anarchy_demolish_buildings",
                    "ui/Icons/iconCity");
                AddCategoryButton("_flora", "anarchy_demolish_flora",
                    "ui/Icons/iconSickle");
                AddCategoryButton("_city", "anarchy_demolish_city",
                    "ui/Icons/iconHoused");
            }

            foreach (BuildingAsset asset in assets)
            {
                string displayName = AnarchyTools.DisplayName(asset);
                string powerId;
                if (DemolishMode)
                {
                    powerId = AnarchyTools.DemolishPrefix + asset.id;
                    AnarchyTools.EnsurePower(powerId,
                        Loc("anarchy_demolish_prefix", "Demolish: ") + displayName,
                        Loc("anarchy_demolish_kind_description",
                            "Click a tile to demolish this kind, topmost first."),
                        AnarchyTools.Demolish);
                }
                else
                {
                    powerId = AnarchyTools.BuildPrefix + asset.id;
                    AnarchyTools.EnsurePower(powerId, displayName,
                        Loc("anarchy_build_kind_description",
                            "Click a tile to build this here."),
                        AnarchyTools.PlaceBuilding);
                }
                AddPowerButton(powerId, AnarchyTools.AssetIcon(asset));
            }
        }

        private void AddCategoryButton(string key, string localeKey, string iconPath)
        {
            string powerId = AnarchyTools.DemolishPrefix + key;
            AnarchyTools.EnsurePower(powerId,
                Loc(localeKey, localeKey),
                Loc("anarchy_demolish_category_description",
                    "Click a tile to demolish all matching buildings on it."),
                AnarchyTools.Demolish);
            AddPowerButton(powerId, AnarchyTools.Icon(iconPath));
        }

        private void AddPowerButton(string powerId, Sprite icon)
        {
            PowerButton button = PowerButtonCreator.CreateGodPowerButton(
                powerId, icon);
            if (button == null)
            {
                return;
            }
            _grid.AddChild(button.gameObject);
            Button unityButton = button.GetComponent<Button>();
            if (unityButton != null)
            {
                unityButton.onClick.AddListener(() =>
                {
                    if (ScrollWindowComponent != null)
                    {
                        ScrollWindowComponent.clickHide();
                    }
                });
            }
        }

        private static string Loc(string key, string fallback)
        {
            try
            {
                if (LocalizedTextManager.stringExists(key))
                {
                    string text = LocalizedTextManager.getText(key);
                    if (!string.IsNullOrEmpty(text) && text != key)
                    {
                        return text;
                    }
                }
            }
            catch (Exception)
            {
                // フォールバックを使う
            }
            return fallback;
        }
    }

    internal sealed class BuildSelectorWindow : SelectorWindowBase<BuildSelectorWindow>
    {
        protected override bool DemolishMode => false;
    }

    internal sealed class DemolishSelectorWindow : SelectorWindowBase<DemolishSelectorWindow>
    {
        protected override bool DemolishMode => true;
    }
}
