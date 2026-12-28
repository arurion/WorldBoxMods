using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AllEditor
{
    /// <summary>
    /// タブ列のはみ出し対策。
    ///
    /// 1. 詳細ウィンドウの公式タブ列（WindowMetaTabButtonsContainer）は
    ///    高さ225・セル22×22で、ユニット画面では有効タブ10件で
    ///    ほぼ一杯になる。AllEditorの編集タブを足すと11件×22=242となり、
    ///    下端がウィンドウ枠の下へはみ出す。有効タブ数に合わせて
    ///    セル高さだけを詰め、列全体が元の高さに収まるようにする。
    ///    ロック解除で隠れていたタブが有効化された場合も追随する。
    ///
    /// 2. 画面左のウィンドウ一覧（WindowToolbar）は2列の縦スクロールで、
    ///    ビューポート高さが行ピッチの倍数でないため最下行が半分だけ
    ///    見える。ビューポートの下端を行境界へ寄せて半端な行を出さず、
    ///    ボタン上からのドラッグでもスクロールできるようにする
    ///    （PowerButtonはドラッグハンドラを持つため、drag_power_barで
    ///    ないボタンでは親のScrollRectExtendedへ届かない）。
    ///    ホイールは本体／SandboxScrollFix側の転送と二重にならないよう
    ///    ここでは触らない。
    /// </summary>
    internal static class TabLayoutFix
    {
        internal static void EnsureEditorTabFit(Transform tabContainer)
        {
            try
            {
                if (tabContainer == null)
                {
                    return;
                }
                TabCellFitUpdater updater =
                    tabContainer.GetComponent<TabCellFitUpdater>();
                if (updater == null)
                {
                    updater = tabContainer.gameObject
                        .AddComponent<TabCellFitUpdater>();
                    updater.Init();
                }
                updater.Refresh(force: true);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AllEditor] Failed to fit editor tab: " + e);
            }
        }

        internal static void EnsureWindowToolbarExisting()
        {
            try
            {
                foreach (WindowToolbar toolbar in
                    Resources.FindObjectsOfTypeAll<WindowToolbar>())
                {
                    if (toolbar == null
                        || !toolbar.gameObject.scene.IsValid()
                        || !toolbar.gameObject.scene.isLoaded)
                    {
                        continue;
                    }
                    EnsureWindowToolbar(toolbar);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning(
                    "[AllEditor] Failed to fix window toolbar: " + e);
            }
        }

        internal static void EnsureWindowToolbar(WindowToolbar toolbar)
        {
            try
            {
                if (toolbar == null
                    || toolbar.GetComponent<WindowToolbarFitMarker>() != null)
                {
                    return;
                }
                ScrollRectExtended scrollRect =
                    toolbar.GetComponentInChildren<ScrollRectExtended>(true);
                if (scrollRect == null || scrollRect.content == null)
                {
                    return;
                }
                RectTransform viewport = scrollRect.viewport != null
                    ? scrollRect.viewport
                    : scrollRect.GetComponent<RectTransform>();
                RectTransform content = scrollRect.content;
                if (viewport == null)
                {
                    return;
                }

                LayoutRebuilder.ForceRebuildLayoutImmediate(content);

                PowerButton[] buttons =
                    toolbar.GetComponentsInChildren<PowerButton>(true);
                float pitch = RowPitch(buttons);
                if (pitch <= 1f)
                {
                    return;
                }
                float topOffset = TopOffset(viewport, buttons);
                float effectiveHeight = viewport.rect.height - topOffset;
                if (effectiveHeight <= pitch)
                {
                    return;
                }
                float remainder = effectiveHeight % pitch;
                // 行境界にほぼ合っている場合は触らない
                if (remainder < 1f || pitch - remainder < 1f)
                {
                    toolbar.gameObject.AddComponent<WindowToolbarFitMarker>();
                    return;
                }

                // 上端を固定したまま下端だけを行境界まで上げる
                if (!Mathf.Approximately(viewport.anchorMin.y,
                        viewport.anchorMax.y))
                {
                    Vector2 offsetMin = viewport.offsetMin;
                    offsetMin.y += remainder;
                    viewport.offsetMin = offsetMin;
                }
                else
                {
                    Vector2 size = viewport.sizeDelta;
                    size.y -= remainder;
                    viewport.sizeDelta = size;
                    Vector2 pos = viewport.anchoredPosition;
                    pos.y -= remainder * (1f - viewport.pivot.y);
                    viewport.anchoredPosition = pos;
                }
                toolbar.gameObject.AddComponent<WindowToolbarFitMarker>();
                LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            }
            catch (Exception e)
            {
                Debug.LogWarning(
                    "[AllEditor] Failed to fix window toolbar: " + e);
            }
        }

        private static float RowPitch(PowerButton[] buttons)
        {
            foreach (PowerButton button in buttons)
            {
                if (button == null || button.transform.parent == null)
                {
                    continue;
                }
                GridLayoutGroup grid = button.transform.parent
                    .GetComponent<GridLayoutGroup>();
                if (grid != null && grid.cellSize.y > 1f)
                {
                    return grid.cellSize.y + grid.spacing.y;
                }
                break;
            }

            var ys = new List<float>();
            foreach (PowerButton button in buttons)
            {
                if (button == null || !button.gameObject.activeSelf)
                {
                    continue;
                }
                float y = button.transform.localPosition.y;
                bool known = false;
                foreach (float knownY in ys)
                {
                    if (Mathf.Abs(knownY - y) < 1f)
                    {
                        known = true;
                        break;
                    }
                }
                if (!known)
                {
                    ys.Add(y);
                }
            }
            ys.Sort();
            float pitch = float.MaxValue;
            for (int i = 1; i < ys.Count; i++)
            {
                float diff = ys[i] - ys[i - 1];
                if (diff > 1f && diff < pitch)
                {
                    pitch = diff;
                }
            }
            return pitch == float.MaxValue ? 0f : pitch;
        }

        private static float TopOffset(RectTransform viewport,
            PowerButton[] buttons)
        {
            float top = float.MinValue;
            var corners = new Vector3[4];
            foreach (PowerButton button in buttons)
            {
                if (button == null || !button.gameObject.activeSelf)
                {
                    continue;
                }
                RectTransform rect = button.GetComponent<RectTransform>();
                if (rect == null)
                {
                    continue;
                }
                rect.GetWorldCorners(corners);
                float localTop = viewport
                    .InverseTransformPoint(corners[1]).y;
                if (localTop > top)
                {
                    top = localTop;
                }
            }
            if (top == float.MinValue)
            {
                return 0f;
            }
            return Mathf.Max(0f, viewport.rect.yMax - top);
        }

        internal static bool ForwardToolbarDrag(PowerButton button,
            PointerEventData eventData, string methodName)
        {
            try
            {
                if (button == null || button.drag_power_bar
                    || button.GetComponentInParent<WindowToolbar>() == null)
                {
                    return true;
                }
                ScrollRectExtended scrollRect =
                    button.GetComponentInParent<ScrollRectExtended>();
                if (scrollRect == null)
                {
                    return true;
                }
                switch (methodName)
                {
                    case nameof(PowerButton.OnInitializePotentialDrag):
                        scrollRect.OnInitializePotentialDrag(eventData);
                        break;
                    case nameof(PowerButton.OnBeginDrag):
                        scrollRect.OnBeginDrag(eventData);
                        break;
                    case nameof(PowerButton.OnDrag):
                        scrollRect.OnDrag(eventData);
                        break;
                    case nameof(PowerButton.OnEndDrag):
                        scrollRect.OnEndDrag(eventData);
                        break;
                    default:
                        return true;
                }
                return false;
            }
            catch (Exception)
            {
                return true;
            }
        }
    }

    internal sealed class WindowToolbarFitMarker : MonoBehaviour
    {
    }

    /// <summary>
    /// 公式タブ列のセル高さを、有効タブ数が列の高さに収まる値へ詰める。
    /// 元のセル高さより大きくはしない。
    /// </summary>
    internal sealed class TabCellFitUpdater : MonoBehaviour
    {
        private GridLayoutGroup _grid;
        private RectTransform _rect;
        private float _originalCellHeight;
        private int _lastCount = -1;
        private float _lastHeight = -1f;

        internal void Init()
        {
            _grid = GetComponent<GridLayoutGroup>();
            _rect = GetComponent<RectTransform>();
            if (_grid != null)
            {
                _originalCellHeight = _grid.cellSize.y;
            }
        }

        private void LateUpdate()
        {
            Refresh(force: false);
        }

        internal void Refresh(bool force)
        {
            if (_grid == null || _rect == null
                || _originalCellHeight <= 0f)
            {
                return;
            }
            int count = 0;
            for (int i = 0; i < transform.childCount; i++)
            {
                Transform child = transform.GetChild(i);
                if (!child.gameObject.activeSelf)
                {
                    continue;
                }
                LayoutElement element = child.GetComponent<LayoutElement>();
                if (element != null && element.ignoreLayout)
                {
                    continue;
                }
                count++;
            }
            float height = _rect.rect.height;
            if (!force && count == _lastCount
                && Mathf.Approximately(height, _lastHeight))
            {
                return;
            }
            _lastCount = count;
            _lastHeight = height;
            if (count <= 0 || height <= 0f)
            {
                return;
            }

            int rows;
            if (_grid.constraint
                == GridLayoutGroup.Constraint.FixedRowCount)
            {
                rows = Mathf.Max(1, _grid.constraintCount);
            }
            else
            {
                int columns;
                if (_grid.constraint
                    == GridLayoutGroup.Constraint.FixedColumnCount)
                {
                    columns = Mathf.Max(1, _grid.constraintCount);
                }
                else
                {
                    float availableWidth = _rect.rect.width
                        - _grid.padding.left - _grid.padding.right;
                    columns = Mathf.Max(1, Mathf.FloorToInt(
                        (availableWidth + _grid.spacing.x)
                        / (_grid.cellSize.x + _grid.spacing.x)));
                }
                rows = Mathf.CeilToInt(count / (float)columns);
            }

            float availableHeight = height
                - _grid.padding.top - _grid.padding.bottom;
            float fitted = (availableHeight
                - _grid.spacing.y * (rows - 1)) / rows;
            // 丸めで1pxはみ出さないよう切り捨てる
            fitted = Mathf.Floor(fitted * 100f) / 100f;
            float cellHeight = Mathf.Min(_originalCellHeight, fitted);
            if (cellHeight <= 0f
                || Mathf.Approximately(cellHeight, _grid.cellSize.y))
            {
                return;
            }
            Vector2 cellSize = _grid.cellSize;
            cellSize.y = cellHeight;
            _grid.cellSize = cellSize;
        }
    }

    [HarmonyPatch(typeof(WindowToolbar), "Start")]
    internal static class WindowToolbarStartPatch
    {
        private static void Postfix(WindowToolbar __instance)
        {
            TabLayoutFix.EnsureWindowToolbar(__instance);
        }
    }

    [HarmonyPatch(typeof(PowerButton),
        nameof(PowerButton.OnInitializePotentialDrag))]
    internal static class WindowToolbarDragInitPatch
    {
        private static bool Prefix(PowerButton __instance,
            PointerEventData pEventData)
        {
            return TabLayoutFix.ForwardToolbarDrag(__instance, pEventData,
                nameof(PowerButton.OnInitializePotentialDrag));
        }
    }

    [HarmonyPatch(typeof(PowerButton), nameof(PowerButton.OnBeginDrag))]
    internal static class WindowToolbarDragBeginPatch
    {
        private static bool Prefix(PowerButton __instance,
            PointerEventData pEventData)
        {
            return TabLayoutFix.ForwardToolbarDrag(__instance, pEventData,
                nameof(PowerButton.OnBeginDrag));
        }
    }

    [HarmonyPatch(typeof(PowerButton), nameof(PowerButton.OnDrag))]
    internal static class WindowToolbarDragPatch
    {
        private static bool Prefix(PowerButton __instance,
            PointerEventData pEventData)
        {
            return TabLayoutFix.ForwardToolbarDrag(__instance, pEventData,
                nameof(PowerButton.OnDrag));
        }
    }

    [HarmonyPatch(typeof(PowerButton), nameof(PowerButton.OnEndDrag))]
    internal static class WindowToolbarDragEndPatch
    {
        private static bool Prefix(PowerButton __instance,
            PointerEventData pEventData)
        {
            return TabLayoutFix.ForwardToolbarDrag(__instance, pEventData,
                nameof(PowerButton.OnEndDrag));
        }
    }
}
