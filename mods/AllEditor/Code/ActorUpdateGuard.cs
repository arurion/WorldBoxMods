using HarmonyLib;

namespace AllEditor
{
    /// <summary>
    /// 破棄済み Actor がバッチ更新に残った場合の null ガード。
    ///
    /// Actor.Dispose() は asset と current_tile（BaseMapObject.Dispose）
    /// を null にするが、バッチ側の配列から外れる前に更新ジョブが
    /// 回ると、u5_curTileAction（current_tile.Type）と
    /// precalcMovementSpeed（asset / current_tile）が
    /// NullReferenceException を繰り返し、エラーコンソールが
    /// 「YOU SHOULD RESTART THE GAME」になる（実機で1302回繰り返しを確認。
    /// スタック内にMODフレームは無く、本体側の前提崩れ）。
    ///
    /// asset か current_tile が null の Actor は破棄済みとみなし、
    /// その回の更新だけを飛ばす。通常の Actor には影響しない。
    /// </summary>
    [HarmonyPatch(typeof(Actor), "u5_curTileAction")]
    internal static class ActorTileActionGuardPatch
    {
        private static bool Prefix(Actor __instance)
        {
            return __instance != null
                && __instance.asset != null
                && __instance.current_tile != null;
        }
    }

    [HarmonyPatch(typeof(Actor), "precalcMovementSpeed")]
    internal static class ActorMovementSpeedGuardPatch
    {
        private static bool Prefix(Actor __instance)
        {
            return __instance != null
                && __instance.asset != null
                && __instance.current_tile != null;
        }
    }
}
