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
        // 説明文を常時表示せず、行ホバーの公式ツールチップへ逃がす説明ラベル。
        // titleKey / descriptionKey はロケールキー（TooltipData.tip_name /
        // tip_description として本体が翻訳する）。
        void AddDescriptionLabel(string text, string tooltipTitleKey,
            string tooltipDescriptionKey);
        // 公式 AugmentationCategory 相当のカテゴリ見出し（色＋num/total）
        Text AddCategoryHeader(string text, string counter, Color color);
        void AddButton(string label, Action onClick);
        // ツールチップ付きボタン。長いカッコ注記はボタン名に入れずここへ逃がす
        void AddButton(string label, Action onClick,
            Action<GameObject> tooltip);
        // 横並び分割ボタン（性別3択・外す/破棄など）。selected が true の
        // ものは緑枠、icons は任意（null 要素可）
        void AddSplitButtons(string[] labels, Action[] onClicks,
            bool[] selected = null, Sprite[] icons = null);
        // 修飾子ランク行: アイコン＋系統名＋ランク1..maxRank の小ボタン。
        // 付与中ランクは緑枠。クリックで onToggle(rank) を呼び、その場で
        // 枠色を更新する（ページ再構築なし）。rankTooltip は各ランクの
        // ホバー表示（正式名＋ランク等）
        void AddRankRow(string label, Sprite icon,
            Action<GameObject> tooltip, int maxRank,
            Func<int, bool> isOn, Action<int> onToggle,
            Func<int, Action<GameObject>> rankTooltip = null);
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
    /// ページ履歴の1エントリ。ScrollY はそのページを離れた時点の
    /// スクロール位置（Content の localPosition.y）で、戻る時に復元する。
    /// 直接開いた場合の親ページなど、離れた位置が無いエントリは 0
    /// （先頭へ戻る従来挙動）。鉛筆タブ内（NativePanel）と独自
    /// ウィンドウ（EditorWindow）の両履歴で共用する。
    /// </summary>
    internal struct EditorHistoryEntry
    {
        internal readonly string Page;
        internal readonly object Target;
        internal readonly float ScrollY;

        internal EditorHistoryEntry(string page, object target, float scrollY)
        {
            Page = page;
            Target = target;
            ScrollY = scrollY;
        }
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
        private readonly Stack<EditorHistoryEntry> _history =
            new Stack<EditorHistoryEntry>();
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
            // 公式詳細画面 Content は padding (0,0,0,10)。上10は NML 既定の残り
            layout.padding = new RectOffset(0, 0, 0, 10);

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
                // 戻るボタンでカテゴリ一覧へ帰れるようにする。
                // 離れた位置は無いので先頭（0）へ戻す
                _history.Push(new EditorHistoryEntry(parent, target, 0f));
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
            // 離れるページのスクロール位置を履歴へ残し、戻る時に復元する
            _history.Push(new EditorHistoryEntry(_page, _target,
                _panel != null ? _panel.CaptureScrollY() : 0f));
            _page = page;
            _target = target;
            _panel?.ResetSearch();
            Rebuild();
            ResetScrollToTop();
        }

        // 進む遷移ではスクロールを先頭へ戻す。本体はウィンドウ
        // 表示・タブ切替で必ずリセットするが、内部遷移では呼ばれず、
        // 長いページの下部から遷移すると次ページが途中から表示されて
        // 上部の「戻る」行が見えなかった。戻る遷移は履歴に残した
        // 離れた位置へ復元する（NativePanel.RestoreScrollY）。
        private void ResetScrollToTop()
        {
            if (_panel != null)
            {
                _panel.ResetScrollToTop();
                return;
            }
            ScrollWindow scrollWindow =
                GetComponentInParent<ScrollWindow>();
            scrollWindow?.resetScroll();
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
                    EditorHistoryEntry prev = _history.Pop();
                    _page = prev.Page;
                    _target = prev.Target;
                    _panel?.ResetSearch();
                    Rebuild();
                    // 先頭ではなく、そのページを離れた位置へ戻す
                    if (_panel != null)
                    {
                        _panel.RestoreScrollY(prev.ScrollY);
                    }
                    else
                    {
                        ResetScrollToTop();
                    }
                };
            }
            UpdateTitle();
            BuildPage(ui, _page, _target, onBack);
        }

        /// <summary>
        /// ページルーティングの共通実装。独自ウィンドウ（フォールバック）と
        /// 本体ウィンドウの鉛筆タブ内パネル（NativePanel）の両方から使う。
        /// 履歴・戻る・検索リセット・スクロール位置は呼び出し側が持ち、
        /// ここは「戻る行＋ページ本体」だけを構築する。
        /// </summary>
        internal static void BuildPage(IEditorUi ui, string page,
            object target, Action onBack)
        {
            // ホームは廃止。戻る先はカテゴリ一覧／対象の詳細画面だけにし、
            // どこから来たか分からなくなる経路を作らない。
            ui.AddNavRow(Loc.Get("alleditor_back", "戻る"), onBack, null, null);

            switch (page)
            {
                case "home":
                    BuildHome(ui);
                    break;
                case "unit":
                    UnitPages.BuildHome(ui, target as Actor);
                    break;
                case "unit_current":
                    UnitPages.BuildCurrent(ui, target as Actor);
                    break;
                case "unit_stats":
                    UnitPages.BuildUnitStats(ui, target as Actor);
                    break;
                case "unit_traits":
                    UnitPages.BuildUnitTraits(ui, target as Actor);
                    break;
                case "unit_appearance":
                    UnitPages.BuildAppearance(ui, target as Actor);
                    break;
                case "unit_equipment":
                    UnitPages.BuildEquipment(ui, target as Actor);
                    break;
                case "unit_affiliation":
                    UnitPages.BuildAffiliation(ui, target as Actor);
                    break;
                case "unit_profession":
                    UnitPages.BuildProfession(ui, target as Actor);
                    break;
                case "unit_inventory":
                    UnitPages.BuildInventory(ui, target as Actor);
                    break;
                case "unit_equipment_list":
                    UnitPages.BuildEquipmentList(ui, target as Actor);
                    break;
                case "unit_equipment_mods":
                    UnitPages.BuildEquipmentMods(ui, target as Actor);
                    break;
                case "unit_jobs":
                    UnitPages.BuildJobs(ui, target as Actor);
                    break;
                case "subspecies":
                    UnitPages.BuildSubspecies(ui, target as Subspecies);
                    break;
                case "subspecies_basic":
                    UnitPages.BuildSubspeciesBasic(ui, target as Subspecies);
                    break;
                case "subspecies_stats":
                    UnitPages.BuildSubspeciesStats(ui, target as Subspecies);
                    break;
                case "subspecies_deltas":
                    UnitPages.BuildSubspeciesDeltas(ui, target as Subspecies);
                    break;
                case "subspecies_traits":
                    UnitPages.BuildSubspeciesTraits(ui, target as Subspecies);
                    break;
                case "subspecies_birth_traits":
                    UnitPages.BuildSubspeciesBirthTraits(ui,
                        target as Subspecies);
                    break;
                case "subspecies_genes":
                    UnitPages.BuildSubspeciesGenes(ui, target as Subspecies);
                    break;
                case "subspecies_gene_pick":
                    UnitPages.BuildSubspeciesGenePick(ui,
                        target as Subspecies);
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
                    if (page != null && page.StartsWith("meta:"))
                    {
                        string[] parts = page.Split(':');
                        if (parts.Length >= 3)
                        {
                            // 所属サブページは meta:kind:affiliation:sub 形式
                            string category = string.Join(":",
                                parts, 2, parts.Length - 2);
                            MetaPages.BuildMetaCategory(ui, parts[1], category, target);
                        }
                        else if (parts.Length == 2)
                        {
                            MetaPages.BuildMetaDetail(ui, parts[1], target);
                        }
                        else
                        {
                            ui.AddLabel(page);
                        }
                    }
                    else if (page != null && page.StartsWith("unit_pick:"))
                    {
                        UnitPages.BuildAffiliationPick(ui, target as Actor,
                            page.Substring("unit_pick:".Length));
                    }
                    else
                    {
                        // 未知ページはラベル表示に落とす
                        ui.AddLabel(page ?? "");
                    }
                    break;
            }
        }

        /// <summary>ページ別タイトル（独自ウィンドウのフォールバック表示用）。</summary>
        private void UpdateTitle()
        {
            try
            {
                ScrollWindow scrollWindow =
                    GetComponentInParent<ScrollWindow>();
                if (scrollWindow == null || scrollWindow.titleText == null)
                {
                    return;
                }
                string pageTitle = PageTitle(_page);
                string title = pageTitle == null
                    ? Loc.Get("alleditor_title", "AllEditor")
                    : Loc.Get("alleditor_title", "AllEditor")
                        + " - " + pageTitle;
                // LocalizedText のキーは元のままにし、表示文字列だけ差し替える。
                // 言語切替でキー側へ戻っても、次の Rebuild で当て直される。
                scrollWindow.titleText.text = title;
            }
            catch (Exception)
            {
                // タイトル表示の失敗で編集自体は止めない
            }
        }

        private static string PageTitle(string page)
        {
            switch (page)
            {
                case null:
                case "home":
                    return null;
                case "unit":
                    return Loc.Get("alleditor_unit_title", "ユニット編集");
                case "unit_current":
                    return Loc.Get("alleditor_unit_current", "基本・現在値・回復");
                case "unit_stats":
                    return Loc.Get("alleditor_unit_stats_delta", "ステータス補正");
                case "unit_traits":
                    return Loc.Get("alleditor_unit_traits_forced", "特徴（強制）");
                case "unit_appearance":
                    return Loc.Get("alleditor_unit_appearance", "外見");
                case "unit_equipment":
                case "unit_equipment_list":
                case "unit_equipment_mods":
                    return Loc.Get("alleditor_unit_equipment_forced", "装備詳細・修飾子");
                case "unit_affiliation":
                    return Loc.Get("alleditor_unit_affiliation_section", "所属");
                case "unit_profession":
                    return Loc.Get("alleditor_unit_profession_job", "職業・仕事");
                case "unit_inventory":
                    return Loc.Get("alleditor_unit_inventory", "インベントリ");
                case "unit_jobs":
                    return Loc.Get("alleditor_unit_citizen_job", "仕事");
                case "subspecies":
                    return Loc.Get("alleditor_unit_subspecies", "亜種");
                case "subspecies_basic":
                    return Loc.Get("alleditor_category_keep_alive", "基本・保護");
                case "subspecies_stats":
                    return Loc.Get("alleditor_meta_stats", "累計統計");
                case "subspecies_deltas":
                    return Loc.Get("alleditor_unit_stats_delta", "ステータス補正");
                case "subspecies_traits":
                    return Loc.Get("alleditor_unit_traits_forced", "特徴（強制）");
                case "subspecies_birth_traits":
                    return Loc.Get("alleditor_unit_birth_traits_forced",
                        "出生特徴（強制）");
                case "subspecies_genes":
                case "subspecies_gene_pick":
                    return Loc.Get("alleditor_unit_genes", "遺伝子・染色体");
                case "world":
                    return Loc.Get("alleditor_world_title", "ワールド編集");
                case "world_era":
                    return Loc.Get("alleditor_world_era", "時代");
                case "world_info":
                    return Loc.Get("alleditor_world_info",
                        "ワールド名・説明・プレイヤー名・気分");
                default:
                    if (page.StartsWith("unit_pick:"))
                    {
                        return Loc.Get("alleditor_unit_affiliation_section", "所属");
                    }
                    if (page.StartsWith("meta:"))
                    {
                        string[] parts = page.Split(':');
                        if (parts.Length >= 2)
                        {
                            string kind = Loc.Get(
                                "alleditor_meta_" + parts[1], parts[1]);
                            if (parts.Length >= 3)
                            {
                                string category = string.Join(":",
                                    parts, 2, parts.Length - 2);
                                return kind + " / "
                                    + CategoryTitle(parts[1], category);
                            }
                            return kind;
                        }
                    }
                    return page;
            }
        }

        // MetaPages.CategoryLabel と同じキー対応（タイトル用に最小限複製）
        private static string CategoryTitle(string kind, string category)
        {
            if (category.StartsWith("affiliation:"))
            {
                string sub = category.Substring("affiliation:".Length);
                return Loc.Get("alleditor_meta_" + sub, sub);
            }
            switch (category)
            {
                case "basic":
                    if (kind == "culture")
                    {
                        return Loc.Get(
                            "alleditor_category_keep_alive_template",
                            "基本・保護・名前テンプレート");
                    }
                    if (kind == "alliance")
                    {
                        return Loc.Get(
                            "alleditor_category_alliance_keep",
                            "解散防止・強制同盟タイプ");
                    }
                    return Loc.Get("alleditor_category_keep_alive",
                        "基本・保護");
                case "members":
                    return Loc.Get(
                        "alleditor_meta_alliance_members_category",
                        "加盟・離脱");
                case "affiliation":
                    return Loc.Get("alleditor_meta_" + kind
                        + "_affiliation",
                        Loc.Get("alleditor_meta_affiliation", "所属"));
                default:
                    return Loc.Get("alleditor_meta_" + category, category);
            }
        }

        // ホームは廃止した。左のウィンドウ一覧から開かれた場合の受け皿で、
        // ここからは編集へ入らない。本来の入口は各詳細画面の鉛筆タブと
        // 都市資源・食料欄の「+」。
        private static void BuildHome(IEditorUi ui)
        {
            ui.AddHeader(Loc.Get("alleditor_title", "AllEditor"));
            if (World.world == null)
            {
                ui.AddLabel(Loc.Get("alleditor_meta_no_world",
                    "ワールドが読み込まれていません"));
                return;
            }
            ui.AddLabel(Loc.Get("alleditor_home_hint",
                "通常は各詳細画面の鉛筆タブから開いてください"));
        }

        // ---- IEditorUi は NativePanel へ委譲 ----

        public Text AddHeader(string text) => _panel.AddHeader(text);
        public Text AddLabel(string text) => _panel.AddLabel(text);
        public void AddDescriptionLabel(string text, string tooltipTitleKey,
            string tooltipDescriptionKey)
            => _panel.AddDescriptionLabel(text, tooltipTitleKey,
                tooltipDescriptionKey);
        public Text AddCategoryHeader(string text, string counter, Color color)
            => _panel.AddCategoryHeader(text, counter, color);
        public void AddButton(string label, Action onClick) => _panel.AddButton(label, onClick);
        public void AddButton(string label, Action onClick,
            Action<GameObject> tooltip)
            => _panel.AddButton(label, onClick, tooltip);
        public void AddSplitButtons(string[] labels, Action[] onClicks,
            bool[] selected = null, Sprite[] icons = null)
            => _panel.AddSplitButtons(labels, onClicks, selected, icons);
        public void AddRankRow(string label, Sprite icon,
            Action<GameObject> tooltip, int maxRank,
            Func<int, bool> isOn, Action<int> onToggle,
            Func<int, Action<GameObject>> rankTooltip = null)
            => _panel.AddRankRow(label, icon, tooltip, maxRank, isOn,
                onToggle, rankTooltip);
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
