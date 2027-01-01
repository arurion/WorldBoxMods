using System;
using UnityEngine;
using UnityEngine.UI;

namespace SpeedControl
{
    /// <summary>
    /// 「制限を解除」をONにしたときの警告ダイアログ。
    ///
    /// 見た目は本体の取り返しのつかない操作の確認
    /// （セーブ削除確認 windows/save_delete_confirm）に合わせる。
    /// 実測した構成:
    /// - 説明文: 橙色 (1, 0.607, 0.110)、12pt、中央、幅206
    /// - 警告文: 赤色 (0.943, 0.218, 0.287)、12pt、中央、幅206
    /// - ボタン: 90x25.3、実行側は赤・キャンセル側は灰色、
    ///   白文字（実行10pt / キャンセル12pt）、アイコン付き
    /// ボタンとアイコンのスプライトは本体プレハブから直接借りる
    /// （プレハブ自体は表示せず、スプライト参照だけ読む）。
    /// 借りられなかった場合は公式の special_buttonRed / Gray へ倒す。
    ///
    /// 表示方式は ScrollWindow の重ね表示ではなく、設定画面を
    /// 開いたまま上に重ねるオーバーレイにする。設定画面
    /// (ModConfigureWindow) は無効化されると内部状態 (_config) を
    /// 捨てるため、警告ウィンドウを重ねて戻ると再有効化時に
    /// NullReferenceException で中身が空になる (2027-01-01 実機)。
    /// 枠は本体の空ウィンドウ (windows/empty) を借りるが、
    /// ScrollWindow としての挙動（履歴・右クリック戻り・
    /// スクロール）は止め、ただの見た目として使う。
    /// </summary>
    internal sealed class UnlockConfirmOverlay : MonoBehaviour
    {
        private static UnlockConfirmOverlay _instance;
        private GameObject _root;
        private ScrollWindow _underlying;
        private bool _underlyingHistoryWasEnabled;
        private bool _resolved;

        public static bool IsOpen =>
            _instance != null && _instance._root != null &&
            _instance._root.activeSelf;

        public static bool Show()
        {
            try
            {
                if (_instance == null)
                {
                    var host = new GameObject("SpeedControlUnlockConfirm");
                    _instance = host.AddComponent<UnlockConfirmOverlay>();
                    if (!_instance.Build())
                    {
                        Destroy(host);
                        _instance = null;
                        return false;
                    }
                }
                _instance._resolved = false;
                _instance._underlying = ScrollWindow.getCurrentWindow();
                _instance._underlyingHistoryWasEnabled =
                    _instance._underlying != null &&
                    _instance._underlying.historyActionEnabled;
                if (_instance._underlying != null)
                {
                    // 右クリック戻りで下の設定画面が閉じないようにする
                    _instance._underlying.historyActionEnabled = false;
                }
                _instance._root.transform.SetAsLastSibling();
                _instance._root.SetActive(true);
                return true;
            }
            catch (Exception e)
            {
                Main.LogError("SpeedControl unlock confirm failed: " + e);
                return false;
            }
        }

        private bool Build()
        {
            if (CanvasMain.instance == null ||
                CanvasMain.instance.canvas_windows == null)
            {
                return false;
            }
            ScrollWindow prefab =
                Resources.Load<ScrollWindow>("windows/empty");
            if (prefab == null)
            {
                return false;
            }

            // 暗転背景（下の画面へのクリックもここで止める）。
            // transformWindows は画面全体ではないため、
            // canvas_windows 直下に置いて全体を覆う
            _root = new GameObject("SpeedControlUnlockOverlay");
            _root.transform.SetParent(
                CanvasMain.instance.canvas_windows.transform, false);
            RectTransform rootRect = _root.AddComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;
            Image dim = _root.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.55f);
            dim.raycastTarget = true;

