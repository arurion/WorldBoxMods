using System;
using System.Collections.Generic;
using HarmonyLib;
using NeoModLoader.General;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SpeedControl
{
    /// <summary>
    /// 1刻み調整用の速度段。速度サイクルのリストには入れず、
    /// Ctrl+ホイールと時計UIのバー（− / スライダー / ＋）で倍率を
    /// 直接変える。刻みは x1 未満が0.1、それ以上は x100 まで
    /// ずっと1刻み。x100 超へ上げるのはカスタム速度枠の担当で、
    /// カスタム枠で x100 超を選んでいる状態から下げる場合は
    /// そこから1刻みで下げられる。
    ///
    /// アセットは時計アイコンの帯ごとに分ける。公式の
    /// PowerClockButton.Update() は Config.time_scale_asset.id が
    /// 変わったときだけアイコンを更新するため、固定IDのアセットを
    /// 使い回すと帯をまたいでもアイコンが古いままになる。
    ///
    /// x0（停止）は疑似停止段ではなく本体の一時停止（Config.paused）
    /// と連動させる。0.1 からさらに下げると一時停止になり、
    /// 一時停止中に上げると解除して x0.1 に戻る。一時停止ボタンや
    /// スペースキーで止めた場合は連動対象にせず、ホイールは
    /// 止まったまま倍率だけを変える。
    /// </summary>
    internal static class FineSpeed
    {
        public const double MinValue = 0.1;
        public const double MaxValue = 100;

        // アイコン帯: X0.5 / X1 / X2 / X3 / X4 / X5 / Sonic
        private static readonly WorldTimeScaleAsset[] _assets =
            new WorldTimeScaleAsset[7];
        private static double _value = 1;
        private static bool _pauseLinked;

        public static bool PauseLinked => _pauseLinked && Config.paused;

        public static bool IsFine(WorldTimeScaleAsset asset)
        {
            if (asset == null)
            {
                return false;
            }
            for (int i = 0; i < _assets.Length; i++)
            {
                if (_assets[i] == asset)
                {
                    return true;
                }
            }
            return false;
        }

        public static double CurrentEffective()
        {
            if (PauseLinked)
            {
                return 0;
            }
            WorldTimeScaleAsset asset = Config.time_scale_asset;
            if (asset == null)
            {
                return 1;
            }
            // 1刻み段は保持している値そのものを返す。float の
            // multiplier × ticks を逆算すると 41→40.999… のような
            // 誤差で次の刻みに進めなくなる帯がある
            if (IsFine(asset))
            {
                return _value;
            }
            return asset.ticks == 0 ? 0 : (double)asset.multiplier * asset.ticks;
        }

        /// <summary>一時停止連動を解除する（段送り・プリセット選択時）。</summary>
        public static void ClearPauseLink()
        {
            if (_pauseLinked)
            {
                Config.paused = false;
                _pauseLinked = false;
            }
        }

        public static void Step(int direction)
        {
            if (_pauseLinked && !Config.paused)
            {
                _pauseLinked = false;
            }
            if (PauseLinked)
            {
                if (direction > 0)
                {
                    Config.paused = false;
                    _pauseLinked = false;
                    SetValue(MinValue);
                }
                return;
            }
            double current = CurrentEffective();
            // x100以上（カスタム枠含む）で上へ回しても何もしない。
            // アセットだけすり替わって嘘の通知が出るのを防ぐ
            if (direction > 0 && current >= MaxValue)
            {
                return;
            }
            double next = direction > 0 ? NextUp(current) : NextDown(current);
            // 手動一時停止中に x0.1 からさらに下げても何もしない
            // （連動停止へすり替えると通知がおかしくなる）
            if (next <= 0 && Config.paused)
            {
                return;
            }
            if (next <= 0)
            {
                SetValue(MinValue);
                Config.paused = true;
                _pauseLinked = true;
                return;
            }
            // x100超から下げる場合だけ上限を超えた値を許可する
            SetValue(next, pAllowAboveMax: current > MaxValue);
        }

        private static double NextUp(double current)
        {
            if (current < 1)
            {
                return Math.Round((current + 0.1) * 10) / 10;
            }
            if (current < MaxValue)
            {
                return Math.Min(MaxValue, Math.Floor(current) + 1);
            }
            return current;
        }

        private static double NextDown(double current)
        {
            if (current <= 1)
            {
                return Math.Round((current - 0.1) * 10) / 10;
            }
            // x100超（カスタム枠）からも1刻みで下げられるよう、
            // ここでは上限で丸めない。SetValue 側で許可する
            return Math.Ceiling(current) - 1;
        }

        private static int BandFor(double value)
        {
            if (value < 0.75) return 0;
            if (value < 1.5) return 1;
            if (value < 2.5) return 2;
            if (value < 3.5) return 3;
            if (value < 4.5) return 4;
            if (value < 40) return 5;
            return 6;
        }

        public static void SetValue(double value,
            bool pAllowAboveMax = false)
        {
            if (value <= 0)
            {
                SetValue(MinValue);
                Config.paused = true;
                _pauseLinked = true;
                return;
            }
            ClearPauseLink();
            value = Math.Max(MinValue, pAllowAboveMax
                ? value
                : Math.Min(MaxValue, value));
            if (value < 1)
            {
                value = Math.Round(value * 10) / 10;
            }
            _value = value;
            int band = BandFor(value);
            if (_assets[band] == null)
            {
                _assets[band] = new WorldTimeScaleAsset
                {
                    id = "speedcontrol_ui_" + band,
                    locale_key = "speedcontrol_label_ui"
                };
            }
            WorldTimeScaleAsset asset = _assets[band];
            CustomSpeeds.ConfigureAsset(asset, _value,
                SpeedControlConfig.RenderSkip);
            UpdateLabel();
            // 帯が同じでも毎回呼ぶ。sonic 判定（デバッグ表示の
            // 切り替え等）は setWorldSpeed 側の仕事のため。
            Config.setWorldSpeed(asset);
        }

        /// <summary>設定変更時に描画間引きを現在のアセットへ反映する。</summary>
        public static void SyncRenderSkip()
        {
            for (int i = 0; i < _assets.Length; i++)
            {
                if (_assets[i] != null)
                {
                    double speed = _assets[i].ticks == 0
                        ? 0
                        : (double)_assets[i].multiplier * _assets[i].ticks;
                    _assets[i].render_skip =
                        SpeedControlConfig.Enabled &&
                        SpeedControlConfig.RenderSkip && speed > 20;
                }
            }
        }

        public static WorldTimeScaleAsset NearestStep(int direction, bool cycle)
        {
            var list = AssetManager.time_scales.list;
            WorldTimeScaleAsset best = null;
            double bestSpeed = direction > 0
                ? double.PositiveInfinity
                : double.NegativeInfinity;
            foreach (WorldTimeScaleAsset other in list)
            {
                double speed = other.ticks == 0
                    ? 0
                    : (double)other.multiplier * other.ticks;
                if (direction > 0 && speed > _value + 0.0001 &&
                    speed < bestSpeed)
                {
                    best = other;
                    bestSpeed = speed;
                }
                if (direction < 0 && speed < _value - 0.0001 &&
                    speed > bestSpeed)
                {
                    best = other;
                    bestSpeed = speed;
                }
            }
            if (best != null)
            {
                return best;
            }
            if (!cycle || list.Count == 0)
            {
                return Config.time_scale_asset;
            }
            return direction > 0 ? list[0] : list[list.Count - 1];
        }

        /// <summary>
        /// 速度表示に実際の倍率を出す。言語切替で固定文に戻るため、
        /// 定期確認からも呼ばれる。
        /// </summary>
        public static void UpdateLabel()
        {
            try
            {
                string label = CustomSpeeds.FormatLabel(_value);
                if (LM.Get("speedcontrol_label_ui") != label)
                {
                    LM.AddToCurrentLocale("speedcontrol_label_ui", label);
                }
            }
            catch (Exception)
            {
            }
        }
    }

    /// <summary>
    /// − / ＋ ボタンの長押し連打。押した瞬間に1回、0.45秒後から
    /// 0.08秒間隔で繰り返す。Button.onClick は使わない
    /// （離した瞬間の二重発火を避けるため）。
    /// </summary>
    internal sealed class RepeatButton : MonoBehaviour,
        IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public int Direction;
        private float _heldSince = -1f;
        private float _nextRepeat;

        public void OnPointerDown(PointerEventData eventData)
        {
            FineSpeed.Step(Direction);
            _heldSince = Time.unscaledTime;
            _nextRepeat = _heldSince + 0.45f;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _heldSince = -1f;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _heldSince = -1f;
        }

        private void OnDisable()
        {
            _heldSince = -1f;
        }

        private void Update()
        {
            if (_heldSince < 0f || Time.unscaledTime < _nextRepeat)
            {
                return;
            }
            FineSpeed.Step(Direction);
            _nextRepeat = Time.unscaledTime + 0.08f;
        }
    }

    /// <summary>
    /// 公式の時計UIへの組み込み。
    ///
    /// 公式の構成（仕様書73・実機確認）:
    /// - ツールバーの clock パワーを選ぶと HUD の
    ///   PowerButtonSelector.clockButtMover が表示される
    /// - 中の clockButton（BrushSizeMain、現在倍率アイコン付き）を
    ///   クリックすると sizeButtons パネルが開閉する
    /// - パネル内は TimeScale ボタン（slow_mo / x1 / x2 / x3 / x4 /
    ///   x5、32×32、横並び33間隔）で、名前が速度段IDと一致する
    ///
    /// ここではその公式パネル自身を広げて2段構成にする:
    /// - 下段: 公式プリセット＋カスタム3枠（公式ボタンを複製し、
    ///   name = カスタム段ID。クリックは公式の clickTimeScaleTool
    ///   経路そのまま）
    /// - 上段: 現在倍率表示＋ − / スライダー / ＋ のバー
    /// 外付けの窓は作らないため、開閉・表示条件・スケール追従は
    /// すべて公式UI側の挙動に従う。
    /// </summary>
    internal sealed class ClockSpeedBar : MonoBehaviour
    {
        private const string BarName = "SpeedControlBar";
        private const string CustomButtonPrefix = "speedcontrol_custom_";
        private const float ButtonStep = 32.8f;
        private const float RowHeight = 32f;
        // 公式プリセットアイコン（28x28）内の数字は高さ8。
        // カスタム枠とスライダー横の現在倍率も同じ高さに揃える。
        private const float DigitHeight = 8f;
        private const float CustomLabelMaxWidth = 27f;
        private const float ValueLabelMaxWidth = 34f;

        // スライダーの離散段: 0, 0.1〜0.9, 1〜100（ずっと1刻み）
        private static readonly double[] SliderSteps = BuildSliderSteps();

        private static ClockSpeedBar _instance;

        private GameObject _panel;
        private PowerButton _clockButton;
        private Image _valueLabel;
        private string _valueLabelText;
        private Slider _slider;
        private bool _syncingSlider;
        private float _presetLeft;
        private float _presetRight;
        private float _presetY;
        private int _presetCount;
        private string _lastSyncSignature;

        private static double[] BuildSliderSteps()
        {
            var steps = new List<double> { 0 };
            for (int i = 1; i <= 9; i++) steps.Add(i / 10.0);
            for (int i = 1; i <= 100; i++) steps.Add(i);
            return steps.ToArray();
        }

        /// <summary>
        /// 公式パネルへバーを組み込む。PowerButtonSelector.Start の
        /// Postfix と、定期確認（シーン再読込対策）の両方から呼ばれる。
        /// </summary>
        public static void EnsureInstalled()
        {
            try
            {
                PowerButtonSelector selector = PowerButtonSelector.instance;
                if (selector == null || selector.clockButton == null ||
                    selector.clockButton.sizeButtons == null)
                {
                    return;
                }
                GameObject panel = selector.clockButton.sizeButtons;
                if (!SpeedControlConfig.Enabled)
                {
                    Transform existingBar = panel.transform.Find(BarName);
                    if (existingBar != null)
                    {
                        existingBar.gameObject.SetActive(false);
                    }
                    if (FineSpeed.IsFine(Config.time_scale_asset))
                    {
                        FineSpeed.ClearPauseLink();
                        WorldTimeScaleAsset fallback =
                            AssetManager.time_scales != null
                                ? AssetManager.time_scales.get("x1")
                                : null;
                        if (fallback != null)
                        {
                            Config.setWorldSpeed(fallback);
                        }
                    }
                    return;
                }
                Transform foundBar = panel.transform.Find(BarName);
                if (foundBar != null)
                {
                    foundBar.gameObject.SetActive(true);
                    ClockSpeedBar existing =
                        foundBar.GetComponent<ClockSpeedBar>();
                    if (existing != null)
                    {
                        _instance = existing;
                        existing.SyncCustomButtons();
                    }
                    return;
                }
                var bar = new GameObject(BarName);
                bar.transform.SetParent(panel.transform, false);
                ClockSpeedBar component = bar.AddComponent<ClockSpeedBar>();
                component.Build(panel, selector.clockButton);
                _instance = component;
                component.SyncCustomButtons();
            }
            catch (Exception e)
            {
                Main.LogError("Failed to install SpeedControl bar: " + e);
            }
        }

        private void Build(GameObject panel, PowerButton clockButton)
        {
            _panel = panel;
            _clockButton = clockButton;

            // 公式プリセット列の実寸を測る
            _presetLeft = float.MaxValue;
            _presetY = 0f;
            _presetCount = 0;
            _presetRight = float.MinValue;
            foreach (Transform child in panel.transform)
            {
                if (!child.gameObject.activeSelf)
                {
                    continue;
                }
                PowerButton button = child.GetComponent<PowerButton>();
                if (button == null || button.type != PowerButtonType.TimeScale)
                {
                    continue;
                }
                RectTransform rect = child as RectTransform;
                if (rect == null)
                {
                    continue;
                }
                _presetCount++;
                _presetY = rect.anchoredPosition.y;
                _presetLeft = Math.Min(_presetLeft,
                    rect.anchoredPosition.x - rect.sizeDelta.x / 2f);
                _presetRight = Math.Max(_presetRight,
                    rect.anchoredPosition.x + rect.sizeDelta.x / 2f);
            }
            if (_presetCount == 0)
            {
                _presetLeft = 17f;
                _presetRight = 213.8f;
                _presetCount = 6;
            }

            Image background = gameObject.AddComponent<Image>();
            Sprite sliced = SafeSprite("ui/special/windowInnerSliced");
            if (sliced != null)
            {
                background.sprite = sliced;
                background.type = Image.Type.Sliced;
            }
            background.color = Color.white;

            RectTransform barRect = GetComponent<RectTransform>();
            barRect.anchorMin = new Vector2(0.5f, 0.5f);
            barRect.anchorMax = new Vector2(0.5f, 0.5f);
            barRect.pivot = new Vector2(0f, 0.5f);
            barRect.anchoredPosition = new Vector2(_presetLeft,
                _presetY + RowHeight + 2f);
            barRect.sizeDelta = new Vector2(_presetRight - _presetLeft, RowHeight);

            HorizontalLayoutGroup layout =
                gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(4, 4, 4, 4);
            layout.spacing = 4f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;

            _valueLabel = MakeDigitLabel("SpeedControlBarValue",
                ValueLabelMaxWidth, Color.white);
            MakeStepButton("SpeedControlMinusButton", "-", -1);
            MakeSlider();
            MakeStepButton("SpeedControlPlusButton", "+", 1);
        }

        /// <summary>
        /// 下段のカスタム枠ボタンを設定に合わせて出し入れする。
        /// 公式プリセットボタンの複製なので、クリック・見た目・
        /// ツールチップは公式経路のまま。
        /// </summary>
        public void SyncCustomButtons()
        {
            if (_panel == null)
            {
                return;
            }
            gameObject.SetActive(SpeedControlConfig.Enabled);
            try
            {
                SyncCustomButtonsInternal();
            }
            catch (Exception e)
            {
                Main.LogError("SpeedControl custom buttons sync failed: " + e);
            }
        }

        private void SyncCustomButtonsInternal()
        {
            // 既存のカスタムボタンを集める
            var existing = new Dictionary<string, GameObject>();
            PowerButton template = null;
            foreach (Transform child in _panel.transform)
            {
                PowerButton button = child.GetComponent<PowerButton>();
                if (button == null || button.type != PowerButtonType.TimeScale)
                {
                    continue;
                }
                if (child.name.StartsWith(CustomButtonPrefix,
                        StringComparison.Ordinal))
                {
                    existing[child.name] = child.gameObject;
                }
                else if (template == null)
                {
                    template = button;
                }
            }

            var wanted = new List<WorldTimeScaleAsset>();
            if (SpeedControlConfig.Enabled &&
                AssetManager.time_scales != null)
            {
                foreach (WorldTimeScaleAsset asset in AssetManager.time_scales.list)
                {
                    if (CustomSpeeds.IsCustom(asset))
                    {
                        wanted.Add(asset);
                    }
                }
            }

            // 変更がなければ組み直さない（0.25秒ごとの定期確認対策）
            string signature = SpeedControlConfig.Enabled.ToString();
            foreach (WorldTimeScaleAsset asset in wanted)
            {
                double speed = asset.ticks == 0
                    ? 0
                    : Math.Round((double)asset.multiplier * asset.ticks, 6);
                signature += "|" + asset.id + "=" +
                    CustomSpeeds.FormatCompactLabel(speed);
            }
            if (signature == _lastSyncSignature)
            {
                return;
            }
            _lastSyncSignature = signature;

            // 不要なものを消す
            foreach (KeyValuePair<string, GameObject> pair in existing)
            {
                bool keep = false;
                foreach (WorldTimeScaleAsset asset in wanted)
                {
                    if (asset.id == pair.Key)
                    {
                        keep = true;
                    }
                }
                if (!keep)
                {
                    Destroy(pair.Value);
                }
            }

            // 必要なものを公式ボタンの複製で足す
            float nextX = _presetRight + (ButtonStep - RowHeight) +
                          RowHeight / 2f;
            foreach (WorldTimeScaleAsset asset in wanted)
            {
                GameObject obj;
                if (!existing.TryGetValue(asset.id, out obj) || obj == null)
                {
                    if (template == null)
                    {
                        return;
                    }
                    obj = Instantiate(template.gameObject, _panel.transform);
                    obj.name = asset.id;
                    PowerButton clone = obj.GetComponent<PowerButton>();
                    clone.sizeButtons = _panel;
                    clone.mainSizeButton = _clockButton;
                }
                TipButton tip = obj.GetComponent<TipButton>();
                if (tip == null)
                {
                    tip = obj.AddComponent<TipButton>();
                }
                tip.textOnClick = asset.locale_key;
                tip.textOnClickDescription = "";
                tip.text_description_2 = "";
                RectTransform rect = obj.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = new Vector2(nextX, _presetY);
                rect.sizeDelta = new Vector2(RowHeight, RowHeight);
                nextX += ButtonStep;

                double speed = asset.ticks == 0
                    ? 0
                    : Math.Round((double)asset.multiplier * asset.ticks, 6);
                Transform icon = obj.transform.Find("Icon");
                if (icon != null)
                {
                    icon.gameObject.SetActive(false);
                }
                Transform textObj = obj.transform.Find("Text");
                if (textObj != null)
                {
                    textObj.gameObject.SetActive(false);
                }
                Transform labelObj = obj.transform.Find("SpeedControlCustomLabel");
                Image labelImage;
                if (labelObj == null)
                {
                    var labelGo = new GameObject("SpeedControlCustomLabel");
                    labelGo.transform.SetParent(obj.transform, false);
                    labelImage = labelGo.AddComponent<Image>();
                    labelImage.raycastTarget = false;
                    labelImage.preserveAspect = true;
                    RectTransform labelRect =
                        labelGo.GetComponent<RectTransform>();
                    labelRect.anchorMin = new Vector2(0.5f, 0.5f);
                    labelRect.anchorMax = new Vector2(0.5f, 0.5f);
                    labelRect.pivot = new Vector2(0.5f, 0.5f);
                    labelRect.anchoredPosition = Vector2.zero;
                }
                else
                {
                    labelImage = labelObj.GetComponent<Image>();
                }
                labelImage.color = DigitFont.ColorForSpeed(speed);
                DigitFont.SetLabel(labelImage,
                    CustomSpeeds.FormatCompactLabel(speed),
                    CustomLabelMaxWidth, DigitHeight);
            }

            // バーの幅を下段（公式＋カスタム）に合わせる
            float totalRight = nextX - ButtonStep + RowHeight / 2f;
            RectTransform barRect = GetComponent<RectTransform>();
            barRect.sizeDelta = new Vector2(
                Math.Max(120f, totalRight - _presetLeft), RowHeight);
        }

        private Image MakeDigitLabel(string name, float width, Color color)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(transform, false);
            LayoutElement element = obj.AddComponent<LayoutElement>();
            element.preferredWidth = width;
            element.minWidth = width;

            var labelObj = new GameObject(name + "Digits");
            labelObj.transform.SetParent(obj.transform, false);
            Image image = labelObj.AddComponent<Image>();
            image.raycastTarget = false;
            image.preserveAspect = true;
            image.color = color;
            RectTransform rect = labelObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            return image;
        }

        private void MakeStepButton(string name, string label, int direction)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(transform, false);
            Image image = obj.AddComponent<Image>();
            Sprite sprite = SafeSprite("ui/special/special_buttonGray");
            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = Image.Type.Sliced;
            }
            image.color = Color.white;
            Button button = obj.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            colors.pressedColor = new Color(0.65f, 0.52f, 0.28f, 1f);
            button.colors = colors;
            RepeatButton repeat = obj.AddComponent<RepeatButton>();
            repeat.Direction = direction;
            LayoutElement element = obj.AddComponent<LayoutElement>();
            element.preferredWidth = 20f;
            element.minWidth = 20f;

            var labelObj = new GameObject(name + "Label");
            labelObj.transform.SetParent(obj.transform, false);
            Text text = labelObj.AddComponent<Text>();
            text.text = label;
            text.alignment = TextAnchor.MiddleCenter;
            text.fontSize = 11;
            text.color = Color.white;
            text.raycastTarget = false;
            ApplyFont(text);
            RectTransform rect = labelObj.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private void MakeSlider()
        {
            var obj = new GameObject("SpeedControlSlider");
            obj.transform.SetParent(transform, false);
            _slider = obj.AddComponent<Slider>();
            // 位置は非線形配分（SliderPositionToSpeed 参照）。
            // 段そのものは離散のまま、狙いやすさだけ配分する
            _slider.minValue = 0f;
            _slider.maxValue = 1f;
            _slider.wholeNumbers = false;
            _slider.navigation = new Navigation { mode = Navigation.Mode.None };
            LayoutElement element = obj.AddComponent<LayoutElement>();
            element.flexibleWidth = 1f;
            element.minWidth = 60f;

            var backgroundObj = new GameObject("Background");
            backgroundObj.transform.SetParent(obj.transform, false);
            Image background = backgroundObj.AddComponent<Image>();
            Sprite gray = SafeSprite("ui/special/special_buttonGray");
            if (gray != null)
            {
                background.sprite = gray;
                background.type = Image.Type.Sliced;
            }
            background.color = Color.white;
            RectTransform bgRect = backgroundObj.GetComponent<RectTransform>();
            bgRect.anchorMin = new Vector2(0f, 0.5f);
            bgRect.anchorMax = new Vector2(1f, 0.5f);
            bgRect.pivot = new Vector2(0.5f, 0.5f);
            bgRect.anchoredPosition = Vector2.zero;
            bgRect.sizeDelta = new Vector2(0f, 8f);

            var fillAreaObj = new GameObject("Fill Area");
            fillAreaObj.transform.SetParent(obj.transform, false);
            RectTransform fillAreaRect = fillAreaObj.AddComponent<RectTransform>();
            fillAreaRect.anchorMin = new Vector2(0f, 0.5f);
            fillAreaRect.anchorMax = new Vector2(1f, 0.5f);
            fillAreaRect.pivot = new Vector2(0.5f, 0.5f);
            fillAreaRect.anchoredPosition = Vector2.zero;
            fillAreaRect.sizeDelta = new Vector2(-12f, 8f);

            var fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(fillAreaObj.transform, false);
            Image fill = fillObj.AddComponent<Image>();
            Sprite red = SafeSprite("ui/special/special_buttonRed");
            if (red != null)
            {
                fill.sprite = red;
                fill.type = Image.Type.Sliced;
            }
            fill.color = Color.white;
            RectTransform fillRect = fillObj.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            _slider.fillRect = fillRect;

            var handleAreaObj = new GameObject("Handle Slide Area");
            handleAreaObj.transform.SetParent(obj.transform, false);
            RectTransform handleAreaRect =
                handleAreaObj.AddComponent<RectTransform>();
            handleAreaRect.anchorMin = Vector2.zero;
            handleAreaRect.anchorMax = Vector2.one;
            handleAreaRect.offsetMin = new Vector2(5f, 2f);
            handleAreaRect.offsetMax = new Vector2(-5f, -2f);

            var handleObj = new GameObject("Handle");
            handleObj.transform.SetParent(handleAreaObj.transform, false);
            Image handle = handleObj.AddComponent<Image>();
            Sprite handleSprite = SafeSprite("ui/special/button2");
            if (handleSprite != null)
            {
                handle.sprite = handleSprite;
                handle.type = Image.Type.Sliced;
            }
            handle.color = new Color(0.92f, 0.9f, 0.82f, 1f);
            RectTransform handleRect = handleObj.GetComponent<RectTransform>();
            handleRect.sizeDelta = new Vector2(10f, 0f);
            _slider.handleRect = handleRect;
            _slider.targetGraphic = handle;
            _slider.value = SpeedToSliderPosition(1);
            _slider.onValueChanged.AddListener(OnSliderChanged);
        }

        private void OnSliderChanged(float value)
        {
            if (_syncingSlider)
            {
                return;
            }
            FineSpeed.SetValue(SliderPositionToSpeed(value));
        }

        // スライダー配分: 左25%で x0〜x1（0.1刻み）、残り75%で
        // x1〜x100（1刻み）。線形だと x0〜x1 が全体の1割弱しか
        // なく狙いづらいため。段への丸めはここで行う
        private const float LowRangeShare = 0.25f;

        private static double SliderPositionToSpeed(float position)
        {
            position = Math.Max(0f, Math.Min(1f, position));
            double raw = position <= LowRangeShare
                ? position / LowRangeShare
                : 1 + (position - LowRangeShare) /
                    (1f - LowRangeShare) * 99;
            double best = SliderSteps[0];
            double bestDiff = double.MaxValue;
            foreach (double step in SliderSteps)
            {
                double diff = Math.Abs(step - raw);
                if (diff < bestDiff)
                {
                    bestDiff = diff;
                    best = step;
                }
            }
            return best;
        }

        private static float SpeedToSliderPosition(double speed)
        {
            if (speed <= 0)
            {
                return 0f;
            }
            if (speed <= 1)
            {
                return (float)(speed * LowRangeShare);
            }
            if (speed >= 100)
            {
                return 1f;
            }
            return LowRangeShare +
                (float)((speed - 1) / 99 * (1f - LowRangeShare));
        }

        private static Sprite SafeSprite(string path)
        {
            try
            {
                return SpriteTextureLoader.getSprite(path);
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static void ApplyFont(Text text)
        {
            try
            {
                if (LocalizedTextManager.current_font != null &&
                    text.font != LocalizedTextManager.current_font)
                {
                    text.font = LocalizedTextManager.current_font;
                }
            }
            catch (Exception)
            {
            }
        }

        private void OnEnable()
        {
            SyncDisplay();
        }

        private void Update()
        {
            SyncDisplay();
        }

        private void SyncDisplay()
        {
            if (_valueLabel == null || _slider == null)
            {
                return;
            }
            double current = FineSpeed.CurrentEffective();
            string label = CustomSpeeds.FormatCompactLabel(current);
            _valueLabel.color = DigitFont.ColorForSpeed(current);
            if (_valueLabelText != label)
            {
                _valueLabelText = label;
                DigitFont.SetLabel(_valueLabel, label,
                    ValueLabelMaxWidth, DigitHeight);
            }
            float position = SpeedToSliderPosition(current);
            if (Math.Abs(_slider.value - position) > 0.001f)
            {
                _syncingSlider = true;
                _slider.value = position;
                _syncingSlider = false;
            }
        }
    }

    // 公式HUD初期化の直後に時計パネルへバーを組み込む
    [HarmonyPatch(typeof(PowerButtonSelector), "Start")]
    internal static class ClockBarInstallPatch
    {
        private static void Postfix()
        {
            ClockSpeedBar.EnsureInstalled();
        }
    }

    // プリセット選択時は一時停止連動を解除する
    [HarmonyPatch(typeof(PowerButton), nameof(PowerButton.clickTimeScaleTool))]
    internal static class PresetClickPatch
    {
        private static void Prefix()
        {
            FineSpeed.ClearPauseLink();
        }
    }

    /// <summary>
    /// 公式のビットマップ数字（x1、x2 等）の作風に寄せた自前ドット数字。
    /// 公式スプライト実測では文字の全周を囲む黒縁ではなく、色付き文字の
    /// 右下へ1pxずれた黒い影だけが付く。素材は流用せず、その形に合わせる。
    /// </summary>
    internal static class DigitFont
    {
        private static readonly Dictionary<char, string[]> Glyphs =
            new Dictionary<char, string[]>
        {
            { 'x', new[] { "10001", "01010", "00100", "01010", "10001" } },
            { '0', new[] { "01110", "10001", "10011", "10101", "11001", "10001", "01110" } },
            { '1', new[] { "00100", "01100", "00100", "00100", "00100", "00100", "01110" } },
            { '2', new[] { "01110", "10001", "00001", "00010", "00100", "01000", "11111" } },
            { '3', new[] { "11110", "00001", "00001", "01110", "00001", "00001", "11110" } },
            { '4', new[] { "00010", "00110", "01010", "10010", "11111", "00010", "00010" } },
            { '5', new[] { "11111", "10000", "11110", "00001", "00001", "10001", "01110" } },
            { '6', new[] { "00110", "01000", "10000", "11110", "10001", "10001", "01110" } },
            { '7', new[] { "11111", "00001", "00010", "00100", "01000", "01000", "01000" } },
            { '8', new[] { "01110", "10001", "10001", "01110", "10001", "10001", "01110" } },
            { '9', new[] { "01110", "10001", "10001", "01111", "00001", "00010", "01100" } },
            { '.', new[] { "0", "0", "0", "0", "0", "0", "1" } },
            { '-', new[] { "00000", "00000", "00000", "11111", "00000", "00000", "00000" } },
            { '/', new[] { "00001", "00010", "00010", "00100", "01000", "01000", "10000" } },
            { 'e', new[] { "01110", "10001", "11111", "10000", "01110" } },
            { 'k', new[] { "10001", "10010", "11100", "10010", "10001" } },
            { 'M', new[] { "10001", "11011", "10101", "10001", "10001", "10001", "10001" } },
            { 'B', new[] { "11110", "10001", "10001", "11110", "10001", "10001", "11110" } },
            { 'T', new[] { "11111", "00100", "00100", "00100", "00100", "00100", "00100" } },
        };

        private static readonly Dictionary<string, Sprite> Cache =
            new Dictionary<string, Sprite>();

        /// <summary>
        /// 公式速度アイコンの文字色。影は黒のまま、文字だけを染める。
        /// </summary>
        public static Color ColorForSpeed(double speed)
        {
            if (speed < 0.75) return new Color32(198, 198, 198, 255);
            if (speed < 1.5) return Color.white;
            if (speed < 2.5) return new Color32(219, 255, 255, 255);
            if (speed < 3.5) return new Color32(150, 255, 255, 255);
            if (speed < 4.5) return new Color32(255, 240, 168, 255);
            return new Color32(255, 198, 137, 255);
        }

        /// <summary>
        /// 公式数字と同じ高さを基準にし、幅が上限を超える文字列だけ
        /// 縦横比を保って縮小する。桁数が多くても枠からはみ出さない。
        /// </summary>
        public static void SetLabel(Image image, string text,
            float maxWidth, float maxHeight)
        {
            Sprite sprite = SpriteFor(text);
            image.sprite = sprite;
            float aspect = sprite.rect.width / sprite.rect.height;
            float height = Math.Min(maxHeight, maxWidth / aspect);
            RectTransform rect = image.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(height * aspect, height);
        }

        public static Sprite SpriteFor(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                text = " ";
            }
            Sprite cached;
            if (Cache.TryGetValue(text, out cached))
            {
                return cached;
            }
            const int scale = 2;
            // 文字本体の右下へ影を1pxずらす分だけ余白を取る。
            int width = 1;
            foreach (char c in text)
            {
                string[] glyph;
                width += (Glyphs.TryGetValue(c, out glyph)
                    ? glyph[0].Length : 3) + 1;
            }
            width -= 1;
            // 高さ7の文字＋下へ1pxずれた影で、公式と同じ高さ8。
            const int height = 8;
            var texture = new Texture2D(width * scale, height * scale,
                TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            var pixels = new Color32[width * scale * height * scale];
            var points = new List<int[]>();
            int cx = 0;
            foreach (char c in text)
            {
                string[] glyph;
                if (!Glyphs.TryGetValue(c, out glyph))
                {
                    cx += 4;
                    continue;
                }
                int top = 7 - glyph.Length;
                for (int y = 0; y < glyph.Length; y++)
                {
                    for (int x = 0; x < glyph[y].Length; x++)
                    {
                        if (glyph[y][x] == '1')
                        {
                            points.Add(new[] { cx + x, top + y });
                        }
                    }
                }
                cx += glyph[0].Length + 1;
            }
            // 全周の縁取りではなく、公式と同じ右下1pxの影だけを描く。
            foreach (int[] point in points)
            {
                Fill(pixels, width, scale, point[0] + 1, point[1] + 1,
                    height, new Color32(0, 0, 0, 255));
            }
            foreach (int[] point in points)
            {
                Fill(pixels, width, scale, point[0], point[1], height,
                    new Color32(255, 255, 255, 255));
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            Sprite sprite = Sprite.Create(texture,
                new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f), 1f);
            Cache[text] = sprite;
            return sprite;
        }

        private static void Fill(Color32[] pixels, int width, int scale,
            int x, int y, int height, Color32 color)
        {
            int texY = height - 1 - y;
            for (int dy = 0; dy < scale; dy++)
            {
                for (int dx = 0; dx < scale; dx++)
                {
                    pixels[(texY * scale + dy) * width * scale +
                           x * scale + dx] = color;
                }
            }
        }
    }
}
