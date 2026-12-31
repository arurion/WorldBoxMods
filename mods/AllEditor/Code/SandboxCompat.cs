using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace AllEditor
{
    /// <summary>
    /// Sandbox MOD との互換ガード。
    ///
    /// Sandbox の遺伝子ステータス入力（ForcedGeneInput）は、入力欄等の
    /// 参照を static フィールドに保持する。亜種ウィンドウが作り直されると
    /// その参照先が破棄済みオブジェクトのまま残り、ステータスアイコンを
    /// クリックするたびに NullReferenceException が出る（実機で24回連続）。
    ///
    /// Sandbox のコードは書き換えず、存在する場合だけリフレクションで
    /// 対象メソッドへ Prefix ガードを付ける。参照が死んでいたら、生きている
    /// インスタンスの子要素から static 参照を張り直して機能を復活させ、
    /// 復活できなければ元の処理をスキップしてエラーを止める。
    /// </summary>
    internal static class SandboxCompat
    {
        private static Type _inputType;
        private static FieldInfo _inputFieldField;
        private static FieldInfo _iconImageField;
        private static FieldInfo _unlockButtonField;
        private static FieldInfo _unlockPlaceholderField;
        private static FieldInfo _selectedStatField;
        private static FieldInfo _initializedField;

        // 冪等化用: 付け終わったメソッド名と、直近にログした成否。
        // OnModLoad 時点で Sandbox のアセンブリがまだ読み込まれていない
        // 場合があるため PostInit でも再試行し、既に付いているものは
        // 二重に付けない。
        private static readonly HashSet<string> PatchedMethods =
            new HashSet<string>();
        private static string _lastLoggedOutcome;

        private static void LogOutcome(string outcome, bool warning)
        {
            if (_lastLoggedOutcome == outcome)
            {
                return;
            }
            _lastLoggedOutcome = outcome;
            if (warning)
            {
                Debug.LogWarning("[AllEditor] Sandbox compat: " + outcome);
            }
            else
            {
                Debug.Log("[AllEditor] Sandbox compat: " + outcome);
            }
        }

        internal static void TryInstall(Harmony harmony)
        {
            if (harmony == null)
            {
                return;
            }
            try
            {
                if (_inputType == null)
                {
                    foreach (Assembly assembly in
                        AppDomain.CurrentDomain.GetAssemblies())
                    {
                        _inputType =
                            assembly.GetType("Sandbox.UI.ForcedGeneInput");
                        if (_inputType != null)
                        {
                            break;
                        }
                    }
                }
                if (_inputType == null)
                {
                    LogOutcome("Sandbox not found, guard not installed.",
                        false);
                    return;
                }
                const BindingFlags flags = BindingFlags.Static |
                    BindingFlags.Public | BindingFlags.NonPublic;
                _inputFieldField = _inputType.GetField("_inputField", flags);
                _iconImageField = _inputType.GetField("_iconImage", flags);
                _unlockButtonField = _inputType.GetField("_unlockButton", flags);
                _unlockPlaceholderField =
                    _inputType.GetField("_unlockButtonPlaceholder", flags);
                _selectedStatField = _inputType.GetField("_selectedStat", flags);
                _initializedField = _inputType.GetField("_initialized", flags);
                if (_inputFieldField == null || _iconImageField == null
                    || _unlockButtonField == null
                    || _unlockPlaceholderField == null)
                {
                    LogOutcome(
                        "Sandbox found but expected fields are missing, "
                        + "guard not installed.", true);
                    return;
                }

                Patch(harmony, "SelectStat", nameof(SelectStatPrefix));
                Patch(harmony, "SetTextWithoutEvent", nameof(GuardPrefix));
                Patch(harmony, "ResetSelection", nameof(GuardPrefix));
                Patch(harmony, "UnlockSelected", nameof(SelectedStatPrefix));
                Patch(harmony, "UpdateLockedStats", nameof(SelectedStatPrefix));
                if (PatchedMethods.Count == 5)
                {
                    LogOutcome("guard installed.", false);
                }
                else
                {
                    LogOutcome("guard partially installed ("
                        + PatchedMethods.Count + "/5 methods).", true);
                }
            }
            catch (Exception e)
            {
                LogOutcome("install failed: " + e.Message, true);
            }
        }

        private static void Patch(Harmony harmony, string methodName,
            string prefixName)
        {
            if (PatchedMethods.Contains(methodName))
            {
                return;
            }
            MethodInfo original = _inputType.GetMethod(methodName,
                BindingFlags.Instance | BindingFlags.Static |
                BindingFlags.Public | BindingFlags.NonPublic);
            MethodInfo prefix = typeof(SandboxCompat).GetMethod(prefixName,
                BindingFlags.Static | BindingFlags.NonPublic);
            if (original != null && prefix != null)
            {
                harmony.Patch(original, prefix: new HarmonyMethod(prefix));
                PatchedMethods.Add(methodName);
            }
        }

        private static bool IsAlive(FieldInfo field)
        {
            object value = field.GetValue(null);
            return value != null && (value as UnityEngine.Object) != null;
        }

        private static bool ReferencesAlive()
        {
            return IsAlive(_inputFieldField) && IsAlive(_iconImageField)
                && IsAlive(_unlockButtonField)
                && IsAlive(_unlockPlaceholderField);
        }

        /// <summary>
        /// static 参照が死んでいたら、シーン内の生きている
        /// ForcedGeneInput の子要素（Icon / Input / Unlock / Placeholder）
        /// から張り直す。張り直せたら true。
        /// </summary>
        private static bool TryRevive()
        {
            if (ReferencesAlive())
            {
                return true;
            }
            try
            {
                foreach (UnityEngine.Object candidate in
                    Resources.FindObjectsOfTypeAll(_inputType))
                {
                    var behaviour = candidate as MonoBehaviour;
                    if (behaviour == null
                        || !behaviour.gameObject.scene.IsValid())
                    {
                        continue;
                    }
                    Transform root = behaviour.transform;
                    Transform icon = root.Find("Icon");
                    Transform input = root.Find("Input");
                    Transform unlock = root.Find("Unlock");
                    Transform placeholder = root.Find("Placeholder");
                    if (icon == null || input == null || unlock == null
                        || placeholder == null)
                    {
                        continue;
                    }
                    InputField inputField = input.GetComponent<InputField>();
                    Image iconImage = icon.GetComponent<Image>();
                    if (inputField == null || iconImage == null)
                    {
                        continue;
                    }
                    _inputFieldField.SetValue(null, inputField);
                    _iconImageField.SetValue(null, iconImage);
                    _unlockButtonField.SetValue(null, unlock.gameObject);
                    _unlockPlaceholderField.SetValue(null, placeholder.gameObject);
                    _initializedField?.SetValue(null, true);
                    return ReferencesAlive();
                }
            }
            catch (Exception)
            {
                // 復活できなければガードで止めるだけにする
            }
            return false;
        }

        private static bool GuardPrefix()
        {
            return TryRevive();
        }

        private static bool SelectedStatPrefix()
        {
            if (!TryRevive())
            {
                return false;
            }
            if (_selectedStatField != null && !IsAlive(_selectedStatField))
            {
                return false;
            }
            return SelectedMetas.selected_subspecies != null;
        }

        private static bool SelectStatPrefix(object __0)
        {
            var statsButton = __0 as GameObject;
            if (statsButton == null
                || statsButton.GetComponent<StatsIcon>() == null)
            {
                return false;
            }
            if (!TryRevive())
            {
                return false;
            }
            // mana 以外は選択中亜種の base_stats を読むため、
            // 未選択のまま呼ばれたら止める
            return statsButton.name == "i_mana"
                || SelectedMetas.selected_subspecies != null;
        }
    }
}
