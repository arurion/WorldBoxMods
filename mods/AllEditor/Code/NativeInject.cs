using System;
using System.Collections.Generic;
using System.Globalization;
using HarmonyLib;
using NeoModLoader.General.UI.Prefabs;
using UnityEngine;
using UnityEngine.UI;

namespace AllEditor
{
    /// <summary>
    /// 本体色の行ボタン（全幅の赤い SimpleButton の代替）。
    /// 行自体がボタンで、背景は KeyValueField 系の暗色、テキストは左寄せ。
    /// 独自ウィンドウ（EditorWindow）とネイティブパネルで共用する。
    /// 寸法は呼び出し側が明示 sizeDelta で決め切り、伸縮させない前提。
    /// </summary>
    internal static class EditorRowButton
    {
        internal static readonly Color RowEven = Toolbox.makeColor("#30322B");
        internal static readonly Color RowOddSolid = Toolbox.makeColor("#272A22");
        internal static readonly Color LabelColor = new Color(0.678f, 0.678f, 0.678f, 1f);
        internal static readonly Color ValueColor = new Color(1f, 0.737f, 0.4f, 1f);

        internal static GameObject Create(string label, float width, float height,
            Color background, Color textColor, int fontSize, TextAnchor alignment,
            Action onClick)
        {
            var obj = new GameObject("AllEditorRowButton", typeof(Image), typeof(Button));
            obj.transform.localScale = Vector3.one;
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(width, height);

            Image image = obj.GetComponent<Image>();
            image.color = background;
            image.raycastTarget = true;

            Button button = obj.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.3f, 1.3f, 1.3f, 1f);
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = Color.gray;
            button.colors = colors;
            button.onClick.AddListener(() => onClick?.Invoke());

