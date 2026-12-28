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
        // 返り値の Text はトグル後のカウンター・要約更新に使う
        Text AddHeader(string text);
        Text AddLabel(string text);
        // 公式 AugmentationCategory 相当のカテゴリ見出し（色＋num/total）
        Text AddCategoryHeader(string text, string counter, Color color);
        void AddButton(string label, Action onClick);
        // 公式エディタ風行: 公式アイコン＋選択枠色＋公式ツールチップ。
        // tooltip はホバー対象 GameObject を受け取り Tooltip.show を呼ぶ。
        void AddIconButton(string label, Sprite icon, Color iconColor,
            Color? frameColor, Action<GameObject> tooltip, Action onClick);
        void AddIconToggleRow(string label, Sprite icon, Color iconColor,
            Color? frameColor, Action<GameObject> tooltip,
            Func<bool> get, Action<bool> set,
            Func<Color> iconColorFunc = null,
            Func<Color?> frameColorFunc = null,
            Action<bool> onAfterToggle = null);
        // アイコン行クリック（遷移など）と右端トグルを1行に同居させる
        void AddIconButtonToggleRow(string label, Sprite icon,
            Func<Color> iconColor, Func<Color?> frameColor,
            Action<GameObject> tooltip, Action onClick,
            Func<bool> get, Action<bool> set);
        void AddIconNumberRow(string label, Sprite icon,
            Action<GameObject> tooltip, Func<float> get, Action<float> set,
            float step = 1f, float min = float.MinValue, float max = float.MaxValue);
        // 公式エディタ風タイルグリッド。Begin〜End の間にタイルを並べる。
        // 検索・上限の判定は呼び出し側のループで行い、タイル化で変えない。
        // 既定は公式特徴エディタと同じ9列（セル19・間隔4）。
        // 6=遺伝子座、8=遺伝子候補の公式グリッド寸法
        void BeginTileGrid(int columns = 9);
        void EndTileGrid();
        // asset が公式 AugmentationButton を持つ型（特徴・装備・遺伝子）なら
        // 本体プレハブそのものをタイル内へ置く。badgeColor は右上ドット。
        void AddIconTile(string label, Sprite icon, Color iconColor,
            Color? frameColor, Action<GameObject> tooltip, Action onClick,
            object asset = null, Color? badgeColor = null);
        // クリックでオンオフし、アイコン明度・選択枠をその場で更新する
        // （ページ再構築をしないのでスクロール位置が飛ばない）。
        // iconColor / frameColor は状態変化のたびに再評価される。
        void AddToggleTile(string label, Sprite icon,
            Action<GameObject> tooltip, Func<bool> get, Action<bool> set,
            Func<Color> iconColor, Func<Color?> frameColor,
            object asset = null, Func<Color?> badgeColor = null,
            Action<bool> onAfterToggle = null);
        void AddNavRow(string backLabel, Action onBack, string homeLabel, Action onHome);
        // 公式一覧の行プレハブ（バナー・名前・ステータス同時表示）で実体を選ぶ。
        // プレハブが取れない場合は false を返し、呼び出し側がテキスト行へ戻す。
        bool AddOfficialMetaRow(string kind, NanoObject meta, bool selected,
            Action onClick);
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
        // Instance 未生成のまま OpenDirect された場合の遷移先退避
        private static string _pendingPage;
        private static object _pendingTarget;
        private bool _suppressEnableRebuild;

        public string SearchText => _panel != null ? _panel.SearchText : "";

        protected override void Init()
        {
            ApplyPending();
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
            ApplyPending();
            if (_suppressEnableRebuild)
            {
                // OpenDirect 側で直後に Rebuild するので二重構築を避ける
                _suppressEnableRebuild = false;
                return;
            }
            Rebuild();
        }

        private void ApplyPending()
        {
            if (_pendingPage == null)
            {
                return;
            }
            string page = _pendingPage;
            object target = _pendingTarget;
            _pendingPage = null;
            _pendingTarget = null;
            SetDirectPage(page, target);
        }

        private void SetDirectPage(string page, object target)
        {
            _history.Clear();
            string parent = ParentPage(page);
            if (parent != null)
            {
                // 戻るボタンでカテゴリ一覧へ帰れるようにする
                _history.Push(new KeyValuePair<string, object>(parent, target));
            }
            _page = page;
            _target = target;
            _panel?.ResetSearch();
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
                // 未生成時は遷移先を退避してから生成する。
                // そのまま showWindow すると本体が Resources の
                // windows/alleditor_window を探して not_found になる。
                _pendingPage = page;
                _pendingTarget = target;
                try
                {
                    SingleAutoLayoutWindow<EditorWindow>.CreateWindow(
                        Main.WindowId, "alleditor_title");
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[AllEditor] Failed to create editor window: " + e);
                }
                instance = Instance;
                if (instance == null)
                {
                    return;
                }
                // Init で pending 適用＋構築済みなので、表示だけ行う
                instance._suppressEnableRebuild = true;
                ScrollWindow.showWindow(Main.WindowId);
                instance._suppressEnableRebuild = false;
                return;
            }
            instance.SetDirectPage(page, target);
            instance.ShowAndRebuildOnce();
        }

        private void ShowAndRebuildOnce()
        {
            if (IsOpened)
            {
                Rebuild();
                return;
            }
            _suppressEnableRebuild = true;
            ScrollWindow.showWindow(Main.WindowId);
            // OnNormalEnable が走らなかった場合（アニメーション中等）は
            // 抑制フラグを残さず、ここで1回だけ構築する
            _suppressEnableRebuild = false;
            Rebuild();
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
            Action onBack = null;
            if (_history.Count > 0)
            {
                onBack = () =>
                {
                    var prev = _history.Pop();
                    _page = prev.Key;
                    _target = prev.Value;
                    _panel?.ResetSearch();
                    Rebuild();
                };
            }
            // ホームは廃止。戻る先はカテゴリ一覧／対象の詳細画面だけにし、
            // どこから来たか分からなくなる経路を作らない。
            ui.AddNavRow(Loc.Get("alleditor_back", "戻る"), onBack, null, null);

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

        // ホームは廃止した。左のウィンドウ一覧から開かれた場合の受け皿で、
        // 対象が選ばれているものだけを出し、未選択の項目は押せる形にしない。
        // 本来の入口は各詳細画面の鉛筆タブと都市資源・食料欄の「+」。
        private void BuildHome(IEditorUi ui)
        {
            ui.AddHeader(Loc.Get("alleditor_title", "AllEditor"));
            if (World.world == null)
            {
                ui.AddLabel(Loc.Get("alleditor_meta_no_world",
                    "ワールドが読み込まれていません"));
                return;
            }
            Actor unit = SelectedUnit.unit;
            if (unit != null && !unit.isRekt())
            {
                ui.AddButton(Loc.Get("alleditor_unit", "ユニット編集")
                    + ": " + unit.getName(), () => ShowPage("unit", unit));
            }
            else
            {
                ui.AddLabel(Loc.Get("alleditor_unit_unselected",
                    "ユニット編集（マップ上で選択すると有効）"));
            }
            ui.AddButton(Loc.Get("alleditor_meta", "王国・都市・文化など"),
                () => ShowPage("meta"));
            ui.AddButton(Loc.Get("alleditor_world", "ワールド編集"),
                () => ShowPage("world"));
            ui.AddLabel(Loc.Get("alleditor_home_hint",
                "通常は各詳細画面の鉛筆タブから開いてください"));
        }

        // ---- IEditorUi は NativePanel へ委譲 ----

        public Text AddHeader(string text) => _panel.AddHeader(text);
        public Text AddLabel(string text) => _panel.AddLabel(text);
        public Text AddCategoryHeader(string text, string counter, Color color)
            => _panel.AddCategoryHeader(text, counter, color);
        public void AddButton(string label, Action onClick) => _panel.AddButton(label, onClick);
        public void AddIconButton(string label, Sprite icon, Color iconColor,
            Color? frameColor, Action<GameObject> tooltip, Action onClick)
            => _panel.AddIconButton(label, icon, iconColor, frameColor, tooltip, onClick);
        public void AddIconToggleRow(string label, Sprite icon, Color iconColor,
            Color? frameColor, Action<GameObject> tooltip,
            Func<bool> get, Action<bool> set,
            Func<Color> iconColorFunc = null,
            Func<Color?> frameColorFunc = null,
            Action<bool> onAfterToggle = null)
            => _panel.AddIconToggleRow(label, icon, iconColor, frameColor,
                tooltip, get, set, iconColorFunc, frameColorFunc, onAfterToggle);
        public void AddIconButtonToggleRow(string label, Sprite icon,
            Func<Color> iconColor, Func<Color?> frameColor,
            Action<GameObject> tooltip, Action onClick,
            Func<bool> get, Action<bool> set)
            => _panel.AddIconButtonToggleRow(label, icon, iconColor,
                frameColor, tooltip, onClick, get, set);
        public void AddIconNumberRow(string label, Sprite icon,
            Action<GameObject> tooltip, Func<float> get, Action<float> set,
            float step = 1f, float min = float.MinValue, float max = float.MaxValue)
            => _panel.AddIconNumberRow(label, icon, tooltip, get, set, step, min, max);
        public void BeginTileGrid(int columns = 9) => _panel.BeginTileGrid(columns);
        public void EndTileGrid() => _panel.EndTileGrid();
        public void AddIconTile(string label, Sprite icon, Color iconColor,
            Color? frameColor, Action<GameObject> tooltip, Action onClick,
            object asset = null, Color? badgeColor = null)
            => _panel.AddIconTile(label, icon, iconColor, frameColor,
                tooltip, onClick, asset, badgeColor);
        public void AddToggleTile(string label, Sprite icon,
            Action<GameObject> tooltip, Func<bool> get, Action<bool> set,
            Func<Color> iconColor, Func<Color?> frameColor,
            object asset = null, Func<Color?> badgeColor = null,
            Action<bool> onAfterToggle = null)
            => _panel.AddToggleTile(label, icon, tooltip, get, set,
                iconColor, frameColor, asset, badgeColor, onAfterToggle);
        public void AddNavRow(string backLabel, Action onBack, string homeLabel, Action onHome)
            => _panel.AddNavRow(backLabel, onBack, homeLabel, onHome);
        public bool AddOfficialMetaRow(string kind, NanoObject meta, bool selected,
            Action onClick)
            => _panel.AddOfficialMetaRow(kind, meta, selected, onClick);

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
