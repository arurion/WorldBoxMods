using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace AllEditor
{
    /// <summary>
    /// 本体の各詳細ウィンドウ（ユニット・王国・都市・文化・宗教・派閥・
    /// 言語・亜種・同盟）へ編集パネルを差し込み（NativeInject）、
    /// あわせてタブ列に「編集」ボタンを追加してパネルの開閉を切り替える。
    /// パネルを差し込めなかった場合だけ独自ウィンドウの編集ページを開く。
    /// ボタンは既存タブボタンの複製なので、本体UIの見た目・寸法に馴染む。
    /// タブ列が無いウィンドウでは背景右上寄りに単独ボタンを置く。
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
                { typeof(ArmyWindow), "army" },
                { typeof(FamilyWindow), "family" },
                { typeof(WarWindow), "war" },
                { typeof(PlotWindow), "plot" },
                { typeof(ItemWindow), "item" },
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
                // 対象が変わるたびに差し込みパネルの中身を組み直す。
                // 本物の編集タブ（WindowMetaTab）を作れた場合は
                // 鉛筆ボタン複製は不要
                if (NativeInject.Ensure(window, kind))
                {
                    // 以前の方式で付けた鉛筆ボタンが残っていたら外す
                    Transform stale = scrollWindow.transform
                        .FindRecursive(ButtonName);
                    if (stale != null)
                    {
                        UnityEngine.Object.Destroy(stale.gameObject);
                    }
                    return;
                }
                if (scrollWindow.transform.FindRecursive(ButtonName) != null)
                {
                    return;
                }

                Action onClick = () => OpenEditor(window, kind);
                GameObject buttonObject = CreateTabCloneButton(scrollWindow, onClick)
                    ?? CreateFallbackButton(scrollWindow, onClick);
                if (buttonObject != null)
                {
                    buttonObject.name = ButtonName;
                    buttonObject.SetActive(true);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AllEditor] Failed to add edit button (" + kind + "): " + e);
            }
        }

        private static void OpenEditor(MonoBehaviour window, string kind)
        {
            try
            {
                // 差し込みパネルの開閉が本命。差し込めない場合だけ独自ウィンドウへ
                if (NativeInject.TogglePanel(window, kind))
                {
                    return;
                }
                if (kind == "unit")
                {
                    Actor actor = SelectedUnit.unit;
                    if (actor != null && !actor.isRekt())
                    {
                        EditorWindow.OpenDirect("unit", actor);
                    }
                    return;
                }

                object target = (window as IMetaWindow)?.getCoreObject();
                if (target == null)
                {
                    return;
                }
                if (kind == "subspecies")
                {
                    EditorWindow.OpenDirect("subspecies", target);
                }
                else
                {
                    EditorWindow.OpenDirect("meta:" + kind, target);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AllEditor] Failed to open editor (" + kind + "): " + e);
            }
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

            // ボタンはタイトルバーの右端に重なる位置にあるため、
            // 長いタイトル文字が鉛筆の下へ潜らないよう、タイトル
            // テキストの表示幅をボタン分だけ右から詰める
            if (scrollWindow.titleText != null)
            {
                RectTransform titleRect =
                    scrollWindow.titleText.GetComponent<RectTransform>();
                if (titleRect != null &&
                    titleRect.offsetMax.x > -30f)
                {
                    titleRect.offsetMax = new Vector2(
                        titleRect.offsetMax.x - 28f,
                        titleRect.offsetMax.y);
                }
            }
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
                typeof(WindowMetaGeneric<Army, ArmyData>),
                typeof(WindowMetaGeneric<Family, FamilyData>),
                typeof(WindowMetaGeneric<War, WarData>),
                typeof(WindowMetaGeneric<Plot, PlotData>),
                typeof(WindowMetaGeneric<Item, ItemData>),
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
