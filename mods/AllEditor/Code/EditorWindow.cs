using System;
using System.Collections.Generic;
using System.Globalization;
using NeoModLoader.General;
using NeoModLoader.General.UI.Prefabs;
using NeoModLoader.General.UI.Window;
using NeoModLoader.General.UI.Window.Layout;
using NeoModLoader.General.UI.Window.Utils.Extensions;
using UnityEngine;
using UnityEngine.UI;

namespace AllEditor
{
    /// <summary>
    /// 編集ページ群（UnitPages / MetaPages）が使う行部品の共通インターフェース。
    /// 独自ウィンドウ（EditorWindow）と、本体ウィンドウへ差し込む
    /// ネイティブパネル（NativePanel）の両方で同じページ構築コードを使う。
    /// </summary>
    public interface IEditorUi
    {
        string SearchText { get; }
        void AddHeader(string text);
        void AddLabel(string text);
        void AddButton(string label, Action onClick);
        void AddNumberRow(string label, Func<float> get, Action<float> set,
            float step = 1f, float min = float.MinValue, float max = float.MaxValue);
        void AddTextRow(string label, Func<string> get, Action<string> set);
        void AddToggleRow(string label, Func<bool> get, Action<bool> set);
        void AddSearchRow(Action<string> onChanged);
        bool MatchesSearch(string name, string id);
        void ShowPage(string page, object target = null);
        void Rebuild();
    }

    /// <summary>
    /// 本体の ScrollWindow プレハブ上に、カテゴリ分けされた編集ページを
    /// 動的に組み立てる単一ウィンドウ。ページ遷移は状態機械方式で、
    /// 戻るボタンと検索を共通部品として持つ。
    /// ネイティブUIへ差し込めない対象（一覧・ワールド等）の受け皿として残す。
    /// </summary>
    public class EditorWindow : SingleAutoLayoutWindow<EditorWindow>, IEditorUi
    {
        private AutoVertLayoutGroup _root;
        private string _page = "home";
        private object _target;
        private readonly Stack<KeyValuePair<string, object>> _history =
            new Stack<KeyValuePair<string, object>>();
        private string _search = "";

        public string SearchText => _search;

        protected override void Init()
        {
            _root = this.BeginVertGroup();
        }

        public override void OnNormalEnable()
        {
            Rebuild();
        }

        /// <summary>
        /// 本体の各詳細ウィンドウの編集ボタンから、対象ページを直接開く。
        /// 履歴はリセットし、ホームへ戻れる状態で表示する。
        /// </summary>
        public static void OpenDirect(string page, object target)
        {
            EditorWindow instance = Instance;
            if (instance == null)
            {
                ScrollWindow.showWindow(Main.WindowId);
                return;
            }
            instance._history.Clear();
            instance._page = page;
            instance._target = target;
            instance._search = "";
            ScrollWindow.showWindow(Main.WindowId);
            instance.Rebuild();
        }

        public void ShowPage(string page, object target = null)
        {
            _history.Push(new KeyValuePair<string, object>(_page, _target));
            _page = page;
            _target = target;
            _search = "";
            Rebuild();
        }

        public void Rebuild()
        {
            if (_root == null)
            {
                return;
            }
            ClearChildren(_root.transform);
            try
            {
                BuildPage();
            }
            catch (Exception e)
            {
                AddLabel("Error: " + e.Message);
            }
        }

        private void BuildPage()
        {
            // ナビゲーション行
            var nav = _root.BeginHoriGroup();
            if (_history.Count > 0)
            {
                AddButtonTo(nav, Loc.Get("alleditor_back", "戻る"), () =>
                {
                    var prev = _history.Pop();
                    _page = prev.Key;
                    _target = prev.Value;
                    _search = "";
                    Rebuild();
                }, 60f);
            }
            AddButtonTo(nav, Loc.Get("alleditor_home", "ホーム"), () =>
            {
                _history.Clear();
                _page = "home";
                _target = null;
                _search = "";
                Rebuild();
            }, 60f);

            switch (_page)
            {
                case "home":
                    BuildHome();
                    break;
                case "unit":
                    UnitPages.BuildHome(this, _target as Actor);
                    break;
                case "unit_current":
                    UnitPages.BuildCurrent(this, _target as Actor);
                    break;
                case "unit_attributes":
                    UnitPages.BuildAttributes(this, _target as Actor);
                    break;
                case "unit_stats":
                    UnitPages.BuildStats(this, _target as Actor);
                    break;
                case "unit_traits":
                    UnitPages.BuildTraits(this, _target as Actor);
                    break;
                case "unit_equipment":
                    UnitPages.BuildEquipment(this, _target as Actor);
                    break;
                case "unit_affiliation":
                    UnitPages.BuildAffiliation(this, _target as Actor);
                    break;
                case "unit_inventory":
                    UnitPages.BuildInventory(this, _target as Actor);
                    break;
                case "subspecies":
                    UnitPages.BuildSubspecies(this, _target as Subspecies);
                    break;
                case "meta":
                    MetaPages.BuildMetaHome(this);
                    break;
                case "world":
                    MetaPages.BuildWorld(this);
                    break;
                default:
                    if (_page.StartsWith("meta_list:"))
                    {
                        MetaPages.BuildMetaList(this, _page.Substring("meta_list:".Length));
                    }
                    else if (_page.StartsWith("meta:"))
                    {
                        MetaPages.BuildMetaDetail(this, _page.Substring("meta:".Length), _target);
                    }
                    else
                    {
                        AddLabel(_page);
                    }
                    break;
            }
        }

