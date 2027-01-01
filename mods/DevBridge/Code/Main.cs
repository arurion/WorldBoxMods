using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Reflection;
using NeoModLoader.api;
using UnityEngine;
using UnityEngine.UI;

namespace DevBridge
{
    /// <summary>
    /// 開発専用MOD。ファイルキュー経由で外部（CLI/MCP）からゲーム内操作を
    /// 受け付ける。任意操作の口になるため、通信はローカルファイルのみで
    /// ネットワークには一切開かない。公開用MODではない。
    ///
    /// キュー: Application.persistentDataPath/DevBridge/queue/*.json
    /// 結果:   Application.persistentDataPath/DevBridge/done/&lt;同じ名前&gt;.json
    /// 撮影:   Application.persistentDataPath/DevBridge/shots/*.png
    ///
    /// コマンドJSON例: {"id":"1","cmd":"state_dump"}
    ///                  {"id":"2","cmd":"open_window","window":"kingdoms_list"}
    /// </summary>
    public class Main : BasicMod<Main>
    {
        private string _queueDir;
        private string _doneDir;
        private string _shotsDir;
        private float _nextPoll;
        private readonly List<PendingShot> _pendingShots = new List<PendingShot>();

        private class PendingShot
        {
            public string ResultPath;
            public string Id;
            public string ShotPath;
            public float Deadline;
        }

        protected override void OnModLoad()
        {
            string root = Path.Combine(Application.persistentDataPath, "DevBridge");
            _queueDir = Path.Combine(root, "queue");
            _doneDir = Path.Combine(root, "done");
            _shotsDir = Path.Combine(root, "shots");
            Directory.CreateDirectory(_queueDir);
            Directory.CreateDirectory(_doneDir);
            Directory.CreateDirectory(_shotsDir);
            LogInfo("DevBridge queue: " + _queueDir);
        }

        private void Update()
        {
            if (_queueDir == null || Time.unscaledTime < _nextPoll)
            {
                return;
            }
            _nextPoll = Time.unscaledTime + 0.25f;
            PollQueue();
            PollShots();
        }

        private void PollQueue()
        {
            string[] files;
            try
            {
                files = Directory.GetFiles(_queueDir, "*.json");
            }
            catch (Exception e)
            {
                LogError("DevBridge queue read failed: " + e.Message);
                return;
            }
            Array.Sort(files, StringComparer.Ordinal);
            foreach (string file in files)
            {
                string name = Path.GetFileName(file);
                string resultPath = Path.Combine(_doneDir, name);
                string text;
                try
                {
                    text = File.ReadAllText(file);
                    File.Delete(file);
                }
                catch (Exception)
                {
                    continue; // 書き込み途中かもしれないので次回に回す
                }
                Execute(text, resultPath);
            }
        }

        private void PollShots()
        {
            for (int i = _pendingShots.Count - 1; i >= 0; i--)
            {
                PendingShot shot = _pendingShots[i];
                bool exists = File.Exists(shot.ShotPath) && new FileInfo(shot.ShotPath).Length > 0;
                if (exists)
                {
                    WriteResult(shot.ResultPath, shot.Id, true,
                        "\"path\":" + Json.Str(shot.ShotPath) +
                        ",\"bytes\":" + new FileInfo(shot.ShotPath).Length);
                    _pendingShots.RemoveAt(i);
                }
                else if (Time.unscaledTime > shot.Deadline)
                {
                    WriteResult(shot.ResultPath, shot.Id, false,
                        "\"error\":" + Json.Str("screenshot timeout: " + shot.ShotPath));
                    _pendingShots.RemoveAt(i);
                }
            }
        }

        private void Execute(string text, string resultPath)
        {
            string id = Json.GetString(text, "id") ?? Path.GetFileNameWithoutExtension(resultPath);
            string cmd = Json.GetString(text, "cmd") ?? "";
            try
            {
                switch (cmd)
                {
                    case "ping":
                        WriteResult(resultPath, id, true, "\"pong\":true");
                        break;
                    case "state_dump":
                        WriteResult(resultPath, id, true, StateDump());
                        break;
                    case "list_windows":
                        WriteResult(resultPath, id, true, ListWindows());
                        break;
                    case "open_window":
                        OpenWindow(Json.GetString(text, "window"));
                        WriteResult(resultPath, id, true,
                            "\"current_window\":" + Json.Str(CurrentWindowId()));
                        break;
                    case "close_window":
                        ScrollWindow current = ScrollWindow.getCurrentWindow();
                        if (current != null)
                        {
                            current.clickCloseButton();
                        }
                        WriteResult(resultPath, id, true,
                            "\"closed\":" + (current != null ? "true" : "false"));
                        break;
                    case "open_pencil":
                        WriteResult(resultPath, id, true,
                            "\"clicked\":" + (ClickButtonByName("tab_alleditor") || ClickButtonByName("AllEditorEditButton") ? "true" : "false"));
                        break;
                    case "click_button":
                        string buttonName = Json.GetString(text, "name");
                        string buttonText = Json.GetString(text, "text");
                        bool clicked = buttonText != null
                            ? ClickButtonByText(buttonText)
                            : ClickButtonByName(buttonName);
                        WriteResult(resultPath, id, true,
                            "\"clicked\":" + (clicked ? "true" : "false"));
                        break;
                    case "screenshot":
                        StartScreenshot(id, resultPath, Json.GetString(text, "name"));
                        break;
                    case "set_speed":
                        WriteResult(resultPath, id, true, SetSpeed(text));
                        break;
                    case "set_debug":
                        bool on = Json.GetBool(text, "on") ?? true;
                        DebugConfig.setOption(DebugOption.DebugButton, on);
                        if (DebugConfig.instance != null && DebugConfig.instance.debugButton != null)
                        {
                            DebugConfig.instance.debugButton.SetActive(on);
                        }
                        WriteResult(resultPath, id, true,
                            "\"debug_enabled\":" + (DebugConfig.debug_enabled ? "true" : "false"));
                        break;
                    case "new_world":
                        WriteResult(resultPath, id, true, NewWorld(text));
                        break;
                    case "make_civ":
                        WriteResult(resultPath, id, true, MakeCiv(Json.GetString(text, "species") ?? "human"));
                        break;
                    case "ensure_meta":
                        WriteResult(resultPath, id, true, EnsureMeta());
                        break;
                    case "open_meta":
                        WriteResult(resultPath, id, true, OpenMeta(Json.GetString(text, "type")));
                        break;
                    case "click_plus":
                        WriteResult(resultPath, id, true,
                            "\"clicked\":" + (ClickCityPlus(Json.GetString(text, "kind")) ? "true" : "false"));
                        break;
                    case "set_language":
                        string lang = Json.GetString(text, "lang") ?? "ja";
                        LocalizedTextManager.instance.setLanguage(lang);
                        WriteResult(resultPath, id, true, "\"lang\":" + Json.Str(lang));
                        break;
                    case "list_buttons":
                        WriteResult(resultPath, id, true, ListButtons());
                        break;
                    case "open_mod_config":
                        WriteResult(resultPath, id, true, OpenModConfig(Json.GetString(text, "mod") ?? "AllEditor"));
                        break;
                    case "hide_console":
                        WorldBoxConsole.Console console =
                            UnityEngine.Object.FindObjectOfType<WorldBoxConsole.Console>();
                        if (console != null)
                        {
                            console.Hide();
                        }
                        WriteResult(resultPath, id, true,
                            "\"hidden\":" + (console != null ? "true" : "false"));
                        break;
                    case "scroll_window":
                        WriteResult(resultPath, id, true, ScrollCurrentWindow(Json.GetNumber(text, "amount") ?? 1));
                        break;
                    case "progress_status":
                        WriteResult(resultPath, id, true, ProgressStatus());
                        break;
                    case "progress_close":
                        WriteResult(resultPath, id, true, ProgressClose());
                        break;
                    case "use_power":
                        WriteResult(resultPath, id, true, UsePower(text));
                        break;
                    case "tile_info":
                        WriteResult(resultPath, id, true, TileInfo(text));
                        break;
                    case "progress_restore":
                        WriteResult(resultPath, id, true, ProgressRestore());
                        break;
                    case "set_brush":
                        Config.current_brush =
                            Json.GetString(text, "brush") ?? "circ_1";
                        WriteResult(resultPath, id, true,
                            "\"brush\":" + Json.Str(Config.current_brush) +
                            ",\"brush_tiles\":" +
                            (Config.current_brush_data?.pos?.Length ?? 0));
                        break;
                    case "set_camera":
                        WriteResult(resultPath, id, true, SetCamera(text));
                        break;
                    case "select_power":
                        WriteResult(resultPath, id, true, SelectPower(text));
                        break;
                    case "power_names":
                        WriteResult(resultPath, id, true, PowerNames(text));
                        break;
                    case "speed_control":
                        WriteResult(resultPath, id, true, SpeedControl(text));
                        break;
                    case "clock_ui":
                        WriteResult(resultPath, id, true, ClockUi(text));
                        break;
                    case "alleditor_treasury":
                        WriteResult(resultPath, id, true, AllEditorTreasury());
                        break;
                    default:
                        WriteResult(resultPath, id, false,
                            "\"error\":" + Json.Str("unknown cmd: " + cmd));
                        break;
                }
            }
            catch (Exception e)
            {
                WriteResult(resultPath, id, false, "\"error\":" + Json.Str(e.ToString()));
            }
        }


