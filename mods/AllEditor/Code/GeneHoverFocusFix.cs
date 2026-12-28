using System;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace AllEditor
{
    /// <summary>
    /// 遺伝子メニュー（AllEditor タイル & 公式 GeneEditor の両方）で
    /// ホバー／クリック後にフォーカスや縮小状態が戻らなくなるバグの修正。
    ///
    /// 原因:
    /// 1. AugmentationButton.initTooltip() が TipButton.setHoverAction(showTooltip)
    ///    を pAddAnimation=true（既定）で呼ぶため、showTooltip() 自身の
    ///    DOScale(0.8f) と clickAnimation() の DOScale(_default_scale) が
    ///    同一フレームで競合する。pAddAnimation=false で後者を外し、
    ///    ホバー終了時の復帰は OfficialTileHoverGuard が担う。
    /// 2. OfficialUi.CreateAugmentationButton() で Instantiate() 後に
    ///    tip.setDefaultScale(Vector3.one) を呼んでいないため _default_scale がズレる。
    /// 3. 公式 Button の Navigation.Automatic / Transition が未解除のため
    ///    EventSystem.currentSelectedGameObject に選択状態が張り付く。
    ///
    /// ※ DG.Tweening への直接参照を避け、既存の OfficialUi.OfficialTileHoverGuard を再利用する。
    /// </summary>
    internal static class GeneHoverFocusFix
    {
        internal static void ApplyToButton(Component buttonComponent, TooltipAction hoverShow, Vector3 defaultScale)
        {
            if (buttonComponent == null) return;

            GameObject go = buttonComponent.gameObject;
            Button button = buttonComponent.GetComponent<Button>();
            if (button != null)
            {
                // キーボード/選択状態の残留を防ぐ
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                button.transition = Selectable.Transition.None;
            }

            TipButton tip = go.GetComponent<TipButton>();
            if (tip != null)
            {
                tip.setDefaultScale(defaultScale);
                if (hoverShow != null)
                {
                    // pAddAnimation: false で clickAnimation との Tween 競合を切る
                    tip.setHoverAction(hoverShow, false);
                }
            }

            // 4f0a744 で追加済みの OfficialTileHoverGuard を流用して
            // PointerExit / OnDisable 時に DOTween.Kill + localScale 復帰させる。
            // 復帰先は等倍固定ではなく、このボタンの既定スケール
            // （公式プレハブの localScale が等倍とは限らないため）。
            var guard = go.GetComponent<OfficialUi.OfficialTileHoverGuard>()
                ?? go.AddComponent<OfficialUi.OfficialTileHoverGuard>();
            guard.DefaultScale = defaultScale;
        }
    }

    /// <summary>
    /// 公式 GeneButton がロードされたタイミングで競合 Tween・Navigation 残留を止める。
    /// </summary>
    [HarmonyPatch(typeof(GeneButton), "create")]
    internal static class GeneButtonFocusFixPatch
    {
        private static void Postfix(GeneButton __instance)
        {
            if (__instance == null) return;
            try
            {
                Vector3 scale = __instance.transform.localScale;
                if (scale == Vector3.zero) scale = Vector3.one;
                GeneHoverFocusFix.ApplyToButton(__instance, __instance.showTooltip, scale);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AllEditor] GeneButtonFocusFixPatch failed: " + e);
            }
        }
    }

    /// <summary>
    /// 公式 LocusElement の座スケール設定（LocusElement.cs:155）の後に
    /// Navigation 解除と HoverGuard 付与を適用する。
    /// ※ LocusElement は _normal_size/_super_size (0.8f) を使うため
    ///    localScale を Vector3.one で上書きしないこと！
    /// </summary>
    [HarmonyPatch(typeof(LocusElement), "show")]
    internal static class LocusElementFocusFixPatch
    {
        private static void Postfix(LocusElement __instance)
        {
            if (__instance == null) return;
            try
            {
                Button btn = __instance.GetComponent<Button>();
                if (btn != null)
                {
                    btn.navigation = new Navigation { mode = Navigation.Mode.None };
                }
                TipButton tip = __instance.GetComponent<TipButton>();
                if (tip != null)
                {
                    tip.setDefaultScale(__instance.transform.localScale);
                    tip.setHoverAction(__instance.showTooltip, false);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AllEditor] LocusElementFocusFixPatch failed: " + e);
            }
        }
    }
}
