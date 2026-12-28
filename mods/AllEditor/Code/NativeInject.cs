using System;
using System.Collections.Generic;
using System.Globalization;
using HarmonyLib;
using NeoModLoader.General.UI.Prefabs;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AllEditor
{
    /// <summary>
    /// 本体色の行ボタン（全幅の赤い SimpleButton の代替）。
    /// 行自体がボタンで、背景は KeyValueField 系の暗色、テキストは左寄せ。
    /// 独自ウィンドウ（EditorWindow）とネイティブパネルで共用する。
    /// 寸法は呼び出し側が明示 sizeDelta で決め切り、伸縮させない前提。
    /// </summary>
    internal static class EditorRowButton
    {
        // 本体 KeyValueField の odd/even/highlight と同値。
        // LabelColor は ColorStyleLibrary.m.color_text_grey (#ADADAD)、
        // ValueColor は同 color_text_pumpkin_light (#FFBC66) と同値
        // （m は初期化前だと null のため、静的初期化では直値を持つ）。
        internal static readonly Color RowEven = Toolbox.makeColor("#30322B");
        internal static readonly Color RowOdd = new Color(0f, 0f, 0f, 0f);
        internal static readonly Color RowHighlight = Toolbox.makeColor("#111111");
        // 押下色。純黒だと hover (#111111) から急に潰れるため、
        // even と highlight の中間の控えめな暗色にする
        internal static readonly Color RowPressed = Toolbox.makeColor("#262822");
        internal static readonly Color LabelColor = new Color(0.678f, 0.678f, 0.678f, 1f);
        // 公式 AugmentationButton の状態色（Toolbox / ColorStyleAsset 実測値）。
        // ColorStyleLibrary.m は初期化前 null のため直値を持つ。
        internal static readonly Color IconSelected = Toolbox.color_augmentation_selected;
        internal static readonly Color IconUnselected = Toolbox.color_augmentation_unselected;
        internal static readonly Color IconLocked = Toolbox.color_black;
        internal static readonly Color FrameSelected = Toolbox.makeColor("#7FFF75AA");
        internal static readonly Color FrameRemove = Toolbox.makeColor("#FF182AAA");
        internal static readonly Color FrameWarning = Toolbox.color_log_warning;
        internal static readonly Color ValueColor = new Color(1f, 0.737f, 0.4f, 1f);

        private static Sprite _arrowSprite;
        private static bool _arrowSpriteLoaded;

        /// <summary>
        /// 本体の矢印スプライト（SortButton が使う iconArrowDOWN）。
        /// 右向き・展開表示は回転で作る。取れなければ null（文字で代替）。
        /// </summary>
        internal static Sprite ArrowSprite()
        {
            if (!_arrowSpriteLoaded)
            {
                _arrowSpriteLoaded = true;
                _arrowSprite = NativePanel.LoadSprite("ui/Icons/iconArrowDOWN");
            }
            return _arrowSprite;
        }

        /// <summary>
        /// 本体 KeyValueField.checkOddEvenColor と同じ偶奇
        /// （0始まりで奇数indexが #30322B、偶数indexは透明）。
        /// </summary>
        internal static Color RowBackground(int index)
        {
            return index % 2 != 0 ? RowEven : RowOdd;
        }

        internal static GameObject Create(string label, float width, float height,
            Color background, Color textColor, int fontSize, TextAnchor alignment,
            Action onClick, bool framed = false, string suffix = null,
            Sprite icon = null, Color? iconColor = null, Color? frameColor = null,
            Action<GameObject> tooltip = null)
        {
            var obj = new GameObject("AllEditorRowButton", typeof(Image), typeof(Button));
            obj.transform.localScale = Vector3.one;
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(width, height);

            Image image = obj.GetComponent<Image>();
            image.color = background;
            if (framed)
            {
                // 小ボタンは単色ベタ塗りだと行背景と同化するため、
                // 本体セクションと同じ windowInnerSliced の枠を付ける
                image.sprite = NativePanel.LoadSprite("ui/special/windowInnerSliced");
                image.type = Image.Type.Sliced;
            }
            image.raycastTarget = true;

            Button button = obj.GetComponent<Button>();
            button.targetGraphic = image;
            // hover 表示は本体 KeyValueField と同じ highlight 色への差し替えで行う
            // （ColorTint は透明な奇数行を暗くできないため使わない）
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => onClick?.Invoke());
            // ホイール／ドラッグを親 ScrollRect へ転送し、ドラッグ中の
            // 誤クリックを防ぐ本体部品（スクロール詰まり対策）
            obj.AddComponent<ScrollableButton>();
            var hover = obj.AddComponent<RowHoverHighlight>();
            hover.Init(image, background);

            var textObject = new GameObject("Text", typeof(Text));
            textObject.transform.SetParent(obj.transform, false);
            textObject.transform.localScale = Vector3.one;
            RectTransform textRect = textObject.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(icon != null ? 20f : 2f, 0f);
            // 右端マークとラベルが重ならないよう、その分だけ詰める
            textRect.offsetMax = new Vector2(
                string.IsNullOrEmpty(suffix) ? -2f : -14f, 0f);
            Text text = textObject.GetComponent<Text>();
            text.font = LocalizedTextManager.current_font;
            text.fontSize = fontSize;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 4;
            text.resizeTextMaxSize = fontSize;
            text.alignment = alignment;
            text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.color = textColor;
            text.text = label ?? "";
            text.raycastTarget = false;
            if (icon != null)
            {
                AddIcon(obj.transform, icon, iconColor ?? Color.white, frameColor);
            }
            AttachTooltip(obj, tooltip);
            if (!string.IsNullOrEmpty(suffix))
            {
                // 遷移できる行だと分かるよう右端にマークを置く。
                // ">" の文字ではなく本体の矢印スプライトを右向きに回して使う
                Sprite arrow = ArrowSprite();
                if (arrow != null)
                {
                    var arrowObject = new GameObject("Suffix", typeof(Image));
                    arrowObject.transform.SetParent(obj.transform, false);
                    arrowObject.transform.localScale = Vector3.one;
                    RectTransform arrowRect = arrowObject.GetComponent<RectTransform>();
                    arrowRect.anchorMin = new Vector2(1f, 0.5f);
                    arrowRect.anchorMax = new Vector2(1f, 0.5f);
                    arrowRect.pivot = new Vector2(0.5f, 0.5f);
                    arrowRect.anchoredPosition = new Vector2(-7f, 0f);
                    arrowRect.sizeDelta = new Vector2(10f, 10f);
                    // 下向き矢印を反時計回りに90度回すと右向きになる
                    arrowRect.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    Image arrowImage = arrowObject.GetComponent<Image>();
                    arrowImage.sprite = arrow;
                    arrowImage.preserveAspect = true;
                    arrowImage.color = textColor;
                    arrowImage.raycastTarget = false;
                    return obj;
                }
                var suffixObject = new GameObject("Suffix", typeof(Text));
                suffixObject.transform.SetParent(obj.transform, false);
                suffixObject.transform.localScale = Vector3.one;
                RectTransform suffixRect = suffixObject.GetComponent<RectTransform>();
                suffixRect.anchorMin = Vector2.zero;
                suffixRect.anchorMax = Vector2.one;
                suffixRect.offsetMin = new Vector2(2f, 0f);
                suffixRect.offsetMax = new Vector2(-2f, 0f);
                Text suffixText = suffixObject.GetComponent<Text>();
                suffixText.font = LocalizedTextManager.current_font;
                suffixText.fontSize = fontSize;
                suffixText.resizeTextForBestFit = true;
                suffixText.resizeTextMinSize = 4;
                suffixText.resizeTextMaxSize = fontSize;
                suffixText.alignment = TextAnchor.MiddleRight;
                suffixText.supportRichText = false;
                suffixText.horizontalOverflow = HorizontalWrapMode.Overflow;
                suffixText.verticalOverflow = VerticalWrapMode.Truncate;
                suffixText.color = textColor;
                suffixText.text = suffix;
                suffixText.raycastTarget = false;
            }
            return obj;
        }

        /// <summary>
        /// 公式エディタのアイコン＋選択枠。枠は selected_icon 相当で、
        /// 緑=選択中、赤=削除/強制、警告色=付与不可所持中。
        /// </summary>
        internal static GameObject AddIcon(Transform parent, Sprite icon,
            Color iconColor, Color? frameColor, bool inLayout = false)
        {
            var frameObject = new GameObject("OfficialIconFrame", typeof(Image));
            frameObject.transform.SetParent(parent, false);
            frameObject.transform.localScale = Vector3.one;
            RectTransform frameRect = frameObject.GetComponent<RectTransform>();
            // 行ボタン内では左端固定。レイアウト行内では呼び出し側が
            // LayoutElement を付けて通常フローに置くため anchor は既定のまま
            // でもよいが、絶対配置と両立させるため左中央に寄せる。
            if (inLayout)
            {
                frameRect.anchorMin = new Vector2(0.5f, 0.5f);
                frameRect.anchorMax = new Vector2(0.5f, 0.5f);
                frameRect.pivot = new Vector2(0.5f, 0.5f);
                frameRect.anchoredPosition = Vector2.zero;
            }
            else
            {
                frameRect.anchorMin = new Vector2(0f, 0.5f);
                frameRect.anchorMax = new Vector2(0f, 0.5f);
                frameRect.pivot = new Vector2(0f, 0.5f);
                frameRect.anchoredPosition = new Vector2(2f, 0f);
            }
            frameRect.sizeDelta = new Vector2(16f, 16f);
            Image frame = frameObject.GetComponent<Image>();
            frame.color = frameColor ?? new Color(0f, 0f, 0f, 0f);
            frame.raycastTarget = false;

            var iconObject = new GameObject("OfficialIcon", typeof(Image));
            iconObject.transform.SetParent(frameObject.transform, false);
            iconObject.transform.localScale = Vector3.one;
            RectTransform iconRect = iconObject.GetComponent<RectTransform>();
            iconRect.anchorMin = Vector2.zero;
            iconRect.anchorMax = Vector2.one;
            iconRect.offsetMin = new Vector2(1f, 1f);
            iconRect.offsetMax = new Vector2(-1f, -1f);
            Image image = iconObject.GetComponent<Image>();
            image.sprite = icon;
            image.preserveAspect = true;
            image.color = iconColor;
            image.raycastTarget = false;
            return frameObject;
        }

        /// <summary>
        /// 公式ツールチップをホバーで出す。
        /// 本体の TipButton は使わない。TipButton.Start が
        /// Button.OnHover / OnHoverOut（ButtonExtensions）経由で
        /// Unity の EventTrigger を対象へ追加するが、EventTrigger は
        /// IScrollHandler とドラッグ系ハンドラを全て実装しているため、
        /// ホイール／ドラッグがその行で処理済みになって親の
        /// ScrollRect へ届かなくなる（Sandbox の PowerButton と
        /// 同じ型のスクロール詰まり）。代わりに
        /// IPointerEnter/Exit だけの TooltipHover を付ける。
        /// クリックは本来の操作に使うのでホバー表示のみ。
        /// </summary>
        internal static void AttachTooltip(GameObject obj, Action<GameObject> tooltip)
        {
            if (obj == null || tooltip == null)
            {
                return;
            }
            if (obj.GetComponent<Button>() == null)
            {
                return;
            }
            if (obj.GetComponent<ScrollableButton>() == null)
            {
                obj.AddComponent<ScrollableButton>();
            }
            TooltipHover hover = obj.GetComponent<TooltipHover>()
                ?? obj.AddComponent<TooltipHover>();
            hover.Init(() =>
            {
                try { tooltip(obj); } catch (Exception) { }
            });
        }
    }

    /// <summary>
    /// ホバーで公式ツールチップを出すだけの部品。
    /// IPointerEnter/Exit しか実装しないため、ホイールとドラッグは
    /// 親の ScrollRect へそのまま伝わる（EventTrigger を使う
    /// TipButton 経由だと両方とも行で止まってしまう）。
    /// 表示条件（Config.tooltips_active）と終了時の非表示は
    /// 本体 TipButton の挙動に合わせる。
    /// </summary>
    internal class TooltipHover : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler
    {
        private Action _show;
        private bool _hovering;

        internal void Init(Action show)
        {
            _show = show;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hovering = true;
            if (Config.tooltips_active)
            {
                _show?.Invoke();
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovering = false;
            Tooltip.hideTooltip();
        }

        private void OnDisable()
        {
            // 行の再構築・破棄で PointerExit が来ないまま消えた場合に
            // ツールチップが残らないようにする
            if (_hovering)
            {
                _hovering = false;
                Tooltip.hideTooltip();
            }
        }
    }

    /// <summary>
    /// 本体 KeyValueField と同じ hover ハイライト（#111111）。
    /// あわせて本体ボタンと同じクリック音（SoundBox.click）と、
    /// マウス非対応環境での選択ハイライト（KeyValueField の
    /// OnSelect / OnDeselect と同じ条件）を担う。付ける先は
    /// EditorRowButton・パネルヘッダー・タブ列が無い画面の予備ボタンの
    /// いずれもクリック可能なボタンだけなので、音が二重になることはない
    /// （本体タブ複製ボタンには付けていない）。
    /// </summary>
    internal class RowHoverHighlight : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler, IPointerClickHandler,
        ISelectHandler, IDeselectHandler
    {
        private Image _image;
        private Color _normal;
        private bool _hovering;
        private bool _selected;
        private bool _pressed;

        internal void Init(Image image, Color normal)
        {
            _image = image;
            _normal = normal;
        }

        private void RefreshColor()
        {
            if (_image == null)
            {
                return;
            }
            if (_pressed)
            {
                _image.color = EditorRowButton.RowPressed;
            }
            else if ((_hovering && InputHelpers.mouseSupported)
                || (_selected && !InputHelpers.mouseSupported))
            {
                _image.color = EditorRowButton.RowHighlight;
            }
            else
            {
                _image.color = _normal;
            }
        }

        private void OnEnable()
        {
            // 再表示時に hover 色が残らないよう元色へ戻す
            _hovering = false;
            _selected = false;
            _pressed = false;
            RefreshColor();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!InputHelpers.mouseSupported)
            {
                return;
            }
            _hovering = true;
            RefreshColor();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovering = false;
            _pressed = false;
            RefreshColor();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }
            _pressed = true;
            RefreshColor();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _pressed = false;
            RefreshColor();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
            {
                SoundBox.click();
            }
        }

        public void OnSelect(BaseEventData eventData)
        {
            _selected = true;
            RefreshColor();
        }

        public void OnDeselect(BaseEventData eventData)
        {
            _selected = false;
            RefreshColor();
        }

        private void OnDisable()
        {
            _hovering = false;
            _selected = false;
            _pressed = false;
            RefreshColor();
        }
    }

    /// <summary>
    /// 本体ウィンドウへ直接差し込むカテゴリ一覧パネル。
    /// 各詳細ウィンドウのステータス表示部（content_stats）の直後に
    /// AllEditor セクションを挿入するが、パネル内にはカテゴリボタン一覧
    /// だけを置き、編集行そのものは置かない（統計表示を押し流さないため）。
    /// カテゴリを選ぶと独自ウィンドウ（EditorWindow）の専用ページが開く。
    /// 独自ウィンドウ側も同じ NativePanel を行部品として使う（IEditorUi）。
    ///
    /// 寸法の決め方（プレハブ実物 docs/prefab-structure.md 準拠）:
    /// 本体 Content の VLG は childControlWidth=0 で子の幅を設定しないため、
    /// パネル自身が本体セクションと同じ sizeDelta.x=210 を持つ。
    /// 内部は全階層 childControlWidth/Height=true に統一し、各行・各部品は
    /// LayoutElement の申告寸法と実寸（sizeDelta / SetSize）を一致させる。
    /// ContentSizeFitter は使わない（高さは VLG の preferred height で決まる）。
    /// 行の見た目は本体 KeyValueField（偶数行 #30322B・奇数行透明、
    /// 高さ13〜18・fontSize8・bestFit4-8、HLG padding L2 R2 spacing1）に合わせる。
    /// 赤い SimpleButton は使わず、± 等の小物も本体色の行ボタンにする。
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    internal class NativePanel : MonoBehaviour, IEditorUi
    {
        internal const string PanelName = "AllEditorNativePanel";
        internal const float PanelWidth = 210f;

        private Transform _body;
        private Action<NativePanel> _build;
        private string _search = "";
        private bool _collapsed;
        private int _rowIndex;
        private Text _headerText;
        private Text _headerArrow;
        private Image _headerArrowImage;
        private InputField _searchInput;
        // 検索入力のデバウンス（BUG-07/10）。1文字ごとに Rebuild すると
        // フォーカス・IME変換が切れるため、入力が止まってから1回だけ
        // onChanged を呼ぶ。パネル自身が保持するので、別パネル・別ページの
        // 検索と競合せず、無効化・再構築・ページ遷移で自動キャンセルされる。
        private Action<string> _searchPending;
        private float _searchDebounceUntil;
        private const float SearchDebounceSeconds = 0.45f;
        // タイルグリッドの現在行（BeginTileGrid〜EndTileGrid の間だけ使う）
        private Transform _tileRow;
        private int _tileInRow;
        private const int TileColumns = 4;
        private const float TileWidth = 50f;
        private const float TileHeight = 38f;

        internal Action OnEdited;
        // 独自ウィンドウ内蔵用: ヘッダー無し・ページ遷移の差し替え
        internal bool HideHeader;
        internal Action<string, object> ShowPageOverride;
        // タブ追随用（NativeInject.RegisterToTab が設定する）
        internal WindowMetaTab TabTarget;
        internal WindowMetaTabButtonsContainer TabContainer;

        public string SearchText => _search;

        internal void Init(Action<NativePanel> build, bool startCollapsed = false)
        {
            _build = build;
            _collapsed = startCollapsed;

            RectTransform rect = GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0.5f);
            // Content は childControlWidth=0 なので幅は自前で持つ（本体セクションと同じ210）。
            // 高さは Content の childControlHeight=1 が preferred height で決める。
            rect.sizeDelta = new Vector2(PanelWidth, 0f);
            transform.localScale = Vector3.one;

            var layout = gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.spacing = 0f;
            layout.padding = new RectOffset(0, 0, 0, 0);

            // 背景はレイアウト対象外の全面ストレッチ子にする
            // （パネル根に Image を置くと preferred height 計算に sprite 寸法が混ざる）
            var bgObject = new GameObject("AllEditorNativeBackground",
                typeof(Image), typeof(LayoutElement));
            bgObject.transform.SetParent(transform, false);
            bgObject.transform.localScale = Vector3.one;
            RectTransform bgRect = bgObject.GetComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;
            bgObject.GetComponent<LayoutElement>().ignoreLayout = true;
            Image bg = bgObject.GetComponent<Image>();
            bg.sprite = LoadSprite("ui/special/windowInnerSliced");
            bg.type = Image.Type.Sliced;
            bg.color = Color.white; // 本体 content_stats と同じ
            bg.raycastTarget = false;

            if (!HideHeader)
            {
                BuildHeader();
            }

            var bodyObject = new GameObject("AllEditorNativeBody", typeof(RectTransform));
            bodyObject.transform.SetParent(transform, false);
            bodyObject.transform.localScale = Vector3.one;
            bodyObject.GetComponent<RectTransform>().sizeDelta =
                new Vector2(PanelWidth, 0f);
            var bodyLayout = bodyObject.AddComponent<VerticalLayoutGroup>();
            bodyLayout.childControlWidth = true;
            bodyLayout.childControlHeight = true;
            bodyLayout.childForceExpandWidth = true;
            bodyLayout.childForceExpandHeight = false;
            bodyLayout.childAlignment = TextAnchor.UpperCenter;
            bodyLayout.spacing = 0f;
            bodyLayout.padding = new RectOffset(0, 0, 0, 0);
            _body = bodyObject.transform;
            _body.gameObject.SetActive(!_collapsed);
            RebuildHeaderOnly();
            Rebuild();
        }

        internal void SetBuild(Action<NativePanel> build)
        {
            // ウィンドウ再表示（OnEnable→Ensure）で検索文字列を消さない
            _build = build;
            Rebuild();
        }

        internal void ToggleCollapsed()
        {
            _collapsed = !_collapsed;
            if (_body != null)
            {
                _body.gameObject.SetActive(!_collapsed);
            }
            RebuildHeaderOnly();
            if (!_collapsed)
            {
                // 折りたたみ中は構築を遅延しているので展開時に組み立てる
                Rebuild();
            }
            else
            {
                RefreshParentLayout();
            }
        }

        /// <summary>
        /// パネル自身だけでなく親 Content の再計算も行う。
        /// パネルだけ ForceRebuild しても、親 VLG+ContentSizeFitter の
        /// 高さ（スクロール範囲）が古いまま残る場合があるため。
        /// </summary>
        private void RefreshParentLayout()
        {
            if (!gameObject.activeInHierarchy)
            {
                return;
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(GetComponent<RectTransform>());
            RectTransform parent = transform.parent as RectTransform;
            if (parent != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(parent);
            }
        }

        internal void Expand()
        {
            if (_collapsed)
            {
                ToggleCollapsed();
            }
        }

        private void BuildHeader()
        {
            Transform row = NewRow(transform, 15f, solid: true);
            row.gameObject.name = "AllEditorNativeHeader";
            // ヘッダー行全体をボタン化する（赤い小ボタンは使わない）
            Image rowImage = row.GetComponent<Image>();
            rowImage.raycastTarget = true;
            Button button = row.gameObject.AddComponent<Button>();
            button.targetGraphic = rowImage;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(ToggleCollapsed);
            row.gameObject.AddComponent<RowHoverHighlight>()
                .Init(rowImage, rowImage.color);

            var iconObject = new GameObject("Icon", typeof(Image));
            iconObject.transform.SetParent(row, false);
            iconObject.transform.localScale = Vector3.one;
            Image icon = iconObject.GetComponent<Image>();
            icon.sprite = EditorIcon.Get();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            iconObject.GetComponent<RectTransform>().sizeDelta = new Vector2(14f, 14f);
            SetLayout(iconObject, 14f, 14f);

            _headerText = CreateText(row, HeaderLabel(), 8, TextAnchor.MiddleLeft,
                Color.white);
            SetLayout(_headerText.gameObject, 0f, 15f, flexibleWidth: 1f);

            // 開閉矢印は "▶"/"▼" の文字ではなく本体の矢印スプライトを使う
            // （展開=下向き、折りたたみ=右向きに回転）。取れなければ文字で代替
            Sprite arrow = EditorRowButton.ArrowSprite();
            if (arrow != null)
            {
                var arrowObject = new GameObject("Arrow", typeof(Image));
                arrowObject.transform.SetParent(row, false);
                arrowObject.transform.localScale = Vector3.one;
                arrowObject.GetComponent<RectTransform>().sizeDelta =
                    new Vector2(14f, 15f);
                _headerArrowImage = arrowObject.GetComponent<Image>();
                _headerArrowImage.sprite = arrow;
                _headerArrowImage.preserveAspect = true;
                _headerArrowImage.color = EditorRowButton.ValueColor;
                _headerArrowImage.raycastTarget = false;
                SetLayout(arrowObject, 14f, 15f);
            }
            else
            {
                _headerArrow = CreateText(row, _collapsed ? "▶" : "▼", 8,
                    TextAnchor.MiddleCenter, EditorRowButton.ValueColor);
                SetLayout(_headerArrow.gameObject, 14f, 15f);
            }
            RebuildHeaderOnly();
        }

        private string HeaderLabel()
        {
            return Loc.Get("alleditor_edit", "AllEditorで編集");
        }

        private void RebuildHeaderOnly()
        {
            if (_headerArrow != null)
            {
                _headerArrow.text = _collapsed ? "▶" : "▼";
            }
            if (_headerArrowImage != null)
            {
                // 下向き矢印: 展開時はそのまま、折りたたみ時は右向きへ回す
                _headerArrowImage.rectTransform.localRotation =
                    Quaternion.Euler(0f, 0f, _collapsed ? 90f : 0f);
            }
            if (_headerText != null)
            {
                _headerText.text = HeaderLabel();
            }
        }

        private void Update()
        {
            if (_searchPending == null)
            {
                return;
            }
            if (_collapsed)
            {
                // 折りたたみ中は構築しない。展開時の Rebuild が
                // 現在の検索文字列で組み立てるので保留は捨てる
                _searchPending = null;
                return;
            }
            if (Time.unscaledTime < _searchDebounceUntil)
            {
                return;
            }
            Action<string> pending = _searchPending;
            _searchPending = null;
            pending.Invoke(_search);
        }

        private void OnDisable()
        {
            // 閉じた・切り替えたパネルへ遅れて Rebuild しない
            _searchPending = null;
        }

        public void Rebuild()
        {
            // この再構築が最新の検索文字列を反映するので保留は不要。
            // ページ遷移・対象変更（SetBuild 経由）でも古い保留を残さない
            _searchPending = null;
            if (_body == null || _build == null)
            {
                return;
            }
            bool searchFocused = _searchInput != null && _searchInput.isFocused;
            for (int i = _body.childCount - 1; i >= 0; i--)
            {
                Transform child = _body.GetChild(i);
                // 破棄後に onEndEdit 等が呼ばれて落ちないよう、先にリスナーを外す
                foreach (InputField field in child.GetComponentsInChildren<InputField>(true))
                {
                    field.onEndEdit.RemoveAllListeners();
                    field.onValueChanged.RemoveAllListeners();
                    if (field.isFocused)
                    {
                        field.DeactivateInputField();
                    }
                }
                child.SetParent(null);
                Destroy(child.gameObject);
            }
            _searchInput = null;
            _rowIndex = 0;
            if (_collapsed)
            {
                RefreshParentLayout();
                return;
            }
            try
            {
                _build(this);
            }
            catch (Exception e)
            {
                AddLabel("Error: " + e.Message);
                Debug.LogWarning("[AllEditor] Native panel build failed: " + e);
            }
            RefreshParentLayout();
            if (searchFocused && _searchInput != null)
            {
                // 検索入力中の再構築でフォーカスを失わないよう、新しい入力欄へ戻す
                _searchInput.ActivateInputField();
                _searchInput.caretPosition = _searchInput.text.Length;
            }
        }

        public void ShowPage(string page, object target = null)
        {
            if (ShowPageOverride != null)
            {
                ShowPageOverride(page, target);
                return;
            }
            // 一覧・選択系ページは独自ウィンドウ側で開く
            EditorWindow.OpenDirect(page, target);
        }

        internal void ResetSearch()
        {
            _search = "";
            _searchPending = null;
        }

        // ---- 行部品（本体 KeyValueField 風） ----

        /// <summary>
        /// 幅210・指定高さの行。親 VLG（childControlWidth/Height=true）が
        /// LayoutElement 申告どおりの実寸に置く。背景は偶数行 #30322B・奇数行透明。
        /// solid=true の行（ボタン行）は奇数行も暗色で塗る（hover 表示のため）。
        /// </summary>
        private Transform NewRow(Transform parent, float height, bool solid = false)
        {
            var row = new GameObject("AllEditorRow", typeof(RectTransform));
            row.transform.SetParent(parent, false);
            row.transform.localScale = Vector3.one;
            row.GetComponent<RectTransform>().sizeDelta = new Vector2(PanelWidth, height);
            var layout = row.AddComponent<HorizontalLayoutGroup>();
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.spacing = 1f;
            layout.padding = new RectOffset(2, 2, 0, 0);
            var element = row.AddComponent<LayoutElement>();
            element.preferredWidth = PanelWidth;
            element.minWidth = PanelWidth;
            element.preferredHeight = height;
            element.minHeight = height;
            var bg = row.AddComponent<Image>();
            bg.color = solid
                ? EditorRowButton.RowEven
                : EditorRowButton.RowBackground(_rowIndex);
            _rowIndex++;
            bg.raycastTarget = false;
            return row.transform;
        }

        private Transform NewBodyRow(float height, bool solid = false)
        {
            return NewRow(_body, height, solid);
        }

        private static Text CreateText(Transform parent, string value, int size,
            TextAnchor anchor, Color color)
        {
            var obj = new GameObject("Text", typeof(Text));
            obj.transform.SetParent(parent, false);
            obj.transform.localScale = Vector3.one;
            obj.GetComponent<RectTransform>().sizeDelta = Vector2.zero;
            Text text = obj.GetComponent<Text>();
            text.font = LocalizedTextManager.current_font;
            text.fontSize = size;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 4;
            text.resizeTextMaxSize = size;
            text.alignment = anchor;
            text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.color = color;
            text.text = value ?? "";
            text.raycastTarget = false;
            return text;
        }

        /// <summary>
        /// LayoutElement 申告を実寸と一致させる。width=0 は可変幅ラベル用
        /// （flexibleWidth で残り幅を取る）。申告は Text/Image 自身の
        /// preferred 寸法より優先される（LayoutElement の priority が上）。
        /// </summary>
        private static void SetLayout(GameObject obj, float width, float height,
            float flexibleWidth = 0f)
        {
            var element = obj.GetComponent<LayoutElement>() ?? obj.AddComponent<LayoutElement>();
            if (width > 0f)
            {
                element.preferredWidth = width;
                element.minWidth = width;
            }
            else
            {
                element.preferredWidth = 10f;
                element.minWidth = 0f;
            }
            element.preferredHeight = height;
            element.minHeight = height;
            element.flexibleWidth = flexibleWidth;
            element.flexibleHeight = 0f;
        }

        public void AddHeader(string text)
        {
            Transform row = NewBodyRow(15f);
            Text label = CreateText(row, text, 9, TextAnchor.MiddleLeft, Color.white);
            label.fontStyle = FontStyle.Bold;
            SetLayout(label.gameObject, 0f, 15f, flexibleWidth: 1f);
        }

        public void AddLabel(string text)
        {
            Transform row = NewBodyRow(13f);
            Text label = CreateText(row, text, 8, TextAnchor.MiddleLeft,
                EditorRowButton.LabelColor);
            SetLayout(label.gameObject, 0f, 13f, flexibleWidth: 1f);
        }

        public void AddButton(string label, Action onClick)
        {
            // セクション見出し・アクションとも行自体をボタン化する
            // （全幅に伸ばした赤い SimpleButton は使わない）
            Color bg = EditorRowButton.RowBackground(_rowIndex);
            _rowIndex++;
            // 強制編集はラベルの「（強制）」表記だけで示し、色は本体行と同じにする。
            // クリックできる行は本体の表示行（13）より少し高い15にする
            GameObject button = EditorRowButton.Create(label, PanelWidth, 15f,
                bg, EditorRowButton.ValueColor,
                8, TextAnchor.MiddleLeft, onClick, suffix: ">");
            button.transform.SetParent(_body, false);
            SetLayout(button, PanelWidth, 15f);
        }

        public void AddIconButton(string label, Sprite icon, Color iconColor,
            Color? frameColor, Action<GameObject> tooltip, Action onClick)
        {
            Color bg = EditorRowButton.RowBackground(_rowIndex);
            _rowIndex++;
            GameObject button = EditorRowButton.Create(label, PanelWidth, 15f,
                bg, EditorRowButton.ValueColor,
                8, TextAnchor.MiddleLeft, onClick, suffix: ">",
                icon: icon, iconColor: iconColor, frameColor: frameColor,
                tooltip: tooltip);
            button.transform.SetParent(_body, false);
            SetLayout(button, PanelWidth, 15f);
        }

        // アイコンだけを公式ツールチップのホバー対象にする小ボタン。
        // 行全体をボタン化できないトグル／数値行用。
        private void AddRowIcon(Transform row, Sprite icon, Color iconColor,
            Color? frameColor, Action<GameObject> tooltip)
        {
            if (icon == null)
            {
                return;
            }
            GameObject frame = EditorRowButton.AddIcon(row, icon, iconColor,
                frameColor, inLayout: true);
            SetLayout(frame, 16f, 16f);
            if (tooltip != null)
            {
                Image frameImage = frame.GetComponent<Image>();
                frameImage.raycastTarget = true;
                Button button = frame.AddComponent<Button>();
                button.targetGraphic = frameImage;
                button.transition = Selectable.Transition.None;
                EditorRowButton.AttachTooltip(frame, tooltip);
            }
        }

        public void AddIconToggleRow(string label, Sprite icon, Color iconColor,
            Color? frameColor, Action<GameObject> tooltip,
            Func<bool> get, Action<bool> set)
        {
            Transform row = NewBodyRow(18f);
            AddRowIcon(row, icon, iconColor, frameColor, tooltip);
            Text text = CreateText(row, label, 8, TextAnchor.MiddleLeft,
                EditorRowButton.LabelColor);
            SetLayout(text.gameObject, 0f, 18f, flexibleWidth: 1f);
            var toggle = APrefab<NeoModLoader.General.UI.Prefabs.SwitchButton>.Instantiate(row);
            toggle.transform.localScale = Vector3.one;
            toggle.Setup(get(), () =>
            {
                set(!get());
                OnEdited?.Invoke();
            });
            toggle.GetComponent<RectTransform>().sizeDelta = new Vector2(50f, 18f);
            SetLayout(toggle.gameObject, 50f, 18f);
        }

        public void AddIconNumberRow(string label, Sprite icon,
            Action<GameObject> tooltip, Func<float> get, Action<float> set,
            float step = 1f, float min = float.MinValue, float max = float.MaxValue)
        {
            Transform row = NewBodyRow(15f);
            AddRowIcon(row, icon, EditorRowButton.IconSelected, null, tooltip);
            Text text = CreateText(row, label, 8, TextAnchor.MiddleLeft,
                EditorRowButton.LabelColor);
            SetLayout(text.gameObject, 0f, 15f, flexibleWidth: 1f);

            Action<float> apply = null;
            GameObject minus = EditorRowButton.Create("-", 13f, 13f,
                Color.white, EditorRowButton.ValueColor, 8,
                TextAnchor.MiddleCenter, () => apply(get() - step), framed: true);
            minus.transform.SetParent(row, false);
            SetLayout(minus, 13f, 13f);

            InputField input = null;
            input = CreateInput(row, 52f, Format(get()), value =>
            {
                if (input == null)
                {
                    return;
                }
                if (float.TryParse(value, NumberStyles.Float,
                        CultureInfo.InvariantCulture, out float parsed))
                {
                    apply(parsed);
                }
                else
                {
                    input.SetTextWithoutNotify(Format(get()));
                }
            });

            GameObject plus = EditorRowButton.Create("+", 13f, 13f,
                Color.white, EditorRowButton.ValueColor, 8,
                TextAnchor.MiddleCenter, () => apply(get() + step), framed: true);
            plus.transform.SetParent(row, false);
            SetLayout(plus, 13f, 13f);

            apply = value =>
            {
                float clamped = Mathf.Clamp(value, min, max);
                set(clamped);
                if (input != null)
                {
                    input.SetTextWithoutNotify(Format(get()));
                }
                OnEdited?.Invoke();
            };
        }


        // ---- 公式エディタ風タイルグリッド ----
        // 特徴・装備・修飾子・遺伝子のような「アイコン一覧をクリックで
        // 付け外し」するページ用。1行4タイル（50×38）で、アイコン＋
        // 選択枠＋名前ラベル＋公式ツールチップを持つ。
        // スクロールは TooltipHover（Enter/Exit のみ）と
        // ScrollableButton（本体部品。ホイール／ドラッグを親へ転送し、
        // ドラッグ中はボタンを無効化して誤クリックを防ぐ）で確保する。

        public void BeginTileGrid()
        {
            _tileRow = null;
            _tileInRow = 0;
        }

        public void EndTileGrid()
        {
            _tileRow = null;
            _tileInRow = 0;
        }

        public void AddIconTile(string label, Sprite icon, Color iconColor,
            Color? frameColor, Action<GameObject> tooltip, Action onClick)
        {
            CreateTile(label, icon, iconColor, frameColor, tooltip, onClick);
        }

        public void AddToggleTile(string label, Sprite icon,
            Action<GameObject> tooltip, Func<bool> get, Action<bool> set,
            Func<Color> iconColor, Func<Color?> frameColor)
        {
            GameObject tile = CreateTile(label, icon,
                iconColor != null ? iconColor() : Color.white,
                frameColor != null ? frameColor() : null, tooltip, null);
            Image frameImage = tile.transform.Find("OfficialIconFrame")
                ?.GetComponent<Image>();
            Image iconImage = tile.transform.Find("OfficialIconFrame/OfficialIcon")
                ?.GetComponent<Image>();
            tile.GetComponent<Button>().onClick.AddListener(() =>
            {
                set(!get());
                // 再構築せずタイル自身の明度・枠だけ更新する
                // （スクロール位置と検索フォーカスを保つため）
                if (iconImage != null && iconColor != null)
                {
                    iconImage.color = iconColor();
                }
                if (frameImage != null && frameColor != null)
                {
                    frameImage.color = frameColor()
                        ?? new Color(0f, 0f, 0f, 0f);
                }
                OnEdited?.Invoke();
            });
        }

        private GameObject CreateTile(string label, Sprite icon,
            Color iconColor, Color? frameColor,
            Action<GameObject> tooltip, Action onClick)
        {
            if (_tileRow == null || _tileInRow >= TileColumns)
            {
                _tileRow = NewBodyRow(TileHeight);
                _tileInRow = 0;
            }
            _tileInRow++;

            var tile = new GameObject("AllEditorTile", typeof(Image), typeof(Button));
            tile.transform.SetParent(_tileRow, false);
            tile.transform.localScale = Vector3.one;
            tile.GetComponent<RectTransform>().sizeDelta =
                new Vector2(TileWidth, TileHeight);
            Image bg = tile.GetComponent<Image>();
            bg.color = EditorRowButton.RowEven;
            bg.raycastTarget = true;
            Button button = tile.GetComponent<Button>();
            button.targetGraphic = bg;
            button.transition = Selectable.Transition.None;
            if (onClick != null)
            {
                button.onClick.AddListener(() =>
                {
                    onClick();
                    OnEdited?.Invoke();
                });
            }
            tile.AddComponent<RowHoverHighlight>()
                .Init(bg, EditorRowButton.RowEven);
            // ホイール／ドラッグを親 ScrollRect へ転送する本体部品。
            // これが無いとタイル上のドラッグスクロールで誤クリックする
            tile.AddComponent<ScrollableButton>();
            SetLayout(tile, TileWidth, TileHeight);

            if (icon != null)
            {
                GameObject frame = EditorRowButton.AddIcon(tile.transform,
                    icon, iconColor, frameColor);
                RectTransform frameRect = frame.GetComponent<RectTransform>();
                frameRect.anchorMin = new Vector2(0.5f, 1f);
                frameRect.anchorMax = new Vector2(0.5f, 1f);
                frameRect.pivot = new Vector2(0.5f, 1f);
                frameRect.anchoredPosition = new Vector2(0f, -2f);
                frameRect.sizeDelta = new Vector2(22f, 22f);
            }

            Text text = CreateText(tile.transform, label, 7,
                TextAnchor.MiddleCenter, EditorRowButton.LabelColor);
            RectTransform textRect = text.GetComponent<RectTransform>();
            textRect.anchorMin = new Vector2(0f, 0f);
            textRect.anchorMax = new Vector2(1f, 0f);
            textRect.pivot = new Vector2(0.5f, 0f);
            textRect.offsetMin = new Vector2(1f, 0f);
            textRect.offsetMax = new Vector2(-1f, 14f);

            EditorRowButton.AttachTooltip(tile, tooltip);
            return tile;
        }

        /// <summary>
        /// NML TextInput の代替。TextInput.SetSize は高さ14でテキスト幅を
        /// 11px（size.y/2+4）削ってアイコン用に空けるため、数値欄が狭くなる。
        /// こちらはアイコン無しで、背景全面がそのまま入力欄になる。
        /// </summary>
        private InputField CreateInput(Transform row, float width, string value,
            Action<string> onEndEdit)
        {
            var obj = new GameObject("AllEditorInput", typeof(Image), typeof(InputField));
            obj.transform.SetParent(row, false);
            obj.transform.localScale = Vector3.one;
            obj.GetComponent<RectTransform>().sizeDelta = new Vector2(width, 14f);
            Image bg = obj.GetComponent<Image>();
            bg.sprite = LoadSprite("ui/special/darkInputFieldEmpty");
            bg.type = Image.Type.Sliced;
            bg.raycastTarget = true;

            var textObject = new GameObject("Text", typeof(Text));
            textObject.transform.SetParent(obj.transform, false);
            textObject.transform.localScale = Vector3.one;
            RectTransform textRect = textObject.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(3f, 0f);
            textRect.offsetMax = new Vector2(-3f, 0f);
            Text text = textObject.GetComponent<Text>();
            text.font = LocalizedTextManager.current_font;
            text.fontSize = 8;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 4;
            text.resizeTextMaxSize = 8;
            text.alignment = TextAnchor.MiddleLeft;
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.color = Color.white;
            text.raycastTarget = false;

            InputField field = obj.GetComponent<InputField>();
            field.targetGraphic = bg;
            field.textComponent = text;
            field.caretColor = Color.white;
            field.selectionColor = new Color(1f, 0.737f, 0.4f, 0.45f);
            field.lineType = InputField.LineType.SingleLine;
            field.text = value ?? "";
            if (onEndEdit != null)
            {
                field.onEndEdit.AddListener(v => onEndEdit(v));
            }
            SetLayout(obj, width, 14f);
            return field;
        }

        /// <summary>戻る／ホームを縦2行ではなく横1行（高さ15）に圧縮する。</summary>
        public void AddNavRow(string backLabel, Action onBack,
            string homeLabel, Action onHome)
        {
            Transform row = NewBodyRow(15f);
            Color bg = EditorRowButton.RowBackground(_rowIndex - 1);
            if (onBack != null)
            {
                GameObject back = EditorRowButton.Create(backLabel, 102f, 15f, bg,
                    EditorRowButton.ValueColor, 8, TextAnchor.MiddleCenter, onBack);
                back.transform.SetParent(row, false);
                SetLayout(back, 102f, 15f);
                GameObject home = EditorRowButton.Create(homeLabel, 103f, 15f, bg,
                    EditorRowButton.ValueColor, 8, TextAnchor.MiddleCenter, onHome);
                home.transform.SetParent(row, false);
                SetLayout(home, 103f, 15f);
            }
            else
            {
                GameObject home = EditorRowButton.Create(homeLabel, 206f, 15f, bg,
                    EditorRowButton.ValueColor, 8, TextAnchor.MiddleCenter, onHome);
                home.transform.SetParent(row, false);
                SetLayout(home, 206f, 15f);
            }
        }

        public void AddNumberRow(string label, Func<float> get, Action<float> set,
            float step = 1f, float min = float.MinValue, float max = float.MaxValue)
        {
            Transform row = NewBodyRow(15f);
            Text text = CreateText(row, label, 8, TextAnchor.MiddleLeft,
                EditorRowButton.LabelColor);
            SetLayout(text.gameObject, 0f, 15f, flexibleWidth: 1f);

            Action<float> apply = null;
            GameObject minus = EditorRowButton.Create("-", 13f, 13f,
                Color.white, EditorRowButton.ValueColor, 8,
                TextAnchor.MiddleCenter, () => apply(get() - step), framed: true);
            minus.transform.SetParent(row, false);
            SetLayout(minus, 13f, 13f);

            InputField input = null;
            input = CreateInput(row, 52f, Format(get()), value =>
            {
                if (input == null)
                {
                    return;
                }
                if (float.TryParse(value, NumberStyles.Float,
                        CultureInfo.InvariantCulture, out float parsed))
                {
                    apply(parsed);
                }
                else
                {
                    input.SetTextWithoutNotify(Format(get()));
                }
            });

            GameObject plus = EditorRowButton.Create("+", 13f, 13f,
                Color.white, EditorRowButton.ValueColor, 8,
                TextAnchor.MiddleCenter, () => apply(get() + step), framed: true);
            plus.transform.SetParent(row, false);
            SetLayout(plus, 13f, 13f);

            apply = value =>
            {
                float clamped = Mathf.Clamp(value, min, max);
                set(clamped);
                if (input != null)
                {
                    input.SetTextWithoutNotify(Format(get()));
                }
                OnEdited?.Invoke();
            };
        }

        public void AddTextRow(string label, Func<string> get, Action<string> set)
        {
            Transform row = NewBodyRow(15f);
            Text text = CreateText(row, label, 8, TextAnchor.MiddleLeft,
                EditorRowButton.LabelColor);
            SetLayout(text.gameObject, 60f, 15f);
            CreateInput(row, 145f, get() ?? "", value =>
            {
                set(value ?? "");
                OnEdited?.Invoke();
            });
        }

        public void AddToggleRow(string label, Func<bool> get, Action<bool> set)
        {
            Transform row = NewBodyRow(18f);
            Text text = CreateText(row, label, 8, TextAnchor.MiddleLeft,
                EditorRowButton.LabelColor);
            SetLayout(text.gameObject, 0f, 18f, flexibleWidth: 1f);
            var toggle = APrefab<NeoModLoader.General.UI.Prefabs.SwitchButton>.Instantiate(row);
            toggle.transform.localScale = Vector3.one;
            toggle.Setup(get(), () =>
            {
                set(!get());
                OnEdited?.Invoke();
            });
            // SwitchButton は実寸 50×18 のまま置く（圧縮すると内部が崩れる）
            toggle.GetComponent<RectTransform>().sizeDelta = new Vector2(50f, 18f);
            SetLayout(toggle.gameObject, 50f, 18f);
        }

        public void AddSearchRow(Action<string> onChanged)
        {
            Transform row = NewBodyRow(15f);
            Text text = CreateText(row, Loc.Get("alleditor_search", "検索"), 8,
                TextAnchor.MiddleLeft, EditorRowButton.LabelColor);
            SetLayout(text.gameObject, 32f, 15f);
            InputField input = CreateInput(row, 173f, _search, null);
            _searchInput = input;
            input.onValueChanged.AddListener(value =>
            {
                // 文字列自体は即時反映し、再構築だけ Update で遅延させる
                _search = value ?? "";
                _searchPending = onChanged;
                _searchDebounceUntil = Time.unscaledTime + SearchDebounceSeconds;
            });
        }

        public bool MatchesSearch(string name, string id)
        {
            if (string.IsNullOrEmpty(_search))
            {
                return true;
            }
            return (name != null && name.IndexOf(_search, StringComparison.OrdinalIgnoreCase) >= 0)
                || (id != null && id.IndexOf(_search, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private static string Format(float value)
        {
            return value.ToString("0.###", CultureInfo.InvariantCulture);
        }

        internal static Sprite LoadSprite(string path)
        {
            try
            {
                Sprite sprite = SpriteTextureLoader.getSprite(path);
                if (sprite != null)
                {
                    return sprite;
                }
            }
            catch (Exception)
            {
            }
            try
            {
                return Resources.Load<Sprite>(path);
            }
            catch (Exception)
            {
                return null;
            }
        }
    }

    /// <summary>
    /// 各本体ウィンドウへのパネル差し込み。
    /// 配置先はステータス表示部 content_stats の直後（亜種は遺伝子エディタ部
    /// content_gene_editor の直後を優先、世界法則はスクロール内容の末尾）。
    /// パネルは配置先セクションが属するタブの tab_elements へ登録し、
    /// タブ切替に追随して表示・非表示させる（他タブに残らない）。
    /// 都市は資源・食料欄にも Sandbox 方式の「+」ボタンを置く。
    /// </summary>
    internal static class NativeInject
    {
        internal static void Ensure(MonoBehaviour window, string kind)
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
                Action<NativePanel> build = panel => BuildFor(panel, window, kind);
                Transform parent;
                int siblingIndex;
                Transform anchor;
                bool hasAnchor = FindAnchor(scrollWindow, kind,
                    out parent, out siblingIndex, out anchor);

                NativePanel existing = FindPanel(scrollWindow);
                if (existing != null)
                {
                    existing.OnEdited = RefreshNative(window);
                    RegisterToTab(scrollWindow, existing, anchor);
                    existing.SetBuild(build);
                    if (kind == "city")
                    {
                        EnsureCityPlusButtons(scrollWindow, existing);
                    }
                    if (kind == "subspecies")
                    {
                        EnsureGeneForceEditButton(scrollWindow, window);
                    }
                    return;
                }

                if (!hasAnchor)
                {
                    return;
                }
                var panelObject = new GameObject(NativePanel.PanelName, typeof(RectTransform));
                panelObject.transform.SetParent(parent, false);
                panelObject.transform.localScale = Vector3.one;
                panelObject.transform.SetSiblingIndex(siblingIndex);
                var panel = panelObject.AddComponent<NativePanel>();
                panel.OnEdited = RefreshNative(window);
                panel.Init(build, startCollapsed: true);
                RegisterToTab(scrollWindow, panel, anchor);
                if (kind == "city")
                {
                    EnsureCityPlusButtons(scrollWindow, panel);
                }
                if (kind == "subspecies")
                {
                    EnsureGeneForceEditButton(scrollWindow, window);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AllEditor] Failed to inject native panel (" + kind + "): " + e);
            }
        }

        /// <summary>タブ列の編集ボタンからパネルの開閉を切り替える。無ければ false。</summary>
        internal static bool TogglePanel(MonoBehaviour window, string kind)
        {
            try
            {
                ScrollWindow scrollWindow = window != null
                    ? window.GetComponentInParent<ScrollWindow>() : null;
                NativePanel panel = scrollWindow != null ? FindPanel(scrollWindow) : null;
                if (panel == null)
                {
                    Ensure(window, kind);
                    panel = scrollWindow != null ? FindPanel(scrollWindow) : null;
                    if (panel == null)
                    {
                        return false;
                    }
                    ShowPanelTab(panel);
                    panel.Expand();
                    return true;
                }
                if (!panel.gameObject.activeInHierarchy)
                {
                    // 別タブ表示中で隠れている場合は、パネルのタブへ移って展開する
                    ShowPanelTab(panel);
                    panel.Expand();
                    return true;
                }
                panel.ToggleCollapsed();
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AllEditor] Failed to toggle native panel (" + kind + "): " + e);
                return false;
            }
        }

        private static void ShowPanelTab(NativePanel panel)
        {
            if (panel.TabContainer != null && panel.TabTarget != null
                && !panel.TabContainer.isActiveTab(panel.TabTarget))
            {
                panel.TabContainer.showTab(panel.TabTarget);
            }
            else if (!panel.gameObject.activeSelf)
            {
                panel.gameObject.SetActive(true);
            }
        }

        /// <summary>
        /// パネルを配置先セクション（anchor）が属するタブの tab_elements へ登録し、
        /// 現在のタブに合わせて表示状態を同期する。
        /// anchor が無い画面（世界法則）は content_main のタブ（Main）へ入れる。
        /// 登録後は本体のタブ切替（hideAllTabContent→選択タブの要素だけ有効化）が
        /// そのままパネルの表示制御になる。
        /// </summary>
        private static void RegisterToTab(ScrollWindow scrollWindow, NativePanel panel,
            Transform anchor)
        {
            try
            {
                WindowMetaTabButtonsContainer container = scrollWindow.tabs;
                if (container == null)
                {
                    return;
                }
                WindowMetaTab[] tabs =
                    container.GetComponentsInChildren<WindowMetaTab>(true);
                if (tabs.Length == 0)
                {
                    return;
                }
                WindowMetaTab target = null;
                if (anchor != null)
                {
                    foreach (WindowMetaTab tab in tabs)
                    {
                        if (tab.tab_elements != null
                            && tab.tab_elements.Contains(anchor))
                        {
                            target = tab;
                            break;
                        }
                    }
                }
                if (target == null)
                {
                    // 世界法則など: content_main を含むタブ（Main）を探す
                    foreach (WindowMetaTab tab in tabs)
                    {
                        if (tab.tab_elements == null)
                        {
                            continue;
                        }
                        foreach (Transform element in tab.tab_elements)
                        {
                            if (element != null && element.name == "content_main")
                            {
                                target = tab;
                                break;
                            }
                        }
                        if (target != null)
                        {
                            break;
                        }
                    }
                }
                if (target == null)
                {
                    target = container.tab_default;
                }
                if (target == null)
                {
                    foreach (WindowMetaTab tab in tabs)
                    {
                        if (tab.tab_elements != null && tab.tab_elements.Count > 0)
                        {
                            target = tab;
                            break;
                        }
                    }
                }
                if (target == null)
                {
                    return;
                }
                if (target.tab_elements == null)
                {
                    target.tab_elements = new List<Transform>();
                }
                // 再登録時は旧タブから外す（複数タブに残ると表示制御が競合する）
                foreach (WindowMetaTab tab in tabs)
                {
                    if (tab != target && tab.tab_elements != null)
                    {
                        tab.tab_elements.Remove(panel.transform);
                    }
                }
                if (!target.tab_elements.Contains(panel.transform))
                {
                    target.tab_elements.Add(panel.transform);
                }
                panel.TabTarget = target;
                panel.TabContainer = container;
                // 登録前にタブ切替が済んでいた場合に備え、現在のタブへ同期する
                WindowMetaTab active = container.getActiveTab();
                panel.gameObject.SetActive(active == target);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AllEditor] Failed to register panel to tab: " + e);
            }
        }

        private static NativePanel FindPanel(ScrollWindow scrollWindow)
        {
            Transform found = scrollWindow.transform.FindRecursive(NativePanel.PanelName);
            return found != null ? found.GetComponent<NativePanel>() : null;
        }

        private static Action RefreshNative(MonoBehaviour window)
        {
            return () =>
            {
                try
                {
                    StatsWindow statsWindow = window as StatsWindow
                        ?? window.GetComponentInParent<StatsWindow>();
                    if (statsWindow != null)
                    {
                        statsWindow.updateStats();
                    }
                }
                catch (Exception)
                {
                    // 本体表示の更新失敗で編集自体は止めない
                }
            };
        }

        private static bool FindAnchor(ScrollWindow scrollWindow, string kind,
            out Transform parent, out int siblingIndex, out Transform anchor)
        {
            parent = null;
            siblingIndex = 0;
            anchor = null;
            string[] anchorNames = kind == "subspecies"
                ? new[] { "content_gene_editor", "content_stats" }
                : new[] { "content_stats" };
            // 名前検索は transform_content 直下だけに限る。
            // unit にはルート直下にデバッグ用の同名 content_stats があり、
            // FindRecursive の兄弟順に依存すると誤爆しうるため。
            Transform content = scrollWindow.transform_content;
            if (content != null)
            {
                foreach (string anchorName in anchorNames)
                {
                    Transform found = content.Find(anchorName);
                    if (found != null)
                    {
                        anchor = found;
                        parent = content;
                        siblingIndex = found.GetSiblingIndex() + 1;
                        return true;
                    }
                }
            }
            // 世界法則など content_stats が無い画面はスクロール内容の末尾へ
            if (scrollWindow.transform_content != null)
            {
                parent = scrollWindow.transform_content;
                siblingIndex = parent.childCount;
                return true;
            }
            return false;
        }

        /// <summary>
        /// パネル内はカテゴリ一覧だけを構築する。編集行は置かず、
        /// カテゴリ選択で独自ウィンドウの専用ページへ遷移する
        /// （NativePanel.ShowPage → EditorWindow.OpenDirect）。
        /// </summary>
        private static void BuildFor(NativePanel panel, MonoBehaviour window, string kind)
        {
            switch (kind)
            {
                case "unit":
                    UnitPages.BuildHome(panel);
                    break;
                case "subspecies":
                    UnitPages.BuildSubspecies(panel,
                        (window as IMetaWindow)?.getCoreObject() as Subspecies);
                    break;
                case "world":
                    MetaPages.BuildWorld(panel);
                    break;
                default:
                    MetaPages.BuildMetaDetail(panel, kind,
                        (window as IMetaWindow)?.getCoreObject());
                    break;
            }
        }

        /// <summary>
        /// 公式遺伝子エディタ（亜種ウィンドウ Genetics タブの
        /// content_gene_editor）の中へ「遺伝子を強制編集する」ボタンを
        /// 置く。押すと AllEditor の遺伝子強制編集ページ
        /// （増幅座・空虚座への配置、座種別変換、未解放遺伝子、
        /// 染色体追加/削除）を選択中の亜種で直接開く。
        /// 配置はタイトル直下の通常フロー行（VLG が高さを決める）で、
        /// Genetics タブの tab_elements 配下なので他タブには出ない。
        /// </summary>
        private static void EnsureGeneForceEditButton(
            ScrollWindow scrollWindow, MonoBehaviour window)
        {
            try
            {
                Transform container = scrollWindow.transform_content != null
                    ? scrollWindow.transform_content.Find("content_gene_editor")
                    : null;
                if (container == null
                    || container.Find("AllEditorGeneForceEditButton") != null)
                {
                    return;
                }
                GameObject button = EditorRowButton.Create(
                    Loc.Get("alleditor_force_edit_genes", "遺伝子を強制編集する"),
                    NativePanel.PanelWidth, 15f,
                    EditorRowButton.RowEven, EditorRowButton.ValueColor,
                    8, TextAnchor.MiddleLeft, () =>
                    {
                        Subspecies sub = (window as IMetaWindow)
                                ?.getCoreObject() as Subspecies
                            ?? SelectedMetas.selected_subspecies;
                        if (sub != null && !sub.isRekt())
                        {
                            EditorWindow.OpenDirect("subspecies_genes", sub);
                        }
                    }, suffix: ">", icon: EditorIcon.Get());
                button.name = "AllEditorGeneForceEditButton";
                button.transform.SetParent(container, false);
                button.transform.localScale = Vector3.one;
                // タイトル（tab_title_container_genetics）の直下へ
                button.transform.SetSiblingIndex(1);
                var element = button.AddComponent<LayoutElement>();
                element.preferredWidth = NativePanel.PanelWidth;
                element.minWidth = NativePanel.PanelWidth;
                element.preferredHeight = 15f;
                element.minHeight = 15f;
            }
            catch (Exception e)
            {
                Debug.LogWarning(
                    "[AllEditor] Failed to add gene force edit button: " + e);
            }
        }

        /// <summary>
        /// 都市ウィンドウの資源・食料欄へ「+」ボタンを右上オーバーレイで置く。
        /// 本体の content_grid は移動しない（構造変更の影響を避ける）。
        /// ignoreLayout でレイアウト計算から外し、container 右上へ固定する。
        /// 押すと独自ウィンドウの資源・食料在庫ページへ直接飛ぶ。
        /// </summary>
        private static void EnsureCityPlusButtons(ScrollWindow scrollWindow, NativePanel panel)
        {
            foreach (string containerName in new[] { "content_resources", "content_food" })
            {
                try
                {
                    // 同名要素が他パネルにもあるため Content 直下だけを探す
                    Transform container = scrollWindow.transform_content != null
                        ? scrollWindow.transform_content.Find(containerName) : null;
                    if (container == null
                        || container.Find("AllEditorPlusButton") != null)
                    {
                        continue;
                    }
                    GameObject button = EditorRowButton.Create("+", 13f, 13f,
                        Color.white, EditorRowButton.ValueColor, 8,
                        TextAnchor.MiddleCenter, () =>
                    {
                        City city = SelectedMetas.selected_city;
                        if (city != null && !city.isRekt())
                        {
                            EditorWindow.OpenDirect("meta:city:resources", city);
                        }
                        else
                        {
                            ShowPanelTab(panel);
                            panel.Expand();
                            panel.Rebuild();
                        }
                    }, framed: true);
                    button.name = "AllEditorPlusButton";
                    button.transform.SetParent(container, false);
                    button.transform.localScale = Vector3.one;
                    RectTransform buttonRect = button.GetComponent<RectTransform>();
                    buttonRect.anchorMin = new Vector2(1f, 1f);
                    buttonRect.anchorMax = new Vector2(1f, 1f);
                    buttonRect.pivot = new Vector2(1f, 1f);
                    buttonRect.anchoredPosition = new Vector2(-2f, -2f);
                    buttonRect.sizeDelta = new Vector2(13f, 13f);
                    var buttonElement = button.AddComponent<LayoutElement>();
                    buttonElement.ignoreLayout = true;
                    buttonElement.preferredWidth = 13f;
                    buttonElement.minWidth = 13f;
                    buttonElement.preferredHeight = 13f;
                    buttonElement.minHeight = 13f;
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[AllEditor] Failed to add city plus button ("
                        + containerName + "): " + e);
                }
            }
        }
    }

    /// <summary>世界法則ウィンドウへワールド編集パネルを差し込む。</summary>
    [HarmonyPatch(typeof(WorldLawsWindow), "OnEnable")]
    internal static class WorldLawsWindowInjectPatch
    {
        private static void Postfix(WorldLawsWindow __instance)
        {
            NativeInject.Ensure(__instance, "world");
        }
    }
}
