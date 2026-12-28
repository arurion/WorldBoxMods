using System;
using System.Collections.Generic;
using System.Reflection;
using NeoModLoader.api;

namespace UnlockAll
{
    public class Main : BasicMod<Main>
    {
        private const string Group = "unlock_all";

        protected override void OnModLoad()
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

            int added = 0;
            if (IsEnabled("unlock_achievements"))
            {
                added += AddAll(data.achievements, AssetManager.achievements);
            }
            if (IsEnabled("unlock_traits"))
            {
                added += AddAll(data.unlocked_traits_actor, AssetManager.traits);
                added += AddAll(data.unlocked_traits_culture, AssetManager.culture_traits);
                added += AddAll(data.unlocked_traits_language, AssetManager.language_traits);
                added += AddAll(data.unlocked_traits_subspecies, AssetManager.subspecies_traits);
                added += AddAll(data.unlocked_traits_clan, AssetManager.clan_traits);
                added += AddAll(data.unlocked_traits_kingdom, AssetManager.kingdoms_traits);
                added += AddAll(data.unlocked_traits_religion, AssetManager.religion_traits);
            }
            if (IsEnabled("unlock_equipment"))
            {
                added += AddAll(data.unlocked_equipment, AssetManager.items);
            }
            if (IsEnabled("unlock_genes"))
            {
                added += AddAll(data.unlocked_genes, AssetManager.gene_library);
            }
            if (IsEnabled("unlock_actors"))
            {
                added += AddAll(data.unlocked_actors, AssetManager.actor_library);
            }
            if (IsEnabled("unlock_plots"))
            {
                added += AddAll(data.unlocked_plots, AssetManager.plots_library);
            }

            if (added > 0)
            {
                GameProgress.saveData();
            }
            LogInfo("Unlocked " + added + " new entries.");
        }

        // AssetLibrary.list にはテンプレート ($...$) が含まれないが、念のため除外する。
        // BaseUnlockableAsset.unlock() は解放通知を1件ずつ出すため使わず、
        // GameProgressData の HashSet へ直接追加する。
        private static int AddAll<T>(HashSet<string> target, AssetLibrary<T> library) where T : Asset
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
                }
            }
            return added;
        }

        private bool IsEnabled(string itemId)
        {
            try
            {
                ModConfig config = GetConfig();
                if (config == null)
                {
                    return true;
                }
                return config[Group][itemId].BoolVal;
            }
            catch (Exception)
            {
                // 設定が読めない場合は既定 (全ON) として扱う
                return true;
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