        private void BuildHome()
        {
            AddHeader(Loc.Get("alleditor_title", "AllEditor"));
            Actor actor = SelectedUnit.unit;
            if (actor != null && !actor.isRekt())
            {
                AddLabel(Loc.Get("alleditor_selected_unit", "選択中ユニット") + ": " + actor.getName());
            }
            else
            {
                AddLabel(Loc.Get("alleditor_no_unit", "ユニット未選択"));
            }
            AddButton(Loc.Get("alleditor_unit", "ユニット編集"), () => ShowPage("unit"));
            AddButton(Loc.Get("alleditor_meta", "王国・都市・文化など"), () => ShowPage("meta"));
            AddButton(Loc.Get("alleditor_world", "ワールド編集"), () => ShowPage("world"));
        }

        // ---- 共通部品 ----

        public void AddHeader(string text)
        {
            var row = _root.BeginHoriGroup();
            Text label = OT.CreateText(row.transform, "header", 11, TextAnchor.MiddleCenter);
            label.text = text;
            label.rectTransform.sizeDelta = new Vector2(200f, 22f);
            row.AddChild(label.gameObject);
        }

        public void AddLabel(string text)
        {
            var row = _root.BeginHoriGroup();
            Text label = OT.CreateText(row.transform, "label", 9, TextAnchor.MiddleLeft);
            label.text = text;
            label.rectTransform.sizeDelta = new Vector2(200f, 18f);
            row.AddChild(label.gameObject);
        }

        public void AddButton(string label, Action onClick)
        {
            var row = _root.BeginHoriGroup();
            AddButtonTo(row, label, onClick, 200f);
        }

        private void AddButtonTo(AutoHoriLayoutGroup row, string label, Action onClick, float width)
        {
            // 全幅の赤い SimpleButton は使わず、本体色の行ボタンにする
            // （ネイティブパネルと共通部品。寸法は明示 sizeDelta で決め切る）
            GameObject button = EditorRowButton.Create(label, width, 18f,
                EditorRowButton.RowEven, EditorRowButton.ValueColor, 8,
                width >= 100f ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter,
                onClick);
            row.AddChild(button);
        }

        public void AddNumberRow(string label, Func<float> get, Action<float> set,
            float step = 1f, float min = float.MinValue, float max = float.MaxValue)
        {
            var row = _root.BeginHoriGroup();
            Text text = OT.CreateText(row.transform, "num_label", 9, TextAnchor.MiddleLeft);
            text.text = label;
            text.rectTransform.sizeDelta = new Vector2(84f, 20f);
            row.AddChild(text.gameObject);

            var input = APrefab<TextInput>.Instantiate();
            input.Setup(Format(get()), null);
            input.SetSize(new Vector2(52f, 20f));

            Action<float> apply = value =>
            {
                float clamped = Mathf.Clamp(value, min, max);
                set(clamped);
                input.input.SetTextWithoutNotify(Format(get()));
            };

            var minus = APrefab<SimpleButton>.Instantiate();
            minus.Setup(() => apply(get() - step), null, "-", new Vector2(20f, 20f));
            row.AddChild(minus.gameObject);
            row.AddChild(input.gameObject);
            var plus = APrefab<SimpleButton>.Instantiate();
            plus.Setup(() => apply(get() + step), null, "+", new Vector2(20f, 20f));
            row.AddChild(plus.gameObject);

            input.input.onEndEdit.AddListener(value =>
            {
                if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed))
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
            var row = _root.BeginHoriGroup();
            Text text = OT.CreateText(row.transform, "text_label", 9, TextAnchor.MiddleLeft);
            text.text = label;
            text.rectTransform.sizeDelta = new Vector2(64f, 20f);
            row.AddChild(text.gameObject);

            var input = APrefab<TextInput>.Instantiate();
            input.Setup(get() ?? "", value => set(value ?? ""));
            input.SetSize(new Vector2(130f, 20f));
            row.AddChild(input.gameObject);
        }

        public void AddToggleRow(string label, Func<bool> get, Action<bool> set)
        {
            var row = _root.BeginHoriGroup();
            Text text = OT.CreateText(row.transform, "toggle_label", 9, TextAnchor.MiddleLeft);
            text.text = label;
            text.rectTransform.sizeDelta = new Vector2(140f, 20f);
            row.AddChild(text.gameObject);

            var toggle = APrefab<NeoModLoader.General.UI.Prefabs.SwitchButton>.Instantiate();
            toggle.Setup(get(), () => set(!get()));
            row.AddChild(toggle.gameObject);
        }

        public void AddSearchRow(Action<string> onChanged)
        {
            var row = _root.BeginHoriGroup();
            Text text = OT.CreateText(row.transform, "search_label", 9, TextAnchor.MiddleLeft);
            text.text = Loc.Get("alleditor_search", "検索");
            text.rectTransform.sizeDelta = new Vector2(40f, 20f);
            row.AddChild(text.gameObject);

            var input = APrefab<TextInput>.Instantiate();
            input.Setup(_search, null);
            input.SetSize(new Vector2(150f, 20f));
            input.input.onValueChanged.AddListener(value =>
            {
                _search = value ?? "";
                onChanged?.Invoke(_search);
            });
            row.AddChild(input.gameObject);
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

        private static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform child = parent.GetChild(i);
                child.SetParent(null);
                UnityEngine.Object.Destroy(child.gameObject);
            }
        }
    }
}
