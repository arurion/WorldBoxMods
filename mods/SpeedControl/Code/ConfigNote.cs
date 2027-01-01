using System;
using HarmonyLib;
using NeoModLoader.api;
using NeoModLoader.ui;
using UnityEngine;
using UnityEngine.UI;

namespace SpeedControl
{
    /// <summary>
    /// 自MODの設定画面を開いたときだけ、設定リストの先頭に
    /// 注意書きを常設テキストとして表示する。
    ///
    /// 注意書き（速くしすぎると計算が追いつかず生命が死に絶える／
    /// 極端な倍率では固まる）はホバーツールチップ（幅113px）には
    /// 入れない。各設定のDescriptionは「何をするか」だけの短文に
    /// し、注意はここで常時見える形にする。
    /// 他MODの設定画面では表示しない（pConfig の一致で判定）。
    /// </summary>
    [HarmonyPatch(typeof(ModConfigureWindow),
        nameof(ModConfigureWindow.ShowWindow))]
    internal static class ConfigNotePatch
    {
        private const string NoteName = "SpeedControlConfigNote";
        private static GameObject _note;

        private static void Postfix(ModConfig pConfig)
        {
            try
            {
                bool own = Main.Instance != null && pConfig != null &&
                    pConfig == Main.Instance.GetConfig();
                if (!own)
                {
                    if (_note != null)
                    {
                        _note.SetActive(false);
                    }
                    return;
                }
                Transform content = FindContent();
                if (content == null)
                {
                    return;
                }
                if (_note == null || _note.transform.parent != content)
                {
                    if (_note != null)
                    {
                        UnityEngine.Object.Destroy(_note);
                    }
                    _note = Build(content);
                }
                _note.SetActive(true);
                _note.transform.SetAsFirstSibling();
                // 子側を先に確定させてから親を再構築する。
                // 両方に ContentSizeFitter があるため、親だけ回すと
                // 1回目のレイアウトで高さが確定しきらず重なることがある
                LayoutRebuilder.ForceRebuildLayoutImmediate(
                    _note.transform as RectTransform);
                LayoutRebuilder.ForceRebuildLayoutImmediate(
                    content as RectTransform);
            }
            catch (Exception e)
            {
                Main.LogError("SpeedControl config note failed: " + e);
            }
        }

        private static Transform FindContent()
        {
            ModConfigureWindow window = ModConfigureWindow.Instance;
            if (window == null)
            {
                return null;
            }
            return window.transform
                .Find("Background/Scroll View/Viewport/Content");
        }

        private static GameObject Build(Transform content)
        {
            var root = new GameObject(NoteName,
                typeof(RectTransform), typeof(VerticalLayoutGroup),
                typeof(LayoutElement));
            root.transform.SetParent(content, false);
            root.transform.localScale = Vector3.one;
            VerticalLayoutGroup layout =
                root.GetComponent<VerticalLayoutGroup>();
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.padding = new RectOffset(4, 4, 2, 6);
            layout.spacing = 2f;
            LayoutElement element = root.GetComponent<LayoutElement>();
            element.flexibleWidth = 1f;
            element.preferredWidth = 168f;
            // 親の VerticalLayoutGroup は childControlWidth=false が
            // 既定（仕様書58 §4.1）のため、preferredWidth だけだと
            // 無視されて Unity 初期値の幅100pxに潰れる恐れがある。
            // sizeDelta を明示しておけばどちらでも安全
            root.GetComponent<RectTransform>().sizeDelta =
                new Vector2(168f, 44f);
            // 高さは固定しない。長文言語（独・露・希等）で3行以上に
            // 折り返されても下の設定項目と重ならないよう、
            // 中身の行数に合わせて伸びる形にする
            ContentSizeFitter fitter =
                root.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // 橙: 極端な倍率では固まる / 赤: 生命が死に絶える
            MakeLine(root.transform, "SpeedControlNoteFreeze",
                "speedcontrol_config_note_freeze",
                new Color32(0xFF, 0x9B, 0x1C, 0xFF));
            MakeLine(root.transform, "SpeedControlNoteLife",
                "speedcontrol_config_note_life",
                new Color32(0xFF, 0x86, 0x86, 0xFF));
            return root;
        }

        private static void MakeLine(Transform parent, string name,
            string localeKey, Color color)
        {
            var obj = new GameObject(name, typeof(RectTransform),
                typeof(Text), typeof(LayoutElement));
            obj.transform.SetParent(parent, false);
            obj.transform.localScale = Vector3.one;
            Text text = obj.GetComponent<Text>();
            text.alignment = TextAnchor.MiddleCenter;
            text.fontSize = 10;
            text.color = color;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            if (LocalizedTextManager.current_font != null)
            {
                text.font = LocalizedTextManager.current_font;
            }
            // LocalizedText は本体側で RTL 整形（getRTLText）を
            // 行うため、ar/fa/he でも語順は崩れない
            LocalizedText localized = obj.AddComponent<LocalizedText>();
            // 直代入だと Awake 時点では key が空のままになるため、
            // 確実に反映される setKeyAndUpdate を使う
            localized.setKeyAndUpdate(localeKey);
            LayoutElement element = obj.GetComponent<LayoutElement>();
            element.flexibleWidth = 1f;
            element.preferredWidth = 160f;
            element.minHeight = 22f;
            ContentSizeFitter fitter =
                obj.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            obj.GetComponent<RectTransform>().sizeDelta =
                new Vector2(160f, 44f);
        }
    }
}
