using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace AllEditor
{
    /// <summary>
    /// 本体UIのロック解除（設定 force_edit が ON のときだけ有効）。
    ///
    /// 目的は AllEditor 独自ページではなく「本体の編集UI自体」を使えるように
    /// すること。docs/native-display-elements.md §3 の5系統に対応する:
    /// 1. プレミアム必須: Config.hasPremium 全体は書き換えない。全体を true に
    ///    すると神パワー（PlayerControl.clickedFinal）、広告表示・プレミアム
    ///    ボタン（PremiumElementsChecker / AdButtonTimer 等）、マップ生成
    ///    テンプレート、呪われた世界の実績判定（CursedSacrifice.justCursedWorld）
    ///    まで波及するため、対象クリック経路の hasPremium 参照だけを
    ///    Transpiler で差し替える（特性・装備・計画エディタ、遺伝子クリック、
    ///    遺伝子ドラッグ&ドロップ、世界法則クリック）。
    /// 2. 未解禁: BaseUnlockableAsset.isAvailable() を force 時 true にする。
    ///    ただし unlock() 実行中は抑止し、正規の解禁記録は従来どおり残す。
    /// 3. can_be_given / can_be_removed=false、装備・計画の
    ///    show_in_meta_editor=false、世界法則の requires_premium /
    ///    can_turn_off、計画の check_can_be_forced、種アセットの
    ///    タブ表示系フラグはアセット側を書き換える。元値は保持し、
    ///    force OFF へ戻った時点で復元する（SyncAssetFlags）。
    /// 4. ユニット画面タブ: 種フラグ書き換え（Traits / Mind / Genealogy /
    ///    Possession / お気に入り / 選択中ユニットパネルの各ボタン）+
    ///    Equipment は Actor.canEditEquipment、Plots は役割判定をパッチ。
    ///    装備候補の canEditItem 絞り込みとスロットの呪いも外す。
    /// 5. 亜種特性フィルタ: filter_traits / filter_trait_groups getter を
    ///    force 時 null にし、Subspecies.canAddTrait はエディタクリック中
    ///    だけ通す（シミュレーション側の付与には波及させない）。
    /// 6. 呪われた世界: アセットフラグ書き換え + 禁断の知識ボタンの表示条件
    ///    （CursedSacrifice.isWorldReadyForCURSE）を外し、ON/OFF の副作用は
    ///    本体クリック経路（on_state_enabled / on_switch）に任せる。
    /// 7. 反対特性: エディタクリック中（と特性レイン適用中）だけ
    ///    TraitTools.hasOppositeTraits（複数形・1引数）と
    ///    hasOppositeTrait（単数形・全オーバーロード）を false にして
    ///    自動除去と addTrait 側の対立チェックを止め、共存させる。
    ///    traits_to_remove（madness / desire 系の相互除去）も同様に止める。
    /// 8. 編集マーカー: 特性エディタ編集で自動付与されるマーカー
    ///    （個体・亜種出生=scar_of_divinity、亜種=gmo、派閥=geb、
    ///    文化=ethno_sculpted、言語=divine_encryption、
    ///    宗教=divine_insight）を force 時だけ止め、消しても
    ///    再付与されないようにする。eventGMO() 経由の gmo 付与も止める。
    /// 9. 装備・計画の自動付与: 公式装備エディタ／アイテム画面が付ける
    ///    divine_rune と、計画エディタが付ける voices_in_my_head を
    ///    force 時だけ止める（AllEditor 自身の意図的な付与は止めない）。
    /// 10. ロケール無し装備のツールチップ: show_in_meta_editor 解除で
    ///    出てくる has_locales=false の装備（base_attack 等）は
    ///    getLocaleID() が null を返し、ホバーで ArgumentNullException
    ///    になるため、タイトルは装備IDで代用する。
    ///
    /// force OFF 時は全パッチが素通りし、アセットフラグも元値へ戻るため
    /// 本体挙動に戻る。例外は「force ON 中に本体UIで付けた特性・装備・
    /// 法則状態」そのもので、これはデータとして残る（意図した編集結果）。
    /// 10 のツールチップガードだけは常時有効だが、本体が例外になる
    /// 入力（ロケールID null）でしか働かない。
    /// </summary>
    public static class LockUnlock
    {
        // ---- force_edit のキャッシュ ----
        // isAvailable() は描画・ツールチップ等から頻繁に呼ばれるため、
        // 設定読み取り（MetaPages.ForceEnabled）を短時間キャッシュする。
        private static bool _forceCached;
        private static bool _forceCacheValid;
        private static int _forceCacheTick;

        public static bool Force()
        {
            int now = Environment.TickCount;
            if (!_forceCacheValid || now < _forceCacheTick || now - _forceCacheTick > 500)
            {
                _forceCached = MetaPages.ForceEnabled();
                _forceCacheTick = now;
                _forceCacheValid = true;
            }
            return _forceCached;
        }

        /// <summary>
        /// 本体エディタのクリック処理中（特性レイン適用中を含む）の深度。
        /// 反対特性・亜種フィルタ・計画役割の迂回をこの範囲に限定し、
        /// シミュレーション側の通常付与には波及させないための目印。
        /// クリック処理はメインスレッドだが、addTrait / isAvailable 等は
        /// 並行ジョブからも呼ばれ得るため、深度はスレッドごとに分ける
        /// （メイン側の深度が並行側の通常付与へ漏れないようにする）。
        /// </summary>
        [ThreadStatic]
        internal static int EditorClickDepth;

        /// <summary>unlock() 実行中は isAvailable の強制 true を抑止する深度。</summary>
        [ThreadStatic]
        internal static int SuppressAvailableDepth;

        /// <summary>
        /// プレミアム判定の差し替え先。force 時だけ true を返し、
        /// それ以外は本体の Config.hasPremium をそのまま返す。
        /// </summary>
        public static bool HasPremiumOrForce()
        {
            SyncAssetFlags();
            // 呼び出し元画面のスコープで判定する（コンテキスト外は
            // Global = config の force_edit で従来どおり）
            return ForceEditState.IsOnCurrent() || Config.hasPremium;
        }

        /// <summary>
        /// 対象メソッド内の Config.hasPremium getter 呼び出しだけを
        /// HasPremiumOrForce へ差し替える Transpiler 本体。
        /// 本体更新で getter 呼び出しが消えた（フィールド化・別ヘルパー化等）
        /// 場合に無警告で無力化しないよう、置換0件は LogError で知らせる
        /// （BUG-12）。列挙の途中終了でも数え漏らさないよう実体化して返す。
        /// </summary>
        internal static IEnumerable<CodeInstruction> ReplacePremiumCheck(
            IEnumerable<CodeInstruction> instructions, string context)
        {
            MethodInfo replacement = AccessTools.Method(
                typeof(LockUnlock), nameof(HasPremiumOrForce));
            var result = new List<CodeInstruction>();
            int replaced = 0;
            foreach (CodeInstruction instruction in instructions)
            {
                var called = instruction.operand as MethodInfo;
                if (instruction.opcode == OpCodes.Call && called != null &&
                    called.Name == "get_hasPremium" &&
                    called.DeclaringType == typeof(Config))
                {
                    instruction.operand = replacement;
                    replaced++;
                }
                result.Add(instruction);
            }
            if (replaced == 0)
            {
                string message = "[AllEditor] ReplacePremiumCheck replaced 0 "
                    + "Config.hasPremium calls in " + context
                    + "; premium unlock for this path is inactive"
                    + " (game update may have changed the call site).";
                Main.LogError(message);
            }
            return result;
        }

        /// <summary>
        /// 公式装備エディタ／アイテム画面の addMod("divine_rune") 差し替え先。
        /// force 時だけ自動付与を止める。差し替えは対象メソッド内の
        /// 呼び出しだけなので、AllEditor の修飾子タイル等から意図的に
        /// divine_rune を付ける操作は従来どおり効く。
        /// </summary>
        public static bool AddModUnlessForce(Item item, string modId)
        {
            return AddModUnlessForceScoped(item, modId, ForceScope.Global);
        }

        /// <summary>装備画面スコープ版（EquipmentEditor / ItemWindow 用）。</summary>
        public static bool AddModUnlessForceEquipment(Item item, string modId)
        {
            return AddModUnlessForceScoped(item, modId, ForceScope.Equipment);
        }

        private static bool AddModUnlessForceScoped(Item item, string modId,
            ForceScope scope)
        {
            if (item == null)
            {
                return false;
            }
            if (modId == "divine_rune" && ForceEditState.IsOn(scope))
            {
                return false;
            }
            return item.addMod(modId);
        }

        /// <summary>
        /// 公式計画エディタの addStatusEffect("voices_in_my_head") 差し替え先。
        /// force 時だけ自動付与を止める（計画開始判定より前に付くため、
        /// 失敗時にも付いてしまう本体挙動もあわせて止まる）。
        /// </summary>
        public static bool AddStatusUnlessForce(BaseSimObject obj, string id,
            float overrideTimer, bool colorEffect)
        {
            return AddStatusUnlessForceScoped(obj, id, overrideTimer,
                colorEffect, ForceScope.Global);
        }

        /// <summary>計画画面スコープ版（PlotsEditor 用）。</summary>
        public static bool AddStatusUnlessForcePlots(BaseSimObject obj,
            string id, float overrideTimer, bool colorEffect)
        {
            return AddStatusUnlessForceScoped(obj, id, overrideTimer,
                colorEffect, ForceScope.Plots);
        }

        private static bool AddStatusUnlessForceScoped(BaseSimObject obj,
            string id, float overrideTimer, bool colorEffect, ForceScope scope)
        {
            if (obj == null)
            {
                return false;
            }
            if (id == "voices_in_my_head" && ForceEditState.IsOn(scope))
            {
                return false;
            }
            return obj.addStatusEffect(id, overrideTimer, colorEffect);
        }

        /// <summary>
        /// 対象メソッド内の指定メソッド呼び出し（call / callvirt）を
        /// 差し替え先へ置き換える Transpiler 本体。置換0件は
        /// ReplacePremiumCheck と同じく LogError で知らせる。
        /// </summary>
        internal static IEnumerable<CodeInstruction> ReplaceCall(
            IEnumerable<CodeInstruction> instructions, string context,
            Type declaringType, string methodName, string replacementName)
        {
            MethodInfo replacement = AccessTools.Method(
                typeof(LockUnlock), replacementName);
            var result = new List<CodeInstruction>();
            int replaced = 0;
            foreach (CodeInstruction instruction in instructions)
            {
                var called = instruction.operand as MethodInfo;
                if ((instruction.opcode == OpCodes.Call
                        || instruction.opcode == OpCodes.Callvirt)
                    && called != null
                    && called.Name == methodName
                    && called.DeclaringType == declaringType)
                {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = replacement;
                    replaced++;
                }
                result.Add(instruction);
            }
            if (replaced == 0)
            {
                string message = "[AllEditor] ReplaceCall replaced 0 "
                    + declaringType.Name + "." + methodName + " calls in "
                    + context + "; marker suppression for this path is "
                    + "inactive (game update may have changed the call site).";
                Main.LogError(message);
            }
            return result;
        }

        // ---- アセットフラグの書き換えと復元 ----

        private sealed class AugOriginal
        {
            public bool CanBeGiven;
            public bool CanBeRemoved;
            public bool ShowInMetaEditor;
            public bool Applied;
        }

        private sealed class ActorOriginal
        {
            public bool CanEditTraits;
            public bool CanEditEquipment;
            public bool InspectMind;
            public bool InspectGenealogy;
            public bool AllowPossession;
            public bool CanBeFavorited;
            public bool Applied;
        }

        private sealed class LawOriginal
        {
            public bool RequiresPremium;
            public bool CanTurnOff;
            public bool Applied;
        }

        private static readonly Dictionary<BaseAugmentationAsset, AugOriginal> _augOriginals =
            new Dictionary<BaseAugmentationAsset, AugOriginal>();
        private static readonly Dictionary<ActorAsset, ActorOriginal> _actorOriginals =
            new Dictionary<ActorAsset, ActorOriginal>();
        private static readonly Dictionary<WorldLawAsset, LawOriginal> _lawOriginals =
            new Dictionary<WorldLawAsset, LawOriginal>();
        private static readonly Dictionary<PlotAsset, PlotCheckerDelegate> _plotCheckers =
            new Dictionary<PlotAsset, PlotCheckerDelegate>();
        private static readonly HashSet<PlotAsset> _plotCheckerApplied =
            new HashSet<PlotAsset>();

        /// <summary>
        /// show_in_meta_editor の適用状態が変わったため、構築済みエディタの
        /// ボタン群を作り直す必要があるかどうか。次の reloadButtons の
        /// Prefix で構築済みエディタを dirty として記録し（_dirtyEditors）、
        /// 各エディタは自分の reloadButtons の時点でだけ作り直す（BUG-06）。
        /// 全エディタを即時破棄すると、表示中の別エディタが空になったり、
        /// OnEnable を経ない直接 reload 経路でフィルタ・グループ表示判定が
        /// 当て直されなかったりするため。
        /// </summary>
        private static bool _rebuildPending;
        private static readonly HashSet<BaseAugmentationsEditor> _dirtyEditors =
            new HashSet<BaseAugmentationsEditor>();

        private static readonly object _syncLock = new object();

        /// <summary>
        /// 強制編集のフラグ書き換えを除いた自然な can_be_given。
        /// 格子の警告枠・警告バッジ判定はこちらを使う。書き換え後の
        /// can_be_given をそのまま使うと強制 ON 中は全て付与可能扱いに
        /// なり、警告表示が消えてしまう（実機確認で発覚）。
        /// </summary>
        public static bool NaturalCanBeGiven(BaseAugmentationAsset asset)
        {
            if (asset == null)
            {
                return true;
            }
            lock (_syncLock)
            {
                AugOriginal original;
                if (_augOriginals.TryGetValue(asset, out original) && original.Applied)
                {
                    return original.CanBeGiven;
                }
            }
            return asset.can_be_given;
        }

        /// <summary>
        /// アセットフラグを force 状態へ同期する。UI の入口
        /// （エディタ再描画・ユニット画面表示・世界法則画面表示・
        /// 対象クリック）から呼ばれ、force ON で書き換え、OFF で復元する。
        /// ライブラリ未初期化の間は何もせず、次回呼び出しで再試行する。
        /// 後から追加されたアセット（他MOD等）も次回同期で拾う。
        /// </summary>
        public static void SyncAssetFlags()
        {
            lock (_syncLock)
            {
                try
                {
                    // ライブラリごとに画面スコープで同期する。個体特性は
                    // 出生特性エディタと共有アセットのためどちらか ON で通す。
                    // 種アセットの入口フラグ（can_edit_traits 等）は編集タブ・
                    // 鉛筆ボタンの表示条件でもあるため config 判定のまま。
                    SyncAugmentations(AssetManager.traits,
                        ForceEditState.IsOn(ForceScope.ActorTraits)
                        || ForceEditState.IsOn(ForceScope.SubspeciesBirthTraits));
                    SyncAugmentations(AssetManager.kingdoms_traits,
                        ForceEditState.IsOn(ForceScope.KingdomTraits));
                    SyncAugmentations(AssetManager.culture_traits,
                        ForceEditState.IsOn(ForceScope.CultureTraits));
                    SyncAugmentations(AssetManager.religion_traits,
                        ForceEditState.IsOn(ForceScope.ReligionTraits));
                    SyncAugmentations(AssetManager.clan_traits,
                        ForceEditState.IsOn(ForceScope.ClanTraits));
                    SyncAugmentations(AssetManager.language_traits,
                        ForceEditState.IsOn(ForceScope.LanguageTraits));
                    SyncAugmentations(AssetManager.subspecies_traits,
                        ForceEditState.IsOn(ForceScope.SubspeciesTraits));
                    SyncAugmentations(AssetManager.items,
                        ForceEditState.IsOn(ForceScope.Equipment));
                    SyncAugmentations(AssetManager.plots_library,
                        ForceEditState.IsOn(ForceScope.Plots));
                    SyncPlotCheckers(ForceEditState.IsOn(ForceScope.Plots));
                    SyncActorAssets(Force());
                    SyncWorldLaws(ForceEditState.IsOn(ForceScope.WorldLaws));
                }
                catch (Exception)
                {
                    // アセット初期化前などは次回の同期で再試行する
                }
            }
        }

        private static void SyncAugmentations<T>(AssetLibrary<T> library, bool force)
            where T : BaseAugmentationAsset
        {
            if (library == null || library.list == null)
            {
                return;
            }
            foreach (T asset in library.list)
            {
                if (asset == null)
                {
                    continue;
                }
                AugOriginal original;
                if (!_augOriginals.TryGetValue(asset, out original))
                {
                    original = new AugOriginal
                    {
                        CanBeGiven = asset.can_be_given,
                        CanBeRemoved = asset.can_be_removed,
                        ShowInMetaEditor = asset.show_in_meta_editor,
                        Applied = false
                    };
                    _augOriginals[asset] = original;
                }
                bool isItemOrPlot = asset is EquipmentAsset || asset is PlotAsset;
                if (force && !original.Applied)
                {
                    asset.can_be_given = true;
                    asset.can_be_removed = true;
                    if (isItemOrPlot)
                    {
                        // 素手・船武器や非表示計画のボタンも作らせる
                        asset.show_in_meta_editor = true;
                        _rebuildPending = true;
                    }
                    original.Applied = true;
                }
                else if (!force && original.Applied)
                {
                    asset.can_be_given = original.CanBeGiven;
                    asset.can_be_removed = original.CanBeRemoved;
                    if (isItemOrPlot)
                    {
                        asset.show_in_meta_editor = original.ShowInMetaEditor;
                        _rebuildPending = true;
                    }
                    original.Applied = false;
                }
            }
        }

        private static void SyncPlotCheckers(bool force)
        {
            if (AssetManager.plots_library == null || AssetManager.plots_library.list == null)
            {
                return;
            }
            foreach (PlotAsset plot in AssetManager.plots_library.list)
            {
                if (plot == null)
                {
                    continue;
                }
                if (!_plotCheckers.ContainsKey(plot))
                {
                    _plotCheckers[plot] = plot.check_can_be_forced;
                }
                if (force && !_plotCheckerApplied.Contains(plot))
                {
                    // 強制開始の条件判定（PlotsEditor / PlotButton のみで使用）。
                    // try_to_start_advanced 側の失敗までは保証しない。
                    plot.check_can_be_forced = null;
                    _plotCheckerApplied.Add(plot);
                }
                else if (!force && _plotCheckerApplied.Contains(plot))
                {
                    plot.check_can_be_forced = _plotCheckers[plot];
                    _plotCheckerApplied.Remove(plot);
                }
            }
        }

        private static void SyncActorAssets(bool force)
        {
            if (AssetManager.actor_library == null || AssetManager.actor_library.list == null)
            {
                return;
            }
            foreach (ActorAsset asset in AssetManager.actor_library.list)
            {
                if (asset == null)
                {
                    continue;
                }
                ActorOriginal original;
                if (!_actorOriginals.TryGetValue(asset, out original))
                {
                    original = new ActorOriginal
                    {
                        CanEditTraits = asset.can_edit_traits,
                        CanEditEquipment = asset.can_edit_equipment,
                        InspectMind = asset.inspect_mind,
                        InspectGenealogy = asset.inspect_genealogy,
                        AllowPossession = asset.allow_possession,
                        CanBeFavorited = asset.can_be_favorited,
                        Applied = false
                    };
                    _actorOriginals[asset] = original;
                }
                if (force && !original.Applied)
                {
                    // いずれも表示・操作入口の判定にだけ使われるフラグ。
                    // use_items は装備の使用可否そのもの（シミュレーション）に
                    // 効くため書き換えず、canEditEquipment 側で迂回する。
                    asset.can_edit_traits = true;
                    asset.can_edit_equipment = true;
                    asset.inspect_mind = true;
                    asset.inspect_genealogy = true;
                    asset.allow_possession = true;
                    asset.can_be_favorited = true;
                    original.Applied = true;
                }
                else if (!force && original.Applied)
                {
                    asset.can_edit_traits = original.CanEditTraits;
                    asset.can_edit_equipment = original.CanEditEquipment;
                    asset.inspect_mind = original.InspectMind;
                    asset.inspect_genealogy = original.InspectGenealogy;
                    asset.allow_possession = original.AllowPossession;
                    asset.can_be_favorited = original.CanBeFavorited;
                    original.Applied = false;
                }
            }
        }

        private static void SyncWorldLaws(bool force)
        {
            if (AssetManager.world_laws_library == null ||
                AssetManager.world_laws_library.list == null)
            {
                return;
            }
            foreach (WorldLawAsset law in AssetManager.world_laws_library.list)
            {
                if (law == null)
                {
                    continue;
                }
                LawOriginal original;
                if (!_lawOriginals.TryGetValue(law, out original))
                {
                    original = new LawOriginal
                    {
                        RequiresPremium = law.requires_premium,
                        CanTurnOff = law.can_turn_off,
                        Applied = false
                    };
                    _lawOriginals[law] = original;
                }
                if (force && !original.Applied)
                {
                    // 実質 world_law_cursed_world のみが該当する。
                    // リセット（resetToDefault）でも OFF へ戻せるようになる。
                    law.requires_premium = false;
                    law.can_turn_off = true;
                    original.Applied = true;
                }
                else if (!force && original.Applied)
                {
                    law.requires_premium = original.RequiresPremium;
                    law.can_turn_off = original.CanTurnOff;
                    original.Applied = false;
                }
            }
        }

        // ---- エディタボタン群の再構築 ----
        // groupsBuilder は初回 reloadButtons で1回だけ走るため、
        // show_in_meta_editor の書き換えだけでは構築済みエディタに
        // 非表示候補のボタンが増えず、逆に OFF へ戻しても消えない。
        // force 切替を検知したら構築済みエディタを dirty と記録し、
        // 各エディタが自分の reloadButtons に来た時点で、そのエディタ
        // だけを未構築状態へ戻して作り直させる（BUG-06 dirty 方式）。
        // 未構築のエディタは次回構築時に新しいフラグで作られるため
        // dirty にしない。

        internal static bool PrepareEditorReload(BaseAugmentationsEditor editor)
        {
            bool initialized = IsGroupsInitialized(editor);
            SyncAssetFlags();
            if (_rebuildPending)
            {
                MarkEditorsDirty();
            }
            bool dirty = _dirtyEditors.Remove(editor);
            if (dirty && initialized)
            {
                DestroyEditorGroups(editor);
            }
            return !initialized || dirty;
        }

        internal static void AfterEditorReload(BaseAugmentationsEditor editor, bool willBuild)
        {
            if (!willBuild || !IsGroupsInitialized(editor))
            {
                return;
            }
            // 作り直したボタン群へ、OnEnable 経路でしか当たらない
            // 判定を当て直す。直接 reloadButtons 経路（クリック後・
            // レイン切替等）では本体が checkEnabledGroups を呼ばないため、
            // ここで呼ばないと空グループ・フィルタ対象グループが残る。
            // 順序は本体 OnEnable と同じくフィルタ→グループ表示判定
            // （checkEnabledGroups はボタンの activeSelf を数える）。
            ReapplyTraitFilter(editor);
            InvokeCheckEnabledGroups(editor);
        }

        private static void MarkEditorsDirty()
        {
            BaseAugmentationsEditor[] editors;
            try
            {
                editors = UnityEngine.Object.FindObjectsOfType<BaseAugmentationsEditor>(true);
            }
            catch (Exception)
            {
                // 列挙できなければ pending を残し、次の reload で再試行する
                return;
            }
            _rebuildPending = false;
            _dirtyEditors.RemoveWhere(e => e == null);
            foreach (BaseAugmentationsEditor editor in editors)
            {
                if (editor != null && IsGroupsInitialized(editor))
                {
                    _dirtyEditors.Add(editor);
                }
            }
        }

        private static void DestroyEditorGroups(BaseAugmentationsEditor editor)
        {
            try
            {
                var groups = new List<object>();
                // dict_groups / all_augmentation_buttons は基底ではなく
                // AugmentationsEditor<...> 側の宣言。GetFieldValue が
                // 派生型から基底へ辿るためそのまま引ける
                var dict = GetFieldValue(editor, "dict_groups") as IDictionary;
                if (dict != null)
                {
                    foreach (object value in dict.Values)
                    {
                        groups.Add(value);
                    }
                    dict.Clear();
                }
                var buttons = GetFieldValue(editor, "all_augmentation_buttons") as IList;
                if (buttons != null)
                {
                    buttons.Clear();
                }
                // 破棄で例外が出ても辞書・リスト・初期化フラグは
                // 整合した状態にしておく（groupsBuilder の Add 重複防止）
                SetGroupsInitialized(editor, false);
                foreach (object group in groups)
                {
                    var behaviour = group as MonoBehaviour;
                    if (behaviour != null)
                    {
                        UnityEngine.Object.DestroyImmediate(behaviour.gameObject);
                    }
                }
            }
            catch (Exception)
            {
                // 再構築失敗時も reloadButtons 自体は本体に任せる
            }
        }

        private static void InvokeCheckEnabledGroups(BaseAugmentationsEditor editor)
        {
            try
            {
                // protected virtual。具象型から辿り、最も派生した override
                // （TraitsEditor は filter_trait_groups も見る）を呼ぶ
                for (Type t = editor.GetType(); t != null; t = t.BaseType)
                {
                    MethodInfo method = t.GetMethod("checkEnabledGroups",
                        BindingFlags.Instance | BindingFlags.Public |
                        BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                    if (method != null)
                    {
                        method.Invoke(editor, null);
                        return;
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        /// <summary>
        /// ボタン群を作り直した直後は TraitsEditor.OnEnable のフィルタ適用が
        /// 済んでいない（空リストに対して走っている）ため、ここで当て直す。
        /// force 時は filter getter が null を返すので全件表示になる。
        /// </summary>
        private static void ReapplyTraitFilter(BaseAugmentationsEditor editor)
        {
            try
            {
                if (editor.rain_editor)
                {
                    return;
                }
                PropertyInfo property = FindProperty(editor.GetType(), "filter_traits");
                if (property == null)
                {
                    return;
                }
                var filter = property.GetValue(editor, null) as List<string>;
                if (filter == null)
                {
                    return;
                }
                var buttons = GetFieldValue(editor, "all_augmentation_buttons") as IList;
                if (buttons == null)
                {
                    return;
                }
                foreach (object button in buttons)
                {
                    var behaviour = button as MonoBehaviour;
                    if (behaviour == null)
                    {
                        continue;
                    }
                    object augmentationButton = GetFieldValue(button, "augmentation_button");
                    if (augmentationButton == null)
                    {
                        continue;
                    }
                    MethodInfo getAsset = augmentationButton.GetType().GetMethod(
                        "getElementAsset",
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    var asset = getAsset != null
                        ? getAsset.Invoke(augmentationButton, null) as BaseAugmentationAsset
                        : null;
                    if (asset != null)
                    {
                        behaviour.gameObject.SetActive(!filter.Contains(asset.id));
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        private static bool IsGroupsInitialized(BaseAugmentationsEditor editor)
        {
            object value = GetFieldValue(editor, "_groups_initialized");
            return value is bool && (bool)value;
        }

        private static void SetGroupsInitialized(BaseAugmentationsEditor editor, bool value)
        {
            FieldInfo field = FindField(editor.GetType(), "_groups_initialized");
            if (field != null)
            {
                field.SetValue(editor, value);
            }
        }

        // ---- リフレクション補助 ----

        internal static FieldInfo FindField(Type type, string name)
        {
            for (Type t = type; t != null; t = t.BaseType)
            {
                FieldInfo field = t.GetField(name,
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic |
                    BindingFlags.DeclaredOnly);
                if (field != null)
                {
                    return field;
                }
            }
            return null;
        }

        internal static PropertyInfo FindProperty(Type type, string name)
        {
            for (Type t = type; t != null; t = t.BaseType)
            {
                PropertyInfo property = t.GetProperty(name,
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic |
                    BindingFlags.DeclaredOnly);
                if (property != null)
                {
                    return property;
                }
            }
            return null;
        }

        internal static object GetFieldValue(object instance, string name)
        {
            if (instance == null)
            {
                return null;
            }
            FieldInfo field = FindField(instance.GetType(), name);
            return field != null ? field.GetValue(instance) : null;
        }

        /// <summary>
        /// 具象エディタ型から、閉じたジェネリック基底
        /// （AugmentationsEditor&lt;...&gt; 等）に宣言されたメソッドを引く。
        /// ActorTraitsEditor と SubspeciesBirthTraitsEditor のように
        /// 同じ閉じた基底を共有する場合は同一 MethodInfo になるため、
        /// 呼び出し側で重複排除する。
        /// </summary>
        internal static MethodInfo FindClosedBaseMethod(
            Type concreteType, Type genericDefinition, string methodName)
        {
            for (Type t = concreteType; t != null; t = t.BaseType)
            {
                if (t.IsGenericType && t.GetGenericTypeDefinition() == genericDefinition)
                {
                    return t.GetMethod(methodName,
                        BindingFlags.Instance | BindingFlags.Public |
                        BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                }
            }
            return null;
        }

        internal static readonly Type[] EditorTypes =
        {
            typeof(ActorTraitsEditor),
            typeof(SubspeciesBirthTraitsEditor),
            typeof(KingdomTraitsEditor),
            typeof(CultureTraitsEditor),
            typeof(ReligionTraitsEditor),
            typeof(ClanTraitsEditor),
            typeof(LanguageTraitsEditor),
            typeof(SubspeciesTraitsEditor),
            typeof(EquipmentEditor),
            typeof(PlotsEditor)
        };

        internal static readonly Type[] TraitTypes =
        {
            typeof(ActorTrait),
            typeof(KingdomTrait),
            typeof(CultureTrait),
            typeof(ReligionTrait),
            typeof(ClanTrait),
            typeof(LanguageTrait),
            typeof(SubspeciesTrait)
        };
    }

    // ===================================================================
    // 1. プレミアム必須の解除（対象クリック経路のみ）
    // ===================================================================

    /// <summary>
    /// 特性・装備・計画エディタ（メタ画面とレインの両方）のクリック。
    /// ジェネリック基底 AugmentationsEditor&lt;...&gt;.editorButtonClick を
    /// 具象エディタごとに閉じた型で列挙してパッチする。
    /// あわせてクリック処理中の深度を立て、反対特性・亜種フィルタ・
    /// 計画役割の迂回範囲をこのクリック内に限定する。
    /// </summary>
    [HarmonyPatch]
    internal static class LockUnlockEditorButtonClickPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            var seen = new HashSet<MethodBase>();
            foreach (Type editorType in LockUnlock.EditorTypes)
            {
                MethodInfo method = LockUnlock.FindClosedBaseMethod(
                    editorType, typeof(AugmentationsEditor<,,,,,,>), "editorButtonClick");
                if (method != null && seen.Add(method))
                {
                    yield return method;
                }
            }
        }

        private static void Prefix(object __instance, out bool __state)
        {
            ForceEditState.PushScope(
                ForceEditState.ScopeOfEditor(__instance));
            __state = ForceEditState.IsOnCurrent();
            if (__state)
            {
                LockUnlock.EditorClickDepth++;
            }
        }

        private static System.Exception Finalizer(bool __state, System.Exception __exception)
        {
            if (__state)
            {
                LockUnlock.EditorClickDepth--;
            }
            ForceEditState.PopScope();
            return __exception;
        }

        private static IEnumerable<CodeInstruction> Transpiler(
            IEnumerable<CodeInstruction> instructions)
        {
            return LockUnlock.ReplacePremiumCheck(instructions, "AugmentationsEditor.editorButtonClick");
        }
    }

    /// <summary>遺伝子プールからの差し替えクリック。</summary>
    [HarmonyPatch(typeof(GeneEditor), "clickGeneAssetAction")]
    internal static class LockUnlockGeneClickPatch
    {
        private static void Prefix()
        {
            ForceEditState.PushScope(ForceScope.SubspeciesGenes);
        }

        private static System.Exception Finalizer(System.Exception __exception)
        {
            ForceEditState.PopScope();
            return __exception;
        }

        private static IEnumerable<CodeInstruction> Transpiler(
            IEnumerable<CodeInstruction> instructions)
        {
            return LockUnlock.ReplacePremiumCheck(instructions, "GeneEditor.clickGeneAssetAction");
        }
    }

    /// <summary>遺伝子のドラッグ&ドロップ（座位へのドロップ）。</summary>
    [HarmonyPatch(typeof(LocusElement), "OnDrop")]
    internal static class LockUnlockLocusDropPatch
    {
        private static void Prefix()
        {
            ForceEditState.PushScope(ForceScope.SubspeciesGenes);
        }

        private static System.Exception Finalizer(System.Exception __exception)
        {
            ForceEditState.PopScope();
            return __exception;
        }

        private static IEnumerable<CodeInstruction> Transpiler(
            IEnumerable<CodeInstruction> instructions)
        {
            return LockUnlock.ReplacePremiumCheck(instructions, "LocusElement.OnDrop");
        }
    }

    /// <summary>
    /// 世界法則クリック。requires_premium はアセット書き換えでも外れるが、
    /// 同期前クリックに備えて判定自体も差し替える。
    /// ON/OFF の副作用は本体クリック経路にそのまま任せる。
    /// </summary>
    [HarmonyPatch(typeof(WorldLawElement), "click")]
    internal static class LockUnlockWorldLawClickPatch
    {
        private static void Prefix()
        {
            ForceEditState.PushScope(ForceScope.WorldLaws);
            LockUnlock.SyncAssetFlags();
        }

        private static System.Exception Finalizer(System.Exception __exception)
        {
            ForceEditState.PopScope();
            return __exception;
        }

        private static IEnumerable<CodeInstruction> Transpiler(
            IEnumerable<CodeInstruction> instructions)
        {
            return LockUnlock.ReplacePremiumCheck(instructions, "WorldLawElement.click");
        }
    }

    // ===================================================================
    // 2. 未解禁の解除
    // ===================================================================

    /// <summary>
    /// force 時は全カテゴリ解禁扱いにする。知識画面の解禁数表示は
    /// isUnlockedByPlayer() を使うため件数は変わらないが、アイコンの
    /// 黒表示・ツールチップの秘匿・未探索スプライト・探索系実績の
    /// カウント・ランダム付与候補（特性/遺伝子）・スポーン候補には
    /// 「解禁済み」として波及する（docs の想定どおりの副作用）。
    /// </summary>
    [HarmonyPatch(typeof(BaseUnlockableAsset), "isAvailable")]
    internal static class LockUnlockIsAvailablePatch
    {
        private static void Postfix(ref bool __result)
        {
            if (!__result && LockUnlock.SuppressAvailableDepth == 0 && ForceEditState.IsOnCurrent())
            {
                __result = true;
            }
        }
    }

    /// <summary>
    /// unlock() 本体は isAvailable() が true だと早期 return するため、
    /// 実行中だけ強制 true を抑止して正規の解禁記録を残せるようにする。
    /// 呼び出し側が !isAvailable() で gate している経路
    /// （ユニット画面表示時の種解禁、ホバー解禁）は force 中は呼ばれず、
    /// 進捗へは記録されない点に注意。
    /// </summary>
    [HarmonyPatch]
    internal static class LockUnlockUnlockSuppressPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            Type[] types =
            {
                typeof(BaseUnlockableAsset),
                typeof(ActorAsset),
                typeof(ItemAsset)
            };
            foreach (Type type in types)
            {
                MethodInfo method = type.GetMethod("unlock",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly,
                    null, new[] { typeof(bool) }, null);
                if (method != null)
                {
                    yield return method;
                }
            }
        }

        private static void Prefix()
        {
            LockUnlock.SuppressAvailableDepth++;
        }

        // Postfix は本体が例外を投げると走らないため Finalizer で戻す。
        // 戻し漏れると以後セッション中ずっと isAvailable 強制が死ぬ。
        private static Exception Finalizer(Exception __exception)
        {
            LockUnlock.SuppressAvailableDepth--;
            return __exception;
        }
    }

    // ===================================================================
    // 3・4. アセットフラグ同期の入口とタブ・候補の非表示解除
    // ===================================================================

    /// <summary>
    /// エディタ再描画の入口でフラグ同期と、必要ならボタン群の再構築を行う。
    /// 派生側 reloadButtons は冒頭で base.reloadButtons() を呼ぶため、
    /// ここで作り直しても派生側の走査は新しいボタン群に対して走る。
    /// </summary>
    [HarmonyPatch(typeof(BaseAugmentationsEditor), "reloadButtons")]
    internal static class LockUnlockEditorReloadPatch
    {
        private sealed class ReloadState
        {
            internal bool Rebuilt;
            internal bool Popped;
        }

        private static void Prefix(BaseAugmentationsEditor __instance,
            out ReloadState __state)
        {
            __state = new ReloadState();
            ForceEditState.PushScope(
                ForceEditState.ScopeOfEditor(__instance));
            __state.Rebuilt = LockUnlock.PrepareEditorReload(__instance);
        }

        private static void Postfix(BaseAugmentationsEditor __instance,
            ReloadState __state)
        {
            try
            {
                LockUnlock.AfterEditorReload(__instance, __state.Rebuilt);
            }
            finally
            {
                ForceEditState.PopScope();
                __state.Popped = true;
            }
        }

        // 本体・Prefix が例外を投げると Postfix が走らずスコープが
        // 1つ残って以後の判定がずれるため、Finalizer でも戻す。
        private static Exception Finalizer(Exception __exception,
            ReloadState __state)
        {
            if (__state != null && !__state.Popped)
            {
                ForceEditState.PopScope();
                __state.Popped = true;
            }
            return __exception;
        }
    }

    /// <summary>ユニット画面表示前に種フラグを同期する（タブ・お気に入り星）。</summary>
    [HarmonyPatch(typeof(UnitWindow), "showMainInfo")]
    internal static class LockUnlockUnitWindowSyncPatch
    {
        private static void Prefix()
        {
            LockUnlock.SyncAssetFlags();
        }
    }

    /// <summary>Plots タブは王・領主・派閥所属でなくても表示する。</summary>
    [HarmonyPatch(typeof(UnitWindow), "isPlotsTabAllowed")]
    internal static class LockUnlockPlotsTabPatch
    {
        private static void Postfix(ref bool __result)
        {
            if (LockUnlock.Force())
            {
                __result = true;
            }
        }
    }

    /// <summary>
    /// 選択中ユニットパネルのボタン群。Traits / Equipment / Mind /
    /// Genealogy は種フラグ書き換えで表示され、Plots だけ役割判定のため
    /// ここで表示へ戻す。
    /// </summary>
    [HarmonyPatch(typeof(SelectedUnitTab), "updateButtons")]
    internal static class LockUnlockSelectedUnitButtonsPatch
    {
        private static void Prefix()
        {
            LockUnlock.SyncAssetFlags();
        }

        private static void Postfix(SelectedUnitTab __instance)
        {
            if (!LockUnlock.Force())
            {
                return;
            }
            try
            {
                var button = LockUnlock.GetFieldValue(__instance, "_button_plots_tab")
                    as Component;
                if (button != null)
                {
                    button.gameObject.SetActive(true);
                }
            }
            catch (Exception)
            {
            }
        }
    }

    // 装備タブ表示と EquipmentEditor.OnEnable の早期 return 解除
    // （Actor.canEditEquipment）は、所持時にも開く UnitPages 側の
    // ActorCanEditEquipmentPatch へ統合した（BUG-09 二重パッチ整理）。
    // force ON で開く挙動はそちらが LockUnlock.Force() を見て維持する。

    /// <summary>装備候補の can_edit_equipment 絞り込み解除（装備レイン含む）。</summary>
    [HarmonyPatch(typeof(ActorAsset), "canEditItem")]
    internal static class LockUnlockCanEditItemPatch
    {
        private static void Postfix(ref bool __result)
        {
            if (ForceEditState.IsOn(ForceScope.Equipment))
            {
                __result = true;
            }
        }
    }

    /// <summary>呪われた装備のスロット付け替え解除（本体UI判定のみ）。</summary>
    [HarmonyPatch(typeof(ActorEquipmentSlot), "canChangeSlot")]
    internal static class LockUnlockCanChangeSlotPatch
    {
        private static void Postfix(ref bool __result)
        {
            if (ForceEditState.IsOn(ForceScope.Equipment))
            {
                __result = true;
            }
        }
    }

    /// <summary>
    /// 計画の役割条件（王・領主・派閥員）。エディタクリック中だけ通し、
    /// 自律行動（BehTryNewPlot の checkIsPossible）には波及させない。
    /// </summary>
    [HarmonyPatch(typeof(PlotAsset), "canBeDoneByRole")]
    internal static class LockUnlockPlotRolePatch
    {
        private static void Postfix(ref bool __result)
        {
            if (LockUnlock.EditorClickDepth > 0 && ForceEditState.IsOn(ForceScope.Plots))
            {
                __result = true;
            }
        }
    }

    /// <summary>
    /// 計画ボタンの灰色表示（役割・条件不足）を force 時は白へ戻す。
    /// 選択中・未解禁の色は本体判定のまま。
    /// </summary>
    [HarmonyPatch(typeof(PlotButton), "updateIconColor")]
    internal static class LockUnlockPlotButtonColorPatch
    {
        private static void Postfix(PlotButton __instance, bool pSelected)
        {
            if (!ForceEditState.IsOn(ForceScope.Plots) || pSelected)
            {
                return;
            }
            try
            {
                object isEditor = LockUnlock.GetFieldValue(__instance, "is_editor_button");
                if (!(isEditor is bool) || !(bool)isEditor)
                {
                    return;
                }
                if (__instance.augmentation_asset == null ||
                    !__instance.augmentation_asset.isAvailable())
                {
                    return;
                }
                var image = LockUnlock.GetFieldValue(__instance, "image") as Image;
                if (image != null)
                {
                    image.color = Toolbox.color_white;
                }
            }
            catch (Exception)
            {
            }
        }
    }

    // ===================================================================
    // 5. 亜種特性フィルタの解除
    // ===================================================================

    /// <summary>
    /// trait_filter_subspecies / trait_group_filter_subspecies による
    /// 候補・グループ非表示を force 時だけ無効化する。
    /// 種アセットのリスト自体は書き換えない。
    /// </summary>
    [HarmonyPatch]
    internal static class LockUnlockSubspeciesFilterPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            string[] names = { "filter_traits", "filter_trait_groups" };
            foreach (string name in names)
            {
                PropertyInfo property = typeof(SubspeciesTraitsEditor).GetProperty(name,
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic |
                    BindingFlags.DeclaredOnly);
                MethodInfo getter = property != null ? property.GetGetMethod(true) : null;
                if (getter != null)
                {
                    yield return getter;
                }
            }
        }

        private static void Postfix(ref List<string> __result)
        {
            if (ForceEditState.IsOn(ForceScope.SubspeciesTraits))
            {
                __result = null;
            }
        }
    }

    /// <summary>
    /// 亜種特性の付与可否フィルタ。表示だけでなく addTrait 側でも
    /// 弾かれるため、エディタクリック中だけ通す。
    /// </summary>
    [HarmonyPatch(typeof(Subspecies), "canAddTrait")]
    internal static class LockUnlockSubspeciesCanAddTraitPatch
    {
        private static void Postfix(ref bool __result)
        {
            // 深度を先に見る: 並行ジョブ側では深度0で短絡し、
            // スコープスタック（メインスレッド管理）へ触れない
            if (LockUnlock.EditorClickDepth > 0 && ForceEditState.IsOnCurrent())
            {
                __result = true;
            }
        }
    }

    // ===================================================================
    // 6. 世界法則（呪われた世界）の解除
    // ===================================================================

    /// <summary>
    /// 禁断の知識ボタンの表示条件解除。説明文の出し分け・警告表示・
    /// ブラックホール演出と、世界法則画面のインサルト文表示条件にも
    /// 同じ判定が使われているため、それらも「条件達成」側の表示になる。
    /// </summary>
    [HarmonyPatch(typeof(CursedSacrifice), "isWorldReadyForCURSE")]
    internal static class LockUnlockCursedWorldReadyPatch
    {
        private static void Postfix(ref bool __result)
        {
            if (ForceEditState.IsOn(ForceScope.WorldLaws))
            {
                __result = true;
            }
        }
    }

    /// <summary>世界法則画面表示前に法則フラグを同期する。</summary>
    [HarmonyPatch(typeof(WorldLawsWindow), "OnEnable")]
    internal static class LockUnlockWorldLawsSyncPatch
    {
        private static void Prefix()
        {
            LockUnlock.SyncAssetFlags();
        }
    }

    /// <summary>遺伝子画面表示前にフラグを同期する（ドラッグ可否の再評価前）。</summary>
    [HarmonyPatch(typeof(GeneEditor), "OnEnable")]
    internal static class LockUnlockGeneEditorSyncPatch
    {
        private static void Prefix()
        {
            LockUnlock.SyncAssetFlags();
        }
    }

    // ===================================================================
    // 7. 反対特性の共存
    // ===================================================================

    /// <summary>
    /// エディタクリック中（特性レイン適用中を含む）だけ
    /// hasOppositeTraits を false にする。これで TraitsEditor の
    /// 反対特性自動除去ループ（metaAugmentationClick /
    /// rainAugmentationClick が opposite_traits を直接回す箇所は
    /// この判定でゲートされている）、レイン選択リストからの除去、
    /// removeOppositeTraits が同時に止まる。
    /// ロード時の fillTraitAssetsFromStringList はこの範囲外のため、
    /// 共存させた対立ペアは再ロードで片方が落ち得る
    /// （AllEditor 独自ページの強制マーカー経由なら復元される）。
    /// </summary>
    [HarmonyPatch]
    internal static class LockUnlockHasOppositeTraitsPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            // 複数形は1引数のジェネリック版だけが実在する
            // （TraitTools.cs。2引数版は無い）
            MethodInfo definition = typeof(TraitTools).GetMethod("hasOppositeTraits",
                BindingFlags.Public | BindingFlags.Static);
            if (definition == null)
            {
                yield break;
            }
            foreach (Type traitType in LockUnlock.TraitTypes)
            {
                yield return definition.MakeGenericMethod(traitType);
            }
        }

        private static void Postfix(ref bool __result)
        {
            if (__result && LockUnlock.EditorClickDepth > 0
                && ForceEditState.IsOnCurrent())
            {
                __result = false;
            }
        }
    }

    /// <summary>
    /// 単数形 hasOppositeTrait の全オーバーロード
    /// （ジェネリック版・ActorTrait 専用版・ID 文字列版）も同じ条件で
    /// false にする。本体実装は内部で複数形を呼ぶため通常は上の
    /// パッチだけで足りるが、addTrait 側の対立チェック
    /// （Actor / MetaObjectWithTraits / SubspeciesActorBirthTraits の
    /// hasOppositeTrait 経由）が複数形パッチの空振り・インライン化に
    /// 左右されないよう、入口側でも止める。
    /// </summary>
    [HarmonyPatch]
    internal static class LockUnlockHasOppositeTraitPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (MethodInfo method in typeof(TraitTools).GetMethods(
                BindingFlags.Public | BindingFlags.Static))
            {
                if (method.Name != "hasOppositeTrait")
                {
                    continue;
                }
                if (method.IsGenericMethodDefinition)
                {
                    foreach (Type traitType in LockUnlock.TraitTypes)
                    {
                        yield return method.MakeGenericMethod(traitType);
                    }
                }
                else
                {
                    yield return method;
                }
            }
        }

        private static void Postfix(ref bool __result)
        {
            if (__result && LockUnlock.EditorClickDepth > 0
                && ForceEditState.IsOnCurrent())
            {
                __result = false;
            }
        }
    }

    /// <summary>
    /// traits_to_remove（madness / desire 系）の自動除去を
    /// エディタクリック中だけ止めるための退避管理。
    /// pTrait は AssetManager.traits の全個体共有シングルトンなので、
    /// 復元漏れはセッション中ずっと自動除去が消えたままになる。
    /// そのため復元は Postfix ではなく Finalizer で行い（例外時も走る）、
    /// 同じ特性への再入（ネストした addTrait）では参照カウントで
    /// 最外側の退避値だけを保持して、カウントが 0 に戻った時点で復元する。
    /// </summary>
    internal static class TraitsToRemoveGuard
    {
        private sealed class Entry
        {
            internal ActorTrait[] Saved;
            internal int Depth;
        }

        private static readonly Dictionary<ActorTrait, Entry> Entries =
            new Dictionary<ActorTrait, Entry>();
        private static readonly object Gate = new object();

        /// <summary>退避を開始したら true（対応する Release が必要）。</summary>
        internal static bool Acquire(ActorTrait pTrait)
        {
            if (LockUnlock.EditorClickDepth <= 0 || pTrait == null
                || !ForceEditState.IsOnCurrent())
            {
                return false;
            }
            lock (Gate)
            {
                Entry entry;
                if (Entries.TryGetValue(pTrait, out entry))
                {
                    // 再入: 既に null 化済み。退避値は最外側のものを保持
                    entry.Depth++;
                    return true;
                }
                if (pTrait.traits_to_remove == null)
                {
                    return false;
                }
                Entries[pTrait] = new Entry
                {
                    Saved = pTrait.traits_to_remove,
                    Depth = 1
                };
                pTrait.traits_to_remove = null;
                return true;
            }
        }

        internal static void Release(ActorTrait pTrait)
        {
            if (pTrait == null)
            {
                return;
            }
            lock (Gate)
            {
                Entry entry;
                if (!Entries.TryGetValue(pTrait, out entry))
                {
                    return;
                }
                entry.Depth--;
                if (entry.Depth <= 0)
                {
                    Entries.Remove(pTrait);
                    pTrait.traits_to_remove = entry.Saved;
                }
            }
        }
    }

    /// <summary>
    /// traits_to_remove の自動除去停止（個体特性）。
    /// affects_mind と strong_mind の組み合わせ制限は対象外。
    /// </summary>
    [HarmonyPatch(typeof(Actor), "addTrait", new[] { typeof(ActorTrait), typeof(bool) })]
    internal static class LockUnlockActorAddTraitPatch
    {
        private static void Prefix(ActorTrait pTrait, out bool __state)
        {
            __state = TraitsToRemoveGuard.Acquire(pTrait);
        }

        private static Exception Finalizer(ActorTrait pTrait, bool __state,
            Exception __exception)
        {
            if (__state)
            {
                TraitsToRemoveGuard.Release(pTrait);
            }
            return __exception;
        }
    }

    /// <summary>traits_to_remove の自動除去停止（亜種の出生特性）。</summary>
    [HarmonyPatch(typeof(SubspeciesActorBirthTraits), "addTrait",
        new[] { typeof(ActorTrait), typeof(bool) })]
    internal static class LockUnlockBirthTraitsAddTraitPatch
    {
        private static void Prefix(ActorTrait pTrait, out bool __state)
        {
            __state = TraitsToRemoveGuard.Acquire(pTrait);
        }

        private static Exception Finalizer(ActorTrait pTrait, bool __state,
            Exception __exception)
        {
            if (__state)
            {
                TraitsToRemoveGuard.Release(pTrait);
            }
            return __exception;
        }
    }

    /// <summary>
    /// 特性レイン適用中も反対特性を共存させる。
    /// can_edit_traits は種フラグ書き換えで、can_be_given /
    /// can_be_removed と isAvailable は各解除で既に通る。
    /// </summary>
    [HarmonyPatch(typeof(DropsLibrary), "useTraitRain")]
    internal static class LockUnlockTraitRainPatch
    {
        private static void Prefix(out bool __state)
        {
            // config OFF＋個体特性スコープONでもレインが通るよう
            // スコープを積む（isAvailable 等の判定が Global になる漏れ対策）
            ForceEditState.PushScope(ForceScope.ActorTraits);
            __state = ForceEditState.IsOnCurrent();
            if (__state)
            {
                LockUnlock.EditorClickDepth++;
            }
        }

        private static System.Exception Finalizer(bool __state, System.Exception __exception)
        {
            if (__state)
            {
                LockUnlock.EditorClickDepth--;
            }
            ForceEditState.PopScope();
            return __exception;
        }
    }

    /// <summary>装備レインも装備スコープで判定させる。</summary>
    [HarmonyPatch(typeof(DropsLibrary), "useEquipmentRain")]
    internal static class LockUnlockEquipmentRainPatch
    {
        private static void Prefix()
        {
            ForceEditState.PushScope(ForceScope.Equipment);
        }

        private static System.Exception Finalizer(System.Exception __exception)
        {
            ForceEditState.PopScope();
            return __exception;
        }
    }

    /// <summary>
    /// レイン選択の検証で未解禁分が保存リストから消えるのを防ぐ。
    /// validateRainData は isAvailable() で除去するため、config OFF＋
    /// スコープONでは画面を開くだけで選択が永続的に消えていた。
    /// </summary>
    [HarmonyPatch]
    internal static class LockUnlockValidateRainPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            var seen = new HashSet<MethodBase>();
            foreach (Type editorType in LockUnlock.EditorTypes)
            {
                MethodInfo method = LockUnlock.FindClosedBaseMethod(
                    editorType, typeof(AugmentationsEditor<,,,,,,>),
                    "validateRainData");
                if (method != null && seen.Add(method))
                {
                    yield return method;
                }
            }
        }

        private static void Prefix(object __instance)
        {
            ForceEditState.PushScope(
                ForceEditState.ScopeOfEditor(__instance));
        }

        private static System.Exception Finalizer(System.Exception __exception)
        {
            ForceEditState.PopScope();
            return __exception;
        }
    }

    /// <summary>
    /// 遺伝子ボタンの再描画でも遺伝子スコープで判定させる。
    /// 積まないと config OFF＋スコープONで未解禁遺伝子が黒表示の
    /// まま DraggableLayoutElement が無効化され、D&Dだけ死ぬ。
    /// </summary>
    [HarmonyPatch]
    internal static class LockUnlockGeneReloadScopePatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(GeneEditor), "reloadButtons");
            yield return AccessTools.Method(typeof(GeneEditor), "loadGeneButtons");
        }

        private static void Prefix()
        {
            ForceEditState.PushScope(ForceScope.SubspeciesGenes);
        }

        private static System.Exception Finalizer(System.Exception __exception)
        {
            ForceEditState.PopScope();
            return __exception;
        }
    }

    /// <summary>
    /// GeneEditor.Update の NullReferenceException 防止。
    /// 本体 Update は選択座の遺伝子に対応する GeneButton が
    /// _dictionary_gene_buttons に無い場合（空遺伝子 empty 等は
    /// loadGeneButtons で除外される）でも
    /// currentGeneAssetButton.transform を無条件に参照するため、
    /// 空の座を選択した状態で毎フレーム例外になる。
    /// AllEditor の「遺伝子を外す（空にする）」や染色体操作で
    /// 空座・古い選択状態を作ると踏みやすい。本体側の不具合だが、
    /// ロック解除で遺伝子エディタを開けるようにする以上、
    /// ここで安全側に倒す（対応ボタンが無ければ選択枠を隠して終了）。
    /// </summary>
    [HarmonyPatch(typeof(GeneEditor), "Update")]
    internal static class LockUnlockGeneEditorUpdateGuardPatch
    {
        private static readonly FieldInfo SelectedLocusField =
            AccessTools.Field(typeof(GeneEditor), "_selected_locus");
        private static readonly FieldInfo SelectedChromosomeField =
            AccessTools.Field(typeof(GeneEditor), "_selected_chromosome");
        private static readonly FieldInfo GeneButtonsField =
            AccessTools.Field(typeof(GeneEditor), "_dictionary_gene_buttons");

        private static bool Prefix(GeneEditor __instance)
        {
            try
            {
                if (__instance == null || SelectedLocusField == null)
                {
                    return true;
                }
                LocusElement locus = SelectedLocusField.GetValue(__instance) as LocusElement;
                if (locus == null)
                {
                    return true;
                }
                Chromosome chromosome = SelectedChromosomeField != null
                    ? SelectedChromosomeField.GetValue(__instance) as Chromosome
                    : null;
                Subspecies meta = SelectedMetas.selected_subspecies;
                bool stale = meta == null || chromosome == null
                    || meta.nucleus == null
                    || !meta.nucleus.chromosomes.Contains(chromosome)
                    || locus.locus_index < 0
                    || locus.locus_index >= chromosome.genes.Count;
                if (stale)
                {
                    if (__instance.selection_gene_asset != null)
                    {
                        __instance.selection_gene_asset.gameObject.SetActive(false);
                    }
                    if (__instance.selection_locus != null)
                    {
                        __instance.selection_locus.gameObject.SetActive(false);
                    }
                    return false;
                }
                GeneAsset gene = locus.getGeneAsset();
                var buttons = GeneButtonsField != null
                    ? GeneButtonsField.GetValue(__instance)
                        as Dictionary<GeneAsset, GeneButton>
                    : null;
                if (gene == null || gene.is_empty || buttons == null
                    || !buttons.ContainsKey(gene) || buttons[gene] == null)
                {
                    if (__instance.selection_gene_asset != null)
                    {
                        __instance.selection_gene_asset.gameObject.SetActive(false);
                    }
                    if (__instance.selection_locus != null)
                    {
                        __instance.selection_locus.gameObject.SetActive(true);
                        __instance.selection_locus.gameObject.transform.position =
                            locus.transform.position;
                    }
                    return false;
                }
                return true;
            }
            catch (Exception)
            {
                // ガード自体の失敗で本体を止めない
                return true;
            }
        }
    }

    // ===================================================================
    // 8. 編集マーカーの自動付与停止
    // ===================================================================

    /// <summary>
    /// 特性エディタは edited_marker_augmentation を持ち、
    /// TraitsEditor.onNanoWasModified() が編集のたびに addTrait する。
    /// 対象は個体・亜種出生（scar_of_divinity 神代の傷痕）、
    /// 亜種（gmo）、派閥（geb）、文化（ethno_sculpted）、
    /// 言語（divine_encryption）、宗教（divine_insight）の7エディタ
    /// （王国・装備・計画の edited_marker_augmentation は null）。
    /// force 時は can_be_removed が true になるためクリックで消せるが、
    /// 直後の onNanoWasModified で再付与され、他の特徴を編集しても付く。
    /// force 時だけマーカーを null にして自動付与を止める
    /// （onNanoWasModified 側に null チェックがあることは確認済みで、
    /// edited_marker_augmentation の参照元もそこだけ）。
    /// マーカー自体の付け外しは通常クリックでできる（force 時は
    /// can_be_given / can_be_removed とも true）。
    /// 特性レインや再鍛造（Item.reforge）による scar_of_divinity 付与は
    /// 本体の演出として残す。
    /// 戻り値型がエディタごとに違うため、パッチは型ごとに分ける。
    /// </summary>
    [HarmonyPatch]
    internal static class LockUnlockEditedMarkerPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            Type[] editorTypes =
            {
                typeof(ActorTraitsEditor),
                typeof(SubspeciesBirthTraitsEditor)
            };
            foreach (Type editorType in editorTypes)
            {
                MethodInfo getter = AccessTools.DeclaredPropertyGetter(
                    editorType, "edited_marker_augmentation");
                if (getter != null)
                {
                    yield return getter;
                }
            }
        }

        private static void Postfix(object __instance, ref ActorTrait __result)
        {
            if (ForceEditState.IsOn(ForceEditState.ScopeOfEditor(__instance)))
            {
                __result = null;
            }
        }
    }

    [HarmonyPatch]
    internal static class LockUnlockSubspeciesMarkerPatch
    {
        private static MethodBase TargetMethod()
        {
            return AccessTools.DeclaredPropertyGetter(
                typeof(SubspeciesTraitsEditor), "edited_marker_augmentation");
        }

        private static void Postfix(object __instance, ref SubspeciesTrait __result)
        {
            if (ForceEditState.IsOn(ForceEditState.ScopeOfEditor(__instance)))
            {
                __result = null;
            }
        }
    }

    [HarmonyPatch]
    internal static class LockUnlockClanMarkerPatch
    {
        private static MethodBase TargetMethod()
        {
            return AccessTools.DeclaredPropertyGetter(
                typeof(ClanTraitsEditor), "edited_marker_augmentation");
        }

        private static void Postfix(object __instance, ref ClanTrait __result)
        {
            if (ForceEditState.IsOn(ForceEditState.ScopeOfEditor(__instance)))
            {
                __result = null;
            }
        }
    }

    [HarmonyPatch]
    internal static class LockUnlockCultureMarkerPatch
    {
        private static MethodBase TargetMethod()
        {
            return AccessTools.DeclaredPropertyGetter(
                typeof(CultureTraitsEditor), "edited_marker_augmentation");
        }

        private static void Postfix(object __instance, ref CultureTrait __result)
        {
            if (ForceEditState.IsOn(ForceEditState.ScopeOfEditor(__instance)))
            {
                __result = null;
            }
        }
    }

    [HarmonyPatch]
    internal static class LockUnlockLanguageMarkerPatch
    {
        private static MethodBase TargetMethod()
        {
            return AccessTools.DeclaredPropertyGetter(
                typeof(LanguageTraitsEditor), "edited_marker_augmentation");
        }

        private static void Postfix(object __instance, ref LanguageTrait __result)
        {
            if (ForceEditState.IsOn(ForceEditState.ScopeOfEditor(__instance)))
            {
                __result = null;
            }
        }
    }

    [HarmonyPatch]
    internal static class LockUnlockReligionMarkerPatch
    {
        private static MethodBase TargetMethod()
        {
            return AccessTools.DeclaredPropertyGetter(
                typeof(ReligionTraitsEditor), "edited_marker_augmentation");
        }

        private static void Postfix(object __instance, ref ReligionTrait __result)
        {
            if (ForceEditState.IsOn(ForceEditState.ScopeOfEditor(__instance)))
            {
                __result = null;
            }
        }
    }

    /// <summary>
    /// Subspecies.eventGMO() は addTrait("gmo") と
    /// _trait_changed_event=true の2つを行う。亜種特性・出生特性
    /// エディタの onNanoWasModified、公式遺伝子エディタの
    /// chromosomeUpdatedEvent / debugRandomizeGenes、座ドロップ
    /// （LocusElement.OnDrop）から呼ばれるため、edited_marker の
    /// getter を止めるだけでは gmo が付いてしまう。
    /// force 時は gmo 付与だけ止め、変更フラグは
    /// traitModifiedEvent()（_trait_changed_event=true と同じ）で残す。
    /// gmo 自体の付け外しは特性クリックの直接 addTrait/removeTrait で
    /// 行われるため、この停止では妨げられない。
    /// </summary>
    [HarmonyPatch(typeof(Subspecies), "eventGMO")]
    internal static class LockUnlockEventGmoPatch
    {
        private static bool Prefix(Subspecies __instance)
        {
            // 遺伝子画面・亜種特性・出生特性のどの経路から呼ばれても、
            // その画面のトグル ON 中は gmo を付けない。コンテキストが
            // 無い経路（debugRandomizeGenes 等）は3スコープの OR で見る
            bool force = ForceEditState.CurrentScope != ForceScope.Global
                ? ForceEditState.IsOnCurrent()
                : ForceEditState.IsOn(ForceScope.SubspeciesGenes)
                    || ForceEditState.IsOn(ForceScope.SubspeciesTraits)
                    || ForceEditState.IsOn(ForceScope.SubspeciesBirthTraits);
            if (!force)
            {
                return true;
            }
            __instance.traitModifiedEvent();
            return false;
        }
    }

    // ===================================================================
    // 9. 装備・計画の自動付与停止（divine_rune / voices_in_my_head）
    // ===================================================================

    /// <summary>
    /// 公式装備エディタは生成装備へ無条件で divine_rune を付ける
    /// （EquipmentEditor.addAugmentation）。force 時だけ止める。
    /// </summary>
    [HarmonyPatch(typeof(EquipmentEditor), "addAugmentation")]
    internal static class LockUnlockEquipmentRunePatch
    {
        private static IEnumerable<CodeInstruction> Transpiler(
            IEnumerable<CodeInstruction> instructions)
        {
            return LockUnlock.ReplaceCall(instructions,
                "EquipmentEditor.addAugmentation",
                typeof(Item), "addMod",
                nameof(LockUnlock.AddModUnlessForceEquipment));
        }
    }

    /// <summary>
    /// アイテム画面の再鍛造・神聖再鍛造・呪い切替・永遠切替・
    /// 変成（ItemWindow の5メソッド）も divine_rune を無条件で付ける。
    /// force 時だけ止める。既に付いている divine_rune は消さない
    /// （修飾子タイルから外せる）。
    /// </summary>
    [HarmonyPatch]
    internal static class LockUnlockItemWindowRunePatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            string[] names =
            {
                "clickReforge",
                "clickReforgeDivine",
                "clickCursed",
                "clickEternal",
                "clickTransmutation"
            };
            foreach (string name in names)
            {
                MethodInfo method = AccessTools.Method(
                    typeof(ItemWindow), name);
                if (method != null)
                {
                    yield return method;
                }
            }
        }

        private static IEnumerable<CodeInstruction> Transpiler(
            IEnumerable<CodeInstruction> instructions)
        {
            return LockUnlock.ReplaceCall(instructions,
                "ItemWindow click*",
                typeof(Item), "addMod",
                nameof(LockUnlock.AddModUnlessForceEquipment));
        }
    }

    /// <summary>
    /// 公式計画エディタは開始判定より前に voices_in_my_head を付ける
    /// （PlotsEditor.addAugmentation）ため、失敗時にも付いてしまう。
    /// force 時だけ止める。
    /// </summary>
    [HarmonyPatch(typeof(PlotsEditor), "addAugmentation")]
    internal static class LockUnlockPlotsVoicesPatch
    {
        private static IEnumerable<CodeInstruction> Transpiler(
            IEnumerable<CodeInstruction> instructions)
        {
            return LockUnlock.ReplaceCall(instructions,
                "PlotsEditor.addAugmentation",
                typeof(BaseSimObject), "addStatusEffect",
                nameof(LockUnlock.AddStatusUnlessForcePlots));
        }
    }

    // ===================================================================
    // 10. ロケール無し装備のツールチップ
    // ===================================================================

    /// <summary>
    /// has_locales=false の装備（base_attack/hands/jaws 等の素手・船武器。
    /// show_in_meta_editor 解除で本体装備エディタに出てくる）は
    /// getLocaleID() / getMaterialID() が null を返し、
    /// ItemTools.getTooltipTitle が Localize(null) →
    /// LocalizedTextManager.getText(null) → Dictionary.ContainsKey(null) で
    /// ArgumentNullException になる（ホバーのたび、Player.log で20件）。
    /// ロケールIDが無い装備はID自体を名前として出し、素材表示は省く。
    /// Item.getName 経由の表示も同じ経路で直る。
    /// </summary>
    [HarmonyPatch(typeof(ItemTools), "getTooltipTitle")]
    internal static class LockUnlockTooltipTitlePatch
    {
        // 本体の out 引数は Harmony では ref で受ける
        private static bool Prefix(EquipmentAsset pAsset, ref string pName, ref string pMaterial)
        {
            if (pAsset == null)
            {
                pName = string.Empty;
                pMaterial = string.Empty;
                return false;
            }
            string localeId = pAsset.getLocaleID();
            bool hasMaterial = !string.IsNullOrEmpty(pAsset.material)
                && pAsset.material != "basic";
            string materialId = hasMaterial ? pAsset.getMaterialID() : null;
            if (localeId == null || (hasMaterial && materialId == null))
            {
                // 素材ロケールが無い場合（MOD装備等）も本体は同じく落ちる
                pName = localeId != null
                    ? localeId.Localize()
                    : pAsset.id ?? string.Empty;
                pMaterial = materialId != null
                    ? "(" + LocalizedTextManager.getText(materialId) + ") "
                    : string.Empty;
                return false;
            }
            return true;
        }
    }

    /// <summary>
    /// getText(null) は本体では必ず ArgumentNullException になるため、
    /// null キーだけ空文字で返す保険。getTooltipTitle 以外の経路
    /// （getTranslatedName 等）でロケール無し装備を引いても落ちない。
    /// 空文字キーも同じく空文字で返す。本体は空キーに対して
    /// LogError("missing text: ") を出し、LogHandler が起動のたびに
    /// エラーコンソールを自動表示してしまうため。キー未設定の
    /// LocalizedText が更新された場合などに起こる。
    /// 未登録キーは従来どおり本体に任せる。
    /// </summary>
    [HarmonyPatch(typeof(LocalizedTextManager), "getText")]
    internal static class LockUnlockGetTextNullPatch
    {
        private static bool Prefix(string pKey, ref string __result)
        {
            if (string.IsNullOrEmpty(pKey))
            {
                __result = string.Empty;
                return false;
            }
            return true;
        }
    }
}
