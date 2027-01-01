using System;
using System.Collections.Generic;
using System.Reflection;
using NeoModLoader.api;

namespace UnlockAll
{
    public class Main : BasicMod<Main>
    {
        private const string Group = "unlock_all";

        private bool _configWarningShown;

        protected override void OnModLoad()
        {
            RunUnlock();
        }

        // 他MODが OnModLoad / Init で登録した要素も拾えるよう、
        // 全MODの初期化後に1回だけ再実行する（解放処理自体は冪等）。
        public override void PostInit()
        {
            base.PostInit();
            RunUnlock();
        }

        private void RunUnlock()
        {
            try
            {
                UnlockAll();
            }
            catch (Exception e)
            {
                LogError("Unlock failed: " + e);
            }
        }

        private void UnlockAll()
        {
            if (GameProgress.instance == null)
            {
                GameProgress.init();
            }
            GameProgressData data = GetProgressData();
            if (data == null)
            {
                LogError("GameProgressData is not available, skipping unlock.");
                return;
            }

            bool unlockAchievements = IsEnabled("unlock_achievements");
            bool unlockLinked = IsEnabled("unlock_linked_achievements");

            int added = 0;
            var newAchievements = new List<string>();
            if (unlockAchievements)
            {
                added += AddAll(data.achievements, AssetManager.achievements, newAchievements);
            }

            // 実績連動の要素は進行データの HashSet ではなく実績の解放状態で
            // 判定されるため、カテゴリだけONでは解放されない。実績自体の解放を
            // 望まない選択を壊さないよう、連動分は専用設定がONのときだけ、
            // 有効なカテゴリに必要な実績に限って解放する。
            var requiredAchievements = new HashSet<string>();

            if (IsEnabled("unlock_traits"))
            {
                added += AddAllCollectingLinked(data.unlocked_traits_actor, AssetManager.traits, requiredAchievements);
                added += AddAllCollectingLinked(data.unlocked_traits_culture, AssetManager.culture_traits, requiredAchievements);
                added += AddAllCollectingLinked(data.unlocked_traits_language, AssetManager.language_traits, requiredAchievements);
                added += AddAllCollectingLinked(data.unlocked_traits_subspecies, AssetManager.subspecies_traits, requiredAchievements);
                added += AddAllCollectingLinked(data.unlocked_traits_clan, AssetManager.clan_traits, requiredAchievements);
                added += AddAllCollectingLinked(data.unlocked_traits_kingdom, AssetManager.kingdoms_traits, requiredAchievements);
                added += AddAllCollectingLinked(data.unlocked_traits_religion, AssetManager.religion_traits, requiredAchievements);
            }
            if (IsEnabled("unlock_equipment"))
            {
                added += AddAllCollectingLinked(data.unlocked_equipment, AssetManager.items, requiredAchievements);
                SyncEquipmentPools(data);
            }
            if (IsEnabled("unlock_genes"))
            {
                added += AddAllCollectingLinked(data.unlocked_genes, AssetManager.gene_library, requiredAchievements);
            }
            if (IsEnabled("unlock_actors"))
            {
                added += AddAllCollectingLinked(data.unlocked_actors, AssetManager.actor_library, requiredAchievements);
            }
            if (IsEnabled("unlock_plots"))
            {
                added += AddAllCollectingLinked(data.unlocked_plots, AssetManager.plots_library, requiredAchievements);
            }

            if (!unlockAchievements && unlockLinked && data.achievements != null)
            {
                foreach (string achievementId in requiredAchievements)
                {
                    if (data.achievements.Add(achievementId))
                    {
                        added++;
                        newAchievements.Add(achievementId);
                    }
                }
            }

            if (added > 0)
            {
                GameProgress.saveData();
            }
            if (newAchievements.Count > 0)
            {
                TriggerSteamAchievements(newAchievements);
            }
            LogInfo("Unlocked " + added + " new entries.");
        }

        // AssetLibrary.list にはテンプレート ($...$) が含まれないが、念のため除外する。
        // BaseUnlockableAsset.unlock() は解放通知を1件ずつ出すため使わず、
        // GameProgressData の HashSet へ直接追加する。
        private static int AddAll<T>(HashSet<string> target, AssetLibrary<T> library,
            List<string> addedIds = null) where T : Asset
        {
            if (target == null || library == null)
            {
                return 0;
            }
            int added = 0;
            foreach (T asset in library.list)
            {
                if (asset == null || string.IsNullOrEmpty(asset.id) || asset.id.StartsWith("$"))
                {
                    continue;
                }
                if (target.Add(asset.id))
                {
                    added++;
                    addedIds?.Add(asset.id);
                }
            }
            return added;
        }

