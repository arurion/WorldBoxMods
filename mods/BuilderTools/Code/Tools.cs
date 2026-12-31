using System;
using System.Collections.Generic;
using System.Reflection;
using NeoModLoader.General;
using NeoModLoader.General.UI.Tab;
using NeoModLoader.General.UI.Window;
using NeoModLoader.General.UI.Window.Layout;
using NeoModLoader.General.UI.Window.Utils.Extensions;
using UnityEngine;
using UnityEngine.UI;

namespace BuilderTools
{
    /// <summary>
    /// 建造物の配置・種類別取り壊し・移動・道路ブラシのツール群。
    /// AnarchyMod から分離したもので、単体でも通常ルール下で動く。
    ///
    /// 入口は神の力タブ列の専用タブ「ビルダー」に置き、ボタンから
    /// アイコン格子の選択ウィンドウを開く。種類を選ぶとその種類専用の
    /// 神の力が選択され、マップをクリックしたタイルへ配置／取り壊しが
    /// 行われる。名前はツールチップで出す。
    ///
    /// 配置は本体の BuildingManager.addBuilding(pCheckForBuild: true) を
    /// 通り、本体が canBuildFrom(tile, asset, null) で判定する
    /// （都市AI文脈ではないプレイヤー配置）。そのため単体では本体どおりの
    /// 配置判定になり、AnarchyMod 併用時はその重ね置き・近接間隔・
    /// 地形・バイオーム・ゾーン上限・全体上限の設定が自然に効く。
    /// AnarchyMod への参照は持たない（ハード依存なし）。重なった建物の
    /// 列挙だけ、AnarchyMod が居ればその重なり台帳をリフレクションで
    /// 読むソフト連携にする（居なければタイル参照の1件だけが対象）。
    ///
    /// 所属都市は本体仕様でタイルのゾーンから決まる（Building.city は
    /// current_tile.zone.city）。都市のゾーン内に置けばその都市の建物に
    /// なり、ゾーン外では無所属になる。保存される所属フィールドは
    /// 無いため、設定での切り替えは設けていない。
    ///
    /// 取り壊しは種類（建物アセット）で絞れる。AnarchyMod 併用で
    /// 重なっている場合は重なり台帳の全件から該当種類を探し、
    /// 一番上に置かれたものから1クリックに1件ずつ取り壊す。
    /// 「すべて」「建物のみ」「植物のみ」「都市建物のみ」は
    /// そのタイルの該当分をまとめて取り壊す。
    /// </summary>
    internal static class BuilderToolset
    {
        internal const string BuildPrefix = "builder_build_";
        internal const string DemolishPrefix = "builder_demolish_";
        private const string BuildWindowId = "builder_build_window";
        private const string DemolishWindowId = "builder_demolish_window";

