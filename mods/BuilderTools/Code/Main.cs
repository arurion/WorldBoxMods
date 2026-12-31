using System;
using System.Reflection;
using HarmonyLib;
using NeoModLoader.api;

namespace BuilderTools
{
    /// <summary>
    /// 建造物コンストラクタ・種類別取り壊し・移動・道路ブラシ・
    /// 畑ブラシ。
    /// AnarchyMod から分離したツール群で、単体でも通常ルール下で
    /// 動く。AnarchyMod 併用時は、配置が本体 canBuildFrom を通る
    /// ため制限解除の設定が自然に効く（ハード依存なし）。
    /// 設定項目は持たない。
    /// </summary>
    public class Main : BasicMod<Main>
    {
        protected override void OnModLoad()
        {
            // 移動ツールの選択表示用パッチ。PatchAll は1件失敗すると
            // 残りも止まるため、クラス単位で適用する。
            Harmony harmony = new Harmony(GetDeclaration().UID);
            foreach (Type type in Assembly.GetExecutingAssembly().GetTypes())
            {
                if (type.GetCustomAttributes(typeof(HarmonyPatch), false).Length == 0)
                {
                    continue;
                }
                try
                {
                    harmony.CreateClassProcessor(type).Patch();
                }
                catch (Exception e)
                {
                    LogError("Failed to apply BuilderTools patch " + type.Name + ": " + e);
                }
            }
            try
            {
                BuilderToolset.Init();
            }
            catch (Exception e)
            {
                LogError("Failed to init BuilderTools tools: " + e);
            }
        }
    }
}
