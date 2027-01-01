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
    ///   (x100 = 20 × 5回、x1000 = 20 × 50回)。
    /// 実効倍率は既定で x1000 で頭打ちにする。それ以上
    /// (例: 2000000) をそのまま通すと、ticks 1000回 ×
    /// multiplier 2000 のような分解になり、1フレームの計算が
    /// 終わらずゲームが固まったように見える (2027-01-01 実機で
    /// 確認)。設定文字列自体は書き換えず、読み取り時に頭打ちに
    /// するため、ボタン表示とツールチップには実効値 (x1000) が
    /// 出る。極小値 (0 超 0.0001 未満) も 0.0001 で頭打ちにする。
    /// float へ落とすと 0 になり、本体エフェクトが multiplier で
    /// 割って NaN になるため。
    /// 設定「制限を解除」を警告確認のうえでONにすると、頭打ちを
    /// 外して入力値どおりの倍率が効く (UnlockGuard)。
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
            ClockSpeedBar.EnsureInstalled();
        }

        public override void PostInit()
        {
            base.PostInit();
            UnlockGuard.Check();
            CustomSpeeds.Refresh();
        }

        private float _nextRefresh;

        private void Update()
        {
            // 設定画面での変更 (TEXT は入力確定時) を拾うための定期確認。
            // 変更がなければ Refresh 側で何もしない。
            if (UnityEngine.Time.unscaledTime < _nextRefresh)
            {
                return;
            }
            _nextRefresh = UnityEngine.Time.unscaledTime + 0.25f;
            UnlockGuard.Check();
            CustomSpeeds.Refresh();
            ClockSpeedBar.EnsureInstalled();
        }
    }

    internal static class SpeedControlConfig
    {
        private const string Group = "speed_control";

        public static bool Enabled => GetBool("speedcontrol_enabled", true);
        public static bool RenderSkip => GetBool("speedcontrol_render_skip", false);
        // Ctrl+ホイールを段送りではなく1刻み調整にする (既定ON)。
        // OFFのときは本体どおり段送り。Shift併用時はONでも段送り。
        public static bool WheelStep => GetBool("speedcontrol_wheel_step", true);
        // 実効倍率の頭打ち (x1000 / 0.0001) を外す。既定OFF。
        // ONにした直後は警告確認が済むまで効かない (UnlockGuard)
        public static bool UnlockLimits =>
            GetBool("speedcontrol_unlock_limits", false);

        public static void SetUnlockLimits(bool value)
        {
            try
            {
                if (Main.Instance != null)
                {
                    Main.Instance.GetConfig()[Group]
                        ["speedcontrol_unlock_limits"]
                        .SetValue(value, pSkipCallback: true);
                    Main.Instance.GetConfig().Save();
                }
            }
            catch (Exception)
            {
            }
        }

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
        // ticks の頭打ち (x1000 = 20 × 50回)
        private const int MaxTicks = 50;
        // 実効倍率の頭打ち。これを超える設定は読み取り時にここへ丸める
        private const double MaxEffectiveSpeed = 1000;
        // 実効倍率の下限 (0 は停止として別扱い)。float 化で 0 に
        // なって本体エフェクトがゼロ除算するのを避ける
        private const double MinEffectiveSpeed = 0.0001;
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
            if (!UnlockGuard.EffectiveUnlock)
            {
                if (value > 0 && value < MinEffectiveSpeed)
                {
                    value = MinEffectiveSpeed;
                }
                if (value > MaxEffectiveSpeed)
                {
                    value = MaxEffectiveSpeed;
                }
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
        /// 時計パネルのボタンと現在倍率表示用の短い表記。
        /// 公式プリセットの数字（高さ8）と同じ大きさで読めるよう、
        /// 桁数が多い倍率は有効数字を絞る。正確な倍率は
        /// ツールチップ側の FormatLabel で表示する。
        /// - x10000 以上: x12.3k / x1.23M / x1B / x1T の単位表記
        /// - x0.01 未満: x1e-3 の指数表記
        /// - それ以外: 大きさに応じて小数点以下を 0〜4 桁に丸める
        /// </summary>
        public static string FormatCompactLabel(double value)
        {
            if (value <= 0)
            {
                return "x0";
            }
            if (value >= 9999.5)
            {
                string[] suffixes = { "k", "M", "B", "T" };
                double scaled = value;
                int suffix = -1;
                while (scaled >= 999.5 && suffix < suffixes.Length - 1)
                {
                    scaled /= 1000;
                    suffix++;
                }
                int decimals = scaled < 10 ? 2 : scaled < 100 ? 1 : 0;
                string number = scaled.ToString(
                    "F" + decimals, CultureInfo.InvariantCulture);
                if (double.Parse(number, CultureInfo.InvariantCulture) >= 1000 &&
                    suffix < suffixes.Length - 1)
                {
                    suffix++;
                    number = "1";
                }
                return "x" + TrimZeros(number) + suffixes[suffix];
            }
            if (value < 0.01)
            {
                int exponent = (int)Math.Floor(Math.Log10(value));
                double mantissa = value / Math.Pow(10, exponent);
                string number = mantissa.ToString("F2",
                    CultureInfo.InvariantCulture);
                if (double.Parse(number, CultureInfo.InvariantCulture) >= 10)
                {
                    exponent++;
                    number = "1";
                }
                return "x" + TrimZeros(number) + "e" + exponent;
            }
            int places = value >= 1000 ? 0 :
                value >= 100 ? 1 :
                value >= 10 ? 2 :
                value >= 1 ? 3 : 4;
            return "x" + TrimZeros(value.ToString(
                "F" + places, CultureInfo.InvariantCulture));
        }

        private static string TrimZeros(string number)
        {
            if (number.Contains("."))
            {
                number = number.TrimEnd('0').TrimEnd('.');
            }
            return number;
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
            string signature = enabled + "|" + renderSkip + "|" +
                UnlockGuard.EffectiveUnlock;
            for (int i = 0; i < SlotCount; i++)
            {
                string raw = SpeedControlConfig.SlotText(i);
                active[i] = enabled && TryParseSpeed(raw, out values[i]);
                signature += "|" + raw;
            }

            // 制限解除ONで x1000 超の FineSpeed（カスタム枠から
            // 1刻みで下げた状態）を選んだまま制限解除をOFFへ戻すと、
            // FineSpeed は段リスト外のため組み直し対象にならず
            // x15000 等のまま残る。頭打ちの x1000 へ丸め直す
            if (!UnlockGuard.EffectiveUnlock &&
                FineSpeed.IsFine(Config.time_scale_asset) &&
                FineSpeed.CurrentEffective() > MaxEffectiveSpeed)
            {
                FineSpeed.SetValue(MaxEffectiveSpeed,
                    pAllowAboveMax: true);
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
                WheelSpeed.EnsureInstalled();
                FineSpeed.SyncRenderSkip();
                FineSpeed.UpdateLabel();
                ClockSpeedBar.EnsureInstalled();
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

            // 描画間引きは「カスタム枠かどうか」ではなく実効倍率で決める。
            // 本体段 (x40等) も x20 超なら対象にし、OFF時は本体どおり戻す。
            foreach (WorldTimeScaleAsset other in library.list)
            {
                if (IsCustom(other))
                {
                    continue;
                }
                double speed = other.ticks == 0
                    ? 0
                    : (double)other.multiplier * other.ticks;
                other.render_skip = enabled && renderSkip && speed > 20;
            }

            _appliedSignature = signature;
            UpdateLabels(active, values);
            WheelSpeed.EnsureInstalled();
            FineSpeed.SyncRenderSkip();
            FineSpeed.UpdateLabel();
            ClockSpeedBar.EnsureInstalled();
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
            // 呼び出し側でも丸めているが、極端な値が直接来ても
            // ticks × multiplier が暴れないようここでも頭打ちにする。
            // 「制限を解除」確認済みのときだけ頭打ちを外す
            bool unlocked = UnlockGuard.EffectiveUnlock;
            if (!unlocked && value > MaxEffectiveSpeed)
            {
                value = MaxEffectiveSpeed;
            }
            if (!unlocked && value > 0 && value < MinEffectiveSpeed)
            {
                value = MinEffectiveSpeed;
            }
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
                // 制限解除時は ticks の頭打ちも外す。int の範囲と
                // float 化で無限大にならないことだけは守る
                double maxTicks = unlocked ? int.MaxValue : MaxTicks;
                if (ticks > maxTicks)
                {
                    ticks = maxTicks;
                }
                asset.ticks = (int)ticks;
                double multiplier = value / ticks;
                if (multiplier > float.MaxValue)
                {
                    multiplier = float.MaxValue;
                }
                asset.multiplier = (float)multiplier;
                // 本体の conway_ticks 最大は x40 の 40。それ以上は増やさない
                asset.conway_ticks = 40;
                // 本体 x40 と同じ高速域の扱い (移動の補正省略・雲のフェード)
                asset.sonic = value >= 40;
            }
            // 描画間引きは実効倍率 x20 超 (更新回数2回以上) のときだけ。
            // x0.1 のようなスロー側でカクつかせない。
            asset.render_skip = renderSkip && value > 20;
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
            if (value < 40) return "ui/Icons/iconClockX5";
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
    /// Ctrl+マウスホイールの差し替え。本体は HotkeyAsset "world_speed"
    /// の holding_action で段送り (prev/nextWorldSpeed) をする。
    /// ここではその delegate を差し替え、既定では1刻み調整
    /// (FineSpeed.Step) にする。Shift併用時と設定OFF時は
    /// 本体の段送りをそのまま呼ぶ。時計ボタン左クリックの段送り
    /// (nextWorldSpeed(pCycle: true)) には触らない。
    /// </summary>
    internal static class WheelSpeed
    {
        private static HotkeyAction _original;
        private static HotkeyAction _ours;
        // ホイール量の端数持ち越し。1ノッチ未満の細かいスクロール
        // （トラックパッド等）を切り上げると暴走するため、溜めて
        // 1ノッチ分たまったときだけ刻む
        private static float _wheelAccum;
        private static float _wheelLastTime;

        public static void EnsureInstalled()
        {
            try
            {
                if (AssetManager.hotkey_library == null)
                {
                    return;
                }
                HotkeyAsset asset = AssetManager.hotkey_library.get("world_speed");
                if (asset == null)
                {
                    return;
                }
                if (_ours == null)
                {
                    _ours = OnWheel;
                }
                if (asset.holding_action != _ours)
                {
                    // 本体 (または他MOD) の処理を退避してから差し替える
                    _original = asset.holding_action;
                    asset.holding_action = _ours;
                }
            }
            catch (Exception e)
            {
                Main.LogError("SpeedControl wheel install failed: " + e);
            }
        }

        private static void OnWheel(HotkeyAsset asset)
        {
            float y = UnityEngine.Input.mouseScrollDelta.y;
            bool shift = UnityEngine.Input.GetKey(UnityEngine.KeyCode.LeftShift) ||
                         UnityEngine.Input.GetKey(UnityEngine.KeyCode.RightShift);
            if (!SpeedControlConfig.Enabled ||
                !SpeedControlConfig.WheelStep || shift)
            {
                _wheelAccum = 0f;
                _original?.Invoke(asset);
                return;
            }
            if (y == 0f)
            {
                return;
            }
            // 古い端数が残っていると、逆向きに回し始めた最初の
            // 1回が相殺されて無反応になる。0.5秒入力が無ければ捨てる
            float now = UnityEngine.Time.unscaledTime;
            if (now - _wheelLastTime > 0.5f)
            {
                _wheelAccum = 0f;
            }
            _wheelLastTime = now;
            _wheelAccum += y;
            int notch = (int)_wheelAccum;
            if (notch == 0)
            {
                return;
            }
            _wheelAccum -= notch;
            if (Math.Abs(notch) > 20)
            {
                // 速く回した分は最大20刻みまで。余りは持ち越さない
                notch = 20 * Math.Sign(notch);
                _wheelAccum = 0f;
            }
            WorldTimeScaleAsset before = Config.time_scale_asset;
            bool pausedBefore = Config.paused;
            double valueBefore = FineSpeed.CurrentEffective();
            for (int i = 0; i < Math.Abs(notch); i++)
            {
                FineSpeed.Step(notch > 0 ? 1 : -1);
            }
            if (Config.paused && FineSpeed.PauseLinked &&
                (!pausedBefore ||
                 Math.Abs(valueBefore) > 0.0001))
            {
                // 本体の一時停止ボタンと同じ表示にする
                try
                {
                    WorldTip.instance.showToolbarText(
                        LocalizedTextManager.getText("game_paused"));
                }
                catch (Exception)
                {
                }
                return;
            }
            if (before != Config.time_scale_asset ||
                Math.Abs(FineSpeed.CurrentEffective() - valueBefore) > 0.0001 ||
                Config.paused != pausedBefore)
            {
                ShowSpeedTip();
            }
        }

        /// <summary>本体のCtrl+ホイールと同じ速度変更表示を出す。</summary>
        internal static void ShowSpeedTip()
        {
            try
            {
                string text = LocalizedTextManager.getText("changed_worldspeed");
                string speed = Config.time_scale_asset.getLocaleID() == null
                    ? Toolbox.coloredText(Config.time_scale_asset.id, "#95DD5D")
                    : Toolbox.coloredText(Config.time_scale_asset.getLocaleID(),
                        "#95DD5D", pLocalize: true);
                text = text.Replace("$speed$", speed);
                WorldTip.instance.showToolbarText(text);
            }
            catch (Exception)
            {
                // 表示だけの処理なので調整自体は止めない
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
            // 1刻み調整の速度段はサイクルのリストに入っていないため、
            // 現在値より大きい一番近い段へ進む
            FineSpeed.ClearPauseLink();
            if (FineSpeed.IsFine(__instance))
            {
                __result = FineSpeed.NearestStep(1, pCycle);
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

    // 1刻み調整の速度段から戻るときだけ、現在値より小さい
    // 一番近い段へ戻す。それ以外は本体どおり。
    [HarmonyPatch(typeof(WorldTimeScaleAsset),
        nameof(WorldTimeScaleAsset.getPrevious))]
    internal static class GetPreviousPatch
    {
        private static bool Prefix(WorldTimeScaleAsset __instance, bool pCycle,
            ref WorldTimeScaleAsset __result)
        {
            if (!SpeedControlConfig.Enabled)
            {
                return true;
            }
            FineSpeed.ClearPauseLink();
            if (!FineSpeed.IsFine(__instance))
            {
                return true;
            }
            __result = FineSpeed.NearestStep(-1, pCycle);
            return false;
        }
    }
}
