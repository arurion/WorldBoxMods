using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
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
                            "\"clicked\":" + (ClickButtonByName("AllEditorEditButton") ? "true" : "false"));
                        break;
                    case "click_button":
                        string buttonName = Json.GetString(text, "name");
                        WriteResult(resultPath, id, true,
                            "\"clicked\":" + (ClickButtonByName(buttonName) ? "true" : "false"));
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
