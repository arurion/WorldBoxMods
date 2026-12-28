using System;
using System.Collections.Generic;
using NeoModLoader.General.UI.Window;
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
    /// カテゴリ専用ページ用の独自ウィンドウ。
    /// 詳細画面内パネル（カテゴリ一覧）からカテゴリを選ぶとここで開く。
    ///
    /// 行の構築は NativePanel（ヘッダー無し）に委譲し、NML の AutoLayout
    /// （BeginVertGroup / BeginHoriGroup）は使わない。AutoLayout は
    /// childControlWidth/Height とも false で、BeginSubGroup が作る行グループは
    /// sizeDelta 未設定のまま Unity 既定の 100×100 が残るため、行ピッチが
    /// 100+spacing になって崩壊する（docs/native-ui.md §5）。
    ///
    /// Content（このコンポーネントが付いている）には CreateWindow が
    /// VLG（spacing10、childControl 両 false）を追加済みなので、本体
    /// ウィンドウの Content と同じ値（spacing2.6、padding 下10、
    /// childControlWidth=false / childControlHeight=true、UpperCenter）へ
    /// 上書きし、幅210のパネルを1つ置く形にする。
    /// </summary>
    public class EditorWindow : SingleAutoLayoutWindow<EditorWindow>, IEditorUi
    {
        private NativePanel _panel;
        private string _page = "home";
        private object _target;
        private readonly Stack<KeyValuePair<string, object>> _history =
            new Stack<KeyValuePair<string, object>>();

        public string SearchText => _panel != null ? _panel.SearchText : "";

        protected override void Init()
        {
            // Content の VLG を本体基準へ上書きする
            VerticalLayoutGroup layout = GetLayoutGroup();
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.childScaleWidth = false;
            layout.childScaleHeight = false;
            layout.spacing = 2.6f;
            layout.padding = new RectOffset(0, 0, 10, 10);

            var panelObject = new GameObject("AllEditorWindowPanel", typeof(RectTransform));
            panelObject.transform.SetParent(transform, false);
            panelObject.transform.localScale = Vector3.one;
            _panel = panelObject.AddComponent<NativePanel>();
            _panel.HideHeader = true;
            _panel.ShowPageOverride = ShowPage;
            _panel.Init(panel => BuildPage(panel));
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
            string parent = ParentPage(page);
            if (parent != null)
            {
                // 戻るボタンでカテゴリ一覧へ帰れるようにする
                instance._history.Push(new KeyValuePair<string, object>(parent, target));
            }
            instance._page = page;
            instance._target = target;
            instance._panel?.ResetSearch();
            ScrollWindow.showWindow(Main.WindowId);
            instance.Rebuild();
        }

        /// <summary>専用ページの親（カテゴリ一覧）ページ。無ければ null。</summary>
        private static string ParentPage(string page)
        {
            if (page == null)
            {
                return null;
            }
            if (page.StartsWith("meta:"))
            {
                string[] parts = page.Split(':');
                if (parts.Length >= 4)
                {
                    return "meta:" + parts[1] + ":" + parts[2];
                }
                return parts.Length >= 3 ? "meta:" + parts[1] : null;
            }
            if (page.StartsWith("unit_"))
            {
                return "unit";
            }
            if (page.StartsWith("subspecies_"))
            {
                return "subspecies";
            }
            if (page.StartsWith("world_"))
            {
                return "world";
            }
            return null;
        }

        public void ShowPage(string page, object target = null)
        {
            _history.Push(new KeyValuePair<string, object>(_page, _target));
            _page = page;
            _target = target;
            _panel?.ResetSearch();
            Rebuild();
        }

        public void Rebuild()
        {
            _panel?.Rebuild();
        }

        private void BuildPage(IEditorUi ui)
        {
            if (_history.Count > 0)
            {
                ui.AddButton(Loc.Get("alleditor_back", "戻る"), () =>
                {
                    var prev = _history.Pop();
                    _page = prev.Key;
                    _target = prev.Value;
                    _panel?.ResetSearch();
                    Rebuild();
                });
            }
            ui.AddButton(Loc.Get("alleditor_home", "ホーム"), () =>
            {
                _history.Clear();
                _page = "home";
                _target = null;
                _panel?.ResetSearch();
                Rebuild();
            });

            switch (_page)
            {
                case "home":
                    BuildHome(ui);
                    break;
                case "unit":
                    UnitPages.BuildHome(ui, _target as Actor);
                    break;
                case "unit_current":
                    UnitPages.BuildCurrent(ui, _target as Actor);
                    break;
                case "unit_attributes":
                    UnitPages.BuildAttributes(ui, _target as Actor);
                    break;
                case "unit_stats":
                    UnitPages.BuildStats(ui, _target as Actor);
                    break;
                case "unit_traits":
                    UnitPages.BuildTraits(ui, _target as Actor);
                    break;
                case "unit_equipment":
                    UnitPages.BuildEquipment(ui, _target as Actor);
                    break;
                case "unit_affiliation":
                    UnitPages.BuildAffiliation(ui, _target as Actor);
                    break;
                case "unit_inventory":
                    UnitPages.BuildInventory(ui, _target as Actor);
                    break;
                case "unit_equipment_list":
                    UnitPages.BuildEquipmentList(ui, _target as Actor);
                    break;
                case "unit_equipment_mods":
                    UnitPages.BuildEquipmentMods(ui, _target as Actor);
                    break;
                case "unit_jobs":
                    UnitPages.BuildJobs(ui, _target as Actor);
                    break;
                case "subspecies":
                    UnitPages.BuildSubspecies(ui, _target as Subspecies);
                    break;
                case "subspecies_stats":
                    UnitPages.BuildSubspeciesStats(ui, _target as Subspecies);
                    break;
                case "subspecies_traits":
                    UnitPages.BuildSubspeciesTraits(ui, _target as Subspecies);
                    break;
                case "subspecies_birth_traits":
                    UnitPages.BuildSubspeciesBirthTraits(ui, _target as Subspecies);
                    break;
                case "subspecies_genes":
                    UnitPages.BuildSubspeciesGenes(ui, _target as Subspecies);
                    break;
                case "meta":
                    MetaPages.BuildMetaHome(ui);
                    break;
                case "world":
                    MetaPages.BuildWorld(ui);
                    break;
                case "world_era":
                    MetaPages.BuildWorldEra(ui);
                    break;
                case "world_info":
                    MetaPages.BuildWorldInfo(ui);
                    break;
                case "world_forced_laws":
                    MetaPages.BuildWorldForcedLaws(ui);
                    break;
                default:
                    if (_page.StartsWith("meta_list:"))
                    {
                        MetaPages.BuildMetaList(ui, _page.Substring("meta_list:".Length));
                    }
                    else if (_page.StartsWith("meta:"))
                    {
                        string[] parts = _page.Split(':');
                        if (parts.Length >= 3)
                        {
                            // 所属サブページは meta:kind:affiliation:sub 形式
                            string category = string.Join(":",
                                parts, 2, parts.Length - 2);
                            MetaPages.BuildMetaCategory(ui, parts[1], category, _target);
                        }
                        else
                        {
                            MetaPages.BuildMetaDetail(ui, parts[1], _target);
                        }
                    }
                    else if (_page.StartsWith("unit_pick:"))
                    {
                        UnitPages.BuildAffiliationPick(ui, _target as Actor,
                            _page.Substring("unit_pick:".Length));
                    }
                    else if (_page.StartsWith("unit_meta_traits:"))
                    {
                        UnitPages.BuildAffiliationMetaTraits(ui, _target as Actor,
                            _page.Substring("unit_meta_traits:".Length));
                    }
                    else
                    {
                        ui.AddLabel(_page);
                    }
                    break;
            }
        }

        private void BuildHome(IEditorUi ui)
        {
            ui.AddHeader(Loc.Get("alleditor_title", "AllEditor"));
            ui.AddButton(Loc.Get("alleditor_unit", "ユニット編集"), () => ShowPage("unit"));
            ui.AddButton(Loc.Get("alleditor_meta", "王国・都市・文化など"), () => ShowPage("meta"));
            ui.AddButton(Loc.Get("alleditor_world", "ワールド編集"), () => ShowPage("world"));
        }

        // ---- IEditorUi は NativePanel へ委譲 ----

        public void AddHeader(string text) => _panel.AddHeader(text);
        public void AddLabel(string text) => _panel.AddLabel(text);
        public void AddButton(string label, Action onClick) => _panel.AddButton(label, onClick);

        public void AddNumberRow(string label, Func<float> get, Action<float> set,
            float step = 1f, float min = float.MinValue, float max = float.MaxValue)
            => _panel.AddNumberRow(label, get, set, step, min, max);

        public void AddTextRow(string label, Func<string> get, Action<string> set)
            => _panel.AddTextRow(label, get, set);

        public void AddToggleRow(string label, Func<bool> get, Action<bool> set)
            => _panel.AddToggleRow(label, get, set);

        public void AddSearchRow(Action<string> onChanged) => _panel.AddSearchRow(onChanged);
        public bool MatchesSearch(string name, string id) => _panel.MatchesSearch(name, id);
    }
}