            // 本体の空ウィンドウを枠として借りる
            ScrollWindow panel = Instantiate(prefab, _root.transform);
            panel.name = "SpeedControlUnlockPanel";
            panel.historyActionEnabled = false;
            panel.enabled = false;
            RectTransform panelRect =
                panel.GetComponent<RectTransform>();
            if (panelRect != null)
            {
                panelRect.anchorMin = new Vector2(0.5f, 0.5f);
                panelRect.anchorMax = new Vector2(0.5f, 0.5f);
                panelRect.pivot = new Vector2(0.5f, 0.5f);
                panelRect.anchoredPosition = Vector2.zero;
            }
            CanvasGroup group = panel.GetComponent<CanvasGroup>();
            if (group != null)
            {
                group.alpha = 1f;
                group.interactable = true;
                group.blocksRaycasts = true;
            }

            // タイトル
            if (panel.titleText != null)
            {
                LocalizedText title =
                    panel.titleText.GetComponent<LocalizedText>();
                if (title != null)
                {
                    title.setKeyAndUpdate(
                        "speedcontrol_unlock_confirm_title");
                }
            }

            // 戻るタブ・スクロールバー・タブ列は出さない
            // （windows/empty プレハブの部品名で特定する）
            foreach (Transform t in
                panel.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "BackButtonContainer" ||
                    t.name == "Scrollbar Vertical Mask" ||
                    t.name == "Scrollbar Horizontal" ||
                    t.name == "Tabs" || t.name == "Tabs Right" ||
                    t.name == "Scrollgradient")
                {
                    t.gameObject.SetActive(false);
                }
            }
            if (panel.scrollRect != null)
            {
                panel.scrollRect.enabled = false;
                if (panel.scrollRect.verticalScrollbar != null)
                {
                    panel.scrollRect.verticalScrollbar.gameObject
                        .SetActive(false);
                }
            }
            if (panel.scrollingGradient != null)
            {
                panel.scrollingGradient.gameObject.SetActive(false);
            }

            // 既存ボタン（閉じる×など）は本体の遷移に繋がっている
            // 可能性があるため全て切り離し、閉じるボタンだけ
            // キャンセルとして繋ぎ直す
            foreach (Button button in
                panel.GetComponentsInChildren<Button>(true))
            {
                button.onClick.RemoveAllListeners();
                if (button.name.IndexOf("close",
                        StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    button.onClick.AddListener(Cancel);
                }
                else
                {
                    button.interactable = false;
                }
            }

            Transform content = panel.transform
                .Find("Background/Scroll View/Viewport/Content");
            if (content == null)
            {
                content = panel.transform;
            }
            // WindowCreator.CreateEmptyWindow と同じ寸法調整
            Transform scrollView = panel.transform
                .Find("Background/Scroll View");
            if (scrollView != null)
            {
                scrollView.gameObject.SetActive(true);
                RectTransform viewRect =
                    scrollView.GetComponent<RectTransform>();
                viewRect.sizeDelta = new Vector2(232f, 270f);
                scrollView.localPosition = new Vector3(0f, -6f);
                Transform viewport = scrollView.Find("Viewport");
                if (viewport != null)
                {
                    viewport.GetComponent<RectTransform>().sizeDelta =
                        new Vector2(30f, 0f);
                    viewport.localPosition = new Vector3(-131f, 135f);
                }
            }

            Sprite confirmSprite = VanillaSprite("DELETE", null) ??
                SafeSprite("ui/special/special_buttonRed");
            Sprite cancelSprite = VanillaSprite("CANCEL", null) ??
                SafeSprite("ui/special/special_buttonGray");
            Sprite confirmIcon = VanillaSprite("DELETE", "Icon");
            Sprite cancelIcon = VanillaSprite("CANCEL", "Icon");

            // 説明文（橙）と警告文（赤）。本体の削除確認と同じ色・大きさ
            MakeText(content, "Description",
                "speedcontrol_unlock_confirm_description",
                new Color(1f, 0.60730225f, 0.1102941f), 12, -22f, 30f);
            MakeText(content, "Warning",
                "speedcontrol_unlock_confirm_warning",
                new Color(0.9433962f, 0.21804914f, 0.28670585f),
                12, -108f, 124f);

            // ボタン行: 実行（赤）/ キャンセル（灰色）。
            // 本体は各90x25.3だが、長文言語で文字が極端に
            // 縮まないよう100幅・中心±55に広げる
            MakeButton(content, "Confirm", confirmSprite, confirmIcon,
                "speedcontrol_unlock_confirm_button", 10, -55f, Confirm);
            MakeButton(content, "Cancel", cancelSprite, cancelIcon,
                "window_cancel", 12, 55f, Cancel);

            _root.SetActive(false);
            return true;
        }

