using System;
using HarmonyLib;
using UnityEngine;

namespace AllEditor
{
    /// <summary>
    /// AI の仕事選択（Actor.nextJobActor）の null ガード。
    ///
    /// 本体は「知性のある亜種（has_sapience）なら、その種族アセットに
    /// job_baby / job_citizen / job_attacker / job_kingdom が定義済み」
    /// という前提で、配列を無条件に GetRandom() する。市民系の仕事配列は
    /// setSimpleCivSettings() を通った文明種族にしか無く、船（$boat$ 系は
    /// job = ["decision"] のみ）や動物は null のまま。
    ///
    /// AllEditor で船ユニットの亜種を別の種族（知性あり）の亜種へ
    /// 付け替えたり、船の亜種へ知性系の特徴を付けたりすると、
    /// isSapient() が true になり、都市所属なら job_citizen（戦士なら
    /// job_attacker）、幼体なら job_baby、文明王国所属なら job_kingdom の
    /// null 配列を引いて NullReferenceException になる。操作（possessed）中は
    /// AI 更新が止まるため発症せず、操作解除で AI が再開した瞬間に
    /// 毎フレーム例外が出てシミュレーションが進まなくなる（実機で確認）。
    ///
    /// ここでは本体の選択順序をそのままに、null / 空配列と未登録の
    /// 仕事 ID を弾き、種族本来の job 配列（船なら "decision" で船の
    /// 意思決定 AI がそのまま回る）→ 文脈ごとの既定仕事、の順に
    /// フォールバックする。既に壊れた状態のユニットがセーブに残っていても、
    /// 読み直して AI が再開すれば止まらずに済む。
    /// </summary>
    [HarmonyPatch(typeof(Actor), "nextJobActor")]
    internal static class ActorNextJobGuardPatch
    {
        private static bool Prefix(Actor pActor, ref string __result)
        {
            try
            {
                __result = SafeNextJob(pActor);
            }
            catch (Exception)
            {
                // ガード自体で落とさない。汎用の意思決定仕事へ倒す
                __result = "decision";
            }
            return false;
        }

        private static string SafeNextJob(Actor actor)
        {
            if (actor == null || actor.asset == null)
            {
                return "decision";
            }
            if (actor.isEgg())
            {
                return "egg";
            }
            ActorAsset asset = actor.asset;
            if (actor.isSapient())
            {
                if (actor.isBaby())
                {
                    return Pick(asset.job_baby)
                        ?? Pick(asset.job)
                        ?? "decision";
                }
                if (actor.hasCity())
                {
                    if (actor.isProfession(UnitProfession.Warrior))
                    {
                        return Pick(asset.job_attacker)
                            ?? Pick(asset.job)
                            ?? "attacker";
                    }
                    return Pick(asset.job_citizen)
                        ?? Pick(asset.job)
                        ?? "unit_citizen";
                }
                if (actor.isKingdomCiv())
                {
                    return Pick(asset.job_kingdom)
                        ?? Pick(asset.job)
                        ?? "decision";
                }
            }
            return Pick(asset.job) ?? "decision";
        }

        // null / 空配列 / 未登録 ID は「無し」として扱う。
        // 未登録 ID を返すと AiSystem.setJob で job が null になり、
        // updateNewBehJob が job.tasks を触って落ちるためここで弾く。
        private static string Pick(string[] jobs)
        {
            if (jobs == null || jobs.Length == 0)
            {
                return null;
            }
            string id = jobs[UnityEngine.Random.Range(0, jobs.Length)];
            if (string.IsNullOrEmpty(id)
                || AssetManager.job_actor == null
                || AssetManager.job_actor.get(id) == null)
            {
                // 選んだ1件が未登録でも、登録済みのものがあればそちらを使う
                foreach (string candidate in jobs)
                {
                    if (!string.IsNullOrEmpty(candidate)
                        && AssetManager.job_actor != null
                        && AssetManager.job_actor.get(candidate) != null)
                    {
                        return candidate;
                    }
                }
                return null;
            }
            return id;
        }
    }
}
