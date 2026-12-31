using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace AllEditor
{
    /// <summary>
    /// 個体・亜種のステータス補正デルタを custom_data_float に保持し、
    /// 再計算のたびに合成へ割り込ませる。
    /// custom_data はセーブに残るため、補正はセーブ/ロードを跨いで維持される。
    /// </summary>
    public static class StatPatch
    {
        public const string Prefix = "alleditor_stat_";
        public const string SubPrefix = "alleditor_substat_";
        public const string SubMetaPrefix = "alleditor_submeta_";

        /// <summary>
        /// デルタの絶対値上限。巨大な有限値をそのまま保存すると合成時に
        /// ステータスが Infinity 化し得るため、有限範囲へクランプする。
        /// ゲーム内のどのステータスに対しても実質無限大として十分な値。
        /// </summary>
        internal const float MaxDeltaMagnitude = 1e30f;

        /// <summary>
        /// 保存してよいデルタへ整える。NaN / Infinity は拒否（false）、
        /// 巨大な有限値は上限へクランプする。
        /// </summary>
        private static bool SanitizeDelta(float value, out float sanitized)
        {
            sanitized = 0f;
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                return false;
            }
            sanitized = Mathf.Clamp(value,
                -MaxDeltaMagnitude, MaxDeltaMagnitude);
            return true;
        }

        public static float GetDelta(Actor actor, string statId)
        {
            if (actor == null || actor.data == null) return 0f;
            return actor.data[Prefix + statId];
        }

        public static void SetDelta(Actor actor, string statId, float value)
        {
            if (actor == null || actor.data == null) return;
            if (!SanitizeDelta(value, out value)) return;
            if (value == 0f)
            {
                actor.data.removeFloat(Prefix + statId);
            }
            else
            {
                actor.data.set(Prefix + statId, value);
            }
            actor.setStatsDirty();
            actor.updateStats();
        }

        public static float GetSubDelta(Subspecies sub, string statId, bool meta)
        {
            if (sub == null || sub.data == null) return 0f;
            return sub.data[(meta ? SubMetaPrefix : SubPrefix) + statId];
        }

        public static void SetSubDelta(Subspecies sub, string statId, bool meta, float value)
        {
            if (sub == null || sub.data == null) return;
            if (!SanitizeDelta(value, out value)) return;
            string key = (meta ? SubMetaPrefix : SubPrefix) + statId;
            if (value == 0f)
            {
                sub.data.removeFloat(key);
            }
            else
            {
                sub.data.set(key, value);
            }
            sub.forceRecalcBaseStats();
        }

        internal static void ApplyActorDelta(Actor actor)
        {
            if (actor == null || actor.data == null || actor.data.custom_data_float == null)
            {
                return;
            }
            // 適用順を決定的にする: 乗算デルタを先に本体合成済みの値へ
            // 掛け、通常デルタはその後で最終値へ加算する。辞書順に混ぜると
            // 同じ対象（例: health と multiplier_health）の組み合わせで
            // 通常デルタ分まで乗算されるかどうかが不定になり、
            // NativeDirect.SetActorStat の逆算も合わなくなる。
            // なお本体 checkMultipliers() は特性等の乗算を加算合成
            // （T*(1+m)）するのに対し、ここでは本体合成後の値へ掛けるため
            // 特性乗算とは複利（T*(1+m)*(1+d)）になる。本体途中へ割り込む
            // Transpiler なしでは checkMultipliers 前の値（レベル補正・
            // intelligence 由来 mana・warfare 由来 damage・isBaby 半減の
            // 前後関係を含む）を対象ごとに復元できないため、この差は残る。
            for (int pass = 0; pass < 2; pass++)
            {
                foreach (var pair in actor.data.custom_data_float.dict)
                {
                    if (!pair.Key.StartsWith(Prefix) || pair.Value == 0f)
                    {
                        continue;
                    }
                    string statId = pair.Key.Substring(Prefix.Length);
                    BaseStatAsset asset = AssetManager.base_stats_library.get(statId);
                    if (asset == null)
                    {
                        continue;
                    }
                    bool isMultiplier = asset.multiplier
                        && !string.IsNullOrEmpty(asset.main_stat_to_multiply);
                    if ((pass == 0) != isMultiplier)
                    {
                        continue;
                    }
                    if (isMultiplier)
                    {
                        // checkMultipliers は済んでいるため対象へ自前換算する
                        string target = asset.main_stat_to_multiply;
                        actor.stats[target] = actor.stats[target] + actor.stats[target] * pair.Value;
                        actor.stats[statId] = actor.stats[statId] + pair.Value;
                    }
                    else
                    {
                        actor.stats[statId] = actor.stats[statId] + pair.Value;
                    }
                }
            }
            actor.stats.normalize();
            // 現在値を最大値に合わせて再クランプ（本体 updateStats 末尾と
            // 同じ項目。デルタで最大値を下げた場合に現在値が超えたまま
            // 残らないようにする）
            if (actor.getHealth() > actor.getMaxHealth())
            {
                actor.setMaxHealth();
            }
            if (actor.getHappiness() > actor.getMaxHappiness())
            {
                actor.setMaxHappiness();
            }
            if (actor.getStamina() > actor.getMaxStamina())
            {
                actor.setMaxStamina();
            }
            if (actor.getMana() > actor.getMaxMana())
            {
                actor.setMaxMana();
            }
            // 栄養は本体 updateStats のクランプ対象外。亜種 meta
            // デルタで最大栄養を下げると現在栄養が最大を超えたまま
            // 残り空腹判定が狂うため、ここで合わせる。
            if (actor.getNutrition() > actor.getMaxNutrition())
            {
                actor.setNutrition(actor.getMaxNutrition());
            }
            actor.target_scale = actor.stats["scale"];
            if (actor.attack_timer > actor.getAttackCooldown())
            {
                actor.attack_timer = actor.getAttackCooldown();
            }
        }

        // Subspecies.recalcBaseStats の後処理（最低値・代謝キャッシュ・
        // 年齢関連）は private のため、デルタ適用後に必要な分だけ再実行する
        private static readonly AccessTools.FieldRef<Subspecies, int>
            CachedMetabolicRateRef =
                AccessTools.FieldRefAccess<Subspecies, int>("_cached_metabolic_rate");
        private static readonly MethodInfo CalculateAgeRelatedStatsMethod =
            AccessTools.Method(typeof(Subspecies), "calculateAgeRelatedStats");

        internal static void ApplySubspeciesDelta(Subspecies sub)
        {
            if (sub == null || sub.data == null || sub.data.custom_data_float == null)
            {
                return;
            }
            bool hasBaseDelta = false;
            // 1) base_stats 側デルタ（lifespan / metabolic_rate 等）を先に適用
            foreach (var pair in sub.data.custom_data_float.dict)
            {
                if (pair.Value == 0f || pair.Key.StartsWith(SubMetaPrefix)
                    || !pair.Key.StartsWith(SubPrefix))
                {
                    continue;
                }
                string statId = pair.Key.Substring(SubPrefix.Length);
                if (AssetManager.base_stats_library.get(statId) != null)
                {
                    sub.base_stats[statId] = sub.base_stats[statId] + pair.Value;
                    hasBaseDelta = true;
                }
            }
            if (hasBaseDelta)
            {
                // 本体 recalcBaseStats の後処理をデルタ込みで再適用する。
                // 最低値: 負デルタで health 等が 0 以下にならないように
                sub.base_stats["health"] = Mathf.Max(sub.base_stats["health"], 1f);
                sub.base_stats["damage"] = Mathf.Max(sub.base_stats["damage"], 1f);
                sub.base_stats["lifespan"] = Mathf.Max(sub.base_stats["lifespan"], 1f);
                sub.base_stats["speed"] = Mathf.Max(sub.base_stats["speed"], 1f);
                // 代謝キャッシュ: getMetabolicRate() が返す値へ反映
                CachedMetabolicRateRef(sub) = (int)Mathf.Max(
                    SimGlobals.m.base_metabolic_rate, sub.base_stats["metabolic_rate"]);
                // 年齢関連: lifespan デルタを age_adult / age_breeding へ波及。
                // meta デルタより前に実行しないと、age_adult 等への
                // meta デルタが上書きで消えてしまう
                if (CalculateAgeRelatedStatsMethod != null)
                {
                    CalculateAgeRelatedStatsMethod.Invoke(sub, null);
                }
            }
            // 2) base_stats_meta 側デルタは再計算の上へ加算する
            foreach (var pair in sub.data.custom_data_float.dict)
            {
                if (pair.Value == 0f || !pair.Key.StartsWith(SubMetaPrefix))
                {
                    continue;
                }
                string statId = pair.Key.Substring(SubMetaPrefix.Length);
                if (AssetManager.base_stats_library.get(statId) != null)
                {
                    sub.base_stats_meta[statId] = sub.base_stats_meta[statId] + pair.Value;
                }
            }
        }
    }

    [HarmonyPatch(typeof(Actor), "updateStats")]
    internal static class ActorUpdateStatsPatch
    {
        private static void Prefix(Actor __instance, out bool __state)
        {
            __state = __instance.isStatsDirty() && __instance.isAlive();
        }

        private static void Postfix(Actor __instance, bool __state)
        {
            if (!__state)
            {
                return;
            }
            try
            {
                StatPatch.ApplyActorDelta(__instance);
            }
            catch (Exception)
            {
                // 並行ジョブ内でも呼ばれるため例外は握り潰す
            }
        }
    }

    [HarmonyPatch(typeof(Subspecies), "recalcBaseStats")]
    internal static class SubspeciesRecalcPatch
    {
        private static void Postfix(Subspecies __instance)
        {
            try
            {
                StatPatch.ApplySubspeciesDelta(__instance);
            }
            catch (Exception)
            {
            }
        }
    }
}
