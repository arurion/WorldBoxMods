using System;
using NeoModLoader.General;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SpeedControl
{
    /// <summary>
    /// 1刻み調整用の速度段。速度サイクルのリストには入れず、
    /// Ctrl+ホイールとポップアップの − / ＋・スライダーで倍率を
    /// 直接変える。刻みは x1 未満が0.1、1〜20が1、20超〜40が5、
    /// 40超〜100が10で、上限は x100。x100 超はカスタム速度枠の担当。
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

        private static WorldTimeScaleAsset _asset;
        private static double _value = 1;
        private static bool _pauseLinked;

        public static WorldTimeScaleAsset AssetOrNull => _asset;

        public static bool PauseLinked => _pauseLinked && Config.paused;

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
            return asset.ticks == 0 ? 0 : (double)asset.multiplier * asset.ticks;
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
            double next = direction > 0 ? NextUp(current) : NextDown(current);
            if (next <= 0)
            {
                SetValue(MinValue);
                Config.paused = true;
                _pauseLinked = true;
                return;
            }
            SetValue(next);
        }

        private static double NextUp(double current)
        {
            if (current < 1)
            {
                return Math.Round((current + 0.1) * 10) / 10;
            }
            if (current < 20)
            {
                return Math.Floor(current) + 1;
            }
            if (current < 40)
            {
                return Math.Floor(current / 5) * 5 + 5;
            }
            if (current < MaxValue)
            {
                return Math.Min(MaxValue, Math.Floor(current / 10) * 10 + 10);
            }
            return current;
        }

        private static double NextDown(double current)
        {
            if (current <= 1)
            {
                return Math.Round((current - 0.1) * 10) / 10;
            }
            if (current <= 20)
            {
                return Math.Ceiling(current) - 1;
            }
            if (current <= 40)
            {
                return Math.Ceiling(current / 5) * 5 - 5;
            }
            return Math.Ceiling(current / 10) * 10 - 10;
        }

        public static void SetValue(double value)
        {
            if (value <= 0)
            {
                SetValue(MinValue);
                Config.paused = true;
                _pauseLinked = true;
                return;
            }
            if (_pauseLinked)
            {
                Config.paused = false;
                _pauseLinked = false;
            }
            value = Math.Max(MinValue, Math.Min(MaxValue, value));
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
            CustomSpeeds.ConfigureAsset(_asset, _value,
                SpeedControlConfig.RenderSkip);
            UpdateLabel();
            if (Config.time_scale_asset != _asset)
            {
                Config.setWorldSpeed(_asset);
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
            }
        }
    }

    internal sealed class RepeatButton : MonoBehaviour,
        IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public int Direction;
        private float _heldSince = -1f;
        private float _nextRepeat;

        public void OnPointerDown(PointerEventData eventData)
        {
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
            FineSpeed.Step(Direction);
            _nextRepeat = Time.unscaledTime + 0.08f;
        }
    }

    internal sealed class ClockRightClick : MonoBehaviour, IPointerClickHandler
    {
        public SpeedPopupOverlay Overlay;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Right &&
                Overlay != null)
            {
                Overlay.Toggle();
            }
        }
    }


    /// <summary>
    /// 時計ボタンの右クリックで開く公式風の速度調整ポップアップ。
    /// 常時表示はしない。canvas_ui（時計ボタンと同じHUDレイヤー）に
    /// 置くため、ScrollWindow と違って開いている間もシミュレーション
    /// が止まらない。開閉は本体の UiMover（0.35秒）を使う。
    /// ピン留めしない限り、パネル外クリック・別タブ移動・
    /// ウィンドウ表示で閉じる。
    /// </summary>
    internal sealed class SpeedPopupOverlay : MonoBehaviour
    {
        private const float PopupWidth = 124f;
        private const float PopupHeight = 48f;

        private static SpeedPopupOverlay _instance;

        private GameObject _popup;
        private RectTransform _popupRect;
        private UiMover _mover;
        private Text _title;
        private Text _valueLabel;
        private Text _pinLabel;
        private Slider _slider;
        private bool _syncingSlider;
        private bool _open;
        private bool _pinned;
        private int _generation;
        private PowerClockButton _clock;
        private float _nextClockSearch;

        public static bool ToggleFromOutside()
        {
            if (_instance == null)
            {
                return false;
            }
            _instance.Toggle();
            return _instance._open;
        }

        public static bool IsOpenFromOutside()
        {
            return _instance != null && _instance._open;
        }

        public static string DebugStateFromOutside()
        {
            if (_instance == null)
            {
                return "no instance";
            }
            SpeedPopupOverlay o = _instance;
            string popup = o._popup == null
                ? "null"
                : o._popup.transform.localPosition.ToString() +
                  " anchored=" + o._popupRect.anchoredPosition +
                  " active=" + o._popup.activeInHierarchy;
            string clock = "null";
            if (o._clock != null)
            {
                RectTransform r = o._clock.GetComponent<RectTransform>();
                var corners = new Vector3[4];
                r.GetWorldCorners(corners);
                clock = o._clock.gameObject.name +
                        " local=" + o._clock.transform.localPosition +
                        " worldTop=" + ((corners[1] + corners[2]) / 2f) +
                        " rect=" + r.rect;
            }
            string parent = "null";
            if (o._popup != null && o._popup.transform.parent != null)
            {
                RectTransform pr = o._popup.transform.parent as RectTransform;
                parent = o._popup.transform.parent.name +
                         " rect=" + (pr == null ? "?" : pr.rect.ToString()) +
                         " scale=" + o._popup.transform.parent.localScale;
            }
            return "popup[" + popup + "] clock[" + clock +
                   "] parent[" + parent + "]";
        }

        private void Awake()
        {
            _instance = this;
        }

        public void Toggle()
        {
            if (_open)
            {
                Close();
            }
            else
            {
                Open();
            }
        }

        private void Open()
        {
            if (!SpeedControlConfig.Enabled || !EnsurePopup() ||
                EnsureClock() == null)
            {
                return;
            }
            _open = true;
            _generation++;
            _popup.SetActive(true);
            UpdateFollowPosition();
            _popup.transform.localPosition = _mover.hidePos;
            _mover.setVisible(true);
        }

        private void Close()
        {
            if (!_open)
            {
                return;
            }
            _open = false;
            int generation = ++_generation;
            if (_popup == null)
            {
                return;
            }
            _mover.setVisible(false, false, () =>
            {
                if (generation == _generation && _popup != null)
                {
                    _popup.SetActive(false);
                }
            });
        }

        private bool EnsurePopup()
        {
            if (_popup != null)
            {
                return true;
            }
            if (CanvasMain.instance == null ||
                CanvasMain.instance.canvas_ui == null)
            {
                return false;
            }
            try
            {
                Build(CanvasMain.instance.canvas_ui.transform);
                return _popup != null;
            }
            catch (Exception e)
            {
                Main.LogError("Failed to build SpeedControl popup: " + e);
                return false;
            }
        }

        private void Build(Transform parent)
        {
            _popup = new GameObject("SpeedControlPopupRoot");
            _popup.transform.SetParent(parent, false);
            Image background = _popup.AddComponent<Image>();
            Sprite sliced = SafeSprite("ui/windowInnerSliced");
            if (sliced != null)
            {
                background.sprite = sliced;
                background.type = Image.Type.Sliced;
            }
            background.color = new Color(0.188f, 0.196f, 0.169f, 0.97f);
            _popupRect = _popup.GetComponent<RectTransform>();
            _popupRect.anchorMin = new Vector2(0.5f, 0.5f);
            _popupRect.anchorMax = new Vector2(0.5f, 0.5f);
            _popupRect.pivot = new Vector2(0.5f, 0f);
            _popupRect.sizeDelta = new Vector2(PopupWidth, PopupHeight);

            _title = MakeText(_popup.transform, "SpeedControlPopupTitle",
                new Vector2(-PopupWidth / 2 + 6f, PopupHeight - 18f),
                new Vector2(36f, 14f), TextAnchor.MiddleLeft, 8,
                new Color(1f, 0.608f, 0.11f, 1f));
            _valueLabel = MakeText(_popup.transform, "SpeedControlPopupValue",
                new Vector2(-20f, PopupHeight - 19f),
                new Vector2(38f, 15f), TextAnchor.MiddleRight, 9,
                new Color(1f, 0.737f, 0.4f, 1f));
            MakePinButton();
            MakeStepButton("SpeedControlMinusButton", "−", -1,
                new Vector2(-PopupWidth / 2 + 5f, 6f));
            MakeStepButton("SpeedControlPlusButton", "＋", 1,
                new Vector2(PopupWidth / 2 - 21f, 6f));
            MakeSlider();

            _mover = _popup.AddComponent<UiMover>();
            _mover.initInitPos = false;
            _mover.initPos = Vector3.zero;
            _mover.hidePos = new Vector3(0f, -12f, 0f);
            _mover.visible = false;
            _mover.onVisible = false;
            _popup.transform.localPosition = _mover.hidePos;
            _popup.SetActive(false);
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

        private Text MakeText(Transform parent, string name, Vector2 position,
            Vector2 size, TextAnchor alignment, int fontSize, Color color)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            Text text = obj.AddComponent<Text>();
            text.alignment = alignment;
            text.fontSize = fontSize;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 4;
            text.resizeTextMaxSize = fontSize;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.color = color;
            text.raycastTarget = false;
            ApplyFont(text);
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0f, 0f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return text;
        }

        private void MakePinButton()
        {
            var obj = new GameObject("SpeedControlPinButton");
            obj.transform.SetParent(_popup.transform, false);
            Image image = obj.AddComponent<Image>();
            image.color = new Color(0.13f, 0.14f, 0.11f, 1f);
            Button button = obj.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() =>
            {
                _pinned = !_pinned;
                UpdatePinLabel();
            });
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0f, 0f);
            rect.anchoredPosition =
                new Vector2(PopupWidth / 2 - 40f, PopupHeight - 18f);
            rect.sizeDelta = new Vector2(34f, 13f);
            _pinLabel = MakeText(obj.transform, "SpeedControlPinLabel",
                Vector2.zero, new Vector2(34f, 13f),
                TextAnchor.MiddleCenter, 7, Color.white);
            FixButtonLabel(_pinLabel);
            UpdatePinLabel();
        }

        private void UpdatePinLabel()
        {
            if (_pinLabel == null)
            {
                return;
            }
            string pin = Loc("speedcontrol_popup_pin", "Pin");
            _pinLabel.text = _pinned ? "● " + pin : "○ " + pin;
            _pinLabel.color = _pinned
                ? new Color(1f, 0.737f, 0.4f, 1f)
                : Color.white;
        }

        private void MakeStepButton(string name, string label, int direction,
            Vector2 position)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(_popup.transform, false);
            Image image = obj.AddComponent<Image>();
            image.color = new Color(0.13f, 0.14f, 0.11f, 1f);
            Button button = obj.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(0.28f, 0.3f, 0.24f, 1f);
            colors.pressedColor = new Color(0.45f, 0.36f, 0.18f, 1f);
            button.colors = colors;
            RepeatButton repeat = obj.AddComponent<RepeatButton>();
            repeat.Direction = direction;
            button.onClick.AddListener(() => FineSpeed.Step(direction));
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0f, 0f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(16f, 20f);
            Text text = MakeText(obj.transform, name + "Label",
                Vector2.zero, new Vector2(16f, 20f),
                TextAnchor.MiddleCenter, 10, Color.white);
            FixButtonLabel(text);
            text.text = label;
        }

        private static void FixButtonLabel(Text text)
        {
            RectTransform rect = text.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            rect.anchoredPosition = Vector2.zero;
        }

        private void MakeSlider()
        {
            var obj = new GameObject("SpeedControlSlider");
            obj.transform.SetParent(_popup.transform, false);
            _slider = obj.AddComponent<Slider>();
            _slider.minValue = 0f;
            _slider.maxValue = 100f;
            _slider.wholeNumbers = true;
            _slider.navigation = new Navigation { mode = Navigation.Mode.None };
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0f, 0f);
            rect.anchoredPosition = new Vector2(-PopupWidth / 2 + 25f, 6f);
            rect.sizeDelta = new Vector2(PopupWidth - 50f, 20f);

            var backgroundObj = new GameObject("Background");
            backgroundObj.transform.SetParent(obj.transform, false);
            Image background = backgroundObj.AddComponent<Image>();
            background.color = new Color(0.13f, 0.14f, 0.11f, 1f);
            RectTransform bgRect = backgroundObj.GetComponent<RectTransform>();
            bgRect.anchorMin = new Vector2(0f, 0.5f);
            bgRect.anchorMax = new Vector2(1f, 0.5f);
            bgRect.pivot = new Vector2(0.5f, 0.5f);
            bgRect.anchoredPosition = Vector2.zero;
            bgRect.sizeDelta = new Vector2(0f, 6f);

            var fillAreaObj = new GameObject("Fill Area");
            fillAreaObj.transform.SetParent(obj.transform, false);
            RectTransform fillAreaRect =
                fillAreaObj.AddComponent<RectTransform>();
            fillAreaRect.anchorMin = new Vector2(0f, 0.5f);
            fillAreaRect.anchorMax = new Vector2(1f, 0.5f);
            fillAreaRect.pivot = new Vector2(0.5f, 0.5f);
            fillAreaRect.anchoredPosition = Vector2.zero;
            fillAreaRect.sizeDelta = new Vector2(-12f, 6f);

            var fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(fillAreaObj.transform, false);
            Image fill = fillObj.AddComponent<Image>();
            fill.color = new Color(1f, 0.608f, 0.11f, 1f);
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
            handleAreaRect.offsetMin = new Vector2(4f, 6f);
            handleAreaRect.offsetMax = new Vector2(-4f, -6f);

            var handleObj = new GameObject("Handle");
            handleObj.transform.SetParent(handleAreaObj.transform, false);
            Image handle = handleObj.AddComponent<Image>();
            handle.color = new Color(0.92f, 0.9f, 0.82f, 1f);
            RectTransform handleRect = handleObj.GetComponent<RectTransform>();
            handleRect.sizeDelta = new Vector2(8f, 0f);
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
            FineSpeed.SetValue(value);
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

        private void Update()
        {
            try
            {
                UpdateInternal();
            }
            catch (Exception)
            {
            }
        }

        private void UpdateInternal()
        {
            PowerClockButton clock = EnsureClock();
            if (clock != null)
            {
                ClockRightClick handler =
                    clock.GetComponent<ClockRightClick>();
                if (handler == null)
                {
                    handler = clock.gameObject.AddComponent<ClockRightClick>();
                }
                handler.Overlay = this;
            }

            if (!_open || _popup == null)
            {
                return;
            }
            if (!SpeedControlConfig.Enabled ||
                ScrollWindow.isWindowActive() ||
                clock == null || !clock.gameObject.activeInHierarchy)
            {
                Close();
                return;
            }
            if (!_pinned && Input.GetMouseButtonDown(0) &&
                !PointerOver(_popupRect) &&
                !PointerOver(clock.GetComponent<RectTransform>()))
            {
                Close();
                return;
            }

            UpdateFollowPosition();
            ApplyFont(_title);
            ApplyFont(_valueLabel);
            ApplyFont(_pinLabel);
            _title.text = Loc("speedcontrol_panel_title", "Speed");
            UpdatePinLabel();
            double current = FineSpeed.CurrentEffective();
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

        private bool PointerOver(RectTransform rect)
        {
            if (rect == null)
            {
                return false;
            }
            Camera camera = CanvasMain.instance != null &&
                            CanvasMain.instance.canvas_ui != null
                ? CanvasMain.instance.canvas_ui.worldCamera
                : null;
            return RectTransformUtility.RectangleContainsScreenPoint(
                rect, Input.mousePosition, camera);
        }

        private void UpdateFollowPosition()
        {
            if (_popup == null)
            {
                return;
            }
            // 時計ボタンは下部バーの左端にある。Canvas同士の座標系が
            // 一致せず時計の world 座標から正確に変換できないため、
            // canvas_ui の左下基準でバーの真上に固定配置する。
            // バーの高さは実画面で約90単位 (1920x1200・125%で実測)。
            RectTransform parentRect = _popup.transform.parent as RectTransform;
            float width = parentRect != null ? parentRect.rect.width : 824f;
            float height = parentRect != null ? parentRect.rect.height : 500f;
            Vector3 shown = new Vector3(
                -width / 2f + PopupWidth / 2f + 4f,
                -height / 2f + 94f,
                0f);
            _mover.initPos = shown;
            _mover.hidePos = shown + new Vector3(0f, -12f, 0f);
            if (_open && _mover.onVisible &&
                Vector3.Distance(_popup.transform.localPosition, shown) > 24f)
            {
                _popup.transform.localPosition = shown;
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
            }
            return fallback;
        }
    }
}