        // 実績連動要素については、必要な実績IDを集める。
        private static int AddAllCollectingLinked<T>(HashSet<string> target, AssetLibrary<T> library,
            HashSet<string> requiredAchievements) where T : BaseUnlockableAsset
        {
            if (target == null || library == null)
            {
                return 0;
            }
            int added = 0;
            foreach (T asset in library.list)
            {
                if (asset == null || string.IsNullOrEmpty(asset.id) || asset.id.StartsWith("$"))
                {
                    continue;
                }
                if (asset.unlocked_with_achievement && !string.IsNullOrEmpty(asset.achievement_id))
                {
                    requiredAchievements.Add(asset.achievement_id);
                }
                if (target.Add(asset.id))
                {
                    added++;
                }
            }
            return added;
        }

        // 装備の抽選プール（pot_*_unlocked）は本体の初期化時に進行データから
        // 構築されるため、HashSet へ直接追加しただけでは初回導入セッション中
        // だけプールに反映されない。ItemAsset.unlock() は通知を1件ずつ出すため
        // 使わず、本体の fillUnlockedPools() と同じ登録だけをここで行う。
        private static void SyncEquipmentPools(GameProgressData data)
        {
            if (data.unlocked_equipment == null || AssetManager.items == null)
            {
                return;
            }
            foreach (EquipmentAsset item in AssetManager.items.list)
            {
                if (item == null || string.IsNullOrEmpty(item.id) ||
                    !data.unlocked_equipment.Contains(item.id))
                {
                    continue;
                }
                if (item.is_pool_weapon)
                {
                    if (!AssetManager.items.pot_weapon_assets_unlocked.Contains(item))
                    {
                        AssetManager.items.pot_weapon_assets_unlocked.Add(item);
                    }
                }
                else if (!string.IsNullOrEmpty(item.group_id))
                {
                    Dictionary<string, List<EquipmentAsset>> pools =
                        AssetManager.items.pot_equipment_by_groups_unlocked;
                    if (!pools.TryGetValue(item.group_id, out List<EquipmentAsset> list))
                    {
                        list = new List<EquipmentAsset>();
                        pools.Add(item.group_id, list);
                    }
                    if (!list.Contains(item))
                    {
                        list.Add(item);
                    }
                }
            }
        }

        private bool IsEnabled(string itemId)
        {
            try
            {
                ModConfig config = GetConfig();
                if (config == null)
                {
                    WarnConfigUnreadable();
                    return false;
                }
                return config[Group][itemId].BoolVal;
            }
            catch (Exception)
            {
                // 解放は永続化され元に戻せないため、設定が読めない場合は
                // 解放しない側に倒す。
                WarnConfigUnreadable();
                return false;
            }
        }

        private void WarnConfigUnreadable()
        {
            if (_configWarningShown)
            {
                return;
            }
            _configWarningShown = true;
            LogWarning("Config is not readable, skipping unlock. " +
                "Check default_config.json and the mod config.");
        }

        // SteamAchievements は internal のためリフレクションで呼ぶ。
        // AchievementLibrary.unlock() 経由だと実績ごとにポップアップが出るため使わない。
        // TriggerAchievement はSteam初期化完了後に実行されるよう本体側で待機する。
        private static void TriggerSteamAchievements(List<string> achievementIds)
        {
            try
            {
                Type type = typeof(GameProgress).Assembly.GetType("SteamAchievements");
                MethodInfo method = type?.GetMethod("TriggerAchievement",
                    BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                if (method == null)
                {
                    return;
                }
                bool warned = false;
                foreach (string achievementId in achievementIds)
                {
                    try
                    {
                        method.Invoke(null, new object[] { achievementId });
                    }
                    catch (Exception e)
                    {
                        // 他MODの独自実績ID等で1件失敗しても、残りの実績を
                        // スキップしない。警告は最初の1回だけ出す。
                        if (!warned)
                        {
                            warned = true;
                            LogWarning("Failed to trigger a Steam achievement: " +
                                (e.InnerException?.Message ?? e.Message));
                        }
                    }
                }
            }
            catch (Exception e)
            {
                LogWarning("Failed to trigger Steam achievements: " + e.Message);
            }
        }

        // GameProgress.data は internal のため、publicized アセンブリ前提の
        // 直接アクセスではなくリフレクションで取得する。
        private static GameProgressData GetProgressData()
        {
            if (GameProgress.instance == null)
            {
                return null;
            }
            FieldInfo field = typeof(GameProgress).GetField(
                "data", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            return field?.GetValue(GameProgress.instance) as GameProgressData;
        }
    }
}