        // AllEditor 王国国庫編集と ActorUpdateGuard の検証用。
        // 王国ウィンドウ→鉛筆タブ→基本ページを開き、国庫行の
        // +/- ボタンと直接入力、王不在時の表示を一括で確認する。
        // 確認後は元の値と王を戻す。
        private static string AllEditorTreasury()
        {
            var sb = new StringBuilder();
            // ActorUpdateGuard: asset / current_tile が null の Actor で
            // 対象メソッドを呼んでも例外にならないこと
            string guard;
            try
            {
                var disposed = new Actor();
                disposed.u5_curTileAction();
                disposed.precalcMovementSpeed();
                guard = "ok";
            }
            catch (Exception e)
            {
                guard = e.GetType().Name;
            }
            sb.Append("\"guard\":").Append(Json.Str(guard));

            Kingdom kingdom = FirstCivKingdom();
            Actor king = kingdom != null ? kingdom.king : null;
            if (kingdom == null || king == null || !king.isAlive())
            {
                sb.Append(",\"found\":false");
                return sb.ToString();
            }
            int money0 = king.data.money;
            int loot0 = king.data.loot;
            sb.Append(",\"found\":true");
            sb.Append(",\"kingdom\":").Append(Json.Str(kingdom.name));
            sb.Append(",\"money_before\":").Append(money0);
            sb.Append(",\"loot_before\":").Append(loot0);
            try
            {
                OpenMeta("kingdom");
                ClickButtonByName("tab_alleditor");
                ClickButtonByText("基本・旗・保護");
                Transform moneyRow = FindRowByLabel("国庫（王の所持金）");
                Transform lootRow = FindRowByLabel("loot");
                sb.Append(",\"money_row\":").Append(moneyRow != null ? "true" : "false");
                sb.Append(",\"loot_row\":").Append(lootRow != null ? "true" : "false");
                if (moneyRow != null)
                {
                    ClickRowButton(moneyRow, "+");
                    sb.Append(",\"money_after_plus\":").Append(king.data.money);
                    ClickRowButton(moneyRow, "-");
                    sb.Append(",\"money_after_minus\":").Append(king.data.money);
                    SetRowInput(moneyRow, "12345");
                    sb.Append(",\"money_after_input\":").Append(king.data.money);
                }
                if (lootRow != null)
                {
                    ClickRowButton(lootRow, "+");
                    sb.Append(",\"loot_after_plus\":").Append(king.data.loot);
                    SetRowInput(lootRow, "777");
                    sb.Append(",\"loot_after_input\":").Append(king.data.loot);
                }
                // 王不在時の表示
                kingdom.king = null;
                try
                {
                    ClickButtonByText("戻る");
                    ClickButtonByText("基本・旗・保護");
                    sb.Append(",\"no_king_label\":")
                      .Append(HasWindowText("王がいない") ? "true" : "false");
                    sb.Append(",\"no_king_money_row\":")
                      .Append(FindRowByLabel("国庫（王の所持金）") != null ? "true" : "false");
                }
                finally
                {
                    kingdom.king = king;
                }
                ClickButtonByText("戻る");
                ClickButtonByText("基本・旗・保護");
                sb.Append(",\"king_restored_row\":")
                  .Append(FindRowByLabel("国庫（王の所持金）") != null ? "true" : "false");
            }
            finally
            {
                king.data.money = money0;
                king.data.loot = loot0;
                kingdom.king = king;
            }
            sb.Append(",\"money_restored\":").Append(king.data.money);
            sb.Append(",\"loot_restored\":").Append(king.data.loot);
            sb.Append(",\"current_window\":").Append(Json.Str(CurrentWindowId()));
            return sb.ToString();
        }

