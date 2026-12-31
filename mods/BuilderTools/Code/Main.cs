using System;
using NeoModLoader.api;

namespace BuilderTools
{
    /// <summary>
    /// 建造物コンストラクタ・種類別取り壊し・移動・道路ブラシ。
    /// AnarchyMod から分離したツール群で、単体でも通常ルール下で
    /// 動く。AnarchyMod 併用時は、配置が本体 canBuildFrom を通る
    /// ため制限解除の設定が自然に効く（ハード依存なし）。
    /// 設定項目は持たない。
    /// </summary>
    public class Main : BasicMod<Main>
    {
        protected override void OnModLoad()
        {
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
