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
        private static readonly List<ForceScope> ScopeStack =
            new List<ForceScope>();

        public static ForceScope CurrentScope
        {
            get
            {
                return ScopeStack.Count > 0
                    ? ScopeStack[ScopeStack.Count - 1]
                    : ForceScope.Global;
            }
        }

        public static void PushScope(ForceScope scope)
        {
            ScopeStack.Add(scope);
        }

        public static void PopScope()
        {
            if (ScopeStack.Count > 0)
            {
                ScopeStack.RemoveAt(ScopeStack.Count - 1);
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
    }

    /// <summary>
    /// 各公式エディタ上部へ「強制編集する: ON / OFF」トグルボタンを置く共通ヘルパー。
    /// 独自ウィンドウへ遷移せず、今開いている公式UIのまま強制可否を切り替える。
    /// 編集タブ・鉛筆ボタン（NativeInject.Ensure / WindowButtons）には一切触らない。
    /// </summary>
    internal static class ForceToggleUi
    {
        private const string ButtonNamePrefix = "AllEditorForceToggle_";

        internal static void EnsureToggle(
            Transform container,
            int siblingIndex,
            ForceScope scope,
            MonoBehaviour editor,
            string labelText)
        {
            try
            {
                if (container == null) return;

                string name = ButtonNamePrefix + scope;
                Transform existing = container.Find(name);
                if (existing != null)
                {
                    UpdateVisual(existing.gameObject, scope, labelText);
                    return;
                }

                GameObject buttonObj = EditorRowButton.Create(
                    BuildLabel(labelText, ForceEditState.IsOn(scope)),
                    NativePanel.PanelWidth,
                    15f,
                    EditorRowButton.RowEven,
                    EditorRowButton.ValueColor,
                    8,
                    TextAnchor.MiddleLeft,
                    () =>
                    {
                        ForceEditState.Toggle(scope, editor);
                        Transform current = container.Find(name);
                        if (current != null)
                        {
                            UpdateVisual(current.gameObject, scope, labelText);
                        }
                    },
                    icon: EditorIcon.Get());

                buttonObj.name = name;
                buttonObj.transform.SetParent(container, false);
                buttonObj.transform.localScale = Vector3.one;
                buttonObj.transform.SetSiblingIndex(Mathf.Clamp(siblingIndex, 0, container.childCount - 1));

                var layout = buttonObj.GetComponent<LayoutElement>()
                    ?? buttonObj.AddComponent<LayoutElement>();
                layout.preferredWidth = NativePanel.PanelWidth;
                layout.minWidth = NativePanel.PanelWidth;
                layout.preferredHeight = 15f;
                layout.minHeight = 15f;

                UpdateVisual(buttonObj, scope, labelText);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AllEditor] ForceToggleUi.EnsureToggle failed (" + scope + "): " + e);
            }
        }

        private static string BuildLabel(string baseLabel, bool on)
        {
            return baseLabel + ": " + (on ? "ON" : "OFF");
        }

        private static void UpdateVisual(GameObject buttonObj, ForceScope scope, string baseLabel)
        {
            bool on = ForceEditState.IsOn(scope);
            Text text = buttonObj.GetComponentInChildren<Text>(true);
            if (text != null)
            {
                text.text = BuildLabel(baseLabel, on);
                text.color = on ? new Color(1f, 0.78f, 0.35f, 1f) : EditorRowButton.LabelColor;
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
                Loc.Get("alleditor_force_edit_genes", "遺伝子を強制編集する"));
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
            ForceToggleUi.EnsureToggle(
                container,
                0,
                ForceScope.WorldLaws,
                __instance,
                Loc.Get("alleditor_force_edit", "強制編集する"));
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
                Loc.Get("alleditor_force_edit", "強制編集する"));
        }
    }
}
