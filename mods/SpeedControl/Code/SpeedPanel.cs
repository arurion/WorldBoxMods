using System;
using NeoModLoader.General;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SpeedControl
{
    /// <summary>
    /// UIパネルから操作する速度段。速度サイクルのリストには入れず、
    /// パネルの − / ＋ ボタンとスライダーで倍率を直接変える。
    /// 範囲は x0（停止）〜 x100。x1 未満は 0.1 刻み、それ以上は
    /// 1 刻みで増減する。x100 超は従来どおりカスタム速度枠の担当。
    /// Ctrl+ホイールでサイクルへ戻るときは、現在値に一番近い段へ
    /// 進む／戻る（GetNextPatch / GetPreviousPatch）。
    /// </summary>
    internal static class UiSpeed
    {
        public const double MinValue = 0;
        public const double MaxValue = 100;

        private static WorldTimeScaleAsset _asset;
        private static double _value = 1;

        public static WorldTimeScaleAsset AssetOrNull => _asset;

        public static double Value => _value;

        public static bool IsActive =>
            _asset != null && Config.time_scale_asset == _asset;

        /// <summary>いま効いている倍率（遷移中は目標段の値）。</summary>
        public static double CurrentEffective()
        {
            return SmoothSpeed.Effective(Config.time_scale_asset);
        }

        /// <summary>− / ＋ の1回分。現在値を基準に1刻み（x1未満は0.1刻み）。</summary>
        public static void Step(int direction)
        {
            double current = Math.Max(MinValue,
                Math.Min(MaxValue, CurrentEffective()));
            double next;
            if (direction > 0)
            {
                next = current < 1
                    ? Math.Round((current + 0.1) * 10) / 10
                    : Math.Floor(current) + 1;
            }
            else
            {
                next = current <= 1
                    ? Math.Round((current - 0.1) * 10) / 10
                    : Math.Ceiling(current) - 1;
            }
            SetValue(next);
        }

        public static void SetValue(double value)
        {
            value = Math.Max(MinValue, Math.Min(MaxValue, value));
            // x1 未満は 0.1 刻みに丸め、浮動小数点の尾を残さない
            if (value < 1)
            {
                value = Math.Round(value * 10) / 10;
            }
            _value = value;
            if (_asset == null)
            {
                _asset = new WorldTimeScaleAsset
                {
                    id = "speedcontrol_ui",
                    locale_key = "speedcontrol_label_ui"
                };
            }
            // 遷移中に書き換えると終了時の復元で上書きされるため先に止める
            SmoothSpeed.CancelExternal();
            CustomSpeeds.ConfigureAsset(_asset, _value,
                SpeedControlConfig.RenderSkip);
            UpdateLabel();
            if (Config.time_scale_asset != _asset)
            {
                // 別段からの切り替えは滑らか遷移の対象になる
                Config.setWorldSpeed(_asset);
            }
        }

        /// <summary>サイクルの段の中で現在値に一番近い段を返す。</summary>
        public static WorldTimeScaleAsset NearestStep(int direction, bool cycle)
        {
            var list = AssetManager.time_scales.list;
            WorldTimeScaleAsset best = null;
            double bestSpeed = direction > 0
                ? double.PositiveInfinity
                : double.NegativeInfinity;
            foreach (WorldTimeScaleAsset other in list)
            {
                double speed = SmoothSpeed.Effective(other);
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
                return _asset;
            }
            return direction > 0 ? list[0] : list[list.Count - 1];
        }

        private static void UpdateLabel()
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
                // ローカライズ未初期化時は次回に回す
            }
        }
    }

    /// <summary>− / ＋ ボタンの長押し連打。</summary>
    internal sealed class RepeatButton : MonoBehaviour,
        IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public int Direction;
        private float _heldSince = -1f;
        private float _nextRepeat;

        public void OnPointerDown(PointerEventData eventData)
        {
            UiSpeed.Step(Direction);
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

        private void Update()
        {
            if (_heldSince < 0f || Time.unscaledTime < _nextRepeat)
            {
                return;
            }
            UiSpeed.Step(Direction);
            _nextRepeat = Time.unscaledTime + 0.08f;
        }
    }

    /// <summary>
    /// 時計ボタンの上に重ねる小さな速度パネル。
    /// [速度]        [x7]
    /// [−] [スライダー] [＋]
    /// 本体UIに寄せ、暗い地に橙の見出し・本体フォントを使う。
    /// ウィンドウ表示中・タイトル画面・設定OFFでは隠す。
    /// </summary>
    internal sealed class SpeedPanelOverlay : MonoBehaviour
    {
        private Canvas _canvas;
        private GameObject _panel;
        private RectTransform _panelRect;
        private Text _title;
        private Text _valueLabel;
        private Slider _slider;
        private bool _syncingSlider;
        private PowerClockButton _clock;
        private float _nextClockSearch;

        private void Awake()
        {
            try
            {
                Build();
            }
            catch (Exception e)
            {
                Main.LogError("Failed to build SpeedControl panel: " + e);
            }
        }

        private void Build()
        {
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 9999;
            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1200f);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();

            _panel = new GameObject("SpeedControlPanelRoot");
            _panel.transform.SetParent(transform, false);
            Image background = _panel.AddComponent<Image>();
            background.color = new Color(0.08f, 0.09f, 0.07f, 0.92f);
            _panelRect = _panel.GetComponent<RectTransform>();
            _panelRect.anchorMin = Vector2.zero;
            _panelRect.anchorMax = Vector2.zero;
            _panelRect.pivot = Vector2.zero;
            _panelRect.sizeDelta = new Vector2(204f, 78f);

            _title = MakeText(_panel.transform, "SpeedControlPanelTitle",
                new Vector2(10f, 48f), new Vector2(90f, 24f),
                TextAnchor.MiddleLeft, 17,
                new Color(1f, 0.62f, 0.2f, 1f));
            _valueLabel = MakeText(_panel.transform, "SpeedControlPanelValue",
                new Vector2(104f, 48f), new Vector2(90f, 24f),
                TextAnchor.MiddleRight, 19, Color.white);

            MakeStepButton("SpeedControlMinusButton", "−", -1,
                new Vector2(8f, 8f));
            MakeStepButton("SpeedControlPlusButton", "＋", 1,
                new Vector2(160f, 8f));
            MakeSlider();

            _panel.SetActive(false);
        }

        private Text MakeText(Transform parent, string name, Vector2 position,
            Vector2 size, TextAnchor alignment, int fontSize, Color color)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            Text text = obj.AddComponent<Text>();
            text.alignment = alignment;
            text.fontSize = fontSize;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 10;
            text.resizeTextMaxSize = fontSize;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.color = color;
            text.raycastTarget = false;
            ApplyFont(text);
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return text;
        }

        private void MakeStepButton(string name, string label, int direction,
            Vector2 position)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(_panel.transform, false);
            Image image = obj.AddComponent<Image>();
            image.color = new Color(0.22f, 0.24f, 0.2f, 1f);
            Button button = obj.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(0.35f, 0.38f, 0.3f, 1f);
            colors.pressedColor = new Color(0.5f, 0.42f, 0.25f, 1f);
            button.colors = colors;
            RepeatButton repeat = obj.AddComponent<RepeatButton>();
            repeat.Direction = direction;
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(36f, 34f);
            Text text = MakeText(obj.transform, name + "Label",
                Vector2.zero, new Vector2(36f, 34f),
                TextAnchor.MiddleCenter, 20, Color.white);
            text.text = label;
        }

        private void MakeSlider()
        {
            var obj = new GameObject("SpeedControlSlider");
            obj.transform.SetParent(_panel.transform, false);
            _slider = obj.AddComponent<Slider>();
            _slider.minValue = 0f;
            _slider.maxValue = 100f;
            _slider.wholeNumbers = true;
            _slider.navigation = new Navigation { mode = Navigation.Mode.None };
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            rect.anchoredPosition = new Vector2(52f, 8f);
            rect.sizeDelta = new Vector2(100f, 34f);

            var backgroundObj = new GameObject("Background");
            backgroundObj.transform.SetParent(obj.transform, false);
            Image background = backgroundObj.AddComponent<Image>();
            background.color = new Color(0.22f, 0.24f, 0.2f, 1f);
            RectTransform bgRect = backgroundObj.GetComponent<RectTransform>();
            bgRect.anchorMin = new Vector2(0f, 0.5f);
            bgRect.anchorMax = new Vector2(1f, 0.5f);
            bgRect.pivot = new Vector2(0.5f, 0.5f);
            bgRect.anchoredPosition = Vector2.zero;
            bgRect.sizeDelta = new Vector2(0f, 8f);

            var fillAreaObj = new GameObject("Fill Area");
            fillAreaObj.transform.SetParent(obj.transform, false);
            RectTransform fillAreaRect =
                fillAreaObj.AddComponent<RectTransform>();
            fillAreaRect.anchorMin = new Vector2(0f, 0.5f);
            fillAreaRect.anchorMax = new Vector2(1f, 0.5f);
            fillAreaRect.pivot = new Vector2(0.5f, 0.5f);
            fillAreaRect.anchoredPosition = Vector2.zero;
            fillAreaRect.sizeDelta = new Vector2(-16f, 8f);

            var fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(fillAreaObj.transform, false);
            Image fill = fillObj.AddComponent<Image>();
            fill.color = new Color(1f, 0.62f, 0.2f, 1f);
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
            handleAreaRect.offsetMin = new Vector2(8f, 0f);
            handleAreaRect.offsetMax = new Vector2(-8f, 0f);

            var handleObj = new GameObject("Handle");
            handleObj.transform.SetParent(handleAreaObj.transform, false);
            Image handle = handleObj.AddComponent<Image>();
            handle.color = new Color(0.9f, 0.88f, 0.8f, 1f);
            RectTransform handleRect = handleObj.GetComponent<RectTransform>();
            handleRect.sizeDelta = new Vector2(16f, 24f);
            _slider.handleRect = handleRect;
            _slider.targetGraphic = handle;
            _slider.value = 1f;
            _slider.onValueChanged.AddListener(OnSliderChanged);
        }

        private void OnSliderChanged(float value)
        {
            if (_syncingSlider)
            {
                return;
            }
            UiSpeed.SetValue(value);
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
                // フォントが取れなければ既定に任せる
            }
        }

        private void Update()
        {
            try
            {
                UpdateInternal();
            }
            catch (Exception)
            {
                // 表示だけの処理なので失敗しても止めない
            }
        }

        private void UpdateInternal()
        {
            if (_panel == null)
            {
                return;
            }
            bool show = SpeedControlConfig.Enabled &&
                        SpeedControlConfig.UiPanel &&
                        !ScrollWindow.isWindowActive() &&
                        EnsureClock() != null &&
                        _clock.gameObject.activeInHierarchy;
            if (_panel.activeSelf != show)
            {
                _panel.SetActive(show);
            }
            if (!show)
            {
                return;
            }

            // 時計ボタンの真上に寄せる（解像度・UIスケールに追随）
            RectTransform clockRect =
                _clock.GetComponent<RectTransform>();
            var corners = new Vector3[4];
            clockRect.GetWorldCorners(corners);
            float scale = _canvas.scaleFactor > 0 ? _canvas.scaleFactor : 1f;
            // 本体キャンバスはカメラ空間で、world corners は画面座標では
            // ない。時計側キャンバスのカメラで画面座標へ変換してから
            // 自前オーバーレイキャンバスの座標へ戻す。
            Canvas clockCanvas = _clock.GetComponentInParent<Canvas>();
            Camera clockCamera = clockCanvas != null &&
                clockCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? clockCanvas.worldCamera : null;
            Vector2 bottomLeft = RectTransformUtility.WorldToScreenPoint(
                clockCamera, corners[0]);
            Vector2 topLeft = RectTransformUtility.WorldToScreenPoint(
                clockCamera, corners[1]);
            _panelRect.anchoredPosition = new Vector2(
                bottomLeft.x / scale,
                topLeft.y / scale + 6f);

            ApplyFont(_title);
            ApplyFont(_valueLabel);
            _title.text = Loc("speedcontrol_panel_title", "Speed");
            double current = UiSpeed.CurrentEffective();
            _valueLabel.text = CustomSpeeds.FormatLabel(current);

            float sliderValue = (float)Math.Round(
                Math.Max(0, Math.Min(100, current)));
            if (Math.Abs(_slider.value - sliderValue) > 0.01f)
            {
                _syncingSlider = true;
                _slider.value = sliderValue;
                _syncingSlider = false;
            }
        }

        private PowerClockButton EnsureClock()
        {
            if (_clock != null)
            {
                return _clock;
            }
            if (Time.unscaledTime < _nextClockSearch)
            {
                return null;
            }
            _nextClockSearch = Time.unscaledTime + 0.5f;
            _clock = FindObjectOfType<PowerClockButton>();
            return _clock;
        }

        private static string Loc(string key, string fallback)
        {
            try
            {
                string text = LM.Get(key);
                if (!string.IsNullOrEmpty(text) && text != key)
                {
                    return text;
                }
            }
            catch (Exception)
            {
                // ローカライズ未初期化時はフォールバック
            }
            return fallback;
        }
    }
}