            var textObject = new GameObject("Text", typeof(Text));
            textObject.transform.SetParent(obj.transform, false);
            textObject.transform.localScale = Vector3.one;
            RectTransform textRect = textObject.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(4f, 0f);
            textRect.offsetMax = new Vector2(-2f, 0f);
            Text text = textObject.GetComponent<Text>();
            text.font = LocalizedTextManager.current_font;
            text.fontSize = fontSize;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 4;
            text.resizeTextMaxSize = fontSize;
            text.alignment = alignment;
            text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.color = textColor;
            text.text = label ?? "";
            text.raycastTarget = false;
            return obj;
        }
    }

    /// <summary>
    /// 本体ウィンドウへ直接差し込む編集パネル。
    /// Sandbox が亜種ウィンドウの遺伝子エディタや都市ウィンドウの資源欄へ
    /// 入力欄・ボタンを差し込む方式に倣い、各詳細ウィンドウの
    /// ステータス表示部（content_stats）の直後に AllEditor セクションを
    /// 挿入して、その場で数値・トグル・選択を編集できるようにする。
    /// ページ構築コードは独自ウィンドウと共通（IEditorUi）。
    ///
    /// 寸法の決め方（プレハブ実物 docs/prefab-structure.md 準拠）:
    /// 本体 Content の VLG は childControlWidth=0 で子の幅を設定しないため、
    /// パネル自身が本体セクションと同じ sizeDelta.x=210 を持つ。
    /// 内部は全階層 childControlWidth/Height=true に統一し、各行・各部品は
    /// LayoutElement の申告寸法と実寸（sizeDelta / SetSize）を一致させる。
    /// ContentSizeFitter は使わない（高さは VLG の preferred height で決まる）。
    /// 行の見た目は本体 KeyValueField（偶数行 #30322B・奇数行透明、
    /// 高さ13〜18・fontSize8・bestFit4-8、HLG padding L2 R2 spacing1）に合わせる。
    /// 赤い SimpleButton は ± 等の小物（14×14）だけに使う。
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    internal class NativePanel : MonoBehaviour, IEditorUi
    {
        internal const string PanelName = "AllEditorNativePanel";
        internal const float PanelWidth = 210f;

        private Transform _body;
        private Action<NativePanel> _build;
        private string _search = "";
        private bool _collapsed;
        private int _rowIndex;
        private Text _headerText;
        private Text _headerArrow;

        internal Action OnEdited;
        // 独自ウィンドウ内蔵用: ヘッダー無し・ページ遷移の差し替え
        internal bool HideHeader;
        internal Action<string, object> ShowPageOverride;
        // タブ追随用（NativeInject.RegisterToTab が設定する）
        internal WindowMetaTab TabTarget;
        internal WindowMetaTabButtonsContainer TabContainer;

        public string SearchText => _search;

        internal void Init(Action<NativePanel> build, bool startCollapsed = false)
        {
            _build = build;
            _collapsed = startCollapsed;

            RectTransform rect = GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0.5f);
            // Content は childControlWidth=0 なので幅は自前で持つ（本体セクションと同じ210）。
            // 高さは Content の childControlHeight=1 が preferred height で決める。
            rect.sizeDelta = new Vector2(PanelWidth, 0f);
            transform.localScale = Vector3.one;

            var layout = gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.spacing = 0f;
            layout.padding = new RectOffset(0, 0, 0, 0);

            // 背景はレイアウト対象外の全面ストレッチ子にする
            // （パネル根に Image を置くと preferred height 計算に sprite 寸法が混ざる）
            var bgObject = new GameObject("AllEditorNativeBackground",
                typeof(Image), typeof(LayoutElement));
            bgObject.transform.SetParent(transform, false);
            bgObject.transform.localScale = Vector3.one;
            RectTransform bgRect = bgObject.GetComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;
            bgObject.GetComponent<LayoutElement>().ignoreLayout = true;
            Image bg = bgObject.GetComponent<Image>();
            bg.sprite = LoadSprite("ui/special/windowInnerSliced");
            bg.type = Image.Type.Sliced;
            bg.color = new Color(1f, 1f, 1f, 0.55f);
            bg.raycastTarget = false;

            if (!HideHeader)
            {
                BuildHeader();
            }

            var bodyObject = new GameObject("AllEditorNativeBody", typeof(RectTransform));
            bodyObject.transform.SetParent(transform, false);
            bodyObject.transform.localScale = Vector3.one;
            bodyObject.GetComponent<RectTransform>().sizeDelta =
                new Vector2(PanelWidth, 0f);
            var bodyLayout = bodyObject.AddComponent<VerticalLayoutGroup>();
            bodyLayout.childControlWidth = true;
            bodyLayout.childControlHeight = true;
            bodyLayout.childForceExpandWidth = true;
            bodyLayout.childForceExpandHeight = false;
            bodyLayout.childAlignment = TextAnchor.UpperCenter;
            bodyLayout.spacing = 0f;
            bodyLayout.padding = new RectOffset(0, 0, 0, 0);
            _body = bodyObject.transform;
            _body.gameObject.SetActive(!_collapsed);
            RebuildHeaderOnly();
            Rebuild();
        }

        internal void SetBuild(Action<NativePanel> build)
        {
            _build = build;
            _search = "";
            Rebuild();
        }

        internal void ToggleCollapsed()
        {
            _collapsed = !_collapsed;
            if (_body != null)
            {
                _body.gameObject.SetActive(!_collapsed);
            }
            RebuildHeaderOnly();
            if (!_collapsed)
            {
                // 折りたたみ中は構築を遅延しているので展開時に組み立てる
                Rebuild();
            }
        }

        internal void Expand()
        {
            if (_collapsed)
            {
                ToggleCollapsed();
            }
        }

        private void BuildHeader()
        {
            Transform row = NewRow(transform, 18f, solid: true);
            row.gameObject.name = "AllEditorNativeHeader";
            // ヘッダー行全体をボタン化する（赤い小ボタンは使わない）
            Image rowImage = row.GetComponent<Image>();
            rowImage.raycastTarget = true;
            Button button = row.gameObject.AddComponent<Button>();
            button.targetGraphic = rowImage;
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.3f, 1.3f, 1.3f, 1f);
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            colors.selectedColor = Color.white;
            button.colors = colors;
            button.onClick.AddListener(ToggleCollapsed);

            var iconObject = new GameObject("Icon", typeof(Image));
            iconObject.transform.SetParent(row, false);
            iconObject.transform.localScale = Vector3.one;
            Image icon = iconObject.GetComponent<Image>();
            icon.sprite = EditorIcon.Get();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            iconObject.GetComponent<RectTransform>().sizeDelta = new Vector2(14f, 14f);
            SetLayout(iconObject, 14f, 14f);

            _headerText = CreateText(row, HeaderLabel(), 9, TextAnchor.MiddleLeft,
                Color.white);
            SetLayout(_headerText.gameObject, 0f, 18f, flexibleWidth: 1f);

            _headerArrow = CreateText(row, _collapsed ? "▶" : "▼", 8,
                TextAnchor.MiddleCenter, EditorRowButton.ValueColor);
            SetLayout(_headerArrow.gameObject, 14f, 18f);
        }

        private string HeaderLabel()
        {
            return Loc.Get("alleditor_edit", "AllEditorで編集");
        }

        private void RebuildHeaderOnly()
        {
            if (_headerArrow != null)
            {
                _headerArrow.text = _collapsed ? "▶" : "▼";
            }
            if (_headerText != null)
            {
                _headerText.text = HeaderLabel();
            }
        }

        public void Rebuild()
        {
            if (_body == null || _build == null)
            {
                return;
            }
            for (int i = _body.childCount - 1; i >= 0; i--)
            {
                Transform child = _body.GetChild(i);
                child.SetParent(null);
                Destroy(child.gameObject);
            }
            _rowIndex = 0;
            if (_collapsed)
            {
                return;
            }
            try
            {
                _build(this);
            }
            catch (Exception e)
            {
                AddLabel("Error: " + e.Message);
                Debug.LogWarning("[AllEditor] Native panel build failed: " + e);
            }
            if (gameObject.activeInHierarchy)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(GetComponent<RectTransform>());
            }
        }

        public void ShowPage(string page, object target = null)
        {
            if (ShowPageOverride != null)
            {
                ShowPageOverride(page, target);
                return;
            }
            // 一覧・選択系ページは独自ウィンドウ側で開く
            EditorWindow.OpenDirect(page, target);
        }

        internal void ResetSearch()
        {
            _search = "";
        }

        // ---- 行部品（本体 KeyValueField 風） ----

        /// <summary>
        /// 幅210・指定高さの行。親 VLG（childControlWidth/Height=true）が
        /// LayoutElement 申告どおりの実寸に置く。背景は偶数行 #30322B・奇数行透明。
        /// solid=true の行（ボタン行）は奇数行も暗色で塗る（hover 表示のため）。
        /// </summary>
        private Transform NewRow(Transform parent, float height, bool solid = false)
        {
            var row = new GameObject("AllEditorRow", typeof(RectTransform));
            row.transform.SetParent(parent, false);
            row.transform.localScale = Vector3.one;
            row.GetComponent<RectTransform>().sizeDelta = new Vector2(PanelWidth, height);
            var layout = row.AddComponent<HorizontalLayoutGroup>();
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.spacing = 1f;
            layout.padding = new RectOffset(2, 2, 0, 0);
            var element = row.AddComponent<LayoutElement>();
            element.preferredWidth = PanelWidth;
            element.minWidth = PanelWidth;
            element.preferredHeight = height;
            element.minHeight = height;
            var bg = row.AddComponent<Image>();
            bool even = _rowIndex++ % 2 == 0;
            bg.color = even
                ? EditorRowButton.RowEven
                : (solid ? EditorRowButton.RowOddSolid : new Color(0f, 0f, 0f, 0f));
            bg.raycastTarget = false;
            return row.transform;
        }

        private Transform NewBodyRow(float height, bool solid = false)
        {
            return NewRow(_body, height, solid);
        }

        private static Text CreateText(Transform parent, string value, int size,
            TextAnchor anchor, Color color)
        {
            var obj = new GameObject("Text", typeof(Text));
            obj.transform.SetParent(parent, false);
            obj.transform.localScale = Vector3.one;
            obj.GetComponent<RectTransform>().sizeDelta = new Vector2(100f, 16f);
            Text text = obj.GetComponent<Text>();
            text.font = LocalizedTextManager.current_font;
            text.fontSize = size;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 4;
            text.resizeTextMaxSize = size;
            text.alignment = anchor;
            text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.color = color;
            text.text = value ?? "";
            text.raycastTarget = false;
            return text;
        }

        /// <summary>
        /// LayoutElement 申告を実寸と一致させる。width=0 は可変幅ラベル用
        /// （flexibleWidth で残り幅を取る）。申告は Text/Image 自身の
        /// preferred 寸法より優先される（LayoutElement の priority が上）。
        /// </summary>
        private static void SetLayout(GameObject obj, float width, float height,
            float flexibleWidth = 0f)
        {
            var element = obj.GetComponent<LayoutElement>() ?? obj.AddComponent<LayoutElement>();
            if (width > 0f)
            {
                element.preferredWidth = width;
                element.minWidth = width;
            }
            else
            {
                element.preferredWidth = 10f;
                element.minWidth = 0f;
            }
            element.preferredHeight = height;
            element.minHeight = height;
            element.flexibleWidth = flexibleWidth;
            element.flexibleHeight = 0f;
        }

        public void AddHeader(string text)
        {
            Transform row = NewBodyRow(15f);
            Text label = CreateText(row, text, 9, TextAnchor.MiddleLeft, Color.white);
            label.fontStyle = FontStyle.Bold;
            SetLayout(label.gameObject, 0f, 15f, flexibleWidth: 1f);
        }

        public void AddLabel(string text)
        {
            Transform row = NewBodyRow(13f);
            Text label = CreateText(row, text, 8, TextAnchor.MiddleLeft,
                EditorRowButton.LabelColor);
            SetLayout(label.gameObject, 0f, 13f, flexibleWidth: 1f);
        }

        public void AddButton(string label, Action onClick)
        {
            // セクション見出し・アクションとも行自体をボタン化する
            // （全幅に伸ばした赤い SimpleButton は使わない）
            bool even = _rowIndex % 2 == 0;
            _rowIndex++;
            GameObject button = EditorRowButton.Create(label, PanelWidth, 15f,
                even ? EditorRowButton.RowEven : EditorRowButton.RowOddSolid,
                EditorRowButton.ValueColor, 8, TextAnchor.MiddleLeft, onClick);
            button.transform.SetParent(_body, false);
            SetLayout(button, PanelWidth, 15f);
        }

        public void AddNumberRow(string label, Func<float> get, Action<float> set,
            float step = 1f, float min = float.MinValue, float max = float.MaxValue)
        {
            Transform row = NewBodyRow(15f);
            Text text = CreateText(row, label, 8, TextAnchor.MiddleLeft,
                EditorRowButton.LabelColor);
            SetLayout(text.gameObject, 0f, 15f, flexibleWidth: 1f);

            Action<float> apply = null;
            var minus = APrefab<SimpleButton>.Instantiate(row);
            minus.transform.localScale = Vector3.one;
            minus.Setup(() => apply(get() - step), null, "-", new Vector2(14f, 14f));
            SetLayout(minus.gameObject, 14f, 14f);

            // TextInput は最終幅で SetSize し、レイアウトでも同寸に固定して伸縮させない
            // （伸縮すると内部アイコン・テキスト位置が追随しない）
            var input = APrefab<TextInput>.Instantiate(row);
            input.transform.localScale = Vector3.one;
            input.Setup(Format(get()), null);
            input.SetSize(new Vector2(52f, 14f));
            SetLayout(input.gameObject, 52f, 14f);

            var plus = APrefab<SimpleButton>.Instantiate(row);
            plus.transform.localScale = Vector3.one;
            plus.Setup(() => apply(get() + step), null, "+", new Vector2(14f, 14f));
            SetLayout(plus.gameObject, 14f, 14f);

            apply = value =>
            {
                float clamped = Mathf.Clamp(value, min, max);
                set(clamped);
                input.input.SetTextWithoutNotify(Format(get()));
                OnEdited?.Invoke();
            };

            input.input.onEndEdit.AddListener(value =>
            {
                if (float.TryParse(value, NumberStyles.Float,
                        CultureInfo.InvariantCulture, out float parsed))
                {
                    apply(parsed);
                }
                else
                {
                    input.input.SetTextWithoutNotify(Format(get()));
                }
            });
        }

        public void AddTextRow(string label, Func<string> get, Action<string> set)
        {
            Transform row = NewBodyRow(15f);
            Text text = CreateText(row, label, 8, TextAnchor.MiddleLeft,
                EditorRowButton.LabelColor);
            SetLayout(text.gameObject, 60f, 15f);
            var input = APrefab<TextInput>.Instantiate(row);
            input.transform.localScale = Vector3.one;
            input.Setup(get() ?? "", value =>
            {
                set(value ?? "");
                OnEdited?.Invoke();
            });
            input.SetSize(new Vector2(145f, 14f));
            SetLayout(input.gameObject, 145f, 14f);
        }

        public void AddToggleRow(string label, Func<bool> get, Action<bool> set)
        {
            Transform row = NewBodyRow(18f);
            Text text = CreateText(row, label, 8, TextAnchor.MiddleLeft,
                EditorRowButton.LabelColor);
            SetLayout(text.gameObject, 0f, 18f, flexibleWidth: 1f);
            var toggle = APrefab<NeoModLoader.General.UI.Prefabs.SwitchButton>.Instantiate(row);
            toggle.transform.localScale = Vector3.one;
            toggle.Setup(get(), () =>
            {
                set(!get());
                OnEdited?.Invoke();
            });
            // SwitchButton は実寸 50×18 のまま置く（圧縮すると内部が崩れる）
            toggle.GetComponent<RectTransform>().sizeDelta = new Vector2(50f, 18f);
            SetLayout(toggle.gameObject, 50f, 18f);
        }

        public void AddSearchRow(Action<string> onChanged)
        {
            Transform row = NewBodyRow(15f);
            Text text = CreateText(row, Loc.Get("alleditor_search", "検索"), 8,
                TextAnchor.MiddleLeft, EditorRowButton.LabelColor);
            SetLayout(text.gameObject, 32f, 15f);
            var input = APrefab<TextInput>.Instantiate(row);
            input.transform.localScale = Vector3.one;
            input.Setup(_search, null);
            input.SetSize(new Vector2(173f, 14f));
            SetLayout(input.gameObject, 173f, 14f);
            input.input.onValueChanged.AddListener(value =>
            {
                _search = value ?? "";
                onChanged?.Invoke(_search);
            });
        }

        public bool MatchesSearch(string name, string id)
        {
            if (string.IsNullOrEmpty(_search))
            {
                return true;
            }
            return (name != null && name.IndexOf(_search, StringComparison.OrdinalIgnoreCase) >= 0)
                || (id != null && id.IndexOf(_search, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private static string Format(float value)
        {
            return value.ToString("0.###", CultureInfo.InvariantCulture);
        }

        internal static Sprite LoadSprite(string path)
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
            }
            try
            {
                return Resources.Load<Sprite>(path);
            }
            catch (Exception)
            {
                return null;
            }
        }
    }

    /// <summary>
    /// 各本体ウィンドウへのパネル差し込み。
    /// 配置先はステータス表示部 content_stats の直後（亜種は遺伝子エディタ部
    /// content_gene_editor の直後を優先、世界法則はスクロール内容の末尾）。
    /// パネルは配置先セクションが属するタブの tab_elements へ登録し、
    /// タブ切替に追随して表示・非表示させる（他タブに残らない）。
    /// 都市は資源・食料欄にも Sandbox 方式の「+」ボタンを置く。
    /// </summary>
    internal static class NativeInject
    {
        private static readonly HashSet<string> UnitSections =
            new HashSet<string> { "current", "attributes" };

        internal static void Ensure(MonoBehaviour window, string kind)
        {
            try
            {
                if (window == null)
                {
                    return;
                }
                ScrollWindow scrollWindow = window.GetComponentInParent<ScrollWindow>();
                if (scrollWindow == null)
                {
                    return;
                }
                Action<NativePanel> build = panel => BuildFor(panel, window, kind);
                Transform parent;
                int siblingIndex;
                Transform anchor;
                bool hasAnchor = FindAnchor(scrollWindow, kind,
                    out parent, out siblingIndex, out anchor);

                NativePanel existing = FindPanel(scrollWindow);
                if (existing != null)
                {
                    existing.OnEdited = RefreshNative(window);
                    RegisterToTab(scrollWindow, existing, anchor);
                    existing.SetBuild(build);
                    if (kind == "city")
                    {
                        EnsureCityPlusButtons(scrollWindow, existing);
                    }
                    return;
                }

                if (!hasAnchor)
                {
                    return;
                }
                var panelObject = new GameObject(NativePanel.PanelName, typeof(RectTransform));
                panelObject.transform.SetParent(parent, false);
                panelObject.transform.localScale = Vector3.one;
                panelObject.transform.SetSiblingIndex(siblingIndex);
                var panel = panelObject.AddComponent<NativePanel>();
                panel.OnEdited = RefreshNative(window);
                panel.Init(build, startCollapsed: kind != "unit");
                RegisterToTab(scrollWindow, panel, anchor);
                if (kind == "city")
                {
                    EnsureCityPlusButtons(scrollWindow, panel);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AllEditor] Failed to inject native panel (" + kind + "): " + e);
            }
        }

        /// <summary>タブ列の編集ボタンからパネルの開閉を切り替える。無ければ false。</summary>
        internal static bool TogglePanel(MonoBehaviour window, string kind)
        {
            try
            {
                ScrollWindow scrollWindow = window != null
                    ? window.GetComponentInParent<ScrollWindow>() : null;
                NativePanel panel = scrollWindow != null ? FindPanel(scrollWindow) : null;
                if (panel == null)
                {
                    Ensure(window, kind);
                    panel = scrollWindow != null ? FindPanel(scrollWindow) : null;
                    if (panel == null)
                    {
                        return false;
                    }
                    ShowPanelTab(panel);
                    panel.Expand();
                    return true;
                }
                if (!panel.gameObject.activeInHierarchy)
                {
                    // 別タブ表示中で隠れている場合は、パネルのタブへ移って展開する
                    ShowPanelTab(panel);
                    panel.Expand();
                    return true;
                }
                panel.ToggleCollapsed();
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AllEditor] Failed to toggle native panel (" + kind + "): " + e);
                return false;
            }
        }

        private static void ShowPanelTab(NativePanel panel)
        {
            if (panel.TabContainer != null && panel.TabTarget != null
                && !panel.TabContainer.isActiveTab(panel.TabTarget))
            {
                panel.TabContainer.showTab(panel.TabTarget);
            }
            else if (!panel.gameObject.activeSelf)
            {
                panel.gameObject.SetActive(true);
            }
        }

        /// <summary>
        /// パネルを配置先セクション（anchor）が属するタブの tab_elements へ登録し、
        /// 現在のタブに合わせて表示状態を同期する。
        /// anchor が無い画面（世界法則）は content_main のタブ（Main）へ入れる。
        /// 登録後は本体のタブ切替（hideAllTabContent→選択タブの要素だけ有効化）が
        /// そのままパネルの表示制御になる。
        /// </summary>
        private static void RegisterToTab(ScrollWindow scrollWindow, NativePanel panel,
            Transform anchor)
        {
            try
            {
                WindowMetaTabButtonsContainer container = scrollWindow.tabs;
                if (container == null)
                {
                    return;
                }
                WindowMetaTab[] tabs =
                    container.GetComponentsInChildren<WindowMetaTab>(true);
                if (tabs.Length == 0)
                {
                    return;
                }
                WindowMetaTab target = null;
                if (anchor != null)
                {
                    foreach (WindowMetaTab tab in tabs)
                    {
                        if (tab.tab_elements != null
                            && tab.tab_elements.Contains(anchor))
                        {
                            target = tab;
                            break;
                        }
                    }
                }
                if (target == null)
                {
                    // 世界法則など: content_main を含むタブ（Main）を探す
                    foreach (WindowMetaTab tab in tabs)
                    {
                        if (tab.tab_elements == null)
                        {
                            continue;
                        }
                        foreach (Transform element in tab.tab_elements)
                        {
                            if (element != null && element.name == "content_main")
                            {
                                target = tab;
                                break;
                            }
                        }
                        if (target != null)
                        {
                            break;
                        }
                    }
                }
                if (target == null)
                {
                    target = container.tab_default;
                }
                if (target == null)
                {
                    foreach (WindowMetaTab tab in tabs)
                    {
                        if (tab.tab_elements != null && tab.tab_elements.Count > 0)
                        {
                            target = tab;
                            break;
                        }
                    }
                }
                if (target == null)
                {
                    return;
                }
                if (target.tab_elements == null)
                {
                    target.tab_elements = new List<Transform>();
                }
                // 再登録時は旧タブから外す（複数タブに残ると表示制御が競合する）
                foreach (WindowMetaTab tab in tabs)
                {
                    if (tab != target && tab.tab_elements != null)
                    {
                        tab.tab_elements.Remove(panel.transform);
                    }
                }
                if (!target.tab_elements.Contains(panel.transform))
                {
                    target.tab_elements.Add(panel.transform);
                }
                panel.TabTarget = target;
                panel.TabContainer = container;
                // 登録前にタブ切替が済んでいた場合に備え、現在のタブへ同期する
                WindowMetaTab active = container.getActiveTab();
                panel.gameObject.SetActive(active == target);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AllEditor] Failed to register panel to tab: " + e);
            }
        }

        private static NativePanel FindPanel(ScrollWindow scrollWindow)
        {
            Transform found = scrollWindow.transform.FindRecursive(NativePanel.PanelName);
            return found != null ? found.GetComponent<NativePanel>() : null;
        }

        private static Action RefreshNative(MonoBehaviour window)
        {
            return () =>
            {
                try
                {
                    StatsWindow statsWindow = window as StatsWindow
                        ?? window.GetComponentInParent<StatsWindow>();
                    if (statsWindow != null)
                    {
                        statsWindow.updateStats();
                    }
                }
                catch (Exception)
                {
                    // 本体表示の更新失敗で編集自体は止めない
                }
            };
        }

        private static bool FindAnchor(ScrollWindow scrollWindow, string kind,
            out Transform parent, out int siblingIndex, out Transform anchor)
        {
            parent = null;
            siblingIndex = 0;
            anchor = null;
            string[] anchorNames = kind == "subspecies"
                ? new[] { "content_gene_editor", "content_stats" }
                : new[] { "content_stats" };
            foreach (string anchorName in anchorNames)
            {
                Transform found = scrollWindow.transform.FindRecursive(anchorName);
                if (found != null && found.parent != null)
                {
                    anchor = found;
                    parent = found.parent;
                    siblingIndex = found.GetSiblingIndex() + 1;
                    return true;
                }
            }
            // 世界法則など content_stats が無い画面はスクロール内容の末尾へ
            if (scrollWindow.transform_content != null)
            {
                parent = scrollWindow.transform_content;
                siblingIndex = parent.childCount;
                return true;
            }
            return false;
        }

        private static void BuildFor(NativePanel panel, MonoBehaviour window, string kind)
        {
            switch (kind)
            {
                case "unit":
                    BuildUnit(panel);
                    break;
                case "subspecies":
                    UnitPages.BuildSubspecies(panel,
                        (window as IMetaWindow)?.getCoreObject() as Subspecies);
                    break;
                case "world":
                    MetaPages.BuildWorld(panel);
                    break;
                default:
                    MetaPages.BuildMetaDetail(panel, kind,
                        (window as IMetaWindow)?.getCoreObject());
                    break;
            }
        }

        /// <summary>
        /// ユニットは現在値・能力値をその場で編集できるよう既定で開き、
        /// 特徴・装備・所属・インベントリは折りたたみセクションにする。
        /// </summary>
        private static void BuildUnit(NativePanel panel)
        {
            Actor actor = SelectedUnit.unit;
            if (actor == null || actor.isRekt())
            {
                panel.AddLabel(Loc.Get("alleditor_no_unit", "ユニット未選択"));
                return;
            }
            Section(panel, "current", Loc.Get("alleditor_unit_current", "現在値"),
                () => UnitPages.BuildCurrent(panel, actor));
            Section(panel, "attributes", Loc.Get("alleditor_unit_attributes", "能力値"),
                () => UnitPages.BuildAttributes(panel, actor));
            Section(panel, "stats", Loc.Get("alleditor_unit_stats", "ステータス補正"),
                () => UnitPages.BuildStats(panel, actor));
            Section(panel, "traits", Loc.Get("alleditor_unit_traits", "特徴"),
                () => UnitPages.BuildTraits(panel, actor));
            Section(panel, "equipment", Loc.Get("alleditor_unit_equipment", "装備"),
                () => UnitPages.BuildEquipment(panel, actor));
            Section(panel, "affiliation", Loc.Get("alleditor_unit_affiliation", "所属・職業"),
                () => UnitPages.BuildAffiliation(panel, actor));
            Section(panel, "inventory", Loc.Get("alleditor_unit_inventory", "インベントリ"),
                () => UnitPages.BuildInventory(panel, actor));
            if (actor.hasSubspecies())
            {
                Subspecies sub = actor.subspecies;
                panel.AddButton(Loc.Get("alleditor_unit_edit_subspecies", "亜種を編集"),
                    () => panel.ShowPage("subspecies", sub));
            }
        }

        private static void Section(NativePanel panel, string key, string title, Action build)
        {
            bool open = UnitSections.Contains(key);
            panel.AddButton((open ? "▼ " : "▶ ") + title, () =>
            {
                if (open)
                {
                    UnitSections.Remove(key);
                }
                else
                {
                    UnitSections.Add(key);
                }
                panel.Rebuild();
            });
            if (open)
            {
                build();
            }
        }

        /// <summary>
        /// 都市ウィンドウの資源・食料欄へ Sandbox 方式の「+」ボタンを差し込む。
        /// content_resources / content_food は VLG（childControlWidth=0）のため、
        /// ボタンを直接子にすると新規行として中央に置かれセクションが伸びる。
        /// 代わりに既存の content_grid を横並び行（HLG）へ移し替え、grid と
        /// 同一行の右端に 14×14 ボタンを置く。行には RectMask2D を付け、
        /// grid が行幅を超えてもはみ出さないようにする。
        /// 押すとパネルのタブ（Info）へ移って差し込みパネルを展開する。
        /// </summary>
        private static void EnsureCityPlusButtons(ScrollWindow scrollWindow, NativePanel panel)
        {
            foreach (string containerName in new[] { "content_resources", "content_food" })
            {
                try
                {
                    Transform container = scrollWindow.transform.FindRecursive(containerName);
                    if (container == null
                        || container.FindRecursive("AllEditorPlusButton") != null)
                    {
                        continue;
                    }
                    Transform grid = container.Find("content_grid");
                    if (grid == null)
                    {
                        continue;
                    }

                    var rowObject = new GameObject("AllEditorPlusRow",
                        typeof(RectMask2D));
                    rowObject.transform.SetParent(container, false);
                    rowObject.transform.localScale = Vector3.one;
                    rowObject.transform.SetSiblingIndex(grid.GetSiblingIndex());
                    RectTransform rowRect = rowObject.GetComponent<RectTransform>();
                    rowRect.anchorMin = Vector2.zero;
                    rowRect.anchorMax = Vector2.zero;
                    rowRect.pivot = new Vector2(0.5f, 0.5f);
                    // 幅は自前で持つ（container の VLG は childControlWidth=0）。
                    // 高さは container の childControlHeight=1 が
                    // 行 HLG の preferred height（= grid の高さ）で決める。
                    rowRect.sizeDelta = new Vector2(NativePanel.PanelWidth, 0f);
                    var rowLayout = rowObject.AddComponent<HorizontalLayoutGroup>();
                    // 幅は grid 192・ボタン14 の sizeDelta をそのまま使う。
                    // 高さは制御する（しないと grid の高さが誰にも設定されず0のままになる）
                    rowLayout.childControlWidth = false;
                    rowLayout.childControlHeight = true;
                    rowLayout.childForceExpandWidth = false;
                    rowLayout.childForceExpandHeight = false;
                    rowLayout.childAlignment = TextAnchor.MiddleCenter;
                    rowLayout.spacing = 2f;
                    rowLayout.padding = new RectOffset(0, 0, 0, 0);

                    grid.SetParent(rowObject.transform, false);
                    grid.localScale = Vector3.one;

                    var button = APrefab<SimpleButton>.Instantiate(rowObject.transform);
                    button.gameObject.name = "AllEditorPlusButton";
                    button.transform.localScale = Vector3.one;
                    button.Setup(() =>
                    {
                        ShowPanelTab(panel);
                        panel.Expand();
                        panel.Rebuild();
                    }, NativePanel.LoadSprite("ui/icons/green_plus"), null,
                        new Vector2(14f, 14f));
                    // 行の高さ計算にボタン背景 sprite の寸法が混ざらないよう申告を固定する
                    var buttonElement = button.gameObject.AddComponent<LayoutElement>();
                    buttonElement.preferredWidth = 14f;
                    buttonElement.minWidth = 14f;
                    buttonElement.preferredHeight = 14f;
                    buttonElement.minHeight = 14f;
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[AllEditor] Failed to add city plus button ("
                        + containerName + "): " + e);
                }
            }
        }
    }

    /// <summary>世界法則ウィンドウへワールド編集パネルを差し込む。</summary>
    [HarmonyPatch(typeof(WorldLawsWindow), "OnEnable")]
    internal static class WorldLawsWindowInjectPatch
    {
        private static void Postfix(WorldLawsWindow __instance)
        {
            NativeInject.Ensure(__instance, "world");
        }
    }
}
