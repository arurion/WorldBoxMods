using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace AllEditor
{
    /// <summary>
    /// 本体の各詳細ウィンドウ表示時の入口整理。
    /// 独自メニューは開かない方針のため、編集タブ・差し込みパネル・
    /// 鉛筆ボタン・都市「+」・旧遺伝子強制編集ボタンは追加しない。
    /// 旧方式で付いた入口が残っている場合だけ取り除く。
    /// 強制編集は公式エディタ画面（LockUnlock / OfficialGeneForce）と
    /// 表示数値のその場編集（NativeDirect）で行う。
    /// </summary>
    internal static class WindowButtons
    {
        private const string ButtonName = "AllEditorEditButton";

        private static readonly Dictionary<Type, string> KindByWindowType =
            new Dictionary<Type, string>
            {
                { typeof(KingdomWindow), "kingdom" },
                { typeof(CityWindow), "city" },
                { typeof(CultureWindow), "culture" },
                { typeof(ReligionWindow), "religion" },
                { typeof(ClanWindow), "clan" },
                { typeof(LanguageWindow), "language" },
                { typeof(SubspeciesWindow), "subspecies" },
                { typeof(AllianceWindow), "alliance" },
            };

        internal static void EnsureForUnit(UnitWindow window)
        {
            Ensure(window, "unit");
        }

        internal static void EnsureForMeta(MonoBehaviour window)
        {
            if (window != null && KindByWindowType.TryGetValue(window.GetType(), out string kind))
            {
                Ensure(window, kind);
            }
        }

        internal static void EnsureForWorld(WorldLawsWindow window)
        {
            Ensure(window, "world");
        }

        private static void Ensure(MonoBehaviour window, string kind)
        {
            try
            {
                if (window == null)
                {
                    return;
                }
                ScrollWindow scrollWindow = window.GetComponentInParent<ScrollWindow>();
                if (scrollWindow == null)
                {
                    return;
                }
                CleanupOfficialWindow(scrollWindow);
                if (kind == "subspecies")
                {
                    GeneEditor editor =
                        scrollWindow.GetComponentInChildren<GeneEditor>(true);
                    if (editor != null)
                    {
                        OfficialGeneForce.EnsureEmptyButton(editor);
                        OfficialGeneForce.EnsureControls(editor);
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AllEditor] Failed to clean official window ("
                    + kind + "): " + e);
            }
        }

        /// <summary>
        /// 旧方式の入口（編集タブ・差し込みパネル・鉛筆ボタン・
        /// 都市「+」・旧遺伝子ボタン）が残っていれば取り除く。
        /// 新規には何も追加しない。
        /// </summary>
        internal static void CleanupOfficialWindow(ScrollWindow scrollWindow)
        {
            if (scrollWindow == null)
            {
                return;
            }
            try
            {
                Transform panel = scrollWindow.transform
                    .FindRecursive(NativePanel.PanelName);
                WindowMetaTabButtonsContainer container = scrollWindow.tabs;
                if (container != null)
                {
                    WindowMetaTab editorTab = null;
                    foreach (WindowMetaTab tab in
                        container.GetComponentsInChildren<WindowMetaTab>(true))
                    {
                        if (tab.gameObject.name == "tab_alleditor")
                        {
                            editorTab = tab;
                        }
                        if (panel != null && tab.tab_elements != null)
                        {
                            tab.tab_elements.Remove(panel);
                        }
                    }
                    if (editorTab != null)
                    {
                        if (container.getActiveTab() == editorTab)
                        {
                            WindowMetaTab fallback = container.tab_default;
                            if (fallback == null || fallback == editorTab)
                            {
                                foreach (WindowMetaTab tab in
                                    container.GetComponentsInChildren<WindowMetaTab>(true))
                                {
                                    if (tab != editorTab)
                                    {
                                        fallback = tab;
                                        break;
                                    }
                                }
                            }
                            if (fallback != null)
                            {
                                container.showTab(fallback);
                            }
                        }
                        FieldInfo tabsField =
                            typeof(WindowMetaTabButtonsContainer).GetField("_tabs",
                                BindingFlags.NonPublic | BindingFlags.Instance);
                        if (tabsField != null
                            && tabsField.GetValue(container)
                                is List<WindowMetaTab> tabList)
                        {
                            tabList.Remove(editorTab);
                        }
                        UnityEngine.Object.Destroy(editorTab.gameObject);
                        MethodInfo refill =
                            typeof(WindowMetaTabButtonsContainer).GetMethod(
                                "refillTabsWithContent",
                                BindingFlags.NonPublic | BindingFlags.Instance);
                        refill?.Invoke(container, null);
                    }
                }
                if (panel != null)
                {
                    UnityEngine.Object.Destroy(panel.gameObject);
                }

                var stale = new List<GameObject>();
                foreach (Transform child in
                    scrollWindow.GetComponentsInChildren<Transform>(true))
                {
                    if (child.name == ButtonName
                        || child.name == "AllEditorGeneForceEditButton"
                        || child.name == "AllEditorPlusButton")
                    {
                        stale.Add(child.gameObject);
                    }
                }
                foreach (GameObject obj in stale)
                {
                    if (obj != null)
                    {
                        UnityEngine.Object.Destroy(obj);
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AllEditor] Failed to clean old entrances: " + e);
            }
        }

        private static void OpenEditor(MonoBehaviour window, string kind)
        {
            // 独自メニューは開かない。旧ボタンが残っていても何もしない。
            return;
        }

        /// <summary>既存タブボタンを複製して編集ボタン化する。タブが無ければ null。</summary>
        private static GameObject CreateTabCloneButton(ScrollWindow scrollWindow, Action onClick)
        {
            if (scrollWindow.tabs == null)
            {
                return null;
            }
            WindowMetaTab[] tabs =
                scrollWindow.tabs.GetComponentsInChildren<WindowMetaTab>(true);
            if (tabs.Length == 0)
            {
                return null;
            }

            WindowMetaTab source = tabs[tabs.Length - 1];
            GameObject clone = UnityEngine.Object.Instantiate(
                source.gameObject, source.transform.parent);
            clone.transform.SetAsLastSibling();

            // タブとしての振る舞い（内容切替・ワールドチップ）を外す。
            // Destroy の遅延破棄だと同フレーム内のタブ走査
            // （GetComponentsInChildren<WindowMetaTab>）に複製が残るため
            // 即時破棄する（BUG-13）
            WindowMetaTab tabComponent = clone.GetComponent<WindowMetaTab>();
            if (tabComponent != null)
            {
                tabComponent.enabled = false;
                // WindowMetaTab.OnDestroy は PlatformRemover があると
                // container.removeTab を呼ぶが、複製の container は
                // 未設定（非シリアライズ）で null のため、先に外す。
                // プラットフォーム条件で複製自体が消えるのも防げる
                PlatformRemover remover = clone.GetComponent<PlatformRemover>();
                if (remover != null)
                {
                    UnityEngine.Object.DestroyImmediate(remover);
                }
                UnityEngine.Object.DestroyImmediate(tabComponent);
            }

            Button button = clone.GetComponent<Button>();
            if (button != null)
            {
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => onClick());
                button.interactable = true;
            }

            TipButton tip = clone.GetComponent<TipButton>();
            if (tip != null)
            {
                tip.textOnClick = "alleditor_edit";
                tip.textOnClickDescription = "alleditor_edit_description";
                tip.text_description_2 = "";
            }

            // アイコン画像を鉛筆アイコンへ差し替える（背景画像はそのまま）
            Image iconImage = FindIconImage(clone);
            if (iconImage != null)
            {
                iconImage.sprite = EditorIcon.Get();
                iconImage.preserveAspect = true;
                iconImage.color = Color.white;
                iconImage.gameObject.SetActive(true);
            }

            CanvasGroup canvasGroup = clone.GetComponent<CanvasGroup>();
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
                canvasGroup.interactable = true;
                canvasGroup.blocksRaycasts = true;
            }

            // レイアウトグループ管理下でなければ、タブ列の並び方向へ1つ分ずらす
            Transform parent = clone.transform.parent;
            if (parent != null && parent.GetComponent<LayoutGroup>() == null)
            {
                RectTransform rect = clone.GetComponent<RectTransform>();
                RectTransform sourceRect = source.GetComponent<RectTransform>();
                if (rect != null && sourceRect != null)
                {
                    Vector2 offset = new Vector2(0f, -(sourceRect.rect.height + 2f));
                    if (tabs.Length >= 2)
                    {
                        Vector2 delta = tabs[tabs.Length - 1].GetComponent<RectTransform>().anchoredPosition
                            - tabs[0].GetComponent<RectTransform>().anchoredPosition;
                        if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                        {
                            offset = new Vector2(sourceRect.rect.width + 2f, 0f);
                        }
                        else if (delta.y > 0f)
                        {
                            offset = new Vector2(0f, sourceRect.rect.height + 2f);
                        }
                    }
                    rect.anchoredPosition = sourceRect.anchoredPosition + offset;
                }
            }
            // 複製ボタン追加でタブ列が枠からはみ出さないよう詰める
            TabLayoutFix.EnsureEditorTabFit(scrollWindow.tabs.transform);
            return clone;
        }

        private static Image FindIconImage(GameObject root)
        {
            Image[] images = root.GetComponentsInChildren<Image>(true);
            Image fallback = null;
            foreach (Image image in images)
            {
                if (image.gameObject == root)
                {
                    continue;
                }
                if (image.gameObject.name.IndexOf("icon", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return image;
                }
                fallback = image;
            }
            return fallback;
        }

        /// <summary>タブ列が無い場合の予備。背景の右上寄り（閉じるボタンの左）に置く。</summary>
        private static GameObject CreateFallbackButton(ScrollWindow scrollWindow, Action onClick)
        {
            Transform background = scrollWindow.transform.Find("Background");
            Transform parent = background != null ? background : scrollWindow.transform;
            // 赤い SimpleButton は使わず、本体行色の背景＋鉛筆アイコンにする
            var obj = new GameObject("AllEditorFallbackButton",
                typeof(Image), typeof(Button), typeof(TipButton));
            obj.transform.SetParent(parent, false);
            obj.transform.localScale = Vector3.one;
            Image bg = obj.GetComponent<Image>();
            bg.sprite = NativePanel.LoadSprite("ui/special/windowInnerSliced");
            bg.type = Image.Type.Sliced;
            bg.color = Color.white;
            bg.raycastTarget = true;
            Button button = obj.GetComponent<Button>();
            button.targetGraphic = bg;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => onClick());
            obj.AddComponent<RowHoverHighlight>().Init(bg, bg.color);
            TipButton tip = obj.GetComponent<TipButton>();
            tip.textOnClick = "alleditor_edit";
            tip.textOnClickDescription = "alleditor_edit_description";
            tip.text_description_2 = "";

            var iconObject = new GameObject("Icon", typeof(Image));
            iconObject.transform.SetParent(obj.transform, false);
            iconObject.transform.localScale = Vector3.one;
            RectTransform iconRect = iconObject.GetComponent<RectTransform>();
            iconRect.anchorMin = Vector2.zero;
            iconRect.anchorMax = Vector2.one;
            iconRect.offsetMin = new Vector2(2f, 2f);
            iconRect.offsetMax = new Vector2(-2f, -2f);
            Image icon = iconObject.GetComponent<Image>();
            icon.sprite = EditorIcon.Get();
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(22f, 22f);
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-64f, -6f);
            return obj;
        }
    }

    [HarmonyPatch(typeof(UnitWindow), "OnEnable")]
    internal static class UnitWindowEditButtonPatch
    {
        private static void Postfix(UnitWindow __instance)
        {
            WindowButtons.EnsureForUnit(__instance);
        }
    }

    /// <summary>
    /// メタ系ウィンドウは OnEnable が閉ジェネリック基底
    /// WindowMetaGeneric&lt;,&gt; 側にあるため TargetMethods で解決する。
    /// </summary>
    [HarmonyPatch]
    internal static class MetaWindowEditButtonPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            Type[] closedTypes =
            {
                typeof(WindowMetaGeneric<Kingdom, KingdomData>),
                typeof(WindowMetaGeneric<City, CityData>),
                typeof(WindowMetaGeneric<Culture, CultureData>),
                typeof(WindowMetaGeneric<Religion, ReligionData>),
                typeof(WindowMetaGeneric<Clan, ClanData>),
                typeof(WindowMetaGeneric<Language, LanguageData>),
                typeof(WindowMetaGeneric<Subspecies, SubspeciesData>),
                typeof(WindowMetaGeneric<Alliance, AllianceData>),
            };
            foreach (Type type in closedTypes)
            {
                MethodInfo method = AccessTools.DeclaredMethod(type, "OnEnable");
                if (method != null)
                {
                    yield return method;
                }
            }
        }

        private static void Postfix(object __instance)
        {
            WindowButtons.EnsureForMeta(__instance as MonoBehaviour);
        }
    }
}
