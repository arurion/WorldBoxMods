using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace AllEditor
{
    /// <summary>
    /// 手持ちアイテム描画の例外ガード（force_edit の ON/OFF によらず常時有効）。
    ///
    /// 背景: EquipmentAsset.getSprites() は gameplay_sprites を返すだけだが、
    /// 本体 ItemLibrary.loadSprites() は is_pool_weapon の装備しか読み込まない。
    /// それ以外の装備（防具・ヘルム・ブーツ・リング・アミュレット、
    /// テンプレート $weapon/$melee/$range 等、base_attack/hands/jaws/claws/
    /// snowball/bite/rocks/fire_hands、boat_* 船武器）は gameplay_sprites が
    /// null のまま、pool 武器でもテクスチャ欠落なら空配列になる。
    /// 通常は武器スロットに pool 武器しか入らないため表面化しないが、
    /// AllEditor の強制装備（スロット不一致）や、ロック解除で本体装備
    /// エディタに出た非表示武器（base_attack 等）を付けると、武器スロットの
    /// 装備が手持ち描画対象になり、ItemRendering.getItemMainSpriteFrame が
    /// sprites.Length で NullReferenceException を毎フレーム出す
    /// （Player.log 212,631行の主因。Parallel 描画経由で
    /// AggregateException としても再スローされる）。
    ///
    /// 対策は「描画できない手持ちアイテムは描かない」一点に寄せる。
    /// 装備自体は剥がさないので、既に付いてしまった装備でも例外が出ず、
    /// ステータス合算・攻撃判定は従来どおり働く。
    /// getItemMainSpriteFrame が null を返すだけでは、呼び出し側
    /// ActorManager.precalculateRenderDataParallel が
    /// cached.is_colored / DynamicSprites.getItemSpriteID(null) で
    /// 落ち直すため、checkHasRenderedItem と UnitAvatarLoader 側も止める。
    /// </summary>
    internal static class HandSpriteGuard
    {
        /// <summary>
        /// 手持ち描画できるスプライトを持つかどうか。
        /// Parallel 描画スレッドからも呼ばれるため、Unity API には触れず
        /// 配列と参照 null だけを見る（getSprites() は全実装とも
        /// gameplay_sprites フィールドを返すだけ）。
        /// アニメーションで後ろのフレームが選ばれることもあるため、
        /// 1枚でも null があれば描画不可とする。
        /// </summary>
        internal static bool HasDrawableSprites(IHandRenderer renderer)
        {
            if (renderer == null)
            {
                return false;
            }
            Sprite[] sprites;
            try
            {
                sprites = renderer.getSprites();
            }
            catch (Exception)
            {
                return false;
            }
            if (sprites == null || sprites.Length == 0)
            {
                return false;
            }
            for (int i = 0; i < sprites.Length; i++)
            {
                if ((object)sprites[i] == null)
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// Actor.getHandRendererAsset() / getRenderedToolOrItem() の
        /// 優先順（資源・工具 → 武器スロット）を、副作用なしで再現する。
        /// 本体版は _has_animated_item を書き換えるため、描画可否判定
        /// （Parallel 内）から直接呼ぶと状態更新が先行・二重化する。
        /// </summary>
        internal static IHandRenderer ResolveHandRenderer(Actor actor)
        {
            if (actor == null || actor.asset == null)
            {
                return null;
            }
            bool hasWeapon = HasWeapon(actor);
            if (actor.asset.use_tool_items && !(actor.has_attack_target && hasWeapon))
            {
                if (actor.inventory != null && actor.isCarryingResources())
                {
                    // 本体は資源が引けなくても工具へは進まず武器へ落ちる
                    // （inventory=null は本体でも正常状態で isCarryingResources
                    //  自体は null 安全だが、明示ガードしておく）
                    IHandRenderer resource = AssetManager.resources.get(
                        actor.inventory.getItemIDToRender());
                    if (resource != null)
                    {
                        return resource;
                    }
                }
                // hasTask() 自体が ai を無条件参照するため null 判定を先に
                else if (actor.ai != null && actor.hasTask() && actor.ai.task != null)
                {
                    UnitHandToolAsset tool = actor.ai.task.cached_hand_tool_asset;
                    if (tool != null)
                    {
                        return tool;
                    }
                }
            }
            if (hasWeapon)
            {
                Item item = actor.equipment.weapon.getItem();
                return item != null ? item.getAsset() : null;
            }
            return null;
        }

        private static bool HasWeapon(Actor actor)
        {
            // Actor.hasWeapon() と同じ判定（canUseItems は AllEditor の
            // パッチで装備所持時 true になる点も含めて本体に合わせる）
            return actor.canUseItems()
                && actor.equipment != null
                && actor.equipment.weapon != null
                && !actor.equipment.weapon.isEmpty();
        }
    }

    /// <summary>
    /// 本体の null/空チェック漏れを塞ぐ。呼び出し側のうち
    /// ActionLibrary と UnitAvatarLoader（非アニメ経路）は戻り値 null を
    /// チェック済み。ActorManager 経路は checkHasRenderedItem 側で止める。
    /// </summary>
    [HarmonyPatch(typeof(ItemRendering), "getItemMainSpriteFrame")]
    internal static class RenderGuardItemMainSpriteFramePatch
    {
        private static bool Prefix(IHandRenderer pHandRendererAsset, ref Sprite __result)
        {
            if (!HandSpriteGuard.HasDrawableSprites(pHandRendererAsset))
            {
                __result = null;
                return false;
            }
            return true;
        }
    }

    /// <summary>
    /// 描画できない手持ちアイテムは「描画対象なし」にする。
    /// ここを止めないと ActorManager が getRenderedItemSprite() の
    /// null を DynamicSprites.getItemSpriteID(null) へ渡して落ち直す。
    /// Parallel.For の中から呼ばれるため、判定は配列参照だけに留める。
    /// </summary>
    [HarmonyPatch(typeof(Actor), "checkHasRenderedItem")]
    internal static class RenderGuardCheckHasRenderedItemPatch
    {
        private static void Postfix(Actor __instance, ref bool __result)
        {
            if (!__result)
            {
                return;
            }
            try
            {
                IHandRenderer renderer =
                    HandSpriteGuard.ResolveHandRenderer(__instance);
                if (!HandSpriteGuard.HasDrawableSprites(renderer))
                {
                    __result = false;
                }
                else if (renderer.is_colored
                    && (__instance.kingdom == null
                        || __instance.kingdom.getColor() == null))
                {
                    // ActorManager の Parallel 描画は is_colored のとき
                    // actor.kingdom.getColor().GetHashCode() を無条件に呼ぶ。
                    // 通常は野生王国にも既定色があるため起きないが、色が
                    // 引けない状態ではワールド側だけ描画を止める
                    // （アバター側は色なしフォールバックで描く。下記参照）
                    __result = false;
                }
            }
            catch (Exception)
            {
                // 判定自体が失敗する状態では本体描画も例外になるため、
                // そのフレームは手持ちアイテムを描かない側に倒す
                __result = false;
            }
        }
    }

    /// <summary>
    /// アバター側の手持ちアイテム読み込み。アニメ経路は getSprites() を
    /// foreach して _item_sprites[添字] を引くため、null/空だとここで落ち、
    /// load() が途中で止まって半端な状態のまま Update が走り
    /// ArgumentOutOfRangeException へ連鎖する。描画不可なら
    /// _show_item=false にして本体処理ごとスキップする。
    /// </summary>
    [HarmonyPatch(typeof(UnitAvatarLoader), "loadItemSprites")]
    internal static class RenderGuardLoadItemSpritesPatch
    {
        private static bool Prefix(UnitAvatarLoader __instance)
        {
            try
            {
                ActorAvatarData data = AvatarFields.Data(__instance);
                if (data == null || data.asset == null || !data.asset.use_items
                    || !HandSpriteGuard.HasDrawableSprites(data.item_renderer))
                {
                    AvatarFields.ShowItem(__instance) = false;
                    // 前回表示のアイテム画像が有効なまま残らないようにする
                    AvatarFields.HideItemImage(__instance);
                    return false;
                }
            }
            catch (Exception)
            {
                AvatarFields.ShowItem(__instance) = false;
                AvatarFields.HideItemImage(__instance);
                return false;
            }
            return true;
        }
    }

    /// <summary>
    /// 本体 getColoredItemSprite は is_colored なのに kingdom_color が
    /// null だと InvalidOperationException を投げる。通常は野生王国にも
    /// 既定色（KingdomLibrary が共有既定色を補完）があるため踏まないが、
    /// 色なしで作られた ActorAvatarData 等では起こり得る。その場合は
    /// 本体の非 colored 経路と同じ「色なしキー」で引いて描画を続ける
    /// （アイテム自体は消さない）。
    /// </summary>
    [HarmonyPatch(typeof(UnitAvatarLoader), "getColoredItemSprite")]
    internal static class RenderGuardColoredItemSpritePatch
    {
        private static bool Prefix(UnitAvatarLoader __instance,
            Sprite pSprite, IHandRenderer pIHandRenderer, ref Sprite __result)
        {
            try
            {
                if (pIHandRenderer == null || !pIHandRenderer.is_colored)
                {
                    return true;
                }
                ActorAvatarData data = AvatarFields.Data(__instance);
                if (data != null && data.kingdom_color != null)
                {
                    return true;
                }
                __result = pSprite == null
                    ? null
                    : DynamicSprites.getCachedAtlasItemSprite(
                        DynamicSprites.getItemSpriteID(pSprite, (ColorAsset)null),
                        pSprite, null);
                return false;
            }
            catch (Exception)
            {
                // ガード自体の失敗時は本体処理に委ねる
                return true;
            }
        }
    }

    /// <summary>
    /// showAnimation は has_override_avatar_frames の分岐で
    /// _item_positions を埋めないのに、_show_item なら
    /// _item_positions[_last_frame_index] を引く（ArgumentOutOfRange）。
    /// アイテム画像スプライトが無い場合の setImageParams（sprite.rect）
    /// 参照も含め、その場合はアイテム表示を切ってから本体へ渡す。
    /// </summary>
    [HarmonyPatch(typeof(UnitAvatarLoader), "showAnimation")]
    internal static class RenderGuardShowAnimationPatch
    {
        private static void Prefix(UnitAvatarLoader __instance)
        {
            AvatarFields.SuppressItemIfUndrawable(__instance, true);
        }

        private static Exception Finalizer(UnitAvatarLoader __instance, Exception __exception)
        {
            return AvatarFields.SwallowIndexError(__instance, __exception);
        }
    }

    /// <summary>
    /// showStatic は _show_item のとき _animation_container.dict_frame_data
    /// を引く。has_override_sprite の種ではコンテナが作られないため、
    /// null のままならアイテム表示を切る。
    /// </summary>
    [HarmonyPatch(typeof(UnitAvatarLoader), "showStatic")]
    internal static class RenderGuardShowStaticPatch
    {
        private static void Prefix(UnitAvatarLoader __instance)
        {
            AvatarFields.SuppressItemIfUndrawable(__instance, false);
        }
    }

    /// <summary>
    /// load() が途中で止まった半端な状態や、フレーム数とアイテム位置
    /// リストの不整合（override フレーム等）で Update が添字例外を
    /// 毎フレーム出さないための保険。状態を直せる範囲は直し、
    /// それでも出た ArgumentOutOfRangeException だけは握り潰す
    /// （次の load() で正しい状態に戻る）。
    /// </summary>
    [HarmonyPatch(typeof(UnitAvatarLoader), "Update")]
    internal static class RenderGuardAvatarUpdatePatch
    {
        private static void Prefix(UnitAvatarLoader __instance)
        {
            try
            {
                if (AvatarFields.Died(__instance))
                {
                    return;
                }
                ActorAvatarData data = AvatarFields.Data(__instance);
                if (data == null)
                {
                    AvatarFields.ShowItem(__instance) = false;
                    AvatarFields.Animated(__instance) = false;
                    return;
                }
                if (AvatarFields.ShowItem(__instance))
                {
                    if (!HandSpriteGuard.HasDrawableSprites(data.item_renderer)
                        || (data.asset != null && data.asset.has_override_sprite)
                        || (data.item_renderer.is_animated
                            && AvatarFields.ItemSprites(__instance).Count == 0)
                        || (AvatarFields.Animated(__instance)
                            && AvatarFields.ItemShowFrames(__instance).Count
                                < AvatarFields.UnitSprites(__instance).Count))
                    {
                        AvatarFields.ShowItem(__instance) = false;
                        AvatarFields.HideItemImage(__instance);
                    }
                }
                if (AvatarFields.Animated(__instance)
                    && AvatarFields.UnitSprites(__instance).Count == 0)
                {
                    AvatarFields.Animated(__instance) = false;
                }
            }
            catch (Exception)
            {
                // ガード自体の失敗で本体 Update を止めない
            }
        }

        private static Exception Finalizer(UnitAvatarLoader __instance, Exception __exception)
        {
            return AvatarFields.SwallowIndexError(__instance, __exception);
        }
    }

    /// <summary>
    /// UnitAvatarLoader の private フィールドへの参照。
    /// Update から毎フレーム使うため FieldInfo.GetValue ではなく
    /// FieldRefAccess のデリゲートで引く。
    /// </summary>
    internal static class AvatarFields
    {
        private static readonly AccessTools.FieldRef<UnitAvatarLoader, ActorAvatarData> DataRef =
            AccessTools.FieldRefAccess<UnitAvatarLoader, ActorAvatarData>("_data");
        private static readonly AccessTools.FieldRef<UnitAvatarLoader, bool> ShowItemRef =
            AccessTools.FieldRefAccess<UnitAvatarLoader, bool>("_show_item");
        private static readonly AccessTools.FieldRef<UnitAvatarLoader, bool> AnimatedRef =
            AccessTools.FieldRefAccess<UnitAvatarLoader, bool>("_animated");
        private static readonly AccessTools.FieldRef<UnitAvatarLoader, bool> DiedRef =
            AccessTools.FieldRefAccess<UnitAvatarLoader, bool>("_died");
        private static readonly AccessTools.FieldRef<UnitAvatarLoader, Image> ItemImageRef =
            AccessTools.FieldRefAccess<UnitAvatarLoader, Image>("_item_image");
        private static readonly AccessTools.FieldRef<UnitAvatarLoader, AnimationContainerUnit>
            AnimationContainerRef =
                AccessTools.FieldRefAccess<UnitAvatarLoader, AnimationContainerUnit>(
                    "_animation_container");
        private static readonly AccessTools.FieldRef<UnitAvatarLoader, List<Sprite>> UnitSpritesRef =
            AccessTools.FieldRefAccess<UnitAvatarLoader, List<Sprite>>("_unit_sprites");
        private static readonly AccessTools.FieldRef<UnitAvatarLoader, List<Sprite>> ItemSpritesRef =
            AccessTools.FieldRefAccess<UnitAvatarLoader, List<Sprite>>("_item_sprites");
        private static readonly AccessTools.FieldRef<UnitAvatarLoader, List<bool>> ItemShowFramesRef =
            AccessTools.FieldRefAccess<UnitAvatarLoader, List<bool>>("_item_show_frames");

        internal static ActorAvatarData Data(UnitAvatarLoader loader)
        {
            return DataRef(loader);
        }

        internal static ref bool ShowItem(UnitAvatarLoader loader)
        {
            return ref ShowItemRef(loader);
        }

        internal static ref bool Animated(UnitAvatarLoader loader)
        {
            return ref AnimatedRef(loader);
        }

        internal static bool Died(UnitAvatarLoader loader)
        {
            return DiedRef(loader);
        }

        internal static List<Sprite> UnitSprites(UnitAvatarLoader loader)
        {
            return UnitSpritesRef(loader);
        }

        internal static List<Sprite> ItemSprites(UnitAvatarLoader loader)
        {
            return ItemSpritesRef(loader);
        }

        internal static List<bool> ItemShowFrames(UnitAvatarLoader loader)
        {
            return ItemShowFramesRef(loader);
        }

        internal static void HideItemImage(UnitAvatarLoader loader)
        {
            try
            {
                Image image = ItemImageRef(loader);
                if (image != null)
                {
                    image.enabled = false;
                }
            }
            catch (Exception)
            {
            }
        }

        /// <summary>
        /// showAnimation / showStatic の入口で、アイテム位置・スプライト・
        /// コンテナのどれかが欠けていたらアイテム表示を切る。
        /// 本体側が _item_image.enabled = _show_item 等で表示を合わせるため、
        /// ここではフラグを倒すだけでよい。
        /// </summary>
        internal static void SuppressItemIfUndrawable(UnitAvatarLoader loader, bool isAnimation)
        {
            try
            {
                if (!ShowItemRef(loader))
                {
                    return;
                }
                ActorAvatarData data = DataRef(loader);
                Image image = ItemImageRef(loader);
                bool undrawable =
                    data == null
                    || data.asset == null
                    || !HandSpriteGuard.HasDrawableSprites(data.item_renderer)
                    || image == null
                    || image.sprite == null
                    // showStatic は has_override_sprite だと sprite=null の
                    // まま dict_frame_data[sprite.name] を引いて落ち、
                    // showAnimation もコンテナ未生成（override 種では
                    // load がコンテナを作らない）だと同じ辞書引きで落ちる。
                    // 強制装備で手持ちが付いた override 種でも例外にしない
                    || data.asset.has_override_sprite
                    || AnimationContainerRef(loader) == null
                    || (isAnimation && data.asset.has_override_avatar_frames);
                if (undrawable)
                {
                    ShowItemRef(loader) = false;
                }
            }
            catch (Exception)
            {
                try
                {
                    ShowItemRef(loader) = false;
                }
                catch (Exception)
                {
                }
            }
        }

        internal static Exception SwallowIndexError(
            UnitAvatarLoader loader, Exception exception)
        {
            if (exception is ArgumentOutOfRangeException)
            {
                try
                {
                    ShowItemRef(loader) = false;
                    HideItemImage(loader);
                }
                catch (Exception)
                {
                }
                return null;
            }
            return exception;
        }
    }

    /// <summary>
    /// 遺伝子ツールチップの例外ガード（常時有効）。
    ///
    /// 背景: empty / temp_for_generation / bad / bonus_male / bonus_female /
    /// mutagenic は show_genepool_nucleobases=false のため
    /// GeneLibrary.regenerateBasicDNACodesWithLifeSeed が generateDNA を
    /// 呼ばず、genetic_code_* が '\0' のまま残る。AllEditor で空遺伝子を
    /// 通常座へ置いたり座種別を変換したりすると、本体
    /// Chromosome.getSynergyTooltipText が getNotConnectedText('\0') を呼び、
    /// NucleobaseHelper.getFullNucleobaseName が空ID→空文字を返すため、
    /// 長さ0への剰余と StringBuilderPool[index]='?' で
    /// ArgumentOutOfRangeException になる。
    ///
    /// DNA を生成してしまうと相乗判定（genetic_code_* の等値比較）まで
    /// 変わるため、表示名だけ "???????"（本体の接続不可表示と同じ長さ）
    /// に差し替える。
    /// </summary>
    [HarmonyPatch(typeof(NucleobaseHelper), "getFullNucleobaseName")]
    internal static class NucleobaseNameGuardPatch
    {
        private static bool Prefix(char pChar, ref string __result)
        {
            if (pChar == 'A' || pChar == 'C' || pChar == 'G' || pChar == 'T')
            {
                return true;
            }
            __result = "???????";
            return false;
        }
    }

    /// <summary>
    /// 遺伝子ツールチップの null ガード（常時有効）。
    ///
    /// 本体 showGene / showGeneDNASequence は pData.gene の null チェックが
    /// 無く、gene.isAvailable() で落ちる。Tooltip.hide() の Dispose で
    /// 中身が null 化された TooltipData が再利用された場合や、座数変更で
    /// locus_index が染色体の範囲外になった場合（getSynergyTooltipText 内で
    /// geneAt が null になる）に備え、表示前に正規化する。
    /// gene 自体が無い場合は表示を止める。
    /// </summary>
    [HarmonyPatch(typeof(TooltipLibrary), "showGene")]
    internal static class GeneTooltipGuardPatch
    {
        private static bool Prefix(TooltipData pData)
        {
            return Normalize(pData);
        }

        internal static bool Normalize(TooltipData pData)
        {
            if (pData == null || pData.gene == null)
            {
                return false;
            }
            // showGene は chromosome だけあって locus が無いと
            // chromosome.isVoidLocus(locus.locus_index) で落ちる
            if (pData.locus == null || pData.chromosome == null
                || pData.locus.locus_index < 0
                || pData.locus.locus_index >= pData.chromosome.genes.Count)
            {
                pData.locus = null;
                pData.chromosome = null;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(TooltipLibrary), "showGeneDNASequence")]
    internal static class GeneDnaTooltipGuardPatch
    {
        private static bool Prefix(TooltipData pData)
        {
            return GeneTooltipGuardPatch.Normalize(pData);
        }
    }
}
