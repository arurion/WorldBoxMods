using System;
using HarmonyLib;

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

        public static float GetDelta(Actor actor, string statId)
        {
            if (actor == null || actor.data == null) return 0f;
            return actor.data[Prefix + statId];
        }

        public static void SetDelta(Actor actor, string statId, float value)
        {
            if (actor == null || actor.data == null) return;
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
                if (asset.multiplier && !string.IsNullOrEmpty(asset.main_stat_to_multiply))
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
            actor.stats.normalize();
            // 現在値を最大値に合わせて再クランプ
            if (actor.getHealth() > actor.getMaxHealth())
            {
                actor.setHealth(actor.getMaxHealth());
            }
            actor.target_scale = actor.stats["scale"];
        }

        internal static void ApplySubspeciesDelta(Subspecies sub)
        {
            if (sub == null || sub.data == null || sub.data.custom_data_float == null)
            {
                return;
            }
            foreach (var pair in sub.data.custom_data_float.dict)
            {
                if (pair.Value == 0f)
                {
                    continue;
                }
                if (pair.Key.StartsWith(SubMetaPrefix))
                {
                    string statId = pair.Key.Substring(SubMetaPrefix.Length);
                    if (AssetManager.base_stats_library.get(statId) != null)
                    {
                        sub.base_stats_meta[statId] = sub.base_stats_meta[statId] + pair.Value;
                    }
                }
                else if (pair.Key.StartsWith(SubPrefix))
                {
                    string statId = pair.Key.Substring(SubPrefix.Length);
                    if (AssetManager.base_stats_library.get(statId) != null)
                    {
                        sub.base_stats[statId] = sub.base_stats[statId] + pair.Value;
                    }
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
