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
            if (editor is WorldLawsWindow) return ForceScope.WorldLaws;
            return ForceScope.Global;
        }

        private static void RefreshEditor(ForceScope scope, MonoBehaviour editor)
        {
            try
            {
                if (editor == null) return;

                if (editor is GeneEditor geneEditor)
                {
                    // OfficialGeneForce の再描画（empty ボタン・特殊座ボタン・操作バー）
                    OfficialGeneForce.EnsureEmptyButton(geneEditor);
                    OfficialGeneForce.EnsureControls(geneEditor);
                    MethodInfo reload = AccessTools.Method(typeof(GeneEditor), "reloadButtons");
                    reload?.Invoke(geneEditor, null);
                    Chromosome chrom = LockUnlock.GetFieldValue(geneEditor, "_selected_chromosome") as Chromosome;
                    if (chrom != null)
                    {
                        geneEditor.showGenes(chrom);
                    }
                    return;
                }

                if (editor is BaseAugmentationsEditor augEditor)
                {
                    augEditor.reloadButtons();
                    return;
                }

                if (scope == ForceScope.WorldLaws)
                {
                    LockUnlock.SyncAssetFlags();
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
            Transform container = __instance.transform.parent != null
                ? __instance.transform.parent
                : __instance.transform;
            // タイトル直下（1行目）に配置。既存「別ページへ飛ぶ」ボタンは置換すること
            ForceToggleUi.EnsureToggle(
                container,
                1,
                ForceScope.SubspeciesGenes,
                __instance,
                Loc.Get("alleditor_force_edit_genes", "遺伝子を強制編集する"));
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
