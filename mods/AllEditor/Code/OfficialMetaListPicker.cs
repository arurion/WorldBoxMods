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
    /// ユニット・王国・都市・文化・宗教・派閥・言語・亜種・同盟・家族・軍団・
    /// 戦争・陰謀・アイテムの選択リストをバニラと同じ見た目（バナー・種族
    /// アイコン・国名色・王アバター・人口/都市/軍勢等）で構築するヘルパー。
    ///
    /// ユニット行はお気に入りユニット一覧の行（list_element_favorites /
    /// PrefabUnitElement: アバター＋王国/派閥バナー＋役職背景、名前、性別・
    /// 種族アイコン、HPバー、年齢/レベル/キル）をそのまま使い、公式行に
    /// 無い「亜種・職業/役職・所属都市/王国・名声」だけを下段サブ行
    /// （行高 30.76 + 12）として足す。メタ行は公式実寸（幅210・高さ31前後、
    /// 戦争のみ70）のまま変えない。
    ///
    /// 検証基準:
    /// - Assembly-CSharp: ListWindow.cs (_list_element_prefab)
    /// - Assembly-CSharp: ListWindowLibrary.cs (list_* ID 一覧。
    ///   list_favorite_units=WindowFavorites、list_favorite_items)
    /// - Assembly-CSharp: WindowListElementBase.cs (click / OnDisable /
    ///   OnPointerMove)、PrefabUnitElement.cs (show: avatarElement.show /
    ///   health_bar / text_level / text_kills / text_age / icon_sex)
    /// - Assembly-CSharp: UiUnitAvatarElement.cs (show: UnitAvatarLoader.load
    ///   ＋王国/派閥バナー＋王/領主/隊長背景)、UnitAvatarLoader.cs
    ///   (DynamicActorSpriteCreatorUI.getContainerForUI 経由)
    /// - prefab 実物: list_element_*.prefab（全て幅210、高さ30.76〜32、
    ///   list_element_war のみ210×70。ユニット行は左36pxがアバター欄、
    ///   Top=名前行15px、Icons=HP/年齢/レベル/キル行15.88px）
    /// </summary>
    public static class OfficialMetaListPicker
    {
        // ユニット行の下段サブ行（亜種・職業/役職・所属・名声）の高さ。
        // 公式行の文字行は Top 15px / Icons 15.88px、数値テキストは
        // fontSize6 なので、サブ行は fontSize6 で12pxに収める。
        private const float UnitSublineHeight = 12f;
        private const string UnitSublineName = "AllEditorUnitSubline";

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
                // ユニット専用の一覧はお気に入りユニット（PrefabUnitElement 行）
                case "unit": return "list_favorite_units";
                case "item": return "list_favorite_items";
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

            // 実寸を LayoutElement へも申告する。親 body は
            // childControlHeight=true なので、申告が無いと行高が
            // プレハブ実寸（31前後／戦争70）からずれる環境があり得る。
            // ユニット行だけ所属サブ行ぶん（12px）高くする。
            RectTransform rt = row.GetComponent<RectTransform>();
            if (rt != null)
            {
                float width = overrideWidth.HasValue
                    ? overrideWidth.Value : rt.sizeDelta.x;
                float height = rt.sizeDelta.y
                    + (meta is Actor ? UnitSublineHeight : 0f);
                LayoutElement le = row.GetComponent<LayoutElement>()
                    ?? row.AddComponent<LayoutElement>();
                if (width > 0f)
                {
                    le.preferredWidth = width;
                    le.minWidth = width;
                }
                if (height > 0f)
                {
                    le.preferredHeight = height;
                    le.minHeight = height;
                }
                rt.sizeDelta = new Vector2(width, height);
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
        /// 公式行へ実体を流し込む。メタ行は WindowListElementBase の
        /// show、ユニット行は PrefabUnitElement.show（どちらも internal
        /// のためリフレクション）。
        ///
        /// 強制編集で壊れた実体（範囲外の表現型、所属王国なし等）では
        /// アバター生成（UnitAvatarLoader → DynamicActorSpriteCreatorUI）
        /// やバナー生成が例外を出し得る。1行の失敗で一覧全体の構築を
        /// 落とさないよう、ここで握って名前・数値・サブ行だけでも出す。
        /// </summary>
        private static void PopulateMetaRow(GameObject row, NanoObject meta)
        {
            if (row == null || meta == null || !meta.isAlive())
                return;

            try
            {
                MonoBehaviour[] behaviours = row.GetComponents<MonoBehaviour>();
                foreach (MonoBehaviour mb in behaviours)
                {
                    if (mb == null)
                        continue;

                    Type t = mb.GetType();
                    bool isUnitRow = mb is PrefabUnitElement;
                    if (!isUnitRow && !IsWindowListElement(t))
                        continue;

                    MethodInfo showMethod = AccessTools.Method(t, "show",
                            new[] { meta.GetType() })
                        ?? AccessTools.Method(t, "show");
                    if (showMethod != null)
                    {
                        try
                        {
                            showMethod.Invoke(mb, new object[] { meta });
                        }
                        catch (Exception e)
                        {
                            Debug.LogWarning("[AllEditor] show() 呼出失敗 ("
                                + t.Name + "): " + e.Message);
                            if (isUnitRow && meta is Actor actor)
                                FillUnitRowFallback(
                                    (PrefabUnitElement)mb, actor);
                        }
                    }
                    break;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AllEditor] 公式行の流し込み失敗: "
                    + e.Message);
            }

            if (meta is Actor unit)
            {
                try
                {
                    UpdateUnitSubline(row, unit);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[AllEditor] ユニットサブ行失敗: "
                        + e.Message);
                }
            }
        }

        /// <summary>
        /// PrefabUnitElement.show がアバター生成等で途中失敗した場合の
        /// 埋め戻し。show の順序は名前→アバター→HP→レベル/キル/年齢
        /// なので、アバターで落ちると数値が空のまま残る。アバター欄は
        /// 壊れた絵を出さないよう隠し、名前・HP・数値だけ公式欄へ入れる。
        /// </summary>
        private static void FillUnitRowFallback(PrefabUnitElement element,
            Actor actor)
        {
            try
            {
                if (element.avatarElement != null)
                    element.avatarElement.gameObject.SetActive(false);
                if (element.unitName != null)
                    element.unitName.text = actor.getName();
                if (element.health_bar != null)
                    element.health_bar.setBar(actor.getHealth(),
                        actor.getMaxHealth(), "");
                if (element.text_level != null)
                    element.text_level.setValue(actor.level);
                if (element.text_kills != null)
                    element.text_kills.setValue(actor.data.kills);
                if (element.text_age != null)
                    element.text_age.setValue(actor.getAge());
            }
            catch (Exception)
            {
                // 埋め戻し自体の失敗では一覧を止めない
            }
        }

        /// <summary>
        /// ユニット行の下段サブ行。公式ユニット行に無い
        /// 「亜種・職業/役職 / 所属都市・王国 / 名声」を1行で足す。
        /// 配置は prefab 実測に合わせる: 左36pxがアバター欄で、
        /// Top/Icons は x=36 から幅174（210-36）。サブ行も同じ
        /// x=36・幅174・下端12pxに置き、レイアウトには参加させない
        /// （行高は SpawnPickerRow が +12 済み）。
        /// </summary>
        private static void UpdateUnitSubline(GameObject row, Actor actor)
        {
            Transform found = row.transform.Find(UnitSublineName);
            Text text;
            if (found == null)
            {
                var obj = new GameObject(UnitSublineName,
                    typeof(RectTransform), typeof(Text),
                    typeof(LayoutElement));
                obj.transform.SetParent(row.transform, false);
                obj.transform.localScale = Vector3.one;
                RectTransform rect = obj.GetComponent<RectTransform>();
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.zero;
                rect.pivot = Vector2.zero;
                rect.anchoredPosition = new Vector2(36f, 0f);
                rect.sizeDelta = new Vector2(174f, UnitSublineHeight);
                obj.GetComponent<LayoutElement>().ignoreLayout = true;

                // 行高を足したぶん中央アンカーのアバターが下へずれる
                // ので、公式行（名前/数値の2行）側へ寄せ戻す
                PrefabUnitElement unitElement =
                    row.GetComponent<PrefabUnitElement>();
                if (unitElement != null
                    && unitElement.avatarElement != null)
                {
                    RectTransform avatarRect = unitElement.avatarElement
                        .GetComponent<RectTransform>();
                    if (avatarRect != null)
                    {
                        Vector2 pos = avatarRect.anchoredPosition;
                        pos.y += UnitSublineHeight / 2f;
                        avatarRect.anchoredPosition = pos;
                    }
                }

                text = obj.GetComponent<Text>();
                // フォントは公式行の名前テキストから写す（言語切替で
                // 本体が差し替えるフォントに追随させるため、固定の
                // フォントアセットは持たない）
                PrefabUnitElement element =
                    row.GetComponent<PrefabUnitElement>();
                Text nameText = element != null ? element.unitName : null;
                text.font = nameText != null && nameText.font != null
                    ? nameText.font
                    : LocalizedTextManager.current_font;
                text.fontSize = 6;
                text.resizeTextForBestFit = true;
                text.resizeTextMinSize = 4;
                text.resizeTextMaxSize = 6;
                text.alignment = TextAnchor.MiddleLeft;
                text.horizontalOverflow = HorizontalWrapMode.Wrap;
                text.verticalOverflow = VerticalWrapMode.Truncate;
                text.supportRichText = false;
                // 公式数値テキスト（#FF9B1C 系）より一段落とした白。
                // 名前（王国色）と数値のどちらとも競合させない
                text.color = new Color(0.92f, 0.92f, 0.92f, 1f);
                text.raycastTarget = false;
            }
            else
            {
                text = found.GetComponent<Text>();
            }
            if (text != null)
                text.text = ActorInfoLabel(actor);
        }

        private static string LocText(string key, string fallback)
        {
            return Loc.Get(key, fallback);
        }

        private static string SafeName(NanoObject obj)
        {
            if (obj == null || !obj.isAlive())
                return null;
            string name = obj.name;
            return string.IsNullOrEmpty(name) ? null : name;
        }

        /// <summary>亜種名。亜種が無ければ種族（ActorAsset）の翻訳名。</summary>
        public static string ActorSubspeciesLabel(Actor actor)
        {
            if (actor == null)
                return null;
            string name = SafeName(actor.subspecies);
            if (name != null)
                return name;
            try
            {
                if (actor.asset != null)
                {
                    string translated = actor.asset.getTranslatedName();
                    if (!string.IsNullOrEmpty(translated))
                        return translated;
                    return actor.asset.id;
                }
            }
            catch (Exception)
            {
                // 翻訳名が取れない種族でも行は出す
            }
            return null;
        }

        /// <summary>
        /// 役職・職業・仕事の表示。役職は公式表記（王・領主・派閥長・
        /// 隊長・家長）。職業が市民で仕事があれば仕事名を優先し、
        /// 役職がある場合は職業名（王/領主）と重ねない。戦士＋隊長
        /// のような併存は両方出す。
        /// </summary>
        public static string ActorRoleLabel(Actor actor)
        {
            if (actor == null)
                return null;
            var parts = new List<string>();
            try
            {
                if (actor.isKing())
                    parts.Add(LocText("alleditor_meta_king", "王"));
                if (actor.isCityLeader())
                    parts.Add(LocText("alleditor_meta_leader", "領主"));
                if (actor.hasClan() && actor.clan.getChief() == actor)
                    parts.Add(LocText("alleditor_meta_chief", "派閥長"));
                if (actor.is_army_captain)
                    parts.Add(LocText("alleditor_meta_captain", "隊長"));
                if (actor.family != null
                    && actor.family.getAlpha() == actor)
                    parts.Add(LocText("alleditor_meta_alpha", "家長"));

                switch (actor.getProfession())
                {
                    case UnitProfession.Warrior:
                        parts.Insert(0, LocText(
                            "alleditor_unit_profession_name_warrior",
                            "戦士"));
                        break;
                    case UnitProfession.Unit:
                        if (actor.citizen_job != null)
                        {
                            parts.Add(LocText(
                                "alleditor_unit_job_"
                                    + actor.citizen_job.id,
                                actor.citizen_job.id));
                        }
                        else if (parts.Count == 0)
                        {
                            parts.Add(LocText(
                                "alleditor_unit_profession_name_unit",
                                "一般市民"));
                        }
                        break;
                    case UnitProfession.King:
                        if (parts.Count == 0)
                            parts.Add(LocText("alleditor_meta_king", "王"));
                        break;
                    case UnitProfession.Leader:
                        if (parts.Count == 0)
                            parts.Add(LocText(
                                "alleditor_meta_leader", "領主"));
                        break;
                }
            }
            catch (Exception)
            {
                // 役職判定の失敗では空にして他情報を優先する
            }
            return parts.Count == 0 ? null : string.Join("・", parts);
        }

        /// <summary>
        /// ユニット行サブ行とテキスト行フォールバック共用の情報文。
        /// 「亜種・職業/役職 / 都市／王国 / 名声N」。レベル・年齢・
        /// キル・HPは公式行のアイコン欄にあるためここには入れない。
        /// </summary>
        public static string ActorInfoLabel(Actor actor)
        {
            if (actor == null)
                return "";
            var segments = new List<string>();
            var head = new List<string>();
            string subspecies = ActorSubspeciesLabel(actor);
            if (subspecies != null)
                head.Add(subspecies);
            string role = ActorRoleLabel(actor);
            if (role != null)
                head.Add(role);
            if (head.Count > 0)
                segments.Add(string.Join("・", head));

            var affiliation = new List<string>();
            string city = SafeName(actor.city);
            if (city != null)
                affiliation.Add(city);
            string kingdom = SafeName(actor.kingdom);
            if (kingdom != null)
                affiliation.Add(kingdom);
            if (affiliation.Count > 0)
                segments.Add(string.Join("／", affiliation));

            try
            {
                segments.Add(LocText("alleditor_meta_renown", "名声")
                    + actor.data.renown);
            }
            catch (Exception)
            {
            }
            return string.Join(" / ", segments);
        }

        /// <summary>
        /// 検索用ラベル。名前だけでなく、行に同時表示される関連名
        /// （所属・王/領主/派閥長/隊長/家長・亜種・職業等）でも
        /// 絞り込めるようにする。表示には使わない。
        /// </summary>
        public static string SearchLabel(NanoObject meta)
        {
            if (meta == null)
                return "";
            var parts = new List<string>();
            Action<string> add = value =>
            {
                if (!string.IsNullOrEmpty(value) && !parts.Contains(value))
                    parts.Add(value);
            };
            try
            {
                add(meta.name);
                switch (meta)
                {
                    case Actor actor:
                        add(ActorInfoLabel(actor));
                        add(SafeName(actor.clan));
                        add(SafeName(actor.culture));
                        add(SafeName(actor.language));
                        add(SafeName(actor.religion));
                        add(SafeName(actor.family));
                        add(SafeName(actor.army));
                        add("Lv" + actor.level);
                        break;
                    case Kingdom kingdom:
                        add(SafeName(kingdom.king));
                        add(SafeName(kingdom.capital));
                        add(SafeName(kingdom.culture));
                        add(SafeName(kingdom.getAlliance()));
                        break;
                    case City city:
                        add(SafeName(city.kingdom));
                        add(SafeName(city.leader));
                        add(SafeName(city.culture));
                        break;
                    case Clan clan:
                        add(SafeName(clan.getChief()));
                        break;
                    case Alliance alliance:
                        foreach (Kingdom member in alliance.kingdoms_list)
                            add(SafeName(member));
                        break;
                    case Army army:
                        add(SafeName(army.getCity()));
                        add(SafeName(army.getKingdom()));
                        add(SafeName(army.getCaptain()));
                        break;
                    case Family family:
                        add(SafeName(family.getAlpha()));
                        break;
                    case Subspecies subspecies:
                        try
                        {
                            add(subspecies.getActorAsset()
                                .getTranslatedName());
                        }
                        catch (Exception)
                        {
                        }
                        break;
                    case War war:
                        foreach (Kingdom member in war.getAttackers())
                            add(SafeName(member));
                        foreach (Kingdom member in war.getDefenders())
                            add(SafeName(member));
                        break;
                    case Plot plot:
                        add(SafeName(plot.getAuthor()));
                        break;
                    case Item item:
                        add(SafeName(item.getActor()));
                        add(SafeName(item.getCity()));
                        add(item.asset != null ? item.asset.id : null);
                        break;
                }
            }
            catch (Exception)
            {
                // 関連名の取得失敗では名前だけの検索に戻す
            }
            return string.Join(" ", parts);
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
                // interactable=false でも Graphic のレイキャストは残り、
                // 子ボタン（バナー等）の範囲だけ親行クリックが届かなくなる。
                // BannerGeneric.Start が後から clickAction を足しても
                // 押せないよう、見た目を残したままレイキャストを切る
                Graphic[] graphics = btn.GetComponentsInChildren<Graphic>(true);
                foreach (Graphic g in graphics)
                {
                    if (g != null)
                        g.raycastTarget = false;
                }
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
}