        internal static void Init()
        {
            // 1件失敗しても残りのウィンドウ・ボタン・タブまで止めない
            TryInit(() => BuildSelectorWindow.CreateWindow(
                BuildWindowId, "builder_build_tool"));
            TryInit(() => DemolishSelectorWindow.CreateWindow(
                DemolishWindowId, "builder_demolish_tool"));

            PowerButton buildButton = null;
            PowerButton demolishButton = null;
            PowerButton moveButton = null;
            PowerButton roadButton = null;
            TryInit(() => buildButton = PowerButtonCreator.CreateWindowButton(
                "builder_build_tool", BuildWindowId, Icon("ui/Icons/iconCity")));
            TryInit(() => demolishButton = PowerButtonCreator.CreateWindowButton(
                "builder_demolish_tool", DemolishWindowId, Icon("ui/Icons/iconAxe")));
            TryInit(() =>
            {
                GodPower movePower = EnsurePower("builder_move_tool",
                    LocText("builder_move_tool", "Move building"),
                    LocText("builder_move_tool_description",
                        "Click a building or flora to pick it up, then click a tile to move it there."),
                    MoveBuilding);
                // 掴み判定はクリックしたタイル一点だけにする。
                // circ_1 は十字5タイルに click_power_action が呼ばれ、
                // 掴んだ直後に隣タイルへ置いてしまうため circ_0（1タイル）。
                movePower.force_brush = "circ_0";
                moveButton = PowerButtonCreator.CreateGodPowerButton(
                    "builder_move_tool", Icon("ui/Icons/iconGodFinger"));
            });
            TryInit(() =>
            {
                GameObject hint = new GameObject("BuilderToolsMoveHint");
                hint.AddComponent<MoveHintOverlay>();
                UnityEngine.Object.DontDestroyOnLoad(hint);
            });
            TryInit(() =>
            {
                GodPower roadPower = EnsurePower("builder_road_tool",
                    LocText("builder_road_tool", "Road brush"),
                    LocText("builder_road_tool_description",
                        "Paint road tiles anywhere, including over water and mountains."),
                    PaintRoad);
                roadPower.force_brush = null;
                roadPower.show_tool_sizes = true;
                roadPower.hold_action = true;
                // 表示されるブラシ範囲全体へ塗る。click_power_action は
                // 中心タイルに1回だけ呼ばれるため、ブラシ用アクションで
                // 現在のブラシ形状を走査する（本体の loopWithCurrentBrush
                // と同じ考え方）。表示と実際の配置範囲を一致させる。
                roadPower.click_power_action = null;
                roadPower.click_power_brush_action = PaintRoadBrush;
                roadButton = PowerButtonCreator.CreateGodPowerButton(
                    "builder_road_tool", Icon("ui/Icons/citizen_jobs/iconCitizenJobRoadBuilder"));
            });
            try
            {
                PowersTab tab = TabManager.CreateTab("builder", "builder_tab",
                    "builder_tab_description", Icon("ui/Icons/iconCity"));
                tab.SetLayout(new List<string> { "builder_tools" });
                if (buildButton != null)
                {
                    tab.AddPowerButton("builder_tools", buildButton);
                }
                if (demolishButton != null)
                {
                    tab.AddPowerButton("builder_tools", demolishButton);
                }
                if (moveButton != null)
                {
                    tab.AddPowerButton("builder_tools", moveButton);
                }
                if (roadButton != null)
                {
                    tab.AddPowerButton("builder_tools", roadButton);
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
                Debug.LogError("[BuilderTools] Failed to init tool part: " + e);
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
                // 判定はクリックしたタイル一点だけにする。circ_1 は
                // 十字5タイル表示で、移動・取り壊し・配置とも
                // ピンポイントで狙いづらいため circ_0（1タイル）。
                // 道路ブラシだけ後から force_brush を外して範囲塗りにする。
                force_brush = "circ_0",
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
            // 植物のゾーン・半径上限は addBuilding 経路では判定されない
            // ため、自然発生と同じ入口判定をここで行う。単体では本体
            // どおり上限が効き、AnarchyMod 併用時は ignore_zone_limits
            // がこの判定を外す。
            if (asset.flora && tile.zone != null &&
                tile.zone.hasReachedBuildingLimit(tile, asset))
            {
                EffectsLibrary.spawnAtTile("fx_bad_place", tile, 0.25f);
                return false;
            }
            // addBuilding(pCheckForBuild: true) は本体 canBuildFrom を通る。
            // 単体では本体判定、AnarchyMod 併用時はその設定が効く。
            // checkLimits も同様で、全体上限の無視が併用時に効く。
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
        /// 決まる本体仕様どおりに変わる。配置判定は行わないため、
        /// 単体・重ね置きOFFのときは移動先の既存建物が本体どおり
        /// 壊れ、AnarchyMod の重ね置きONでは壊れずに重なる
        /// （fillTiles 経由の setBuildingTile 判定による）。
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
                Debug.LogError("[BuilderTools] Failed to move building: " + e);
                return false;
            }
        }

        // ---- 移動の選択表示 ----

        private static GameObject _ghostObject;
        private static SpriteRenderer _ghostRenderer;

        internal static bool MoveToolSelected =>
            World.world != null &&
            World.world.getSelectedPowerID() == "builder_move_tool";

        /// <summary>ズームが浅く1タイルが小さい状態か。</summary>
        internal static bool ZoomTooShallow
        {
            get
            {
                try
                {
                    // orthographicSize は小さいほど拡大。15 で約40px/タイル
                    // （高さ1200px時）、28 を超えると約21px/タイル以下で
                    // ピンポイントに掴みにくい。
                    return World.world != null && World.world.camera != null &&
                           World.world.camera.orthographicSize > 28f;
                }
                catch (Exception)
                {
                    return false;
                }
            }
        }

        /// <summary>
        /// 選択表示の更新。移動ツールで掴んでいる間は掴んだ建物・植物の
        /// 基礎範囲と移動先ゴーストを、コンストラクタで種類を選択中は
        /// 配置先の基礎範囲とゴーストを表示する。本体のカーソル
        /// ハイライト（PlayerControl.highlightCursor）と同じ flashPixel で
        /// 基礎範囲を光らせ、マウス位置に半透明ゴーストを追従させる。
        /// 置ける位置は緑、置けない位置は赤で示す。
        /// 別ツールへ切り替えたら掴み状態も解除する。
        /// </summary>
        internal static void UpdatePreview()
        {
            try
            {
                if (_pickedBuilding != null)
                {
                    UpdateMovePreview();
                    return;
                }
                UpdateBuildPreview();
            }
            catch (Exception)
            {
                // 表示だけの処理なので失敗しても操作は止めない
            }
        }

        private static void UpdateMovePreview()
        {
            if (!MoveToolSelected || !_pickedBuilding.isAlive() ||
                _pickedBuilding.isOnRemove())
            {
                _pickedBuilding = null;
                HideGhost();
                return;
            }

            Building building = _pickedBuilding;
            BuildingFundament fundament = building.asset.fundament;
            WorldTile origin = building.current_tile;
            if (origin != null)
            {
                FlashFundament(building.asset, origin);
            }

            WorldTile mouse = World.world.getMouseTilePos();
            if (mouse == null)
            {
                HideGhost();
                return;
            }
            bool fits = FundamentFits(fundament, mouse);
            ShowGhost(building.asset, mouse, fits);
        }

        // 配置可否の判定はマウス位置か種類が変わったときだけ行う
        // （毎フレーム canBuildFrom を回すと、小さい植物のランダム判定で
        // 色がちらつくため）。
        private static WorldTile _previewTile;
        private static BuildingAsset _previewAsset;
        private static bool _previewPlaceable;

        /// <summary>
        /// コンストラクタで種類を選択中の配置先表示。マウス位置に
        /// 基礎範囲を光らせ、半透明ゴーストを追従させる。配置判定は
        /// 実際の配置と同じ canBuildFrom（AnarchyMod 併用時はその設定が
        /// 効く）と、植物のゾーン上限判定で行い、置ける位置は緑、
        /// 置けない位置は赤で示す。
        /// </summary>
        private static void UpdateBuildPreview()
        {
            string powerId = World.world != null
                ? World.world.getSelectedPowerID()
                : null;
            if (powerId == null || !powerId.StartsWith(BuildPrefix))
            {
                _previewTile = null;
                _previewAsset = null;
                HideGhost();
                return;
            }
            BuildingAsset asset = AssetManager.buildings.getSimple(
                powerId.Substring(BuildPrefix.Length));
            WorldTile mouse = World.world.getMouseTilePos();
            if (asset == null || mouse == null)
            {
                HideGhost();
                return;
            }

            if (_previewTile != mouse || _previewAsset != asset)
            {
                _previewTile = mouse;
                _previewAsset = asset;
                _previewPlaceable = IsPlaceable(asset, mouse);
            }

            FlashFundament(asset, mouse);
            ShowGhost(asset, mouse, _previewPlaceable);
        }

        private static bool IsPlaceable(BuildingAsset asset, WorldTile tile)
        {
            try
            {
                if (asset.flora && tile.zone != null &&
                    tile.zone.hasReachedBuildingLimit(tile, asset))
                {
                    return false;
                }
                return World.world.buildings.canBuildFrom(tile, asset, null);
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static void FlashFundament(BuildingAsset asset, WorldTile center)
        {
            BuildingFundament fundament = asset.fundament;
            for (int i = 0; i < fundament.width; i++)
            {
                for (int j = 0; j < fundament.height; j++)
                {
                    WorldTile tile = World.world.GetTile(
                        center.x - fundament.left + i,
                        center.y - fundament.bottom + j);
                    if (tile != null)
                    {
                        World.world.flash_effects.flashPixel(tile, 20);
                    }
                }
            }
        }

        private static bool FundamentFits(BuildingFundament fundament,
            WorldTile center)
        {
            for (int i = 0; i < fundament.width; i++)
            {
                for (int j = 0; j < fundament.height; j++)
                {
                    if (World.world.GetTile(center.x - fundament.left + i,
                            center.y - fundament.bottom + j) == null)
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        private static void ShowGhost(BuildingAsset asset, WorldTile mouse,
            bool placeable)
        {
            EnsureGhost();
            Sprite sprite = AssetIcon(asset);
            _ghostRenderer.sprite = sprite;
            _ghostRenderer.color = placeable
                ? new Color(0.4f, 1f, 0.4f, 0.55f)
                : new Color(1f, 0.3f, 0.3f, 0.55f);
            // スプライトの実寸は種類で大きく違うため、基礎範囲の幅に
            // 合わせて縮小し、基礎範囲の中心へ置く。
            BuildingFundament fundament = asset.fundament;
            float centerX = mouse.pos.x - fundament.left +
                            (fundament.width - 1) / 2f;
            float centerY = mouse.pos.y - fundament.bottom +
                            (fundament.height - 1) / 2f;
            if (sprite != null && sprite.bounds.size.x > 0f)
            {
                float scale = fundament.width / sprite.bounds.size.x;
                _ghostObject.transform.localScale =
                    new Vector3(scale, scale, 1f);
                _ghostObject.transform.position = new Vector3(
                    centerX - sprite.bounds.center.x * scale,
                    centerY - sprite.bounds.center.y * scale, -1f);
            }
            else
            {
                _ghostObject.transform.localScale = Vector3.one;
                _ghostObject.transform.position =
                    new Vector3(centerX, centerY, -1f);
            }
            _ghostObject.SetActive(true);
        }

        private static void EnsureGhost()
        {
            if (_ghostObject != null)
            {
                return;
            }
            _ghostObject = new GameObject("BuilderToolsMoveGhost");
            _ghostRenderer = _ghostObject.AddComponent<SpriteRenderer>();
            _ghostRenderer.sortingOrder = 10000;
            UnityEngine.Object.DontDestroyOnLoad(_ghostObject);
        }

        private static void HideGhost()
        {
            if (_ghostObject != null)
            {
                _ghostObject.SetActive(false);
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

        /// <summary>
        /// 現在のブラシ形状の全タイルへ道路を塗る。カーソル表示
        /// （highlightFrom が Config.current_brush_data を光らせる）と
        /// 同じ範囲になる。
        /// </summary>
        internal static bool PaintRoadBrush(WorldTile tile, GodPower power)
        {
            if (tile == null)
            {
                return false;
            }
            BrushData brush = Config.current_brush_data;
            if (brush == null || brush.pos == null || brush.pos.Length == 0)
            {
                MapAction.createRoadTile(tile);
                return false;
            }
            foreach (BrushPixelData pixel in brush.pos)
            {
                WorldTile target = World.world.GetTile(
                    tile.x + pixel.x, tile.y + pixel.y);
                if (target != null)
                {
                    MapAction.createRoadTile(target);
                }
            }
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
        /// タイル上の建物を下から置かれた順に返す。本体はタイル参照に
        /// 1件しか保持しないため、AnarchyMod 併用時はその重なり台帳
        /// （AnarchyMod.StackRegistry.Snapshot）をリフレクションで読んで
        /// 合わせる。AnarchyMod が無ければタイル参照の1件だけになる。
        /// </summary>
        private static List<Building> BuildingsOnTile(WorldTile tile)
        {
            List<Building> result = StackedBuildings(tile);
            Building current = tile.building;
            if (current != null && !result.Contains(current))
            {
                result.Add(current);
            }
            result.RemoveAll(b => b == null || !b.isAlive() || b.isOnRemove());
            return result;
        }

        private static MethodInfo _stackSnapshotMethod;
        private static bool _stackSnapshotSearched;

        private static List<Building> StackedBuildings(WorldTile tile)
        {
            if (!_stackSnapshotSearched)
            {
                _stackSnapshotSearched = true;
                try
                {
                    foreach (Assembly assembly in
                             AppDomain.CurrentDomain.GetAssemblies())
                    {
                        Type registry = assembly.GetType(
                            "AnarchyMod.StackRegistry", false);
                        if (registry != null)
                        {
                            _stackSnapshotMethod = registry.GetMethod(
                                "Snapshot",
                                BindingFlags.Public | BindingFlags.NonPublic |
                                BindingFlags.Static);
                            break;
                        }
                    }
                }
                catch (Exception)
                {
                    // 台帳が読めなければタイル参照だけに任せる
                }
            }
            if (_stackSnapshotMethod == null)
            {
                return new List<Building>();
            }
            try
            {
                if (_stackSnapshotMethod.Invoke(null,
                        new object[] { tile }) is List<Building> stacked)
                {
                    return stacked;
                }
            }
            catch (Exception)
            {
                // 失敗時はタイル参照だけに任せる
            }
            return new List<Building>();
        }
    }

    /// <summary>
    /// 本体のカーソルハイライトに相乗りして、移動・配置の選択表示を
    /// 毎フレーム更新する。
    /// </summary>
    [HarmonyLib.HarmonyPatch(typeof(PlayerControl), "highlightCursor")]
    internal static class MovePreviewPatch
    {
        private static void Postfix()
        {
            BuilderToolset.UpdatePreview();
        }
    }

    /// <summary>
    /// 移動ツール選択中にズームが浅いとき、拡大を促す案内を出す。
    /// 掴み判定はタイル一点のため、画面をある程度拡大した状態が前提。
    /// </summary>
    internal sealed class MoveHintOverlay : MonoBehaviour
    {
        private GameObject _panel;
        private Text _label;

        private void Awake()
        {
            try
            {
                Canvas canvas = gameObject.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 10000;
                gameObject.AddComponent<CanvasScaler>();

                _panel = new GameObject("BuilderToolsMoveHintPanel");
                _panel.transform.SetParent(transform, false);
                Image background = _panel.AddComponent<Image>();
                background.color = new Color(0f, 0f, 0f, 0.55f);
                background.raycastTarget = false;
                RectTransform panelRect =
                    _panel.GetComponent<RectTransform>();
                panelRect.anchorMin = new Vector2(0.5f, 0f);
                panelRect.anchorMax = new Vector2(0.5f, 0f);
                panelRect.pivot = new Vector2(0.5f, 0f);
                panelRect.anchoredPosition = new Vector2(0f, 70f);
                panelRect.sizeDelta = new Vector2(640f, 36f);

                GameObject labelObject =
                    new GameObject("BuilderToolsMoveHintLabel");
                labelObject.transform.SetParent(_panel.transform, false);
                _label = labelObject.AddComponent<Text>();
                _label.alignment = TextAnchor.MiddleCenter;
                _label.fontSize = 20;
                _label.color = Color.white;
                _label.raycastTarget = false;
                try
                {
                    _label.font = Resources.GetBuiltinResource<Font>(
                        "LegacyRuntime.ttf");
                }
                catch (Exception)
                {
                    // フォントが取れなければ既定に任せる
                }
                RectTransform labelRect =
                    labelObject.GetComponent<RectTransform>();
                labelRect.anchorMin = Vector2.zero;
                labelRect.anchorMax = Vector2.one;
                labelRect.offsetMin = Vector2.zero;
                labelRect.offsetMax = Vector2.zero;
                _panel.SetActive(false);
            }
            catch (Exception)
            {
                // 案内表示だけなので失敗しても止めない
            }
        }

        private void Update()
        {
            try
            {
                if (_panel == null)
                {
                    return;
                }
                bool show = BuilderToolset.MoveToolSelected &&
                            BuilderToolset.ZoomTooShallow;
                if (show && _label != null)
                {
                    _label.text = BuilderToolset.LocText(
                        "builder_move_zoom_hint",
                        "Zoom in to pick a building precisely.");
                }
                if (_panel.activeSelf != show)
                {
                    _panel.SetActive(show);
                }
            }
            catch (Exception)
            {
                // 案内表示だけなので失敗しても止めない
            }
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
            List<BuildingAsset> assets = BuilderToolset.SelectableAssets();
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
                AddCategoryButton("_all", "builder_demolish_all",
                    "ui/Icons/iconAxe");
                AddCategoryButton("_buildings", "builder_demolish_buildings",
                    "ui/Icons/iconCity");
                AddCategoryButton("_flora", "builder_demolish_flora",
                    "ui/Icons/iconSickle");
                AddCategoryButton("_city", "builder_demolish_city",
                    "ui/Icons/iconHoused");
            }

            foreach (BuildingAsset asset in assets)
            {
                string displayName = BuilderToolset.DisplayName(asset);
                string powerId;
                if (DemolishMode)
                {
                    powerId = BuilderToolset.DemolishPrefix + asset.id;
                    BuilderToolset.EnsurePower(powerId,
                        Loc("builder_demolish_prefix", "Demolish: ") + displayName,
                        Loc("builder_demolish_kind_description",
                            "Click a tile to demolish this kind, topmost first."),
                        BuilderToolset.Demolish);
                }
                else
                {
                    powerId = BuilderToolset.BuildPrefix + asset.id;
                    BuilderToolset.EnsurePower(powerId, displayName,
                        Loc("builder_build_kind_description",
                            "Click a tile to build this here."),
                        BuilderToolset.PlaceBuilding);
                }
                AddPowerButton(powerId, BuilderToolset.AssetIcon(asset));
            }
        }

        private void AddCategoryButton(string key, string localeKey, string iconPath)
        {
            string powerId = BuilderToolset.DemolishPrefix + key;
            BuilderToolset.EnsurePower(powerId,
                Loc(localeKey, localeKey),
                Loc("builder_demolish_category_description",
                    "Click a tile to demolish all matching buildings on it."),
                BuilderToolset.Demolish);
            AddPowerButton(powerId, BuilderToolset.Icon(iconPath));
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
