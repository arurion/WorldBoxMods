using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace AllEditor
{
    /// <summary>
    /// ユニット編集ページ群。
    ///
    /// 制限迂回の基本方針:
    /// 本体エディタや通常経路の制限（can_be_given / can_be_removed / isAvailable /
    /// canAddTrait の種族フィルタ / affects_mind / 対立特徴 / 装備可否 / 呪い /
    /// 修飾子の mod_type 重複 / 遺伝子座の種別 / 変換条件など）は UI 側か
    /// add 系メソッド側の入口チェックであり、実体（HashSet / スロット / 座配列 /
    /// 所属参照）へ直接書けば維持できるものが多い。ここでは通常経路を試し、
    /// 失敗したら実体へ直接書く迂回経路を使う。保存形式は本体のもの
    /// （saved_traits / saved_items / loci 等）なので、セーブ/ロードでも残る。
    /// ロード時に本体が落とすもの（メタ特徴の対立ペア、装備不可種族の装備、
    /// スロット不一致の装備）だけ custom_data_string にマーカーを残し、
    /// 本ファイル末尾の Harmony パッチで復元する。
    /// </summary>
    public static class UnitPages
    {
        // custom_data_string のマーカーキー
        internal const string ForcedTraitsKey = "alleditor_forced_traits";
        internal const string EquipSlotsKey = "alleditor_equip_slots";
        internal const string ForcedJobKey = "alleditor_forced_job";
        internal const string ForcedProfessionKey = "alleditor_forced_profession";

        // 装備ページ: 付与先スロット / 修飾子編集対象アイテムID
        private static EquipmentType? _equipTargetSlot;
        // 装備詳細ページで選択中のスロット（ユニットごと。切替で残らない）
        private static readonly Dictionary<long, EquipmentType>
            _selectedEquipSlot = new Dictionary<long, EquipmentType>();
        private static long _modTargetItemId = -1L;
        // インベントリ: ユニットごとに選択中の資源（都市在庫と同型）
        private static readonly Dictionary<long, string> _selectedInventory =
            new Dictionary<long, string>();

        private static string L(string key, string fallback)
        {
            return Loc.Get("alleditor_unit_" + key, fallback);
        }

        private static bool Valid(Actor actor)
        {
            return actor != null && !actor.isRekt() && actor.data != null;
        }

        private static bool ValidSub(Subspecies sub)
        {
            return sub != null && !sub.isRekt() && sub.data != null;
        }

        private static void Refresh(Actor actor)
        {
            if (!Valid(actor))
            {
                return;
            }
            actor.setStatsDirty();
            actor.updateStats();
        }

        // 所属・亜種・職業を変えた後の AI 整合。変更前の文脈で選ばれた
        // 仕事（市民仕事・戦士仕事など）を抱えたままにせず、次の仕事選択で
        // 新しい文脈から選び直させる。citizen_job 自体は消さない
        // （endJob は citizen_job も消すため使わない）。
        // 船の亜種を別種族へ付け替えた場合のように、種族アセット側に
        // 市民系の仕事配列が無い組み合わせでも、仕事選択側のガード
        // （AiJobGuard）が種族本来の job へ倒すため止まらない。
        private static void ResetAiJob(Actor actor)
        {
            if (!Valid(actor))
            {
                return;
            }
            try
            {
                if (actor.ai != null)
                {
                    actor.ai.clearJob();
                }
            }
            catch (Exception)
            {
            }
        }

        // 外見変更の反映。clearGraphicsFully はマップ上のスプライト
        // キャッシュだけを消すため、詳細画面のアバタープレビュー
        // （UnitAvatarLoader が読み込み時の ActorAvatarData で描く）は
        // 古いまま残る。本体がアバターを読み直す経路は
        // UnitWindow.showMainInfo / reloadBanner だけなので、開いている
        // ユニット画面があれば reloadBanner で読み直させる。
        private static void RefreshAppearance(Actor actor)
        {
            if (!Valid(actor))
            {
                return;
            }
            actor.clearGraphicsFully();
            try
            {
                if (SelectedUnit.unit != actor)
                {
                    return;
                }
                foreach (UnitWindow window in
                    UnityEngine.Object.FindObjectsOfType<UnitWindow>())
                {
                    if (window != null && window.gameObject.activeInHierarchy)
                    {
                        window.reloadBanner();
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning(
                    "[AllEditor] RefreshAppearance failed: " + e);
            }
        }

        private static string Fmt(float value)
        {
            return value.ToString("0.###", CultureInfo.InvariantCulture);
        }

        // 表示名（翻訳名 + ID）。翻訳が無ければ ID のみ
        private static string AssetName(string translated, string id)
        {
            if (string.IsNullOrEmpty(translated) || translated == id
                || translated.EndsWith("_" + id, StringComparison.Ordinal))
            {
                return id;
            }
            return translated + " (" + id + ")";
        }

        // has_locales=false のアセット（修飾子 normal 等）は
        // getTranslatedName() が getText(null) で落ちるため先に弾く
        private static string SafeTranslatedName(ItemAsset asset)
        {
            if (asset == null || !asset.has_locales)
            {
                return null;
            }
            try
            {
                return asset.getTranslatedName();
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static string ModName(ItemModAsset mod)
        {
            return mod == null ? "?" : AssetName(SafeTranslatedName(mod), mod.id);
        }

        // 資源一覧（テンプレート $ 除外、公式 order 順）。好物・インベントリ共用
        private static List<ResourceAsset> SortedResources()
        {
            var resources = new List<ResourceAsset>();
            foreach (ResourceAsset resource in AssetManager.resources.list)
            {
                if (resource != null && resource.id != null
                    && !resource.id.StartsWith("$"))
                {
                    resources.Add(resource);
                }
            }
            resources.Sort((a, b) => a.order.CompareTo(b.order));
            return resources;
        }

        // 職業・仕事は本体に翻訳名が無い（ProfessionAsset / CitizenJobAsset は
        // ILocalizedAsset ではなく、ロケールにも profession_* / citizen_job_* /
        // job_* キーは無い。本体ツールチップも ID をそのまま出す）。
        // そのため自前キーで翻訳名＋ID を出す。
        private static string ProfessionName(UnitProfession profession)
        {
            string id;
            string fallback;
            switch (profession)
            {
                case UnitProfession.Unit: id = "unit"; fallback = "一般市民"; break;
                case UnitProfession.Warrior: id = "warrior"; fallback = "戦士"; break;
                case UnitProfession.King: id = "king"; fallback = "王"; break;
                case UnitProfession.Leader: id = "leader"; fallback = "領主"; break;
                default: id = "nothing"; fallback = "なし"; break;
            }
            return AssetName(L("profession_name_" + id, fallback), id);
        }

        // 役職アイコン。ProfessionAsset 自体にアイコン欄は無いため、
        // 本体が役職表示に使う公式アイコンを流用する（パスは本体ソースで
        // 裏取り済み）:
        //   王 iconKings（KingdomWindow / CityWindow の king 行、
        //     HappinessLibrary become_king）
        //   領主 iconLeaders（CityWindow の leader 行、
        //     HappinessLibrary become_leader）
        //   戦士 iconWarriors（HistoryDataLibrary army_attackers）
        //   一般市民 iconPopulationCiv（文明人口の公式アイコン。
        //     市民職業専用のアイコンは本体に無い）
        //   派閥長 iconClan（ClanWindow の clan_chief_title 行が
        //     このアイコンで派閥長を表示する）
        //   軍団長 iconCaptain（ArmyWindow の captain 行。
        //     StatsRowsContainer.showStatRow が "ui/Icons/" + 名前で解決）
        // なし（Nothing）に対応する公式アイコンは無いため付けない。
        private static string ProfessionIconPath(UnitProfession profession)
        {
            switch (profession)
            {
                case UnitProfession.Unit:
                    return "ui/Icons/iconPopulationCiv";
                case UnitProfession.Warrior:
                    return "ui/Icons/iconWarriors";
                case UnitProfession.King:
                    return "ui/Icons/iconKings";
                case UnitProfession.Leader:
                    return "ui/Icons/iconLeaders";
                default:
                    return null;
            }
        }

        // 役職ボタン（公式アイコン付き。現在その役職なら選択枠＋白アイコン）
        private static void AddRoleButton(IEditorUi w, string label,
            string iconPath, bool selected, Action<GameObject> tooltip,
            Action onClick)
        {
            w.AddIconButton(label,
                OfficialUi.PathSprite(iconPath),
                OfficialUi.IconColor(selected, true),
                OfficialUi.FrameColor(selected, false, false),
                tooltip, onClick);
        }

        private static string JobName(CitizenJobAsset job)
        {
            if (job == null)
            {
                return L("none", "なし");
            }
            string fallback;
            switch (job.id)
            {
                case "builder": fallback = "建築"; break;
                case "gatherer_bushes": fallback = "茂み採集"; break;
                case "gatherer_herbs": fallback = "薬草採集"; break;
                case "gatherer_honey": fallback = "蜂蜜採集"; break;
                case "farmer": fallback = "農民"; break;
                case "hunter": fallback = "狩人"; break;
                case "woodcutter": fallback = "木こり"; break;
                case "miner": fallback = "採掘"; break;
                case "miner_deposit": fallback = "鉱床採掘"; break;
                case "road_builder": fallback = "道路建設"; break;
                case "cleaner": fallback = "清掃"; break;
                case "manure_cleaner": fallback = "堆肥清掃"; break;
                case "attacker": fallback = "攻撃者"; break;
                default: fallback = job.id; break;
            }
            return AssetName(L("job_" + job.id, fallback), job.id);
        }

        private static void NoUnit(IEditorUi w)
        {
            w.AddHeader(L("title", "ユニット編集"));
            w.AddLabel(L("no_unit", "ユニットが選択されていません。マップ上でユニットを選択してください。"));
        }

        // ---------------------------------------------------------------
        // ホーム
        // ---------------------------------------------------------------
        public static void BuildHome(IEditorUi w, Actor target = null)
        {
            w.AddHeader(L("title", "ユニット編集"));
            // 対象が明示された場合はそれだけを使う。死亡した対象を
            // 選択中ユニットへ静かに差し替えると、別のユニットを
            // 編集していることに気づけない。フォールバックは
            // 対象未指定（詳細画面内パネル）だけ。
            Actor actor = target != null ? target : SelectedUnit.unit;
            if (!Valid(actor))
            {
                w.AddLabel(L("no_unit", "ユニットが選択されていません。マップ上でユニットを選択してください。"));
                return;
            }
            // カテゴリ一覧だけを置く。案内ラベルは置かない
            // （特徴は公式エディタ＋強制トグルへ集約済み）。
            w.AddButton(L("current", "基本・現在値・回復"),
                () => w.ShowPage("unit_current", actor));
            w.AddButton(L("stats_delta", "ステータス補正"),
                () => w.ShowPage("unit_stats", actor));
            w.AddButton(L("traits_forced", "特徴（強制）"),
                () => w.ShowPage("unit_traits", actor));
            w.AddButton(L("appearance", "外見・好物"),
                () => w.ShowPage("unit_appearance", actor));
            w.AddButton(L("equipment_forced", "装備詳細・修飾子"),
                () => w.ShowPage("unit_equipment", actor));
            w.AddButton(L("affiliation_section", "所属"),
                () => w.ShowPage("unit_affiliation", actor));
            w.AddButton(L("profession_job", "職業・仕事"),
                () => w.ShowPage("unit_profession", actor));
            w.AddButton(L("inventory", "インベントリ"),
                () => w.ShowPage("unit_inventory", actor));
            // 亜種の編集は亜種ページ側だけに置く（入口の統一）
        }

        // ---------------------------------------------------------------
        // 現在値
        // ---------------------------------------------------------------
        public static void BuildCurrent(IEditorUi w, Actor actor)
        {
            if (!Valid(actor))
            {
                NoUnit(w);
                return;
            }
            w.AddHeader(L("current", "基本・現在値・回復")
                + ": " + actor.getName());
            w.AddTextRow(L("name", "名前"),
                () => actor.getName(),
                v =>
                {
                    string name = (v ?? "").Trim();
                    if (name.Length == 0)
                    {
                        return;
                    }
                    actor.data.custom_name = true;
                    actor.setName(name);
                    w.Rebuild();
                });
            w.AddButton(L("full_restore", "全回復"), () =>
            {
                actor.setMaxHealth();
                actor.setMaxStamina();
                actor.setMaxMana();
                actor.setNutrition(actor.getMaxNutrition());
                actor.setMaxHappiness();
                w.Rebuild();
            });
            // ここでしか触れない項目を上段に置く
            w.AddNumberRow(L("food_consumed", "食事回数"),
                () => actor.data.food_consumed, v => actor.data.food_consumed = Mathf.Clamp((int)v, 0, 2000000000), 1f, 0f, 2000000000f);
            w.AddNumberRow(L("pollen", "花粉"),
                () => actor.data.pollen, v => actor.data.pollen = Mathf.Clamp((int)v, 0, 2000000000), 1f, 0f, 2000000000f);

            // 適用中のステータス補正デルタ一覧＋個別解除。
            // 数値ダブルクリックで書けるのは11件だけで、旧版や他経路で
            // 付いた残り54件分（multiplier_*・scale 等）は確認も解除も
            // できず、再計算のたびに効き続けて保存にも残っていた。
            var deltas = new List<KeyValuePair<string, float>>();
            if (actor.data.custom_data_float != null)
            {
                foreach (var pair in actor.data.custom_data_float.dict)
                {
                    if (pair.Key.StartsWith(StatPatch.Prefix)
                        && pair.Value != 0f)
                    {
                        deltas.Add(pair);
                    }
                }
            }
            if (deltas.Count > 0)
            {
                w.AddHeader(L("applied_deltas", "適用中の補正")
                    + " (" + deltas.Count + ")");
                foreach (var pair in deltas)
                {
                    string statId = pair.Key.Substring(
                        StatPatch.Prefix.Length);
                    BaseStatAsset asset =
                        AssetManager.base_stats_library.get(statId);
                    string name = asset != null
                        ? StatName(asset) : statId;
                    string capturedId = statId;
                    w.AddButton(name + " "
                        + (pair.Value > 0f ? "+" : "") + Fmt(pair.Value)
                        + " [" + L("clear_delta", "解除") + "]",
                        () =>
                        {
                            StatPatch.SetDelta(actor, capturedId, 0f);
                            w.Rebuild();
                        });
                }
            }
            // 基本値・戦績（公式画面のダブルクリックでも編集可）
            w.AddHeader(L("current_basic", "基本値・戦績"));
            // 現在値は setter 経由（クランプ付き）。最大値はステータス補正側
            w.AddNumberRow(L("health", "体力") + "/" + actor.getMaxHealth(),
                () => actor.getHealth(), v => actor.setHealth((int)v), 10f, 1f, actor.getMaxHealth());
            w.AddNumberRow(L("stamina", "スタミナ") + "/" + actor.getMaxStamina(),
                () => actor.getStamina(), v => actor.setStamina((int)v), 10f, 0f, actor.getMaxStamina());
            w.AddNumberRow(L("mana", "マナ") + "/" + actor.getMaxMana(),
                () => actor.getMana(), v => actor.setMana((int)v), 10f, 0f, actor.getMaxMana());
            w.AddNumberRow(L("happiness", "幸福度"),
                () => actor.getHappiness(), v => actor.setHappiness((int)v), 10f, -100f, 100f);
            w.AddNumberRow(L("nutrition", "栄養") + "/" + actor.getMaxNutrition(),
                () => actor.getNutrition(), v => actor.setNutrition((int)v), 10f, 0f, actor.getMaxNutrition());
            // 年齢は age_overgrowth で調整（created_time は触らない）
            w.AddNumberRow(L("age", "年齢"),
                () => actor.getAge(),
                v =>
                {
                    actor.data.age_overgrowth += (int)v - actor.getAge();
                    Refresh(actor);
                }, 1f, 0f, 100000f);
            w.AddNumberRow(L("level", "レベル"),
                () => actor.data.level,
                v =>
                {
                    actor.data.level = Mathf.Clamp((int)v, 1, 9999);
                    Refresh(actor);
                }, 1f, 1f, 9999f);
            w.AddNumberRow(L("experience", "経験値") + "/" + actor.getExpToLevelup(),
                () => actor.data.experience,
                v => actor.data.experience = Mathf.Clamp((int)v, 0, 2000000000), 10f, 0f, 2000000000f);
            w.AddNumberRow(L("money", "所持金"),
                () => actor.data.money,
                v => actor.data.money = Mathf.Clamp((int)v, 0, 99999), 10f, 0f, 99999f);
            w.AddNumberRow(L("loot", "戦利品"),
                () => actor.data.loot,
                v => actor.data.loot = Mathf.Clamp((int)v, 0, 99999), 10f, 0f, 99999f);
            w.AddNumberRow(L("renown", "名声"),
                () => actor.data.renown,
                v => actor.data.renown = Mathf.Clamp((int)v, -2000000000, 2000000000),
                10f, -2000000000f, 2000000000f);
            w.AddNumberRow(L("kills", "キル数"),
                () => actor.data.kills, v => actor.data.kills = Mathf.Clamp((int)v, 0, 2000000000), 1f, 0f, 2000000000f);
            w.AddNumberRow(L("births", "出産回数"),
                () => actor.data.births, v => actor.data.births = Mathf.Clamp((int)v, 0, 2000000000), 1f, 0f, 2000000000f);
            w.AddNumberRow(L("generation", "世代"),
                () => actor.data.generation, v => actor.data.generation = Mathf.Clamp((int)v, 1, 2000000000), 1f, 1f, 2000000000f);

        }

        // ---------------------------------------------------------------
        // ステータス補正（全65件）・特徴（強制）
        // ---------------------------------------------------------------
        public static void BuildUnitStats(IEditorUi w, Actor actor)
        {
            if (!Valid(actor))
            {
                NoUnit(w);
                return;
            }
            w.AddHeader(L("stats_delta", "ステータス補正")
                + ": " + actor.getName());
            TraitPages.BuildStatDeltas(w,
                id => StatPatch.GetDelta(actor, id),
                (id, v) => StatPatch.SetDelta(actor, id, v),
                asset => !asset.used_only_for_civs);
        }

        public static void BuildUnitTraits(IEditorUi w, Actor actor)
        {
            if (!Valid(actor))
            {
                NoUnit(w);
                return;
            }
            w.AddHeader(L("traits_forced", "特徴（強制）")
                + ": " + actor.getName());
            if (actor.traits.Count > 0)
            {
                w.AddButton(L("clear_traits", "特徴をすべて外す")
                    + " (" + actor.traits.Count + ")", () =>
                {
                    foreach (ActorTrait trait
                        in new List<ActorTrait>(actor.traits))
                    {
                        actor.removeTrait(trait);
                    }
                    Refresh(actor);
                    w.Rebuild();
                });
            }
            TraitPages.BuildTraitTiles(w, AssetManager.traits.list,
                trait => actor.traits.Contains(trait),
                (trait, on) =>
                {
                    if (on)
                    {
                        // 対立・strong_mind・traits_to_remove を迂回して
                        // 直接入れる（副作用は本体 addTrait と同じ順序）
                        if (actor.traits.Add(trait))
                        {
                            try
                            {
                                trait.action_on_augmentation_add
                                    ?.Invoke(actor, trait);
                            }
                            catch (Exception)
                            {
                            }
                            actor.setStatsDirty();
                            actor.clearTraitCache();
                        }
                    }
                    else
                    {
                        actor.removeTrait(trait);
                    }
                    Refresh(actor);
                });
        }

        // ---------------------------------------------------------------
        // 外見・好物（性別・好物・頭・表現型）
        // ---------------------------------------------------------------
        public static void BuildAppearance(IEditorUi w, Actor actor)
        {
            if (!Valid(actor))
            {
                NoUnit(w);
                return;
            }
            w.AddHeader(L("appearance", "外見・好物") + ": " + actor.getName());

            w.AddHeader(L("sex", "性別"));
            w.AddSplitButtons(
                new[]
                {
                    L("sex_male_short", "男性"),
                    L("sex_female_short", "女性"),
                    L("sex_none_short", "なし")
                },
                new Action[]
                {
                    () => SetSex(w, actor, ActorSex.Male),
                    () => SetSex(w, actor, ActorSex.Female),
                    () => SetSex(w, actor, ActorSex.None)
                },
                new[]
                {
                    actor.data.sex == ActorSex.Male,
                    actor.data.sex == ActorSex.Female,
                    actor.data.sex == ActorSex.None
                },
                new[]
                {
                    OfficialUi.PathSprite("ui/icons/IconMale"),
                    OfficialUi.PathSprite("ui/icons/IconFemale"),
                    null
                });

            // 好物: 資源アイコン6列グリッド＋なし。生ID手入力は廃止する。
            // 未登録IDが入っていると favorite_food_asset が null になり
            // 本体表示（UnitWindow / UnitBarsElement）が落ちるため、
            // 選択肢は実在する資源だけに閉じる。既存の不正IDは
            // ここで選び直すか「なし」で直せるよう現在値として出す。
            string favoriteId = actor.data.favorite_food ?? "";
            ResourceAsset favorite = string.IsNullOrEmpty(favoriteId)
                ? null : AssetManager.resources.get(favoriteId);
            w.AddHeader(L("favorite_food", "好物") + ": "
                + (favorite != null
                    ? AssetName(favorite.getTranslatedName(), favorite.id)
                    : string.IsNullOrEmpty(favoriteId)
                        ? L("none", "なし")
                        : favoriteId + " " + L("favorite_food_unknown", "（不明な資源）")));
            w.AddButton(L("favorite_food_none", "好物: なし"), () =>
            {
                if (Valid(actor))
                {
                    actor.data.favorite_food = "";
                }
                w.Rebuild();
            });
            w.BeginTileGrid(6);
            foreach (ResourceAsset resource in SortedResources())
            {
                ResourceAsset captured = resource;
                bool selected = captured.id == favoriteId;
                w.AddIconTile(captured.getTranslatedName(),
                    OfficialUi.SafeSprite(() => captured.getSpriteIcon()),
                    OfficialUi.IconColor(selected, true),
                    OfficialUi.FrameColor(selected, false, false),
                    // tip は tip_name がキーでなければそのまま出す。
                    // tip_description はキー扱いで未登録だと LogError になる
                    OfficialUi.ShowTooltip("tip", () => new TooltipData
                    {
                        tip_name = AssetName(
                            captured.getTranslatedName(), captured.id)
                    }),
                    () =>
                    {
                        if (Valid(actor))
                        {
                            actor.data.favorite_food = captured.id;
                        }
                        w.Rebuild();
                    });
            }
            w.EndTileGrid();

            w.AddHeader(L("head_phenotype", "頭・表現型"));
            // 表現型シェードは PhenotypeAsset.colors[4] の添字で有効範囲は
            // 0〜3（本体 getRandomPhenotypeShade も 0〜3）。範囲外だと
            // DynamicColorPixelTool.loadPhenotype が colors[shade] で
            // IndexOutOfRange になる。インデックスは 1〜登録数で、未知の
            // 値は default_asset に落ちるが、意味のある範囲に閉じる。
            // 既に範囲外の値が入っているユニットは、開いた時点で直す。
            int phenotypeMax = AssetManager.phenotype_library != null
                ? AssetManager.phenotype_library.list.Count : 0;
            bool repaired = false;
            int clampedShade = Mathf.Clamp(actor.data.phenotype_shade, 0, 3);
            if (clampedShade != actor.data.phenotype_shade)
            {
                actor.data.phenotype_shade = clampedShade;
                repaired = true;
            }
            int clampedIndex = Mathf.Clamp(
                actor.data.phenotype_index, 0, phenotypeMax);
            if (clampedIndex != actor.data.phenotype_index)
            {
                actor.data.phenotype_index = clampedIndex;
                repaired = true;
            }
            // 頭は -1（再抽選）か 0 以上。-2 以下は heads[head] で落ちる。
            // 上限超えは本体 checkHeadID が 0 に戻す。
            if (actor.data.head < -1)
            {
                actor.data.head = -1;
                repaired = true;
            }
            if (repaired)
            {
                RefreshAppearance(actor);
            }
            w.AddNumberRow(L("head", "頭スプライト（-1で再抽選）"),
                () => actor.data.head,
                v =>
                {
                    actor.data.head = Mathf.Max(-1, (int)v);
                    RefreshAppearance(actor);
                }, 1f, -1f, 999f);
            w.AddNumberRow(L("phenotype_index", "表現型インデックス"),
                () => actor.data.phenotype_index,
                v =>
                {
                    actor.data.phenotype_index = Mathf.Clamp(
                        (int)v, 0, phenotypeMax);
                    // インデックス変更時もシェードを有効範囲に保つ
                    actor.data.phenotype_shade = Mathf.Clamp(
                        actor.data.phenotype_shade, 0, 3);
                    RefreshAppearance(actor);
                }, 1f, 0f, phenotypeMax);
            w.AddNumberRow(L("phenotype_shade", "表現型シェード（0〜3）"),
                () => actor.data.phenotype_shade,
                v =>
                {
                    actor.data.phenotype_shade = Mathf.Clamp((int)v, 0, 3);
                    RefreshAppearance(actor);
                }, 1f, 0f, 3f);
            w.AddButton(L("reroll_phenotype", "表現型を再抽選"), () =>
            {
                if (Valid(actor) && actor.hasSubspecies())
                {
                    actor.generatePhenotypeAndShade();
                    RefreshAppearance(actor);
                    w.Rebuild();
                }
            });
        }

        private static void SetSex(IEditorUi w, Actor actor, ActorSex sex)
        {
            if (!Valid(actor))
            {
                return;
            }
            actor.data.sex = sex;
            RefreshAppearance(actor);
            Refresh(actor);
            w.Rebuild();
        }

        // ---------------------------------------------------------------
        // ステータス補正デルタ（全65件、検索対応）
        // ---------------------------------------------------------------

        private static string StatName(BaseStatAsset asset)
        {
            string key = asset.getLocaleID();
            string name = null;
            if (!string.IsNullOrEmpty(key) && LocalizedTextManager.stringExists(key))
            {
                name = LocalizedTextManager.getText(key);
            }
            return AssetName(name, asset.id);
        }

        // ---------------------------------------------------------------
        // 装備
        // ---------------------------------------------------------------
        private static readonly EquipmentType[] SlotOrder =
        {
            EquipmentType.Weapon, EquipmentType.Helmet, EquipmentType.Armor,
            EquipmentType.Boots, EquipmentType.Ring, EquipmentType.Amulet
        };

        // 全スロット走査用。canUseItems 等のホットパスで毎回
        // Enum.GetValues を割り当てないようキャッシュする（BUG-09）。
        // 表示順の SlotOrder と違い、本体にスロットが増えても追随する。
        internal static readonly EquipmentType[] AllEquipmentTypes =
            (EquipmentType[])Enum.GetValues(typeof(EquipmentType));

        /// <summary>
        /// ロード復元中はスロット付け外しごとの SyncEquipMarker を抑止する
        /// 深度カウンタ。途中状態（一部スロットだけ空）でマーカーを
        /// 上書きせず、全スロット復元後に1回だけ同期する（BUG-09）。
        /// 並行ジョブ側の同期を止めないようスレッドごとに分ける。
        /// </summary>
        [ThreadStatic]
        internal static int SuppressEquipSyncDepth;

        internal static bool HasAnyEquipment(Actor actor)
        {
            if (actor == null || actor.equipment == null)
            {
                return false;
            }
            foreach (EquipmentType type in AllEquipmentTypes)
            {
                if (actor.equipment.getSlot(type).getItem() != null)
                {
                    return true;
                }
            }
            return false;
        }

        private static string SlotName(EquipmentType type)
        {
            switch (type)
            {
                case EquipmentType.Weapon: return L("slot_weapon", "武器");
                case EquipmentType.Helmet: return L("slot_helmet", "ヘルム");
                case EquipmentType.Armor: return L("slot_armor", "防具");
                case EquipmentType.Boots: return L("slot_boots", "ブーツ");
                case EquipmentType.Ring: return L("slot_ring", "リング");
                case EquipmentType.Amulet: return L("slot_amulet", "アミュレット");
                default: return type.ToString();
            }
        }

        internal static string ItemName(Item item)
        {
            if (item == null)
            {
                return L("empty", "（空）");
            }
            EquipmentAsset asset = item.getAsset();
            string name;
            try
            {
                name = item.getName();
            }
            catch (Exception)
            {
                name = null;
            }
            return AssetName(name, asset != null ? asset.id : "?");
        }

        private static ActorEquipment EnsureEquipment(Actor actor)
        {
            // 装備不可種族（use_items=false）は equipment が null。
            // 生成してしまえばスロット実体は使え、効果は canUseItems パッチで維持する。
            if (actor.equipment == null)
            {
                actor.equipment = new ActorEquipment();
            }
            return actor.equipment;
        }

        // 空スロットのシルエット用公式アイテム（全て実在確認済み）
        private static string SlotSilhouetteId(EquipmentType type)
        {
            switch (type)
            {
                case EquipmentType.Weapon: return "sword_iron";
                case EquipmentType.Helmet: return "helmet_iron";
                case EquipmentType.Armor: return "armor_iron";
                case EquipmentType.Boots: return "boots_iron";
                case EquipmentType.Ring: return "ring_silver";
                case EquipmentType.Amulet: return "amulet_silver";
                default: return null;
            }
        }

        // 装備詳細・修飾子: 公式装備画面と同じマスター・ディテール型。
        // 上段6スロット横並びで選び、下段で選択中1スロットだけを操作する。
        // 通常の正規スロット着脱は公式「装備」タブ＋強制トグル側にあるため、
        // ここは耐久・修飾子・スロット不一致付与の受け皿に絞る。
        public static void BuildEquipment(IEditorUi w, Actor actor)
        {
            if (!Valid(actor))
            {
                NoUnit(w);
                return;
            }
            w.AddHeader(L("equipment_forced", "装備詳細・修飾子")
                + ": " + actor.getName());
            ActorEquipment equipment = EnsureEquipment(actor);
            EquipmentType selectedType;
            if (!_selectedEquipSlot.TryGetValue(actor.data.id, out selectedType)
                || Array.IndexOf(SlotOrder, selectedType) < 0)
            {
                selectedType = EquipmentType.Weapon;
            }

            w.BeginTileGrid(6);
            foreach (EquipmentType type in SlotOrder)
            {
                EquipmentType capturedType = type;
                Item slotItem = equipment.getSlot(type).getItem();
                EquipmentAsset itemAsset = slotItem != null
                    ? slotItem.getAsset() : null;
                bool isSelected = type == selectedType;
                Sprite icon;
                Color iconColor;
                if (itemAsset != null)
                {
                    icon = OfficialUi.SafeSprite(() => itemAsset.getSprite());
                    iconColor = OfficialUi.IconColor(isSelected, true);
                }
                else
                {
                    // 空スロットは公式アイテムの暗色シルエットで示す
                    string silhouetteId = SlotSilhouetteId(type);
                    EquipmentAsset silhouette = silhouetteId != null
                        ? AssetManager.items.get(silhouetteId) : null;
                    icon = silhouette != null
                        ? OfficialUi.SafeSprite(() => silhouette.getSprite())
                        : null;
                    iconColor = new Color(0.35f, 0.35f, 0.35f, 0.8f);
                }
                w.AddIconTile(SlotName(type), icon, iconColor,
                    OfficialUi.FrameColor(isSelected, false, false),
                    itemAsset != null
                        ? OfficialUi.ShowTooltip("equipment_in_editor",
                            () => new TooltipData
                            {
                                item_asset = itemAsset,
                                is_editor_augmentation_button = true
                            })
                        : Tip(SlotName(capturedType) + ": "
                            + L("empty", "（空）")),
                    () =>
                    {
                        _selectedEquipSlot[actor.data.id] = capturedType;
                        w.Rebuild();
                    });
            }
            w.EndTileGrid();

            Item item = equipment.getSlot(selectedType).getItem();
            int modCount = item != null && item.data != null
                && item.data.modifiers != null
                ? item.data.modifiers.Count : 0;
            w.AddHeader(SlotName(selectedType) + ": " + ItemName(item)
                + (item != null && item.isCursed()
                    ? " " + L("cursed", "呪い") : "")
                + (item != null && item.isEternal()
                    ? " " + L("eternal", "不滅") : ""));
            EquipmentType targetType = selectedType;
            w.AddButton(L("equip_choose", "このスロットの装備を選ぶ"), () =>
            {
                _equipTargetSlot = targetType;
                w.ShowPage("unit_equipment_list", actor);
            }, !actor.asset.use_items
                ? Tip(L("equipment_forced_note",
                    "装備不可種族ですが無理やり装備できます（効果・保存も維持されます）。"))
                : null);
            if (item == null)
            {
                return;
            }
            Item capturedItem = item;
            w.AddNumberRow(L("durability", "耐久"),
                () => capturedItem.getDurabilityCurrent(),
                v =>
                {
                    capturedItem.data.durability = (int)v;
                    Refresh(actor);
                }, 10f, 0f, 100000f);
            w.AddButton(L("edit_mods", "修飾子を編集")
                + " (" + modCount + ")", () =>
            {
                _modTargetItemId = capturedItem.data.id;
                w.ShowPage("unit_equipment_mods", actor);
            });
            // 呪い装備も takeAwayItem 直接呼び出しで外せる
            // （canChangeSlot は UI 判定のみ）
            w.AddSplitButtons(
                new[]
                {
                    L("unequip", "外す"),
                    L("destroy_item", "破棄")
                },
                new Action[]
                {
                    () => { ForceUnequip(actor, targetType, false); w.Rebuild(); },
                    () => { ForceUnequip(actor, targetType, true); w.Rebuild(); }
                });
        }

        // 付与リスト専用ページ（全装備。内部用・未解放・種族制限も含む）
        public static void BuildEquipmentList(IEditorUi w, Actor actor)
        {
            if (!Valid(actor))
            {
                NoUnit(w);
                return;
            }
            // 一覧は「選択したスロットへ付ける」専用。通常の本来スロット
            // 着脱は公式「装備」タブ側にあるため入口を増やさない
            w.AddHeader(L("equip_list", "装備一覧から付与")
                + (_equipTargetSlot.HasValue
                    ? " → " + SlotName(_equipTargetSlot.Value) : "")
                + ": " + actor.getName());
            w.AddSearchRow(s => w.Rebuild());
            var assets = new List<EquipmentAsset>();
            bool tooMany = false;
            foreach (EquipmentAsset asset in AssetManager.items.list)
            {
                string name = AssetName(SafeTranslatedName(asset), asset.id);
                if (!w.MatchesSearch(name, asset.id))
                {
                    continue;
                }
                if (assets.Count >= 300)
                {
                    tooMany = true;
                    break;
                }
                assets.Add(asset);
            }
            Func<EquipmentAsset, bool> isEquipped = asset =>
            {
                if (actor.equipment == null)
                {
                    return false;
                }
                foreach (EquipmentType type in SlotOrder)
                {
                    Item equippedItem = actor.equipment.getSlot(type).getItem();
                    if (equippedItem != null
                        && equippedItem.getAsset() == asset)
                    {
                        return true;
                    }
                }
                return false;
            };
            // 公式 item_groups カテゴリ分割＋公式 EquipmentButton。
            // スロット名はツールチップ側で分かるためラベルには入れない
            CategoryTiles.AddGrouped(w, assets,
                asset => asset.getGroup(), isEquipped,
                (asset, _) =>
                {
                    EquipmentAsset captured = asset;
                    bool equipped = isEquipped(captured);
                    w.AddIconTile(
                        AssetName(SafeTranslatedName(captured), captured.id),
                        OfficialUi.SafeSprite(() => captured.getSprite()),
                        OfficialUi.IconColor(equipped,
                            OfficialUi.NaturallyAvailable(captured)),
                        OfficialUi.FrameColor(equipped,
                            !OfficialUi.NaturallyAvailable(captured),
                            !LockUnlock.NaturalCanBeGiven(captured)),
                        OfficialUi.ShowTooltip("equipment_in_editor",
                            () => new TooltipData
                            {
                                item_asset = captured,
                                is_editor_augmentation_button = true
                            }),
                        () =>
                        {
                            ForceEquipNew(actor, captured, _equipTargetSlot);
                            w.Rebuild();
                        },
                        asset: captured,
                        badgeColor: !LockUnlock.NaturalCanBeGiven(captured)
                            ? (Color?)EditorRowButton.FrameWarning
                            : !OfficialUi.NaturallyAvailable(captured)
                                ? (Color?)Color.black : null);
                });
            if (tooMany)
            {
                w.AddLabel(L("too_many", "件数が多いため一部のみ表示。検索で絞り込んでください。"));
            }
        }

        // 修飾子系統のアイコン。BaseStatAsset.icon は本体で未設定のため、
        // 本体ソースに実在する ui/Icons のパスを系統ごとに割り当てる。
        private static Sprite ModGroupIcon(string modType)
        {
            string path;
            switch (modType)
            {
                case "power": path = "ui/Icons/iconDamage"; break;
                case "truth": path = "ui/Icons/iconDiplomacy"; break;
                case "protection": path = "ui/Icons/iconArmor"; break;
                case "speed": path = "ui/Icons/iconSpeed"; break;
                case "finesse": path = "ui/Icons/iconAttackReload"; break;
                case "health": path = "ui/Icons/iconHealth"; break;
                case "balance": path = "ui/Icons/iconCrit"; break;
                case "mastery": path = "ui/Icons/iconWarfare"; break;
                case "knowledge": path = "ui/Icons/iconKnowledge"; break;
                case "sharpness": path = "ui/Icons/iconCrystalSword"; break;
                case "flame": return StatusIcon("burning");
                case "ice": return StatusIcon("frozen");
                case "stun": return StatusIcon("stunned");
                case "slowness": return StatusIcon("slowness");
                case "poison": return StatusIcon("poisoned");
                case "cursed": return StatusIcon("cursed");
                case "eternal":
                    ActorTrait immortal = AssetManager.traits != null
                        ? AssetManager.traits.get("immortal") : null;
                    return immortal != null
                        ? OfficialUi.PathSprite(immortal.path_icon) : null;
                case "divine_rune":
                    ActorTrait scar = AssetManager.traits != null
                        ? AssetManager.traits.get("scar_of_divinity") : null;
                    return scar != null
                        ? OfficialUi.PathSprite(scar.path_icon)
                        : OfficialUi.PathSprite("ui/Icons/iconDivineLight");
                case "normal":
                    EquipmentAsset wood = AssetManager.items.get("sword_wood");
                    return wood != null
                        ? OfficialUi.SafeSprite(() => wood.getSprite()) : null;
                default: return null;
            }
            return OfficialUi.PathSprite(path);
        }

        private static Sprite StatusIcon(string statusId)
        {
            StatusAsset status = AssetManager.status != null
                ? AssetManager.status.get(statusId) : null;
            return status != null
                ? OfficialUi.SafeSprite(() => status.getSprite()) : null;
        }

        private static string ModGroupName(List<ItemModAsset> mods)
        {
            string name = SafeTranslatedName(mods[0]);
            return string.IsNullOrEmpty(name)
                ? (mods[0].mod_type ?? mods[0].id) : name;
        }

        // 修飾子編集専用ページ。
        // ステータス10系統（ランク1〜5）は系統アイコン＋ランクボタン行、
        // 特殊9種（normal含む）は固有アイコン付きトグル行。
        // 「+」ランク画像タイルは全系統同じ見た目になるため使わない。
        public static void BuildEquipmentMods(IEditorUi w, Actor actor)
        {
            if (!Valid(actor))
            {
                NoUnit(w);
                return;
            }
            Item modTarget = FindEquippedItem(actor, _modTargetItemId);
            BuildItemMods(w, modTarget, actor);
        }

        /// <summary>
        /// アイテム直接指定の修飾子編集（装備中・倉庫・アイテム詳細で共用）。
        /// actor は装備者の再計算用で、無ければ null 可。
        /// </summary>
        internal static void BuildItemMods(IEditorUi w, Item modTarget,
            Actor actor)
        {
            if (modTarget == null)
            {
                w.AddHeader(L("modifiers", "修飾子"));
                w.AddLabel(L("empty", "（空）"));
                return;
            }
            w.AddHeader(L("modifiers", "修飾子") + ": " + ItemName(modTarget));
            // 同一 mod_type の重複・mod_can_be_given=false・未解放も
            // 無理やり付けられる。説明ラベルは置かない。
            Func<string> attachedSummary = () =>
            {
                var attached = new List<string>();
                if (modTarget.data != null && modTarget.data.modifiers != null)
                {
                    foreach (string modId in modTarget.data.modifiers)
                    {
                        ItemModAsset attachedMod =
                            AssetManager.items_modifiers.get(modId);
                        attached.Add(attachedMod != null
                            ? ModName(attachedMod)
                                + new string('+', attachedMod.mod_rank)
                            : modId);
                    }
                }
                return L("mods_attached", "付与中") + " (" + attached.Count
                    + "): " + (attached.Count > 0
                        ? string.Join(", ", attached)
                        : L("none", "なし"));
            };
            UnityEngine.UI.Text attachedLabel = w.AddLabel(attachedSummary());
            Action refreshAttached = () =>
            {
                if (attachedLabel != null)
                {
                    attachedLabel.text = attachedSummary();
                }
            };
            if (modTarget.data != null && modTarget.data.modifiers != null
                && modTarget.data.modifiers.Count > 0)
            {
                w.AddButton(L("clear_mods", "修飾子をすべて外す"), () =>
                {
                    foreach (ItemModAsset mod in AssetManager.items_modifiers.list)
                    {
                        ForceItemMod(actor, modTarget, mod, false);
                    }
                    w.Rebuild();
                });
            }
            w.AddSearchRow(s => w.Rebuild());

            // mod_type ごとにまとめる（ライブラリ登録順を維持）
            var groups = new List<KeyValuePair<string, List<ItemModAsset>>>();
            var groupIndex = new Dictionary<string, int>();
            foreach (ItemModAsset mod in AssetManager.items_modifiers.list)
            {
                string type = mod.mod_type ?? mod.id;
                if (!groupIndex.TryGetValue(type, out int index))
                {
                    index = groups.Count;
                    groupIndex[type] = index;
                    groups.Add(new KeyValuePair<string, List<ItemModAsset>>(
                        type, new List<ItemModAsset>()));
                }
                groups[index].Value.Add(mod);
            }
            foreach (var group in groups)
            {
                group.Value.Sort((a, b) => a.mod_rank.CompareTo(b.mod_rank));
            }
            Func<KeyValuePair<string, List<ItemModAsset>>, bool> groupMatches =
                group =>
                {
                    if (w.MatchesSearch(ModGroupName(group.Value), group.Key))
                    {
                        return true;
                    }
                    foreach (ItemModAsset mod in group.Value)
                    {
                        if (w.MatchesSearch(ModName(mod), mod.id))
                        {
                            return true;
                        }
                    }
                    return false;
                };

            var rankGroups = groups.FindAll(
                g => g.Value.Count > 1 && groupMatches(g));
            var specialGroups = groups.FindAll(
                g => g.Value.Count == 1 && groupMatches(g));

            if (rankGroups.Count > 0)
            {
                w.AddHeader(L("mods_stat", "ステータス強化"));
                foreach (var group in rankGroups)
                {
                    List<ItemModAsset> mods = group.Value;
                    string type = group.Key;
                    int maxRank = mods[mods.Count - 1].mod_rank;
                    Func<int, ItemModAsset> byRank = rank =>
                        mods.Find(m => m.mod_rank == rank);
                    w.AddRankRow(ModGroupName(mods), ModGroupIcon(type),
                        Tip(ModGroupName(mods) + " (" + type + ")"),
                        maxRank,
                        rank =>
                        {
                            ItemModAsset mod = byRank(rank);
                            return mod != null && modTarget.hasMod(mod.id);
                        },
                        rank =>
                        {
                            ItemModAsset mod = byRank(rank);
                            if (mod != null)
                            {
                                ForceItemMod(actor, modTarget, mod,
                                    !modTarget.hasMod(mod.id));
                                // 再構築するとランク行の枠同期先が
                                // 破棄されるため、要約だけ更新する
                                refreshAttached();
                            }
                        },
                        rank =>
                        {
                            ItemModAsset mod = byRank(rank);
                            return mod != null
                                ? Tip(ModName(mod)
                                    + new string('+', mod.mod_rank)
                                    + ModStatSummary(mod))
                                : null;
                        });
                }
            }

            if (specialGroups.Count > 0)
            {
                w.AddHeader(L("mods_special", "特殊修飾子"));
                foreach (var group in specialGroups)
                {
                    ItemModAsset captured = group.Value[0];
                    string type = group.Key;
                    w.AddIconToggleRow(ModName(captured),
                        ModGroupIcon(type),
                        OfficialUi.IconColor(
                            modTarget.hasMod(captured.id),
                            OfficialUi.NaturallyAvailable(captured)),
                        OfficialUi.FrameColor(
                            modTarget.hasMod(captured.id),
                            !OfficialUi.NaturallyAvailable(captured),
                            !captured.mod_can_be_given),
                        Tip(ModName(captured)
                            + ModStatSummary(captured)),
                        () => modTarget.hasMod(captured.id),
                        v =>
                        {
                            ForceItemMod(actor, modTarget, captured, v);
                            refreshAttached();
                        },
                        () => OfficialUi.IconColor(
                            modTarget.hasMod(captured.id),
                            OfficialUi.NaturallyAvailable(captured)),
                        () => OfficialUi.FrameColor(
                            modTarget.hasMod(captured.id),
                            !OfficialUi.NaturallyAvailable(captured),
                            !captured.mod_can_be_given));
                }
            }
        }

        /// <summary>
        /// 修飾子の実際の加算値を「\nステータス名 +値」形式で返す。
        /// %表示・視覚倍率は BaseStatAsset の指定に従う。
        /// </summary>
        internal static string ModStatSummary(ItemModAsset mod)
        {
            if (mod == null || mod.base_stats == null)
            {
                return "";
            }
            var lines = new List<string>();
            foreach (BaseStatsContainer entry in mod.base_stats.getList())
            {
                if (entry == null || entry.value == 0f)
                {
                    continue;
                }
                BaseStatAsset asset =
                    AssetManager.base_stats_library.get(entry.id);
                string name = asset != null ? StatName(asset) : entry.id;
                float shown = entry.value;
                if (asset != null)
                {
                    shown *= asset.tooltip_multiply_for_visual_number;
                    if (asset.show_as_percents)
                    {
                        shown *= 100f;
                    }
                }
                lines.Add(name + " " + (shown > 0f ? "+" : "")
                    + Fmt(shown)
                    + (asset != null && asset.show_as_percents ? "%" : ""));
            }
            return lines.Count > 0
                ? "\n" + string.Join("\n", lines) : "";
        }

        private static Item FindEquippedItem(Actor actor, long itemId)
        {
            if (!Valid(actor) || actor.equipment == null || itemId < 0)
            {
                return null;
            }
            foreach (EquipmentType type in SlotOrder)
            {
                Item item = actor.equipment.getSlot(type).getItem();
                if (item != null && item.data.id == itemId)
                {
                    return item;
                }
            }
            return null;
        }

        /// <summary>
        /// 装備を生成して指定スロットへ強制装備する。
        /// スロット不一致（例: ヘルムを武器スロットへ）も slot.setItem 直接呼び出しで可能。
        /// ただしロード時は ActorEquipment.load が本来のスロットへ振り分けるため、
        /// 配置をマーカーに残してロード後パッチで復元する。
        /// 既存装備は外れて所有者なしになる（本体仕様どおり定期削除対象）。
        /// </summary>
        internal static void ForceEquipNew(Actor actor, EquipmentAsset asset, EquipmentType? targetSlot)
        {
            if (!Valid(actor) || asset == null)
            {
                return;
            }
            Item item = World.world.items.generateItem(asset, actor.kingdom, actor.getName(), 1, actor, 0, true);
            if (item == null)
            {
                return;
            }
            ActorEquipment equipment = EnsureEquipment(actor);
            EquipmentType slotType = targetSlot ?? asset.equipment_type;
            equipment.getSlot(slotType).setItem(item, actor);
            SyncEquipMarker(actor, true);
            Refresh(actor);
        }

        internal static void ForceUnequip(Actor actor, EquipmentType slotType, bool destroy)
        {
            if (!Valid(actor) || actor.equipment == null)
            {
                return;
            }
            ActorEquipmentSlot slot = actor.equipment.getSlot(slotType);
            Item item = slot.getItem();
            if (item == null)
            {
                return;
            }
            slot.takeAwayItem();
            if (destroy)
            {
                // 不滅・お気に入りでも明示削除する
                try
                {
                    World.world.items.removeObject(item);
                }
                catch (Exception)
                {
                    item.setShouldBeRemoved();
                }
            }
            SyncEquipMarker(actor, true);
            Refresh(actor);
        }

        /// <summary>
        /// 修飾子の強制付け外し。addMod の失敗条件は既所持と同一 mod_type のみ。
        /// 迂回は data.modifiers への直接追加（保存形式そのものなので維持される）。
        /// 付け外し後は calculateValues で価値・品質・合計ステータス・
        /// 攻撃アクションのキャッシュを合わせる。calculateValues は
        /// 耐久を最大へ戻してしまうため、現在耐久を退避して戻す。
        /// 未登録の修飾子IDが混ざっている場合は本体の再計算が落ちる
        /// （mergeStatsWithItem が null の action を引く）ため、
        /// その場合だけキャッシュ再計算を諦める。
        /// </summary>
        internal static void ForceItemMod(Actor actor, Item item, ItemModAsset mod, bool on)
        {
            if (item == null || item.data == null || mod == null)
            {
                return;
            }
            // data.modifiers は readonly な ListPool（null にはならない）
            bool changed;
            if (on)
            {
                changed = !item.hasMod(mod.id);
                if (changed)
                {
                    item.data.modifiers.Add(mod.id);
                }
            }
            else
            {
                changed = false;
                while (item.data.modifiers.Remove(mod.id))
                {
                    changed = true;
                }
            }
            if (!changed)
            {
                return;
            }
            bool allKnown = item.getAsset() != null;
            if (allKnown)
            {
                foreach (string modId in item.data.modifiers)
                {
                    if (AssetManager.items_modifiers.get(modId) == null)
                    {
                        allKnown = false;
                        break;
                    }
                }
            }
            if (allKnown)
            {
                int durability = item.data.durability;
                try
                {
                    item.calculateValues();
                }
                finally
                {
                    item.data.durability = durability;
                }
            }
            World.world.items.setDirty();
            if (Valid(actor))
            {
                Refresh(actor);
            }
        }

        // 装備配置マーカー（itemId:Slot;...）。ロード復元用
        internal static void SyncEquipMarker(Actor actor, bool forceCreate)
        {
            if (SuppressEquipSyncDepth > 0)
            {
                // ロード復元の途中状態では書かない。復元完了後に
                // ActorLoadEquipmentPatch が1回だけ同期する
                return;
            }
            if (actor == null || actor.data == null || actor.equipment == null)
            {
                return;
            }
            string existing;
            actor.data.get(EquipSlotsKey, out existing);
            if (!forceCreate && string.IsNullOrEmpty(existing))
            {
                // 通常装備のセーブを汚さない。不一致・装備不可種族のときだけ作る
                bool needs = !actor.asset.use_items;
                if (!needs)
                {
                    foreach (EquipmentType type in SlotOrder)
                    {
                        Item item = actor.equipment.getSlot(type).getItem();
                        if (item != null && item.getAsset() != null
                            && item.getAsset().equipment_type != type)
                        {
                            needs = true;
                            break;
                        }
                    }
                }
                if (!needs)
                {
                    return;
                }
            }
            List<string> entries = new List<string>();
            foreach (EquipmentType type in SlotOrder)
            {
                Item item = actor.equipment.getSlot(type).getItem();
                if (item != null)
                {
                    entries.Add(item.data.id + ":" + type);
                }
            }
            if (entries.Count == 0)
            {
                actor.data.removeString(EquipSlotsKey);
            }
            else
            {
                actor.data.set(EquipSlotsKey, string.Join(";", entries.ToArray()));
            }
        }

        internal static Dictionary<long, EquipmentType> ReadEquipMarker(Actor actor)
        {
            Dictionary<long, EquipmentType> result = new Dictionary<long, EquipmentType>();
            if (actor == null || actor.data == null)
            {
                return result;
            }
            string marker;
            actor.data.get(EquipSlotsKey, out marker);
            if (string.IsNullOrEmpty(marker))
            {
                return result;
            }
            foreach (string entry in marker.Split(';'))
            {
                string[] parts = entry.Split(':');
                long id;
                EquipmentType type;
                // Enum.TryParse は数値文字列（"999" 等）も通すため、
                // 実在するスロット種別かどうかまで確認する
                if (parts.Length == 2 && long.TryParse(parts[0], out id)
                    && Enum.TryParse(parts[1], out type)
                    && Enum.IsDefined(typeof(EquipmentType), type))
                {
                    result[id] = type;
                }
            }
            return result;
        }

        // ---------------------------------------------------------------
        // インベントリ（資源。都市在庫と同型: 6列アイコングリッドで選び、
        // 選択中1件の数値行で即反映＋空にする）
        // ---------------------------------------------------------------
        public static void BuildInventory(IEditorUi w, Actor actor)
        {
            if (!Valid(actor))
            {
                NoUnit(w);
                return;
            }
            // 本体では inventory=null は正常状態（ActorData の DefaultValue(null)、
            // takeFromInventory の remove() も空で null を返す）で、ActorBag の
            // 拡張メソッドの大半は null 安全。ただし getResources() は null で
            // 落ち、takeAllResources() は代入なし add() のため null だと略奪分が
            // 消える。編集対象だけここで実体化して正規化しておく。
            if (actor.data.inventory == null)
            {
                actor.data.inventory = new ActorBag();
            }
            w.AddHeader(L("inventory", "インベントリ") + ": " + actor.getName());
            List<ResourceAsset> resources = SortedResources();
            if (resources.Count == 0)
            {
                w.AddLabel(L("no_candidates", "候補がありません"));
                return;
            }
            string selectedId;
            _selectedInventory.TryGetValue(actor.data.id, out selectedId);
            ResourceAsset selected = resources.Find(r => r.id == selectedId)
                ?? resources[0];
            w.BeginTileGrid(6);
            foreach (ResourceAsset resource in resources)
            {
                ResourceAsset captured = resource;
                bool isSelected = captured == selected;
                w.AddIconTile(captured.getTranslatedName(),
                    // ResourceAsset.path_icon は "ui/Icons/" 前置が要る
                    // （getSpriteIcon がその形）
                    OfficialUi.SafeSprite(() => captured.getSpriteIcon()),
                    OfficialUi.IconColor(isSelected, true),
                    OfficialUi.FrameColor(isSelected, false, false),
                    // city_resource は選択中都市の数量を表示するため使わない。
                    // tip_description はキー扱いで未登録だと LogError に
                    // なるため、名前＋所持量を tip_name へそのまま入れる
                    OfficialUi.ShowTooltip("tip", () => new TooltipData
                    {
                        tip_name = AssetName(
                                captured.getTranslatedName(), captured.id)
                            + ": " + actor.inventory.getResource(captured.id)
                    }),
                    () =>
                    {
                        _selectedInventory[actor.data.id] = captured.id;
                        w.Rebuild();
                    });
            }
            w.EndTileGrid();
            ResourceAsset sel = selected;
            w.AddIconNumberRow(
                AssetName(sel.getTranslatedName(), sel.id),
                OfficialUi.SafeSprite(() => sel.getSpriteIcon()),
                OfficialUi.ShowTooltip("tip", () => new TooltipData
                {
                    tip_name = AssetName(sel.getTranslatedName(), sel.id)
                        + ": " + actor.inventory.getResource(sel.id)
                }),
                () => actor.inventory.getResource(sel.id),
                v => SetInventoryAmount(actor, sel.id,
                    Mathf.Max(0, (int)v)),
                10f, 0f, 100000f);
            w.AddButton(L("clear_inventory", "インベントリを空にする"), () =>
            {
                if (Valid(actor) && actor.inventory != null)
                {
                    // empty() で中身だけ消す。data.inventory=null にすると
                    // getResources() 経路（ツールチップ等）で落ち得るため戻さない
                    actor.inventory.empty();
                }
                w.Rebuild();
            });
        }

        private static void SetInventoryAmount(Actor actor, string resourceId, int amount)
        {
            if (!Valid(actor))
            {
                return;
            }
            if (actor.data.inventory == null)
            {
                actor.data.inventory = new ActorBag();
            }
            int current = actor.inventory.getResource(resourceId);
            if (amount > current)
            {
                actor.addToInventory(resourceId, amount - current);
            }
            else if (amount < current)
            {
                actor.takeFromInventory(resourceId, current - amount);
            }
        }

        // ---------------------------------------------------------------
        // 所属・職業・仕事
        // ---------------------------------------------------------------
        public static void BuildAffiliation(IEditorUi w, Actor actor)
        {
            if (!Valid(actor))
            {
                NoUnit(w);
                return;
            }
            w.AddHeader(L("affiliation_section", "所属")
                + ": " + actor.getName());

            // 所属（候補一覧は種類ごとの専用ページで開く。
            // 変換条件を無視して直接変更できる）
            AddAffiliationButton(w, actor, "city", L("city", "都市"), actor.city);
            AddAffiliationButton(w, actor, "kingdom", L("kingdom", "王国"), actor.kingdom);
            AddAffiliationButton(w, actor, "culture", L("culture", "文化"), actor.culture);
            AddAffiliationButton(w, actor, "language", L("language", "言語"), actor.language);
            AddAffiliationButton(w, actor, "religion", L("religion", "宗教"), actor.religion);
            AddAffiliationButton(w, actor, "clan", L("clan", "派閥"), actor.clan);
            AddAffiliationButton(w, actor, "subspecies", L("subspecies", "亜種"), actor.subspecies);
            AddAffiliationButton(w, actor, "family", L("family", "家族"), actor.family);
            AddAffiliationButton(w, actor, "army", L("army", "軍団"), actor.army);

            // 所属先の特徴は公式エディタ＋強制トグルへ集約したため置かない
        }

        // 職業・仕事（所属とは別ページ。長い注記はツールチップへ）
        public static void BuildProfession(IEditorUi w, Actor actor)
        {
            if (!Valid(actor))
            {
                NoUnit(w);
                return;
            }
            w.AddHeader(L("profession_job", "職業・仕事")
                + ": " + actor.getName());

            // 職業（条件無視＋固定マーカーで維持。
            // 本体の自動変更で剥がされない）
            bool professionFixed = HasMarker(actor, ForcedProfessionKey);
            w.AddHeader(L("profession", "職業") + ": "
                + ProfessionName(actor.getProfession())
                + (professionFixed
                    ? " " + L("fixed_mark", "（固定中）") : ""));
            UnitProfession profession = actor.getProfession();
            // なし だけ公式アイコンが無いので通常ボタン
            w.AddButton(L("profession_nothing", "職業: なし"),
                () => { SetProfessionForced(actor, UnitProfession.Nothing); w.Rebuild(); });
            AddRoleButton(w, L("profession_unit", "職業: 一般市民"),
                ProfessionIconPath(UnitProfession.Unit),
                profession == UnitProfession.Unit, null,
                () => { SetProfessionForced(actor, UnitProfession.Unit); w.Rebuild(); });
            AddRoleButton(w, L("become_warrior", "戦士にする"),
                ProfessionIconPath(UnitProfession.Warrior),
                profession == UnitProfession.Warrior,
                Tip(L("become_warrior_tip",
                    "上限・性別制限を無視して戦士にします")),
                () => { BecomeWarrior(actor); w.Rebuild(); });
            AddRoleButton(w, L("stop_warrior", "戦士をやめる"),
                ProfessionIconPath(UnitProfession.Warrior),
                false, null,
                () => { StopWarrior(actor); w.Rebuild(); });
            AddRoleButton(w, L("become_king", "王にする"),
                ProfessionIconPath(UnitProfession.King),
                actor.isKing(),
                Tip(L("become_king_tip", "所属王国の王にします")),
                () => { BecomeKing(actor); w.Rebuild(); });
            AddRoleButton(w, L("become_leader", "領主にする"),
                ProfessionIconPath(UnitProfession.Leader),
                actor.isCityLeader(),
                Tip(L("become_leader_tip", "所属都市の領主にします")),
                () => { BecomeLeader(actor); w.Rebuild(); });
            AddRoleButton(w, L("become_chief", "派閥長にする"),
                "ui/Icons/iconClan",
                actor.hasClan() && actor.clan.getChief() == actor,
                Tip(L("become_chief_tip", "所属派閥の派閥長にします")),
                () => { if (actor.hasClan()) actor.clan.setChief(actor); w.Rebuild(); });
            AddRoleButton(w, L("become_captain", "軍団長にする"),
                "ui/Icons/iconCaptain",
                actor.hasArmy() && actor.army.getCaptain() == actor,
                null,
                () => { if (actor.hasArmy()) actor.army.setCaptain(actor); w.Rebuild(); });
            w.AddToggleRow(L("fix_profession", "職業を固定"),
                () => HasMarker(actor, ForcedProfessionKey),
                v =>
                {
                    if (v)
                    {
                        actor.data.set(ForcedProfessionKey,
                            actor.getProfession().ToString());
                    }
                    else
                    {
                        actor.data.removeString(ForcedProfessionKey);
                    }
                    w.Rebuild();
                });

            // 仕事（市民仕事。条件無視＋固定マーカーで再割り当てを防ぐ）
            bool jobFixed = HasMarker(actor, ForcedJobKey);
            w.AddHeader(L("citizen_job", "仕事") + ": " + JobName(actor.citizen_job)
                + (jobFixed ? " " + L("fixed_mark", "（固定中）") : ""));
            // 現在の仕事の公式アイコン（CitizenJobAsset.path_icon）を付ける。
            // 仕事一覧ページの各タイルにも同じ path_icon が付いている
            AddRoleButton(w, L("citizen_job_list", "仕事を選ぶ"),
                actor.citizen_job != null ? actor.citizen_job.path_icon : null,
                actor.citizen_job != null,
                Tip(L("citizen_job_list_tip",
                    "選んだ仕事に固定します（再割り当て防止）")),
                () => w.ShowPage("unit_jobs", actor));
            w.AddToggleRow(L("fix_job", "仕事を固定"),
                () => HasMarker(actor, ForcedJobKey),
                v =>
                {
                    if (v)
                    {
                        if (actor.citizen_job != null)
                        {
                            actor.data.set(ForcedJobKey,
                                actor.citizen_job.id);
                        }
                    }
                    else
                    {
                        actor.data.removeString(ForcedJobKey);
                        actor.endJob();
                    }
                    w.Rebuild();
                });
        }

        private static bool HasMarker(Actor actor, string key)
        {
            string marker;
            actor.data.get(key, out marker);
            return !string.IsNullOrEmpty(marker);
        }

        // ボタン用ツールチップ（tip_name にそのまま出す。
        // tip_description はキー扱いで未登録だと LogError になるため使わない）
        private static Action<GameObject> Tip(string text)
        {
            return OfficialUi.ShowTooltip("tip", () => new TooltipData
            {
                tip_name = text
            });
        }

        private static void AddAffiliationButton<T>(IEditorUi w, Actor actor,
            string key, string title, T current) where T : NanoObject
        {
            string currentName = current != null ? current.name : L("none", "なし");
            w.AddButton(title + ": " + currentName,
                () => w.ShowPage("unit_pick:" + key, actor));
        }

        // 所属先候補の専用ページ（種類ごと）
        public static void BuildAffiliationPick(IEditorUi w, Actor actor, string key)
        {
            if (!Valid(actor))
            {
                NoUnit(w);
                return;
            }
            switch (key)
            {
                case "city":
                    AddAffiliationPick(w, actor, L("city", "都市"),
                        actor.city, World.world.cities.list,
                        city => { CleanupRoles(actor, city != null ? city.kingdom : null); actor.joinCity(city); AfterAffiliation(w, actor); },
                        () => { CleanupRoles(actor, actor.kingdom); actor.joinCity(null); AfterAffiliation(w, actor); });
                    break;
                case "kingdom":
                    AddAffiliationPick(w, actor, L("kingdom", "王国"),
                        actor.kingdom, World.world.kingdoms.list,
                        kingdom => { CleanupRoles(actor, kingdom); actor.joinKingdom(kingdom); AfterAffiliation(w, actor); },
                        () => { CleanupRoles(actor, null); actor.setDefaultKingdom(); AfterAffiliation(w, actor); });
                    break;
                case "culture":
                    AddAffiliationPick(w, actor, L("culture", "文化"),
                        actor.culture, World.world.cultures.list,
                        culture => { actor.setCulture(culture); AfterAffiliation(w, actor); },
                        () => { actor.setCulture(null); AfterAffiliation(w, actor); });
                    break;
                case "language":
                    AddAffiliationPick(w, actor, L("language", "言語"),
                        actor.language, World.world.languages.list,
                        language => { actor.joinLanguage(language); AfterAffiliation(w, actor); },
                        () => { actor.joinLanguage(null); AfterAffiliation(w, actor); });
                    break;
                case "religion":
                    AddAffiliationPick(w, actor, L("religion", "宗教"),
                        actor.religion, World.world.religions.list,
                        religion => { actor.setReligion(religion); AfterAffiliation(w, actor); },
                        () => { actor.setReligion(null); AfterAffiliation(w, actor); });
                    break;
                case "clan":
                    AddAffiliationPick(w, actor, L("clan", "派閥"),
                        actor.clan, World.world.clans.list,
                        clan => { if (actor.hasClan() && actor.clan != clan) actor.clan.tryForgetChief(actor); actor.setClan(clan); AfterAffiliation(w, actor); },
                        () => { if (actor.hasClan()) actor.clan.tryForgetChief(actor); actor.setClan(null); AfterAffiliation(w, actor); });
                    break;
                case "subspecies":
                    AddAffiliationPick(w, actor, L("subspecies", "亜種"),
                        actor.subspecies, World.world.subspecies.list,
                        sub => { actor.setSubspecies(sub); actor.clearGraphicsFully(); AfterAffiliation(w, actor); },
                        () => { actor.setSubspecies(null); actor.clearGraphicsFully(); AfterAffiliation(w, actor); });
                    break;
                case "family":
                    AddAffiliationPick(w, actor, L("family", "家族"),
                        actor.family, World.world.families.list,
                        family => { actor.setFamily(family); AfterAffiliation(w, actor); },
                        () => { actor.setFamily(null); AfterAffiliation(w, actor); });
                    break;
                case "army":
                    AddAffiliationPick(w, actor, L("army", "軍団"),
                        actor.army, World.world.armies.list,
                        army => { CleanupCaptain(actor, army); actor.setArmy(army); AfterAffiliation(w, actor); },
                        () => { CleanupCaptain(actor, null); actor.removeFromArmy(); AfterAffiliation(w, actor); });
                    break;
                default:
                    w.AddLabel(key);
                    break;
            }
        }

        // 仕事選択の専用ページ
        public static void BuildJobs(IEditorUi w, Actor actor)
        {
            if (!Valid(actor))
            {
                NoUnit(w);
                return;
            }
            w.AddHeader(L("citizen_job", "仕事") + ": " + JobName(actor.citizen_job)
                + " / " + actor.getName());
            w.AddSearchRow(s => w.Rebuild());
            w.BeginTileGrid();
            foreach (CitizenJobAsset job in AssetManager.citizen_job_library.list)
            {
                if (!w.MatchesSearch(JobName(job), job.id))
                {
                    continue;
                }
                CitizenJobAsset captured = job;
                bool currentJob = actor.citizen_job == captured;
                w.AddIconTile(JobName(captured),
                    OfficialUi.PathSprite(captured.path_icon),
                    OfficialUi.IconColor(currentJob, true),
                    OfficialUi.FrameColor(currentJob, false, false),
                    // 以前は "normal" に tip_name=job.id を渡しており、
                    // 未登録キーとして LogError（missing text）になっていた。
                    // tip はキーでなければそのまま表示するので翻訳名＋IDを渡す
                    OfficialUi.ShowTooltip("tip", () => new TooltipData
                    {
                        tip_name = JobName(captured)
                    }),
                    () =>
                    {
                        actor.data.set(ForcedJobKey, captured.id);
                        actor.setCitizenJob(captured);
                        w.Rebuild();
                    });
            }
            w.EndTileGrid();
            w.AddButton(L("unfix_job", "仕事の固定を解除"), () =>
            {
                actor.data.removeString(ForcedJobKey);
                actor.endJob();
                w.Rebuild();
            });
        }

        // 王国が変わる場合に旧王国の king 参照を残さない
        private static void CleanupRoles(Actor actor, Kingdom newKingdom)
        {
            if (actor.hasKingdom() && actor.kingdom != newKingdom && actor.isKing())
            {
                actor.kingdom.kingLeftEvent();
            }
        }

        private static void CleanupCaptain(Actor actor, Army newArmy)
        {
            if (actor.hasArmy() && actor.army != newArmy && actor.army.getCaptain() == actor)
            {
                actor.army.setCaptain(null);
            }
        }

        private static void AfterAffiliation(IEditorUi w, Actor actor)
        {
            // 都市・王国・亜種などの付け替えは仕事選択の文脈が変わるため、
            // 現在の AI 仕事を手放して選び直させる
            ResetAiJob(actor);
            Refresh(actor);
            w.Rebuild();
        }

        private static string MetaKindOf(NanoObject item)
        {
            switch (item)
            {
                case Kingdom _: return "kingdom";
                case City _: return "city";
                case Culture _: return "culture";
                case Religion _: return "religion";
                case Clan _: return "clan";
                case Language _: return "language";
                case Subspecies _: return "subspecies";
                case Army _: return "army";
                case Family _: return "family";
                default: return null;
            }
        }

        private static void AddAffiliationPick<T>(IEditorUi w, Actor actor,
            string title, T current, List<T> candidates,
            Action<T> assign, Action leave) where T : NanoObject
        {
            string currentName = current != null ? current.name : L("none", "なし");
            w.AddHeader(title + ": " + currentName + " / " + actor.getName());
            w.AddSearchRow(s => w.Rebuild());
            w.AddButton(L("leave", "離脱する") + " (" + title + ")", leave);
            // MetaPages.PickList と同じ方式: 初期60件＋「さらに表示」で
            // 60件ずつ広げる。検索文字列が変わったら初期値へ戻す。
            string limitKey = "unit_pick:" + title;
            int limit = PickLimit(w, limitKey);
            var filtered = new List<T>();
            foreach (T candidate in candidates)
            {
                if (candidate == null || !candidate.isAlive())
                {
                    continue;
                }
                // 名前だけでなく公式行に同時表示される関連名
                // （都市の所属王国・派閥の派閥長等）でも絞り込める
                if (w.MatchesSearch(
                        OfficialMetaListPicker.SearchLabel(candidate),
                        candidate.id.ToString()))
                {
                    filtered.Add(candidate);
                }
            }
            int shown = 0;
            foreach (T candidate in filtered)
            {
                if (shown >= limit)
                {
                    break;
                }
                string name = candidate.name ?? "";
                T captured = candidate;
                // 公式一覧の行（アイコン・名前・ステータス同時表示）。
                // 取れない場合はテキスト行へ戻す。
                string kind = MetaKindOf(captured);
                if (kind == null || !w.AddOfficialMetaRow(kind, captured,
                        candidate == current, () => assign(captured)))
                {
                    w.AddButton((candidate == current ? "● " : "") + name,
                        () => assign(captured));
                }
                shown++;
            }
            int remaining = filtered.Count - shown;
            if (remaining > 0)
            {
                w.AddButton(string.Format(
                    Loc.Get("alleditor_meta_show_more",
                        "さらに表示（他 {0} 件）"), remaining),
                    () =>
                    {
                        _pickLimits[limitKey] = limit + 60;
                        w.Rebuild();
                    });
            }
        }

        private static readonly Dictionary<string, int> _pickLimits =
            new Dictionary<string, int>();
        private static readonly Dictionary<string, string> _pickLimitSearch =
            new Dictionary<string, string>();

        private static int PickLimit(IEditorUi w, string key)
        {
            string search = w.SearchText ?? "";
            string lastSearch;
            if (!_pickLimitSearch.TryGetValue(key, out lastSearch)
                || lastSearch != search)
            {
                _pickLimitSearch[key] = search;
                _pickLimits.Remove(key);
            }
            int limit;
            return _pickLimits.TryGetValue(key, out limit) ? limit : 60;
        }

        // 職業固定マーカー付き設定。本体の setProfession 呼び出しはパッチで遮断する。
        // 入れ子（自前設定の内側で本体が再度呼ぶ等）でも外側の解除で
        // 素通りが切れないよう bool ではなく深度カウンタにし、
        // 並行ジョブへ漏れないようスレッドごとに分ける。
        [ThreadStatic]
        internal static int BypassProfessionLockDepth;

        internal static void SetProfessionForced(Actor actor, UnitProfession profession)
        {
            if (!Valid(actor))
            {
                return;
            }
            actor.data.set(ForcedProfessionKey, profession.ToString());
            BypassProfessionLockDepth++;
            try
            {
                actor.setProfession(profession);
            }
            finally
            {
                BypassProfessionLockDepth--;
            }
            ResetAiJob(actor);
            Refresh(actor);
        }

        private static void BecomeWarrior(Actor actor)
        {
            if (!Valid(actor))
            {
                return;
            }
            EnsureEquipment(actor); // makeWarrior が equipment.weapon を参照するため
            if (actor.hasCity() && actor.getProfession() != UnitProfession.Warrior)
            {
                // canBeWarrior の上限・食料・性別チェックを通さず直接戦士化
                BypassProfessionLockDepth++;
                try
                {
                    actor.city.makeWarrior(actor);
                }
                finally
                {
                    BypassProfessionLockDepth--;
                }
                actor.data.set(ForcedProfessionKey, UnitProfession.Warrior.ToString());
            }
            else
            {
                SetProfessionForced(actor, UnitProfession.Warrior);
            }
            ResetAiJob(actor);
            Refresh(actor);
        }

        private static void StopWarrior(Actor actor)
        {
            if (!Valid(actor))
            {
                return;
            }
            actor.data.removeString(ForcedProfessionKey);
            BypassProfessionLockDepth++;
            try
            {
                actor.stopBeingWarrior();
            }
            finally
            {
                BypassProfessionLockDepth--;
            }
            ResetAiJob(actor);
            Refresh(actor);
        }

        private static void BecomeKing(Actor actor)
        {
            if (!Valid(actor))
            {
                return;
            }
            if (actor.hasKingdom() && actor.isKingdomCiv())
            {
                Actor oldKing = actor.kingdom.king;
                actor.data.set(ForcedProfessionKey, UnitProfession.King.ToString());
                BypassProfessionLockDepth++;
                try
                {
                    actor.kingdom.setKing(actor);
                }
                finally
                {
                    BypassProfessionLockDepth--;
                }
                if (oldKing != null && oldKing != actor && !oldKing.isRekt()
                    && oldKing.getProfession() == UnitProfession.King)
                {
                    // 前王の職業だけ市民へ戻す（固定マーカー持ちはパッチで守られる）
                    oldKing.setProfession(UnitProfession.Unit);
                }
            }
            else
            {
                SetProfessionForced(actor, UnitProfession.King);
            }
            Refresh(actor);
        }

        private static void BecomeLeader(Actor actor)
        {
            if (!Valid(actor))
            {
                return;
            }
            if (actor.hasCity())
            {
                actor.data.set(ForcedProfessionKey, UnitProfession.Leader.ToString());
                BypassProfessionLockDepth++;
                try
                {
                    if (actor.kingdom != null && actor.kingdom.king == actor)
                    {
                        // setLeader は「王は領主になれない」条件で弾くため直接書く
                        actor.city.leader = actor;
                        actor.city.data.leaderID = actor.data.id;
                        actor.city.data.last_leader_id = actor.data.id;
                        actor.setProfession(UnitProfession.Leader);
                    }
                    else
                    {
                        actor.city.setLeader(actor, true);
                    }
                }
                finally
                {
                    BypassProfessionLockDepth--;
                }
            }
            else
            {
                SetProfessionForced(actor, UnitProfession.Leader);
            }
            Refresh(actor);
        }

        // メタ特徴の強制マーカー維持（ロード復元パッチ用）。
        // 付け外し自体は公式エディタ＋強制トグル側で行う。
        internal static HashSet<TTrait> GetMetaTraits<TData, TTrait>(
            MetaObjectWithTraits<TData, TTrait> owner)
            where TData : MetaObjectData where TTrait : BaseTrait<TTrait>
        {
            FieldInfo field = AccessTools.Field(
                typeof(MetaObjectWithTraits<TData, TTrait>), "_traits");
            return field != null ? field.GetValue(owner) as HashSet<TTrait> : null;
        }

        internal static void UpdateForcedTraitMarker(BaseSystemData data, string traitId, bool add)
        {
            string marker;
            data.get(ForcedTraitsKey, out marker);
            HashSet<string> ids = new HashSet<string>();
            if (!string.IsNullOrEmpty(marker))
            {
                foreach (string id in marker.Split(','))
                {
                    if (id.Length > 0)
                    {
                        ids.Add(id);
                    }
                }
            }
            if (add)
            {
                ids.Add(traitId);
            }
            else
            {
                ids.Remove(traitId);
            }
            if (ids.Count == 0)
            {
                data.removeString(ForcedTraitsKey);
            }
            else
            {
                data.set(ForcedTraitsKey, string.Join(",", new List<string>(ids).ToArray()));
            }
        }

        /// <summary>
        /// ロード後に、対立チェックで落とされた強制特徴を復元する。
        /// saved_traits に残っているものだけ対象（ゲーム内で外れたものは復活させない）。
        /// </summary>
        internal static void RestoreForcedMetaTraits<TData, TTrait>(
            MetaObjectWithTraits<TData, TTrait> owner, AssetLibrary<TTrait> library)
            where TData : MetaObjectData where TTrait : BaseTrait<TTrait>
        {
            try
            {
                if (owner == null || owner.data == null)
                {
                    return;
                }
                string marker;
                owner.data.get(ForcedTraitsKey, out marker);
                if (string.IsNullOrEmpty(marker))
                {
                    return;
                }
                PropertyInfo savedProp = AccessTools.Property(owner.GetType(), "saved_traits");
                List<string> saved = savedProp != null
                    ? savedProp.GetValue(owner, null) as List<string> : null;
                HashSet<TTrait> traits = GetMetaTraits(owner);
                if (traits == null)
                {
                    return;
                }
                bool changed = false;
                foreach (string id in marker.Split(','))
                {
                    if (id.Length == 0 || (saved != null && !saved.Contains(id)))
                    {
                        continue;
                    }
                    TTrait trait = library.get(id);
                    if (trait != null && traits.Add(trait))
                    {
                        changed = true;
                    }
                }
                if (changed)
                {
                    owner.forceRecalcBaseStats();
                }
            }
            catch (Exception)
            {
            }
        }

        // ---------------------------------------------------------------
        // 亜種（基本・保護＋累計統計。特徴・出生特徴・遺伝子は
        // 公式エディタ＋上部の強制編集トグルへ集約）
        // ---------------------------------------------------------------
        public static void BuildSubspecies(IEditorUi w, Subspecies sub)
        {
            if (!ValidSub(sub))
            {
                w.AddHeader(L("subspecies", "亜種"));
                w.AddLabel(L("no_subspecies", "亜種が選択されていません。"));
                return;
            }
            w.AddHeader(L("subspecies", "亜種") + ": " + sub.name);
            // 鉛筆タブ内で亜種のなんでも編集できるカテゴリ一覧
            // （公式エディタ＋強制トグル経路も従来どおり残る）
            w.AddButton(L("sub_basic", "基本・色・保護"),
                () => w.ShowPage("subspecies_basic", sub));
            w.AddButton(L("stats_delta", "ステータス補正"),
                () => w.ShowPage("subspecies_deltas", sub));
            w.AddButton(L("traits_forced", "特徴（強制）"),
                () => w.ShowPage("subspecies_traits", sub));
            w.AddButton(L("birth_traits_forced", "出生特徴（強制）"),
                () => w.ShowPage("subspecies_birth_traits", sub));
            w.AddButton(L("genes", "遺伝子・染色体"),
                () => w.ShowPage("subspecies_genes", sub));
            w.AddButton(MetaPages.CategoryLabel("subspecies", "stats"),
                () => w.ShowPage("subspecies_stats", sub));
        }

        public static void BuildSubspeciesBasic(IEditorUi w, Subspecies sub)
        {
            if (!ValidSub(sub))
            {
                w.AddHeader(L("subspecies", "亜種"));
                w.AddLabel(L("no_subspecies", "亜種が選択されていません。"));
                return;
            }
            w.AddHeader(L("sub_basic", "基本・色・保護")
                + ": " + sub.name);
            w.AddTextRow(L("name", "名前"),
                () => sub.name,
                v =>
                {
                    string name = (v ?? "").Trim();
                    if (name.Length == 0)
                    {
                        return;
                    }
                    sub.data.custom_name = true;
                    sub.setName(name);
                    w.Rebuild();
                });
            // 色（公式カスタマイズと同じライブラリ。updateColor が
            // キャッシュを落とすため data 直接書きはしない）
            var colors = AssetManager.subspecies_colors_library.list;
            if (colors != null && colors.Count > 0)
            {
                w.AddNumberRow(L("color_id", "色"),
                    () => sub.data.color_id,
                    v =>
                    {
                        int index = Mathf.Clamp((int)v, 0,
                            colors.Count - 1);
                        sub.updateColor(colors[index]);
                        w.Rebuild();
                    }, 1f, 0f, colors.Count - 1);
            }
            int bannerMax = 11;
            try
            {
                bannerMax = AssetManager.subspecies_banners_library
                    .getCurrentAsset().backgrounds.Count - 1;
            }
            catch (Exception)
            {
            }
            w.AddNumberRow(L("banner_background", "バナー背景"),
                () => sub.data.banner_background_id,
                v => sub.data.banner_background_id =
                    Mathf.Clamp((int)v, 0, Math.Max(0, bannerMax)),
                1f, 0f, Math.Max(0, bannerMax));
            // skin_id は本体 cacheSkins が male/female/warrior の各配列を
            // 直接添字参照するため、最小の配列長-1 が上限。範囲外だと
            // IndexOutOfRange になる。既に範囲外の値が入っている亜種は、
            // 表現型と同じく開いた時点で直す。取得失敗時は 0 のみ許可。
            int skinMax = 0;
            try
            {
                ActorAsset actorAsset = sub.getActorAsset();
                if (actorAsset != null)
                {
                    int male = actorAsset.skin_citizen_male != null
                        ? actorAsset.skin_citizen_male.Length : 0;
                    int female = actorAsset.skin_citizen_female != null
                        ? actorAsset.skin_citizen_female.Length : 0;
                    int warrior = actorAsset.skin_warrior != null
                        ? actorAsset.skin_warrior.Length : 0;
                    skinMax = Math.Max(0,
                        Math.Min(male, Math.Min(female, warrior)) - 1);
                }
            }
            catch (Exception)
            {
            }
            int clampedSkin = Mathf.Clamp(sub.data.skin_id, 0, skinMax);
            if (clampedSkin != sub.data.skin_id)
            {
                sub.data.skin_id = clampedSkin;
            }
            w.AddNumberRow(L("skin_id", "スキン"),
                () => sub.data.skin_id,
                v => sub.data.skin_id = Mathf.Clamp((int)v, 0, skinMax),
                1f, 0f, skinMax);
            w.AddNumberRow(L("generation", "世代"),
                () => sub.data.generation,
                v => sub.data.generation = Mathf.Clamp((int)v, 1, 2000000000), 1f, 1f, 2000000000f);
            w.AddNumberRow(L("mutation_count", "変異数"),
                () => sub.data.mutation,
                v => sub.data.mutation = Mathf.Clamp((int)v, 0, 2000000000), 1f, 0f, 2000000000f);
            // 名声・年齢・削除防止（MetaPages の共通部品。
            // 削除防止は MetaKeepAlivePatch が亜種にも効く）
            MetaPages.BuildBasic(w, sub);
        }

        public static void BuildSubspeciesStats(IEditorUi w, Subspecies sub)
        {
            if (!ValidSub(sub))
            {
                w.AddHeader(L("subspecies", "亜種"));
                w.AddLabel(L("no_subspecies", "亜種が選択されていません。"));
                return;
            }
            // 累計統計（見出し込み）
            MetaPages.BuildStatsCommon(w, sub);
        }

        public static void BuildSubspeciesDeltas(IEditorUi w, Subspecies sub)
        {
            if (!ValidSub(sub))
            {
                w.AddHeader(L("subspecies", "亜種"));
                w.AddLabel(L("no_subspecies", "亜種が選択されていません。"));
                return;
            }
            w.AddHeader(L("stats_delta", "ステータス補正")
                + ": " + sub.name);
            // base（所属ユニットへマージ）と meta（亜種側の読み手のみ）
            // を分ける。meta 側は読み手のある項目だけ有効表示にする
            w.AddHeader(L("sub_delta_base", "基本ステータス補正"));
            TraitPages.BuildStatDeltas(w,
                id => StatPatch.GetSubDelta(sub, id, false),
                (id, v) => StatPatch.SetSubDelta(sub, id, false, v),
                asset => !asset.used_only_for_civs);
            w.AddHeader(L("sub_delta_meta", "メタ補正"));
            TraitPages.BuildStatDeltas(w,
                id => StatPatch.GetSubDelta(sub, id, true),
                (id, v) => StatPatch.SetSubDelta(sub, id, true, v),
                asset => SubMetaEffective.Contains(asset.id));
        }

        // meta 側 base_stats_meta に読み手がある項目（本体ソース確認済み）
        private static readonly HashSet<string> SubMetaEffective =
            new HashSet<string>
            {
                "mutation", "maturation", "limit_population",
                "age_adult", "age_breeding", "max_nutrition",
                "construction_speed",
            };

        public static void BuildSubspeciesTraits(IEditorUi w, Subspecies sub)
        {
            if (!ValidSub(sub))
            {
                w.AddHeader(L("subspecies", "亜種"));
                w.AddLabel(L("no_subspecies", "亜種が選択されていません。"));
                return;
            }
            w.AddHeader(L("traits_forced", "特徴（強制）")
                + ": " + sub.name);
            TraitPages.BuildTraitTiles(w,
                AssetManager.subspecies_traits.list,
                trait => sub.hasTrait(trait),
                (trait, on) =>
                {
                    if (on)
                    {
                        MetaPages.ForceAddTrait(sub, trait);
                    }
                    else
                    {
                        MetaPages.ForceRemoveTrait(sub, trait);
                    }
                });
        }

        public static void BuildSubspeciesBirthTraits(IEditorUi w,
            Subspecies sub)
        {
            if (!ValidSub(sub))
            {
                w.AddHeader(L("subspecies", "亜種"));
                w.AddLabel(L("no_subspecies", "亜種が選択されていません。"));
                return;
            }
            w.AddHeader(L("birth_traits_forced", "出生特徴（強制）")
                + ": " + sub.name);
            var birth = sub.getActorBirthTraits();
            TraitPages.BuildTraitTiles(w, AssetManager.traits.list,
                trait => birth != null && birth.hasTrait(trait),
                (trait, on) =>
                {
                    if (birth == null)
                    {
                        return;
                    }
                    if (on)
                    {
                        // 対立・traits_to_remove を迂回して直接入れる
                        var set = MetaPages.GetTraitSet(birth)
                            as HashSet<ActorTrait>;
                        if (set != null)
                        {
                            set.Add(trait);
                        }
                        else
                        {
                            birth.addTrait(trait);
                        }
                    }
                    else
                    {
                        birth.removeTrait(trait);
                    }
                });
        }

        // 遺伝子・染色体（鉛筆内）。座タイル選択→遺伝子候補・座種別変換
        private static int _geneChromIndex;
        private static int _geneLocusIndex;

        public static void BuildSubspeciesGenes(IEditorUi w, Subspecies sub)
        {
            if (!ValidSub(sub))
            {
                w.AddHeader(L("subspecies", "亜種"));
                w.AddLabel(L("no_subspecies", "亜種が選択されていません。"));
                return;
            }
            w.AddHeader(L("genes", "遺伝子・染色体") + ": " + sub.name);
            var chromosomes = sub.nucleus.chromosomes;
            // 染色体の追加・削除と再計算は先頭に置く。グリッドの下に
            // あると、座数を増やすたびに下へ移動して連打できない。
            w.AddSplitButtons(
                new[]
                {
                    L("chromosome_add", "染色体 +"),
                    L("chromosome_remove", "染色体 -"),
                },
                new Action[]
                {
                    () =>
                    {
                        chromosomes.Add(new Chromosome(
                            NearestChromosomeType(18), true));
                        GenesChanged(sub);
                        w.Rebuild();
                    },
                    () =>
                    {
                        if (chromosomes.Count > 1)
                        {
                            chromosomes.RemoveAt(chromosomes.Count - 1);
                            GenesChanged(sub);
                            w.Rebuild();
                        }
                    },
                });
            w.AddButton(L("genes_recalc", "強制再計算"), () =>
            {
                foreach (Chromosome chrom in chromosomes)
                {
                    chrom.setDirty();
                    chrom.recalculate();
                }
                GenesChanged(sub);
                w.Rebuild();
            });
            for (int i = 0; i < chromosomes.Count; i++)
            {
                int index = i;
                Chromosome chrom = chromosomes[i];
                w.AddHeader(L("chromosome", "染色体") + " " + (index + 1)
                    + " (" + chrom.genes.Count + ")");
                // 座数変更はグリッドの上。増やすとグリッドが下方向へ
                // 伸びるため、下にあると操作UI自体が下へ逃げてしまう。
                w.AddNumberRow(L("loci_count", "座数"),
                    () => chrom.genes.Count,
                    v =>
                    {
                        ResizeChromosome(sub, chrom, index, (int)v);
                        w.Rebuild();
                    }, LociPerRow, MinLoci, MaxLoci);
                w.BeginTileGrid(6);
                for (int locus = 0; locus < chrom.genes.Count; locus++)
                {
                    int capturedLocus = locus;
                    GeneAsset gene = chrom.genes[locus];
                    LocusType type = chrom.getLocusType(locus);
                    w.AddIconTile(
                        gene != null ? TraitPages.TraitName(gene) : "?",
                        gene != null
                            ? OfficialUi.SafeSprite(() => gene.getSprite())
                            : null,
                        type == LocusType.Empty
                            ? new Color(1f, 1f, 1f, 0.45f) : Color.white,
                        type == LocusType.Amplifier
                            ? (Color?)EditorRowButton.FrameWarning
                            : type == LocusType.Empty
                                ? (Color?)Color.black : null,
                        OfficialUi.TraitTooltip(gene),
                        () =>
                        {
                            _geneChromIndex = index;
                            _geneLocusIndex = capturedLocus;
                            w.ShowPage("subspecies_gene_pick", sub);
                        },
                        asset: gene);
                }
                w.EndTileGrid();
            }
        }

        public static void BuildSubspeciesGenePick(IEditorUi w,
            Subspecies sub)
        {
            if (!ValidSub(sub))
            {
                w.AddHeader(L("subspecies", "亜種"));
                w.AddLabel(L("no_subspecies", "亜種が選択されていません。"));
                return;
            }
            var chromosomes = sub.nucleus.chromosomes;
            if (_geneChromIndex < 0
                || _geneChromIndex >= chromosomes.Count)
            {
                w.AddLabel(L("empty", "（空）"));
                return;
            }
            Chromosome chrom = chromosomes[_geneChromIndex];
            if (_geneLocusIndex < 0
                || _geneLocusIndex >= chrom.genes.Count)
            {
                w.AddLabel(L("empty", "（空）"));
                return;
            }
            int locus = _geneLocusIndex;
            GeneAsset current = chrom.genes[locus];
            w.AddHeader(L("genes", "遺伝子・染色体") + " "
                + (_geneChromIndex + 1) + "-" + (locus + 1) + ": "
                + (current != null ? TraitPages.TraitName(current) : "?"));
            LocusType type = chrom.getLocusType(locus);
            w.AddSplitButtons(
                new[]
                {
                    L("locus_standard", "通常座"),
                    L("locus_amplifier", "増幅座"),
                    L("locus_empty", "空虚座"),
                },
                new Action[]
                {
                    () => { SetLocusType(sub, chrom, locus,
                        LocusType.Standard); w.Rebuild(); },
                    () => { SetLocusType(sub, chrom, locus,
                        LocusType.Amplifier); w.Rebuild(); },
                    () => { SetLocusType(sub, chrom, locus,
                        LocusType.Empty); w.Rebuild(); },
                },
                new[]
                {
                    type == LocusType.Standard,
                    type == LocusType.Amplifier,
                    type == LocusType.Empty,
                });
            w.AddSearchRow(s => w.Rebuild());
            var genes = new List<GeneAsset>();
            foreach (GeneAsset gene in AssetManager.gene_library.list)
            {
                if (gene != null && w.MatchesSearch(
                    TraitPages.TraitName(gene), gene.id))
                {
                    genes.Add(gene);
                }
            }
            CategoryTiles.AddGrouped(w, genes,
                gene => gene.getGroup(),
                gene => gene == current,
                (gene, _) =>
                {
                    GeneAsset captured = gene;
                    w.AddIconTile(TraitPages.TraitName(captured),
                        OfficialUi.SafeSprite(() => captured.getSprite()),
                        OfficialUi.IconColor(captured == current,
                            OfficialUi.NaturallyAvailable(captured)),
                        OfficialUi.FrameColor(captured == current,
                            !OfficialUi.NaturallyAvailable(captured),
                            !LockUnlock.NaturalCanBeGiven(captured)),
                        OfficialUi.TraitTooltip(captured),
                        () =>
                        {
                            ForceSetGene(sub, chrom, locus, captured);
                            w.Rebuild();
                        },
                        asset: captured,
                        badgeColor: !LockUnlock.NaturalCanBeGiven(captured)
                            ? (Color?)EditorRowButton.FrameWarning
                            : !OfficialUi.NaturallyAvailable(captured)
                                ? (Color?)Color.black : null);
                });
        }

        /// <summary>
        /// 遺伝子の強制配置。setGene 自体に座種別・解放チェックは無い。
        /// 増幅座の遺伝子は再計算で通常どおり合算される（相乗も強制成立）。
        /// 空虚座の遺伝子は再計算で丸ごと無視されるため、置くときに
        /// 空虚座マーカーを外して通常座へ変換する（保存形式でも通常座になる）。
        /// </summary>
        internal static void ForceSetGene(Subspecies sub, Chromosome chrom, int locus, GeneAsset gene)
        {
            if (!ValidSub(sub) || chrom == null || gene == null
                || locus < 0 || locus >= chrom.genes.Count)
            {
                return;
            }
            if (chrom.isVoidLocus(locus) && !gene.is_empty)
            {
                SetLocusTypeRaw(chrom, locus, LocusType.Standard);
            }
            chrom.setGene(gene, locus);
            chrom.setDirty();
            chrom.recalculate();
            GenesChanged(sub);
        }

        internal static void SetLocusType(Subspecies sub, Chromosome chrom, int locus, LocusType type)
        {
            SetLocusTypeRaw(chrom, locus, type);
            if (type == LocusType.Empty
                && locus >= 0 && locus < chrom.genes.Count)
            {
                // 空虚座の中の遺伝子は再計算で無視されるだけなので、
                // そのまま残すと通常座へ戻したとき復活してしまう。
                // 空虚座化の時点で空遺伝子へ消す（注記にも明示済み）
                GeneAsset empty = AssetManager.gene_library.get("empty");
                if (empty != null)
                {
                    chrom.genes[locus] = empty;
                }
            }
            chrom.setDirty();
            chrom.recalculate();
            GenesChanged(sub);
        }

        // _loci_amplifiers / _loci_empty（private）への直接操作。
        // 保存時は super_loci / void_loci としてそのまま残る。
        private static readonly FieldInfo LociAmplifiersField =
            AccessTools.Field(typeof(Chromosome), "_loci_amplifiers");
        private static readonly FieldInfo LociEmptyField =
            AccessTools.Field(typeof(Chromosome), "_loci_empty");

        private static List<int> LociAmplifiers(Chromosome chrom)
        {
            return LociAmplifiersField != null
                ? LociAmplifiersField.GetValue(chrom) as List<int> : null;
        }

        private static List<int> LociEmpty(Chromosome chrom)
        {
            return LociEmptyField != null
                ? LociEmptyField.GetValue(chrom) as List<int> : null;
        }

        internal static void SetLocusTypeRaw(Chromosome chrom, int locus, LocusType type)
        {
            List<int> amplifiers = LociAmplifiers(chrom);
            List<int> voids = LociEmpty(chrom);
            if (amplifiers != null)
            {
                amplifiers.Remove(locus);
                if (type == LocusType.Amplifier)
                {
                    amplifiers.Add(locus);
                }
            }
            if (voids != null)
            {
                voids.Remove(locus);
                if (type == LocusType.Empty)
                {
                    voids.Add(locus);
                }
            }
        }

        // 染色体サイズの範囲。本体の格子は横6座固定（getIndexFrom は
        // x + y*6、isCoordinatesValid は x<6 / y<_columns）で、端数があると
        // getGeneAtDirectionFrom が範囲外インデックスを引くため6刻みに限る。
        internal const int MinLoci = 6;
        internal const int MaxLoci = 60;
        private const int LociPerRow = 6;

        private static readonly FieldInfo ChromosomeColumnsField =
            AccessTools.Field(typeof(Chromosome), "_columns");

        /// <summary>
        /// _columns（格子の行数）を実際の座数へ合わせる。本体は
        /// コンストラクタでタイプの amount_loci/6 として固定するため、
        /// 公式タイプと違う座数では相乗判定の境界がずれる。
        /// </summary>
        internal static void SyncChromosomeColumns(Chromosome chrom)
        {
            if (chrom == null || ChromosomeColumnsField == null)
            {
                return;
            }
            int rows = Math.Max(1, chrom.genes.Count / LociPerRow);
            ChromosomeColumnsField.SetValue(chrom, rows);
        }

        /// <summary>
        /// 染色体サイズ（座数）の変更。増やす分は空遺伝子の通常座、
        /// 減らす分は末尾から切り捨て、範囲外になった増幅座・空虚座の
        /// マーカーも落とす。タイプは最も近い公式タイプへ寄せる
        /// （公式座数ちょうどならそのタイプ。カウンタ表示と、MOD無しで
        /// 読み込んだ場合の _columns をできるだけ実座数に近づけるため）。
        /// 保存形式は loci の長さそのものなので、セーブ/ロードでも残る。
        /// 公式外の座数はロード時・複製時に SyncChromosomeColumns で補正する。
        /// </summary>
        internal static void ResizeChromosome(Subspecies sub, Chromosome chrom,
            int chromIndex, int loci)
        {
            if (!ValidSub(sub) || chrom == null)
            {
                return;
            }
            loci = Mathf.Clamp(
                Mathf.RoundToInt(loci / (float)LociPerRow) * LociPerRow,
                MinLoci, MaxLoci);
            if (loci == chrom.genes.Count)
            {
                SyncChromosomeColumns(chrom);
                return;
            }
            if (loci < chrom.genes.Count)
            {
                chrom.genes.RemoveRange(loci, chrom.genes.Count - loci);
                PruneLocusMarkers(chrom, loci);
            }
            else
            {
                GeneAsset empty = AssetManager.gene_library.get("empty");
                if (empty == null)
                {
                    return;
                }
                while (chrom.genes.Count < loci)
                {
                    chrom.genes.Add(empty);
                }
            }
            chrom.chromosome_type = NearestChromosomeType(loci);
            SyncChromosomeColumns(chrom);
            chrom.setDirty();
            chrom.recalculate();
            GenesChanged(sub);
        }

        private static string NearestChromosomeType(int loci)
        {
            string best = "chromosome_medium";
            int bestDiff = int.MaxValue;
            foreach (ChromosomeTypeAsset asset
                in AssetManager.chromosome_type_library.list)
            {
                int diff = Math.Abs(asset.amount_loci - loci);
                if (diff < bestDiff)
                {
                    bestDiff = diff;
                    best = asset.id;
                }
            }
            return best;
        }

        private static void PruneLocusMarkers(Chromosome chrom, int loci)
        {
            LociAmplifiers(chrom)?.RemoveAll(i => i < 0 || i >= loci);
            LociEmpty(chrom)?.RemoveAll(i => i < 0 || i >= loci);
        }

        /// <summary>
        /// Chromosome.load の保護。本体は未登録の遺伝子ID（外した
        /// MOD遺伝子等）を飛ばして genes へ入れないため、後ろの座が
        /// すべてずれ、_loci_amplifiers / _loci_empty のインデックスと
        /// 食い違う。未登録IDは empty へ置換して座数を保ち、
        /// 範囲外の座マーカーは落とす。戻り値は処理済みかどうか。
        /// </summary>
        internal static bool LoadChromosome(Chromosome chrom,
            ChromosomeData data)
        {
            if (chrom == null || data == null)
            {
                // 本体は null で落ちるため、ここで止める
                return true;
            }
            try
            {
                chrom.chromosome_type = data.chromosome_type;
                GeneAsset empty = AssetManager.gene_library.get("empty");
                if (data.loci != null)
                {
                    foreach (string id in data.loci)
                    {
                        GeneAsset gene = id != null
                            ? AssetManager.gene_library.get(id) : null;
                        if (gene == null)
                        {
                            gene = empty;
                        }
                        if (gene != null)
                        {
                            chrom.genes.Add(gene);
                        }
                    }
                }
                List<int> amplifiers = LociAmplifiers(chrom);
                List<int> voids = LociEmpty(chrom);
                if (amplifiers != null && data.super_loci != null)
                {
                    amplifiers.AddRange(data.super_loci);
                }
                if (voids != null && data.void_loci != null)
                {
                    voids.AddRange(data.void_loci);
                }
                PruneLocusMarkers(chrom, chrom.genes.Count);
                return true;
            }
            catch (Exception e)
            {
                // 途中まで入れた状態で本体 load を再実行すると
                // 座が二重になるため、部分結果のまま止める
                Debug.LogWarning(
                    "[AllEditor] Chromosome load guard failed: " + e);
                return true;
            }
        }

        internal static void GenesChanged(Subspecies sub)
        {
            // 本体 GeneEditor と同じく genesChangedEvent（所属ユニット全回復＋混乱）
            // は重いため、再計算のみ行う。所属ユニットは recalc 内で dirty 化される。
            sub.nucleus.setDirty();
            sub.forceRecalcBaseStats();
        }
    }

    // ===================================================================
    // 制限迂回の維持用パッチ（親が PatchAll する）
    // ===================================================================

    /// <summary>
    /// 染色体サイズ変更の維持。ロード時（Chromosome.load）と複製時
    /// （cloneFrom、子亜種への遺伝）はコンストラクタがタイプ基準で
    /// _columns を決めるため、公式外の座数では格子の行数がずれる。
    /// 実座数へ合わせ直す。公式座数では同じ値になるので無害。
    /// </summary>
    [HarmonyPatch(typeof(Chromosome), "load")]
    internal static class ChromosomeLoadColumnsPatch
    {
        // 未登録遺伝子IDで座がずれないよう load 自体を差し替える
        // （UnitPages.LoadChromosome）。処理済みなら本体は走らせない
        private static bool Prefix(Chromosome __instance, ChromosomeData pData)
        {
            return !UnitPages.LoadChromosome(__instance, pData);
        }

        private static void Postfix(Chromosome __instance)
        {
            UnitPages.SyncChromosomeColumns(__instance);
        }
    }

    /// <summary>
    /// 突然変異の保護。本体 mutateRandomGene は通常座だけを集めて
    /// 空チェック無しで GetRandom() するため、全座が増幅座・空虚座の
    /// 染色体（AllEditor で作れる）では突然変異時に落ちる。
    /// 通常座が無ければ何もしない。
    /// </summary>
    [HarmonyPatch(typeof(Chromosome), "mutateRandomGene")]
    internal static class ChromosomeMutateGuardPatch
    {
        private static bool Prefix(Chromosome __instance)
        {
            for (int i = 0; i < __instance.genes.Count; i++)
            {
                if (!__instance.isSpecialLocus(i))
                {
                    return true;
                }
            }
            return false;
        }
    }

    [HarmonyPatch(typeof(Chromosome), "cloneFrom")]
    internal static class ChromosomeCloneColumnsPatch
    {
        private static void Postfix(Chromosome __instance)
        {
            UnitPages.SyncChromosomeColumns(__instance);
        }
    }

    /// <summary>
    /// 装備不可種族でも、実際に装備を持っている間は装備を使える扱いにする。
    /// これにより updateStats の装備合算・武器判定・表示が通常どおり働く。
    /// 非知性種族は understandsHowToUseItems が false のままなので
    /// 勝手にアイテムを拾ったり盗んだりはしない。
    /// force_edit の扱い: こちらは force では開かない。装備を持たせた
    /// 結果の維持が目的で、force ON だけで素手の装備不可種族が
    /// アイテム拾得・使用を始めないようにする。
    /// </summary>
    [HarmonyPatch(typeof(Actor), "canUseItems")]
    internal static class ActorCanUseItemsPatch
    {
        private static void Postfix(Actor __instance, ref bool __result)
        {
            if (!__result && UnitPages.HasAnyEquipment(__instance))
            {
                __result = true;
            }
        }
    }

    /// <summary>
    /// 装備編集の可否（装備タブ表示と EquipmentEditor.OnEnable の入口）。
    /// 以前は LockUnlock 側（force 時のみ）と本パッチ（所持時のみ）の
    /// 二重パッチだったため、ここへ統合した（BUG-09）。
    /// force_edit の扱い: force ON なら所持の有無によらず編集可。
    /// force OFF でも実際に装備を持っていれば編集可のままにする
    /// （強制装備した装備を force を戻した後も外せるようにするため）。
    /// use_items 自体は書き換えないので、装備の使用可否は
    /// canUseItems パッチ側の判定どおりになる。
    /// </summary>
    [HarmonyPatch(typeof(Actor), "canEditEquipment")]
    internal static class ActorCanEditEquipmentPatch
    {
        private static void Postfix(Actor __instance, ref bool __result)
        {
            if (!__result && (LockUnlock.Force()
                || UnitPages.HasAnyEquipment(__instance)))
            {
                // true を返すと本体（装備の雨・公式エディタ）が
                // equipment 実体を直接触る。装備不可種族は実体が
                // 無いことがあるため、ここで保証して NRE を防ぐ。
                if (__instance.equipment == null)
                {
                    __instance.equipment = new ActorEquipment();
                }
                __result = true;
            }
        }
    }

    /// <summary>
    /// ロード時の装備復元。本体は canUseItems な種族しか saved_items を
    /// 装備へ戻さず、戻す場合も本来のスロットへ振り分ける。
    /// マーカーがある場合と装備不可種族の場合は、保存された配置どおりに戻す。
    /// </summary>
    [HarmonyPatch(typeof(ActorManager), "loadObject")]
    internal static class ActorLoadEquipmentPatch
    {
        private static void Postfix(ActorData pData, Actor __result)
        {
            try
            {
                Actor actor = __result;
                if (actor == null || pData == null)
                {
                    return;
                }
                if (pData.saved_items == null || pData.saved_items.Count == 0)
                {
                    // 装備を全て外した戦士は saved_items が空になる。
                    // equipment=null のまま職業 Warrior が復元されると
                    // 描画側が equipment.helmet 等を触って落ちるため、
                    // 実体だけ保証する。
                    if (actor.equipment == null
                        && actor.data.profession == UnitProfession.Warrior)
                    {
                        actor.equipment = new ActorEquipment();
                    }
                    return;
                }
                Dictionary<long, EquipmentType> marker = UnitPages.ReadEquipMarker(actor);
                if (marker.Count == 0 && actor.asset.use_items)
                {
                    return; // 本体が通常どおり復元済み
                }
                if (actor.equipment == null)
                {
                    actor.equipment = new ActorEquipment();
                }
                int health = actor.getHealth();
                int nutrition = actor.getNutrition();
                int stamina = actor.getStamina();
                int mana = actor.getMana();
                // 付け外しごとの SyncEquipMarker 連打を抑止する。
                // 途中状態で上書きすると未配置アイテムがマーカーから
                // 消えるため、全スロット復元後に1回だけ同期する
                UnitPages.SuppressEquipSyncDepth++;
                try
                {
                    foreach (EquipmentType type in UnitPages.AllEquipmentTypes)
                    {
                        ActorEquipmentSlot slot = actor.equipment.getSlot(type);
                        if (slot.getItem() != null)
                        {
                            slot.takeAwayItem();
                        }
                    }
                    HashSet<long> placed = new HashSet<long>();
                    foreach (long itemId in pData.saved_items)
                    {
                        if (!placed.Add(itemId))
                        {
                            continue;
                        }
                        Item item = World.world.items.get(itemId);
                        if (item == null || item.getAsset() == null)
                        {
                            continue;
                        }
                        EquipmentType slotType;
                        if (!marker.TryGetValue(itemId, out slotType))
                        {
                            slotType = item.getAsset().equipment_type;
                        }
                        actor.equipment.getSlot(slotType).setItem(item, actor);
                    }
                }
                finally
                {
                    UnitPages.SuppressEquipSyncDepth--;
                }
                UnitPages.SyncEquipMarker(actor, false);
                actor.setStatsDirty();
                actor.updateStats();
                actor.setHealth(health, false);
                actor.setNutrition(nutrition, false);
                actor.setStamina(stamina, false);
                actor.setMana(mana, false);
            }
            catch (Exception)
            {
            }
        }
    }

    // 装備配置マーカーを本体側の付け外し（AI の武器交換等）にも追随させる
    [HarmonyPatch(typeof(ActorEquipmentSlot), "setItem")]
    internal static class EquipmentSlotSetItemPatch
    {
        private static void Postfix(Actor pActor)
        {
            try
            {
                UnitPages.SyncEquipMarker(pActor, false);
            }
            catch (Exception)
            {
            }
        }
    }

    [HarmonyPatch(typeof(ActorEquipmentSlot), "takeAwayItem")]
    internal static class EquipmentSlotTakeAwayPatch
    {
        private static void Prefix(ActorEquipmentSlot __instance, out Actor __state)
        {
            Item item = __instance.getItem();
            __state = item != null ? item.getActor() : null;
        }

        private static void Postfix(Actor __state)
        {
            try
            {
                if (__state != null)
                {
                    UnitPages.SyncEquipMarker(__state, false);
                }
            }
            catch (Exception)
            {
            }
        }
    }

    /// <summary>
    /// 職業固定: マーカーがある間、本体の setProfession を遮断する。
    /// 戦士上限チェック・継承・都市陥落などで職業が剥がされるのを防ぐ。
    /// 王位・領主位そのもの（kingdom.king / city.leader）は本体イベントで
    /// 外れることがあるが、職業表示と判定は固定される。
    /// </summary>
    [HarmonyPatch(typeof(Actor), "setProfession")]
    internal static class ActorSetProfessionPatch
    {
        private static bool Prefix(Actor __instance, UnitProfession pType)
        {
            if (UnitPages.BypassProfessionLockDepth > 0 || __instance.data == null)
            {
                return true;
            }
            string marker;
            __instance.data.get(UnitPages.ForcedProfessionKey, out marker);
            if (string.IsNullOrEmpty(marker))
            {
                return true;
            }
            UnitProfession locked;
            if (Enum.TryParse(marker, out locked) && locked != pType)
            {
                return false;
            }
            return true;
        }
    }

    /// <summary>
    /// 仕事固定: 都市 AI の再割り当てを遮断し、固定した仕事を再設定する。
    /// </summary>
    [HarmonyPatch(typeof(City), "setCitizenJob")]
    internal static class CitySetCitizenJobPatch
    {
        private static bool Prefix(Actor pActor)
        {
            try
            {
                if (pActor == null || pActor.data == null)
                {
                    return true;
                }
                string marker;
                pActor.data.get(UnitPages.ForcedJobKey, out marker);
                if (string.IsNullOrEmpty(marker))
                {
                    return true;
                }
                CitizenJobAsset job = AssetManager.citizen_job_library.get(marker);
                if (job == null)
                {
                    return true;
                }
                pActor.setCitizenJob(job);
                return false;
            }
            catch (Exception)
            {
                return true;
            }
        }
    }

    // 仕事はセーブされないため、ロード時に固定マーカーから復元する
    [HarmonyPatch(typeof(Actor), "loadFromSave")]
    internal static class ActorLoadJobPatch
    {
        private static void Postfix(Actor __instance)
        {
            try
            {
                if (__instance.data == null)
                {
                    return;
                }
                string marker;
                __instance.data.get(UnitPages.ForcedJobKey, out marker);
                if (string.IsNullOrEmpty(marker))
                {
                    return;
                }
                CitizenJobAsset job = AssetManager.citizen_job_library.get(marker);
                if (job != null)
                {
                    __instance.setCitizenJob(job);
                }
            }
            catch (Exception)
            {
            }
        }
    }

    // メタ特徴: ロード時に対立チェックで落とされた強制特徴を復元する
    [HarmonyPatch(typeof(Subspecies), "loadData", new Type[] { typeof(SubspeciesData) })]
    internal static class SubspeciesLoadTraitsPatch
    {
        private static void Postfix(Subspecies __instance)
        {
            UnitPages.RestoreForcedMetaTraits(__instance, AssetManager.subspecies_traits);
        }
    }

    [HarmonyPatch(typeof(Culture), "loadData", new Type[] { typeof(CultureData) })]
    internal static class CultureLoadTraitsPatch
    {
        private static void Postfix(Culture __instance)
        {
            UnitPages.RestoreForcedMetaTraits(__instance, AssetManager.culture_traits);
        }
    }

    [HarmonyPatch(typeof(Language), "loadData", new Type[] { typeof(LanguageData) })]
    internal static class LanguageLoadTraitsPatch
    {
        private static void Postfix(Language __instance)
        {
            UnitPages.RestoreForcedMetaTraits(__instance, AssetManager.language_traits);
        }
    }

    [HarmonyPatch(typeof(Religion), "loadData", new Type[] { typeof(ReligionData) })]
    internal static class ReligionLoadTraitsPatch
    {
        private static void Postfix(Religion __instance)
        {
            UnitPages.RestoreForcedMetaTraits(__instance, AssetManager.religion_traits);
        }
    }

    // Clan には loadData の override が無く、実体は基底の
    // MetaObjectWithTraits<ClanData, ClanTrait>.loadData。
    // 属性で typeof(Clan) を指定すると Harmony が対象を解決できず例外になるため、
    // TargetMethod で閉ジェネリック基底のメソッドを直接返す。
    [HarmonyPatch]
    internal static class ClanLoadTraitsPatch
    {
        private static MethodBase TargetMethod()
        {
            return typeof(MetaObjectWithTraits<ClanData, ClanTrait>).GetMethod("loadData",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly,
                null, new[] { typeof(ClanData) }, null);
        }

        private static void Postfix(Clan __instance)
        {
            UnitPages.RestoreForcedMetaTraits(__instance, AssetManager.clan_traits);
        }
    }

    [HarmonyPatch(typeof(Kingdom), "loadData", new Type[] { typeof(KingdomData) })]
    internal static class KingdomLoadTraitsPatch
    {
        private static void Postfix(Kingdom __instance)
        {
            UnitPages.RestoreForcedMetaTraits(__instance, AssetManager.kingdoms_traits);
        }
    }
}
