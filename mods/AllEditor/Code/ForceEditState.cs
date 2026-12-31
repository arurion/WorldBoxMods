using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace AllEditor
{
    /// <summary>
    /// 画面単位の「強制編集する」トグル対象スコープ。
    /// 独自メニュー（編集タブ・鉛筆ボタン）とは完全に独立させ、
    /// 公式画面が存在する編集経路だけを画面単位で ON/OFF する。
    /// </summary>
    public enum ForceScope
    {
        Global,
        ActorTraits,
        SubspeciesBirthTraits,
        SubspeciesTraits,
        SubspeciesGenes,
        Equipment,
        Plots,
        CultureTraits,
        LanguageTraits,
        ClanTraits,
        ReligionTraits,
        KingdomTraits,
        WorldLaws,
    }

    /// <summary>
    /// 画面別「強制編集する」状態管理。
    /// 未設定スコープは config の force_edit を既定値として返すため、
    /// 従来の LockUnlock.Force() とも後方互換を保つ。
    /// </summary>
    public static class ForceEditState
    {
        private static readonly Dictionary<ForceScope, bool> Overrides =
            new Dictionary<ForceScope, bool>();

        public static bool IsOn(ForceScope scope)
        {
            if (scope != ForceScope.Global && Overrides.TryGetValue(scope, out bool value))
            {
                return value;
            }
            return LockUnlock.Force();
        }

        public static void Set(ForceScope scope, bool enabled, MonoBehaviour editor = null)
        {
            Overrides[scope] = enabled;
            RefreshEditor(scope, editor);
        }

        public static bool Toggle(ForceScope scope, MonoBehaviour editor = null)
        {
            bool next = !IsOn(scope);
            Set(scope, next, editor);
            return next;
        }

        public static void ClearAllOverrides()
        {
            Overrides.Clear();
        }

        // ---- 実行中コンテキストのスコープ ----
        // Config.hasPremium 差し替え先や isAvailable のように、呼び出し元
        // 画面を引数で受け取れない判定が「今どの公式画面の操作中か」を
        // 知るためのスタック。エディタクリック・再描画・遺伝子操作・
        // 世界法則クリックの Prefix/Finalizer で Push/Pop する。
        // 空（Global）の間は従来どおり config の force_edit を見る。
        // 判定は並行ジョブからも呼ばれ得るためスタックはスレッドごとに
        // 分ける（メイン側の操作中スコープが並行側へ漏れないようにする）。
        // ThreadStatic フィールドの初期化子は最初のスレッドでしか走ら
        // ないため、リストは遅延生成する。
        [ThreadStatic]
        private static List<ForceScope> _scopeStack;

        private static List<ForceScope> ScopeStack
        {
            get
            {
                if (_scopeStack == null)
                {
                    _scopeStack = new List<ForceScope>();
                }
                return _scopeStack;
            }
        }

        public static ForceScope CurrentScope
        {
            get
            {
                List<ForceScope> stack = ScopeStack;
                return stack.Count > 0
                    ? stack[stack.Count - 1]
                    : ForceScope.Global;
            }
        }

        public static void PushScope(ForceScope scope)
        {
            ScopeStack.Add(scope);
        }

        public static void PopScope()
        {
            List<ForceScope> stack = ScopeStack;
            if (stack.Count > 0)
            {
                stack.RemoveAt(stack.Count - 1);
            }
        }

        /// <summary>現在コンテキストでの強制可否。</summary>
        public static bool IsOnCurrent()
        {
            return IsOn(CurrentScope);
        }

        public static ForceScope ScopeOfEditor(object editor)
        {
            if (editor == null) return ForceScope.Global;
            if (editor is ActorTraitsEditor) return ForceScope.ActorTraits;
            if (editor is SubspeciesBirthTraitsEditor) return ForceScope.SubspeciesBirthTraits;
            if (editor is SubspeciesTraitsEditor) return ForceScope.SubspeciesTraits;
            if (editor is GeneEditor) return ForceScope.SubspeciesGenes;
            if (editor is EquipmentEditor) return ForceScope.Equipment;
            if (editor is PlotsEditor) return ForceScope.Plots;
            if (editor is CultureTraitsEditor) return ForceScope.CultureTraits;
            if (editor is LanguageTraitsEditor) return ForceScope.LanguageTraits;
            if (editor is ClanTraitsEditor) return ForceScope.ClanTraits;
            if (editor is ReligionTraitsEditor) return ForceScope.ReligionTraits;
            if (editor is KingdomTraitsEditor) return ForceScope.KingdomTraits;
            if (editor is WorldLawsWindow) return ForceScope.WorldLaws;
            return ForceScope.Global;
        }

        private static void RefreshEditor(ForceScope scope, MonoBehaviour editor)
        {
            try
            {
                if (editor == null) return;

                // can_be_given 等のアセットフラグをスコープ状態へ先に同期する
                // （SyncAssetFlags はライブラリごとにスコープ判定する）
                LockUnlock.SyncAssetFlags();

                if (editor is GeneEditor geneEditor)
                {
                    // OfficialGeneForce の再描画（empty ボタン・特殊座ボタン・操作バー）。
                    // reloadButtons の Postfix（FixReloadButtons）でも empty は
                    // 当て直されるが、操作バーの表示切替は EnsureControls 側。
                    MethodInfo reload = AccessTools.Method(typeof(GeneEditor), "reloadButtons");
                    reload?.Invoke(geneEditor, null);
                    OfficialGeneForce.EnsureEmptyButton(geneEditor);
                    OfficialGeneForce.EnsureControls(geneEditor);
                    Chromosome chrom = LockUnlock.GetFieldValue(geneEditor, "_selected_chromosome") as Chromosome;
                    if (chrom != null)
                    {
                        // OFF へ戻したとき増幅・空虚座のアイコン再表示も消える
                        geneEditor.showGenes(chrom);
                    }
                    OfficialGeneForce.ReselectNormalIfSpecial(geneEditor);
                    return;
                }

                if (editor is EquipmentEditor equipmentEditor)
                {
                    RefreshEquipmentEditor(equipmentEditor);
                    return;
                }

                if (editor is BaseAugmentationsEditor augEditor)
                {
                    augEditor.reloadButtons();
                    return;
                }

                if (scope == ForceScope.WorldLaws && editor is WorldLawsWindow)
                {
                    // 法則ボタンの表示状態は OnEnable 時に決まるため、
                    // 表示中ウィンドウへ OnEnable を当て直す
                    MethodInfo onEnable = AccessTools.Method(
                        typeof(WorldLawsWindow), "OnEnable");
                    onEnable?.Invoke(editor, null);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AllEditor] ForceEditState.RefreshEditor failed (" + scope + "): " + e);
            }
        }

        /// <summary>
        /// 装備エディタの表示を強制編集スコープの実値へ同期する。
        /// 本体 EquipmentEditor.OnEnable は、装備の雨でなければ
        /// Actor.canEditEquipment()（= asset.use_items）が false の
        /// とき即 return し、候補ボタンの有効化・基底 OnEnable
        /// （reloadButtons / checkEnabledGroups / updateStats）を
        /// 一切行わない（本体ソース確認済み）。canEditEquipment の
        /// パッチは全体 force_edit か装備所持でしか開かないため、
        /// スコープ単独 ON の装備不可種族では OnEnable を当て直しても
        /// 候補が組み立てられず、逆に OFF へ戻すと表示中の候補が
        /// 古いまま残ってクリックできてしまう。
        /// その経路だけ本体 OnEnable と同じ手順を手で当てる:
        /// ON は候補を canEditItem（スコープ ON で全許可）どおり
        /// 有効化して再描画、OFF は候補を全て隠してグループ・
        /// カウンターを実値へ戻す。
        /// </summary>
        private static void RefreshEquipmentEditor(EquipmentEditor editor)
        {
            // まず本体 OnEnable を当て直す（Postfix の EnsureToggle は
            // 表示更新だけなので再帰しない）。通常種族・装備所持・
            // 全体 force 時はこれで完結する
            MethodInfo equipOnEnable = AccessTools.DeclaredMethod(
                typeof(EquipmentEditor), "OnEnable");
            equipOnEnable?.Invoke(editor, null);

            if (editor.rain_editor)
            {
                return;
            }
            Actor actor = SelectedUnit.unit;
            if (actor == null || actor.canEditEquipment())
            {
                return;
            }
            // ここから先は本体 OnEnable が早期 return した経路。
            // hasAugmentation 等が equipment 実体を直接触るため、
            // canEditEquipment パッチと同じく実体を保証する
            if (actor.equipment == null)
            {
                actor.equipment = new ActorEquipment();
            }
            bool on = IsOn(ForceScope.Equipment);
            var buttons = GetInheritedField(editor,
                "all_augmentation_buttons")
                as System.Collections.IEnumerable;
            if (buttons != null)
            {
                foreach (object item in buttons)
                {
                    var button = item as EquipmentEditorButton;
                    if (button == null)
                    {
                        continue;
                    }
                    bool active = on
                        && button.augmentation_button != null
                        && actor.asset.canEditItem(
                            button.augmentation_button.getElementAsset());
                    button.gameObject.SetActive(active);
                }
            }
            // 基底 OnEnable 相当: 候補未構築ならここで組み立てられ
            // （createButton の有効化も canEditItem 判定）、
            // 選択枠・カウンターが実値へ同期する
            editor.reloadButtons();
            if (!on)
            {
                // reloadButtons はボタンの表示可否を変えないため、
                // OFF では構築直後の候補も含めて隠し直す
                if (buttons != null)
                {
                    foreach (object item in buttons)
                    {
                        (item as Component)?.gameObject.SetActive(false);
                    }
                }
            }
            // 空グループを隠す（本体 checkEnabledGroups と同じ判定）
            InvokeInheritedMethod(editor, "checkEnabledGroups");
            editor.GetComponentInParent<StatsWindow>()?.updateStats();
        }

        private static object GetInheritedField(object instance, string name)
        {
            for (Type type = instance.GetType(); type != null;
                type = type.BaseType)
            {
                FieldInfo field = type.GetField(name,
                    BindingFlags.NonPublic | BindingFlags.Instance
                    | BindingFlags.DeclaredOnly);
                if (field != null)
                {
                    return field.GetValue(instance);
                }
            }
            return null;
        }

        private static void InvokeInheritedMethod(object instance,
            string name)
        {
            for (Type type = instance.GetType(); type != null;
                type = type.BaseType)
            {
                MethodInfo method = type.GetMethod(name,
                    BindingFlags.NonPublic | BindingFlags.Instance
                    | BindingFlags.DeclaredOnly);
                if (method != null)
                {
                    method.Invoke(instance, null);
                    return;
                }
            }
        }
    }

    /// <summary>
    /// 各公式エディタ上部へ「強制編集する: ON / OFF」トグルボタンを置く共通ヘルパー。
    /// 独自ウィンドウへ遷移せず、今開いている公式UIのまま強制可否を切り替える。
    /// 編集タブ・鉛筆ボタン（NativeInject.Ensure / WindowButtons）には一切触らない。
    /// </summary>
    internal static class ForceToggleUi
    {
        private const string ButtonNamePrefix = "AllEditorForceToggle_";

        internal static string ToggleName(ForceScope scope)
        {
            return ButtonNamePrefix + scope;
        }

        /// <summary>
        /// 「強制編集 [ON/OFFスイッチ]」行を置く。見た目は公式スイッチ
        /// （NativePanel.CreateSwitch: iconOn/iconOff＋short_on/short_off）
        /// に統一し、行全体のホバーで公式ツールチップを出す。
        /// ラベル部分のクリックでも切り替わる。
        /// </summary>
        internal static GameObject EnsureToggle(
            Transform container,
            int siblingIndex,
            ForceScope scope,
            MonoBehaviour editor,
            string labelText)
        {
            try
            {
                if (container == null) return null;

                // 行高は22。スイッチのピル見た目は実寸18より
                // 上下に溢れるため、18のままだと背景バーからはみ出す
                // 行幅は配置先コンテナの実幅に揃える。スイッチ部品
                // （NML SwitchButton、設定UI用、実寸50×18）は圧縮
                // できないため、固定210のまま狭いコンテナへ入れると
                // ラベル側だけが潰れてギチギチに見える
                float rowWidth = NativePanel.PanelWidth;
                RectTransform containerRect =
                    container as RectTransform;
                if (containerRect != null &&
                    containerRect.rect.width >= 100f &&
                    containerRect.rect.width <= 260f)
                {
                    rowWidth = containerRect.rect.width;
                }

                string name = ToggleName(scope);
                Transform existing = container.Find(name);
                if (existing != null)
                {
                    // 配置順を毎回当て直す（遺伝子画面の操作バー等と
                    // siblingIndex が競合しても順序が崩れないように）
                    existing.SetSiblingIndex(Mathf.Clamp(
                        siblingIndex, 0, container.childCount - 1));
                    RectTransform existingRect =
                        existing.GetComponent<RectTransform>();
                    if (existingRect != null)
                    {
                        existingRect.sizeDelta =
                            new Vector2(rowWidth, 22f);
                    }
                    LayoutElement existingElement =
                        existing.GetComponent<LayoutElement>();
                    if (existingElement != null)
                    {
                        existingElement.preferredWidth = rowWidth;
                        existingElement.minWidth = rowWidth;
                        existingElement.preferredHeight = 22f;
                        existingElement.minHeight = 22f;
                    }
                    UpdateVisual(existing.gameObject, scope, labelText);
                    return existing.gameObject;
                }

                var row = new GameObject(name, typeof(Image), typeof(Button));
                row.transform.SetParent(container, false);
                row.transform.localScale = Vector3.one;
                row.GetComponent<RectTransform>().sizeDelta =
                    new Vector2(rowWidth, 22f);
                Image bg = row.GetComponent<Image>();
                // 表の縞ではなく、ボタンと同じ windowInnerSliced 枠の
                // 均一背景。ON の緑強調は UpdateVisual が色で付ける
                bg.sprite = NativePanel.LoadSprite(
                    "ui/special/windowInnerSliced");
                bg.type = Image.Type.Sliced;
                bg.color = Color.white;
                bg.raycastTarget = true;
                var layout = row.AddComponent<HorizontalLayoutGroup>();
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                layout.childForceExpandWidth = false;
                layout.childForceExpandHeight = false;
                layout.childAlignment = TextAnchor.MiddleLeft;
                layout.spacing = 1f;
                layout.padding = new RectOffset(2, 2, 0, 0);
                var element = row.AddComponent<LayoutElement>();
                element.preferredWidth = rowWidth;
                element.minWidth = rowWidth;
                element.preferredHeight = 22f;
                element.minHeight = 22f;

                Sprite pencil = EditorIcon.Get();
                if (pencil != null)
                {
                    GameObject icon = EditorRowButton.AddIcon(
                        row.transform, pencil, Color.white, null,
                        inLayout: true);
                    var iconElement = icon.AddComponent<LayoutElement>();
                    iconElement.preferredWidth = 14f;
                    iconElement.minWidth = 14f;
                    iconElement.preferredHeight = 14f;
                    iconElement.minHeight = 14f;
                }

                var labelObject = new GameObject("Label", typeof(Text));
                labelObject.transform.SetParent(row.transform, false);
                labelObject.transform.localScale = Vector3.one;
                Text label = labelObject.GetComponent<Text>();
                label.font = LocalizedTextManager.current_font;
                label.fontSize = 8;
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 5;
                label.resizeTextMaxSize = 8;
                label.alignment = TextAnchor.MiddleLeft;
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
                label.verticalOverflow = VerticalWrapMode.Truncate;
                label.raycastTarget = false;
                var labelElement = labelObject.AddComponent<LayoutElement>();
                labelElement.preferredWidth = 10f;
                labelElement.minWidth = 0f;
                labelElement.flexibleWidth = 1f;
                labelElement.preferredHeight = 22f;
                labelElement.minHeight = 22f;

                NativePanel.CreateSwitch(row.transform,
                    () => ForceEditState.IsOn(scope),
                    value =>
                    {
                        ForceEditState.Set(scope, value, editor);
                        UpdateVisual(row, scope, labelText);
                    });

                Button button = row.GetComponent<Button>();
                button.targetGraphic = bg;
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(() =>
                {
                    ForceEditState.Toggle(scope, editor);
                    UpdateVisual(row, scope, labelText);
                });
                row.AddComponent<RowHoverHighlight>()
                    .Init(bg, Color.white);
                EditorRowButton.AttachTooltip(row, obj =>
                    Tooltip.show(obj, "tip", new TooltipData
                    {
                        tip_name = "alleditor_force_edit",
                        tip_description = "alleditor_force_edit_description"
                    }));

                row.transform.SetSiblingIndex(Mathf.Clamp(
                    siblingIndex, 0, container.childCount - 1));
                UpdateVisual(row, scope, labelText);
                return row;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AllEditor] ForceToggleUi.EnsureToggle failed (" + scope + "): " + e);
                return null;
            }
        }

        private static void UpdateVisual(GameObject row, ForceScope scope,
            string labelText)
        {
            bool on = ForceEditState.IsOn(scope);
            // ON 時は枠背景を緑系に強調し、ホバー終了時の復帰色も
            // 合わせる（ホバー中は #111111 のまま）
            Image bg = row.GetComponent<Image>();
            if (bg != null)
            {
                if (bg.sprite == null)
                {
                    bg.sprite = NativePanel.LoadSprite(
                        "ui/special/windowInnerSliced");
                    bg.type = Image.Type.Sliced;
                }
                Color normal = on
                    ? EditorRowButton.FrameSelected : Color.white;
                bg.color = normal;
                row.GetComponent<RowHoverHighlight>()?.SetNormal(normal);
            }
            Transform labelTransform = row.transform.Find("Label");
            Text label = labelTransform != null
                ? labelTransform.GetComponent<Text>() : null;
            if (label != null)
            {
                label.text = labelText;
                label.color = on
                    ? EditorRowButton.SelectedColor
                    : EditorRowButton.LabelColor;
            }
            // スイッチ見た目も実値へ同期する（外部で状態が変わった場合含む）
            var toggle = row.GetComponentInChildren<
                NeoModLoader.General.UI.Prefabs.SwitchButton>(true);
            if (toggle != null)
            {
                if (toggle.icon != null)
                {
                    toggle.icon.sprite = NativePanel.LoadSprite(on
                        ? "ui/icons/iconOn" : "ui/icons/iconOff");
                }
                if (toggle.text != null)
                {
                    toggle.text.text = Loc.Get(on
                        ? "short_on" : "short_off", on ? "ON" : "OFF");
                }
            }
        }
    }

    // ===================================================================
    // 公式エディタ表示時に「強制編集する」トグルを上部へ自動配置
    // ===================================================================

    [HarmonyPatch(typeof(GeneEditor), "OnEnable")]
    internal static class ForceToggleGeneEditorPatch
    {
        private static void Postfix(GeneEditor __instance)
        {
            if (__instance == null) return;
            // 配置先はタイトルと同じ content_gene_editor（VLG）直下。
            // GeneEditor 自体の親は VLG とは限らないため祖先を辿る
            // （OfficialGeneForce.EnsureControls と同じ探し方）。
            Transform container = null;
            for (Transform current = __instance.transform; current != null;
                current = current.parent)
            {
                if (current.name == "content_gene_editor")
                {
                    container = current;
                    break;
                }
            }
            if (container == null)
            {
                container = __instance.transform.parent != null
                    ? __instance.transform.parent
                    : __instance.transform;
            }
            // 旧「別ページへ飛ぶ」ボタンが残っていたら取り除く
            Transform legacy = container.Find("AllEditorGeneForceEditButton");
            if (legacy != null)
            {
                UnityEngine.Object.Destroy(legacy.gameObject);
            }
            // タイトル直下（1行目）に配置
            ForceToggleUi.EnsureToggle(
                container,
                1,
                ForceScope.SubspeciesGenes,
                __instance,
                Loc.Get("alleditor_force_edit", "強制編集"));
        }
    }

    [HarmonyPatch(typeof(WorldLawsWindow), "OnEnable")]
    internal static class ForceToggleWorldLawsPatch
    {
        private static void Postfix(WorldLawsWindow __instance)
        {
            if (__instance == null) return;
            ScrollWindow scrollWindow =
                __instance.GetComponentInParent<ScrollWindow>();
            Transform container = scrollWindow != null
                ? scrollWindow.transform_content : null;
            if (container == null) return;
            GameObject toggle = ForceToggleUi.EnsureToggle(
                container,
                0,
                ForceScope.WorldLaws,
                __instance,
                Loc.Get("alleditor_force_edit", "強制編集"));
            if (toggle == null || scrollWindow.tabs == null) return;

            // トグルは Main タブ内のみ表示する。Content 直下に置いた
            // ままでは tab_elements 外となり全タブ（鉛筆含む）に出るため、
            // content_main を含むタブ（Main）の tab_elements へ登録し、
            // 他タブからは外す。表示制御は公式のタブ切替に任せる。
            WindowMetaTabButtonsContainer tabs = scrollWindow.tabs;
            WindowMetaTab mainTab = null;
            foreach (WindowMetaTab tab in
                tabs.GetComponentsInChildren<WindowMetaTab>(true))
            {
                if (tab.tab_elements == null) continue;
                foreach (Transform element in tab.tab_elements)
                {
                    if (element != null && element.name == "content_main")
                    {
                        mainTab = tab;
                        break;
                    }
                }
                if (mainTab != null) break;
            }
            if (mainTab == null) return;
            foreach (WindowMetaTab tab in
                tabs.GetComponentsInChildren<WindowMetaTab>(true))
            {
                if (tab != mainTab)
                {
                    tab.tab_elements?.Remove(toggle.transform);
                }
            }
            if (mainTab.tab_elements == null)
            {
                mainTab.tab_elements = new List<Transform>();
            }
            if (!mainTab.tab_elements.Contains(toggle.transform))
            {
                mainTab.tab_elements.Add(toggle.transform);
            }
            toggle.SetActive(tabs.getActiveTab() == mainTab);
        }
    }

    /// <summary>
    /// 装備不可種族でも強制編集トグルを表示する。EquipmentEditor.OnEnable は
    /// canEditEquipment() が false だと早期 return し、基底
    /// BaseAugmentationsEditor.OnEnable の Postfix（通常のトグル配置）へ
    /// 届かないため、具象側にも Postfix を置く。配置済みなら表示更新だけ。
    /// </summary>
    [HarmonyPatch(typeof(EquipmentEditor), "OnEnable")]
    internal static class ForceToggleEquipmentEditorPatch
    {
        private static void Postfix(EquipmentEditor __instance)
        {
            if (__instance == null) return;
            ForceToggleUi.EnsureToggle(
                __instance.transform,
                0,
                ForceScope.Equipment,
                __instance,
                Loc.Get("alleditor_force_edit", "強制編集"));
        }
    }

    [HarmonyPatch(typeof(BaseAugmentationsEditor), "OnEnable")]
    internal static class ForceToggleAugEditorPatch
    {
        private static void Postfix(BaseAugmentationsEditor __instance)
        {
            if (__instance == null) return;
            ForceScope scope = ForceEditState.ScopeOfEditor(__instance);
            if (scope == ForceScope.Global) return;

            Transform container = __instance.transform;
            ForceToggleUi.EnsureToggle(
                container,
                0,
                scope,
                __instance,
                Loc.Get("alleditor_force_edit", "強制編集"));
        }
    }
}
