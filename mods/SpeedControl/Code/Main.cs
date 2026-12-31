using System;
using System.Globalization;
using System.Reflection;
using HarmonyLib;
using NeoModLoader.api;
using NeoModLoader.General;

namespace SpeedControl
{
    /// <summary>
    /// 速度サイクルへ、倍率を自由に指定できるカスタム段を追加する。
    ///
    /// 本体の速度制御 (WorldTimeScaleLibrary / MapBox):
    /// - 速度段は WorldTimeScaleAsset のリストで、通常は
    ///   slow_mo(x0.5) / x1 / x2 / x3 / x4 / x5 / x10 / x15 / x20 /
    ///   x40(デバッグ専用) の順に並ぶ。
    /// - getNext はデバッグ無効時に末尾の x40 を除外する
    ///   (上限が list.Count - 2)。getPrevious には上限がない。
    /// - 実効倍率は multiplier × ticks。1フレームで
    ///   elapsed = Time.fixedDeltaTime × multiplier を作り、
    ///   updateSimulation(elapsed) を ticks 回回す。
    ///   x40 は multiplier 20 × ticks 2 で、1ステップの経過時間を
    ///   x20 相当に抑えたまま回数を増やす方式。
    /// - Unity の Time.timeScale は使われていない。
    ///
    /// この MOD は設定 (TEXT 3枠) の倍率を速度段としてリストへ
    /// 実効倍率順に差し込み、getNext の上限を外して全段を回せる
    /// ようにする。倍率の分解は本体方式に合わせる:
    /// - 0 以下: 停止。ticks 0 でシミュレーション更新自体を止め、
    ///   multiplier は 0 にしない (EffectFlyingY / EffectHearts が
    ///   multiplier で割るため、0 だと NaN になる)。微小値にして
    ///   経過時間だけをほぼ 0 にする。
    /// - 0 超〜20: multiplier = 倍率、ticks 1 (スローモーション含む)。
    /// - 20 超: multiplier を 20 以下に抑え、残りを ticks で稼ぐ
    ///   (x100 = 20 × 5回)。ticks は 1000 で頭打ちにし、それ以上は
    ///   multiplier 側が増える (1ステップの経過時間が大きくなり、
    ///   挙動の忠実さは落ちる)。
    /// 設定値そのものに上限は設けないが、float の溢れを避けるため
    /// 実効倍率は 1e12 で頭打ちにする。大きな倍率は1フレームの
    /// 計算量がそのまま増えるため、フレームレート低下や
    /// 「止まったように見える」状態になる (設定説明と README に明記)。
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
                    LogError("Failed to apply SpeedControl patch " + type.Name + ": " + e);
                }
            }
            CustomSpeeds.Refresh();
            try
            {
                var panel = new UnityEngine.GameObject("SpeedControlPanel");
                panel.AddComponent<SpeedPanelOverlay>();
                UnityEngine.Object.DontDestroyOnLoad(panel);
            }
            catch (Exception e)
            {
                LogError("Failed to create SpeedControl panel: " + e);
            }
        }

        public override void PostInit()
        {
            base.PostInit();
            CustomSpeeds.Refresh();
        }

        private float _nextRefresh;

        private void Update()
        {
            // 滑らかな速度遷移は毎フレーム進める
            SmoothSpeed.Update();
            // 設定画面での変更 (TEXT は入力確定時) を拾うための定期確認。
            // 変更がなければ Refresh 側で何もしない。
            if (UnityEngine.Time.unscaledTime < _nextRefresh)
            {
                return;
            }
            _nextRefresh = UnityEngine.Time.unscaledTime + 0.25f;
            CustomSpeeds.Refresh();
        }
    }

    internal static class SpeedControlConfig
    {
        private const string Group = "speed_control";

        public static bool Enabled => GetBool("speedcontrol_enabled", true);
        public static bool RenderSkip => GetBool("speedcontrol_render_skip", false);
        public static bool Smooth => GetBool("speedcontrol_smooth", true);
        public static bool UiPanel => GetBool("speedcontrol_ui_panel", true);

        public static string SlotText(int slot)
        {
            return GetText("speedcontrol_custom_" + (slot + 1), DefaultSlotText(slot));
        }

        private static string DefaultSlotText(int slot)
        {
            if (slot == 0) return "0.1";
            if (slot == 1) return "100";
            return "";
        }

        private static bool GetBool(string itemId, bool fallback)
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

        private static string GetText(string itemId, string fallback)
        {
            try
            {
                if (Main.Instance != null)
                {
                    return Main.Instance.GetConfig()[Group][itemId].TextVal ?? "";
                }
            }
            catch (Exception)
            {
                // 設定未ロード時は既定値として扱う
            }
            return fallback;
        }
    }

    internal static class CustomSpeeds
    {
        public const int SlotCount = 3;

        // 1ステップの multiplier 上限。本体の最大 (x20 / x40 の片側) に合わせる
        private const double MaxStepMultiplier = 20.0;
        // ticks の頭打ち。これを超える分は multiplier が増える
        private const int MaxTicks = 1000;
        // float 溢れ回避のための実効倍率の頭打ち
        private const double MaxEffectiveSpeed = 1e12;
        // 停止時の multiplier。0 だと本体エフェクトがゼロ除算する
        private const float FrozenMultiplier = 0.0001f;

        private static readonly WorldTimeScaleAsset[] _assets =
            new WorldTimeScaleAsset[SlotCount];
        private static string _appliedSignature;

        public static bool IsCustom(WorldTimeScaleAsset asset)
        {
            if (asset == null)
            {
                return false;
            }
            for (int i = 0; i < SlotCount; i++)
            {
                if (_assets[i] == asset)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// "0.1" / "7.5" / "100" / "x100" / "1e3" 等を読む。
        /// 空欄・読めない文字列は枠無効。0 以下は停止として有効。
        /// </summary>
        public static bool TryParseSpeed(string raw, out double value)
        {
            value = 0;
            if (string.IsNullOrWhiteSpace(raw))
            {
                return false;
            }
            string text = raw.Trim();
            if (text.StartsWith("x", StringComparison.OrdinalIgnoreCase) ||
                text.StartsWith("×", StringComparison.Ordinal))
            {
                text = text.Substring(1).Trim();
            }
            // 小数点にカンマを使う地域向け: ドットが無ければカンマを小数点とみなす
            if (text.Contains(",") && !text.Contains("."))
            {
                text = text.Replace(',', '.');
            }
            if (!double.TryParse(text, NumberStyles.Float,
                    CultureInfo.InvariantCulture, out value))
            {
                return false;
            }
            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                return false;
            }
            if (value < 0)
            {
                value = 0;
            }
            if (value > MaxEffectiveSpeed)
            {
                value = MaxEffectiveSpeed;
            }
            return true;
        }

        public static string FormatLabel(double value)
        {
            if (value <= 0)
            {
                return "x0";
            }
            if (value >= 0.001 && value < 1e15)
            {
                return "x" + value.ToString("0.####", CultureInfo.InvariantCulture);
            }
            return "x" + value.ToString("G4", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// 設定と現在の段リストを突き合わせ、差があれば組み直す。
        /// ライブラリ未初期化の間は何もせず、次回の定期確認で再試行する。
        /// </summary>
        /// <summary>署名を捨てて段リストを組み直す（遷移終了後の復元用）。</summary>
        public static void ForceRefresh()
        {
            _appliedSignature = null;
            Refresh();
        }

        public static void Refresh()
        {
            try
            {
                RefreshInternal();
            }
            catch (Exception e)
            {
                Main.LogError("SpeedControl refresh failed: " + e);
            }
        }

        private static void RefreshInternal()
        {
            WorldTimeScaleLibrary library = AssetManager.time_scales;
            if (library == null || library.list == null || library.list.Count == 0)
            {
                return;
            }

            bool enabled = SpeedControlConfig.Enabled;
            bool renderSkip = SpeedControlConfig.RenderSkip;
            var values = new double[SlotCount];
            var active = new bool[SlotCount];
            string signature = enabled + "|" + renderSkip;
            for (int i = 0; i < SlotCount; i++)
            {
                string raw = SpeedControlConfig.SlotText(i);
                active[i] = enabled && TryParseSpeed(raw, out values[i]);
                signature += "|" + raw;
            }

            bool present = true;
            for (int i = 0; i < SlotCount; i++)
            {
                if (active[i] &&
                    (_assets[i] == null || !library.list.Contains(_assets[i])))
                {
                    present = false;
                }
            }
            if (signature == _appliedSignature && present)
            {
                UpdateLabels(active, values);
                return;
            }

            // 既存のカスタム段を一旦外す (オブジェクトは再利用し、
            // 選択中の段が値変更後も選択されたままになるようにする)
            for (int i = 0; i < SlotCount; i++)
            {
                if (_assets[i] != null)
                {
                    library.list.Remove(_assets[i]);
                    library.dict.Remove(_assets[i].id);
                }
            }

            for (int i = 0; i < SlotCount; i++)
            {
                if (!active[i])
                {
                    continue;
                }
                WorldTimeScaleAsset asset = GetOrCreateAsset(i);
                ConfigureAsset(asset, values[i], renderSkip);
                library.dict[asset.id] = asset;
                InsertSorted(library, asset, values[i]);
            }

            // 選択中の段が消えた (無効化・空欄化) 場合は x1 へ戻す
            WorldTimeScaleAsset current = Config.time_scale_asset;
            if (current != null && IsCustom(current) &&
                !library.list.Contains(current))
            {
                WorldTimeScaleAsset fallback = library.get("x1");
                if (fallback != null)
                {
                    Config.setWorldSpeed(fallback);
                }
            }

            _appliedSignature = signature;
            UpdateLabels(active, values);
        }

        private static WorldTimeScaleAsset GetOrCreateAsset(int slot)
        {
            if (_assets[slot] == null)
            {
                _assets[slot] = new WorldTimeScaleAsset
                {
                    id = "speedcontrol_custom_" + (slot + 1),
                    locale_key = "speedcontrol_label_" + (slot + 1)
                };
            }
            return _assets[slot];
        }

        internal static void ConfigureAsset(WorldTimeScaleAsset asset, double value,
            bool renderSkip)
        {
            if (value <= 0)
            {
                // 停止: 更新回数 0 + 経過時間ほぼ 0。
                // ウィンドウ表示中は本体が ticks を 1 に強制するが、
                // 経過時間が微小なので実質止まったままになる。
                asset.multiplier = FrozenMultiplier;
                asset.ticks = 0;
                asset.conway_ticks = 0;
                asset.sonic = false;
            }
            else if (value <= MaxStepMultiplier)
            {
                asset.multiplier = (float)value;
                asset.ticks = 1;
                asset.conway_ticks = Math.Max(1, (int)Math.Round(value));
                asset.sonic = false;
            }
            else
            {
                double ticks = Math.Ceiling(value / MaxStepMultiplier);
                if (ticks > MaxTicks)
                {
                    ticks = MaxTicks;
                }
                asset.ticks = (int)ticks;
                asset.multiplier = (float)(value / ticks);
                // 本体の conway_ticks 最大は x40 の 40。それ以上は増やさない
                asset.conway_ticks = 40;
                // 本体 x40 と同じ高速域の扱い (移動の補正省略・雲のフェード)
                asset.sonic = value >= 40;
            }
            asset.render_skip = renderSkip;
            asset.path_icon = IconFor(value);
        }

        private static string IconFor(double value)
        {
            // 本体の時計アイコンを流用する (x10〜x20 も本体は X5 アイコン)
            if (value < 0.75) return "ui/Icons/iconClockX0.5";
            if (value < 1.5) return "ui/Icons/iconClockX1";
            if (value < 2.5) return "ui/Icons/iconClockX2";
            if (value < 3.5) return "ui/Icons/iconClockX3";
            if (value < 4.5) return "ui/Icons/iconClockX4";
            if (value <= 20) return "ui/Icons/iconClockX5";
            return "ui/Icons/iconClockXSonic";
        }

        private static void InsertSorted(WorldTimeScaleLibrary library,
            WorldTimeScaleAsset asset, double value)
        {
            int index = library.list.Count;
            for (int i = 0; i < library.list.Count; i++)
            {
                WorldTimeScaleAsset other = library.list[i];
                double otherSpeed = (double)other.multiplier * other.ticks;
                // 本体の停止段は無いが、他MODの段が ticks 0 の場合は
                // multiplier そのものを実効倍率とみなす
                if (other.ticks == 0)
                {
                    otherSpeed = other.multiplier;
                }
                if (otherSpeed > value)
                {
                    index = i;
                    break;
                }
            }
            library.list.Insert(index, asset);
        }

        /// <summary>
        /// 速度表示 (Ctrl+ホイールのツールチップ等) に "x100" のような
        /// 実際の倍率を出す。ロケールファイル側は "Custom speed" 相当の
        /// 固定文で、ここで現在言語のエントリを上書きする。
        /// 言語切替で固定文に戻るため、定期確認のたびに突き合わせる。
        /// </summary>
        private static void UpdateLabels(bool[] active, double[] values)
        {
            for (int i = 0; i < SlotCount; i++)
            {
                if (!active[i])
                {
                    continue;
                }
                string key = "speedcontrol_label_" + (i + 1);
                string label = FormatLabel(values[i]);
                try
                {
                    if (LM.Get(key) != label)
                    {
                        LM.AddToCurrentLocale(key, label);
                    }
                }
                catch (Exception)
                {
                    // ローカライズ未初期化時は次回に回す
                }
            }
        }
    }

    /// <summary>
    /// 速度切り替え時の滑らかな遷移。切り替え直後に倍率が跳ねる
    /// 代わりに、実効倍率を約2秒かけて対数スケールで目標へ寄せる。
    /// 遷移中は選択中の段アセットの multiplier / ticks を一時的に
    /// 書き換え、終了・中断時に元の値へ戻す（カスタム段は設定値で
    /// 組み直す）。途中で切り替え直した場合は、その時点の倍率から
    /// 新しい目標へ遷移し直す。
    /// </summary>
    internal static class SmoothSpeed
    {
        private const float Duration = 2f;
        private const double Floor = 0.01;

        private static WorldTimeScaleAsset _target;
        private static float _origMultiplier;
        private static int _origTicks;
        private static int _origConwayTicks;
        private static bool _origSonic;
        private static double _from;
        private static double _to;
        private static double _current;
        private static float _elapsed;
        private static bool _active;

        public static double Effective(WorldTimeScaleAsset asset)
        {
            if (asset == null)
            {
                return 1;
            }
            return asset.ticks == 0 ? 0 : (double)asset.multiplier * asset.ticks;
        }

        /// <summary>速度切り替え直前（setWorldSpeed の Prefix）で呼ぶ。</summary>
        public static void OnSwitch(WorldTimeScaleAsset next)
        {
            if (next == null || Config.time_scale_asset == null ||
                next == Config.time_scale_asset)
            {
                return;
            }
            double from = _active ? _current : Effective(Config.time_scale_asset);
            Cancel();
            if (!SpeedControlConfig.Smooth)
            {
                return;
            }
            _target = next;
            _origMultiplier = next.multiplier;
            _origTicks = next.ticks;
            _origConwayTicks = next.conway_ticks;
            _origSonic = next.sonic;
            _from = from;
            _to = Effective(next);
            _current = from;
            _elapsed = 0f;
            _active = true;
            Apply(_current);
        }

        public static void Update()
        {
            if (!_active)
            {
                return;
            }
            if (!SpeedControlConfig.Smooth ||
                Config.time_scale_asset != _target)
            {
                Cancel();
                return;
            }
            _elapsed += UnityEngine.Time.unscaledDeltaTime;
            float t = Math.Min(1f, _elapsed / Duration);
            // easeInOut
            double eased = t < 0.5f
                ? 2.0 * t * t
                : 1.0 - Math.Pow(-2.0 * t + 2.0, 2.0) / 2.0;
            double logFrom = Math.Log(_from + Floor);
            double logTo = Math.Log(_to + Floor);
            _current = Math.Max(0,
                Math.Exp(logFrom + (logTo - logFrom) * eased) - Floor);
            if (t >= 1f)
            {
                Cancel();
                return;
            }
            Apply(_current);
        }

        private static void Apply(double value)
        {
            if (_target == null)
            {
                return;
            }
            if (value <= 0.001)
            {
                _target.multiplier = 0.0001f;
                _target.ticks = 0;
                _target.conway_ticks = 0;
                _target.sonic = false;
            }
            else if (value <= 20)
            {
                _target.multiplier = (float)value;
                _target.ticks = 1;
                _target.conway_ticks = Math.Max(1, (int)Math.Round(value));
                _target.sonic = false;
            }
            else
            {
                double ticks = Math.Min(1000, Math.Ceiling(value / 20.0));
                _target.ticks = (int)ticks;
                _target.multiplier = (float)(value / ticks);
                _target.conway_ticks = 40;
                _target.sonic = value >= 40;
            }
        }

        /// <summary>UIパネルから倍率を直接変える前に遷移を止める。</summary>
        public static void CancelExternal()
        {
            Cancel();
        }

        private static void Cancel()
        {
            if (!_active || _target == null)
            {
                _active = false;
                _target = null;
                return;
            }
            WorldTimeScaleAsset target = _target;
            target.multiplier = _origMultiplier;
            target.ticks = _origTicks;
            target.conway_ticks = _origConwayTicks;
            target.sonic = _origSonic;
            _active = false;
            _target = null;
            // カスタム段は遷移中に設定変更されていた場合に備え、
            // 現在の設定値で組み直す
            if (CustomSpeeds.IsCustom(target))
            {
                CustomSpeeds.ForceRefresh();
            }
        }
    }

    [HarmonyPatch(typeof(Config), nameof(Config.setWorldSpeed),
        new[] { typeof(WorldTimeScaleAsset), typeof(bool) })]
    internal static class SetWorldSpeedPatch
    {
        private static void Prefix(WorldTimeScaleAsset pAsset)
        {
            try
            {
                SmoothSpeed.OnSwitch(pAsset);
            }
            catch (Exception)
            {
                // 遷移表示だけの処理なので切り替え自体は止めない
            }
        }
    }

    // 本体の getNext はデバッグ無効時に末尾段 (通常は x40) を除外する。
    // カスタム段が末尾に来ると到達できないため、有効時は全段を回す。
    // getPrevious には本体側に上限がないためパッチ不要。
    [HarmonyPatch(typeof(WorldTimeScaleAsset), nameof(WorldTimeScaleAsset.getNext))]
    internal static class GetNextPatch
    {
        private static bool Prefix(WorldTimeScaleAsset __instance, bool pCycle,
            ref WorldTimeScaleAsset __result)
        {
            if (!SpeedControlConfig.Enabled)
            {
                return true;
            }
            // UIパネルの速度段はサイクルのリストに入っていないため、
            // 現在値より大きい一番近い段へ進む
            if (__instance == UiSpeed.AssetOrNull)
            {
                __result = UiSpeed.NearestStep(1, pCycle);
                return false;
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

    // UIパネルの速度段から戻るときだけ、現在値より小さい
    // 一番近い段へ戻す。それ以外は本体どおり。
    [HarmonyPatch(typeof(WorldTimeScaleAsset),
        nameof(WorldTimeScaleAsset.getPrevious))]
    internal static class GetPreviousPatch
    {
        private static bool Prefix(WorldTimeScaleAsset __instance, bool pCycle,
            ref WorldTimeScaleAsset __result)
        {
            if (!SpeedControlConfig.Enabled ||
                __instance != UiSpeed.AssetOrNull)
            {
                return true;
            }
            __result = UiSpeed.NearestStep(-1, pCycle);
            return false;
        }
    }
}