        private static Transform FindRowByLabel(string labelPart)
        {
            ScrollWindow current = ScrollWindow.getCurrentWindow();
            if (current == null)
            {
                return null;
            }
            foreach (UnityEngine.UI.Text label in
                current.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            {
                if (label.text == null || !label.text.Contains(labelPart))
                {
                    continue;
                }
                // 公式画面側の同名表示を拾わないよう AllEditor 本文内に限る
                bool inEditorBody = false;
                for (Transform p = label.transform; p != null; p = p.parent)
                {
                    if (p.gameObject.name == "AllEditorNativeBody")
                    {
                        inEditorBody = true;
                        break;
                    }
                }
                if (!inEditorBody)
                {
                    continue;
                }
                Transform node = label.transform;
                for (int depth = 0; depth < 6 && node != null; depth++)
                {
                    if (node.GetComponentInChildren<InputField>(true) != null)
                    {
                        return node;
                    }
                    node = node.parent;
                }
            }
            return null;
        }

        private static bool HasWindowText(string part)
        {
            ScrollWindow current = ScrollWindow.getCurrentWindow();
            if (current == null)
            {
                return false;
            }
            foreach (UnityEngine.UI.Text label in
                current.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            {
                if (label.text != null && label.text.Contains(part))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool ClickRowButton(Transform row, string text)
        {
            foreach (Button button in row.GetComponentsInChildren<Button>(true))
            {
                foreach (UnityEngine.UI.Text label in
                    button.GetComponentsInChildren<UnityEngine.UI.Text>(true))
                {
                    if (label.text == text)
                    {
                        button.onClick.Invoke();
                        return true;
                    }
                }
            }
            return false;
        }

        private static bool SetRowInput(Transform row, string value)
        {
            InputField input = row.GetComponentInChildren<InputField>(true);
            if (input == null)
            {
                return false;
            }
            input.text = value;
            input.onEndEdit.Invoke(value);
            return true;
        }

        // 神の力を指定タイルへ直接適用する（配置系MODの実動作確認用）
        private static string UsePower(string text)
        {
            string powerId = Json.GetString(text, "power");
            int x = (int)(Json.GetNumber(text, "x") ?? -1);
            int y = (int)(Json.GetNumber(text, "y") ?? -1);
            GodPower power = AssetManager.powers.getSimple(powerId);
            WorldTile tile = World.world.GetTile(x, y);
            if (power == null || tile == null)
            {
                return "\"used\":false,\"error\":" +
                       Json.Str(power == null ? "power not found" : "tile not found");
            }
            bool result = false;
            if (power.click_power_brush_action != null)
            {
                // 本体の PlayerControl と同じ優先順位
                result = power.click_power_brush_action(tile, power);
            }
            else if (power.click_power_action != null)
            {
                result = power.click_power_action(tile, power);
            }
            else if (power.click_action != null)
            {
                result = power.click_action(tile, power.id);
            }
            else if (power.click_brush_action != null)
            {
                result = power.click_brush_action(tile, power.id);
            }
            return "\"used\":true,\"result\":" + (result ? "true" : "false") +
                   ",\"tile\":" + TileInfoJson(tile);
        }

        private static string SetCamera(string text)
        {
            float x = (float)(Json.GetNumber(text, "x") ?? 0);
            float y = (float)(Json.GetNumber(text, "y") ?? 0);
            double? zoom = Json.GetNumber(text, "zoom");
            Camera camera = World.world.camera;
            Vector3 pos = camera.transform.position;
            camera.transform.position = new Vector3(x, y, pos.z);
            if (zoom.HasValue)
            {
                World.world.move_camera.forceZoom((float)zoom.Value);
                camera.orthographicSize = (float)zoom.Value;
                World.world.setZoomOrthographic(camera.orthographicSize);
                camera.transform.position = new Vector3(x, y, pos.z);
            }
            return "\"x\":" + camera.transform.position.x.ToString(CultureInfo.InvariantCulture) +
                   ",\"y\":" + camera.transform.position.y.ToString(CultureInfo.InvariantCulture) +
                   ",\"zoom\":" + camera.orthographicSize.ToString(CultureInfo.InvariantCulture);
        }

        private static string SelectPower(string text)
        {
            string powerId = Json.GetString(text, "power");
            PowerButton[] buttons =
                Resources.FindObjectsOfTypeAll<PowerButton>();
            foreach (PowerButton button in buttons)
            {
                if (button.godPower != null && button.godPower.id == powerId)
                {
                    button.clickButton();
                    return "\"selected\":" +
                           Json.Str(World.world.getSelectedPowerID());
                }
            }
            return "\"selected\":null,\"error\":\"power button not found\"";
        }

        private static string TileInfo(string text)
        {
            int x = (int)(Json.GetNumber(text, "x") ?? -1);
            int y = (int)(Json.GetNumber(text, "y") ?? -1);
            WorldTile tile = World.world.GetTile(x, y);
            if (tile == null)
            {
                return "\"found\":false";
            }
            return "\"found\":true,\"tile\":" + TileInfoJson(tile);
        }

        private static string TileInfoJson(WorldTile tile)
        {
            string building = tile.building != null && tile.building.asset != null
                ? tile.building.asset.id : null;
            return "{\"x\":" + tile.x + ",\"y\":" + tile.y +
                   ",\"type\":" + Json.Str(tile.Type != null ? tile.Type.id : null) +
                   ",\"top_type\":" + Json.Str(tile.top_type != null ? tile.top_type.id : null) +
                   ",\"building\":" + Json.Str(building) + "}";
        }

        // ---- 検証用コマンド（デバッグワールド構築・対象指定ウィンドウ） ----

        private static string NewWorld(string text)
        {
            SaveManager.clearCurrentSelectedWorld();
            Config.autosaves = false;
            Config.current_map_template = Json.GetString(text, "template") ?? "continent";
            string size = Json.GetString(text, "size") ?? "standard";
            Config.customMapSize = size;
            Config.customMapSizeDefault = size;
            World.world.generateNewMap();
            return "\"generating\":true,\"template\":" + Json.Str(Config.current_map_template) +
                   ",\"size\":" + Json.Str(size);
        }

        private string MakeCiv(string species)
        {
            // 適地タイルを探して建国する。失敗したら別タイルで再試行
            for (int attempt = 0; attempt < 200; attempt++)
            {
                WorldTile tile = FindCityTile(attempt);
                if (tile == null)
                {
                    break;
                }
                Actor founder = World.world.units.spawnNewUnitByPlayer(
                    species, tile, pSpawnSound: false, pMiracleSpawn: true, pSpawnHeight: 3f);
                if (founder == null)
                {
                    continue;
                }
                // AutoCivilizationは死亡したユニットを保持したまま
                // コルーチンで参照し続けNREを繰り返すため使わない。
                // 建国＋市民配置＋資源注入を同期的に行う。
                if (founder.buildCityAndStartCivilization())
                {
                    Religion religion = World.world.religions.newReligion(founder, pAddDefaultTraits: true);
                    founder.setReligion(religion);
                    City city = founder.city;
                    founder.kingdom.setCapital(city);
                    for (int i = 0; i < 99; i++)
                    {
                        Actor citizen = World.world.units.spawnNewUnit(
                            species, city.zones.GetRandom().centerTile,
                            pSpawnSound: false, pMiracleSpawn: true, pSpawnHeight: 3f);
                        if (citizen != null)
                        {
                            citizen.joinCity(city);
                            citizen.setReligion(religion);
                        }
                    }
                    city.addResourcesToRandomStockpile("wood", 500);
                    city.addResourcesToRandomStockpile("stone", 500);
                    city.addResourcesToRandomStockpile("common_metals", 200);
                    city.addResourcesToRandomStockpile("gold", 100);
                    city.addResourcesToRandomStockpile("wheat", 500);
                }
                if (founder.kingdom != null && founder.city != null)
                {
                    return "\"species\":" + Json.Str(species) +
                           ",\"kingdom\":" + Json.Str(founder.kingdom.data.name) +
                           ",\"city\":" + Json.Str(founder.city.data.name) +
                           ",\"tile\":[" + tile.x + "," + tile.y + "]";
                }
                // 建国できなかった創設者は残さない
                founder.dieAndDestroy(AttackType.Divine);
            }
            return "\"species\":" + Json.Str(species) + ",\"kingdom\":null,\"error\":\"no suitable tile\"";
        }

        private static WorldTile FindCityTile(int seedOffset)
        {
            int w = MapBox.width;
            int h = MapBox.height;
            // 走査開始位置をずらして、複数文明が別々の場所に建つようにする
            int startX = (seedOffset * 37) % Math.Max(1, w);
            int startY = (seedOffset * 53) % Math.Max(1, h);
            for (int i = 0; i < w; i += 4)
            {
                for (int j = 0; j < h; j += 4)
                {
                    int x = (startX + i) % w;
                    int y = (startY + j) % h;
                    WorldTile t = World.world.GetTile(x, y);
                    if (t != null && t.Type.ground && t.zone != null && t.zone.isGoodForNewCity() &&
                        t.zone.city == null)
                    {
                        return t;
                    }
                }
            }
            return null;
        }

        private static string EnsureMeta()
        {
            var notes = new List<string>();
            MapBox world = World.world;
            var kingdoms = new List<Kingdom>();
            foreach (Kingdom k in world.kingdoms)
            {
                if (k.isCiv())
                {
                    kingdoms.Add(k);
                }
            }
            if (kingdoms.Count >= 2)
            {
                if (world.alliances.Count == 0)
                {
                    world.alliances.forceAlliance(kingdoms[0], kingdoms[1]);
                    notes.Add("alliance");
                }
                if (world.wars.Count == 0 && kingdoms.Count >= 3)
                {
                    world.diplomacy.startWar(kingdoms[0], kingdoms[2], WarTypeLibrary.normal);
                    notes.Add("war");
                }
                else if (world.wars.Count == 0)
                {
                    // 同盟相手とは戦争できない場合があるため直接生成する
                    world.wars.newWar(kingdoms[0], kingdoms[1], WarTypeLibrary.normal);
                    notes.Add("war_direct");
                }
            }
            Actor king = kingdoms.Count > 0 ? kingdoms[0].king : null;
            if (world.plots.Count == 0 && king != null)
            {
                foreach (PlotAsset asset in AssetManager.plots_library.list)
                {
                    try
                    {
                        if (asset.id == "rebellion")
                        {
                            continue; // 即座に戦争化して陰謀が残らない
                        }
                        if (world.plots.tryStartPlot(king, asset, pForced: true) &&
                            world.plots.Count > 0)
                        {
                            notes.Add("plot:" + asset.id);
                            break;
                        }
                    }
                    catch (Exception)
                    {
                        // 次の陰謀種別を試す
                    }
                }
            }
            if (world.armies.Count == 0 && king != null && king.city != null)
            {
                world.armies.newArmy(king, king.city);
                notes.Add("army");
            }
            if (world.families.Count == 0 && king != null)
            {
                world.families.newFamily(king, king.current_tile, null);
                notes.Add("family");
            }
            if (CountItems() == 0)
            {
                foreach (EquipmentAsset asset in AssetManager.items.list)
                {
                    Item item = world.items.generateItem(asset, kingdoms.Count > 0 ? kingdoms[0] : null);
                    if (item != null)
                    {
                        notes.Add("item:" + asset.id);
                        break;
                    }
                }
            }
            var sb = new StringBuilder();
            sb.Append("\"created\":[");
            for (int i = 0; i < notes.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(Json.Str(notes[i]));
            }
            sb.Append(']');
            return sb.ToString();
        }

        private static int CountItems()
        {
            int count = 0;
            foreach (Item item in World.world.items)
            {
                count++;
            }
            return count;
        }

        private static string OpenMeta(string type)
        {
            MapBox world = World.world;
            string window = type;
            bool found = true;
            switch (type)
            {
                case "unit":
                    Actor actor = FirstUnit();
                    if (actor == null) { found = false; break; }
                    ActionLibrary.openUnitWindow(actor);
                    break;
                case "subspecies":
                    Subspecies subspecies = FirstOf(world.subspecies);
                    if (subspecies == null) { found = false; break; }
                    SelectedMetas.selected_subspecies = subspecies;
                    ScrollWindow.showWindow("subspecies");
                    break;
                case "kingdom":
                    Kingdom kingdom = FirstCivKingdom();
                    if (kingdom == null) { found = false; break; }
                    SelectedMetas.selected_kingdom = kingdom;
                    ScrollWindow.showWindow("kingdom");
                    break;
                case "city":
                    City city = FirstOf(world.cities);
                    if (city == null) { found = false; break; }
                    SelectedMetas.selected_city = city;
                    ScrollWindow.showWindow("city");
                    break;
                case "culture":
                    Culture culture = FirstOf(world.cultures);
                    if (culture == null) { found = false; break; }
                    SelectedMetas.selected_culture = culture;
                    ScrollWindow.showWindow("culture");
                    break;
                case "religion":
                    Religion religion = FirstOf(world.religions);
                    if (religion == null) { found = false; break; }
                    SelectedMetas.selected_religion = religion;
                    ScrollWindow.showWindow("religion");
                    break;
                case "clan":
                    Clan clan = FirstOf(world.clans);
                    if (clan == null) { found = false; break; }
                    SelectedMetas.selected_clan = clan;
                    ScrollWindow.showWindow("clan");
                    break;
                case "language":
                    Language language = FirstOf(world.languages);
                    if (language == null) { found = false; break; }
                    SelectedMetas.selected_language = language;
                    ScrollWindow.showWindow("language");
                    break;
                case "alliance":
                    Alliance alliance = FirstOf(world.alliances);
                    if (alliance == null) { found = false; break; }
                    SelectedMetas.selected_alliance = alliance;
                    ScrollWindow.showWindow("alliance");
                    break;
                case "army":
                    Army army = FirstOf(world.armies);
                    if (army == null) { found = false; break; }
                    SelectedMetas.selected_army = army;
                    ScrollWindow.showWindow("army");
                    break;
                case "family":
                    Family family = FirstOf(world.families);
                    if (family == null) { found = false; break; }
                    SelectedMetas.selected_family = family;
                    ScrollWindow.showWindow("family");
                    break;
                case "war":
                    War war = FirstOf(world.wars);
                    if (war == null) { found = false; break; }
                    SelectedMetas.selected_war = war;
                    ScrollWindow.showWindow("war");
                    break;
                case "plot":
                    if (world.plots.Count == 0)
                    {
                        EnsureMeta(); // 陰謀はすぐ終わるため生成と同時に開く
                    }
                    Plot plot = FirstOf(world.plots);
                    if (plot == null) { found = false; break; }
                    SelectedMetas.selected_plot = plot;
                    ScrollWindow.showWindow("plot");
                    break;
                case "item":
                    Item item = FirstOf(world.items);
                    if (item == null) { found = false; break; }
                    SelectedMetas.selected_item = item;
                    ScrollWindow.showWindow("item");
                    break;
                default:
                    throw new ArgumentException("unknown meta type: " + type);
            }
            return "\"type\":" + Json.Str(type) +
                   ",\"found\":" + (found ? "true" : "false") +
                   ",\"current_window\":" + Json.Str(CurrentWindowId());
        }

        private static T FirstOf<T>(IEnumerable<T> source) where T : class
        {
            foreach (T item in source)
            {
                return item;
            }
            return null;
        }

        private static Actor FirstUnit()
        {
            foreach (Actor actor in World.world.units)
            {
                if (actor.isSapient() && actor.city != null)
                {
                    return actor;
                }
            }
            return FirstOf(World.world.units);
        }

        private static Kingdom FirstCivKingdom()
        {
            foreach (Kingdom kingdom in World.world.kingdoms)
            {
                if (kingdom.isCiv())
                {
                    return kingdom;
                }
            }
            return FirstOf(World.world.kingdoms);
        }

        private static bool ClickCityPlus(string kind)
        {
            string parentName = kind == "food" ? "content_food" : "content_resources";
            ScrollWindow current = ScrollWindow.getCurrentWindow();
            if (current == null)
            {
                return false;
            }
            foreach (Button button in current.GetComponentsInChildren<Button>(true))
            {
                if (button.gameObject.name == "AllEditorPlusButton" &&
                    button.transform.parent != null &&
                    button.transform.parent.name == parentName &&
                    button.gameObject.activeInHierarchy)
                {
                    button.onClick.Invoke();
                    return true;
                }
            }
            return false;
        }

        private static string ListButtons()
        {
            ScrollWindow current = ScrollWindow.getCurrentWindow();
            var sb = new StringBuilder();
            sb.Append("\"current_window\":").Append(Json.Str(CurrentWindowId()));
            sb.Append(",\"buttons\":[");
            bool first = true;
            if (current != null)
            {
                foreach (Button button in current.GetComponentsInChildren<Button>(true))
                {
                    if (!button.gameObject.activeInHierarchy)
                    {
                        continue;
                    }
                    if (!first) sb.Append(',');
                    first = false;
                    Text label = button.GetComponentInChildren<Text>(true);
                    sb.Append("{\"name\":").Append(Json.Str(button.gameObject.name));
                    sb.Append(",\"text\":").Append(Json.Str(label != null ? label.text : null));
                    sb.Append(",\"parent\":").Append(Json.Str(
                        button.transform.parent != null ? button.transform.parent.name : null));
                    sb.Append('}');
                }
            }
            sb.Append(']');
            return sb.ToString();
        }

        private static string ScrollCurrentWindow(double amount)
        {
            ScrollWindow current = ScrollWindow.getCurrentWindow();
            if (current == null)
            {
                return "\"scrolled\":false";
            }
            ScrollRect scroll = current.GetComponentInChildren<ScrollRect>(true);
            if (scroll == null || scroll.content == null)
            {
                return "\"scrolled\":false";
            }
            Vector2 pos = scroll.content.anchoredPosition;
            pos.y += (float)amount;
            scroll.content.anchoredPosition = pos;
            return "\"scrolled\":true,\"y\":" + Num(pos.y);
        }

        private static string OpenModConfig(string modName)
        {
            // NML内部APIのためリフレクションで呼ぶ
            Assembly nml = typeof(BasicMod<Main>).Assembly;
            Type worldBoxMod = nml.GetType("NeoModLoader.WorldBoxMod");
            FieldInfo recognized = worldBoxMod.GetField("AllRecognizedMods",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            var mods = recognized.GetValue(null) as System.Collections.IDictionary;
            object declaration = null;
            foreach (System.Collections.DictionaryEntry entry in mods)
            {
                PropertyInfo nameProp = entry.Key.GetType().GetProperty("Name");
                string name = nameProp != null ? nameProp.GetValue(entry.Key) as string : null;
                if (name == modName)
                {
                    declaration = entry.Key;
                    break;
                }
            }
            if (declaration == null)
            {
                return "\"found\":false";
            }
            Type service = nml.GetType("NeoModLoader.services.ModManagerService");
            MethodInfo getConfig = service.GetMethod("GetConfig",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            object config = getConfig.Invoke(null, new[] { declaration });
            if (config == null)
            {
                return "\"found\":true,\"config\":false";
            }
            Type configureWindow = nml.GetType("NeoModLoader.ui.ModConfigureWindow");
            MethodInfo show = configureWindow.GetMethod("ShowWindow",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            show.Invoke(null, new[] { config });
            return "\"found\":true,\"config\":true,\"current_window\":" + Json.Str(CurrentWindowId());
        }

        private static string CurrentWindowId()
        {
            ScrollWindow current = ScrollWindow.getCurrentWindow();
            return current != null ? current.screen_id : null;
        }

        private static void OpenWindow(string windowId)
        {
            if (string.IsNullOrEmpty(windowId))
            {
                throw new ArgumentException("window is required");
            }
            ScrollWindow.showWindow(windowId);
        }

        private static bool ClickButtonByName(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return false;
            }
            ScrollWindow current = ScrollWindow.getCurrentWindow();
            Button button = null;
            if (current != null)
            {
                button = FindButton(current.transform, name);
            }
            if (button == null)
            {
                foreach (Button candidate in UnityEngine.Object.FindObjectsOfType<Button>())
                {
                    if (candidate.gameObject.name == name && candidate.gameObject.activeInHierarchy)
                    {
                        button = candidate;
                        break;
                    }
                }
            }
            if (button == null)
            {
                return false;
            }
            button.onClick.Invoke();
            return true;
        }

        // 同名ボタンが並ぶカテゴリ行などを、表示テキストで押す
        private static bool ClickButtonByText(string text)
        {
            ScrollWindow current = ScrollWindow.getCurrentWindow();
            Transform root = current != null ? current.transform : null;
            if (root == null)
            {
                return false;
            }
            foreach (Button candidate in
                root.GetComponentsInChildren<Button>(true))
            {
                if (!candidate.gameObject.activeInHierarchy)
                {
                    continue;
                }
                foreach (UnityEngine.UI.Text label in
                    candidate.GetComponentsInChildren<
                        UnityEngine.UI.Text>(true))
                {
                    if (label.text == text)
                    {
                        candidate.onClick.Invoke();
                        return true;
                    }
                }
            }
            return false;
        }

        private static Button FindButton(Transform root, string name)
        {
            if (root.gameObject.name == name)
            {
                Button self = root.GetComponent<Button>();
                if (self != null)
                {
                    return self;
                }
            }
            for (int i = 0; i < root.childCount; i++)
            {
                Button found = FindButton(root.GetChild(i), name);
                if (found != null)
                {
                    return found;
                }
            }
            return null;
        }

        private void StartScreenshot(string id, string resultPath, string name)
        {
            string fileName = string.IsNullOrEmpty(name)
                ? "shot-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".png"
                : Path.GetFileName(name);
            if (!fileName.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
            {
                fileName += ".png";
            }
            string shotPath = Path.Combine(_shotsDir, fileName);
            if (File.Exists(shotPath))
            {
                File.Delete(shotPath);
            }
            ScreenCapture.CaptureScreenshot(shotPath);
            _pendingShots.Add(new PendingShot
            {
                ResultPath = resultPath,
                Id = id,
                ShotPath = shotPath,
                Deadline = Time.unscaledTime + 10f
            });
        }

        private static string SetSpeed(string text)
        {
            string speedId = Json.GetString(text, "speed");
            if (string.IsNullOrEmpty(speedId))
            {
                double? multiplier = Json.GetNumber(text, "multiplier");
                if (multiplier == null)
                {
                    throw new ArgumentException("speed or multiplier is required");
                }
                WorldTimeScaleAsset best = null;
                double bestDiff = double.MaxValue;
                foreach (WorldTimeScaleAsset asset in AssetManager.time_scales.list)
                {
                    double diff = Math.Abs(asset.multiplier - multiplier.Value);
                    if (diff < bestDiff)
                    {
                        bestDiff = diff;
                        best = asset;
                    }
                }
                speedId = best.id;
            }
            Config.setWorldSpeed(speedId);
            return "\"speed\":" + Json.Str(Config.time_scale_asset.id) +
                   ",\"multiplier\":" + Num(Config.time_scale_asset.multiplier);
        }

        // SpeedControl の検証用。action: step_up / step_down / bar /
        // state。SpeedControl 側の型をリフレクションで呼ぶため、
        // SpeedControl が無い環境ではエラーになる。
        private static string SpeedControl(string text)
        {
            string action = Json.GetString(text, "action") ?? "state";
            Type fine = null;
                        foreach (System.Reflection.Assembly asm in
                     AppDomain.CurrentDomain.GetAssemblies())
            {
                fine = fine ?? asm.GetType("SpeedControl.FineSpeed");
            }
            if (fine == null)
            {
                throw new InvalidOperationException("SpeedControl not loaded");
            }
            if (action == "step_up" || action == "step_down")
            {
                fine.GetMethod("Step",
                    System.Reflection.BindingFlags.Public |
                    System.Reflection.BindingFlags.Static)
                    .Invoke(null, new object[] { action == "step_up" ? 1 : -1 });
            }
            else if (action == "bar")
            {
                PowerButtonSelector selector = PowerButtonSelector.instance;
                if (selector != null && selector.clockButton != null)
                {
                    selector.clockButton.clickButton();
                }
            }
            double effective = (double)fine.GetMethod("CurrentEffective",
                System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.Static).Invoke(null, null);
            PowerButtonSelector sel = PowerButtonSelector.instance;
            bool open = sel != null && sel.clockButton != null &&
                        sel.clockButton.sizeButtons != null &&
                        sel.clockButton.sizeButtons.activeSelf;
            return "\"speed\":" + Json.Str(Config.time_scale_asset.id) +
                   ",\"effective\":" + Num((float)effective) +
                   ",\"paused\":" + (Config.paused ? "true" : "false") +
                   ",\"bar_open\":" + (open ? "true" : "false");
        }


        // 公式時計UI（clockButton / sizeButtons）の階層と寸法を返す。
        // action: dump（既定）/ open / close / click_preset（name指定）
        private static string ClockUi(string text)
        {
            string action = Json.GetString(text, "action") ?? "dump";
            PowerButtonSelector selector = PowerButtonSelector.instance;
            if (selector == null || selector.clockButton == null)
            {
                return "\"found\":false";
            }
            PowerButton clock = selector.clockButton;
            GameObject panel = clock.sizeButtons;
            if (action == "open" && panel != null && !panel.activeSelf)
            {
                clock.clickButton();
            }
            else if (action == "close" && panel != null && panel.activeSelf)
            {
                clock.clickButton();
            }
            else if (action == "click_preset" && panel != null)
            {
                string name = Json.GetString(text, "name");
                foreach (PowerButton b in panel.GetComponentsInChildren<PowerButton>(true))
                {
                    if (b.gameObject.name == name)
                    {
                        b.clickButton();
                        break;
                    }
                }
            }
            var sb = new StringBuilder();
            sb.Append("\"found\":true");
            sb.Append(",\"speed\":").Append(Json.Str(Config.time_scale_asset.id));
            sb.Append(",\"paused\":").Append(Config.paused ? "true" : "false");
            sb.Append(",\"clock\":").Append(NodeJson(clock.transform, 0));
            sb.Append(",\"panel_active\":").Append(panel != null && panel.activeSelf ? "true" : "false");
            if (panel != null)
            {
                sb.Append(",\"panel\":").Append(NodeJson(panel.transform, 3));
            }
            return sb.ToString();
        }

        private static string NodeJson(Transform t, int depth)
        {
            var sb = new StringBuilder();
            RectTransform r = t as RectTransform;
            sb.Append("{\"name\":").Append(Json.Str(t.name));
            sb.Append(",\"active\":").Append(t.gameObject.activeSelf ? "true" : "false");
            if (r != null)
            {
                sb.Append(",\"anchor_min\":[").Append(Num(r.anchorMin.x)).Append(',').Append(Num(r.anchorMin.y)).Append(']');
                sb.Append(",\"anchor_max\":[").Append(Num(r.anchorMax.x)).Append(',').Append(Num(r.anchorMax.y)).Append(']');
                sb.Append(",\"pivot\":[").Append(Num(r.pivot.x)).Append(',').Append(Num(r.pivot.y)).Append(']');
                sb.Append(",\"anchored\":[").Append(Num(r.anchoredPosition.x)).Append(',').Append(Num(r.anchoredPosition.y)).Append(']');
                sb.Append(",\"size\":[").Append(Num(r.sizeDelta.x)).Append(',').Append(Num(r.sizeDelta.y)).Append(']');
                sb.Append(",\"rect\":[").Append(Num(r.rect.x)).Append(',').Append(Num(r.rect.y)).Append(',').Append(Num(r.rect.width)).Append(',').Append(Num(r.rect.height)).Append(']');
            }
            var comps = new List<string>();
            foreach (Component c in t.GetComponents<Component>())
            {
                if (c != null) comps.Add(c.GetType().Name);
            }
            sb.Append(",\"components\":").Append(Json.Str(string.Join(",", comps.ToArray())));
            Text txt = t.GetComponent<Text>();
            if (txt != null)
            {
                sb.Append(",\"text\":").Append(Json.Str(txt.text));
            }
            Image img = t.GetComponent<Image>();
            if (img != null)
            {
                sb.Append(",\"sprite\":").Append(Json.Str(img.sprite != null ? img.sprite.name : null));
            }
            if (depth > 0)
            {
                sb.Append(",\"children\":[");
                for (int i = 0; i < t.childCount; i++)
                {
                    if (i > 0) sb.Append(',');
                    sb.Append(NodeJson(t.GetChild(i), depth - 1));
                }
                sb.Append(']');
            }
            sb.Append('}');
            return sb.ToString();
        }

        // 指定した神の力ID（カンマ区切り）の表示名・説明文を現在の
        // 言語で返す（多言語表示の確認用）。ツールチップと同じ
        // getTranslatedName / getTranslatedDescription を使う。
        private static string PowerNames(string text)
        {
            string ids = Json.GetString(text, "ids") ?? "";
            var sb = new StringBuilder();
            sb.Append("\"language\":").Append(
                Json.Str(LocalizedTextManager.instance?.language));
            sb.Append(",\"names\":{");
            bool first = true;
            foreach (string powerId in ids.Split(','))
            {
                string trimmed = powerId.Trim();
                if (trimmed.Length == 0)
                {
                    continue;
                }
                if (!first)
                {
                    sb.Append(',');
                }
                first = false;
                GodPower power = AssetManager.powers.getSimple(trimmed);
                sb.Append(Json.Str(trimmed)).Append(':');
                if (power == null)
                {
                    sb.Append("null");
                }
                else
                {
                    sb.Append("{\"name\":")
                        .Append(Json.Str(power.getTranslatedName()))
                        .Append(",\"description\":")
                        .Append(Json.Str(power.getTranslatedDescription()))
                        .Append('}');
                }
            }
            sb.Append('}');
            return sb.ToString();
        }

        private static string ListWindows()
        {
            var sb = new StringBuilder();
            sb.Append("\"windows\":[");
            bool first = true;
            foreach (WindowAsset asset in AssetManager.window_library.list)
            {
                if (!first)
                {
                    sb.Append(',');
                }
                first = false;
                sb.Append(Json.Str(asset.id));
            }
            sb.Append(']');
            return sb.ToString();
        }

        private static string StateDump()
        {
            var sb = new StringBuilder();
            MapBox world = World.world;
            sb.Append("\"speed\":").Append(Json.Str(Config.time_scale_asset != null ? Config.time_scale_asset.id : null));
            sb.Append(",\"debug_enabled\":").Append(DebugConfig.instance != null && DebugConfig.debug_enabled ? "true" : "false");
            sb.Append(",\"current_window\":").Append(Json.Str(CurrentWindowId()));
            if (world == null)
            {
                sb.Append(",\"world_loaded\":false");
                return sb.ToString();
            }
            sb.Append(",\"world_loaded\":true");
            sb.Append(",\"world_time\":").Append(Num(world.getCurWorldTime()));
            sb.Append(",\"counts\":{");
            sb.Append("\"kingdoms\":").Append(world.kingdoms.Count);
            sb.Append(",\"cities\":").Append(world.cities.Count);
            sb.Append(",\"units\":").Append(world.units.Count);
            sb.Append(",\"cultures\":").Append(world.cultures.Count);
            sb.Append(",\"religions\":").Append(world.religions.Count);
            sb.Append(",\"clans\":").Append(world.clans.Count);
            sb.Append(",\"languages\":").Append(world.languages.Count);
            sb.Append(",\"alliances\":").Append(world.alliances.Count);
            sb.Append(",\"armies\":").Append(world.armies.Count);
            sb.Append(",\"families\":").Append(world.families.Count);
            sb.Append(",\"wars\":").Append(world.wars.Count);
            sb.Append('}');

            var kingdoms = new List<Kingdom>();
            foreach (Kingdom kingdom in world.kingdoms)
            {
                kingdoms.Add(kingdom);
            }
            kingdoms.Sort((a, b) => b.getPopulationPeople().CompareTo(a.getPopulationPeople()));
            sb.Append(",\"top_kingdoms\":[");
            for (int i = 0; i < kingdoms.Count && i < 10; i++)
            {
                if (i > 0)
                {
                    sb.Append(',');
                }
                Kingdom k = kingdoms[i];
                sb.Append("{\"id\":").Append(k.data.id);
                sb.Append(",\"name\":").Append(Json.Str(k.data.name));
                sb.Append(",\"cities\":").Append(k.countCities());
                sb.Append(",\"population\":").Append(k.getPopulationPeople());
                sb.Append('}');
            }
            sb.Append(']');
            return sb.ToString();
        }

        private static string Num(double value)
        {
            return value.ToString("R", CultureInfo.InvariantCulture);
        }

        // ---- 進行（実績・解放状態）の一時クローズ ----
        // 未解放表示の検証用。GameProgressData の HashSet をメモリ内
        // スナップショットへ退避してから空にする。saveData() は呼ばない
        // ため、進行ファイル（worldboxProgress）自体は書き換わらない。
        // ただし閉じている間に新規解放が起きると本体が saveData() で
        // 空に近い状態をファイルへ書く可能性があるため、使う側で
        // 事前にファイルのバックアップを取ること。復元は
        // progress_restore でスナップショットから戻す（こちらも保存しない）。

        private static Dictionary<string, HashSet<string>> _progressSnapshot;
        private static Dictionary<DebugOption, bool> _debugUnlockSnapshot;

        private static readonly DebugOption[] DebugUnlockOptions =
        {
            DebugOption.UnlockAllTraits,
            DebugOption.UnlockAllEquipment,
            DebugOption.UnlockAllGenes,
            DebugOption.UnlockAllActors,
            DebugOption.UnlockAllPlots
        };

        private static GameProgressData GetProgressData()
        {
            if (GameProgress.instance == null)
            {
                GameProgress.init();
            }
            if (GameProgress.instance == null)
            {
                return null;
            }
            // data は internal のためリフレクションで取得する
            FieldInfo field = typeof(GameProgress).GetField(
                "data", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            return field != null
                ? field.GetValue(GameProgress.instance) as GameProgressData
                : null;
        }

        private static Dictionary<string, HashSet<string>> ProgressSets(GameProgressData data)
        {
            return new Dictionary<string, HashSet<string>>
            {
                { "achievements", data.achievements },
                { "unlocked_traits_actor", data.unlocked_traits_actor },
                { "unlocked_traits_culture", data.unlocked_traits_culture },
                { "unlocked_traits_language", data.unlocked_traits_language },
                { "unlocked_traits_subspecies", data.unlocked_traits_subspecies },
                { "unlocked_traits_clan", data.unlocked_traits_clan },
                { "unlocked_traits_kingdom", data.unlocked_traits_kingdom },
                { "unlocked_traits_religion", data.unlocked_traits_religion },
                { "unlocked_equipment", data.unlocked_equipment },
                { "unlocked_genes", data.unlocked_genes },
                { "unlocked_actors", data.unlocked_actors },
                { "unlocked_plots", data.unlocked_plots }
            };
        }

        private static string ProgressCountsJson(GameProgressData data)
        {
            var sb = new StringBuilder();
            sb.Append("\"counts\":{");
            bool first = true;
            foreach (KeyValuePair<string, HashSet<string>> pair in ProgressSets(data))
            {
                if (!first)
                {
                    sb.Append(',');
                }
                first = false;
                sb.Append(Json.Str(pair.Key)).Append(':')
                    .Append(pair.Value != null ? pair.Value.Count : -1);
            }
            sb.Append('}');
            return sb.ToString();
        }

        private static string ProgressStatus()
        {
            GameProgressData data = GetProgressData();
            if (data == null)
            {
                throw new InvalidOperationException("GameProgressData is not available");
            }
            var sb = new StringBuilder();
            sb.Append("\"closed\":").Append(_progressSnapshot != null ? "true" : "false");
            sb.Append(',').Append(ProgressCountsJson(data));
            sb.Append(",\"debug_unlock_options\":{");
            for (int i = 0; i < DebugUnlockOptions.Length; i++)
            {
                if (i > 0)
                {
                    sb.Append(',');
                }
                sb.Append(Json.Str(DebugUnlockOptions[i].ToString())).Append(':')
                    .Append(DebugConfig.isOn(DebugUnlockOptions[i]) ? "true" : "false");
            }
            sb.Append('}');
            return sb.ToString();
        }

        private static string ProgressClose()
        {
            if (_progressSnapshot != null)
            {
                throw new InvalidOperationException(
                    "progress is already closed; call progress_restore first");
            }
            GameProgressData data = GetProgressData();
            if (data == null)
            {
                throw new InvalidOperationException("GameProgressData is not available");
            }
            data.setDefaultValues();
            _progressSnapshot = new Dictionary<string, HashSet<string>>();
            foreach (KeyValuePair<string, HashSet<string>> pair in ProgressSets(data))
            {
                _progressSnapshot[pair.Key] = pair.Value != null
                    ? new HashSet<string>(pair.Value)
                    : new HashSet<string>();
                if (pair.Value != null)
                {
                    pair.Value.Clear();
                }
            }
            _debugUnlockSnapshot = new Dictionary<DebugOption, bool>();
            foreach (DebugOption option in DebugUnlockOptions)
            {
                _debugUnlockSnapshot[option] = DebugConfig.isOn(option);
                if (_debugUnlockSnapshot[option])
                {
                    DebugConfig.setOption(option, false);
                }
            }
            return "\"closed\":true," + ProgressCountsJson(data);
        }

        private static string ProgressRestore()
        {
            if (_progressSnapshot == null)
            {
                throw new InvalidOperationException("progress is not closed");
            }
            GameProgressData data = GetProgressData();
            if (data == null)
            {
                throw new InvalidOperationException("GameProgressData is not available");
            }
            data.setDefaultValues();
            foreach (KeyValuePair<string, HashSet<string>> pair in ProgressSets(data))
            {
                if (pair.Value == null)
                {
                    continue;
                }
                pair.Value.Clear();
                HashSet<string> saved;
                if (_progressSnapshot.TryGetValue(pair.Key, out saved))
                {
                    pair.Value.UnionWith(saved);
                }
            }
            if (_debugUnlockSnapshot != null)
            {
                foreach (KeyValuePair<DebugOption, bool> pair in _debugUnlockSnapshot)
                {
                    DebugConfig.setOption(pair.Key, pair.Value);
                }
            }
            _progressSnapshot = null;
            _debugUnlockSnapshot = null;
            return "\"closed\":false," + ProgressCountsJson(data);
        }

        private void WriteResult(string resultPath, string id, bool ok, string body)
        {
            string json = "{\"id\":" + Json.Str(id) +
                          ",\"ok\":" + (ok ? "true" : "false") +
                          (string.IsNullOrEmpty(body) ? "" : "," + body) + "}";
            try
            {
                File.WriteAllText(resultPath, json, new UTF8Encoding(false));
            }
            catch (Exception e)
            {
                LogError("DevBridge result write failed: " + e.Message);
            }
        }
    }

    /// <summary>依存を増やさないための最小JSON読み書き（平坦なオブジェクト専用）。</summary>
    internal static class Json
    {
        public static string Str(string value)
        {
            if (value == null)
            {
                return "null";
            }
            var sb = new StringBuilder();
            sb.Append('"');
            foreach (char c in value)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20)
                        {
                            sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            sb.Append(c);
                        }
                        break;
                }
            }
            sb.Append('"');
            return sb.ToString();
        }

        private static int ValueStart(string text, string key)
        {
            string pattern = "\"" + key + "\"";
            int index = text.IndexOf(pattern, StringComparison.Ordinal);
            if (index < 0)
            {
                return -1;
            }
            int colon = text.IndexOf(':', index + pattern.Length);
            if (colon < 0)
            {
                return -1;
            }
            int i = colon + 1;
            while (i < text.Length && char.IsWhiteSpace(text[i]))
            {
                i++;
            }
            return i;
        }

        public static string GetString(string text, string key)
        {
            int i = ValueStart(text, key);
            if (i < 0 || i >= text.Length || text[i] != '"')
            {
                return null;
            }
            var sb = new StringBuilder();
            for (i++; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '\\' && i + 1 < text.Length)
                {
                    char next = text[++i];
                    switch (next)
                    {
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'u':
                            if (i + 4 < text.Length &&
                                int.TryParse(text.Substring(i + 1, 4), NumberStyles.HexNumber,
                                    CultureInfo.InvariantCulture, out int code))
                            {
                                sb.Append((char)code);
                                i += 4;
                            }
                            break;
                        default: sb.Append(next); break;
                    }
                }
                else if (c == '"')
                {
                    return sb.ToString();
                }
                else
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }

        public static bool? GetBool(string text, string key)
        {
            int i = ValueStart(text, key);
            if (i < 0)
            {
                return null;
            }
            if (string.Compare(text, i, "true", 0, 4, StringComparison.Ordinal) == 0)
            {
                return true;
            }
            if (string.Compare(text, i, "false", 0, 5, StringComparison.Ordinal) == 0)
            {
                return false;
            }
            return null;
        }

        public static double? GetNumber(string text, string key)
        {
            int i = ValueStart(text, key);
            if (i < 0)
            {
                return null;
            }
            int start = i;
            while (i < text.Length && "-+0123456789.eE".IndexOf(text[i]) >= 0)
            {
                i++;
            }
            if (i == start)
            {
                return null;
            }
            return double.TryParse(text.Substring(start, i - start),
                NumberStyles.Float, CultureInfo.InvariantCulture, out double value)
                ? value
                : (double?)null;
        }
    }
}
