using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace AllEditor
{
    /// <summary>
    /// 公式 ListWindow の行プレハブ（KingdomListElement 等）を安全に流用し、
    /// 王国・都市・文化・宗教・氏族・言語・亜種・同盟・軍団の選択リストを
    /// バニラと同じ見た目（バナー・種族アイコン・国名色・王アバター・人口/都市/軍勢）で構築するヘルパー。
    ///
    /// 検証基準:
    /// - Assembly-CSharp: ListWindow.cs:74 (_list_element_prefab)
    /// - Assembly-CSharp: ListWindowLibrary.cs:12-130 (list_* ID 一覧)
    /// - Assembly-CSharp: WindowListElementBase.cs:55-111 (click / OnDisable / OnPointerMove)
    /// - Assembly-CSharp: KingdomListElement.cs:20-61 (buttonCapital / buttonKing / show)
    /// - AllEditor HEAD: 3882922
    /// </summary>
    public static class OfficialMetaListPicker
    {
        private static readonly Dictionary<string, GameObject> _prefabCache =
            new Dictionary<string, GameObject>();

        private static readonly FieldInfo _listElementPrefabField =
            AccessTools.Field(typeof(ListWindow), "_list_element_prefab");

        /// <summary>AllEditor の kind 文字列から公式 ListWindow ID へ変換する。</summary>
        public static string GetListWindowId(string kind)
        {
            switch (kind)
            {
                case "kingdom": return "list_kingdoms";
                case "city": return "list_cities";
                case "culture": return "list_cultures";
                case "religion": return "list_religions";
                case "clan": return "list_clans";
                case "language": return "list_languages";
                case "subspecies": return "list_subspecies";
                case "alliance": return "list_alliances";
                case "army": return "list_armies";
                case "family": return "list_families";
                case "war": return "list_wars";
                case "plot": return "list_plots";
                default: return null;
            }
        }

        /// <summary>
        /// 公式 ListWindow の _list_element_prefab をキャッシュ取得する。
        /// ウィンドウをまだ一度も開いていない状態でも Resources.Load だけで安全に取得する。
        /// </summary>
        public static GameObject GetRowPrefab(string kind)
        {
            string windowId = GetListWindowId(kind);
            if (string.IsNullOrEmpty(windowId))
                return null;

            if (_prefabCache.TryGetValue(windowId, out GameObject cached) && cached != null)
                return cached;

            if (_listElementPrefabField == null)
                return null;

            GameObject found = null;

            // 1) 未生成のウィンドウを無駄に Instantiate しないため Resources.Load を先に試す
            ScrollWindow windowPrefab = Resources.Load<ScrollWindow>("windows/" + windowId);
            if (windowPrefab != null)
            {
                ListWindow listWin = windowPrefab.GetComponent<ListWindow>();
                if (listWin != null)
                    found = _listElementPrefabField.GetValue(listWin) as GameObject;
            }

            // 2) 既に生成済み / Preloader 経路にだけある場合のフォールバック
            if (found == null)
            {
                try
                {
                    ScrollWindow live = ScrollWindow.get(windowId);
                    if (live != null)
                    {
                        ListWindow listWin = live.GetComponent<ListWindow>();
                        if (listWin != null)
                            found = _listElementPrefabField.GetValue(listWin) as GameObject;
                    }
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[AllEditor] ListWindow プレハブ取得失敗 (" + windowId + "): " + e.Message);
                }
            }

            if (found != null)
                _prefabCache[windowId] = found;

            return found;
        }

        /// <summary>
        /// 指定コンテナへ公式リスト行（KingdomListElement 等）を生成し、
        /// ピッカー／編集ターゲット選択モードへ安全に差し替える。
        /// </summary>
        /// <returns>生成に成功した GameObject。プレハブ未取得時は null（既存テキスト行へフォールバック可能）。</returns>
        public static GameObject SpawnPickerRow<TMeta>(
            Transform parent,
            string kind,
            TMeta meta,
            bool isSelected,
            Action<TMeta> onSelect,
            float? overrideWidth = null,
            bool showSelectedHighlight = true)
            where TMeta : NanoObject
        {
            if (parent == null || meta == null || !meta.isAlive())
                return null;

            GameObject prefab = GetRowPrefab(kind);
            if (prefab == null)
                return null;

            GameObject row = UnityEngine.Object.Instantiate(prefab, parent, false);
            row.name = "AllEditorOfficialRow_" + kind + "_" + meta.id;
            row.transform.localScale = Vector3.one;
            row.SetActive(true);

            // 幅を AllEditor の Content 幅（例: 210f）へ合わせたい場合のみ調整
            RectTransform rt = row.GetComponent<RectTransform>();
            if (rt != null && overrideWidth.HasValue)
            {
                LayoutElement le = row.GetComponent<LayoutElement>() ?? row.AddComponent<LayoutElement>();
                le.preferredWidth = overrideWidth.Value;
                le.minWidth = overrideWidth.Value;
                rt.sizeDelta = new Vector2(overrideWidth.Value, rt.sizeDelta.y);
            }

            // 【落とし穴1 & 4 対策】OnDisable() で meta_object が null に戻されるのと、
            // 再描画直前のツールチップ残留を防ぐ
            Tooltip.hideTooltip();
            PopulateMetaRow(row, meta);

            // 【落とし穴2 対策】WindowListElementBase.click() が詳細ウィンドウへ強制遷移するのを止め、
            // ピッカー用コールバックへ差し替える
            Button rootButton = row.GetComponent<Button>();
            if (rootButton != null)
            {
                rootButton.onClick = new Button.ButtonClickedEvent();
                TMeta captured = meta;
                rootButton.onClick.AddListener(() =>
                {
                    Tooltip.hideTooltip();
                    onSelect?.Invoke(captured);
                });
            }

            // 【落とし穴3 対策】KingdomListElement 内の buttonCapital / buttonKing が
            // 親ボタンのクリックを横取りして王/首都ウィンドウへ飛ぶのを防ぐ
            DisableChildSubButtons(row);

            // 選択中の行を視覚的に示す（公式色 #41D65C 系の控えめな枠）
            if (showSelectedHighlight && isSelected)
                ApplySelectedHighlight(row);

            // OnEnable 再発生時に meta_object が消えた状態を防ぐ再バインド部品
            RebindGuard guard = row.GetComponent<RebindGuard>() ?? row.AddComponent<RebindGuard>();
            guard.Setup(() => PopulateMetaRow(row, meta));

            return row;
        }

        /// <summary>
        /// 汎用 show(pObject) を呼ぶ。
        /// WindowListElementBase&lt;T, TData&gt;.show は internal override のため、
        /// 派生クラス（KingdomListElement 等）に対してリフレクションで呼び出す。
        /// </summary>
        private static void PopulateMetaRow(GameObject row, NanoObject meta)
        {
            if (row == null || meta == null || !meta.isAlive())
                return;

            MonoBehaviour[] behaviours = row.GetComponents<MonoBehaviour>();
            foreach (MonoBehaviour mb in behaviours)
            {
                if (mb == null)
                    continue;

                Type t = mb.GetType();
                if (!IsWindowListElement(t))
                    continue;

                MethodInfo showMethod = AccessTools.Method(t, "show", new[] { meta.GetType() })
                                     ?? AccessTools.Method(t, "show");
                if (showMethod != null)
                {
                    try
                    {
                        showMethod.Invoke(mb, new object[] { meta });
                    }
                    catch (Exception e)
                    {
                        Debug.LogWarning("[AllEditor] show() 呼出失敗 (" + t.Name + "): " + e.Message);
                    }
                }
                break;
            }
        }

        private static bool IsWindowListElement(Type type)
        {
            for (Type cur = type; cur != null; cur = cur.BaseType)
            {
                if (cur.IsGenericType &&
                    cur.GetGenericTypeDefinition() == typeof(WindowListElementBase<,>))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// 行内部のサブボタン（KingdomListElement.buttonCapital / buttonKing など）を
        /// 非対話化して行クリックを統一する。見た目のアイコンは残す。
        /// </summary>
        private static void DisableChildSubButtons(GameObject row)
        {
            KingdomListElement kingdomRow = row.GetComponent<KingdomListElement>();
            if (kingdomRow != null)
            {
                MuteInteractive(kingdomRow.buttonCapital);
                MuteInteractive(kingdomRow.buttonKing);
            }

            Button[] childButtons = row.GetComponentsInChildren<Button>(true);
            foreach (Button btn in childButtons)
            {
                if (btn == null || btn.gameObject == row)
                    continue;

                btn.interactable = false;
                btn.onClick = new Button.ButtonClickedEvent();
            }
        }

        private static void MuteInteractive(GameObject go)
        {
            if (go == null)
                return;

            Button btn = go.GetComponent<Button>();
            if (btn != null)
            {
                btn.interactable = false;
                btn.onClick = new Button.ButtonClickedEvent();
            }

            Graphic[] graphics = go.GetComponentsInChildren<Graphic>(true);
            foreach (Graphic g in graphics)
            {
                if (g != null)
                    g.raycastTarget = false;
            }
        }

        private static void ApplySelectedHighlight(GameObject row)
        {
            Outline outline = row.GetComponent<Outline>() ?? row.AddComponent<Outline>();
            outline.effectColor = new Color(0.25f, 0.84f, 0.36f, 0.9f);
            outline.effectDistance = new Vector2(1.5f, 1.5f);
            outline.enabled = true;
        }

        /// <summary>
        /// 再表示時（タブ切替・スクロール再利用・非アクティブ復帰）に
        /// WindowListElementBase.OnDisable() が消した meta_object を復元する。
        /// </summary>
        private sealed class RebindGuard : MonoBehaviour
        {
            private Action _rebind;

            public void Setup(Action rebind)
            {
                _rebind = rebind;
            }

            private void OnEnable()
            {
                _rebind?.Invoke();
            }

            private void OnDisable()
            {
                Tooltip.hideTooltip();
            }
        }
    }

    /// <summary>
    /// EditorWindow.BuildHome() で「ユニット未選択 / ワールド未読込」のまま
    /// ボタンが押せてしまう問題を防ぐ最小ガード例。
    /// </summary>
    public static class HomeNavigationGuard
    {
        public static bool CanOpenWorld() => World.world != null;

        public static bool CanOpenUnit(out Actor selected)
        {
            selected = SelectedUnit.unit;
            return World.world != null && selected != null && !selected.isRekt();
        }

        public static bool CanOpenMeta(string kind, out NanoObject selected)
        {
            selected = null;
            if (World.world == null)
                return false;

            switch (kind)
            {
                case "kingdom": selected = SelectedMetas.selected_kingdom; break;
                case "city": selected = SelectedMetas.selected_city; break;
                case "culture": selected = SelectedMetas.selected_culture; break;
                case "religion": selected = SelectedMetas.selected_religion; break;
                case "clan": selected = SelectedMetas.selected_clan; break;
                case "language": selected = SelectedMetas.selected_language; break;
                case "subspecies": selected = SelectedMetas.selected_subspecies; break;
                case "alliance": selected = SelectedMetas.selected_alliance; break;
                case "army": selected = SelectedMetas.selected_army; break;
                default: return false;
            }
            return selected != null && selected.isAlive();
        }

        /// <summary>
        /// BuildHome 差し替え案:
        /// - 対象が未選択のボタンは押せない状態（interactable = false）＋理由表示
        /// - 「編集対象が選ばれている時だけ」ショートカットを出す
        /// </summary>
        public static void BuildSafeHome(IEditorUi ui)
        {
            ui.AddHeader(Loc.Get("alleditor_title", "AllEditor"));

            if (!CanOpenWorld())
            {
                ui.AddLabel(Loc.Get("alleditor_meta_no_world", "ワールドが読み込まれていません"));
                return;
            }

            if (CanOpenUnit(out Actor unit))
            {
                ui.AddButton(
                    Loc.Get("alleditor_unit", "ユニット編集") + ": " + unit.getName(),
                    () => ui.ShowPage("unit", unit));
            }
            else
            {
                ui.AddLabel(Loc.Get("alleditor_unit_unselected", "ユニット編集（マップ上で選択すると有効）"));
            }

            ui.AddButton(
                Loc.Get("alleditor_meta", "王国・都市・文化など"),
                () => ui.ShowPage("meta"));

            ui.AddButton(
                Loc.Get("alleditor_world", "ワールド編集"),
                () => ui.ShowPage("world"));
        }
    }
}
