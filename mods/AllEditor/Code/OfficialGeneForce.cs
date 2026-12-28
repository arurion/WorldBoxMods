using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AllEditor
{
    /// <summary>
    /// 公式 GeneEditor の中だけで遺伝子の強制編集を完結させる。
    /// 独自ページへ遷移せず、公式の座・遺伝子候補・ドラッグ操作を
    /// 「遺伝子を強制編集する」トグル ON 中だけ制限なしにする。
    ///
    /// 公式画面の壁と対処:
    /// - 空遺伝子ボタンが無い: 候補先頭へ empty を1個追加する
    /// - 空・増幅・空虚座をクリック選択できない: can_drop_and_grab を迂回する
    /// - 増幅座へドロップできない / can_drop_and_grab=false を落とせない:
    ///   OnDrop を force 時だけ差し替える
    /// - 空虚座へ置いても通常座化しない: 非空遺伝子を置く時点で通常座化する
    ///   （空虚座のまま効果を持たせることは本体仕様上できない）
    /// - 増幅座・空虚座の遺伝子アイコンが消える: checkSprite 後に再表示する
    /// - genesChangedEvent / eventGMO の全回復・混乱・マーカー:
    ///   公式画面の編集経路では止め、再計算だけ行う
    /// - 座種別変換・染色体追加/削除・座数変更:
    ///   公式画面タイトル直下の1行ボタンで操作する
    /// </summary>
    internal static class OfficialGeneForce
    {
        internal static int SuppressSideEffectsDepth;

        private static readonly Dictionary<int, UnityAction> LocusClickActions =
            new Dictionary<int, UnityAction>();

        private static object Field(object instance, string name)
        {
            return LockUnlock.GetFieldValue(instance, name);
        }

        private static void Invoke(object instance, string name,
            params object[] args)
        {
            if (instance == null)
            {
                return;
            }
            for (Type type = instance.GetType(); type != null; type = type.BaseType)
            {
                MethodInfo method = type.GetMethod(name,
                    BindingFlags.Instance | BindingFlags.Public |
                    BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (method != null)
                {
                    method.Invoke(instance, args);
                    return;
                }
            }
        }

        private static Chromosome SelectedChromosome(GeneEditor editor)
        {
            return Field(editor, "_selected_chromosome") as Chromosome;
        }

        private static LocusElement SelectedLocus(GeneEditor editor)
        {
            return Field(editor, "_selected_locus") as LocusElement;
        }

        private static Subspecies SelectedSubspecies()
        {
            Subspecies sub = SelectedMetas.selected_subspecies;
            return sub != null && !sub.isRekt() ? sub : null;
        }

        internal static void EnsureEmptyButton(GeneEditor editor)
        {
            try
            {
                if (editor == null)
                {
                    return;
                }
                var buttons = Field(editor, "_dictionary_gene_buttons")
                    as Dictionary<GeneAsset, GeneButton>;
                GeneAsset empty = AssetManager.gene_library != null
                    ? AssetManager.gene_library.get("empty") : null;
                if (buttons == null || empty == null)
                {
                    return;
                }
                GeneButton button;
                if (!buttons.TryGetValue(empty, out button) || button == null)
                {
                    var prefab = Field(editor, "_prefab_gene_button") as GeneButton;
                    var selector = Field(editor, "_transform_gene_selector") as Transform;
                    if (prefab == null || selector == null)
                    {
                        return;
                    }
                    button = UnityEngine.Object.Instantiate(prefab, selector);
                    button.load(empty);
                    // 空ボタンのフォーカス・スケール固着防止
                    GeneHoverFocusFix.ApplyToButton(
                        button, button.showTooltip, Vector3.one);
                    button.is_editor_button = true;
                    MethodInfo reload = AccessTools.Method(
                        typeof(GeneEditor), "reloadButtons");
                    if (reload != null)
                    {
                        var unlocked = Delegate.CreateDelegate(
                            typeof(AugmentationUnlockedAction), editor, reload)
                            as AugmentationUnlockedAction;
                        if (unlocked != null)
                        {
                            button.addElementUnlockedAction(unlocked);
                        }
                    }
                    MethodInfo click = AccessTools.Method(
                        typeof(GeneEditor), "clickGeneAssetAction");
                    if (click != null)
                    {
                        var callback = Delegate.CreateDelegate(
                            typeof(GeneAssetClickEvent), editor, click)
                            as GeneAssetClickEvent;
                        if (callback != null)
                        {
                            button.addGeneClickCallback(callback);
                        }
                    }
                    buttons[empty] = button;
                }
                button.transform.SetAsFirstSibling();
                button.gameObject.SetActive(ForceEditState.IsOn(ForceScope.SubspeciesGenes));
                DraggableLayoutElement draggable =
                    button.GetComponent<DraggableLayoutElement>();
                if (draggable != null)
                {
                    draggable.enabled = ForceEditState.IsOn(ForceScope.SubspeciesGenes);
                }
                if (button.image != null)
                {
                    button.image.color = Toolbox.color_white;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AllEditor] Failed to add empty gene button: " + e);
            }
        }

        internal static void FixReloadButtons(GeneEditor editor)
        {
            try
            {
                EnsureEmptyButton(editor);
                if (!ForceEditState.IsOn(ForceScope.SubspeciesGenes))
                {
                    return;
                }
                var buttons = Field(editor, "_dictionary_gene_buttons")
                    as Dictionary<GeneAsset, GeneButton>;
                var text = Field(editor, "_text_unlocked_genes") as Text;
                if (buttons == null || text == null)
                {
                    return;
                }
                int unlocked = 0;
                int total = 0;
                foreach (KeyValuePair<GeneAsset, GeneButton> pair in buttons)
                {
                    if (pair.Key == null || pair.Key.is_empty)
                    {
                        continue;
                    }
                    total++;
                    if (pair.Key.isAvailable())
                    {
                        unlocked++;
                    }
                }
                text.text = unlocked + "/" + total;
            }
            catch (Exception)
            {
                // カウンタ表示だけの問題で公式画面を止めない
            }
        }

        internal static void SelectFirstLocusIfNone(GeneEditor editor)
        {
            try
            {
                if (!ForceEditState.IsOn(ForceScope.SubspeciesGenes) || editor == null
                    || SelectedLocus(editor) != null)
                {
                    return;
                }
                var loci = Field(editor, "_transform_loci") as Transform;
                if (loci == null)
                {
                    return;
                }
                foreach (LocusElement locus in
                    loci.GetComponentsInChildren<LocusElement>(true))
                {
                    if (locus != null && locus.gameObject.activeSelf)
                    {
                        editor.selectLocus(locus);
                        return;
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        private static void ConvertVoidIfNeeded(Chromosome chrom, int locus,
            GeneAsset gene)
        {
            if (chrom != null && gene != null && !gene.is_empty
                && locus >= 0 && locus < chrom.genes.Count
                && chrom.isVoidLocus(locus))
            {
                UnitPages.SetLocusTypeRaw(chrom, locus, LocusType.Standard);
            }
        }

        private static void ChromosomeUpdated(GeneEditor editor, Subspecies sub)
        {
            SuppressSideEffectsDepth++;
            try
            {
                Invoke(editor, "chromosomeUpdatedEvent");
            }
            finally
            {
                SuppressSideEffectsDepth--;
            }
            if (sub != null)
            {
                UnitPages.GenesChanged(sub);
            }
        }

        internal static bool ClickGene(GeneEditor editor, GeneAsset gene)
        {
            if (!ForceEditState.IsOn(ForceScope.SubspeciesGenes))
            {
                return true;
            }
            try
            {
                LocusElement locus = SelectedLocus(editor);
                Chromosome chrom = SelectedChromosome(editor);
                Subspecies sub = SelectedSubspecies();
                if (editor == null || locus == null || chrom == null
                    || sub == null || gene == null
                    || locus.locus_index < 0
                    || locus.locus_index >= chrom.genes.Count)
                {
                    return false;
                }
                if (gene != locus.getGeneAsset())
                {
                    AchievementLibrary.engineered_evolution.check();
                }
                ConvertVoidIfNeeded(chrom, locus.locus_index, gene);
                chrom.setGene(gene, locus.locus_index);
                ChromosomeUpdated(editor, sub);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AllEditor] Official gene click failed: " + e);
            }
            return false;
        }

        internal static bool DropGene(LocusElement target,
            PointerEventData eventData)
        {
            if (!ForceEditState.IsOn(ForceScope.SubspeciesGenes))
            {
                return true;
            }
            try
            {
                if (target == null || eventData == null
                    || eventData.pointerDrag == null)
                {
                    return false;
                }
                GeneButton source =
                    eventData.pointerDrag.GetComponent<GeneButton>();
                Chromosome chrom = Field(target, "_chromosome") as Chromosome;
                Subspecies sub = SelectedSubspecies();
                if (source == null || chrom == null || sub == null
                    || target.locus_index < 0
                    || target.locus_index >= chrom.genes.Count)
                {
                    return false;
                }
                GeneAsset dragged = source.getElementAsset();
                if (dragged == null)
                {
                    return false;
                }
                GeneAsset previous = chrom.getGene(target.locus_index);
                if (source.locus_index > -1
                    && source.locus_index < chrom.genes.Count
                    && source.locus_index != target.locus_index)
                {
                    // 入れ替え先が空虚座で、戻る遺伝子が非空なら通常座化する。
                    // 空虚座のまま非空遺伝子を抱えると再計算で無視されるため。
                    ConvertVoidIfNeeded(chrom, source.locus_index, previous);
                    chrom.setGene(previous, source.locus_index);
                }
                ConvertVoidIfNeeded(chrom, target.locus_index, dragged);
                chrom.setGene(dragged, target.locus_index);

                Action updated = Field(target, "_chromosome_updated_event")
                    as Action;
                SuppressSideEffectsDepth++;
                try
                {
                    updated?.Invoke();
                }
                finally
                {
                    SuppressSideEffectsDepth--;
                }
                UnitPages.GenesChanged(sub);
                SelectedMetas.selected_subspecies?.traitModifiedEvent();
                if (dragged != previous)
                {
                    AchievementLibrary.engineered_evolution.check();
                }
                Invoke(target, "fillTooltipData", target.getGeneAsset());
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AllEditor] Official gene drop failed: " + e);
            }
            return false;
        }

        internal static bool ClickLocus(LocusElement locus)
        {
            if (!ForceEditState.IsOn(ForceScope.SubspeciesGenes))
            {
                return true;
            }
            try
            {
                if (locus == null || Field(locus, "_chromosome") == null)
                {
                    return false;
                }
                var clickEvent = Field(locus, "_locus_click_event")
                    as LocusClickEvent;
                clickEvent?.Invoke(locus);
                Invoke(locus, "checkSprite");
                if (!InputHelpers.mouseSupported)
                {
                    TipButton tip = locus.GetComponent<TipButton>();
                    tip?.hoverAction();
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AllEditor] Official locus click failed: " + e);
            }
            return false;
        }

        internal static void ShowSpecialLocusGene(LocusElement locus)
        {
            try
            {
                if (!ForceEditState.IsOn(ForceScope.SubspeciesGenes) || locus == null)
                {
                    return;
                }
                GeneAsset gene = locus.getGeneAsset();
                if (gene == null || gene.is_empty
                    || (!locus.isAmplifier() && !locus.isEmptyLocus()))
                {
                    return;
                }
                var button = Field(locus, "_gene_button") as GeneButton;
                if (button == null)
                {
                    return;
                }
                button.gameObject.SetActive(true);
                button.load(gene);
                button.is_editor_button = true;
                int id = locus.GetInstanceID();
                UnityAction action;
                if (!LocusClickActions.TryGetValue(id, out action))
                {
                    LocusElement captured = locus;
                    action = () => Invoke(captured, "click");
                    LocusClickActions[id] = action;
                }
                button.locusChild(action, locus.locus_index);
                if (button.image != null)
                {
                    button.image.color = Toolbox.color_white;
                }
                if (button.locked_bg != null)
                {
                    button.locked_bg.gameObject.SetActive(false);
                }
            }
            catch (Exception)
            {
                // 表示補助の失敗で公式画面を止めない
            }
        }

        // ---- 公式画面タイトル直下の最小操作行 ----

        private static Transform FindGeneContainer(GeneEditor editor)
        {
            for (Transform current = editor.transform; current != null;
                current = current.parent)
            {
                if (current.name == "content_gene_editor")
                {
                    return current;
                }
            }
            return editor.transform.parent != null
                ? editor.transform.parent : editor.transform;
        }

        internal static void EnsureControls(GeneEditor editor)
        {
            try
            {
                if (editor == null)
                {
                    return;
                }
                Transform container = FindGeneContainer(editor);
                Transform existing = container.Find("AllEditorGeneForceControls");
                if (!ForceEditState.IsOn(ForceScope.SubspeciesGenes))
                {
                    if (existing != null)
                    {
                        existing.gameObject.SetActive(false);
                    }
                    return;
                }
                if (existing != null)
                {
                    existing.gameObject.SetActive(true);
                    return;
                }

                var row = new GameObject("AllEditorGeneForceControls",
                    typeof(RectTransform));
                row.transform.SetParent(container, false);
                row.transform.localScale = Vector3.one;
                row.transform.SetSiblingIndex(Mathf.Min(1, container.childCount - 1));
                RectTransform rowRect = row.GetComponent<RectTransform>();
                rowRect.sizeDelta = new Vector2(NativePanel.PanelWidth, 15f);
                var layout = row.AddComponent<HorizontalLayoutGroup>();
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                layout.childForceExpandWidth = false;
                layout.childForceExpandHeight = false;
                layout.childAlignment = TextAnchor.MiddleCenter;
                layout.spacing = 0f;
                layout.padding = new RectOffset(0, 0, 0, 0);
                var rowElement = row.AddComponent<LayoutElement>();
                rowElement.preferredWidth = NativePanel.PanelWidth;
                rowElement.minWidth = NativePanel.PanelWidth;
                rowElement.preferredHeight = 15f;
                rowElement.minHeight = 15f;

                AddControl(row.transform, editor, "通常", "standard");
                AddControl(row.transform, editor, "増幅", "amplifier");
                AddControl(row.transform, editor, "空虚", "void");
                AddControl(row.transform, editor, "染色体+", "add_chromosome");
                AddControl(row.transform, editor, "染色体-", "remove_chromosome");
                AddControl(row.transform, editor, "座数-6", "resize_down");
                AddControl(row.transform, editor, "座数+6", "resize_up");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AllEditor] Failed to add gene controls: " + e);
            }
        }

        private static void AddControl(Transform parent, GeneEditor editor,
            string label, string operation)
        {
            GameObject button = EditorRowButton.Create(label, 30f, 15f,
                EditorRowButton.RowEven, EditorRowButton.LabelColor, 7,
                TextAnchor.MiddleCenter,
                () => RunControl(editor, operation));
            button.name = "AllEditorGeneForce_" + operation;
            button.transform.SetParent(parent, false);
            button.transform.localScale = Vector3.one;
            var element = button.AddComponent<LayoutElement>();
            element.preferredWidth = 30f;
            element.minWidth = 30f;
            element.preferredHeight = 15f;
            element.minHeight = 15f;
        }

        private static void RunControl(GeneEditor editor, string operation)
        {
            try
            {
                if (!ForceEditState.IsOn(ForceScope.SubspeciesGenes) || editor == null)
                {
                    return;
                }
                Subspecies sub = SelectedSubspecies();
                Chromosome chrom = SelectedChromosome(editor);
                LocusElement locus = SelectedLocus(editor);
                if (sub == null || sub.nucleus == null
                    || sub.nucleus.chromosomes.Count == 0)
                {
                    return;
                }
                int chromIndex = chrom != null
                    ? sub.nucleus.chromosomes.IndexOf(chrom) : 0;
                if (chromIndex < 0)
                {
                    chromIndex = 0;
                    chrom = sub.nucleus.chromosomes[0];
                }
                int locusIndex = locus != null ? locus.locus_index : 0;

                switch (operation)
                {
                    case "standard":
                        UnitPages.SetLocusType(sub, chrom, locusIndex,
                            LocusType.Standard);
                        break;
                    case "amplifier":
                        UnitPages.SetLocusType(sub, chrom, locusIndex,
                            LocusType.Amplifier);
                        break;
                    case "void":
                        UnitPages.SetLocusType(sub, chrom, locusIndex,
                            LocusType.Empty);
                        break;
                    case "add_chromosome":
                        sub.nucleus.addChromosome(
                            new Chromosome("chromosome_medium", true));
                        UnitPages.GenesChanged(sub);
                        break;
                    case "remove_chromosome":
                        if (sub.nucleus.chromosomes.Count <= 1)
                        {
                            return;
                        }
                        sub.nucleus.chromosomes.RemoveAt(
                            sub.nucleus.chromosomes.Count - 1);
                        UnitPages.GenesChanged(sub);
                        chromIndex = Mathf.Min(chromIndex,
                            sub.nucleus.chromosomes.Count - 1);
                        break;
                    case "resize_down":
                        UnitPages.ResizeChromosome(sub, chrom, chromIndex,
                            chrom.genes.Count - 6);
                        break;
                    case "resize_up":
                        UnitPages.ResizeChromosome(sub, chrom, chromIndex,
                            chrom.genes.Count + 6);
                        break;
                    default:
                        return;
                }
                Refresh(editor, sub, chromIndex, locusIndex);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AllEditor] Gene control failed: " + e);
            }
        }

        private static void Refresh(GeneEditor editor, Subspecies sub,
            int chromIndex, int locusIndex)
        {
            editor.load();
            if (sub == null || sub.nucleus == null
                || sub.nucleus.chromosomes.Count == 0)
            {
                return;
            }
            chromIndex = Mathf.Clamp(chromIndex, 0,
                sub.nucleus.chromosomes.Count - 1);
            Chromosome chrom = sub.nucleus.chromosomes[chromIndex];
            editor.clickChromosome(chrom);
            locusIndex = Mathf.Clamp(locusIndex, 0,
                Mathf.Max(0, chrom.genes.Count - 1));
            var loci = Field(editor, "_transform_loci") as Transform;
            if (loci == null)
            {
                return;
            }
            foreach (LocusElement locus in
                loci.GetComponentsInChildren<LocusElement>(true))
            {
                if (locus != null && locus.gameObject.activeSelf
                    && locus.locus_index == locusIndex)
                {
                    editor.selectLocus(locus);
                    return;
                }
            }
        }
    }

    [HarmonyPatch(typeof(GeneEditor), "load")]
    internal static class OfficialGeneLoadPatch
    {
        private static void Postfix(GeneEditor __instance)
        {
            OfficialGeneForce.EnsureEmptyButton(__instance);
            OfficialGeneForce.EnsureControls(__instance);
            OfficialGeneForce.SelectFirstLocusIfNone(__instance);
        }
    }

    [HarmonyPatch(typeof(GeneEditor), "reloadButtons")]
    internal static class OfficialGeneReloadButtonsPatch
    {
        private static void Postfix(GeneEditor __instance)
        {
            OfficialGeneForce.FixReloadButtons(__instance);
        }
    }

    [HarmonyPatch(typeof(GeneEditor), "clickGeneAssetAction")]
    internal static class OfficialGeneClickPatch
    {
        private static bool Prefix(GeneEditor __instance, GeneAsset pGeneAsset)
        {
            return OfficialGeneForce.ClickGene(__instance, pGeneAsset);
        }
    }

    [HarmonyPatch(typeof(LocusElement), "OnDrop")]
    internal static class OfficialGeneDropPatch
    {
        private static bool Prefix(LocusElement __instance,
            PointerEventData pEventData)
        {
            return OfficialGeneForce.DropGene(__instance, pEventData);
        }
    }

    [HarmonyPatch(typeof(LocusElement), "click")]
    internal static class OfficialLocusClickPatch
    {
        private static bool Prefix(LocusElement __instance)
        {
            return OfficialGeneForce.ClickLocus(__instance);
        }
    }

    [HarmonyPatch(typeof(LocusElement), "checkSprite")]
    internal static class OfficialLocusCheckSpritePatch
    {
        private static void Postfix(LocusElement __instance)
        {
            OfficialGeneForce.ShowSpecialLocusGene(__instance);
        }
    }

    [HarmonyPatch(typeof(Subspecies), "genesChangedEvent")]
    internal static class OfficialGeneChangedSuppressPatch
    {
        private static bool Prefix()
        {
            return OfficialGeneForce.SuppressSideEffectsDepth <= 0;
        }
    }

    [HarmonyPatch(typeof(Subspecies), "eventGMO")]
    internal static class OfficialGeneGmoSuppressPatch
    {
        private static bool Prefix()
        {
            return OfficialGeneForce.SuppressSideEffectsDepth <= 0;
        }
    }
}