        private void Update()
        {
            if (!IsOpen || _resolved)
            {
                return;
            }
            // Esc 等で下の画面が閉じられたらキャンセル扱いにする
            // （閉じた時点で設定が保存されてしまうため、OFFへ戻す）
            if (_underlying != null &&
                ScrollWindow.getCurrentWindow() != _underlying)
            {
                Cancel();
            }
        }

        private void Confirm()
        {
            if (_resolved)
            {
                return;
            }
            _resolved = true;
            Hide();
            UnlockGuard.OnConfirmed();
        }

        private void Cancel()
        {
            if (_resolved)
            {
                return;
            }
            _resolved = true;
            Hide();
            UnlockGuard.OnCancelled();
        }

        private void Hide()
        {
            if (_underlying != null)
            {
                _underlying.historyActionEnabled =
                    _underlyingHistoryWasEnabled;
                _underlying = null;
            }
            if (_root != null)
            {
                _root.SetActive(false);
            }
        }

        private static void MakeText(Transform parent, string name,
            string localeKey, Color color, int fontSize, float y,
            float height)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            Text text = obj.AddComponent<Text>();
            text.alignment = TextAnchor.MiddleCenter;
            text.fontSize = fontSize;
            text.color = color;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            ApplyFont(text);
            // LocalizedText は本体側で RTL 整形（getRTLText）を
            // 行うため、ar/fa/he でも語順は崩れない
            LocalizedText localized = obj.AddComponent<LocalizedText>();
            // 直代入だと Awake 時点では key が空のままになるため、
            // 確実に反映される setKeyAndUpdate を使う
            localized.setKeyAndUpdate(localeKey);
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, y);
            rect.sizeDelta = new Vector2(206f, height);
        }

        private static void MakeButton(Transform parent, string name,
            Sprite sprite, Sprite icon, string localeKey, int fontSize,
            float x, UnityEngine.Events.UnityAction onClick)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            Image image = obj.AddComponent<Image>();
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
            button.onClick.AddListener(onClick);
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x, -188f);
            rect.sizeDelta = new Vector2(100f, 25.3f);

            if (icon != null)
            {
                var iconObj = new GameObject("Icon");
                iconObj.transform.SetParent(obj.transform, false);
                Image iconImage = iconObj.AddComponent<Image>();
                iconImage.sprite = icon;
                iconImage.raycastTarget = false;
                iconImage.preserveAspect = true;
                RectTransform iconRect =
                    iconObj.GetComponent<RectTransform>();
                iconRect.anchorMin = new Vector2(0.5f, 0.5f);
                iconRect.anchorMax = new Vector2(0.5f, 0.5f);
                iconRect.pivot = new Vector2(0.5f, 0.5f);
                iconRect.anchoredPosition = new Vector2(-32.6f, 0f);
                iconRect.sizeDelta = new Vector2(20f, 20f);
            }

            var labelObj = new GameObject("Text");
            labelObj.transform.SetParent(obj.transform, false);
            Text text = labelObj.AddComponent<Text>();
            text.alignment = TextAnchor.MiddleCenter;
            text.fontSize = fontSize;
            text.color = Color.white;
            text.raycastTarget = false;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 6;
            text.resizeTextMaxSize = fontSize;
            ApplyFont(text);
            // RTL 整形は LocalizedText 本体側が行う（上記と同じ）
            LocalizedText localized = labelObj.AddComponent<LocalizedText>();
            localized.setKeyAndUpdate(localeKey);
            RectTransform labelRect = labelObj.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(icon != null ? 14f : 2f, 0f);
            labelRect.offsetMax = new Vector2(-2f, 0f);
        }

        /// <summary>
        /// 本体のセーブ削除確認プレハブから、ボタン／アイコンの
        /// スプライトだけを借りる。プレハブは表示も生成もしない。
        /// </summary>
        private static Sprite VanillaSprite(string buttonName,
            string childName)
        {
            try
            {
                ScrollWindow prefab = Resources.Load<ScrollWindow>(
                    "windows/save_delete_confirm");
                if (prefab == null)
                {
                    return null;
                }
                Transform[] all =
                    prefab.GetComponentsInChildren<Transform>(true);
                foreach (Transform t in all)
                {
                    if (t.name != buttonName)
                    {
                        continue;
                    }
                    Transform target = childName == null
                        ? t
                        : t.Find(childName);
                    Image image = target != null
                        ? target.GetComponent<Image>()
                        : null;
                    return image != null ? image.sprite : null;
                }
            }
            catch (Exception)
            {
            }
            return null;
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
                if (LocalizedTextManager.current_font != null)
                {
                    text.font = LocalizedTextManager.current_font;
                }
            }
            catch (Exception)
            {
            }
        }
    }

    /// <summary>
    /// 「制限を解除」の確認状態。設定をOFF→ONにした直後は
    /// 警告ダイアログで確認するまで制限を外さない。
    /// 起動時点で既にONだった場合は、前回確認済みとして扱う
    /// （起動のたびに警告を出さない）。
    /// キャンセル（閉じる操作含む）では設定をOFFへ戻す。
    /// </summary>
    internal static class UnlockGuard
    {
        private static bool _initialized;
        private static bool _confirmed;
        private static bool _dialogOpen;

        public static bool EffectiveUnlock =>
            SpeedControlConfig.UnlockLimits && _confirmed;

        public static bool DialogOpen => _dialogOpen;

        public static void Check()
        {
            if (Main.Instance == null)
            {
                return;
            }
            bool raw = SpeedControlConfig.UnlockLimits;
            if (!_initialized)
            {
                _initialized = true;
                _confirmed = raw;
                return;
            }
            if (!raw)
            {
                _confirmed = false;
                return;
            }
            if (_confirmed || _dialogOpen)
            {
                return;
            }
            _dialogOpen = true;
            if (!UnlockConfirmOverlay.Show())
            {
                // 警告を出せない場合はONのままにせず戻す
                _dialogOpen = false;
                SpeedControlConfig.SetUnlockLimits(false);
                RefreshConfigSwitch();
            }
        }

        public static void OnConfirmed()
        {
            _dialogOpen = false;
            _confirmed = true;
            CustomSpeeds.ForceRefresh();
        }

        public static void OnCancelled()
        {
            _dialogOpen = false;
            _confirmed = false;
            SpeedControlConfig.SetUnlockLimits(false);
            RefreshConfigSwitch();
            CustomSpeeds.ForceRefresh();
        }

        /// <summary>
        /// キャンセル後、設定画面のスイッチ表示がONのまま残らない
        /// よう実値（OFF）に合わせて描き直す。設定画面は開いた
        /// ままなので再構築されないため。
        /// </summary>
        private static void RefreshConfigSwitch()
        {
            try
            {
                var switches = UnityEngine.Object
                    .FindObjectsOfType<
                        NeoModLoader.General.UI.Prefabs.SwitchButton>();
                foreach (var sw in switches)
                {
                    if (sw.tip_button != null &&
                        sw.tip_button.textOnClick ==
                            "speedcontrol_unlock_limits")
                    {
                        sw.Setup(false, () =>
                        {
                            SpeedControlConfig.SetUnlockLimits(
                                !SpeedControlConfig.UnlockLimits);
                        });
                    }
                }
            }
            catch (Exception)
            {
            }
        }
    }
}
