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
    ///    同一フレームで競合する。pAddAnimation=false で後者を外す。
    /// 2. showTooltip() のスケール操作は既定スケール相対ではなく絶対値
    ///    （localScale=(1,1,1) → DOScale(0.8f)）。GeneButton の既定は
    ///    プレハブ実測 0.6、LocusElement の既定は 0.8 のため、前者は
    ///    ホバーで拡大して 0.8 に固着し、後者は一瞬 1.0 へ跳ねる。
    ///    ツールチップ表示自体は本体に任せ、スケールだけ Postfix で
    ///    既定へ戻して Tween を止める（_tooltip_enabled=false のとき
    ///    本体は何もしないため、その場合は触らない）。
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
                // showTooltip Postfix の復帰先と、PointerExit が来ないまま
                // プールへ戻された場合の後始末用ガード（GeneButton 側と同等）
                var guard = __instance.GetComponent<OfficialUi.OfficialTileHoverGuard>()
                    ?? __instance.gameObject.AddComponent<OfficialUi.OfficialTileHoverGuard>();
                guard.DefaultScale = __instance.transform.localScale;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AllEditor] LocusElementFocusFixPatch failed: " + e);
            }
        }
    }

    /// <summary>
    /// AugmentationButton&lt;GeneAsset&gt;.showTooltip() の絶対値スケール
    /// （localScale=1 → DOScale(0.8f)）を、遺伝子系ボタン
    /// （GeneButton 既定0.6 / LocusElement 既定0.8）では無効化する。
    /// ツールチップ表示・未解禁の unlockElement 等は本体処理のまま。
    /// 本体は _tooltip_enabled=false のとき何もしないため、その場合は
    /// スケールにも触らない（座内 GeneButton の disableTooltip 経路）。
    /// clickAnimation が hoverAction に残っていた場合も、この Postfix の
    /// 後に走る clickAnimation の戻り先は _default_scale なので固着しない。
    /// </summary>
    [HarmonyPatch(typeof(AugmentationButton<GeneAsset>), "showTooltip")]
    internal static class GeneShowTooltipScaleFixPatch
    {
        private static readonly AccessTools.FieldRef<AugmentationButton<GeneAsset>, bool>
            TooltipEnabledRef =
                AccessTools.FieldRefAccess<AugmentationButton<GeneAsset>, bool>(
                    "_tooltip_enabled");
        private static readonly AccessTools.FieldRef<TipButton, Vector3>
            TipDefaultScaleRef =
                AccessTools.FieldRefAccess<TipButton, Vector3>("_default_scale");

        private static void Postfix(AugmentationButton<GeneAsset> __instance)
        {
            if (__instance == null) return;
            try
            {
                if (!TooltipEnabledRef(__instance)) return;
                var guard = __instance.GetComponent<OfficialUi.OfficialTileHoverGuard>();
                if (guard != null)
                {
                    guard.RestoreScale();
                    return;
                }
                // ガード未付与の経路（生成直後等）は TipButton の
                // 既定スケールへ戻す。既定が未初期化（zero）なら触らない
                TipButton tip = __instance.GetComponent<TipButton>();
                if (tip != null)
                {
                    Vector3 defaultScale = TipDefaultScaleRef(tip);
                    if (defaultScale != Vector3.zero)
                    {
                        OfficialUi.OfficialTileHoverGuard.KillTweens(
                            __instance.transform);
                        __instance.transform.localScale = defaultScale;
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AllEditor] GeneShowTooltipScaleFixPatch failed: " + e);
            }
        }
    }
}
