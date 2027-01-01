using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace AllEditor
{
    /// <summary>
    /// メタオブジェクト（王国/都市/文化/宗教/派閥/言語/亜種/同盟）と
    /// ワールド（世界法則・時代・ワールド情報）の編集ページ。
    ///
    /// 強制編集（設定 force_edit、既定 ON）では、通常経路で制限に引っかかる
    /// 付け外し・付け替えも迂回経路で実行する:
    /// - 特徴: 対立特徴との共存、can_be_given=false、未解放、亜種の
    ///   trait_filter 等を、_traits への直接追加 + 再計算で迂回する。
    ///   強制付与/強制除去は custom_data_flags に記録し、ロード時・
    ///   ゲーム側の付け外し時にも Harmony パッチで維持する。
    /// - 所属付け替え・首都・王・領主・派閥長・同盟加入: 候補を全件出し、
    ///   条件を満たさない相手も setter / 直接代入 / pForce 経路で付ける。
    ///   維持用に各種ロック（ゲーム側の付け替えを止める）と
    ///   削除防止（空メタ・単独同盟の自動削除を止める）を用意する。
    /// - 世界法則: premium 必須・can_turn_off=false も切り替えられる。
    /// - 時代: age_unknown も checkAge 迂回で現在時代にできる。
    /// </summary>
    public static class MetaPages
    {
        // custom_data_flags に残す維持用マーカー
        public const string ForceTraitPrefix = "alleditor_force_trait_";
        public const string BlockTraitPrefix = "alleditor_block_trait_";
        public const string KeepAliveFlag = "alleditor_keep_alive";
        public const string LockMetasFlag = "alleditor_lock_metas";
        public const string LockKingFlag = "alleditor_lock_king";
        public const string LockCapitalFlag = "alleditor_lock_capital";
        public const string LockLeaderFlag = "alleditor_lock_leader";
        public const string LockChiefFlag = "alleditor_lock_chief";
        public const string LockClanCultureFlag = "alleditor_lock_clan_culture";
        public const string LockCityKingdomFlag = "alleditor_lock_city_kingdom";
        public const string LockAllianceFlag = "alleditor_lock_alliance";
        public const string ForceAgeUnknownFlag = "alleditor_force_age_unknown";

        /// <summary>
        /// ロック用パッチを素通りさせるための深度カウンタ（自前の付け替え用）。
        /// ロック判定は並行ジョブからも呼ばれ得るため、メイン側の深度が
        /// 並行側へ漏れないようスレッドごとに分ける。
        /// </summary>
        [ThreadStatic]
        internal static int BypassDepth;

        internal static void WithBypass(Action action)
        {
            BypassDepth++;
            try
            {
                action();
            }
            finally
            {
                BypassDepth--;
            }
        }

        private static string L(string key, string fallback)
        {
            return Loc.Get(key, fallback);
        }

        private static bool _forceConfigWarningShown;

        /// <summary>設定 alleditor_force_edit_setting（既定 true）。
        /// 取得できない場合は true 扱い。旧ID force_edit の設定ファイルが
        /// 残っている場合はそちらへフォールバックして設定を引き継ぐ。</summary>
        public static bool ForceEnabled()
        {
            try
            {
                if (Main.Instance != null)
                {
                    var group = Main.Instance.GetConfig()["alleditor"];
                    try
                    {
                        return group["alleditor_force_edit_setting"].BoolVal;
                    }
                    catch (Exception)
                    {
                        return group["force_edit"].BoolVal;
                    }
                }
            }
            catch (Exception e)
            {
                // 読み取り失敗時は既定ONへ倒すが、無言にはせず1回だけ知らせる
                if (!_forceConfigWarningShown)
                {
                    _forceConfigWarningShown = true;
                    Debug.LogWarning(
                        "[AllEditor] Failed to read alleditor_force_edit_setting config, "
                        + "treating as ON: " + e.Message);
                }
            }
            return true;
        }

        private static bool Alive(NanoObject obj)
        {
            return obj != null && obj.isAlive();
        }

        private static string NameOf(NanoObject obj)
        {
            if (obj == null)
            {
                return L("alleditor_meta_none", "なし");
            }
            string name = obj.name;
            return string.IsNullOrEmpty(name) ? ("#" + obj.getID()) : name;
        }

        private static string ActorLabel(Actor actor)
        {
            if (!Alive(actor))
            {
                return L("alleditor_meta_none", "なし");
            }
            string label = actor.getName();
            if (actor.kingdom != null)
            {
                label += " / " + NameOf(actor.kingdom);
            }
            if (actor.city != null)
            {
                label += " / " + NameOf(actor.city);
            }
            label += " (" + L("alleditor_meta_renown", "名声") + " " + actor.data.renown + ")";
            return label;
        }

        // ---- 検索 ----
        // デバウンスは NativePanel.AddSearchRow 側（Update ベース、パネル単位）。
        // 以前は全ページ共通の静的 Timer で、閉じた・切り替えたページへ
        // 遅れて Rebuild が走る競合があった（BUG-07）。UnitPages の検索欄も
        // 同じ経路で遅延される（BUG-10）。

        private static void AddSearch(IEditorUi w)
        {
            w.AddSearchRow(text => w.Rebuild());
        }

        private static bool Matches(IEditorUi w, string name, string id)
        {
            return w.MatchesSearch(name, id);
        }

        // ---- 汎用部品 ----

        private static List<T> SortedByName<T>(IEnumerable<T> items, Func<T, string> nameOf)
        {
            var list = new List<T>(items);
            list.Sort((a, b) => string.Compare(nameOf(a), nameOf(b), StringComparison.OrdinalIgnoreCase));
            return list;
        }

        // ---- リスト表示上限と「さらに表示」（BUG-13） ----
        // 上限で打ち切られた項目へ検索なしでも到達できるよう、リストごとに
        // 表示上限を保持してボタンで広げる。検索文字列が変わったら初期値へ戻す。
        private static readonly Dictionary<string, int> _listLimits =
            new Dictionary<string, int>();
        private static readonly Dictionary<string, string> _listLimitSearch =
            new Dictionary<string, string>();

        private static int ListLimit(IEditorUi w, string key, int initial)
        {
            string search = w.SearchText ?? "";
            string lastSearch;
            if (!_listLimitSearch.TryGetValue(key, out lastSearch) || lastSearch != search)
            {
                _listLimitSearch[key] = search;
                _listLimits.Remove(key);
            }
            int limit;
            return _listLimits.TryGetValue(key, out limit) ? limit : initial;
        }

        private static void AddShowMore(IEditorUi w, string key, int initial,
            int step, int remaining)
        {
            if (remaining <= 0)
            {
                return;
            }
            w.AddButton(string.Format(
                L("alleditor_meta_show_more", "さらに表示（他 {0} 件）"), remaining),
                () =>
                {
                    _listLimits[key] = ListLimit(w, key, initial) + step;
                    w.Rebuild();
                });
        }

        private static string MetaKindOf(object item)
        {
            switch (item)
            {
                case Actor _: return "unit";
                case Kingdom _: return "kingdom";
                case City _: return "city";
                case Culture _: return "culture";
                case Religion _: return "religion";
                case Clan _: return "clan";
                case Language _: return "language";
                case Alliance _: return "alliance";
                case Subspecies _: return "subspecies";
                case Army _: return "army";
                case Family _: return "family";
                case War _: return "war";
                case Plot _: return "plot";
                case Item _: return "item";
                default: return null;
            }
        }

        /// <summary>候補選択リスト。検索で絞り込み、件数が多い場合は先頭 cap 件だけ出す。</summary>
        private static void PickList<T>(IEditorUi w, string header, IEnumerable<T> items,
            Func<T, string> labelOf, Func<T, string> idOf, Func<T, bool> isCurrent,
            Action<T> onPick, bool allowNone, Action onNone, int cap = 60)
        {
            string limitKey = "pick:" + header;
            int limit = ListLimit(w, limitKey, cap);
            w.AddHeader(header);
            var filtered = new List<T>();
            foreach (T item in items)
            {
                // 名前だけでなく行に同時表示される関連名（所属・
                // 王/領主/派閥長・亜種・職業等）でも絞り込めるようにする
                var nanoItem = item as NanoObject;
                if (Matches(w, labelOf(item), idOf(item))
                    || (nanoItem != null && Matches(w,
                        OfficialMetaListPicker.SearchLabel(nanoItem),
                        idOf(item))))
                {
                    filtered.Add(item);
                }
            }
            if (allowNone)
            {
                w.AddButton(L("alleditor_meta_none", "なし"), () =>
                {
                    onNone();
                    w.Rebuild();
                });
            }
            int shown = 0;
            foreach (T item in filtered)
            {
                if (shown >= limit)
                {
                    break;
                }
                T captured = item;
                string label = labelOf(item);
                bool current = isCurrent != null && isCurrent(item);
                if (current)
                {
                    label += " " + L("alleditor_meta_current", "（現在）");
                }
                Action pick = () =>
                {
                    onPick(captured);
                    w.Rebuild();
                };
                // メタ実体は公式一覧の行（アイコン・名前・ステータス同時表示）。
                // プレハブが取れない種類・環境ではテキスト行へ戻す。
                string kind = MetaKindOf(captured);
                var nano = captured as NanoObject;
                if (kind == null || nano == null
                    || !w.AddOfficialMetaRow(kind, nano, current, pick))
                {
                    w.AddButton(label, pick);
                }
                shown++;
            }
            AddShowMore(w, limitKey, cap, cap, filtered.Count - shown);
            if (filtered.Count == 0 && !allowNone)
            {
                w.AddLabel(L("alleditor_meta_no_candidates", "候補がありません"));
            }
        }

        /// <summary>
        /// 実体1件の行。公式一覧行（バナー/アバター・名前・ステータス
        /// 同時表示）を優先し、プレハブが取れない場合だけテキスト行へ
        /// 戻す。クリック動作は呼び出し側の onClick のまま。
        /// </summary>
        private static void AddEntityRow(IEditorUi w, NanoObject meta,
            string fallbackLabel, Action onClick)
        {
            string kind = MetaKindOf(meta);
            if (kind == null || meta == null
                || !w.AddOfficialMetaRow(kind, meta, false, onClick))
            {
                w.AddButton(fallbackLabel, onClick);
            }
        }

        /// <summary>
        /// 所属員・加盟王国等の実体一覧行。公式行で出し、検索
        /// （関連名含む）で絞り込み、公式行はアバター描画が重いため
        /// 先頭60件まで（PickList の初期上限と同じ）に留める。
        /// </summary>
        private static void AddMemberRows<T>(IEditorUi w,
            IEnumerable<T> members, Func<T, string> fallbackLabelOf,
            Action<T> onClick) where T : NanoObject
        {
            int shown = 0;
            int total = 0;
            foreach (T member in members)
            {
                if (!Alive(member)
                    || !Matches(w,
                        OfficialMetaListPicker.SearchLabel(member),
                        member.getID().ToString()))
                {
                    continue;
                }
                total++;
                if (shown >= 60)
                {
                    continue;
                }
                T captured = member;
                AddEntityRow(w, captured, fallbackLabelOf(captured),
                    () => onClick(captured));
                shown++;
            }
            if (total > shown)
            {
                w.AddLabel(string.Format(
                    L("alleditor_meta_list_truncated",
                        "他 {0} 件は検索で絞り込んでください"),
                    total - shown));
            }
        }

        private static void NumberLong(IEditorUi w, string label,
            Func<long> get, Action<long> set, float step = 1f, long min = 0, long max = 2000000000L)
        {
            w.AddNumberRow(label,
                () => get(),
                v => set((long)Math.Round(v)),
                step, min, max);
        }

        private static void NumberInt(IEditorUi w, string label,
            Func<int> get, Action<int> set, float step = 1f, int min = 0, int max = 2000000000)
        {
            w.AddNumberRow(label,
                () => get(),
                v => set((int)Math.Round(v)),
                step, min, max);
        }

        private static void FlagToggle(IEditorUi w, BaseSystemData data, string flag,
            string label)
        {
            if (data == null)
            {
                return;
            }
            if (!ForceEnabled() && !data.hasFlag(flag))
            {
                return;
            }
            w.AddToggleRow(label,
                () => data.hasFlag(flag),
                v =>
                {
                    if (v)
                    {
                        data.addFlag(flag);
                    }
                    else
                    {
                        data.removeFlag(flag);
                    }
                });
        }

        private static string KindLabel(string kind)
        {
            switch (kind)
            {
                case "kingdom": return L("alleditor_meta_kingdom", "王国");
                case "city": return L("alleditor_meta_city", "都市");
                case "culture": return L("alleditor_meta_culture", "文化");
                case "religion": return L("alleditor_meta_religion", "宗教");
                case "clan": return L("alleditor_meta_clan", "派閥");
                case "language": return L("alleditor_meta_language", "言語");
                case "subspecies": return L("alleditor_meta_subspecies", "亜種");
                case "alliance": return L("alleditor_meta_alliance", "同盟");
                case "army": return L("alleditor_meta_army", "軍団");
                case "family": return L("alleditor_meta_family", "家族");
                case "war": return L("alleditor_meta_war", "戦争");
                case "plot": return L("alleditor_meta_plot", "陰謀");
                case "item": return L("alleditor_meta_item", "アイテム");
                default: return kind;
            }
        }

        // ---- 共通カテゴリ（基本・保護 / 累計統計） ----
        // 鉛筆タブ内でその対象のなんでも編集できるよう、名前・標語・
        // 色・バナーもここに置く（公式詳細画面側の経路も残る）。

        internal static void BuildBasic<TData>(IEditorUi w, MetaObject<TData> meta,
            string keepAliveLabel = null) where TData : MetaObjectData
        {
            BuildNameRow(w, meta);
            NumberInt(w, L("alleditor_meta_renown", "名声"),
                () => meta.data.renown,
                v => meta.data.renown = v,
                1f, -1000000, 2000000000);
            // 年齢（created_time から換算。1年 = 60 時間単位）
            NumberInt(w, L("alleditor_meta_age", "年齢（年）"),
                () => meta.getAge(),
                v =>
                {
                    if (World.world != null)
                    {
                        meta.data.created_time = World.world.getCurWorldTime() - v * 60.0;
                    }
                },
                1f, 0, 1000000);
            FlagToggle(w, meta.data, KeepAliveFlag,
                keepAliveLabel ?? L("alleditor_meta_keep_alive", "削除防止（空でも維持）"));
        }

        internal static void BuildNameRow<TData>(IEditorUi w,
            MetaObject<TData> meta) where TData : MetaObjectData
        {
            w.AddTextRow(L("alleditor_meta_name", "名前"),
                () => meta.name ?? "",
                v =>
                {
                    string name = (v ?? "").Trim();
                    if (name.Length == 0)
                    {
                        return;
                    }
                    meta.data.custom_name = true;
                    meta.setName(name);
                    w.Rebuild();
                });
        }

        private static void BuildMottoRow(IEditorUi w,
            Func<string> get, Action<string> set)
        {
            w.AddTextRow(L("alleditor_meta_motto", "標語"),
                () => get() ?? "", v => set(v ?? ""));
        }

        private static void BuildColorRow<TData>(IEditorUi w,
            MetaObject<TData> meta, List<ColorAsset> colors)
            where TData : MetaObjectData
        {
            if (colors == null || colors.Count == 0)
            {
                return;
            }
            NumberInt(w, L("alleditor_meta_color", "色"),
                () => meta.data.color_id,
                v =>
                {
                    int index = Math.Max(0,
                        Math.Min(colors.Count - 1, v));
                    meta.updateColor(colors[index]);
                    w.Rebuild();
                }, 1f, 0, colors.Count - 1);
        }

        private static void BuildBannerRows(IEditorUi w,
            GenericBannerLibrary library,
            Func<int> getBackground, Action<int> setBackground,
            Func<int> getIcon, Action<int> setIcon)
        {
            int backgroundMax = 0;
            int iconMax = 0;
            try
            {
                BannerAsset asset = library.getCurrentAsset();
                backgroundMax = Math.Max(0, asset.backgrounds.Count - 1);
                iconMax = Math.Max(0, asset.icons.Count - 1);
            }
            catch (Exception)
            {
            }
            if (getBackground != null)
            {
                NumberInt(w,
                    L("alleditor_meta_banner_background", "バナー背景"),
                    getBackground,
                    v => setBackground(Math.Max(0,
                        Math.Min(backgroundMax, v))),
                    1f, 0, backgroundMax);
            }
            if (getIcon != null)
            {
                NumberInt(w, L("alleditor_meta_banner_icon", "バナーアイコン"),
                    getIcon,
                    v => setIcon(Math.Max(0, Math.Min(iconMax, v))),
                    1f, 0, iconMax);
            }
        }

        internal static void BuildStatsCommon<TData>(IEditorUi w, MetaObject<TData> meta)
            where TData : MetaObjectData
        {
            w.AddHeader(L("alleditor_meta_stats", "累計統計"));
            NumberLong(w, L("alleditor_meta_total_deaths", "総死亡数"),
                () => meta.data.total_deaths, v => meta.data.total_deaths = v);
            NumberLong(w, L("alleditor_meta_total_births", "総出生数"),
                () => meta.data.total_births, v => meta.data.total_births = v);
            NumberLong(w, L("alleditor_meta_total_kills", "総キル数"),
                () => meta.data.total_kills, v => meta.data.total_kills = v);
            NumberLong(w, L("alleditor_meta_deaths_natural", "死因: 自然死"),
                () => meta.data.deaths_natural, v => meta.data.deaths_natural = v);
            NumberLong(w, L("alleditor_meta_deaths_hunger", "死因: 餓死"),
                () => meta.data.deaths_hunger, v => meta.data.deaths_hunger = v);
            NumberLong(w, L("alleditor_meta_deaths_eaten", "死因: 捕食"),
                () => meta.data.deaths_eaten, v => meta.data.deaths_eaten = v);
            NumberLong(w, L("alleditor_meta_deaths_plague", "死因: 疫病"),
                () => meta.data.deaths_plague, v => meta.data.deaths_plague = v);
            NumberLong(w, L("alleditor_meta_deaths_poison", "死因: 毒"),
                () => meta.data.deaths_poison, v => meta.data.deaths_poison = v);
            NumberLong(w, L("alleditor_meta_deaths_infection", "死因: 感染"),
                () => meta.data.deaths_infection, v => meta.data.deaths_infection = v);
            NumberLong(w, L("alleditor_meta_deaths_tumor", "死因: 腫瘍"),
                () => meta.data.deaths_tumor, v => meta.data.deaths_tumor = v);
            NumberLong(w, L("alleditor_meta_deaths_acid", "死因: 酸"),
                () => meta.data.deaths_acid, v => meta.data.deaths_acid = v);
            NumberLong(w, L("alleditor_meta_deaths_fire", "死因: 火"),
                () => meta.data.deaths_fire, v => meta.data.deaths_fire = v);
            NumberLong(w, L("alleditor_meta_deaths_divine", "死因: 神罰"),
                () => meta.data.deaths_divine, v => meta.data.deaths_divine = v);
            NumberLong(w, L("alleditor_meta_deaths_weapon", "死因: 武器"),
                () => meta.data.deaths_weapon, v => meta.data.deaths_weapon = v);
            NumberLong(w, L("alleditor_meta_deaths_gravity", "死因: 落下"),
                () => meta.data.deaths_gravity, v => meta.data.deaths_gravity = v);
            NumberLong(w, L("alleditor_meta_deaths_drowning", "死因: 溺死"),
                () => meta.data.deaths_drowning, v => meta.data.deaths_drowning = v);
            NumberLong(w, L("alleditor_meta_deaths_water", "死因: 水"),
                () => meta.data.deaths_water, v => meta.data.deaths_water = v);
            NumberLong(w, L("alleditor_meta_deaths_explosion", "死因: 爆発"),
                () => meta.data.deaths_explosion, v => meta.data.deaths_explosion = v);
            NumberLong(w, L("alleditor_meta_deaths_other", "死因: その他"),
                () => meta.data.deaths_other, v => meta.data.deaths_other = v);
            NumberLong(w, L("alleditor_meta_metamorphosis", "変態回数"),
                () => meta.data.metamorphosis, v => meta.data.metamorphosis = v);
            NumberLong(w, L("alleditor_meta_evolutions", "進化回数"),
                () => meta.data.evolutions, v => meta.data.evolutions = v);
        }

        // ---- 特徴の付け外し（強制含む） ----

        private static FieldInfo FindField(Type type, string name)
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

        internal static BaseSystemData GetDataOf(object meta)
        {
            if (meta == null)
            {
                return null;
            }
            FieldInfo field = FindField(meta.GetType(), "data");
            return field != null ? field.GetValue(meta) as BaseSystemData : null;
        }

        internal static object GetTraitSet(object meta)
        {
            if (meta == null)
            {
                return null;
            }
            FieldInfo field = FindField(meta.GetType(), "_traits");
            return field != null ? field.GetValue(meta) : null;
        }

        /// <summary>
        /// 制限を迂回して特徴を付ける（対立共存・付与不可・未解放・種族フィルタ）。
        /// 強制マーカーを custom_data_flags に残し、ロード時やゲーム側の除去時にも維持される。
        /// </summary>
        public static bool ForceAddTrait<TData, TTrait>(
            MetaObjectWithTraits<TData, TTrait> meta, TTrait trait)
            where TData : MetaObjectData where TTrait : BaseTrait<TTrait>
        {
            if (meta == null || trait == null || meta.data == null || meta.hasTrait(trait))
            {
                return false;
            }
            var set = GetTraitSet(meta) as HashSet<TTrait>;
            if (set == null || !set.Add(trait))
            {
                return false;
            }
            meta.data.addFlag(ForceTraitPrefix + trait.id);
            meta.data.removeFlag(BlockTraitPrefix + trait.id);
            // BUG-04: UnitPages 側の旧マーカーとも同期し、二重保持の
            // 食い違い（ロード復元が操作を打ち消す）を防ぐ
            UnitPages.UpdateForcedTraitMarker(meta.data, trait.id, true);
            try
            {
                if (trait.action_on_augmentation_add != null)
                {
                    trait.action_on_augmentation_add(meta, trait);
                }
            }
            catch (Exception)
            {
            }
            meta.forceRecalcBaseStats();
            meta.traitModifiedEvent();
            return true;
        }

        /// <summary>制限を迂回して特徴を外す。除去不可のものは再付与ブロックも記録する。</summary>
        public static bool ForceRemoveTrait<TData, TTrait>(
            MetaObjectWithTraits<TData, TTrait> meta, TTrait trait)
            where TData : MetaObjectData where TTrait : BaseTrait<TTrait>
        {
            if (meta == null || trait == null || meta.data == null)
            {
                return false;
            }
            meta.data.removeFlag(ForceTraitPrefix + trait.id);
            UnitPages.UpdateForcedTraitMarker(meta.data, trait.id, false);
            if (!trait.can_be_removed)
            {
                meta.data.addFlag(BlockTraitPrefix + trait.id);
            }
            bool removed = meta.removeTrait(trait);
            if (!removed && meta.hasTrait(trait))
            {
                var set = GetTraitSet(meta) as HashSet<TTrait>;
                if (set != null && set.Remove(trait))
                {
                    try
                    {
                        if (trait.action_on_augmentation_remove != null)
                        {
                            trait.action_on_augmentation_remove(meta, trait);
                        }
                    }
                    catch (Exception)
                    {
                    }
                    meta.forceRecalcBaseStats();
                    removed = true;
                }
            }
            meta.traitModifiedEvent();
            return removed;
        }

        // ---- 所属付け替えの候補 ----

        private static List<Culture> AllCultures()
        {
            var list = new List<Culture>();
            foreach (Culture c in World.world.cultures)
            {
                if (Alive(c)) list.Add(c);
            }
            return SortedByName(list, NameOf);
        }

        private static List<Language> AllLanguages()
        {
            var list = new List<Language>();
            foreach (Language l in World.world.languages)
            {
                if (Alive(l)) list.Add(l);
            }
            return SortedByName(list, NameOf);
        }

        private static List<Religion> AllReligions()
        {
            var list = new List<Religion>();
            foreach (Religion r in World.world.religions)
            {
                if (Alive(r)) list.Add(r);
            }
            return SortedByName(list, NameOf);
        }

        private static List<Clan> AllClans()
        {
            var list = new List<Clan>();
            foreach (Clan c in World.world.clans)
            {
                if (Alive(c)) list.Add(c);
            }
            return SortedByName(list, NameOf);
        }

        private static List<Kingdom> AllKingdoms(bool includeWild)
        {
            var list = new List<Kingdom>();
            foreach (Kingdom k in World.world.kingdoms)
            {
                if (Alive(k)) list.Add(k);
            }
            if (includeWild)
            {
                foreach (Kingdom k in World.world.kingdoms_wild)
                {
                    if (Alive(k) && !list.Contains(k)) list.Add(k);
                }
            }
            return SortedByName(list, NameOf);
        }

        private static List<City> AllCities()
        {
            var list = new List<City>();
            foreach (City c in World.world.cities)
            {
                if (Alive(c)) list.Add(c);
            }
            return SortedByName(list, NameOf);
        }

        private static List<Alliance> AllAlliances()
        {
            var list = new List<Alliance>();
            foreach (Alliance a in World.world.alliances)
            {
                if (Alive(a)) list.Add(a);
            }
            return SortedByName(list, NameOf);
        }

        /// <summary>付け替え先が空メタでも自動削除されないよう削除防止を付ける。</summary>
        private static void PreserveTarget<TData>(MetaObject<TData> meta) where TData : MetaObjectData
        {
            if (meta == null || meta.data == null || !ForceEnabled())
            {
                return;
            }
            meta.data.addFlag(KeepAliveFlag);
            meta.preserveAlive();
        }

        private static void PickCulture(IEditorUi w, Culture current, Action<Culture> onPick)
        {
            PickList(w, L("alleditor_meta_pick_culture", "文化を選ぶ"), AllCultures(),
                c => NameOf(c), c => c.getID().ToString(), c => c == current,
                c => { PreserveTarget(c); WithBypass(() => onPick(c)); },
                true, () => WithBypass(() => onPick(null)));
        }

        private static void PickLanguage(IEditorUi w, Language current, Action<Language> onPick)
        {
            PickList(w, L("alleditor_meta_pick_language", "言語を選ぶ"), AllLanguages(),
                l => NameOf(l), l => l.getID().ToString(), l => l == current,
                l => { PreserveTarget(l); WithBypass(() => onPick(l)); },
                true, () => WithBypass(() => onPick(null)));
        }

        private static void PickReligion(IEditorUi w, Religion current, Action<Religion> onPick)
        {
            PickList(w, L("alleditor_meta_pick_religion", "宗教を選ぶ"), AllReligions(),
                r => NameOf(r), r => r.getID().ToString(), r => r == current,
                r => { PreserveTarget(r); WithBypass(() => onPick(r)); },
                true, () => WithBypass(() => onPick(null)));
        }

        private static List<Actor> ActorCandidates(IEnumerable<Actor> pool, Actor current,
            bool includeSelected)
        {
            var list = new List<Actor>();
            var seen = new HashSet<Actor>();
            Action<Actor> add = actor =>
            {
                if (Alive(actor) && seen.Add(actor))
                {
                    list.Add(actor);
                }
            };
            add(current);
            if (includeSelected)
            {
                add(SelectedUnit.unit);
            }
            var sorted = new List<Actor>();
            foreach (Actor actor in pool)
            {
                if (Alive(actor))
                {
                    sorted.Add(actor);
                }
            }
            sorted.Sort((a, b) => b.data.renown.CompareTo(a.data.renown));
            foreach (Actor actor in sorted)
            {
                if (list.Count >= 40)
                {
                    break;
                }
                add(actor);
            }
            return list;
        }

        private static void PickActor(IEditorUi w, string header, List<Actor> candidates,
            Actor current, Action<Actor> onPick, bool allowNone)
        {
            // 行は公式ユニット行（アバター・名前・HP・年齢/レベル/キル
            // ＋亜種/職業/役職・所属・名声のサブ行）。ラベルは検索と
            // プレハブ未取得時のテキスト行フォールバック用
            PickList(w, header, candidates,
                a => a.getName() + " / "
                    + OfficialMetaListPicker.ActorInfoLabel(a)
                    + " / Lv" + a.level,
                a => a.getID().ToString(), a => a == current,
                a => WithBypass(() => onPick(a)),
                allowNone, () => WithBypass(() => onPick(null)));
        }
        // ---- 詳細ページ（カテゴリ一覧 → カテゴリ専用ページ） ----

        /// <summary>
        /// 対象の種類ごとのカテゴリ。名声・年齢は本体画面のアイコンの
        /// ダブルクリック編集へ移したため「基本」としては置かず、
        /// 表示範囲に無い削除防止等の受け皿として末尾にだけ残す
        /// （ページIDは従来の "basic" のまま、表示名は CategoryLabel 側）。
        /// </summary>
        private static string[] CategoriesOf(string kind)
        {
            // 鉛筆タブ内でその対象のなんでも編集できる構成。
            // 累計統計は末尾、都市は資源と食料を分ける。
            switch (kind)
            {
                case "kingdom":
                    return new[] { "basic", "affiliation", "diplomacy",
                        "traits", "stats" };
                case "city":
                    return new[] { "resources", "food", "storage_equipment",
                        "affiliation", "basic", "stats" };
                case "culture":
                    return new[] { "basic", "affiliation", "traits", "stats" };
                case "religion":
                case "language":
                    return new[] { "basic", "traits", "stats" };
                case "clan":
                    return new[] { "basic", "affiliation", "traits", "stats" };
                case "alliance":
                    return new[] { "basic", "members", "stats" };
                case "army":
                    return new[] { "basic", "members", "stats" };
                case "family":
                    return new[] { "basic", "members", "stats" };
                case "war":
                    return new[] { "basic", "members", "stats" };
                case "plot":
                    return new[] { "basic", "members", "stats" };
                case "item":
                    return new[] { "basic", "mods" };
                default:
                    return new string[0];
            }
        }

        internal static string CategoryLabel(string kind, string category)
        {
            if (category != null && category.StartsWith("affiliation:"))
            {
                switch (category.Substring("affiliation:".Length))
                {
                    case "king": return L("alleditor_meta_king", "王");
                    case "capital": return L("alleditor_meta_capital", "首都");
                    case "leader": return L("alleditor_meta_leader", "領主");
                    case "chief": return L("alleditor_meta_chief", "派閥長");
                    case "kingdom": return L("alleditor_meta_kingdom", "王国");
                    case "culture": return L("alleditor_meta_culture", "文化");
                    case "language": return L("alleditor_meta_language", "言語");
                    case "religion": return L("alleditor_meta_religion", "宗教");
                    case "royal_clan": return L("alleditor_meta_royal_clan", "王家派閥");
                    case "alliance": return L("alleditor_meta_alliance", "同盟");
                    default: return category;
                }
            }
            switch (category)
            {
                case "basic":
                    // 名声・年齢はダブルクリック編集へ移ったため、
                    // 表示に無い項目（削除防止等）の名前で出す
                    switch (kind)
                    {
                        case "culture":
                            return L("alleditor_category_keep_alive_template",
                                "基本・保護・名前テンプレート");
                        case "alliance":
                            return L("alleditor_category_alliance_keep",
                                "基本・保護・強制同盟タイプ");
                        default:
                            return L("alleditor_category_keep_alive",
                                "基本・旗・保護");
                    }
                case "stats":
                    return L("alleditor_meta_stats", "累計統計");
                case "resources":
                    return L("alleditor_meta_resources", "資源の在庫");
                case "food":
                    return L("alleditor_meta_food", "食料の在庫");
                case "members":
                    switch (kind)
                    {
                        case "army":
                            return L("alleditor_meta_army_members",
                                "隊長・所属員");
                        case "family":
                            return L("alleditor_meta_family_members",
                                "家長・所属員");
                        case "war":
                            return L("alleditor_meta_war_members",
                                "攻防・停戦");
                        case "plot":
                            return L("alleditor_meta_plot_members",
                                "進行・支援者");
                        default:
                            return L("alleditor_meta_alliance_members_category",
                                "加盟・離脱");
                    }
                case "traits":
                    return L("alleditor_meta_traits", "特徴（強制）");
                case "diplomacy":
                    return L("alleditor_meta_diplomacy", "外交・戦争");
                case "storage_equipment":
                    return L("alleditor_meta_storage_equipment", "倉庫装備");
                case "mods":
                    return L("alleditor_meta_item_mods", "修飾子");
                case "affiliation":
                    switch (kind)
                    {
                        case "kingdom":
                            return L("alleditor_meta_kingdom_affiliation", "王・首都・所属・同盟");
                        case "city":
                            return L("alleditor_meta_city_affiliation", "領主・所属");
                        case "culture":
                            return L("alleditor_meta_parent_culture", "親文化");
                        case "clan":
                            return L("alleditor_meta_clan_affiliation", "派閥長・所属");
                        default:
                            return L("alleditor_meta_affiliation", "所属");
                    }
                default:
                    return category;
            }
        }

        /// <summary>
        /// カテゴリ一覧だけを置く（詳細画面内パネルと独自ウィンドウで共用）。
        /// 編集行はカテゴリ専用ページ（BuildMetaCategory）側に置く。
        /// </summary>
        public static void BuildMetaDetail(IEditorUi w, string kind, object meta)
        {
            if (World.world == null)
            {
                w.AddLabel(L("alleditor_meta_no_world", "ワールドが読み込まれていません"));
                return;
            }
            if (kind == "subspecies")
            {
                BuildSubspeciesFallback(w, meta as Subspecies);
                return;
            }
            var nano = meta as NanoObject;
            if (nano == null || !nano.isAlive())
            {
                w.AddHeader(KindLabel(kind));
                w.AddLabel(L("alleditor_meta_invalid", "対象が無効です（消滅した可能性があります）"));
                return;
            }
            w.AddHeader(KindLabel(kind) + ": " + NameOf(nano));
            foreach (string category in CategoriesOf(kind))
            {
                string captured = category;
                w.AddButton(CategoryLabel(kind, captured),
                    () => w.ShowPage("meta:" + kind + ":" + captured, meta));
            }
        }

        /// <summary>カテゴリ専用ページ（1ページ1目的）。</summary>
        public static void BuildMetaCategory(IEditorUi w, string kind, string category,
            object meta)
        {
            if (World.world == null)
            {
                w.AddLabel(L("alleditor_meta_no_world", "ワールドが読み込まれていません"));
                return;
            }
            switch (kind)
            {
                case "kingdom":
                    BuildKingdom(w, meta as Kingdom, category);
                    break;
                case "city":
                    BuildCity(w, meta as City, category);
                    break;
                case "culture":
                    BuildCulture(w, meta as Culture, category);
                    break;
                case "religion":
                    BuildReligion(w, meta as Religion, category);
                    break;
                case "clan":
                    BuildClan(w, meta as Clan, category);
                    break;
                case "language":
                    BuildLanguage(w, meta as Language, category);
                    break;
                case "alliance":
                    BuildAlliance(w, meta as Alliance, category);
                    break;
                case "army":
                    BuildArmy(w, meta as Army, category);
                    break;
                case "family":
                    BuildFamily(w, meta as Family, category);
                    break;
                case "war":
                    BuildWar(w, meta as War, category);
                    break;
                case "plot":
                    BuildPlot(w, meta as Plot, category);
                    break;
                case "item":
                    BuildItem(w, meta as Item, category);
                    break;
                default:
                    w.AddLabel(L("alleditor_meta_invalid", "対象が無効です"));
                    break;
            }
        }

        private static bool Invalid<TData>(IEditorUi w, MetaObject<TData> meta, string kind)
            where TData : MetaObjectData
        {
            if (meta != null && meta.isAlive() && meta.data != null)
            {
                return false;
            }
            w.AddHeader(KindLabel(kind));
            w.AddLabel(L("alleditor_meta_invalid", "対象が無効です（消滅した可能性があります）"));
            return true;
        }

        /// <summary>カテゴリページの見出し（対象名 / カテゴリ名）。</summary>
        private static void CategoryHeader<TData>(IEditorUi w, string kind, string category,
            MetaObject<TData> meta) where TData : MetaObjectData
        {
            w.AddHeader(KindLabel(kind) + ": " + NameOf(meta)
                + " / " + CategoryLabel(kind, category));
        }

        /// <summary>所属カテゴリ内の候補選択サブページへのボタン。</summary>
        private static void AddAffiliationSubButton(IEditorUi w, string kind, string sub,
            string label, object meta)
        {
            w.AddButton(label,
                () => w.ShowPage("meta:" + kind + ":affiliation:" + sub, meta));
        }

        private static void BuildSubspeciesFallback(IEditorUi w, Subspecies subspecies)
        {
            if (Invalid(w, subspecies, "subspecies"))
            {
                return;
            }
            UnitPages.BuildSubspecies(w, subspecies);
        }

        private static void BuildMetaTraits<TData, TTrait>(IEditorUi w,
            MetaObjectWithTraits<TData, TTrait> meta,
            IEnumerable<TTrait> assets)
            where TData : MetaObjectData where TTrait : BaseTrait<TTrait>
        {
            TraitPages.BuildTraitTiles(w, assets,
                trait => meta.hasTrait(trait),
                (trait, on) =>
                {
                    if (on)
                    {
                        ForceAddTrait(meta, trait);
                    }
                    else
                    {
                        ForceRemoveTrait(meta, trait);
                    }
                });
        }

        private static void BuildKingdom(IEditorUi w, Kingdom kingdom, string category)
        {
            if (Invalid(w, kingdom, "kingdom"))
            {
                return;
            }
            bool force = ForceEnabled();
            CategoryHeader(w, "kingdom", category, kingdom);
            if (category == "basic")
            {
                if (kingdom.wild)
                {
                    w.AddLabel(L("alleditor_meta_wild_kingdom", "野生・特殊王国です"));
                }
                BuildBasic(w, kingdom);
                BuildMottoRow(w, () => kingdom.data.motto,
                    v => kingdom.data.motto = v);
                BuildColorRow(w, kingdom,
                    AssetManager.kingdom_colors_library.list);
                BuildBannerRows(w, AssetManager.kingdom_banners_library,
                    () => kingdom.data.banner_background_id,
                    v => kingdom.data.banner_background_id = v,
                    () => kingdom.data.banner_icon_id,
                    v => kingdom.data.banner_icon_id = v);
                // 国庫: 本体に王国専用の国庫フィールドは無く、貢納は王の
                // loot を経て王の所持金 (money) になる。公式の王国画面が
                // ruler_money として表示するのも王の money。
                w.AddHeader(L("alleditor_meta_treasury", "国庫"));
                Actor king = kingdom.king;
                if (Alive(king))
                {
                    NumberInt(w, L("alleditor_meta_treasury_money", "国庫（王の所持金）"),
                        () => king.data.money,
                        v => king.data.money = Mathf.Clamp(v, 0, 99999),
                        10f, 0, 99999);
                    NumberInt(w, L("alleditor_meta_treasury_loot", "王のloot（未換金）"),
                        () => king.data.loot,
                        v => king.data.loot = Mathf.Clamp(v, 0, 99999),
                        10f, 0, 99999);
                }
                else
                {
                    w.AddLabel(L("alleditor_meta_treasury_no_king",
                        "王がいないため国庫はありません"));
                }
                return;
            }
            if (category == "traits")
            {
                BuildMetaTraits(w, kingdom,
                    AssetManager.kingdoms_traits.list);
                return;
            }
            if (category == "diplomacy")
            {
                BuildKingdomDiplomacy(w, kingdom);
                return;
            }
            if (category == "stats")
            {
                BuildStatsCommon(w, kingdom);
                NumberInt(w, L("alleditor_meta_total_kings", "歴代王の数"),
                    () => kingdom.data.total_kings, v => kingdom.data.total_kings = v);
                NumberLong(w, L("alleditor_meta_left", "離脱数"),
                    () => kingdom.data.left, v => kingdom.data.left = v);
                NumberLong(w, L("alleditor_meta_joined", "加入数"),
                    () => kingdom.data.joined, v => kingdom.data.joined = v);
                NumberLong(w, L("alleditor_meta_moved", "移動数"),
                    () => kingdom.data.moved, v => kingdom.data.moved = v);
                NumberLong(w, L("alleditor_meta_migrated", "移住数"),
                    () => kingdom.data.migrated, v => kingdom.data.migrated = v);
                return;
            }
            // 王・首都・所属・同盟（候補一覧は種類ごとの専用ページで開く）
            if (category == "affiliation")
            {
                AddAffiliationSubButton(w, "kingdom", "king",
                    L("alleditor_meta_king", "王") + ": " + ActorLabel(kingdom.king), kingdom);
                AddAffiliationSubButton(w, "kingdom", "capital",
                    L("alleditor_meta_capital", "首都") + ": " + NameOf(kingdom.capital), kingdom);
                AddAffiliationSubButton(w, "kingdom", "culture",
                    L("alleditor_meta_culture", "文化") + ": " + NameOf(kingdom.culture), kingdom);
                AddAffiliationSubButton(w, "kingdom", "language",
                    L("alleditor_meta_language", "言語") + ": " + NameOf(kingdom.language), kingdom);
                AddAffiliationSubButton(w, "kingdom", "religion",
                    L("alleditor_meta_religion", "宗教") + ": " + NameOf(kingdom.religion), kingdom);
                Clan royalClanButton = kingdom.data.royal_clan_id >= 0
                    ? World.world.clans.get(kingdom.data.royal_clan_id)
                    : null;
                AddAffiliationSubButton(w, "kingdom", "royal_clan",
                    L("alleditor_meta_royal_clan", "王家派閥") + ": " + NameOf(royalClanButton), kingdom);
                AddAffiliationSubButton(w, "kingdom", "alliance",
                    L("alleditor_meta_alliance", "同盟") + ": " + NameOf(kingdom.getAlliance()), kingdom);
                return;
            }
            AddSearch(w);

            if (category == "affiliation:king")
            {
                // 王: 条件（所属・職業・他国の王など）を満たさない相手も強制で付けられる。
                // 所属は変えないため、他国所属の王・領主兼任・複数王国の王も維持される
                // （死亡時は外れる。王ロックでゲーム側の交代・解任を止められる）。
                w.AddHeader(L("alleditor_meta_king", "王") + ": " + ActorLabel(kingdom.king));
                FlagToggle(w, kingdom.data, LockKingFlag,
                    L("alleditor_meta_lock_king", "王をロック（交代・解任を防止）"));
                var kingPool = new List<Actor>();
                foreach (City city in kingdom.cities)
                {
                    if (Alive(city) && Alive(city.leader))
                    {
                        kingPool.Add(city.leader);
                    }
                }
                if (force)
                {
                    kingPool.AddRange(kingdom.units);
                }
                PickActor(w, L("alleditor_meta_pick_king", "王を選ぶ"),
                    ActorCandidates(kingPool, kingdom.king, force),
                    kingdom.king,
                    actor => WithBypass(() =>
                    {
                        // 王ロック中でも自前編集は通す（ロックは
                        // ゲーム側の交代・解任を止めるためのもの）。
                        // バイパス無しだと setKing/removeKing が弾かれ、
                        // data.kingID だけ書いて保存時に無言で消える。
                        if (actor == null)
                        {
                            kingdom.removeKing();
                            kingdom.data.kingID = -1;
                        }
                        else if (Alive(actor))
                        {
                            kingdom.setKing(actor);
                            kingdom.data.kingID = actor.getID();
                            kingdom.data.timer_new_king = 0f;
                        }
                    }),
                    true);
                return;
            }

            if (category == "affiliation:capital")
            {
                // 首都: 他国の都市も強制で首都にできる（その都市が王国を移ると外れる。
                // 首都ロックでゲーム側の変更を止められる）。
                w.AddHeader(L("alleditor_meta_capital", "首都") + ": " + NameOf(kingdom.capital));
                FlagToggle(w, kingdom.data, LockCapitalFlag,
                    L("alleditor_meta_lock_capital", "首都をロック（変更を防止）"));
                var capitalCandidates = force
                    ? AllCities()
                    : SortedByName(kingdom.cities.FindAll(c => Alive(c)), NameOf);
                PickList(w, L("alleditor_meta_pick_capital", "首都を選ぶ"), capitalCandidates,
                    c => NameOf(c) + (c.kingdom != null && c.kingdom != kingdom
                        ? " (" + NameOf(c.kingdom) + ")" : ""),
                    c => c.getID().ToString(),
                    c => c == kingdom.capital,
                    c => WithBypass(() => kingdom.setCapital(c)),
                    true, () => WithBypass(() => kingdom.clearCapital()));
                return;
            }

            if (category == "affiliation:culture")
            {
                // 文化・言語・宗教の付け替え（なしも可。save が null 時に古い ID を
                // 消さないため、data 側 ID も同期する）
                w.AddHeader(L("alleditor_meta_affiliation", "所属"));
                FlagToggle(w, kingdom.data, LockMetasFlag,
                    L("alleditor_meta_lock_metas", "文化・言語・宗教をロック"));
                w.AddLabel(L("alleditor_meta_culture", "文化") + ": " + NameOf(kingdom.culture));
                PickCulture(w, kingdom.culture, culture =>
                {
                    kingdom.setCulture(culture);
                    kingdom.data.id_culture = culture != null ? culture.getID() : -1;
                });
                return;
            }

            if (category == "affiliation:language")
            {
                FlagToggle(w, kingdom.data, LockMetasFlag,
                    L("alleditor_meta_lock_metas", "文化・言語・宗教をロック"));
                w.AddLabel(L("alleditor_meta_language", "言語") + ": " + NameOf(kingdom.language));
                PickLanguage(w, kingdom.language, language =>
                {
                    kingdom.setLanguage(language);
                    kingdom.data.id_language = language != null ? language.getID() : -1;
                });
                return;
            }

            if (category == "affiliation:religion")
            {
                FlagToggle(w, kingdom.data, LockMetasFlag,
                    L("alleditor_meta_lock_metas", "文化・言語・宗教をロック"));
                w.AddLabel(L("alleditor_meta_religion", "宗教") + ": " + NameOf(kingdom.religion));
                PickReligion(w, kingdom.religion, religion =>
                {
                    kingdom.setReligion(religion);
                    kingdom.data.id_religion = religion != null ? religion.getID() : -1;
                });
                return;
            }

            if (category == "affiliation:royal_clan")
            {
                // 王家派閥（王が替わると王の派閥で上書きされる）
                Clan royalClan = kingdom.data.royal_clan_id >= 0
                    ? World.world.clans.get(kingdom.data.royal_clan_id)
                    : null;
                w.AddLabel(L("alleditor_meta_royal_clan", "王家派閥") + ": " + NameOf(royalClan));
                PickList(w, L("alleditor_meta_pick_royal_clan", "王家派閥を選ぶ"), AllClans(),
                    c => NameOf(c), c => c.getID().ToString(), c => c == royalClan,
                    c =>
                    {
                        PreserveTarget(c);
                        kingdom.data.royal_clan_id = c.getID();
                    },
                    true, () => kingdom.data.royal_clan_id = -1);
                return;
            }

            if (category == "affiliation:alliance")
            {
                // 同盟: 意見が悪くても pForce で加入できる
                Alliance alliance = kingdom.getAlliance();
                w.AddHeader(L("alleditor_meta_alliance", "同盟") + ": " + NameOf(alliance));
                FlagToggle(w, kingdom.data, LockAllianceFlag,
                    L("alleditor_meta_lock_alliance", "同盟をロック（離脱を防止）"));
                PickList(w, L("alleditor_meta_pick_alliance", "同盟を選ぶ"), AllAlliances(),
                    a => NameOf(a), a => a.getID().ToString(), a => a == alliance,
                    a => WithBypass(() => ForceJoinAlliance(kingdom, a)),
                    true, () => WithBypass(() =>
                    {
                        Alliance current = kingdom.getAlliance();
                        if (current != null)
                        {
                            current.leave(kingdom);
                        }
                    }));
                return;
            }
        }

        /// <summary>意見条件を無視して同盟へ入れる。旧同盟からは先に抜ける。</summary>
        internal static void ForceJoinAlliance(Kingdom kingdom, Alliance alliance)
        {
            if (kingdom == null || alliance == null)
            {
                return;
            }
            Alliance current = kingdom.getAlliance();
            if (current == alliance)
            {
                return;
            }
            if (current != null)
            {
                current.leave(kingdom);
            }
            alliance.join(kingdom, true, ForceEnabled());
        }

        // 資源／食料ページで選択中のアイコン（都市×画面ごとに保持）
        private static readonly Dictionary<string, string> _selectedResources =
            new Dictionary<string, string>();

        private static string SelectedResourceId(City city, string category)
        {
            string id;
            return _selectedResources.TryGetValue(
                city.getID() + ":" + category, out id) ? id : null;
        }

        private static void SelectResourceId(City city, string category, string id)
        {
            _selectedResources[city.getID() + ":" + category] = id;
        }

        private static void BuildCity(IEditorUi w, City city, string category)
        {
            if (Invalid(w, city, "city"))
            {
                return;
            }
            bool force = ForceEnabled();
            CategoryHeader(w, "city", category, city);
            if (category == "basic")
            {
                BuildBasic(w, city);
                return;
            }
            if (category == "storage_equipment")
            {
                BuildCityStorageEquipment(w, city);
                return;
            }
            if (category == "stats")
            {
                BuildStatsCommon(w, city);
                NumberInt(w, L("alleditor_meta_total_food_consumed", "累計食料消費"),
                    () => city.data.total_food_consumed, v => city.data.total_food_consumed = v);
                NumberInt(w, L("alleditor_meta_total_leaders", "歴代領主の数"),
                    () => city.data.total_leaders, v => city.data.total_leaders = v);
                NumberLong(w, L("alleditor_meta_left", "離脱数"),
                    () => city.data.left, v => city.data.left = v);
                NumberLong(w, L("alleditor_meta_joined", "加入数"),
                    () => city.data.joined, v => city.data.joined = v);
                NumberLong(w, L("alleditor_meta_moved", "移動数"),
                    () => city.data.moved, v => city.data.moved = v);
                NumberLong(w, L("alleditor_meta_migrated", "移住数"),
                    () => city.data.migrated, v => city.data.migrated = v);
                return;
            }
            if (category == "resources" || category == "food")
            {
                // 資源と食料は公式の欄（content_resources / content_food）と
                // 同じく分ける。分け方は ResType 分類で、Food と
                // Ingredient_Food を食料側、それ以外を資源側とする。
                // 画面は Sandbox 式: アイコン格子で選び、選択中1件の
                // 入力行で即反映する。名前はツールチップで見る。
                bool foodPage = category == "food";
                if (!city.hasStorages())
                {
                    // 在庫は storage 建物にしか保持できない
                    // （getResourcesAmount は storages の合計）。
                    // 任意の建物へ書いても数えられず使えないため、
                    // 倉庫が建つまでは増やせないことをそのまま出す
                    w.AddLabel(L("alleditor_meta_no_storage",
                        "倉庫（storage建物）がありません。在庫を保持できないため、倉庫が建つまで増やせません"));
                }
                else if (!city.storages.Exists(b => b != null && b.isUsable()))
                {
                    w.AddLabel(L("alleditor_meta_storage_unusable",
                        "倉庫が使用可能でないため、在庫は表示・利用できません（値は倉庫に保持されます）"));
                }
                var resources = new List<ResourceAsset>();
                foreach (ResourceAsset resource in AssetManager.resources.list)
                {
                    if (resource == null || resource.id == null
                        || resource.id.StartsWith("$"))
                    {
                        continue;
                    }
                    bool isFood = resource.type == ResType.Food
                        || resource.type == ResType.Ingredient_Food;
                    if (isFood == foodPage)
                    {
                        resources.Add(resource);
                    }
                }
                resources.Sort((a, b) => a.order.CompareTo(b.order));
                if (resources.Count == 0)
                {
                    w.AddLabel(L("alleditor_meta_no_candidates", "候補がありません"));
                    return;
                }
                string selectedId = SelectedResourceId(city, category);
                ResourceAsset selected = resources.Find(r => r.id == selectedId)
                    ?? resources[0];
                w.BeginTileGrid(6);
                foreach (ResourceAsset resource in resources)
                {
                    ResourceAsset captured = resource;
                    bool isSelected = captured == selected;
                    w.AddIconTile(captured.getTranslatedName(),
                        OfficialUi.SafeSprite(() => captured.getSpriteIcon()),
                        OfficialUi.IconColor(isSelected, true),
                        OfficialUi.FrameColor(isSelected, false, false),
                        // tip_description はキー扱いで生の数量を渡すと
                        // 未登録キー LogError になるため tip_name へ入れる
                        OfficialUi.ShowTooltip("tip", () => new TooltipData
                        {
                            tip_name = captured.getTranslatedName()
                                + " (" + captured.id + "): "
                                + city.getResourcesAmount(captured.id)
                        }),
                        () =>
                        {
                            SelectResourceId(city, category, captured.id);
                            w.Rebuild();
                        });
                }
                w.EndTileGrid();
                ResourceAsset sel = selected;
                w.AddIconNumberRow(sel.getTranslatedName(),
                    OfficialUi.SafeSprite(() => sel.getSpriteIcon()),
                    OfficialUi.ShowTooltip("tip", () => new TooltipData
                    {
                        tip_name = sel.getTranslatedName()
                            + " (" + sel.id + "): "
                            + city.getResourcesAmount(sel.id)
                    }),
                    () => city.getResourcesAmount(sel.id),
                    v => SetCityResource(city, sel, (int)Math.Round(v)),
                    10f, 0f, 999999f);
                return;
            }
            // 領主・所属（候補一覧は種類ごとの専用ページで開く）
            if (category == "affiliation")
            {
                AddAffiliationSubButton(w, "city", "leader",
                    L("alleditor_meta_leader", "領主") + ": " + ActorLabel(city.leader), city);
                AddAffiliationSubButton(w, "city", "kingdom",
                    L("alleditor_meta_kingdom", "王国") + ": " + NameOf(city.kingdom), city);
                AddAffiliationSubButton(w, "city", "culture",
                    L("alleditor_meta_culture", "文化") + ": " + NameOf(city.culture), city);
                AddAffiliationSubButton(w, "city", "language",
                    L("alleditor_meta_language", "言語") + ": " + NameOf(city.language), city);
                AddAffiliationSubButton(w, "city", "religion",
                    L("alleditor_meta_religion", "宗教") + ": " + NameOf(city.religion), city);
                return;
            }
            AddSearch(w);
            if (category == "affiliation:leader")
            {
                // 領主: 王本人・他都市所属・他国のユニットも強制で付けられる
                w.AddHeader(L("alleditor_meta_leader", "領主") + ": " + ActorLabel(city.leader));
                FlagToggle(w, city.data, LockLeaderFlag,
                    L("alleditor_meta_lock_leader", "領主をロック（交代・解任を防止）"));
                PickActor(w, L("alleditor_meta_pick_leader", "領主を選ぶ"),
                    ActorCandidates(city.units, city.leader, force),
                    city.leader,
                    actor => WithBypass(() =>
                    {
                        // 領主ロック中でも自前編集は通す
                        if (actor == null)
                        {
                            city.removeLeader();
                        }
                        else if (Alive(actor))
                        {
                            ForceSetLeader(city, actor);
                        }
                    }),
                    true);
                return;
            }

            if (category == "affiliation:kingdom")
            {
                // 所属王国（野生・中立王国への移籍も強制で可。null にはできない）
                w.AddHeader(L("alleditor_meta_affiliation", "所属"));
                FlagToggle(w, city.data, LockCityKingdomFlag,
                    L("alleditor_meta_lock_city_kingdom", "所属王国をロック（征服・反乱を防止）"));
                PickList(w, L("alleditor_meta_pick_kingdom", "所属王国を選ぶ"),
                    AllKingdoms(force),
                    k => NameOf(k) + (k.wild
                        ? " " + L("alleditor_meta_wild_mark", "[野生・特殊]")
                        : ""),
                    k => k.getID().ToString(),
                    k => k == city.kingdom,
                    k => WithBypass(() =>
                    {
                        if (k != city.kingdom)
                        {
                            city.joinAnotherKingdom(k);
                        }
                    }),
                    false, null);
                return;
            }

            if (category == "affiliation:culture")
            {
                FlagToggle(w, city.data, LockMetasFlag,
                    L("alleditor_meta_lock_metas", "文化・言語・宗教をロック"));
                w.AddLabel(L("alleditor_meta_culture", "文化") + ": " + NameOf(city.culture));
                PickCulture(w, city.culture, culture =>
                {
                    city.setCulture(culture);
                    city.data.id_culture = culture != null ? culture.getID() : -1;
                });
                return;
            }

            if (category == "affiliation:language")
            {
                FlagToggle(w, city.data, LockMetasFlag,
                    L("alleditor_meta_lock_metas", "文化・言語・宗教をロック"));
                w.AddLabel(L("alleditor_meta_language", "言語") + ": " + NameOf(city.language));
                PickLanguage(w, city.language, language =>
                {
                    city.setLanguage(language);
                    city.data.id_language = language != null ? language.getID() : -1;
                });
                return;
            }

            if (category == "affiliation:religion")
            {
                FlagToggle(w, city.data, LockMetasFlag,
                    L("alleditor_meta_lock_metas", "文化・言語・宗教をロック"));
                w.AddLabel(L("alleditor_meta_religion", "宗教") + ": " + NameOf(city.religion));
                PickReligion(w, city.religion, religion =>
                {
                    city.setReligion(religion);
                    city.data.id_religion = religion != null ? religion.getID() : -1;
                });
                return;
            }
        }

        // City._storage_version は private で setter が無い。
        // 直接書き換えた在庫を SelectedCity のキャッシュへ反映させるため
        // リフレクションで進める（通常経路の add/take は本体が進める）。
        private static readonly FieldInfo StorageVersionField =
            FindField(typeof(City), "_storage_version");

        private static void BumpStorageVersion(City city)
        {
            if (city == null || StorageVersionField == null)
            {
                return;
            }
            try
            {
                int version = (int)StorageVersionField.GetValue(city);
                StorageVersionField.SetValue(city, version + 1);
            }
            catch (Exception)
            {
            }
        }

        /// <summary>
        /// 都市の資源在庫を目標値にする。通常経路で足りない分は
        /// 倉庫（storage）建物へ直接書いて上限・使用可否を迂回する。
        /// storage でない建物へ書いても getResourcesAmount に数えられず
        /// 利用もできないため、倉庫が無い都市では保持できない。
        /// 直接書いた場合は _storage_version も進める。
        /// </summary>
        private static void SetCityResource(City city, ResourceAsset resource, int target)
        {
            if (!Alive(city) || resource == null)
            {
                return;
            }
            target = Mathf.Max(0, target);
            int current = city.getResourcesAmount(resource.id);
            int delta = target - current;
            if (delta > 0)
            {
                city.addResourcesToRandomStockpile(resource.id, delta);
            }
            else if (delta < 0)
            {
                city.takeResource(resource.id, -delta);
            }
            int after = city.getResourcesAmount(resource.id);
            if (after == target || !ForceEnabled())
            {
                return;
            }
            // 強制経路: 使用可否・上限を無視して倉庫建物へ直接書く。
            // 使用可能な倉庫を優先し、無ければ任意の倉庫へ書く
            // （使用可能になった時点で数えられる）。
            Building targetBuilding = null;
            foreach (Building storage in city.storages)
            {
                if (storage != null && storage.data != null
                    && storage.resources != null && storage.isUsable())
                {
                    targetBuilding = storage;
                    break;
                }
            }
            if (targetBuilding == null)
            {
                foreach (Building storage in city.storages)
                {
                    if (storage != null && storage.data != null
                        && storage.resources != null)
                    {
                        targetBuilding = storage;
                        break;
                    }
                }
            }
            if (targetBuilding == null)
            {
                return;
            }
            int inBuilding = targetBuilding.resources.get(resource.id);
            int rest = target - after;
            targetBuilding.resources.set(resource.id,
                Mathf.Max(0, inBuilding + rest));
            BumpStorageVersion(city);
        }

        /// <summary>
        /// 領主を強制設定する。王本人は setLeader が拒否するため直接代入する
        /// （職業は王のまま、領主兼任になる）。所属は変えない。
        /// </summary>
        private static void ForceSetLeader(City city, Actor actor)
        {
            if (city.kingdom != null && city.kingdom.king == actor)
            {
                city.leader = actor;
                city.data.leaderID = actor.getID();
                city.data.last_leader_id = actor.getID();
            }
            else
            {
                city.setLeader(actor, true);
                if (city.leader != actor)
                {
                    city.leader = actor;
                    city.data.leaderID = actor.getID();
                    city.data.last_leader_id = actor.getID();
                    actor.setProfession(UnitProfession.Leader);
                }
            }
        }

        private static void BuildCulture(IEditorUi w, Culture culture, string category)
        {
            if (Invalid(w, culture, "culture"))
            {
                return;
            }
            CategoryHeader(w, "culture", category, culture);
            if (category == "basic")
            {
                BuildBasic(w, culture);
                BuildColorRow(w, culture,
                    AssetManager.culture_colors_library.list);
                BuildBannerRows(w, AssetManager.culture_banners_library,
                    () => culture.data.banner_decor_id,
                    v => culture.data.banner_decor_id = v,
                    () => culture.data.banner_element_id,
                    v => culture.data.banner_element_id = v);
                w.AddTextRow(L("alleditor_meta_name_template", "名前テンプレート集合ID"),
                    () => culture.data.name_template_set ?? "",
                    v =>
                    {
                        string id = (v ?? "").Trim();
                        // 空文字は本体仕様で未設定扱い（使用時に種族の
                        // 集合から再抽選される）なのでそのまま保存する。
                        // 非空は実在する集合IDだけ保存し、無効IDは
                        // 保存せず表示を現在値へ戻す（本体もロード時に
                        // 無効IDを null へ落とす）。
                        if (id.Length == 0)
                        {
                            culture.data.name_template_set = "";
                        }
                        else if (AssetManager.name_sets != null
                            && AssetManager.name_sets.has(id))
                        {
                            culture.data.name_template_set = id;
                        }
                        else
                        {
                            w.Rebuild();
                        }
                    });
                return;
            }
            if (category == "stats")
            {
                BuildStatsCommon(w, culture);
                return;
            }
            if (category == "traits")
            {
                BuildMetaTraits(w, culture,
                    AssetManager.culture_traits.list);
                return;
            }
            // 親文化
            AddSearch(w);
            Culture parent = culture.data.parent_culture_id >= 0
                ? World.world.cultures.get(culture.data.parent_culture_id)
                : null;
            w.AddLabel(L("alleditor_meta_parent_culture", "親文化") + ": " + NameOf(parent));
            PickList(w, L("alleditor_meta_pick_parent_culture", "親文化を選ぶ"), AllCultures(),
                c => NameOf(c), c => c.getID().ToString(), c => c == parent,
                c =>
                {
                    PreserveTarget(c);
                    culture.data.parent_culture_id = c.getID();
                },
                true, () => culture.data.parent_culture_id = -1);
        }

        private static void BuildReligion(IEditorUi w, Religion religion, string category)
        {
            if (Invalid(w, religion, "religion"))
            {
                return;
            }
            CategoryHeader(w, "religion", category, religion);
            if (category == "basic")
            {
                BuildBasic(w, religion);
                BuildColorRow(w, religion,
                    AssetManager.religion_colors_library.list);
                BuildBannerRows(w, AssetManager.religion_banners_library,
                    () => religion.data.banner_background_id,
                    v => religion.data.banner_background_id = v,
                    () => religion.data.banner_icon_id,
                    v => religion.data.banner_icon_id = v);
                return;
            }
            if (category == "stats")
            {
                BuildStatsCommon(w, religion);
                return;
            }
            if (category == "traits")
            {
                BuildMetaTraits(w, religion,
                    AssetManager.religion_traits.list);
                return;
            }
            w.AddLabel(L("alleditor_meta_invalid", "対象が無効です"));
        }

        private static void BuildClan(IEditorUi w, Clan clan, string category)
        {
            if (Invalid(w, clan, "clan"))
            {
                return;
            }
            bool force = ForceEnabled();
            CategoryHeader(w, "clan", category, clan);
            if (category == "basic")
            {
                BuildBasic(w, clan);
                BuildMottoRow(w, () => clan.data.motto,
                    v => clan.data.motto = v);
                BuildColorRow(w, clan,
                    AssetManager.clan_colors_library.list);
                BuildBannerRows(w, AssetManager.clan_banners_library,
                    () => clan.data.banner_background_id,
                    v => clan.data.banner_background_id = v,
                    () => clan.data.banner_icon_id,
                    v => clan.data.banner_icon_id = v);
                return;
            }
            if (category == "traits")
            {
                BuildMetaTraits(w, clan, AssetManager.clan_traits.list);
                return;
            }
            if (category == "stats")
            {
                BuildStatsCommon(w, clan);
                NumberInt(w, L("alleditor_meta_books_written", "書かれた書物の数"),
                    () => clan.data.books_written, v => clan.data.books_written = v);
                return;
            }
            // 派閥長・所属（候補一覧は種類ごとの専用ページで開く）
            if (category == "affiliation")
            {
                AddAffiliationSubButton(w, "clan", "chief",
                    L("alleditor_meta_chief", "派閥長") + ": " + ActorLabel(clan.getChief()), clan);
                Culture clanCultureButton = clan.data.culture_id >= 0
                    ? World.world.cultures.get(clan.data.culture_id)
                    : null;
                AddAffiliationSubButton(w, "clan", "culture",
                    L("alleditor_meta_clan_culture", "派閥の文化") + ": "
                    + NameOf(clanCultureButton), clan);
                return;
            }
            AddSearch(w);
            if (category == "affiliation:chief")
            {
                // 派閥長: 派閥外のユニットも強制で付けられる（所属は変えない）
                Actor chief = clan.getChief();
                w.AddHeader(L("alleditor_meta_chief", "派閥長") + ": " + ActorLabel(chief));
                FlagToggle(w, clan.data, LockChiefFlag,
                    L("alleditor_meta_lock_chief", "派閥長をロック（交代を防止）"));
                PickActor(w, L("alleditor_meta_pick_chief", "派閥長を選ぶ"),
                    ActorCandidates(clan.units, chief, force),
                    chief,
                    actor => WithBypass(() =>
                    {
                        // 派閥長ロック中でも自前編集は通す
                        if (actor == null)
                        {
                            clan.setChief(null);
                        }
                        else if (Alive(actor))
                        {
                            clan.setChief(actor);
                        }
                    }),
                    true);
                return;
            }

            if (category == "affiliation:culture")
            {
                // 派閥文化: getClanCulture が派閥長の文化で上書きするためロックで維持する
                Culture clanCulture = clan.data.culture_id >= 0
                    ? World.world.cultures.get(clan.data.culture_id)
                    : null;
                w.AddLabel(L("alleditor_meta_clan_culture", "派閥の文化") + ": " +
                           NameOf(clanCulture));
                FlagToggle(w, clan.data, LockClanCultureFlag,
                    L("alleditor_meta_lock_clan_culture", "派閥の文化をロック"));
                PickCulture(w, clanCulture, culture =>
                {
                    clan.data.culture_id = culture != null ? culture.getID() : -1;
                });
                return;
            }
        }

        private static void BuildLanguage(IEditorUi w, Language language, string category)
        {
            if (Invalid(w, language, "language"))
            {
                return;
            }
            CategoryHeader(w, "language", category, language);
            if (category == "basic")
            {
                BuildBasic(w, language);
                BuildColorRow(w, language,
                    AssetManager.languages_colors_library.list);
                BuildBannerRows(w, AssetManager.language_banners_library,
                    () => language.data.banner_background_id,
                    v => language.data.banner_background_id = v,
                    () => language.data.banner_icon_id,
                    v => language.data.banner_icon_id = v);
                return;
            }
            if (category == "traits")
            {
                BuildMetaTraits(w, language,
                    AssetManager.language_traits.list);
                return;
            }
            if (category == "stats")
            {
                BuildStatsCommon(w, language);
                NumberInt(w, L("alleditor_meta_books_written", "書かれた書物の数"),
                    () => language.data.books_written, v => language.data.books_written = v);
                NumberInt(w, L("alleditor_meta_speakers_new", "新規話者数"),
                    () => language.data.speakers_new, v => language.data.speakers_new = v);
                NumberInt(w, L("alleditor_meta_speakers_converted", "転向話者数"),
                    () => language.data.speakers_converted, v => language.data.speakers_converted = v);
                NumberInt(w, L("alleditor_meta_speakers_lost", "失った話者数"),
                    () => language.data.speakers_lost, v => language.data.speakers_lost = v);
                return;
            }
            w.AddLabel(L("alleditor_meta_invalid", "対象が無効です"));
        }

        private static void BuildAlliance(IEditorUi w, Alliance alliance, string category)
        {
            if (Invalid(w, alliance, "alliance"))
            {
                return;
            }
            bool force = ForceEnabled();
            CategoryHeader(w, "alliance", category, alliance);
            if (category == "basic")
            {
                // 解散防止は基本カテゴリの削除防止と同一フラグなので1つだけ置く
                BuildBasic(w, alliance,
                    L("alleditor_meta_alliance_keep", "解散防止（単独でも維持）"));
                BuildMottoRow(w, () => alliance.data.motto,
                    v => alliance.data.motto = v);
                BuildColorRow(w, alliance,
                    AssetManager.kingdom_colors_library.list);
                // 同盟バナーは本体 getBannerBackground/getBannerIcon が
                // 配列を直接添字参照するため実長-1 が上限。取得失敗時は
                // 0 のみ許可。既に範囲外の値が入っている同盟は開いた
                // 時点で直す。
                int bannerBackgroundMax = 0;
                int bannerIconMax = 0;
                try
                {
                    Sprite[] backgrounds =
                        World.world.alliances.getBackgroundsList();
                    if (backgrounds != null && backgrounds.Length > 0)
                    {
                        bannerBackgroundMax = backgrounds.Length - 1;
                    }
                }
                catch (Exception)
                {
                }
                try
                {
                    Sprite[] icons =
                        World.world.alliances.getIconsList();
                    if (icons != null && icons.Length > 0)
                    {
                        bannerIconMax = icons.Length - 1;
                    }
                }
                catch (Exception)
                {
                }
                alliance.data.banner_background_id = Math.Max(0,
                    Math.Min(bannerBackgroundMax,
                        alliance.data.banner_background_id));
                alliance.data.banner_icon_id = Math.Max(0,
                    Math.Min(bannerIconMax, alliance.data.banner_icon_id));
                NumberInt(w,
                    L("alleditor_meta_banner_background", "バナー背景"),
                    () => alliance.data.banner_background_id,
                    v => alliance.data.banner_background_id = Math.Max(0,
                        Math.Min(bannerBackgroundMax, v)),
                    1f, 0, bannerBackgroundMax);
                NumberInt(w, L("alleditor_meta_banner_icon", "バナーアイコン"),
                    () => alliance.data.banner_icon_id,
                    v => alliance.data.banner_icon_id = Math.Max(0,
                        Math.Min(bannerIconMax, v)),
                    1f, 0, bannerIconMax);
                w.AddToggleRow(L("alleditor_meta_alliance_forced", "強制同盟タイプ"),
                    () => alliance.data.alliance_type == AllianceType.Forced,
                    v => alliance.setType(v ? AllianceType.Forced : AllianceType.Normal));
                return;
            }
            if (category == "stats")
            {
                BuildStatsCommon(w, alliance);
                return;
            }
            // 加盟・離脱
            AddSearch(w);
            w.AddHeader(L("alleditor_meta_alliance_members", "加盟王国")
                + " " + L("alleditor_meta_click_leave_hint",
                    "（クリックで離脱）"));
            var members = SortedByName(
                alliance.kingdoms_list.FindAll(k => Alive(k)), NameOf);
            if (members.Count == 0)
            {
                w.AddLabel(L("alleditor_meta_no_members", "加盟王国がありません"));
            }
            AddMemberRows(w, members,
                member => NameOf(member) + " "
                    + L("alleditor_meta_alliance_leave", "（離脱させる）"),
                member =>
                {
                    WithBypass(() => alliance.leave(member));
                    w.Rebuild();
                });
            var candidates = AllKingdoms(force).FindAll(k => !alliance.hasKingdom(k));
            if (!force)
            {
                candidates = candidates.FindAll(k =>
                    k.getAlliance() == null && alliance.canJoin(k));
            }
            PickList(w, L("alleditor_meta_alliance_add", "王国を加盟させる"), candidates,
                k => NameOf(k) + (k.getAlliance() != null
                    ? " (" + NameOf(k.getAlliance()) + ")" : ""),
                k => k.getID().ToString(),
                k => false,
                k => WithBypass(() => ForceJoinAlliance(k, alliance)),
                false, null);
        }

        // ---- 外交・戦争（王国） ----

        private static void BuildKingdomDiplomacy(IEditorUi w, Kingdom kingdom)
        {
            AddSearch(w);
            var wars = new List<War>();
            foreach (War war in kingdom.getWars())
            {
                if (war != null && !war.hasEnded())
                {
                    wars.Add(war);
                }
            }
            w.AddHeader(L("alleditor_meta_wars_current", "参加中の戦争")
                + " (" + wars.Count + ") "
                + L("alleditor_meta_click_leave_hint",
                    "（クリックで離脱）"));
            if (wars.Count == 0)
            {
                w.AddLabel(L("alleditor_meta_none", "なし"));
            }
            foreach (War war in wars)
            {
                if (!Matches(w,
                        OfficialMetaListPicker.SearchLabel(war),
                        war.getID().ToString()))
                {
                    continue;
                }
                War captured = war;
                // 公式戦争行（攻防バナー・人口/軍勢/死者・期間等）。
                // クリックで離脱、停戦は別ボタンに残す
                AddEntityRow(w, captured,
                    NameOf(captured) + " "
                        + L("alleditor_meta_war_leave", "（離脱）"),
                    () =>
                    {
                        captured.leaveWar(kingdom);
                        w.Rebuild();
                    });
                w.AddButton(NameOf(captured) + " "
                    + L("alleditor_meta_war_peace", "（停戦）"), () =>
                {
                    World.world.wars.endWar(captured, WarWinner.Peace);
                    w.Rebuild();
                });
            }
            // 宣戦布告（通常戦争タイプ）。既に戦争中・自国は候補から外す
            var candidates = AllKingdoms(false).FindAll(k =>
                k != kingdom && !World.world.wars.isInWarWith(kingdom, k));
            PickList(w, L("alleditor_meta_declare_war", "宣戦布告する"),
                candidates,
                k => NameOf(k), k => k.getID().ToString(), k => false,
                k =>
                {
                    WarTypeAsset type =
                        AssetManager.war_types_library.get("normal")
                        ?? (AssetManager.war_types_library.list.Count > 0
                            ? AssetManager.war_types_library.list[0]
                            : null);
                    if (type == null)
                    {
                        return;
                    }
                    MethodInfo startWar = typeof(DiplomacyManager).GetMethod(
                        "startWar",
                        BindingFlags.Instance | BindingFlags.NonPublic
                        | BindingFlags.Public);
                    if (startWar != null)
                    {
                        startWar.Invoke(World.world.diplomacy,
                            new object[] { kingdom, k, type, true });
                    }
                    else
                    {
                        World.world.wars.newWar(kingdom, k, type);
                    }
                },
                false, null);
        }

        // ---- 都市倉庫装備 ----

        private static void BuildCityStorageEquipment(IEditorUi w, City city)
        {
            if (city.data.equipment == null)
            {
                city.data.equipment = new CityEquipment();
            }
            CityEquipment storage = city.data.equipment;
            w.AddHeader(L("alleditor_meta_storage_equipment", "倉庫装備")
                + " (" + storage.countItems() + ")");
            AddSearch(w);
            foreach (List<long> list in storage.getAllEquipmentLists())
            {
                foreach (long itemId in new List<long>(list))
                {
                    Item item = World.world.items.get(itemId);
                    if (item == null || item.data == null)
                    {
                        continue;
                    }
                    Item captured = item;
                    List<long> capturedList = list;
                    string label = UnitPages.ItemName(captured);
                    if (!Matches(w, label, captured.data.asset_id))
                    {
                        continue;
                    }
                    w.AddButton(label + " "
                        + L("alleditor_meta_storage_remove", "（取り除く）"),
                        () =>
                        {
                            capturedList.Remove(captured.data.id);
                            captured.clearCity();
                            w.Rebuild();
                        });
                    w.AddButton(label + " "
                        + L("alleditor_meta_item_mods", "修飾子"), () =>
                    {
                        w.ShowPage("meta:item:mods", captured);
                    });
                }
            }
            // 装備を追加（生成して倉庫へ。上限は迂回する）
            w.AddHeader(L("alleditor_meta_storage_add", "装備を追加"));
            var assets = new List<EquipmentAsset>();
            foreach (EquipmentAsset asset in AssetManager.items.list)
            {
                if (Matches(w, asset.id, asset.id))
                {
                    assets.Add(asset);
                }
                if (assets.Count >= 300)
                {
                    break;
                }
            }
            CategoryTiles.AddGrouped(w, assets,
                asset => asset.getGroup(), asset => false,
                (asset, _) =>
                {
                    EquipmentAsset captured = asset;
                    w.AddIconTile(captured.id,
                        OfficialUi.SafeSprite(() => captured.getSprite()),
                        OfficialUi.IconColor(false,
                            OfficialUi.NaturallyAvailable(captured)),
                        OfficialUi.FrameColor(false, false,
                            !LockUnlock.NaturalCanBeGiven(captured)),
                        OfficialUi.ShowTooltip("equipment_in_editor",
                            () => new TooltipData
                            {
                                item_asset = captured,
                                is_editor_augmentation_button = true
                            }),
                        () =>
                        {
                            Item item = World.world.items.generateItem(
                                captured, city.kingdom, city.name, 1,
                                null, 0, true);
                            if (item != null)
                            {
                                storage.addItem(city, item);
                            }
                            w.Rebuild();
                        },
                        asset: captured);
                });
        }

        // ---- 軍団 ----

        private static void BuildArmy(IEditorUi w, Army army, string category)
        {
            if (Invalid(w, army, "army"))
            {
                return;
            }
            CategoryHeader(w, "army", category, army);
            if (category == "basic")
            {
                BuildBasic(w, army);
                w.AddLabel(L("alleditor_meta_city", "都市") + ": "
                    + NameOf(army.getCity()));
                w.AddLabel(L("alleditor_meta_kingdom", "王国") + ": "
                    + NameOf(army.getKingdom()));
                w.AddButton(L("alleditor_meta_army_disband", "軍団を解散"),
                    () =>
                    {
                        army.disband();
                        w.Rebuild();
                    });
                return;
            }
            if (category == "stats")
            {
                BuildStatsCommon(w, army);
                return;
            }
            // 隊長・所属員
            AddSearch(w);
            Actor captain = army.getCaptain();
            w.AddHeader(L("alleditor_meta_captain", "隊長") + ": "
                + ActorLabel(captain));
            PickActor(w, L("alleditor_meta_pick_captain", "隊長を選ぶ"),
                ActorCandidates(army.units, captain, ForceEnabled()),
                captain,
                actor =>
                {
                    if (actor == null)
                    {
                        army.setCaptain(null);
                    }
                    else if (Alive(actor))
                    {
                        // 所属外はロードで復元されないため所属ごと移す
                        if (actor.army != army)
                        {
                            actor.setArmy(army);
                        }
                        army.setCaptain(actor);
                    }
                },
                true);
            w.AddHeader(L("alleditor_meta_members", "所属員")
                + " (" + army.units.Count + ") "
                + L("alleditor_meta_click_remove_hint",
                    "（クリックで外す）"));
            AddMemberRows(w, new List<Actor>(army.units),
                unit => ActorLabel(unit) + " "
                    + L("alleditor_meta_member_remove", "（外す）"),
                unit =>
                {
                    unit.setArmy(null);
                    w.Rebuild();
                });
        }

        // ---- 家族 ----

        private static void BuildFamily(IEditorUi w, Family family,
            string category)
        {
            if (Invalid(w, family, "family"))
            {
                return;
            }
            CategoryHeader(w, "family", category, family);
            if (category == "basic")
            {
                BuildBasic(w, family);
                BuildColorRow(w, family,
                    AssetManager.families_colors_library.list);
                BuildBannerRows(w, AssetManager.family_banners_library,
                    () => family.data.banner_background_id,
                    v => family.data.banner_background_id = v,
                    () => family.data.banner_frame_id,
                    v => family.data.banner_frame_id = v);
                return;
            }
            if (category == "stats")
            {
                BuildStatsCommon(w, family);
                return;
            }
            // 家長・所属員
            AddSearch(w);
            Actor alpha = family.getAlpha();
            w.AddHeader(L("alleditor_meta_alpha", "家長") + ": "
                + ActorLabel(alpha));
            PickActor(w, L("alleditor_meta_pick_alpha", "家長を選ぶ"),
                ActorCandidates(family.units, alpha, ForceEnabled()),
                alpha,
                actor =>
                {
                    if (actor != null && Alive(actor))
                    {
                        if (actor.family != family)
                        {
                            actor.setFamily(family);
                        }
                        MethodInfo setAlpha = FindMethod(
                            typeof(Family), "setAlpha");
                        if (setAlpha != null)
                        {
                            setAlpha.Invoke(family,
                                new object[] { actor, true });
                        }
                        else
                        {
                            family.data.alpha_id = actor.getID();
                        }
                    }
                },
                false);
            w.AddHeader(L("alleditor_meta_members", "所属員")
                + " (" + family.units.Count + ") "
                + L("alleditor_meta_click_remove_hint",
                    "（クリックで外す）"));
            AddMemberRows(w, new List<Actor>(family.units),
                unit => ActorLabel(unit) + " "
                    + L("alleditor_meta_member_remove", "（外す）"),
                unit =>
                {
                    unit.setFamily(null);
                    w.Rebuild();
                });
        }

        private static MethodInfo FindMethod(Type type, string name)
        {
            for (Type t = type; t != null; t = t.BaseType)
            {
                MethodInfo method = t.GetMethod(name,
                    BindingFlags.Instance | BindingFlags.Public
                    | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (method != null)
                {
                    return method;
                }
            }
            return null;
        }

        // ---- 戦争 ----

        private static void BuildWar(IEditorUi w, War war, string category)
        {
            if (Invalid(w, war, "war"))
            {
                return;
            }
            CategoryHeader(w, "war", category, war);
            if (category == "basic")
            {
                BuildBasic(w, war);
                w.AddLabel(L("alleditor_meta_war_type", "戦争種別") + ": "
                    + (war.data.war_type ?? ""));
                NumberInt(w, L("alleditor_meta_dead_attackers", "攻側戦死数"),
                    () => war.data.dead_attackers,
                    v => war.data.dead_attackers = v);
                NumberInt(w, L("alleditor_meta_dead_defenders", "防側戦死数"),
                    () => war.data.dead_defenders,
                    v => war.data.dead_defenders = v);
                w.AddTextRow(
                    L("alleditor_meta_started_by", "開始者"),
                    () => war.data.started_by_actor_name ?? "",
                    v => war.data.started_by_actor_name = v ?? "");
                return;
            }
            if (category == "stats")
            {
                BuildStatsCommon(w, war);
                return;
            }
            // 攻防・停戦
            AddSearch(w);
            bool ended = war.hasEnded();
            if (ended)
            {
                w.AddLabel(L("alleditor_meta_war_ended", "終了した戦争です"));
            }
            BuildWarSide(w, war, true, ended);
            BuildWarSide(w, war, false, ended);
            if (!ended)
            {
                w.AddHeader(L("alleditor_meta_war_end", "戦争を終わらせる"));
                w.AddSplitButtons(
                    new[]
                    {
                        L("alleditor_meta_war_peace", "停戦"),
                        L("alleditor_meta_war_attackers_win", "攻側勝利"),
                        L("alleditor_meta_war_defenders_win", "防側勝利"),
                    },
                    new Action[]
                    {
                        () => { World.world.wars.endWar(war,
                            WarWinner.Peace); w.Rebuild(); },
                        () => { World.world.wars.endWar(war,
                            WarWinner.Attackers); w.Rebuild(); },
                        () => { World.world.wars.endWar(war,
                            WarWinner.Defenders); w.Rebuild(); },
                    });
            }
        }

        private static void BuildWarSide(IEditorUi w, War war,
            bool attackers, bool ended)
        {
            var members = new List<Kingdom>();
            foreach (Kingdom kingdom in attackers
                ? war.getAttackers() : war.getDefenders())
            {
                if (Alive(kingdom))
                {
                    members.Add(kingdom);
                }
            }
            w.AddHeader(L(attackers
                    ? "alleditor_meta_attackers" : "alleditor_meta_defenders",
                    attackers ? "攻側" : "防側")
                + " (" + members.Count + ")"
                + (ended ? "" : " "
                    + L("alleditor_meta_click_leave_hint",
                        "（クリックで離脱）")));
            AddMemberRows(w, members,
                member => NameOf(member)
                    + (ended ? "" : " "
                        + L("alleditor_meta_war_leave", "（離脱）")),
                member =>
                {
                    if (!ended)
                    {
                        war.leaveWar(member);
                        w.Rebuild();
                    }
                });
            if (ended)
            {
                return;
            }
            // 反対陣営・参加済みは候補から外す（両陣営所属を作らない）
            var candidates = AllKingdoms(false).FindAll(k =>
                !war.hasKingdom(k));
            PickList(w, L(attackers
                    ? "alleditor_meta_join_attackers"
                    : "alleditor_meta_join_defenders",
                    attackers ? "攻側へ加える" : "防側へ加える"),
                candidates,
                k => NameOf(k), k => k.getID().ToString(), k => false,
                k =>
                {
                    if (attackers)
                    {
                        war.joinAttackers(k);
                    }
                    else
                    {
                        war.joinDefenders(k);
                    }
                },
                false, null);
        }

        // ---- 陰謀 ----

        private static void BuildPlot(IEditorUi w, Plot plot, string category)
        {
            if (Invalid(w, plot, "plot"))
            {
                return;
            }
            CategoryHeader(w, "plot", category, plot);
            if (category == "basic")
            {
                BuildBasic(w, plot);
                w.AddLabel(L("alleditor_meta_plot_type", "陰謀種別") + ": "
                    + (plot.data.plot_type_id ?? ""));
                w.AddToggleRow(L("alleditor_meta_plot_forced", "強制フラグ"),
                    () => plot.data.forced,
                    v => plot.data.forced = v);
                float max = plot.getProgressMax();
                w.AddNumberRow(L("alleditor_meta_plot_progress", "進行度"),
                    () => plot.data.progress_current,
                    v =>
                    {
                        float value = Math.Max(0f, Math.Min(max, v));
                        // 現在値と目標の両方を書かないと戻される
                        plot.data.progress_current = value;
                        plot.progress_target = value;
                    }, 1f, 0f, max);
                w.AddSplitButtons(
                    new[]
                    {
                        L("alleditor_meta_plot_finish", "完了（効果なし）"),
                        L("alleditor_meta_plot_cancel", "中止"),
                    },
                    new Action[]
                    {
                        () => { plot.finishPlot(PlotState.Finished,
                            plot.getAuthor()); w.Rebuild(); },
                        () => { plot.finishPlot(PlotState.Cancelled,
                            plot.getAuthor()); w.Rebuild(); },
                    });
                return;
            }
            if (category == "stats")
            {
                BuildStatsCommon(w, plot);
                return;
            }
            // 進行・支援者
            AddSearch(w);
            Actor author = plot.getAuthor();
            w.AddLabel(L("alleditor_meta_plot_author", "作者") + ": "
                + ActorLabel(author));
            w.AddLabel(L("alleditor_meta_plot_supporters", "支援者数")
                + ": " + plot.getSupporters() + " "
                + L("alleditor_meta_click_remove_hint",
                    "（クリックで外す）"));
            var supporters = new List<Actor>();
            foreach (Actor unit in World.world.units)
            {
                if (Alive(unit) && unit.plot == plot)
                {
                    supporters.Add(unit);
                }
            }
            AddMemberRows(w, supporters,
                supporter => ActorLabel(supporter) + " "
                    + L("alleditor_meta_member_remove", "（外す）"),
                supporter =>
                {
                    supporter.leavePlot();
                    w.Rebuild();
                });
            PickActor(w, L("alleditor_meta_plot_add_supporter",
                    "支援者を加える"),
                ActorCandidates(World.world.units, null, ForceEnabled()),
                null,
                actor =>
                {
                    if (Alive(actor))
                    {
                        actor.setPlot(plot);
                    }
                },
                false);
        }

        // ---- アイテム ----

        private static void BuildItem(IEditorUi w, Item item, string category)
        {
            if (item == null || item.data == null)
            {
                w.AddHeader(KindLabel("item"));
                w.AddLabel(L("alleditor_meta_invalid",
                    "対象が無効です（消滅した可能性があります）"));
                return;
            }
            w.AddHeader(KindLabel("item") + ": " + UnitPages.ItemName(item)
                + " / " + CategoryLabel("item", category));
            if (category == "mods")
            {
                UnitPages.BuildItemMods(w, item, null);
                return;
            }
            w.AddTextRow(L("alleditor_meta_name", "名前"),
                () => item.name ?? "",
                v =>
                {
                    string name = (v ?? "").Trim();
                    if (name.Length == 0)
                    {
                        return;
                    }
                    item.data.custom_name = true;
                    item.setName(name);
                    w.Rebuild();
                });
            NumberInt(w, L("alleditor_meta_item_durability", "耐久"),
                () => item.data.durability,
                v => item.data.durability = Math.Max(0,
                    Math.Min(item.getDurabilityMax(), v)),
                1f, 0, Math.Max(1, item.getDurabilityMax()));
            NumberInt(w, L("alleditor_meta_item_kills", "キル数"),
                () => item.data.kills, v => item.data.kills = v);
            w.AddToggleRow(L("alleditor_meta_favorite", "お気に入り"),
                () => item.isFavorite(),
                v => item.setFavorite(v));
            w.AddToggleRow(
                L("alleditor_meta_created_by_player", "プレイヤー作成"),
                () => item.data.created_by_player,
                v => item.data.created_by_player = v);
            w.AddTextRow(L("alleditor_meta_item_by", "製作者"),
                () => item.data.by ?? "",
                v => item.data.by = v ?? "");
            w.AddTextRow(L("alleditor_meta_item_from", "出身"),
                () => item.data.from ?? "",
                v => item.data.from = v ?? "");
            w.AddLabel(L("alleditor_meta_item_asset", "種別") + ": "
                + (item.data.asset_id ?? ""));
            w.AddLabel(L("alleditor_meta_item_material", "素材") + ": "
                + (item.data.material ?? ""));
        }

        // ---- ワールドページ（カテゴリ一覧 → カテゴリ専用ページ） ----

        /// <summary>カテゴリ一覧だけを置く（世界法則画面内パネルと共用）。</summary>
        public static void BuildWorld(IEditorUi w)
        {
            w.AddHeader(L("alleditor_world_title", "ワールド編集"));
            if (World.world == null || World.world.map_stats == null)
            {
                w.AddLabel(L("alleditor_meta_no_world", "ワールドが読み込まれていません"));
                return;
            }
            // 世界法則は本体画面のトグルで操作する。ここでは強制可否だけ置く
            w.AddToggleRow(
                L("alleditor_world_laws_force", "世界法則の強制編集"),
                () => ForceEditState.IsOn(ForceScope.WorldLaws),
                v => ForceEditState.Set(ForceScope.WorldLaws, v));
            w.AddButton(L("alleditor_world_era", "時代"),
                () => w.ShowPage("world_era"));
            w.AddButton(L("alleditor_world_info", "ワールド名・説明・プレイヤー名・気分"),
                () => w.ShowPage("world_info"));
        }

        private static bool NoWorld(IEditorUi w)
        {
            if (World.world != null && World.world.map_stats != null)
            {
                return false;
            }
            w.AddHeader(L("alleditor_world_title", "ワールド編集"));
            w.AddLabel(L("alleditor_meta_no_world", "ワールドが読み込まれていません"));
            return true;
        }

        public static void BuildWorldInfo(IEditorUi w)
        {
            if (NoWorld(w))
            {
                return;
            }
            w.AddHeader(L("alleditor_world_info", "ワールド名・説明・プレイヤー名・気分"));
            MapStats stats = World.world.map_stats;
            w.AddTextRow(L("alleditor_world_name", "ワールド名"),
                () => stats.name ?? "",
                v => stats.name = v ?? "");
            w.AddTextRow(L("alleditor_world_description", "説明"),
                () => stats.description ?? "",
                v => stats.description = v ?? "");
            w.AddTextRow(L("alleditor_world_player_name", "プレイヤー名"),
                () => stats.player_name ?? "",
                v => stats.player_name = v ?? "");
            w.AddTextRow(L("alleditor_world_player_mood", "プレイヤーの気分"),
                () => stats.player_mood ?? "",
                v => stats.player_mood = v ?? "");
            NumberLong(w, L("alleditor_world_population", "人口"),
                () => stats.population, v => stats.population = v);
            NumberLong(w, L("alleditor_world_deaths", "総死亡数"),
                () => stats.deaths, v => stats.deaths = v);
        }

        public static void BuildWorldEra(IEditorUi w)
        {
            if (NoWorld(w))
            {
                return;
            }
            MapStats stats = World.world.map_stats;
            WorldAgeManager era = World.world.era_manager;
            WorldAgeAsset currentAge = era != null ? era.getCurrentAge() : null;
            // セクション1: 現在の時代（進行の操作）
            w.AddHeader(L("alleditor_world_current_era", "現在の時代") + ": " +
                        (currentAge != null ? EraName(currentAge)
                            : L("alleditor_meta_none", "なし")));
            if (era != null)
            {
                w.AddToggleRow(L("alleditor_world_era_paused", "時代の進行を一時停止"),
                    () => era.isPaused(),
                    v => era.togglePlay(!v));
                w.AddNumberRow(L("alleditor_world_era_speed", "時代の進行速度"),
                    () => stats.world_ages_speed_multiplier,
                    v => era.setAgesSpeedMultiplier(Mathf.Clamp(v, 0.01f, 100f)),
                    0.25f, 0.01f, 100f);
                w.AddNumberRow(L("alleditor_world_era_progress", "時代の進行度（0〜1）"),
                    () => stats.current_age_progress,
                    v => stats.current_age_progress = Mathf.Clamp(v, 0f, 0.999f),
                    0.05f, 0f, 0.999f);
                w.AddButton(L("alleditor_world_next_era", "次の時代へ進める"), () =>
                {
                    era.startNextAge(0f);
                    w.Rebuild();
                });

                // セクション2: 時代一覧（行クリックで現在時代にし、
                // 右端トグルで有効/無効。説明は公式 world_age
                // ツールチップ側に出る）
                w.AddHeader(L("alleditor_world_era_list", "時代一覧"));
                foreach (WorldAgeAsset age in AssetManager.era_library.list)
                {
                    if (age == null)
                    {
                        continue;
                    }
                    WorldAgeAsset captured = age;
                    string label = EraName(age) + " (" + age.id + ")";
                    if (currentAge == age)
                    {
                        label += " " + L("alleditor_meta_current", "（現在）");
                    }
                    bool isCurrentAge = currentAge == captured;
                    // 1時代1行: 行クリックでこの時代にし、右端トグルで有効/無効
                    w.AddIconButtonToggleRow(label,
                        OfficialUi.SafeSprite(() => captured.getSprite()),
                        () => OfficialUi.IconColor(
                            World.world.world_laws.isEnabled(captured.id),
                            true),
                        () => OfficialUi.FrameColor(isCurrentAge, false, false),
                        // world_age は tip_name に時代IDを入れる公式仕様
                        // (BaseWorldAgeElement.setAge / showWorldAge)
                        OfficialUi.ShowTooltip("world_age", () => new TooltipData
                        {
                            tip_name = captured.id
                        }),
                        () =>
                        {
                            SetEra(era, stats, captured);
                            w.Rebuild();
                        },
                        () => World.world.world_laws.isEnabled(captured.id),
                        v =>
                        {
                            if (World.world.world_laws.dict != null &&
                                World.world.world_laws.dict.ContainsKey(captured.id))
                            {
                                World.world.world_laws.setAgeEnabled(captured.id, v);
                            }
                        });
                }
            }
        }


        private static string EraName(WorldAgeAsset age)
        {
            try
            {
                string name = LocalizedTextManager.getText(age.getLocaleID());
                return string.IsNullOrEmpty(name) ? age.id : name;
            }
            catch (Exception)
            {
                return age.id;
            }
        }

        /// <summary>
        /// 現在時代を切り替える。age_unknown は通常 checkAge でランダムな時代に
        /// 置き換わるため、強制編集時はフラグを立ててパッチで迂回する。
        /// </summary>
        private static void SetEra(WorldAgeManager era, MapStats stats, WorldAgeAsset age)
        {
            if (era == null || age == null)
            {
                return;
            }
            if (stats.custom_data == null)
            {
                stats.custom_data = new SaveCustomData();
            }
            if (age.id == "age_unknown")
            {
                if (!ForceEnabled())
                {
                    return;
                }
                stats.custom_data.addFlag(ForceAgeUnknownFlag);
            }
            else
            {
                stats.custom_data.removeFlag(ForceAgeUnknownFlag);
            }
            era.setAgeToSlot(age, era.getCurrentSlotIndex());
            // スロットが既に同じ時代だと setAgeToSlot が何もしないため、
            // 現在時代が違う場合はスロットを進め直して反映させる
            if (era.getCurrentAge() != age)
            {
                era.setCurrentSlotIndex(era.getCurrentSlotIndex(), stats.current_age_progress);
            }
        }

    }

    // ---- 維持用 Harmony パッチ ----

    /// <summary>特徴の強制付与/強制除去をロード時にも維持する。</summary>
    [HarmonyPatch]
    internal static class MetaTraitLoadPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (Type[] pair in TraitOwnerTypes())
            {
                Type owner = typeof(MetaObjectWithTraits<,>).MakeGenericType(pair[0], pair[1]);
                MethodInfo method = owner.GetMethod("loadData",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly,
                    null, new[] { pair[0] }, null);
                if (method != null)
                {
                    yield return method;
                }
            }
        }

        internal static IEnumerable<Type[]> TraitOwnerTypes()
        {
            yield return new[] { typeof(KingdomData), typeof(KingdomTrait) };
            yield return new[] { typeof(CultureData), typeof(CultureTrait) };
            yield return new[] { typeof(ReligionData), typeof(ReligionTrait) };
            yield return new[] { typeof(ClanData), typeof(ClanTrait) };
            yield return new[] { typeof(LanguageData), typeof(LanguageTrait) };
            yield return new[] { typeof(SubspeciesData), typeof(SubspeciesTrait) };
        }

        private static void Postfix(object __instance)
        {
            try
            {
                MetaTraitMaintenance.Reapply(__instance);
            }
            catch (Exception)
            {
            }
        }
    }

    /// <summary>強制除去した特徴をゲーム側が付け直すのを止める。</summary>
    [HarmonyPatch]
    internal static class MetaTraitAddPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (Type[] pair in MetaTraitLoadPatch.TraitOwnerTypes())
            {
                Type owner = typeof(MetaObjectWithTraits<,>).MakeGenericType(pair[0], pair[1]);
                MethodInfo method = owner.GetMethod("addTrait",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly,
                    null, new[] { pair[1], typeof(bool) }, null);
                if (method != null)
                {
                    yield return method;
                }
            }
        }

        private static bool Prefix(object __instance, object __0, ref bool __result)
        {
            try
            {
                var trait = __0 as BaseAugmentationAsset;
                BaseSystemData data = MetaPages.GetDataOf(__instance);
                if (trait != null && data != null &&
                    data.hasFlag(MetaPages.BlockTraitPrefix + trait.id))
                {
                    __result = false;
                    return false;
                }
            }
            catch (Exception)
            {
            }
            return true;
        }
    }

    /// <summary>強制付与した特徴をゲーム側が外したら付け直す。</summary>
    [HarmonyPatch]
    internal static class MetaTraitRemovePatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (Type[] pair in MetaTraitLoadPatch.TraitOwnerTypes())
            {
                Type owner = typeof(MetaObjectWithTraits<,>).MakeGenericType(pair[0], pair[1]);
                MethodInfo method = owner.GetMethod("removeTrait",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly,
                    null, new[] { pair[1] }, null);
                if (method != null)
                {
                    yield return method;
                }
            }
        }

        private static void Postfix(object __instance, object __0, bool __result)
        {
            try
            {
                if (!__result)
                {
                    return;
                }
                var trait = __0 as BaseAugmentationAsset;
                BaseSystemData data = MetaPages.GetDataOf(__instance);
                if (trait != null && data != null &&
                    data.hasFlag(MetaPages.ForceTraitPrefix + trait.id))
                {
                    MetaTraitMaintenance.ForceAddObject(__instance, trait);
                }
            }
            catch (Exception)
            {
            }
        }
    }

    internal static class MetaTraitMaintenance
    {
        private static BaseAugmentationAsset GetTrait(object meta, string traitId)
        {
            if (meta is Kingdom) return AssetManager.kingdoms_traits.get(traitId);
            if (meta is Culture) return AssetManager.culture_traits.get(traitId);
            if (meta is Religion) return AssetManager.religion_traits.get(traitId);
            if (meta is Clan) return AssetManager.clan_traits.get(traitId);
            if (meta is Language) return AssetManager.language_traits.get(traitId);
            if (meta is Subspecies) return AssetManager.subspecies_traits.get(traitId);
            return null;
        }

        internal static void ForceAddObject(object meta, BaseAugmentationAsset trait)
        {
            object set = MetaPages.GetTraitSet(meta);
            if (set == null || trait == null)
            {
                return;
            }
            MethodInfo contains = set.GetType().GetMethod("Contains");
            if (contains != null && (bool)contains.Invoke(set, new object[] { trait }))
            {
                return;
            }
            MethodInfo add = set.GetType().GetMethod("Add");
            if (add == null || !(bool)add.Invoke(set, new object[] { trait }))
            {
                return;
            }
            try
            {
                if (trait.action_on_augmentation_add != null)
                {
                    trait.action_on_augmentation_add((NanoObject)meta, trait);
                }
            }
            catch (Exception)
            {
            }
            Recalc(meta);
        }

        private static void ForceRemoveObject(object meta, BaseAugmentationAsset trait)
        {
            object set = MetaPages.GetTraitSet(meta);
            if (set == null || trait == null)
            {
                return;
            }
            MethodInfo remove = set.GetType().GetMethod("Remove");
            if (remove == null || !(bool)remove.Invoke(set, new object[] { trait }))
            {
                return;
            }
            try
            {
                if (trait.action_on_augmentation_remove != null)
                {
                    trait.action_on_augmentation_remove((NanoObject)meta, trait);
                }
            }
            catch (Exception)
            {
            }
            Recalc(meta);
        }

        private static void Recalc(object meta)
        {
            MethodInfo recalc = meta.GetType().GetMethod("forceRecalcBaseStats",
                BindingFlags.Instance | BindingFlags.Public);
            if (recalc != null)
            {
                recalc.Invoke(meta, null);
            }
            MethodInfo modified = meta.GetType().GetMethod("traitModifiedEvent",
                BindingFlags.Instance | BindingFlags.Public);
            if (modified != null)
            {
                modified.Invoke(meta, null);
            }
        }

        /// <summary>
        /// ロード直後、対立特徴の脱落（fillTraitAssetsFromStringList）等で
        /// 消えた強制付与を戻し、強制除去した特徴が残っていれば外す。
        /// </summary>
        internal static void Reapply(object meta)
        {
            BaseSystemData data = MetaPages.GetDataOf(meta);
            if (data == null || data.custom_data_flags == null)
            {
                return;
            }
            var flags = new List<string>(data.custom_data_flags);
            foreach (string flag in flags)
            {
                if (flag.StartsWith(MetaPages.ForceTraitPrefix))
                {
                    string traitId = flag.Substring(MetaPages.ForceTraitPrefix.Length);
                    BaseAugmentationAsset trait = GetTrait(meta, traitId);
                    if (trait != null)
                    {
                        ForceAddObject(meta, trait);
                    }
                }
                else if (flag.StartsWith(MetaPages.BlockTraitPrefix))
                {
                    string traitId = flag.Substring(MetaPages.BlockTraitPrefix.Length);
                    BaseAugmentationAsset trait = GetTrait(meta, traitId);
                    if (trait != null)
                    {
                        ForceRemoveObject(meta, trait);
                    }
                }
            }
        }
    }

    /// <summary>削除防止フラグのあるメタを自動削除しない。</summary>
    [HarmonyPatch]
    internal static class MetaKeepAlivePatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            Type[] dataTypes =
            {
                typeof(KingdomData), typeof(CityData), typeof(CultureData),
                typeof(ReligionData), typeof(ClanData), typeof(LanguageData),
                typeof(SubspeciesData), typeof(AllianceData),
                typeof(FamilyData)
            };
            foreach (Type dataType in dataTypes)
            {
                Type owner = typeof(MetaObject<>).MakeGenericType(dataType);
                MethodInfo method = owner.GetMethod("isReadyForRemoval",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
                if (method != null)
                {
                    yield return method;
                }
            }
            // City / Army は基底を条件付きでしか呼ばない override のため
            // 個別に当てる
            foreach (Type owner in new[] { typeof(City), typeof(Army) })
            {
                MethodInfo method = owner.GetMethod("isReadyForRemoval",
                    BindingFlags.Instance | BindingFlags.Public
                    | BindingFlags.DeclaredOnly);
                if (method != null)
                {
                    yield return method;
                }
            }
        }

        private static void Postfix(object __instance, ref bool __result)
        {
            try
            {
                if (!__result)
                {
                    return;
                }
                BaseSystemData data = MetaPages.GetDataOf(__instance);
                if (data != null && data.hasFlag(MetaPages.KeepAliveFlag))
                {
                    __result = false;
                }
            }
            catch (Exception)
            {
            }
        }
    }

    /// <summary>解散防止フラグのある同盟は単独・無所属でも解散しない。</summary>
    [HarmonyPatch(typeof(Alliance), "checkActive")]
    internal static class AllianceKeepPatch
    {
        private static void Postfix(Alliance __instance, ref bool __result)
        {
            try
            {
                if (!__result && __instance.data != null &&
                    __instance.data.hasFlag(MetaPages.KeepAliveFlag))
                {
                    __result = true;
                }
            }
            catch (Exception)
            {
            }
        }
    }

    /// <summary>
    /// 解散防止で残った構成国 0 の同盟でも getRandomUnit() が落ちない
    /// ようにする。本体は kingdoms_list.GetRandom().getRandomUnit() を
    /// 空チェックなしで呼ぶ。呼び出し側（War / MetaTextReportHelper 等）
    /// は戻り値 null を想定しているため、空なら null を返す。
    /// </summary>
    [HarmonyPatch(typeof(Alliance), "getRandomUnit")]
    internal static class AllianceGetRandomUnitGuardPatch
    {
        private static bool Prefix(Alliance __instance, ref Actor __result)
        {
            if (__instance.kingdoms_list == null
                || __instance.kingdoms_list.Count == 0)
            {
                __result = null;
                return false;
            }
            return true;
        }
    }

    /// <summary>age_unknown を現在時代にできるよう checkAge の置き換えを迂回する。</summary>
    [HarmonyPatch(typeof(WorldAgeManager), "checkAge")]
    internal static class ForceAgeUnknownPatch
    {
        private static bool Prefix(WorldAgeAsset pAsset, ref WorldAgeAsset __result)
        {
            try
            {
                if (pAsset != null && pAsset.id == "age_unknown" &&
                    World.world != null && World.world.map_stats != null &&
                    World.world.map_stats.custom_data != null &&
                    World.world.map_stats.custom_data.hasFlag(MetaPages.ForceAgeUnknownFlag))
                {
                    __result = pAsset;
                    return false;
                }
            }
            catch (Exception)
            {
            }
            return true;
        }
    }

    /// <summary>ロード時にも age_unknown を希望の時代へ戻さない。</summary>
    [HarmonyPatch(typeof(WorldAgeManager), "loadAge")]
    internal static class ForceAgeUnknownLoadPatch
    {
        private static bool Prefix(WorldAgeManager __instance)
        {
            try
            {
                MapStats stats = World.world.map_stats;
                if (stats != null && stats.world_age_id == "age_unknown" &&
                    stats.custom_data != null &&
                    stats.custom_data.hasFlag(MetaPages.ForceAgeUnknownFlag))
                {
                    WorldAgeAsset unknown = AssetManager.era_library.get("age_unknown");
                    MethodInfo setCurrentAge = typeof(WorldAgeManager).GetMethod(
                        "setCurrentAge",
                        BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                    if (unknown != null && setCurrentAge != null)
                    {
                        setCurrentAge.Invoke(__instance, new object[] { unknown, false });
                        return false;
                    }
                }
            }
            catch (Exception)
            {
            }
            return true;
        }
    }

    // ---- ロック用パッチ（自前の付け替えは BypassDepth で素通り） ----

    [HarmonyPatch(typeof(Kingdom), "setCulture")]
    internal static class KingdomSetCultureLockPatch
    {
        private static bool Prefix(Kingdom __instance)
        {
            return MetaPages.BypassDepth > 0 || __instance.data == null ||
                   !__instance.data.hasFlag(MetaPages.LockMetasFlag);
        }
    }

    [HarmonyPatch(typeof(Kingdom), "setLanguage")]
    internal static class KingdomSetLanguageLockPatch
    {
        private static bool Prefix(Kingdom __instance)
        {
            return MetaPages.BypassDepth > 0 || __instance.data == null ||
                   !__instance.data.hasFlag(MetaPages.LockMetasFlag);
        }
    }

    [HarmonyPatch(typeof(Kingdom), "setReligion")]
    internal static class KingdomSetReligionLockPatch
    {
        private static bool Prefix(Kingdom __instance)
        {
            return MetaPages.BypassDepth > 0 || __instance.data == null ||
                   !__instance.data.hasFlag(MetaPages.LockMetasFlag);
        }
    }

    [HarmonyPatch(typeof(City), "setCulture")]
    internal static class CitySetCultureLockPatch
    {
        private static bool Prefix(City __instance)
        {
            return MetaPages.BypassDepth > 0 || __instance.data == null ||
                   !__instance.data.hasFlag(MetaPages.LockMetasFlag);
        }
    }

    [HarmonyPatch(typeof(City), "setLanguage")]
    internal static class CitySetLanguageLockPatch
    {
        private static bool Prefix(City __instance)
        {
            return MetaPages.BypassDepth > 0 || __instance.data == null ||
                   !__instance.data.hasFlag(MetaPages.LockMetasFlag);
        }
    }

    [HarmonyPatch(typeof(City), "setReligion")]
    internal static class CitySetReligionLockPatch
    {
        private static bool Prefix(City __instance)
        {
            return MetaPages.BypassDepth > 0 || __instance.data == null ||
                   !__instance.data.hasFlag(MetaPages.LockMetasFlag);
        }
    }

    [HarmonyPatch(typeof(Kingdom), "setCapital")]
    internal static class KingdomSetCapitalLockPatch
    {
        private static bool Prefix(Kingdom __instance, City pCity)
        {
            if (MetaPages.BypassDepth > 0 || __instance.data == null ||
                !__instance.data.hasFlag(MetaPages.LockCapitalFlag))
            {
                return true;
            }
            return pCity == __instance.capital;
        }
    }

    [HarmonyPatch(typeof(Kingdom), "clearCapital")]
    internal static class KingdomClearCapitalLockPatch
    {
        private static bool Prefix(Kingdom __instance)
        {
            return MetaPages.BypassDepth > 0 || __instance.data == null ||
                   !__instance.data.hasFlag(MetaPages.LockCapitalFlag);
        }
    }

    [HarmonyPatch(typeof(Kingdom), "setKing")]
    internal static class KingdomSetKingLockPatch
    {
        private static bool Prefix(Kingdom __instance, Actor pActor)
        {
            if (MetaPages.BypassDepth > 0 || __instance.data == null ||
                !__instance.data.hasFlag(MetaPages.LockKingFlag))
            {
                return true;
            }
            // 現在の王が生きている間は交代させない（死亡時は通常処理に任せる）
            return __instance.king == null || !__instance.king.isAlive() ||
                   pActor == __instance.king;
        }
    }

    [HarmonyPatch(typeof(Kingdom), "removeKing")]
    internal static class KingdomRemoveKingLockPatch
    {
        private static bool Prefix(Kingdom __instance)
        {
            if (MetaPages.BypassDepth > 0 || __instance.data == null ||
                !__instance.data.hasFlag(MetaPages.LockKingFlag))
            {
                return true;
            }
            return __instance.king == null || !__instance.king.isAlive();
        }
    }

    [HarmonyPatch(typeof(City), "setLeader")]
    internal static class CitySetLeaderLockPatch
    {
        private static bool Prefix(City __instance, Actor pActor)
        {
            if (MetaPages.BypassDepth > 0 || __instance.data == null ||
                !__instance.data.hasFlag(MetaPages.LockLeaderFlag))
            {
                return true;
            }
            return __instance.leader == null || !__instance.leader.isAlive() ||
                   pActor == __instance.leader;
        }
    }

    [HarmonyPatch(typeof(City), "removeLeader")]
    internal static class CityRemoveLeaderLockPatch
    {
        private static bool Prefix(City __instance)
        {
            if (MetaPages.BypassDepth > 0 || __instance.data == null ||
                !__instance.data.hasFlag(MetaPages.LockLeaderFlag))
            {
                return true;
            }
            return __instance.leader == null || !__instance.leader.isAlive();
        }
    }

    [HarmonyPatch(typeof(Clan), "setChief")]
    internal static class ClanSetChiefLockPatch
    {
        private static bool Prefix(Clan __instance, Actor pActor)
        {
            if (MetaPages.BypassDepth > 0 || __instance.data == null ||
                !__instance.data.hasFlag(MetaPages.LockChiefFlag))
            {
                return true;
            }
            Actor chief = __instance.getChief();
            return chief == null || !chief.isAlive() || pActor == chief;
        }
    }

    /// <summary>派閥文化ロック中は派閥長の文化で上書きしない。</summary>
    [HarmonyPatch(typeof(Clan), "getClanCulture")]
    internal static class ClanCultureLockPatch
    {
        private static bool Prefix(Clan __instance, ref Culture __result)
        {
            try
            {
                if (__instance.data != null &&
                    __instance.data.hasFlag(MetaPages.LockClanCultureFlag) &&
                    __instance.data.culture_id >= 0)
                {
                    __result = World.world.cultures.get(__instance.data.culture_id);
                    return false;
                }
            }
            catch (Exception)
            {
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(City), "joinAnotherKingdom")]
    internal static class CityKingdomLockPatch
    {
        private static bool Prefix(City __instance, Kingdom pNewSetKingdom)
        {
            if (MetaPages.BypassDepth > 0 || __instance.data == null ||
                !__instance.data.hasFlag(MetaPages.LockCityKingdomFlag))
            {
                return true;
            }
            return pNewSetKingdom == __instance.kingdom;
        }
    }

    [HarmonyPatch(typeof(Alliance), "leave")]
    internal static class AllianceLeaveLockPatch
    {
        private static bool Prefix(Kingdom pKingdom)
        {
            if (MetaPages.BypassDepth > 0 || pKingdom == null || pKingdom.data == null)
            {
                return true;
            }
            return !pKingdom.data.hasFlag(MetaPages.LockAllianceFlag);
        }
    }
}
