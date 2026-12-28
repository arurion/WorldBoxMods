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
    /// 本体ウィンドウへ直接差し込む編集パネル。
    /// Sandbox が亜種ウィンドウの遺伝子エディタや都市ウィンドウの資源欄へ
    /// 入力欄・ボタンを差し込む方式に倣い、各詳細ウィンドウの
    /// ステータス表示部（content_stats）の直後に AllEditor セクションを
    /// 挿入して、その場で数値・トグル・選択を編集できるようにする。
    /// ページ構築コードは独自ウィンドウと共通（IEditorUi）。
    /// 行の見た目は本体の KeyValueField（偶数行 #30322B・奇数行透明）に合わせる。
    /// </summary>
    internal class NativePanel : MonoBehaviour, IEditorUi
    {
        internal const string PanelName = "AllEditorNativePanel";

        private Transform _body;
        private Action<NativePanel> _build;
        private string _search = "";
        private bool _collapsed;
        private int _rowIndex;

        internal Action OnEdited;

        public string SearchText => _search;

        internal void Init(Action<NativePanel> build, bool startCollapsed = false)
        {
            _build = build;
            _collapsed = startCollapsed;
            var layout = gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.spacing = 1f;
            layout.padding = new RectOffset(2, 2, 2, 2);
            var fitter = gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            var bg = gameObject.AddComponent<Image>();
            bg.sprite = LoadSprite("ui/special/windowInnerSliced");
            bg.type = Image.Type.Sliced;
            bg.color = new Color(1f, 1f, 1f, 0.55f);
            bg.raycastTarget = false;

            BuildHeader();
            var bodyObject = new GameObject("AllEditorNativeBody");
            bodyObject.transform.SetParent(transform, false);
            var bodyLayout = bodyObject.AddComponent<VerticalLayoutGroup>();
            bodyLayout.childControlWidth = true;
            bodyLayout.childControlHeight = false;
            bodyLayout.childForceExpandWidth = true;
            bodyLayout.childForceExpandHeight = false;
            bodyLayout.spacing = 1f;
            var bodyFitter = bodyObject.AddComponent<ContentSizeFitter>();
            bodyFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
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

        private Text _headerText;

        private void BuildHeader()
        {
            var row = new GameObject("AllEditorNativeHeader");
            row.transform.SetParent(transform, false);
            var layout = row.AddComponent<HorizontalLayoutGroup>();
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.spacing = 4f;
            layout.padding = new RectOffset(2, 2, 1, 1);
            var element = row.AddComponent<LayoutElement>();
            element.preferredHeight = 20f;
            element.minHeight = 20f;

            var iconObject = new GameObject("Icon", typeof(Image));
            iconObject.transform.SetParent(row.transform, false);
            var icon = iconObject.GetComponent<Image>();
            icon.sprite = EditorIcon.Get();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            iconObject.GetComponent<RectTransform>().sizeDelta = new Vector2(16f, 16f);

            _headerText = CreateText(row.transform, HeaderLabel(), 10, TextAnchor.MiddleLeft);
            _headerText.rectTransform.sizeDelta = new Vector2(150f, 20f);

            var toggle = APrefab<SimpleButton>.Instantiate(row.transform);
            toggle.Setup(() => ToggleCollapsed(), null, _collapsed ? "▶" : "▼",
                new Vector2(24f, 18f));
        }

        private string HeaderLabel()
        {
            return Loc.Get("alleditor_edit", "AllEditorで編集");
        }

        private void RebuildHeaderOnly()
        {
            // ヘッダーの開閉表示だけ更新する（本体は再構築しない）
            Transform header = transform.Find("AllEditorNativeHeader");
            if (header == null)
            {
                return;
            }
            Text[] texts = header.GetComponentsInChildren<Text>(true);
            foreach (Text text in texts)
            {
                if (text.text == "▼" || text.text == "▶")
                {
                    text.text = _collapsed ? "▶" : "▼";
                }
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
            LayoutRebuilder.ForceRebuildLayoutImmediate(GetComponent<RectTransform>());
        }

        public void ShowPage(string page, object target = null)
        {
            // 一覧・選択系ページは独自ウィンドウ側で開く
            EditorWindow.OpenDirect(page, target);
        }

        // ---- 行部品（本体 KeyValueField 風） ----

        private Transform NewRow(float height = 20f)
        {
            var row = new GameObject("AllEditorRow");
            row.transform.SetParent(_body, false);
            var layout = row.AddComponent<HorizontalLayoutGroup>();
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.spacing = 2f;
            layout.padding = new RectOffset(3, 3, 0, 0);
            var element = row.AddComponent<LayoutElement>();
            element.preferredHeight = height;
            element.minHeight = height;
            var bg = row.AddComponent<Image>();
            bg.color = (_rowIndex++ % 2 == 0)
                ? Toolbox.makeColor("#30322B")
                : new Color(0f, 0f, 0f, 0f);
            bg.raycastTarget = false;
            return row.transform;
        }

        private static Text CreateText(Transform parent, string value, int size, TextAnchor anchor)
        {
            var obj = new GameObject("Text", typeof(Text));
            obj.transform.SetParent(parent, false);
            var text = obj.GetComponent<Text>();
            text.font = LocalizedTextManager.current_font;
            text.fontSize = size;
            text.alignment = anchor;
            text.supportRichText = true;
            text.color = Color.white;
            text.text = value ?? "";
            text.raycastTarget = false;
            return text;
        }

        private static void SetLayout(GameObject obj, float width, float height,
            float flexibleWidth = 0f)
        {
            var element = obj.GetComponent<LayoutElement>() ?? obj.AddComponent<LayoutElement>();
            if (width > 0f)
            {
                element.preferredWidth = width;
                element.minWidth = width;
            }
            element.preferredHeight = height;
            element.minHeight = height;
            element.flexibleWidth = flexibleWidth;
        }

        public void AddHeader(string text)
        {
            Transform row = NewRow(22f);
            Text label = CreateText(row, text, 10, TextAnchor.MiddleCenter);
            SetLayout(label.gameObject, 0f, 22f, 1f);
        }

        public void AddLabel(string text)
        {
            Transform row = NewRow(18f);
            Text label = CreateText(row, text, 9, TextAnchor.MiddleLeft);
            SetLayout(label.gameObject, 0f, 18f, 1f);
        }

        public void AddButton(string label, Action onClick)
        {
            Transform row = NewRow(20f);
            var button = APrefab<SimpleButton>.Instantiate(row);
            button.Setup(() => onClick?.Invoke(), null, label, new Vector2(200f, 20f));
            SetLayout(button.gameObject, 0f, 20f, 1f);
        }

        public void AddNumberRow(string label, Func<float> get, Action<float> set,
            float step = 1f, float min = float.MinValue, float max = float.MaxValue)
        {
            Transform row = NewRow(20f);
            Text text = CreateText(row, label, 9, TextAnchor.MiddleLeft);
            SetLayout(text.gameObject, 0f, 20f, 1f);

            var input = APrefab<TextInput>.Instantiate(row);
            input.Setup(Format(get()), null);
            input.SetSize(new Vector2(56f, 18f));
            SetLayout(input.gameObject, 56f, 18f);

            Action<float> apply = value =>
            {
                float clamped = Mathf.Clamp(value, min, max);
                set(clamped);
                input.input.SetTextWithoutNotify(Format(get()));
                OnEdited?.Invoke();
            };

            var minus = APrefab<SimpleButton>.Instantiate(row);
            minus.Setup(() => apply(get() - step), null, "-", new Vector2(18f, 18f));
            SetLayout(minus.gameObject, 18f, 18f);
            // 入力欄を - と + の間に置く
            input.transform.SetSiblingIndex(2);
            var plus = APrefab<SimpleButton>.Instantiate(row);
            plus.Setup(() => apply(get() + step), null, "+", new Vector2(18f, 18f));
            SetLayout(plus.gameObject, 18f, 18f);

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
            Transform row = NewRow(20f);
            Text text = CreateText(row, label, 9, TextAnchor.MiddleLeft);
            SetLayout(text.gameObject, 64f, 20f);
            var input = APrefab<TextInput>.Instantiate(row);
            input.Setup(get() ?? "", value =>
            {
                set(value ?? "");
                OnEdited?.Invoke();
            });
            input.SetSize(new Vector2(130f, 18f));
            SetLayout(input.gameObject, 0f, 18f, 1f);
        }

        public void AddToggleRow(string label, Func<bool> get, Action<bool> set)
        {
            Transform row = NewRow(20f);
            Text text = CreateText(row, label, 9, TextAnchor.MiddleLeft);
            SetLayout(text.gameObject, 0f, 20f, 1f);
            var toggle = APrefab<NeoModLoader.General.UI.Prefabs.SwitchButton>.Instantiate(row);
            toggle.Setup(get(), () =>
            {
                set(!get());
                OnEdited?.Invoke();
            });
            SetLayout(toggle.gameObject, 36f, 18f);
        }

        public void AddSearchRow(Action<string> onChanged)
        {
            Transform row = NewRow(20f);
            Text text = CreateText(row, Loc.Get("alleditor_search", "検索"), 9,
                TextAnchor.MiddleLeft);
            SetLayout(text.gameObject, 40f, 20f);
            var input = APrefab<TextInput>.Instantiate(row);
            input.Setup(_search, null);
            input.SetSize(new Vector2(150f, 18f));
            SetLayout(input.gameObject, 0f, 18f, 1f);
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
    /// content_gene_editor の直後を優先）。都市は資源・食料欄にも
    /// Sandbox 方式の「+」ボタンを置き、押すとパネルを展開する。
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
                NativePanel existing = FindPanel(scrollWindow);
                if (existing != null)
                {
                    existing.OnEdited = RefreshNative(window);
                    existing.SetBuild(build);
                    if (kind == "city")
                    {
                        EnsureCityPlusButtons(scrollWindow, existing);
                    }
                    return;
                }

                Transform parent;
                int siblingIndex;
                if (!FindAnchor(scrollWindow, kind, out parent, out siblingIndex))
                {
                    return;
                }
                var panelObject = new GameObject(NativePanel.PanelName);
                panelObject.transform.SetParent(parent, false);
                panelObject.transform.SetSiblingIndex(siblingIndex);
                var panel = panelObject.AddComponent<NativePanel>();
                panel.OnEdited = RefreshNative(window);
                panel.Init(build, startCollapsed: kind != "unit");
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
            out Transform parent, out int siblingIndex)
        {
            parent = null;
            siblingIndex = 0;
            string[] anchorNames = kind == "subspecies"
                ? new[] { "content_gene_editor", "content_stats" }
                : new[] { "content_stats" };
            foreach (string anchorName in anchorNames)
            {
                Transform anchor = scrollWindow.transform.FindRecursive(anchorName);
                if (anchor != null && anchor.parent != null)
                {
                    parent = anchor.parent;
                    siblingIndex = anchor.GetSiblingIndex() + 1;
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
        /// 押すと差し込みパネル（資源・食料在庫の編集行を含む）を展開する。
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
                    var button = APrefab<SimpleButton>.Instantiate(container);
                    button.gameObject.name = "AllEditorPlusButton";
                    button.Setup(() =>
                    {
                        panel.Expand();
                        panel.Rebuild();
                    }, NativePanel.LoadSprite("ui/icons/green_plus"), null,
                        new Vector2(14f, 14f));
                    var element = button.gameObject.GetComponent<LayoutElement>()
                        ?? button.gameObject.AddComponent<LayoutElement>();
                    element.preferredWidth = 14f;
                    element.preferredHeight = 14f;
                    element.flexibleWidth = 0f;
                    if (container.GetComponent<LayoutGroup>() == null)
                    {
                        RectTransform rect = button.GetComponent<RectTransform>();
                        if (rect != null)
                        {
                            rect.anchorMin = new Vector2(1f, 1f);
                            rect.anchorMax = new Vector2(1f, 1f);
                            rect.pivot = new Vector2(1f, 1f);
                            rect.anchoredPosition = new Vector2(-2f, -2f);
                        }
                    }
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
