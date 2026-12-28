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
        private static long _modTargetItemId = -1L;
        // 亜種ページ: 選択中の座
        private static long _geneSubId = -1L;
        private static int _geneChromIndex = -1;
        private static int _geneLocusIndex = -1;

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

        private static string TraitName<TTrait>(TTrait trait) where TTrait : BaseTrait<TTrait>
        {
            string name;
            try
            {
                name = trait.getTranslatedName();
            }
            catch (Exception)
            {
                name = null;
            }
            return AssetName(name, trait.id);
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
            Actor actor = Valid(target) ? target : SelectedUnit.unit;
            if (!Valid(actor))
            {
                w.AddLabel(L("no_unit", "ユニットが選択されていません。マップ上でユニットを選択してください。"));
                return;
            }
            // カテゴリ一覧だけを置く。表示数値（現在値・能力値・
            // ステータス補正）は本体詳細画面のダブルクリック編集へ移したため
            // ここには置かず、表示範囲に無い項目と強制編集だけを残す。
            // 「その他」は性別・好物・頭・表現型・食事回数・花粉等の受け皿で、
            // 従来の現在値ページ（BuildCurrent）をそのまま開く。
            w.AddButton(L("traits_forced", "特徴（強制）"), () => w.ShowPage("unit_traits", actor));
            w.AddButton(L("equipment_forced", "装備（強制）"), () => w.ShowPage("unit_equipment", actor));
            w.AddButton(L("affiliation", "所属・職業"), () => w.ShowPage("unit_affiliation", actor));
            w.AddButton(L("inventory", "インベントリ"), () => w.ShowPage("unit_inventory", actor));
            w.AddButton(L("other", "その他（性別・好物・頭・表現型等）"),
                () => w.ShowPage("unit_current", actor));
            if (actor.hasSubspecies())
            {
                Subspecies sub = actor.subspecies;
                w.AddButton(L("edit_subspecies", "亜種を編集"), () => w.ShowPage("subspecies", sub));
            }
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
            w.AddHeader(L("current", "現在値") + ": " + actor.getName());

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
            w.AddButton(L("full_restore", "全回復"), () =>
            {
                actor.setMaxHealth();
                actor.setMaxStamina();
                actor.setMaxMana();
                actor.setNutrition(actor.getMaxNutrition());
                actor.setMaxHappiness();
                w.Rebuild();
            });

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
                v => actor.data.experience = Mathf.Max(0, (int)v), 10f, 0f);
            w.AddNumberRow(L("money", "所持金"),
                () => actor.data.money,
                v => actor.data.money = Mathf.Clamp((int)v, 0, 99999), 10f, 0f, 99999f);
            w.AddNumberRow(L("loot", "戦利品"),
                () => actor.data.loot,
                v => actor.data.loot = Mathf.Clamp((int)v, 0, 99999), 10f, 0f, 99999f);
            w.AddNumberRow(L("renown", "名声"),
                () => actor.data.renown,
                v => actor.data.renown = (int)v, 10f);
            w.AddNumberRow(L("kills", "キル数"),
                () => actor.data.kills, v => actor.data.kills = Mathf.Max(0, (int)v), 1f, 0f);
            w.AddNumberRow(L("food_consumed", "食事回数"),
                () => actor.data.food_consumed, v => actor.data.food_consumed = Mathf.Max(0, (int)v), 1f, 0f);
            w.AddNumberRow(L("births", "出産回数"),
                () => actor.data.births, v => actor.data.births = Mathf.Max(0, (int)v), 1f, 0f);
            w.AddNumberRow(L("pollen", "花粉"),
                () => actor.data.pollen, v => actor.data.pollen = Mathf.Max(0, (int)v), 1f, 0f);
            w.AddNumberRow(L("generation", "世代"),
                () => actor.data.generation, v => actor.data.generation = Mathf.Max(1, (int)v), 1f, 1f);

            w.AddLabel(L("sex", "性別") + ": " + actor.data.sex);
            w.AddIconButton(L("sex_male", "性別: 男性"),
                OfficialUi.PathSprite("ui/icons/IconMale"),
                OfficialUi.IconColor(actor.data.sex == ActorSex.Male, true),
                OfficialUi.FrameColor(actor.data.sex == ActorSex.Male, false, false),
                null, () => SetSex(w, actor, ActorSex.Male));
            w.AddIconButton(L("sex_female", "性別: 女性"),
                OfficialUi.PathSprite("ui/icons/IconFemale"),
                OfficialUi.IconColor(actor.data.sex == ActorSex.Female, true),
                OfficialUi.FrameColor(actor.data.sex == ActorSex.Female, false, false),
                null, () => SetSex(w, actor, ActorSex.Female));
            w.AddButton(L("sex_none", "性別: なし"), () => SetSex(w, actor, ActorSex.None));
            w.AddTextRow(L("favorite_food", "好物（資源ID、空でなし）"),
                () => actor.data.favorite_food ?? "",
                v => actor.data.favorite_food = (v ?? "").Trim());
            w.AddNumberRow(L("head", "頭スプライト（-1で再抽選）"),
                () => actor.data.head,
                v =>
                {
                    actor.data.head = (int)v;
                    actor.clearSprites();
                }, 1f, -1f, 999f);
            w.AddNumberRow(L("phenotype_index", "表現型インデックス"),
                () => actor.data.phenotype_index,
                v =>
                {
                    actor.data.phenotype_index = Mathf.Max(0, (int)v);
                    actor.clearGraphicsFully();
                }, 1f, 0f, 999f);
            w.AddNumberRow(L("phenotype_shade", "表現型シェード"),
                () => actor.data.phenotype_shade,
                v =>
                {
                    actor.data.phenotype_shade = Mathf.Max(0, (int)v);
                    actor.clearGraphicsFully();
                }, 1f, 0f, 999f);
            w.AddButton(L("reroll_phenotype", "表現型を再抽選"), () =>
            {
                if (actor.hasSubspecies())
                {
                    actor.generatePhenotypeAndShade();
                    actor.clearGraphicsFully();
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
            actor.clearGraphicsFully();
            Refresh(actor);
            w.Rebuild();
        }

        // ---------------------------------------------------------------
        // 能力値（素キー custom_data。本体が合成時に加算する）
        // ---------------------------------------------------------------
        public static void BuildAttributes(IEditorUi w, Actor actor)
        {
            if (!Valid(actor))
            {
                NoUnit(w);
                return;
            }
            w.AddHeader(L("attributes", "能力値") + ": " + actor.getName());
            w.AddLabel(L("attributes_note", "素の能力値。合成値には特徴・装備等の補正も加わります。"));
            AddAttributeRow(w, actor, "diplomacy", L("diplomacy", "交渉力"));
            AddAttributeRow(w, actor, "warfare", L("warfare", "軍事能力値"));
            AddAttributeRow(w, actor, "stewardship", L("stewardship", "管理能力値"));
            AddAttributeRow(w, actor, "intelligence", L("intelligence", "知恵"));
        }

        private static void AddAttributeRow(IEditorUi w, Actor actor, string id, string label)
        {
            w.AddNumberRow(label + " (" + Fmt(actor.stats[id]) + ")",
                () => actor.data[id],
                v =>
                {
                    if (v == 0f)
                    {
                        actor.data.removeFloat(id);
                    }
                    else
                    {
                        actor.data.set(id, v);
                    }
                    Refresh(actor);
                }, 1f);
        }

        // ---------------------------------------------------------------
        // ステータス補正デルタ（全65件、検索対応）
        // ---------------------------------------------------------------
        public static void BuildStats(IEditorUi w, Actor actor)
        {
            if (!Valid(actor))
            {
                NoUnit(w);
                return;
            }
            w.AddHeader(L("stats", "ステータス補正") + ": " + actor.getName());
            w.AddLabel(L("stats_note", "デルタは最終合成値へ加算されます（倍率系は対象へ換算）。"));
            w.AddSearchRow(s => w.Rebuild());
            foreach (BaseStatAsset asset in AssetManager.base_stats_library.list)
            {
                string id = asset.id;
                string name = StatName(asset);
                if (!w.MatchesSearch(name, id))
                {
                    continue;
                }
                float step = (asset.show_as_percents || asset.multiplier
                    || id == "scale" || id == "critical_chance" || id == "damage_range") ? 0.05f : 1f;
                w.AddNumberRow(name + " =" + Fmt(actor.stats[id]),
                    () => StatPatch.GetDelta(actor, id),
                    v => StatPatch.SetDelta(actor, id, v),
                    step);
            }
            w.AddButton(L("clear_all_deltas", "補正をすべて解除"), () =>
            {
                foreach (BaseStatAsset asset in AssetManager.base_stats_library.list)
                {
                    if (StatPatch.GetDelta(actor, asset.id) != 0f)
                    {
                        StatPatch.SetDelta(actor, asset.id, 0f);
                    }
                }
                w.Rebuild();
            });
        }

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
        // 特徴（個体）: 全116件、制限無視で付け外し
        // ---------------------------------------------------------------
        public static void BuildTraits(IEditorUi w, Actor actor)
        {
            if (!Valid(actor))
            {
                NoUnit(w);
                return;
            }
            w.AddHeader(L("traits_forced", "特徴（強制）") + ": " + actor.getName()
                + " (" + actor.countTraits() + ")");
            w.AddLabel(L("force_note", "種族限定・未解放・対立・can_be_given=false 等も無理やり付け外しできます。"));
            w.AddSearchRow(s => w.Rebuild());
            var traits = new List<ActorTrait>();
            foreach (ActorTrait trait in AssetManager.traits.list)
            {
                if (w.MatchesSearch(TraitName(trait), trait.id))
                {
                    traits.Add(trait);
                }
            }
            // 公式エディタと同じカテゴリ分割＋公式 ActorTraitButton
            CategoryTiles.AddGrouped(w, traits,
                trait => trait.getGroup(),
                trait => Valid(actor) && actor.hasTrait(trait),
                (trait, onAfterToggle) =>
                {
                    ActorTrait captured = trait;
                    w.AddToggleTile(TraitName(captured),
                        OfficialUi.SafeSprite(() => captured.getSprite()),
                        OfficialUi.TraitTooltip(captured),
                        () => Valid(actor) && actor.hasTrait(captured),
                        v => ForceActorTrait(actor, captured, v),
                        () => OfficialUi.IconColor(
                            Valid(actor) && actor.hasTrait(captured),
                            captured.isAvailable()),
                        () => OfficialUi.FrameColor(
                            Valid(actor) && actor.hasTrait(captured),
                            false, !captured.can_be_given),
                        asset: captured,
                        badgeColor: () => !captured.can_be_given
                            ? (Color?)EditorRowButton.FrameWarning
                            : !captured.isAvailable()
                                ? (Color?)Color.black : null,
                        onAfterToggle: onAfterToggle);
                });
            w.AddButton(L("clear_traits", "特徴をすべて外す"), () =>
            {
                if (!Valid(actor))
                {
                    return;
                }
                foreach (ActorTrait trait in new List<ActorTrait>(actor.getTraits()))
                {
                    ForceActorTrait(actor, trait, false);
                }
                w.Rebuild();
            });
        }

        /// <summary>
        /// 個体特徴の強制付け外し。
        /// 通常経路 addTrait の失敗条件は「既所持 / affects_mind かつ strong_mind /
        /// 対立特徴所持（pRemoveOpposites=false時）」のみで、種族限定・未解放・
        /// can_be_given 等は本体エディタ側の表示制限に過ぎない。
        /// 迂回は traits HashSet への直接追加。対立特徴も traits_to_remove も
        /// 外さず共存させる。保存は prepareForSave が saved_traits へ書き戻し、
        /// ロードは TraitTools.loadTraits が無条件に全件復元するため維持される。
        /// 定期的に剥がす処理は本体に無い（治療・神の力等のイベントで外れることはある）。
        /// </summary>
        internal static void ForceActorTrait(Actor actor, ActorTrait trait, bool on)
        {
            if (!Valid(actor) || trait == null)
            {
                return;
            }
            if (on)
            {
                if (actor.hasTrait(trait))
                {
                    return;
                }
                if (actor.addTrait(trait))
                {
                    return;
                }
                // 迂回: 実体へ直接追加（コールバック・dirty は通常経路と同等に実行）
                actor.traits.Add(trait);
                try
                {
                    trait.action_on_augmentation_add?.Invoke(actor, trait);
                }
                catch (Exception)
                {
                }
                actor.clearTraitCache();
                Refresh(actor);
            }
            else
            {
                // removeTrait 自体に can_be_removed チェックは無い
                if (actor.removeTrait(trait))
                {
                    Refresh(actor);
                }
            }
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
        /// </summary>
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

        private static string ItemName(Item item)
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

        public static void BuildEquipment(IEditorUi w, Actor actor)
        {
            if (!Valid(actor))
            {
                NoUnit(w);
                return;
            }
            w.AddHeader(L("equipment_forced", "装備（強制）") + ": " + actor.getName());
            if (!actor.asset.use_items)
            {
                w.AddLabel(L("equipment_forced_note",
                    "装備不可種族ですが無理やり装備できます（効果・保存も維持されます）。"));
            }
            ActorEquipment equipment = EnsureEquipment(actor);

            foreach (EquipmentType type in SlotOrder)
            {
                ActorEquipmentSlot slot = equipment.getSlot(type);
                Item item = slot.getItem();
                w.AddLabel(SlotName(type) + ": " + ItemName(item)
                    + (item != null
                        ? " [" + L("durability", "耐久") + " " + item.getDurabilityString() + "]"
                            + (item.isCursed() ? " " + L("cursed", "呪い") : "")
                            + (item.isEternal() ? " " + L("eternal", "不滅") : "")
                        : ""));
                EquipmentType capturedType = type;
                Item capturedItem = item;
                w.AddButton(L("equip_into", "このスロットへ付与") + ": " + SlotName(type), () =>
                {
                    _equipTargetSlot = capturedType;
                    w.ShowPage("unit_equipment_list", actor);
                });
                if (item != null)
                {
                    // 呪い装備も takeAwayItem 直接呼び出しで外せる（canChangeSlot は UI 判定のみ）
                    w.AddButton(L("unequip", "外す") + ": " + SlotName(type), () =>
                    {
                        ForceUnequip(actor, capturedType, false);
                        w.Rebuild();
                    });
                    w.AddButton(L("destroy_item", "破棄") + ": " + SlotName(type), () =>
                    {
                        ForceUnequip(actor, capturedType, true);
                        w.Rebuild();
                    });
                    w.AddNumberRow(L("durability", "耐久") + ": " + SlotName(type),
                        () => capturedItem.getDurabilityCurrent(),
                        v =>
                        {
                            capturedItem.data.durability = (int)v;
                            Refresh(actor);
                        }, 10f, 0f, 100000f);
                    w.AddButton(L("edit_mods", "修飾子を編集") + ": " + SlotName(type), () =>
                    {
                        _modTargetItemId = capturedItem.data.id;
                        w.ShowPage("unit_equipment_mods", actor);
                    });
                }
            }

            w.AddButton(L("equip_list", "装備一覧から付与")
                + "（" + L("equip_own_slot", "本来のスロットへ") + "）", () =>
            {
                _equipTargetSlot = null;
                w.ShowPage("unit_equipment_list", actor);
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
            w.AddHeader(L("equip_list", "装備一覧から付与")
                + (_equipTargetSlot.HasValue
                    ? " → " + SlotName(_equipTargetSlot.Value)
                    : "（" + L("equip_own_slot", "本来のスロットへ") + "）")
                + ": " + actor.getName());
            if (_equipTargetSlot.HasValue)
            {
                w.AddButton(L("equip_own_slot", "本来のスロットへ"), () =>
                {
                    _equipTargetSlot = null;
                    w.Rebuild();
                });
            }
            w.AddSearchRow(s => w.Rebuild());
            var assets = new List<EquipmentAsset>();
            bool tooMany = false;
            foreach (EquipmentAsset asset in AssetManager.items.list)
            {
                string name = AssetName(asset.getTranslatedName(), asset.id);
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
                        AssetName(captured.getTranslatedName(), captured.id),
                        OfficialUi.SafeSprite(() => captured.getSprite()),
                        OfficialUi.IconColor(equipped, captured.isAvailable()),
                        OfficialUi.FrameColor(equipped, false,
                            !captured.can_be_given),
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
                        badgeColor: !captured.can_be_given
                            ? (Color?)EditorRowButton.FrameWarning
                            : !captured.isAvailable()
                                ? (Color?)Color.black : null);
                });
            if (tooMany)
            {
                w.AddLabel(L("too_many", "件数が多いため一部のみ表示。検索で絞り込んでください。"));
            }
        }

        // 修飾子編集専用ページ
        public static void BuildEquipmentMods(IEditorUi w, Actor actor)
        {
            if (!Valid(actor))
            {
                NoUnit(w);
                return;
            }
            Item modTarget = FindEquippedItem(actor, _modTargetItemId);
            if (modTarget == null)
            {
                w.AddHeader(L("modifiers", "修飾子"));
                w.AddLabel(L("empty", "（空）"));
                return;
            }
            w.AddHeader(L("modifiers", "修飾子") + ": " + ItemName(modTarget));
            w.AddLabel(L("mods_note",
                "同一 mod_type の重複・mod_can_be_given=false・未解放も無理やり付けられます。"));
            // 現在付いている修飾子の要約（公式表示と同じ「名前＋+の数」）。
            // トグルのたびに再計算してラベルだけ更新する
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
                            ? AssetName(attachedMod.getTranslatedName(),
                                    attachedMod.id)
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
            Action<bool> refreshAttached = _ =>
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
            // mod_type ごとにまとめる。ランク系統は同名（例: 潜在能力×5）
            // なので、見出しに系統名、タイルに公式と同じ + の数と ID を出す
            var groups = new List<KeyValuePair<string, List<ItemModAsset>>>();
            var groupIndex = new Dictionary<string, int>();
            foreach (ItemModAsset mod in AssetManager.items_modifiers.list)
            {
                string name = AssetName(mod.getTranslatedName(), mod.id);
                if (!w.MatchesSearch(name, mod.id)
                    && !w.MatchesSearch(mod.mod_type, mod.mod_type))
                {
                    continue;
                }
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
            foreach (KeyValuePair<string, List<ItemModAsset>> group in groups)
            {
                List<ItemModAsset> mods = group.Value;
                mods.Sort((a, b) => a.mod_rank.CompareTo(b.mod_rank));
                string groupName = mods[0].getTranslatedName();
                List<ItemModAsset> groupMods = mods;
                Func<string> groupCounter = () =>
                {
                    int selected = 0;
                    foreach (ItemModAsset mod in groupMods)
                    {
                        if (modTarget.hasMod(mod.id))
                        {
                            selected++;
                        }
                    }
                    return selected + "/" + groupMods.Count;
                };
                UnityEngine.UI.Text groupCounterText = w.AddCategoryHeader(
                    groupName, groupCounter(), Color.white);
                w.BeginTileGrid();
                foreach (ItemModAsset mod in mods)
                {
                    ItemModAsset captured = mod;
                    w.AddToggleTile(
                        new string('+', captured.mod_rank),
                        OfficialUi.SafeSprite(() => captured.getSprite()),
                        OfficialUi.ShowTooltip("normal", () => new TooltipData
                        {
                            tip_name = captured.getLocaleID(),
                            tip_description = captured.getDescriptionID()
                        }),
                        () => modTarget.hasMod(captured.id),
                        v => ForceItemMod(actor, modTarget, captured, v),
                        () => OfficialUi.IconColor(
                            modTarget.hasMod(captured.id),
                            captured.isAvailable()),
                        () => OfficialUi.FrameColor(
                            modTarget.hasMod(captured.id),
                            false, !captured.mod_can_be_given),
                        badgeColor: () => !captured.mod_can_be_given
                            ? (Color?)EditorRowButton.FrameWarning
                            : !captured.isAvailable()
                                ? (Color?)Color.black : null,
                        onAfterToggle: value =>
                        {
                            refreshAttached(value);
                            if (groupCounterText != null)
                            {
                                groupCounterText.text = groupCounter();
                            }
                        });
                }
                w.EndTileGrid();
            }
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
        /// calculateValues は耐久を最大へ戻してしまうため呼ばず、
        /// 価値・品質キャッシュの更新は諦めてステータス再計算だけ行う。
        /// </summary>
        internal static void ForceItemMod(Actor actor, Item item, ItemModAsset mod, bool on)
        {
            if (!Valid(actor) || item == null || mod == null)
            {
                return;
            }
            if (on)
            {
                if (!item.hasMod(mod.id))
                {
                    item.data.modifiers.Add(mod.id);
                }
            }
            else
            {
                while (item.data.modifiers.Remove(mod.id))
                {
                }
            }
            World.world.items.setDirty();
            Refresh(actor);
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
                if (parts.Length == 2 && long.TryParse(parts[0], out id)
                    && Enum.TryParse(parts[1], out type))
                {
                    result[id] = type;
                }
            }
            return result;
        }

        // ---------------------------------------------------------------
        // インベントリ（資源39種）
        // ---------------------------------------------------------------
        private static string AmountLabel()
        {
            try
            {
                string text = LocalizedTextManager.getText("amount");
                return string.IsNullOrEmpty(text) ? "amount" : text;
            }
            catch (Exception)
            {
                return "amount";
            }
        }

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
            w.AddSearchRow(s => w.Rebuild());
            foreach (ResourceAsset asset in AssetManager.resources.list)
            {
                string name = AssetName(asset.getTranslatedName(), asset.id);
                if (!w.MatchesSearch(name, asset.id))
                {
                    continue;
                }
                string id = asset.id;
                ResourceAsset capturedRes = asset;
                w.AddIconNumberRow(name,
                    // ResourceAsset.path_icon は "ui/Icons/" 前置が要る
                    // （getSpriteIcon がその形。ドキュメントの直渡しは誤り）
                    OfficialUi.SafeSprite(() => capturedRes.getSpriteIcon()),
                    // city_resource は選択中都市の数量を表示するため
                    // ユニット所持量としては誤り。資源名＋所持量を
                    // tip で直接出す
                    OfficialUi.ShowTooltip("tip", () => new TooltipData
                    {
                        tip_name = capturedRes.getLocaleID(),
                        tip_description = AmountLabel() + ": "
                            + actor.inventory.getResource(id)
                    }),
                    () => actor.inventory.getResource(id),
                    v => SetInventoryAmount(actor, id, Mathf.Max(0, (int)v)),
                    10f, 0f, 100000f);
            }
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
            w.AddHeader(L("affiliation", "所属・職業") + ": " + actor.getName());
            w.AddLabel(L("affiliation_note",
                "変換条件（知性・文化特性等）を無視して直接所属を変更できます。"));

            // 所属先の候補一覧は種類ごとの専用ページで開く（折りたたみは使わない）
            AddAffiliationButton(w, actor, "city", L("city", "都市"), actor.city);
            AddAffiliationButton(w, actor, "kingdom", L("kingdom", "王国"), actor.kingdom);
            AddAffiliationButton(w, actor, "culture", L("culture", "文化"), actor.culture);
            AddAffiliationButton(w, actor, "language", L("language", "言語"), actor.language);
            AddAffiliationButton(w, actor, "religion", L("religion", "宗教"), actor.religion);
            AddAffiliationButton(w, actor, "clan", L("clan", "氏族"), actor.clan);
            AddAffiliationButton(w, actor, "subspecies", L("subspecies", "亜種"), actor.subspecies);
            AddAffiliationButton(w, actor, "family", L("family", "家族"), actor.family);
            AddAffiliationButton(w, actor, "army", L("army", "軍団"), actor.army);

            // 職業（条件無視＋固定マーカーで維持）
            w.AddHeader(L("profession", "職業") + ": " + actor.getProfession());
            w.AddLabel(L("profession_note",
                "設定した職業は固定され、本体の自動変更（戦士上限・継承等）で剥がされません。"));
            w.AddButton(L("profession_nothing", "職業: なし"),
                () => { SetProfessionForced(actor, UnitProfession.Nothing); w.Rebuild(); });
            w.AddButton(L("profession_unit", "職業: 一般市民"),
                () => { SetProfessionForced(actor, UnitProfession.Unit); w.Rebuild(); });
            w.AddButton(L("become_warrior", "戦士にする（上限・性別制限無視）"),
                () => { BecomeWarrior(actor); w.Rebuild(); });
            w.AddButton(L("stop_warrior", "戦士をやめる"),
                () => { StopWarrior(actor); w.Rebuild(); });
            w.AddButton(L("become_king", "王にする（所属王国の王）"),
                () => { BecomeKing(actor); w.Rebuild(); });
            w.AddButton(L("become_leader", "領主にする（所属都市の領主）"),
                () => { BecomeLeader(actor); w.Rebuild(); });
            w.AddButton(L("become_chief", "氏族長にする"),
                () => { if (actor.hasClan()) actor.clan.setChief(actor); w.Rebuild(); });
            w.AddButton(L("become_captain", "軍団長にする"),
                () => { if (actor.hasArmy()) actor.army.setCaptain(actor); w.Rebuild(); });
            w.AddButton(L("unfix_profession", "職業の固定を解除"),
                () => { actor.data.removeString(ForcedProfessionKey); w.Rebuild(); });

            // 仕事（市民仕事。条件無視＋固定マーカーで再割り当てを防ぐ）
            w.AddHeader(L("citizen_job", "仕事") + ": "
                + (actor.citizen_job != null ? actor.citizen_job.id : L("none", "なし")));
            w.AddButton(L("citizen_job_list", "仕事を選ぶ（固定）"),
                () => w.ShowPage("unit_jobs", actor));

            // 所属メタの特徴（他カテゴリも制限無視で付け外し。専用ページで開く）
            w.AddHeader(L("meta_traits", "所属先の特徴"));
            if (actor.kingdom != null && actor.isKingdomCiv())
            {
                AddMetaTraitButton(w, actor, "kingdom",
                    L("kingdom_traits", "王国の特徴") + ": " + actor.kingdom.name);
            }
            if (actor.culture != null)
            {
                AddMetaTraitButton(w, actor, "culture",
                    L("culture_traits", "文化の特徴") + ": " + actor.culture.name);
            }
            if (actor.language != null)
            {
                AddMetaTraitButton(w, actor, "language",
                    L("language_traits", "言語の特徴") + ": " + actor.language.name);
            }
            if (actor.religion != null)
            {
                AddMetaTraitButton(w, actor, "religion",
                    L("religion_traits", "宗教の特徴") + ": " + actor.religion.name);
            }
            if (actor.clan != null)
            {
                AddMetaTraitButton(w, actor, "clan",
                    L("clan_traits", "氏族の特徴") + ": " + actor.clan.name);
            }
        }

        private static void AddAffiliationButton<T>(IEditorUi w, Actor actor,
            string key, string title, T current) where T : NanoObject
        {
            string currentName = current != null ? current.name : L("none", "なし");
            w.AddButton(title + ": " + currentName,
                () => w.ShowPage("unit_pick:" + key, actor));
        }

        private static void AddMetaTraitButton(IEditorUi w, Actor actor,
            string which, string title)
        {
            w.AddButton(title + L("forced_suffix", "（強制）"),
                () => w.ShowPage("unit_meta_traits:" + which, actor));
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
                    AddAffiliationPick(w, actor, L("clan", "氏族"),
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
            w.AddHeader(L("citizen_job", "仕事") + ": "
                + (actor.citizen_job != null ? actor.citizen_job.id : L("none", "なし"))
                + " / " + actor.getName());
            w.AddSearchRow(s => w.Rebuild());
            w.BeginTileGrid();
            foreach (CitizenJobAsset job in AssetManager.citizen_job_library.list)
            {
                if (!w.MatchesSearch(job.id, job.id))
                {
                    continue;
                }
                CitizenJobAsset captured = job;
                bool currentJob = actor.citizen_job == captured;
                w.AddIconTile(job.id,
                    OfficialUi.PathSprite(captured.path_icon),
                    OfficialUi.IconColor(currentJob, true),
                    OfficialUi.FrameColor(currentJob, false, false),
                    OfficialUi.ShowTooltip("normal", () => new TooltipData
                    {
                        tip_name = captured.id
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

        // 所属先メタ特徴の専用ページ（強制付け外し）
        public static void BuildAffiliationMetaTraits(IEditorUi w, Actor actor, string which)
        {
            if (!Valid(actor))
            {
                NoUnit(w);
                return;
            }
            switch (which)
            {
                case "kingdom":
                    if (actor.kingdom != null)
                    {
                        w.AddHeader(L("kingdom_traits", "王国の特徴")
                            + L("forced_suffix", "（強制）") + ": " + actor.kingdom.name);
                        w.AddSearchRow(s => w.Rebuild());
                        AddMetaTraitRows(w, actor.kingdom, AssetManager.kingdoms_traits);
                    }
                    break;
                case "culture":
                    if (actor.culture != null)
                    {
                        w.AddHeader(L("culture_traits", "文化の特徴")
                            + L("forced_suffix", "（強制）") + ": " + actor.culture.name);
                        w.AddSearchRow(s => w.Rebuild());
                        AddMetaTraitRows(w, actor.culture, AssetManager.culture_traits);
                    }
                    break;
                case "language":
                    if (actor.language != null)
                    {
                        w.AddHeader(L("language_traits", "言語の特徴")
                            + L("forced_suffix", "（強制）") + ": " + actor.language.name);
                        w.AddSearchRow(s => w.Rebuild());
                        AddMetaTraitRows(w, actor.language, AssetManager.language_traits);
                    }
                    break;
                case "religion":
                    if (actor.religion != null)
                    {
                        w.AddHeader(L("religion_traits", "宗教の特徴")
                            + L("forced_suffix", "（強制）") + ": " + actor.religion.name);
                        w.AddSearchRow(s => w.Rebuild());
                        AddMetaTraitRows(w, actor.religion, AssetManager.religion_traits);
                    }
                    break;
                case "clan":
                    if (actor.clan != null)
                    {
                        w.AddHeader(L("clan_traits", "氏族の特徴")
                            + L("forced_suffix", "（強制）") + ": " + actor.clan.name);
                        w.AddSearchRow(s => w.Rebuild());
                        AddMetaTraitRows(w, actor.clan, AssetManager.clan_traits);
                    }
                    break;
                default:
                    w.AddLabel(which);
                    break;
            }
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
            Refresh(actor);
            w.Rebuild();
        }

        private static void AddAffiliationPick<T>(IEditorUi w, Actor actor,
            string title, T current, List<T> candidates,
            Action<T> assign, Action leave) where T : NanoObject
        {
            string currentName = current != null ? current.name : L("none", "なし");
            w.AddHeader(title + ": " + currentName + " / " + actor.getName());
            w.AddSearchRow(s => w.Rebuild());
            w.AddButton(L("leave", "離脱する") + " (" + title + ")", leave);
            int shown = 0;
            foreach (T candidate in candidates)
            {
                if (candidate == null || !candidate.isAlive())
                {
                    continue;
                }
                string name = candidate.name ?? "";
                if (!w.MatchesSearch(name, candidate.id.ToString()))
                {
                    continue;
                }
                if (++shown > 200)
                {
                    w.AddLabel(L("too_many", "件数が多いため一部のみ表示。検索で絞り込んでください。"));
                    break;
                }
                T captured = candidate;
                w.AddButton((candidate == current ? "● " : "") + name, () => assign(captured));
            }
        }

        // 職業固定マーカー付き設定。本体の setProfession 呼び出しはパッチで遮断する
        internal static bool BypassProfessionLock;

        internal static void SetProfessionForced(Actor actor, UnitProfession profession)
        {
            if (!Valid(actor))
            {
                return;
            }
            actor.data.set(ForcedProfessionKey, profession.ToString());
            BypassProfessionLock = true;
            try
            {
                actor.setProfession(profession);
            }
            finally
            {
                BypassProfessionLock = false;
            }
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
                BypassProfessionLock = true;
                try
                {
                    actor.city.makeWarrior(actor);
                }
                finally
                {
                    BypassProfessionLock = false;
                }
                actor.data.set(ForcedProfessionKey, UnitProfession.Warrior.ToString());
            }
            else
            {
                SetProfessionForced(actor, UnitProfession.Warrior);
            }
            Refresh(actor);
        }

        private static void StopWarrior(Actor actor)
        {
            if (!Valid(actor))
            {
                return;
            }
            actor.data.removeString(ForcedProfessionKey);
            BypassProfessionLock = true;
            try
            {
                actor.stopBeingWarrior();
            }
            finally
            {
                BypassProfessionLock = false;
            }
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
                BypassProfessionLock = true;
                try
                {
                    actor.kingdom.setKing(actor);
                }
                finally
                {
                    BypassProfessionLock = false;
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
                BypassProfessionLock = true;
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
                    BypassProfessionLock = false;
                }
            }
            else
            {
                SetProfessionForced(actor, UnitProfession.Leader);
            }
            Refresh(actor);
        }

        // ---------------------------------------------------------------
        // メタ特徴の強制付け外し（亜種・文化・言語・宗教・氏族・王国共通）
        // ---------------------------------------------------------------
        private static void AddMetaTraitRows<TData, TTrait>(IEditorUi w,
            MetaObjectWithTraits<TData, TTrait> owner,
            AssetLibrary<TTrait> library)
            where TData : MetaObjectData where TTrait : BaseTrait<TTrait>
        {
            if (owner == null)
            {
                return;
            }
            var traits = new List<TTrait>();
            foreach (TTrait trait in library.list)
            {
                if (w.MatchesSearch(TraitName(trait), trait.id))
                {
                    traits.Add(trait);
                }
            }
            Func<TTrait, bool> isForced = trait => owner.data != null
                && (owner.data.hasFlag(MetaPages.ForceTraitPrefix + trait.id)
                    || owner.data.hasFlag(
                        MetaPages.BlockTraitPrefix + trait.id));
            CategoryTiles.AddGrouped(w, traits,
                trait => trait.getGroup(),
                trait => owner.hasTrait(trait),
                (trait, onAfterToggle) =>
                {
                    TTrait captured = trait;
                    w.AddToggleTile(TraitName(captured),
                        OfficialUi.SafeSprite(() => captured.getSprite()),
                        OfficialUi.TraitTooltip(captured),
                        () => owner.hasTrait(captured),
                        v => ForceMetaTrait(owner, captured, v),
                        () => OfficialUi.IconColor(owner.hasTrait(captured),
                            captured.isAvailable()),
                        () => OfficialUi.FrameColor(owner.hasTrait(captured),
                            isForced(captured), !captured.can_be_given),
                        asset: captured,
                        badgeColor: () => isForced(captured)
                            ? (Color?)EditorRowButton.FrameRemove
                            : !captured.can_be_given
                                ? (Color?)EditorRowButton.FrameWarning
                                : !captured.isAvailable()
                                    ? (Color?)Color.black : null,
                        onAfterToggle: onAfterToggle);
                });
        }

        /// <summary>
        /// メタ特徴の強制付け外し。
        /// 通常経路の失敗条件は「既所持 / 対立特徴所持」に加え、亜種では
        /// canAddTrait の種族フィルタ（trait_filter_subspecies /
        /// trait_group_filter_subspecies）。本体エディタはさらに
        /// can_be_removed / isAvailable / フィルタ表示で制限する。
        /// 迂回は private な _traits HashSet への直接追加＋再計算。
        /// 保存は saved_traits へ書き戻されるが、ロード時の
        /// fillTraitAssetsFromStringList は対立ペアの片方をランダムに落とすため、
        /// 対立共存分はマーカーに残して loadData 後パッチで復元する。
        /// </summary>
        internal static void ForceMetaTrait<TData, TTrait>(
            MetaObjectWithTraits<TData, TTrait> owner, TTrait trait, bool on)
            where TData : MetaObjectData where TTrait : BaseTrait<TTrait>
        {
            if (owner == null || owner.data == null || trait == null)
            {
                return;
            }
            HashSet<TTrait> traits = GetMetaTraits(owner);
            if (traits == null)
            {
                return;
            }
            if (on)
            {
                if (traits.Contains(trait))
                {
                    return;
                }
                owner.traitModifiedEvent();
                traits.Add(trait);
                try
                {
                    trait.action_on_augmentation_add?.Invoke(owner, trait);
                }
                catch (Exception)
                {
                }
                UpdateForcedTraitMarker(owner.data, trait.id, true);
                owner.data.addFlag(MetaPages.ForceTraitPrefix + trait.id);
                owner.data.removeFlag(MetaPages.BlockTraitPrefix + trait.id);
            }
            else
            {
                if (!traits.Remove(trait))
                {
                    return;
                }
                try
                {
                    trait.action_on_augmentation_remove?.Invoke(owner, trait);
                }
                catch (Exception)
                {
                }
                UpdateForcedTraitMarker(owner.data, trait.id, false);
                owner.data.removeFlag(MetaPages.ForceTraitPrefix + trait.id);
                if (!trait.can_be_removed) owner.data.addFlag(MetaPages.BlockTraitPrefix + trait.id);
            }
            owner.forceRecalcBaseStats();
        }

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
        // 亜種
        // ---------------------------------------------------------------
        // 亜種カテゴリ一覧（編集行は各専用ページ側）
        public static void BuildSubspecies(IEditorUi w, Subspecies sub)
        {
            if (!ValidSub(sub))
            {
                w.AddHeader(L("subspecies", "亜種"));
                w.AddLabel(L("no_subspecies", "亜種が選択されていません。"));
                return;
            }
            w.AddHeader(L("subspecies", "亜種") + ": " + sub.name);
            // ステータス補正は本体画面のアイコンのダブルクリック編集へ
            // 移したため置かず、強制編集だけを残す。
            w.AddButton(L("sub_traits_forced", "特徴（強制）"),
                () => w.ShowPage("subspecies_traits", sub));
            w.AddButton(L("birth_traits_forced", "出生特徴（強制）"),
                () => w.ShowPage("subspecies_birth_traits", sub));
            w.AddButton(L("genes_forced", "遺伝子（強制）"),
                () => w.ShowPage("subspecies_genes", sub));
        }

        private static bool NoSubspecies(IEditorUi w, Subspecies sub)
        {
            if (ValidSub(sub))
            {
                return false;
            }
            w.AddHeader(L("subspecies", "亜種"));
            w.AddLabel(L("no_subspecies", "亜種が選択されていません。"));
            return true;
        }

        // base_stats デルタ（通常 / メタを同一ページに見出しで分ける）
        public static void BuildSubspeciesStats(IEditorUi w, Subspecies sub)
        {
            if (NoSubspecies(w, sub))
            {
                return;
            }
            w.AddHeader(L("stats", "ステータス補正") + ": " + sub.name);
            w.AddSearchRow(s => w.Rebuild());
            w.AddHeader(L("sub_stats", "ステータス補正（通常）"));
            AddSubDeltaRows(w, sub, false);
            w.AddHeader(L("sub_meta_stats", "ステータス補正（メタ）"));
            AddSubDeltaRows(w, sub, true);
        }

        // 亜種特徴（種族フィルタ・対立・未解放を無視する強制編集）
        public static void BuildSubspeciesTraits(IEditorUi w, Subspecies sub)
        {
            if (NoSubspecies(w, sub))
            {
                return;
            }
            w.AddHeader(L("sub_traits_forced", "特徴（強制）") + ": " + sub.name
                + " (" + sub.getTraits().Count + ")");
            w.AddSearchRow(s => w.Rebuild());
            AddMetaTraitRows(w, sub, AssetManager.subspecies_traits);
        }

        // 出生特徴（強制編集）
        public static void BuildSubspeciesBirthTraits(IEditorUi w, Subspecies sub)
        {
            if (NoSubspecies(w, sub))
            {
                return;
            }
            w.AddHeader(L("birth_traits_forced", "出生特徴（強制）") + ": " + sub.name
                + " (" + sub.getActorBirthTraits().getTraits().Count + ")");
            w.AddSearchRow(s => w.Rebuild());
            var birthTraits = new List<ActorTrait>();
            foreach (ActorTrait trait in AssetManager.traits.list)
            {
                if (w.MatchesSearch(TraitName(trait), trait.id))
                {
                    birthTraits.Add(trait);
                }
            }
            CategoryTiles.AddGrouped(w, birthTraits,
                trait => trait.getGroup(),
                trait => sub.getActorBirthTraits().hasTrait(trait),
                (trait, onAfterToggle) =>
                {
                    ActorTrait captured = trait;
                    w.AddToggleTile(TraitName(captured),
                        OfficialUi.SafeSprite(() => captured.getSprite()),
                        OfficialUi.TraitTooltip(captured),
                        () => sub.getActorBirthTraits().hasTrait(captured),
                        v => ForceBirthTrait(sub, captured, v),
                        () => OfficialUi.IconColor(
                            sub.getActorBirthTraits().hasTrait(captured),
                            captured.isAvailable()),
                        () => OfficialUi.FrameColor(
                            sub.getActorBirthTraits().hasTrait(captured),
                            false, !captured.can_be_given),
                        asset: captured,
                        badgeColor: () => !captured.can_be_given
                            ? (Color?)EditorRowButton.FrameWarning
                            : !captured.isAvailable()
                                ? (Color?)Color.black : null,
                        onAfterToggle: onAfterToggle);
                });
        }

        // 遺伝子（強制編集）
        public static void BuildSubspeciesGenes(IEditorUi w, Subspecies sub)
        {
            if (NoSubspecies(w, sub))
            {
                return;
            }
            w.AddHeader(L("genes_forced", "遺伝子（強制）") + ": " + sub.name);
            BuildGenes(w, sub);
        }

        private static void AddSubDeltaRows(IEditorUi w, Subspecies sub, bool meta)
        {
            foreach (BaseStatAsset asset in AssetManager.base_stats_library.list)
            {
                string id = asset.id;
                string name = StatName(asset);
                if (!w.MatchesSearch(name, id))
                {
                    continue;
                }
                float current = meta ? sub.base_stats_meta[id] : sub.base_stats[id];
                float step = (asset.show_as_percents || asset.multiplier
                    || id == "scale" || id == "critical_chance" || id == "damage_range") ? 0.05f : 1f;
                w.AddNumberRow(name + " =" + Fmt(current),
                    () => StatPatch.GetSubDelta(sub, id, meta),
                    v => StatPatch.SetSubDelta(sub, id, meta, v),
                    step);
            }
        }

        /// <summary>
        /// 出生特徴の強制付け外し。通常経路の失敗条件は既所持と対立特徴のみ。
        /// 迂回は private な _traits への直接追加。ロード時は
        /// fillTraitAssetsFromStringList が無条件に全件復元するので維持される。
        /// </summary>
        internal static void ForceBirthTrait(Subspecies sub, ActorTrait trait, bool on)
        {
            if (!ValidSub(sub) || trait == null)
            {
                return;
            }
            SubspeciesActorBirthTraits owner = sub.getActorBirthTraits();
            FieldInfo field = AccessTools.Field(typeof(SubspeciesActorBirthTraits), "_traits");
            HashSet<ActorTrait> traits = field != null
                ? field.GetValue(owner) as HashSet<ActorTrait> : null;
            if (traits == null)
            {
                return;
            }
            if (on)
            {
                traits.Add(trait);
            }
            else
            {
                traits.Remove(trait);
            }
        }

        // ---------------------------------------------------------------
        // 遺伝子（座選択 → 遺伝子選択の2段階）
        // ---------------------------------------------------------------
        private static void BuildGenes(IEditorUi w, Subspecies sub)
        {
            w.AddLabel(L("genes_note",
                "増幅座・空虚座・未解放遺伝子も無理やり置けます。空虚座へ置くと通常座へ変換されます。座を空虚座にすると中の遺伝子は消えます。"));

            for (int ci = 0; ci < sub.nucleus.chromosomes.Count; ci++)
            {
                Chromosome chrom = sub.nucleus.chromosomes[ci];
                Chromosome sizeChrom = chrom;
                int sizeCi = ci;
                w.AddLabel(L("chromosome", "染色体") + " " + (ci + 1)
                    + " (" + chrom.chromosome_type + ", " + chrom.genes.Count + ")");
                // 染色体サイズ（座数）。本体の格子は横6座固定のため6刻み。
                // 公式タイプは tiny12 / small18 / medium24 / big30。
                w.AddNumberRow(L("chromosome_size", "座数（6刻み）"),
                    () => sizeChrom.genes.Count,
                    v =>
                    {
                        ResizeChromosome(sub, sizeChrom, sizeCi, (int)v);
                        w.Rebuild();
                    },
                    6f, MinLoci, MaxLoci);
                // 本体の格子と同じ横6座
                w.BeginTileGrid(6);
                for (int li = 0; li < chrom.genes.Count; li++)
                {
                    GeneAsset gene = chrom.genes[li];
                    LocusType locus = chrom.getLocusType(li);
                    int capturedChrom = ci;
                    int capturedLocus = li;
                    bool selected = _geneSubId == sub.id
                        && _geneChromIndex == ci && _geneLocusIndex == li;
                    GeneAsset capturedGene = gene;
                    // 座種別はバッジ色（増幅=赤・空虚=灰）で示し、
                    // ラベルは座番号と遺伝子名だけにする
                    w.AddIconTile("#" + li,
                        OfficialUi.SafeSprite(() => capturedGene.getSprite()),
                        OfficialUi.IconColor(selected, capturedGene.isAvailable()),
                        OfficialUi.FrameColor(selected, false, !capturedGene.can_be_given),
                        OfficialUi.TraitTooltip(capturedGene),
                        () =>
                        {
                            _geneSubId = sub.id;
                            _geneChromIndex = capturedChrom;
                            _geneLocusIndex = capturedLocus;
                            w.Rebuild();
                        },
                        asset: capturedGene,
                        badgeColor: locus == LocusType.Amplifier
                            ? (Color?)EditorRowButton.FrameRemove
                            : locus == LocusType.Empty
                                ? (Color?)Color.gray : null);
                }
                w.EndTileGrid();
            }

            // 染色体の追加・削除（通常は不可）
            w.AddButton(L("add_chromosome", "染色体を追加"), () =>
            {
                sub.nucleus.addChromosome(new Chromosome("chromosome_medium", true));
                GenesChanged(sub);
                w.Rebuild();
            });
            if (sub.nucleus.chromosomes.Count > 1)
            {
                w.AddButton(L("remove_chromosome", "最後の染色体を削除"), () =>
                {
                    sub.nucleus.chromosomes.RemoveAt(sub.nucleus.chromosomes.Count - 1);
                    // 選択中だった染色体が消えたら選択も外す。残すと
                    // 直後に染色体を追加したとき以前の選択座が復活する
                    if (_geneSubId == sub.id
                        && _geneChromIndex >= sub.nucleus.chromosomes.Count)
                    {
                        _geneChromIndex = -1;
                        _geneLocusIndex = -1;
                    }
                    GenesChanged(sub);
                    w.Rebuild();
                });
            }

            // 選択中の座への遺伝子選択
            if (_geneSubId != sub.id
                || _geneChromIndex < 0 || _geneChromIndex >= sub.nucleus.chromosomes.Count)
            {
                w.AddLabel(L("select_locus", "座を選んでください。"));
                return;
            }
            Chromosome selectedChrom = sub.nucleus.chromosomes[_geneChromIndex];
            if (_geneLocusIndex < 0 || _geneLocusIndex >= selectedChrom.genes.Count)
            {
                w.AddLabel(L("select_locus", "座を選んでください。"));
                return;
            }
            w.AddHeader(L("selected_locus", "選択中の座") + ": #"
                + _geneLocusIndex + " " + TraitName(selectedChrom.genes[_geneLocusIndex]));

            // 座種別の強制変換
            w.AddButton(L("locus_to_standard", "座を通常座にする"),
                () => { SetLocusType(sub, selectedChrom, _geneLocusIndex, LocusType.Standard); w.Rebuild(); });
            w.AddButton(L("locus_to_amplifier", "座を増幅座にする"),
                () => { SetLocusType(sub, selectedChrom, _geneLocusIndex, LocusType.Amplifier); w.Rebuild(); });
            w.AddButton(L("locus_to_empty", "座を空虚座にする"),
                () => { SetLocusType(sub, selectedChrom, _geneLocusIndex, LocusType.Empty); w.Rebuild(); });
            w.AddButton(L("clear_gene", "遺伝子を外す（空にする）"), () =>
            {
                GeneAsset empty = AssetManager.gene_library.get("empty");
                if (empty != null)
                {
                    ForceSetGene(sub, selectedChrom, _geneLocusIndex, empty);
                }
                w.Rebuild();
            });

            // 検索は候補グリッド直上（座一覧の上だと対象が分かりにくい）
            w.AddSearchRow(s => w.Rebuild());
            w.BeginTileGrid(8);
            foreach (GeneAsset gene in AssetManager.gene_library.list)
            {
                string name = TraitName(gene);
                if (!w.MatchesSearch(name, gene.id))
                {
                    continue;
                }
                GeneAsset captured = gene;
                bool currentGene = selectedChrom.genes[_geneLocusIndex] == captured;
                w.AddIconTile(name,
                    OfficialUi.SafeSprite(() => captured.getSprite()),
                    OfficialUi.IconColor(currentGene, captured.isAvailable()),
                    OfficialUi.FrameColor(currentGene, false, !captured.can_be_given),
                    OfficialUi.TraitTooltip(captured),
                    () =>
                    {
                        ForceSetGene(sub, selectedChrom, _geneLocusIndex, captured);
                        w.Rebuild();
                    },
                    asset: captured,
                    badgeColor: !captured.can_be_given
                        ? (Color?)EditorRowButton.FrameWarning
                        : !captured.isAvailable()
                            ? (Color?)Color.black : null);
            }
            w.EndTileGrid();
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
                if (_geneSubId == sub.id && _geneChromIndex == chromIndex
                    && _geneLocusIndex >= loci)
                {
                    _geneLocusIndex = -1;
                }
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
                if (actor == null || pData == null
                    || pData.saved_items == null || pData.saved_items.Count == 0)
                {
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
            if (UnitPages.BypassProfessionLock || __instance.data == null)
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
