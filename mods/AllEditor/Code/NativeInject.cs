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
        // FrameSelected の不透明版。選択中・ON の文字色に使う
        internal static readonly Color SelectedColor = Toolbox.makeColor("#7FFF75");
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
            Action<GameObject> tooltip = null, bool? selected = null)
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

            if (selected.HasValue)
            {
                // 選択中（分割ボタンの現在値・付与中ランク等）の緑枠。
                // windowInnerSliced を FrameSelected で薄く重ね、文字・
                // アイコンより下に置く。表示切替は呼び出し側が
                // "AllEditorSelectedFrame" の SetActive で行う
                var frameObject = new GameObject("AllEditorSelectedFrame",
                    typeof(Image));
                frameObject.transform.SetParent(obj.transform, false);
                frameObject.transform.localScale = Vector3.one;
                RectTransform frameRect =
                    frameObject.GetComponent<RectTransform>();
                frameRect.anchorMin = Vector2.zero;
                frameRect.anchorMax = Vector2.one;
                frameRect.offsetMin = Vector2.zero;
                frameRect.offsetMax = Vector2.zero;
                Image frame = frameObject.GetComponent<Image>();
                frame.sprite = NativePanel.LoadSprite(
                    "ui/special/windowInnerSliced");
                frame.type = Image.Type.Sliced;
                frame.color = FrameSelected;
                frame.raycastTarget = false;
                frameObject.SetActive(selected.Value);
            }

            var textObject = new GameObject("Text", typeof(Text));
            textObject.transform.SetParent(obj.transform, false);
            textObject.transform.localScale = Vector3.one;
            RectTransform textRect = textObject.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(icon != null ? 18f : 2f, 0f);
            // 右端マークとラベルが重ならないよう、その分だけ詰める
            textRect.offsetMax = new Vector2(
                string.IsNullOrEmpty(suffix) ? -2f : -14f, 0f);
            Text text = textObject.GetComponent<Text>();
            text.font = LocalizedTextManager.current_font;
            text.fontSize = fontSize;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 5;
            text.resizeTextMaxSize = fontSize;
            text.alignment = alignment;
            text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.color = textColor;
            text.text = label ?? "";
            NativePanel.ApplyRtl(text);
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
                    // iconArrowDOWN は名前と違い実物が上向きのため、
                    // 時計回りに90度回すと右向きになる（実画面確認済み）
                    arrowRect.localRotation = Quaternion.Euler(0f, 0f, -90f);
                    Image arrowImage = arrowObject.GetComponent<Image>();
                    arrowImage.sprite = arrow;
                    arrowImage.preserveAspect = true;
                    arrowImage.color = textColor;
                    arrowImage.raycastTarget = false;
                    return obj;
                }
                // 矢印スプライトが取れない環境では何も出さない
                // （テキスト「>」は廃止。遷移可否は行色でも分かる）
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
            frameRect.sizeDelta = new Vector2(14f, 14f);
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
        private KeyValueField _kv;
        // KeyValueField 自身も IPointerEnter/Exit で背景を
        // highlight_color (#111111) へ差し替え、入場時に捕まえた
        // _not_highlight_color へ戻す（本体ソース確認済み）。
        // 同じ行へ両方付けると実行順次第で「入場時にハイライト色を
        // 通常色として捕まえる」競合が起き、退出後も暗いまま残る。
        // そのため KV 行では _not_highlight_color を常に通常色へ
        // 同期し、どちらの順で呼ばれても通常色へ戻るようにする
        private static readonly System.Reflection.FieldInfo KvNotHighlightField =
            typeof(KeyValueField).GetField("_not_highlight_color",
                System.Reflection.BindingFlags.NonPublic
                | System.Reflection.BindingFlags.Instance);

        internal void Init(Image image, Color normal,
            KeyValueField kv = null)
        {
            _image = image;
            _normal = normal;
            _kv = kv;
            SyncKvNormal();
        }

        /// <summary>通常色の差し替え（強制編集トグルの ON/OFF 等）。</summary>
        internal void SetNormal(Color normal)
        {
            _normal = normal;
            SyncKvNormal();
            RefreshColor();
        }

        private void SyncKvNormal()
        {
            if (_kv != null && KvNotHighlightField != null)
            {
                KvNotHighlightField.SetValue(_kv, _normal);
            }
        }

        private void RefreshColor()
        {
            SyncKvNormal();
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
    /// 公式 KeyValueField 行のコールバック再バインド。
    /// KeyValueField.OnDisable が on_click_value / on_hover_value を
    /// null にするため、タブ切替・折りたたみで無効化された行が
    /// 再表示されてもクリックとツールチップが効くよう、
    /// OnEnable のたびに保持したデリゲートを戻す。
    /// </summary>
    internal class OfficialRowBinding : MonoBehaviour
    {
        private KeyValueField _row;
        private Action _click;
        private Action<GameObject> _tooltip;

        internal void Init(KeyValueField row, Action click,
            Action<GameObject> tooltip)
        {
            _row = row;
            _click = click;
            _tooltip = tooltip;
            Bind();
        }

        private void OnEnable()
        {
            Bind();
        }

        private void Bind()
        {
            if (_row == null)
            {
                return;
            }
            _row.on_click_value = _click == null ? (UnityEngine.Events.UnityAction)null
                : () =>
                {
                    SoundBox.click();
                    _click();
                };
            _row.on_hover_value = _tooltip == null ? (UnityEngine.Events.UnityAction)null
                : () =>
                {
                    try { _tooltip(_row.gameObject); } catch (Exception) { }
                };
            _row.on_hover_value_out = Tooltip.hideTooltip;
        }
    }

    /// <summary>
    /// 本体ウィンドウへ直接差し込む編集パネル。
    /// 鉛筆タブ（tab_alleditor）内ではカテゴリ一覧⇄専用ページ⇄ピッカーを
    /// このパネル内で完結させ、独自ウィンドウへは飛ばない。ページ構築は
    /// EditorWindow.BuildPage と共通化し、履歴・戻る・検索リセット・
    /// スクロール位置（進む=先頭、戻る=離れた位置）をここで持つ。
    /// 独自ウィンドウは左一覧から開かれた
    /// 場合とタブ列が無い画面でのフォールバックに退避する。
    /// 独自ウィンドウ側も同じ NativePanel を行部品として使う（IEditorUi）。
    ///
    /// 寸法の決め方（プレハブ実物 docs/prefab-structure.md 準拠）:
    /// 本体 Content の VLG は childControlWidth=0 で子の幅を設定しないため、
    /// パネル自身が本体セクションと同じ sizeDelta.x=210 を持つ。
    /// 内部は全階層 childControlWidth/Height=true に統一し、各行・各部品は
    /// LayoutElement の申告寸法と実寸（sizeDelta / SetSize）を一致させる。
    /// ContentSizeFitter は使わない（高さは VLG の preferred height で決まる）。
    /// 行の見た目は本体 KeyValueField（fontSize8・bestFit4-8、
    /// HLG padding L2 R2 spacing1）に合わせ、用途で分ける:
    /// 数値・情報行だけ偶奇縞（checkOddEvenColor）、メニュー／
    /// アクションボタンは windowInnerSliced 枠の均一背景（高さ18）＋
    /// ホバー #111111、見出しは透明背景＋太字白（前に4px余白）。
    /// 赤い SimpleButton は使わず、± 等の小物も本体色の行ボタンにする。
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    internal class NativePanel : MonoBehaviour, IEditorUi
    {
        internal const string PanelName = "AllEditorNativePanel";
        internal const float PanelWidth = 210f;

        private Transform _body;
        // ルート（カテゴリ一覧）の構築。ページ遷移中は _page 側を構築する
        private Action<NativePanel> _build;
        private string _page;
        private object _target;
        // ルートは page=null で積む。各エントリはそのページを離れた
        // 時点のスクロール位置を持ち、戻る時に復元する
        private readonly Stack<EditorHistoryEntry> _history =
            new Stack<EditorHistoryEntry>();
        // 戻りで復元するスクロール位置。遷移直後に1回当て、レイアウトが
        // 1フレーム遅れて確定した場合に備えて LateUpdate でもう1回当てる
        private float? _pendingScrollY;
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
        // 再構築の再入防止と、選択操作の遅延。
        // 入力欄の onEndEdit は EventSystem の選択解除（OnDeselect）
        // の最中に呼ばれるため、その場で SetSelectedGameObject や
        // ActivateInputField を呼ぶと Unity が
        // "Attempting to select while already selecting an object."
        // を出す。選択操作は LateUpdate（イベント処理の外）へ回す。
        private bool _rebuilding;
        private bool _rebuildPending;
        private bool _pendingSearchFocus;
        private int _pendingSearchCaret;
        // タイルグリッド（BeginTileGrid〜EndTileGrid の間だけ使う）。
        // 公式 AugmentationCategory（ActorTraitGroup プレハブ実測）:
        // 幅210、Title 高さ15、TraitsGroup は GridLayoutGroupExtended
        // padding(3,3,4,4)・cell(19,19)・spacing(4,4)・UpperCenter・
        // Flexible で 9列（9*19+8*4=203、内寸204）。
        // ボタン内アイコンは 22.4×22.4（セルより大きく溢れる）、
        // SelectedIcon はセル+4 の 23×23。ラベル・ID は出さず、
        // 名前はホバーの公式ツールチップで見る。
        private Transform _tileGrid;
        // 表カード箱（連続する Table 行を1つの枠に包む）
        private Transform _tableCard;
        private int _tileColumns = 9;
        private int _tileCount;
        private float _tileCell = 19f;
        private float _tileSpacingY = 4f;
        private int _tilePadTop = 4;
        private int _tilePadBottom = 4;

        internal Action OnEdited;
        // 独自ウィンドウ内蔵用: ヘッダー無し・ページ遷移の差し替え
        internal bool HideHeader;
        internal Action<string, object> ShowPageOverride;
        // タブ追随用（NativeInject.RegisterToTab が設定する）
        internal WindowMetaTab TabTarget;
        internal WindowMetaTabButtonsContainer TabContainer;
        // 本物の WindowMetaTab（編集タブ）配下かどうか
        internal bool IsEditorTab;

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
            bodyLayout.spacing = 3f;
            bodyLayout.padding = new RectOffset(0, 0, 0, 0);
            _body = bodyObject.transform;
            _body.gameObject.SetActive(!_collapsed);
            RebuildHeaderOnly();
            Rebuild();
        }

        internal void SetBuild(Action<NativePanel> build)
        {
            // ウィンドウ再表示（OnEnable→Ensure）。対象が変わっている
            // 可能性があるため、深いページに居てもルート（カテゴリ一覧）へ
            // 戻し、履歴と検索もリセットする
            _build = build;
            _page = null;
            _target = null;
            _history.Clear();
            _pendingScrollY = null;
            ResetSearch();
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
            // スクロール内容のルートまで一気に確定させる。パネルと
            // 直親だけだと ContentSizeFitter の高さが1フレーム遅れ、
            // 座数を増やした直後にスクロール範囲が跳ねて見える。
            RectTransform root = GetComponent<RectTransform>();
            for (Transform current = transform.parent; current != null;
                current = current.parent)
            {
                ScrollRect scrollRect = current.GetComponent<ScrollRect>();
                if (scrollRect != null && scrollRect.content != null)
                {
                    root = scrollRect.content;
                    break;
                }
                if (current is RectTransform rect)
                {
                    root = rect;
                }
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(root);
        }

        /// <summary>
        /// 所属スクロールの内容位置。座数追加などで内容が伸びても
        /// 表示位置が跳ねないよう、再構築前後で保持する。
        /// ページ遷移は呼び出し側が後から上書きする
        /// （進む=先頭、戻る=履歴に残した離れた位置）。
        /// </summary>
        private RectTransform ScrollContent()
        {
            ScrollWindow scrollWindow =
                GetComponentInParent<ScrollWindow>();
            if (scrollWindow != null && scrollWindow.scrollRect != null)
            {
                return scrollWindow.scrollRect.content;
            }
            return null;
        }

        internal void Expand()
        {
            if (_collapsed)
            {
                ToggleCollapsed();
            }
        }

        internal void SetHideHeader(bool hide)
        {
            HideHeader = hide;
            Transform header = transform.Find("AllEditorNativeHeader");
            if (header != null)
            {
                header.gameObject.SetActive(!hide);
            }
            if (hide && _collapsed)
            {
                _collapsed = false;
                if (_body != null)
                {
                    _body.gameObject.SetActive(true);
                }
                Rebuild();
            }
        }

        private void BuildHeader()
        {
            // ヘッダーも公式 KeyValueField 行（フォールバック時は自前行）。
            // 開閉アクションなのでボタン様式（枠付き均一背景・高さ18）
            RowParts parts = CreateRow(transform, 18f, HeaderLabel(),
                EditorIcon.Get(), Color.white, null, null, ToggleCollapsed,
                null, Color.white, bold: true, style: RowStyle.Button);
            Transform row = parts.Row;
            row.gameObject.name = "AllEditorNativeHeader";
            _headerText = parts.Label;

            // 開閉矢印は "▶"/"▼" の文字ではなく本体の矢印スプライトを使う
            // （実物は上向き。展開=180度で下向き、折りたたみ=-90度で
            // 右向き）。取れなければ文字で代替
            Sprite arrow = EditorRowButton.ArrowSprite();
            if (arrow != null)
            {
                var arrowObject = new GameObject("Arrow", typeof(Image));
                arrowObject.transform.SetParent(row, false);
                arrowObject.transform.localScale = Vector3.one;
                arrowObject.GetComponent<RectTransform>().sizeDelta =
                    new Vector2(14f, 18f);
                _headerArrowImage = arrowObject.GetComponent<Image>();
                _headerArrowImage.sprite = arrow;
                _headerArrowImage.preserveAspect = true;
                _headerArrowImage.color = EditorRowButton.ValueColor;
                _headerArrowImage.raycastTarget = false;
                SetLayout(arrowObject, 14f, 18f);
            }
            else
            {
                _headerArrow = CreateText(row, _collapsed ? "▶" : "▼", 8,
                    TextAnchor.MiddleCenter, EditorRowButton.ValueColor);
                SetLayout(_headerArrow.gameObject, 14f, 18f);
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
                // 実物は上向き矢印: 展開時は180度で下向き、
                // 折りたたみ時は-90度で右向きへ回す
                _headerArrowImage.rectTransform.localRotation =
                    Quaternion.Euler(0f, 0f, _collapsed ? -90f : 180f);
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

        private void LateUpdate()
        {
            // 再構築中に重なった再構築要求は、イベント処理の外で1回だけ実行
            if (_rebuildPending)
            {
                _rebuildPending = false;
                Rebuild();
            }
            if (_pendingScrollY.HasValue)
            {
                // 戻り位置の再適用。遷移直後の適用時点でコンテンツ高さが
                // 未確定だと範囲外として寄せられる場合があるため、
                // レイアウト確定後の LateUpdate でもう1回当てる。
                // 再構築保留があった場合は上の Rebuild の後になる
                float scrollY = _pendingScrollY.Value;
                _pendingScrollY = null;
                ApplyScrollY(scrollY);
            }
            if (_pendingSearchFocus)
            {
                _pendingSearchFocus = false;
                if (_searchInput != null && !_searchInput.isFocused)
                {
                    _searchInput.ActivateInputField();
                    _searchInput.caretPosition = Mathf.Clamp(
                        _pendingSearchCaret, 0, _searchInput.text.Length);
                }
            }
        }

        private void OnDisable()
        {
            // 閉じた・切り替えたパネルへ遅れて Rebuild しない
            _searchPending = null;
            _rebuildPending = false;
            _pendingSearchFocus = false;
            _pendingScrollY = null;
        }

        public void Rebuild()
        {
            if (_rebuilding)
            {
                // 破棄・構築の最中に重なった要求は LateUpdate で1回だけ
                _rebuildPending = true;
                return;
            }
            _rebuilding = true;
            try
            {
                RebuildNow();
            }
            finally
            {
                _rebuilding = false;
            }
        }

        private void RebuildNow()
        {
            // この再構築が最新の検索文字列を反映するので保留は不要。
            // ページ遷移・対象変更（SetBuild 経由）でも古い保留を残さない
            _searchPending = null;
            if (_body == null || _build == null)
            {
                return;
            }
            bool searchFocused = _searchInput != null && _searchInput.isFocused;
            int searchCaret = searchFocused ? _searchInput.caretPosition : 0;
            // 内容が伸び縮みしても表示位置が跳ねないよう保持する
            RectTransform scrollContent = ScrollContent();
            float scrollY = scrollContent != null
                ? scrollContent.localPosition.y : 0f;
            if (_body.childCount > 0)
            {
                // 破棄されるタイルへ PointerExit は来ないため、ホバー中の
                // ツールチップが残らないよう先に消す（公式タイルの
                // TipButton には OnDisable が無い）
                Tooltip.hideTooltipNow();
                // ここで SetSelectedGameObject は呼ばない。入力欄の
                // onEndEdit 経由で再構築された場合、選択解除の最中
                // （OnDeselect 内）であり、選択操作を重ねると Unity が
                // "Attempting to select while already selecting an
                // object." を出す。選択中オブジェクトの破棄自体は
                // EventSystem 側で無効として扱われる。
            }
            _tileGrid = null;
            _tileCount = 0;
            _tableCard = null;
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
                if (_page != null)
                {
                    EditorWindow.BuildPage(this, _page, _target,
                        _history.Count > 0 ? (Action)GoBack : null);
                }
                else
                {
                    _build(this);
                }
            }
            catch (Exception e)
            {
                AddLabel("Error: " + e.Message);
                Debug.LogWarning("[AllEditor] Native panel build failed: " + e);
            }
            RefreshParentLayout();
            if (scrollContent != null)
            {
                // レイアウト確定後に元の表示位置へ戻す（内容が縮んで
                // 範囲外になった分は ScrollRect が次フレームで寄せる）
                Vector3 position = scrollContent.localPosition;
                position.y = Mathf.Max(0f, scrollY);
                scrollContent.localPosition = position;
            }
            if (searchFocused && _searchInput != null)
            {
                // 検索入力中の再構築でフォーカスを失わないよう、新しい
                // 入力欄へ戻す。選択操作はイベント処理の外（LateUpdate）
                // で行い、選択解除の最中と重ならないようにする
                _pendingSearchFocus = true;
                _pendingSearchCaret = searchCaret;
            }
        }

        public void ShowPage(string page, object target = null)
        {
            if (ShowPageOverride != null)
            {
                ShowPageOverride(page, target);
                return;
            }
            if (!IsEditorTab)
            {
                // タブ列が無い画面の折りたたみパネルでは完結させず、
                // 独自ウィンドウへ退避する
                EditorWindow.OpenDirect(page, target);
                return;
            }
            // 鉛筆タブ内で完結させる。現在地（ルートは page=null）と
            // 現在のスクロール位置を積み、戻る時にその位置へ復元する
            _history.Push(new EditorHistoryEntry(_page, _target,
                CaptureScrollY()));
            _page = page;
            _target = target;
            ResetSearch();
            Rebuild();
            ResetScrollToTop();
        }

        /// <summary>
        /// 外部入口（都市「+」等）から鉛筆タブ内の専用ページを直接開く。
        /// 戻る先はルート（カテゴリ一覧）だけにし、以前の深い履歴は捨てる。
        /// タブ切替自体は呼び出し側が公式作法（container.showTab）で行う。
        /// </summary>
        internal void OpenPage(string page, object target)
        {
            _history.Clear();
            // ルートを離れた位置は無いので先頭（0）へ戻す
            _history.Push(new EditorHistoryEntry(null, null, 0f));
            _page = page;
            _target = target;
            ResetSearch();
            Expand();
            Rebuild();
            ResetScrollToTop();
        }

        private void GoBack()
        {
            if (_history.Count == 0)
            {
                return;
            }
            EditorHistoryEntry prev = _history.Pop();
            _page = prev.Page;
            _target = prev.Target;
            ResetSearch();
            Rebuild();
            // 先頭ではなく、そのページを離れた位置へ戻す
            // （下の方の座を編集して戻っても同じ位置に戻れる）
            RestoreScrollY(prev.ScrollY);
        }

        /// <summary>
        /// 現在のスクロール位置（Content の localPosition.y、0=先頭）。
        /// ページを離れる時に履歴エントリへ残す。
        /// </summary>
        internal float CaptureScrollY()
        {
            RectTransform scrollContent = ScrollContent();
            return scrollContent != null
                ? Mathf.Max(0f, scrollContent.localPosition.y)
                : 0f;
        }

        /// <summary>
        /// 戻り遷移で、履歴に残した離れた位置へスクロールを復元する。
        /// Rebuild の再構築時保持（離れるページの位置）が先に走るため、
        /// 必ず Rebuild の後に呼ぶ。レイアウト確定後に当てることと、
        /// 確定が1フレーム遅れた場合の再適用（LateUpdate）まで持つ。
        /// 独自ウィンドウ（EditorWindow）の戻りからも使う。
        /// </summary>
        internal void RestoreScrollY(float scrollY)
        {
            _pendingScrollY = Mathf.Max(0f, scrollY);
            ApplyScrollY(_pendingScrollY.Value);
        }

        private void ApplyScrollY(float scrollY)
        {
            ScrollWindow scrollWindow =
                GetComponentInParent<ScrollWindow>();
            if (scrollWindow == null || scrollWindow.scrollRect == null
                || scrollWindow.scrollRect.content == null)
            {
                return;
            }
            // コンテンツ高さが未確定のまま当てると ScrollRect の
            // 範囲判定（Clamped）で寄せられてしまうため、先に
            // スクロール内容ルートまでレイアウトを確定させる
            RefreshParentLayout();
            RectTransform content = scrollWindow.scrollRect.content;
            RectTransform viewport = scrollWindow.scrollRect.viewport != null
                ? scrollWindow.scrollRect.viewport
                : scrollWindow.scrollRect.GetComponent<RectTransform>();
            // 戻り先が縮んでいた場合（座数減少等）は末尾へ寄せる。
            // Content は anchor/pivot とも上端で、localPosition.y の
            // 範囲は 0〜コンテンツ高さ−ビューポート高さ
            float maxScrollY = viewport != null
                ? Mathf.Max(0f, content.rect.height - viewport.rect.height)
                : scrollY;
            Vector3 position = content.localPosition;
            position.y = Mathf.Clamp(scrollY, 0f, maxScrollY);
            content.localPosition = position;
            // 遷移前の慣性で復元位置から流れないようにする
            scrollWindow.scrollRect.velocity = Vector2.zero;
        }

        /// <summary>
        /// 進む遷移でスクロールを先頭へ戻す（従来挙動）。
        /// 保留中の戻り位置復元があれば取り消す。
        /// 独自ウィンドウ（EditorWindow）の進む遷移からも使う。
        /// </summary>
        internal void ResetScrollToTop()
        {
            _pendingScrollY = null;
            ScrollWindow scrollWindow =
                GetComponentInParent<ScrollWindow>();
            if (scrollWindow == null)
            {
                return;
            }
            scrollWindow.resetScroll();
            if (scrollWindow.scrollRect != null)
            {
                scrollWindow.scrollRect.velocity = Vector2.zero;
            }
        }

        internal void ResetSearch()
        {
            _search = "";
            _searchPending = null;
        }

        // ---- 行部品（本体 KeyValueField 風） ----

        /// <summary>
        /// 行の用途別スタイル。公式が分けるものを混ぜないための分離:
        /// Table=数値・情報行（偶奇縞）、Button=メニュー／アクション
        /// （windowInnerSliced 枠の均一背景）、Header=見出し（透明）。
        /// 縞の行番号は Table 行だけが消費し、ボタン・見出しを挟んでも
        /// 表の偶奇がずれない。
        /// </summary>
        private enum RowStyle
        {
            Table,
            Button,
            Header,
        }

        /// <summary>
        /// 幅210・指定高さの自前行（KV プレハブが取れない環境用）。
        /// 親 VLG（childControlWidth/Height=true）が LayoutElement
        /// 申告どおりの実寸に置く。背景は style で決める。
        /// tableIndex は Table 行の縞番号（それ以外は未使用）。
        /// </summary>
        private Transform NewRow(Transform parent, float height,
            RowStyle style, int tableIndex)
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
            ApplyRowBackground(bg, style, tableIndex);
            bg.raycastTarget = false;
            return row.transform;
        }

        /// <summary>
        /// 行背景を style どおりにする。KV プレハブの背景は元々
        /// windowInnerSliced（Sliced）で、checkOddEvenColor は色だけを
        /// 差し替える（プレハブ実測・本体ソース確認済み）。ボタン行は
        /// 白で均一に、見出しは透明にして枠ごと消す。
        /// </summary>
        private static void ApplyRowBackground(Image bg, RowStyle style,
            int tableIndex)
        {
            if (bg == null)
            {
                return;
            }
            Sprite frame = LoadSprite("ui/special/windowInnerSliced");
            if (frame != null)
            {
                bg.sprite = frame;
                bg.type = Image.Type.Sliced;
            }
            switch (style)
            {
                case RowStyle.Button:
                    bg.color = Color.white;
                    break;
                case RowStyle.Header:
                    bg.color = new Color(0f, 0f, 0f, 0f);
                    break;
                default:
                    bg.color = EditorRowButton.RowBackground(tableIndex);
                    break;
            }
        }

        /// <summary>
        /// RTL言語（アラビア語等）では本体LocalizedTextと同じ整形を掛ける。
        /// 掛けないと字形が分離し逆順表示になって読めない。
        /// </summary>
        internal static void ApplyRtl(Text text)
        {
            try
            {
                GameLanguageAsset language = LocalizedTextManager.current_language;
                if (language == null || !language.isRTL() ||
                    string.IsNullOrEmpty(text.text))
                {
                    return;
                }
                string fixedText = LocalizedText.getRTLText(text, text.text);
                if (!string.IsNullOrEmpty(fixedText))
                {
                    text.text = fixedText;
                }
                switch (text.alignment)
                {
                    case TextAnchor.UpperLeft:
                        text.alignment = TextAnchor.UpperRight;
                        break;
                    case TextAnchor.MiddleLeft:
                        text.alignment = TextAnchor.MiddleRight;
                        break;
                    case TextAnchor.LowerLeft:
                        text.alignment = TextAnchor.LowerRight;
                        break;
                }
            }
            catch (Exception)
            {
                // 整形失敗時は元の表示のままにする
            }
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
            text.resizeTextMinSize = 5;
            text.resizeTextMaxSize = size;
            text.alignment = anchor;
            text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.color = color;
            text.text = value ?? "";
            ApplyRtl(text);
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

        // ---- 公式 KeyValueField プレハブ行 ----
        // 行は本体統計行プレハブ ui/KeyValueFieldStats そのものを使う。
        // プレハブが取れない環境だけ従来の自前行へフォールバックする。

        private class RowParts
        {
            internal Transform Row;
            internal Text Label;
            internal KeyValueField Kv;
            // アイコン表示部（KV の icon / フォールバックの枠）。
            // 戻る矢印の回転など、呼び出し側の後付け調整用
            internal Transform Icon;
        }

        private RowParts CreateRow(Transform parent, float height,
            string label, Sprite icon, Color iconColor, Color? frameColor,
            Action<GameObject> tooltip, Action onClick, string valueText,
            Color labelColor, bool bold = false, float width = PanelWidth,
            RowStyle style = RowStyle.Table)
        {
            // 縞番号は表（数値・情報）行だけが消費する
            int index = style == RowStyle.Table ? _rowIndex++ : -1;
            KeyValueField kv = OfficialUi.CreateKeyValueField(
                parent, width, height);
            if (kv != null)
            {
                if (style == RowStyle.Table)
                {
                    kv.checkOddEvenColor(index);
                }
                else
                {
                    ApplyRowBackground(kv.background, style, index);
                }
                if (kv.background != null)
                {
                    // 見出し等の非操作行はホバー・クリック対象にしない。
                    // 表行は本体統計行と同じくホバーでハイライトする
                    kv.background.raycastTarget = style == RowStyle.Table
                        || onClick != null || tooltip != null;
                }
                if (kv.name_text != null)
                {
                    kv.name_text.text = label ?? "";
                    kv.name_text.color = labelColor;
                    kv.name_text.fontSize = bold ? 9 : 8;
                    kv.name_text.resizeTextForBestFit = true;
                    kv.name_text.resizeTextMinSize = 5;
                    kv.name_text.resizeTextMaxSize = bold ? 9 : 8;
                    kv.name_text.fontStyle = bold
                        ? FontStyle.Bold : FontStyle.Normal;
                    kv.name_text.alignment = TextAnchor.MiddleLeft;
                    kv.name_text.raycastTarget = false;
                    // Text コンテナを可変幅にして、右端コントロールと
                    // 取り合わないようにする
                    Transform textContainer = kv.name_text.transform.parent;
                    if (textContainer != null)
                    {
                        SetLayout(textContainer.gameObject, 0f, height,
                            flexibleWidth: 1f);
                    }
                }
                bool hasValue = !string.IsNullOrEmpty(valueText);
                if (kv.value != null)
                {
                    kv.value.text = valueText ?? "";
                    kv.value.gameObject.SetActive(hasValue);
                }
                if (icon != null && kv.icon != null)
                {
                    kv.icon.sprite = icon;
                    kv.icon.color = iconColor;
                    kv.icon.preserveAspect = true;
                    kv.icon.raycastTarget = false;
                    kv.icon.gameObject.SetActive(true);
                    SetLayout(kv.icon.gameObject, 13f, 13f);
                    if (frameColor.HasValue)
                    {
                        AddIconFrameOverlay(kv.transform, frameColor.Value);
                    }
                }
                HorizontalLayoutGroup layout =
                    kv.GetComponent<HorizontalLayoutGroup>();
                if (layout != null)
                {
                    layout.childControlWidth = true;
                    layout.childControlHeight = true;
                    layout.childForceExpandWidth = false;
                    layout.childForceExpandHeight = false;
                    layout.childAlignment = TextAnchor.MiddleLeft;
                    layout.spacing = 1f;
                    layout.padding = new RectOffset(2, 2, 0, 0);
                }
                kv.gameObject.AddComponent<OfficialRowBinding>()
                    .Init(kv, onClick, tooltip);
                if (onClick != null)
                {
                    // value 以外（ラベル・背景）クリックでも遷移できるよう
                    // 根にもボタンを付ける。value 上では value 側が対象に
                    // なるため二重発火しない
                    Button rootButton = kv.gameObject.GetComponent<Button>()
                        ?? kv.gameObject.AddComponent<Button>();
                    rootButton.targetGraphic = kv.background;
                    rootButton.transition = Selectable.Transition.None;
                    // クリック音は RowHoverHighlight（根）と
                    // OfficialRowBinding（value 上）がそれぞれ鳴らすため、
                    // ここでは鳴らさない（二重防止）
                    rootButton.onClick.AddListener(() => onClick());
                }
                if (tooltip != null && !hasValue)
                {
                    // value 非表示行（遷移矢印・スイッチ・説明ラベル等）は
                    // value ボタンのホバーが使えないため行全体を対象にする。
                    // AttachTooltip は Button 必須なので、クリック無し行にも
                    // 空の根ボタンを付ける（クリック音・遷移は付けない）。
                    if (kv.gameObject.GetComponent<Button>() == null)
                    {
                        Button hoverButton =
                            kv.gameObject.AddComponent<Button>();
                        hoverButton.targetGraphic = kv.background;
                        hoverButton.transition =
                            Selectable.Transition.None;
                    }
                    EditorRowButton.AttachTooltip(kv.gameObject, tooltip);
                }
                if (onClick != null && kv.background != null)
                {
                    // クリック可能行のホバー表示。KV 自身のハイライトと
                    // 競合しないよう kv を渡して通常色を同期させる
                    kv.gameObject.AddComponent<RowHoverHighlight>()
                        .Init(kv.background, kv.background.color, kv);
                }
                return new RowParts
                {
                    Row = kv.transform,
                    Label = kv.name_text,
                    Kv = kv,
                    Icon = icon != null && kv.icon != null
                        ? kv.icon.transform : null
                };
            }

            // フォールバック: 従来の自前行
            Transform row = NewRow(parent, height, style, index);
            Transform iconTransform = null;
            if (icon != null)
            {
                iconTransform = AddRowIcon(row, icon, iconColor,
                    frameColor, null)?.transform;
            }
            Text text = CreateText(row, label, bold ? 9 : 8,
                TextAnchor.MiddleLeft, labelColor);
            if (bold)
            {
                text.fontStyle = FontStyle.Bold;
            }
            SetLayout(text.gameObject, 0f, height, flexibleWidth: 1f);
            if (!string.IsNullOrEmpty(valueText))
            {
                Text value = CreateText(row, valueText, 8,
                    TextAnchor.MiddleRight, EditorRowButton.ValueColor);
                SetLayout(value.gameObject, 40f, height);
            }
            if (onClick != null || tooltip != null)
            {
                Image bg = row.GetComponent<Image>();
                if (bg != null)
                {
                    bg.raycastTarget = true;
                }
                Button button = row.gameObject.AddComponent<Button>();
                button.targetGraphic = bg;
                button.transition = Selectable.Transition.None;
                if (onClick != null)
                {
                    // クリック音は RowHoverHighlight が鳴らす（二重防止）
                    button.onClick.AddListener(() => onClick());
                    if (bg != null)
                    {
                        row.gameObject.AddComponent<RowHoverHighlight>()
                            .Init(bg, bg.color);
                    }
                }
                OfficialUi.AddScrollable(row.gameObject);
                EditorRowButton.AttachTooltip(row.gameObject, tooltip);
            }
            return new RowParts
            {
                Row = row,
                Label = text,
                Kv = null,
                Icon = iconTransform
            };
        }

        private static void AddIconFrameOverlay(Transform row, Color frameColor)
        {
            var frameObject = new GameObject("AllEditorIconFrame",
                typeof(Image), typeof(LayoutElement));
            frameObject.transform.SetParent(row, false);
            frameObject.transform.SetAsFirstSibling();
            frameObject.transform.localScale = Vector3.one;
            frameObject.GetComponent<LayoutElement>().ignoreLayout = true;
            RectTransform rect = frameObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(1f, 0f);
            rect.sizeDelta = new Vector2(15f, 15f);
            Image frame = frameObject.GetComponent<Image>();
            frame.color = frameColor;
            frame.raycastTarget = false;
        }

        private RowParts CreateBodyRow(float height, string label,
            Sprite icon, Color iconColor, Color? frameColor,
            Action<GameObject> tooltip, Action onClick, string valueText,
            Color labelColor, bool bold = false,
            RowStyle style = RowStyle.Table)
        {
            // 表（数値・情報）行は連続分を1つのカード箱に包み、
            // ボタン・見出しはカード外の独立ブロックにする
            // （公式 ActorTraitGroup の Title＋箱と同じ構造）。
            Transform parent = style == RowStyle.Table
                ? EnsureTableCard() : _body;
            if (style != RowStyle.Table)
            {
                _tableCard = null;
            }
            return CreateRow(parent, height, label, icon, iconColor,
                frameColor, tooltip, onClick, valueText, labelColor, bold,
                style: style);
        }

        private Transform EnsureTableCard()
        {
            if (_tableCard != null)
            {
                return _tableCard;
            }
            _rowIndex = 0;
            var card = new GameObject("AllEditorTableCard",
                typeof(RectTransform));
            card.transform.SetParent(_body, false);
            card.transform.localScale = Vector3.one;
            card.GetComponent<RectTransform>().sizeDelta =
                new Vector2(PanelWidth, 0f);
            var layout = card.AddComponent<VerticalLayoutGroup>();
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.spacing = 0f;
            layout.padding = new RectOffset(0, 0, 0, 0);
            // 背景はレイアウト対象外のストレッチ子（根に Image を置くと
            // preferred height にスプライト寸法が混ざる）
            var bgObject = new GameObject("AllEditorTableCardBackground",
                typeof(Image), typeof(LayoutElement));
            bgObject.transform.SetParent(card.transform, false);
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
            bg.color = Color.white;
            bg.raycastTarget = false;
            _tableCard = card.transform;
            return _tableCard;
        }

        private void CloseTableCard()
        {
            _tableCard = null;
        }

        public Text AddHeader(string text)
        {
            // 見出しはカード外の独立テキスト（透明背景＋太字白）。
            // 前後の余白は Body の spacing=3 が担う
            RowParts parts = CreateBodyRow(15f, text, null, Color.white,
                null, null, null, null, Color.white, bold: true,
                style: RowStyle.Header);
            return parts.Label;
        }

        public Text AddLabel(string text)
        {
            RowParts parts = CreateBodyRow(13f, text, null, Color.white,
                null, null, null, null, EditorRowButton.LabelColor);
            return parts.Label;
        }

        /// <summary>
        /// 説明ラベル。長い説明は行に常時出さず、ホバーの公式ツールチップ
        /// （tip）へ逃がす。text は行に見える短い見出し、キーは本体が
        /// TooltipData として翻訳するロケールキー。
        /// </summary>
        public void AddDescriptionLabel(string text,
            string tooltipTitleKey, string tooltipDescriptionKey)
        {
            CreateBodyRow(13f, text, null, Color.white, null,
                obj => Tooltip.show(obj, "tip", new TooltipData
                {
                    tip_name = tooltipTitleKey,
                    tip_description = tooltipDescriptionKey
                }),
                null, null, EditorRowButton.LabelColor);
        }

        /// <summary>
        /// 遷移行の右端矢印。テキスト「>」ではなく本体の矢印スプライト
        /// （iconArrowDOWN、実物は上向き）を-90度回して右向きにし、
        /// 公式の値色で出す。
        /// スプライトが取れない環境では何も出さない。
        /// </summary>
        private static void AddNavArrow(Transform row)
        {
            Sprite arrow = EditorRowButton.ArrowSprite();
            if (arrow == null || row == null)
            {
                return;
            }
            var arrowObject = new GameObject("AllEditorNavArrow",
                typeof(Image));
            arrowObject.transform.SetParent(row, false);
            arrowObject.transform.localScale = Vector3.one;
            RectTransform rect = arrowObject.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(10f, 10f);
            rect.localRotation = Quaternion.Euler(0f, 0f, -90f);
            Image image = arrowObject.GetComponent<Image>();
            image.sprite = arrow;
            image.preserveAspect = true;
            image.color = EditorRowButton.ValueColor;
            image.raycastTarget = false;
            SetLayout(arrowObject, 12f, 18f);
        }

        public Text AddCategoryHeader(string text, string counter, Color color)
        {
            CloseTableCard();
            // 公式 AugmentationCategory の Title 実測:
            // 幅210・高さ15（LayoutElement preferredHeight=15）、
            // 見出しは中央・カテゴリ色・fontSize5 bestFit1-9、
            // カウンターは右端 43.2×14.8・MiddleRight・灰(0.706)・
            // fontSize5 bestFit1-8。背景の縞は無い（グリッド側に枠がある）。
            var container = new GameObject("AllEditorCategoryHeader",
                typeof(RectTransform));
            container.transform.SetParent(_body, false);
            container.transform.localScale = Vector3.one;
            container.GetComponent<RectTransform>().sizeDelta =
                new Vector2(PanelWidth, 15f);
            SetLayout(container, PanelWidth, 15f);

            Text title = CreateText(container.transform, text, 5,
                TextAnchor.MiddleCenter, color);
            title.resizeTextMinSize = 1;
            title.resizeTextMaxSize = 9;
            RectTransform titleRect = title.GetComponent<RectTransform>();
            titleRect.anchorMin = Vector2.zero;
            titleRect.anchorMax = Vector2.one;
            titleRect.offsetMin = Vector2.zero;
            titleRect.offsetMax = Vector2.zero;

            if (counter == null)
            {
                return null;
            }
            Text counterText = CreateText(container.transform, counter, 5,
                TextAnchor.MiddleRight,
                new Color(0.706f, 0.706f, 0.706f, 1f));
            counterText.resizeTextMinSize = 1;
            counterText.resizeTextMaxSize = 8;
            RectTransform counterRect =
                counterText.GetComponent<RectTransform>();
            counterRect.anchorMin = new Vector2(1f, 0.5f);
            counterRect.anchorMax = new Vector2(1f, 0.5f);
            counterRect.pivot = new Vector2(1f, 0.5f);
            counterRect.anchoredPosition = Vector2.zero;
            counterRect.sizeDelta = new Vector2(43.2f, 14.8f);
            return counterText;
        }

        public void AddButton(string label, Action onClick)
        {
            AddButton(label, onClick, null);
        }

        public void AddButton(string label, Action onClick,
            Action<GameObject> tooltip)
        {
            // メニュー／アクションボタンは表の縞に入れず、
            // windowInnerSliced 枠の均一背景＋ホバーで分ける。
            // 長い注記はボタン名ではなく tooltip へ逃がす
            RowParts parts = CreateBodyRow(18f, label, null, Color.white,
                null, tooltip, onClick, null, EditorRowButton.ValueColor,
                style: RowStyle.Button);
            AddNavArrow(parts.Row);
        }

        /// <summary>
        /// 横並び等分割ボタン（性別3択・外す／破棄など）。
        /// 各ボタンは枠付き均一背景＋ホバー、selected は緑枠。
        /// icons は任意（null 配列・null 要素可）。
        /// </summary>
        public void AddSplitButtons(string[] labels, Action[] onClicks,
            bool[] selected = null, Sprite[] icons = null)
        {
            CloseTableCard();
            if (labels == null || labels.Length == 0)
            {
                return;
            }
            int count = labels.Length;
            const float spacing = 2f;
            float width = (PanelWidth - spacing * (count - 1)) / count;
            var container = new GameObject("AllEditorSplitButtons",
                typeof(RectTransform));
            container.transform.SetParent(_body, false);
            container.transform.localScale = Vector3.one;
            container.GetComponent<RectTransform>().sizeDelta =
                new Vector2(PanelWidth, 18f);
            var layout = container.AddComponent<HorizontalLayoutGroup>();
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = spacing;
            layout.padding = new RectOffset(0, 0, 0, 0);
            SetLayout(container, PanelWidth, 18f);
            for (int i = 0; i < count; i++)
            {
                int index = i;
                Action onClick = onClicks != null && index < onClicks.Length
                    ? onClicks[index] : null;
                Sprite icon = icons != null && index < icons.Length
                    ? icons[index] : null;
                bool? isSelected = selected != null
                    && index < selected.Length
                    ? selected[index] : (bool?)null;
                GameObject button = EditorRowButton.Create(
                    labels[index], width, 18f, Color.white,
                    EditorRowButton.ValueColor, 8, TextAnchor.MiddleCenter,
                    onClick, framed: true, icon: icon,
                    iconColor: Color.white, selected: isSelected);
                button.transform.SetParent(container.transform, false);
                SetLayout(button, width, 18f);
            }
        }

        /// <summary>
        /// 修飾子ランク行: アイコン＋系統名（表の縞）＋ランク
        /// 1..maxRank の小ボタン（幅16・枠付き均一背景＋ホバー）。
        /// 付与中ランクは緑枠。クリックで onToggle(rank) を呼び、
        /// ページ再構築なしに全ランクの枠色を実値へ同期する
        /// （他ランクの付与が外れる場合も追随する）。
        /// </summary>
        public void AddRankRow(string label, Sprite icon,
            Action<GameObject> tooltip, int maxRank,
            Func<int, bool> isOn, Action<int> onToggle,
            Func<int, Action<GameObject>> rankTooltip = null)
        {
            RowParts parts = CreateBodyRow(18f, label, icon, Color.white,
                null, tooltip, null, null, EditorRowButton.LabelColor);
            if (maxRank <= 0 || isOn == null || onToggle == null)
            {
                return;
            }
            var buttons = new List<GameObject>();
            Action refreshFrames = () =>
            {
                for (int rank = 1; rank <= maxRank; rank++)
                {
                    Transform frame = buttons[rank - 1].transform
                        .Find("AllEditorSelectedFrame");
                    if (frame != null)
                    {
                        frame.gameObject.SetActive(isOn(rank));
                    }
                }
            };
            for (int rank = 1; rank <= maxRank; rank++)
            {
                int captured = rank;
                GameObject button = EditorRowButton.Create(
                    captured.ToString(), 16f, 16f, Color.white,
                    EditorRowButton.ValueColor, 8, TextAnchor.MiddleCenter,
                    () =>
                    {
                        onToggle(captured);
                        refreshFrames();
                        OnEdited?.Invoke();
                    },
                    framed: true,
                    tooltip: rankTooltip != null
                        ? rankTooltip(captured) : null,
                    selected: isOn(captured));
                button.transform.SetParent(parts.Row, false);
                SetLayout(button, 16f, 16f);
                buttons.Add(button);
            }
        }

        public bool AddOfficialMetaRow(string kind, NanoObject meta,
            bool selected, Action onClick)
        {
            CloseTableCard();
            GameObject row = OfficialMetaListPicker.SpawnPickerRow(
                _body, kind, meta, selected, _ => onClick?.Invoke(),
                overrideWidth: PanelWidth);
            if (row == null)
            {
                return false;
            }
            // 公式行はスクロールを親へ転送できるようにする
            OfficialUi.AddScrollable(row);
            // 公式一覧（list_window content_list）は行間隔7。
            // body の spacing は KV行（公式 content_stats は0）に
            // 合わせてあるため、公式行の後ろにだけ余白を足して
            // 公式一覧と同じピッチ（王国31→38）にする。
            var spacer = new GameObject("AllEditorRowSpacer",
                typeof(RectTransform), typeof(LayoutElement));
            spacer.transform.SetParent(_body, false);
            spacer.transform.localScale = Vector3.one;
            LayoutElement spacerElement =
                spacer.GetComponent<LayoutElement>();
            // Body spacing=3 が前後に付くため 3+1+3=7 で公式ピッチ維持
            spacerElement.preferredHeight = 1f;
            spacerElement.minHeight = 1f;
            // 公式一覧行は表ではないため縞番号を消費しない
            return true;
        }

        public void AddIconButton(string label, Sprite icon, Color iconColor,
            Color? frameColor, Action<GameObject> tooltip, Action onClick)
        {
            RowParts parts = CreateBodyRow(18f, label, icon, iconColor,
                frameColor, tooltip, onClick, null,
                EditorRowButton.ValueColor, style: RowStyle.Button);
            AddNavArrow(parts.Row);
        }

        // アイコンだけを公式ツールチップのホバー対象にする小ボタン。
        // フォールバック行用（KV 行では公式 icon を使う）。
        private GameObject AddRowIcon(Transform row, Sprite icon,
            Color iconColor, Color? frameColor,
            Action<GameObject> tooltip)
        {
            if (icon == null)
            {
                return null;
            }
            GameObject frame = EditorRowButton.AddIcon(row, icon, iconColor,
                frameColor, inLayout: true);
            SetLayout(frame, 14f, 14f);
            if (tooltip != null)
            {
                Image frameImage = frame.GetComponent<Image>();
                frameImage.raycastTarget = true;
                Button button = frame.AddComponent<Button>();
                button.targetGraphic = frameImage;
                button.transition = Selectable.Transition.None;
                EditorRowButton.AttachTooltip(frame, tooltip);
            }
            return frame;
        }

        private void AddSwitch(Transform row, Func<bool> get,
            Action<bool> set, Action refresh, Action<bool> onAfterToggle)
        {
            CreateSwitch(row, get, value =>
            {
                set(value);
                refresh?.Invoke();
                onAfterToggle?.Invoke(get());
                OnEdited?.Invoke();
            });
        }

        /// <summary>
        /// 公式スイッチ風トグル（NML SwitchButton: iconOn/iconOff＋
        /// short_on/short_off、実寸50×18）。NML の Setup はコールバック後に
        /// 無条件で見た目を反転するため、set が失敗（実値が変わらない）
        /// 場合に見た目だけ反転してしまう。ここでは Setup のリスナーを
        /// 差し替え、クリック後は get() の実値でアイコン・文字を同期する。
        /// 強制編集トグル（ForceToggleUi）とも共用する。
        /// </summary>
        internal static GameObject CreateSwitch(Transform parent,
            Func<bool> get, Action<bool> set)
        {
            var toggle = APrefab<NeoModLoader.General.UI.Prefabs.SwitchButton>.Instantiate(parent);
            toggle.transform.localScale = Vector3.one;
            // TipButton は Start で EventTrigger を付け、ホイール／ドラッグを
            // 行で止めてしまうため外す（ツールチップは行側で出す）
            TipButton tip = toggle.GetComponent<TipButton>();
            if (tip != null)
            {
                UnityEngine.Object.DestroyImmediate(tip);
            }
            Action sync = () =>
            {
                bool value = get();
                if (toggle.icon != null)
                {
                    toggle.icon.sprite = LoadSprite(value
                        ? "ui/icons/iconOn" : "ui/icons/iconOff");
                }
                if (toggle.text != null)
                {
                    toggle.text.text = Loc.Get(value
                        ? "short_on" : "short_off", value ? "ON" : "OFF");
                }
            };
            toggle.Setup(get(), () => { });
            if (toggle.button != null)
            {
                toggle.button.onClick.RemoveAllListeners();
                toggle.button.onClick.AddListener(() =>
                {
                    set(!get());
                    // set 失敗時は実値のまま見た目が戻る
                    sync();
                });
            }
            sync();
            // 実寸 50×18 のまま置く（圧縮すると内部が崩れる）。
            // 本体 TabToggleGeneric は選択専用（click が Selected で止まる）
            // ＋PowerButton の副作用があるため真偽トグルには使わない
            toggle.GetComponent<RectTransform>().sizeDelta = new Vector2(50f, 18f);
            SetLayout(toggle.gameObject, 50f, 18f);
            // スイッチ上でもホイール／ドラッグを親 ScrollRect へ転送する
            if (toggle.GetComponent<ScrollableButton>() == null)
            {
                toggle.gameObject.AddComponent<ScrollableButton>();
            }
            return toggle.gameObject;
        }

        private static void RefreshRowIcon(RowParts parts,
            Func<Color> iconColorFunc, Func<Color?> frameColorFunc)
        {
            if (parts == null || parts.Kv == null)
            {
                return;
            }
            if (iconColorFunc != null && parts.Kv.icon != null)
            {
                parts.Kv.icon.color = iconColorFunc();
            }
            if (frameColorFunc != null)
            {
                Transform frame = parts.Row.Find("AllEditorIconFrame");
                Color? color = frameColorFunc();
                if (frame == null && color.HasValue)
                {
                    AddIconFrameOverlay(parts.Row, color.Value);
                }
                else if (frame != null)
                {
                    frame.GetComponent<Image>().color = color
                        ?? new Color(0f, 0f, 0f, 0f);
                }
            }
        }

        public void AddIconToggleRow(string label, Sprite icon, Color iconColor,
            Color? frameColor, Action<GameObject> tooltip,
            Func<bool> get, Action<bool> set,
            Func<Color> iconColorFunc = null,
            Func<Color?> frameColorFunc = null,
            Action<bool> onAfterToggle = null)
        {
            RowParts parts = CreateBodyRow(18f, label, icon,
                iconColorFunc != null ? iconColorFunc() : iconColor,
                frameColorFunc != null ? frameColorFunc() : frameColor,
                tooltip, null, null, EditorRowButton.LabelColor);
            AddSwitch(parts.Row, get, set,
                () => RefreshRowIcon(parts, iconColorFunc, frameColorFunc),
                onAfterToggle);
        }

        public void AddIconButtonToggleRow(string label, Sprite icon,
            Func<Color> iconColor, Func<Color?> frameColor,
            Action<GameObject> tooltip, Action onClick,
            Func<bool> get, Action<bool> set)
        {
            // 行クリックで遷移するボタン行（右端トグル付き）なので
            // 表の縞ではなくボタン様式にする
            RowParts parts = CreateBodyRow(18f, label, icon,
                iconColor != null ? iconColor() : Color.white,
                frameColor != null ? frameColor() : null,
                tooltip, onClick, null, EditorRowButton.ValueColor,
                style: RowStyle.Button);
            AddNavArrow(parts.Row);
            AddSwitch(parts.Row, get, set,
                () => RefreshRowIcon(parts, iconColor, frameColor), null);
        }

        public void AddIconNumberRow(string label, Sprite icon,
            Action<GameObject> tooltip, Func<float> get, Action<float> set,
            float step = 1f, float min = float.MinValue, float max = float.MaxValue)
        {
            RowParts parts = CreateBodyRow(15f, label, icon,
                EditorRowButton.IconSelected, null, tooltip, null, null,
                EditorRowButton.LabelColor);
            AddNumberControls(parts.Row, get, set, step, min, max);
        }

        private void AddNumberControls(Transform row, Func<float> get,
            Action<float> set, float step, float min, float max)
        {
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
                // "NaN" / "Infinity" / 桁あふれする指数表記は TryParse を
                // 通ってしまう。Mathf.Clamp も NaN を素通しするため、
                // 入口で拒否して現在値表示へ戻す（+/- ボタン経由の
                // 桁あふれもここで止まる）。
                if (float.IsNaN(value) || float.IsInfinity(value))
                {
                    if (input != null)
                    {
                        input.SetTextWithoutNotify(Format(get()));
                    }
                    return;
                }
                float clamped = Mathf.Clamp(value, min, max);
                set(clamped);
                if (input != null)
                {
                    input.SetTextWithoutNotify(Format(get()));
                }
                OnEdited?.Invoke();
            };
        }

        // ---- 公式エディタのアイコングリッド ----
        // 公式 AugmentationCategory / TraitsGroup プレハブ実測に合わせる:
        // 幅210 の枠（windowInnerSliced）の中に GridLayoutGroup
        // padding(3,3,4,4)・cell(19,19)・spacing(4,4)・UpperCenter で
        // アイコンだけを9列に並べる。名前・ID のラベルは出さず、
        // ホバーの公式ツールチップで見る。選択中は緑の枠だけ。
        // 遺伝子座（6列）は公式 content_loci 実測 cell(25,25)・
        // spacing(6,5)・padding(0,0,5,5)、遺伝子候補（8列）は公式
        // content_gene_selector 実測 cell(25,25)・spacing(0.8,0)・
        // padding(0,0,2,0) を使う。
        // スクロールは ScrollableButton（本体部品。ホイール／ドラッグを
        // 親へ転送し、ドラッグ中はボタンを無効化して誤クリックを防ぐ）で
        // 確保する。公式ボタンの TipButton が付ける EventTrigger と
        // 同じ GameObject に置くことで両方のハンドラが呼ばれる。

        public void BeginTileGrid(int columns = 9)
        {
            CloseTableCard();
            _tileColumns = Mathf.Clamp(columns, 1, 9);
            float cell;
            Vector2 spacing;
            RectOffset padding;
            if (_tileColumns >= 9)
            {
                cell = 19f;
                spacing = new Vector2(4f, 4f);
                padding = new RectOffset(3, 3, 4, 4);
            }
            else if (_tileColumns == 8)
            {
                cell = 25f;
                spacing = new Vector2(0.8f, 0f);
                padding = new RectOffset(0, 0, 2, 0);
            }
            else if (_tileColumns == 6)
            {
                cell = 25f;
                spacing = new Vector2(6f, 5f);
                padding = new RectOffset(0, 0, 5, 5);
            }
            else
            {
                cell = Mathf.Floor(
                    (204f - (_tileColumns - 1) * 4f) / _tileColumns);
                spacing = new Vector2(4f, 4f);
                padding = new RectOffset(3, 3, 4, 4);
            }
            _tileCell = cell;
            _tileSpacingY = spacing.y;
            _tilePadTop = padding.top;
            _tilePadBottom = padding.bottom;
            _tileCount = 0;

            var container = new GameObject("AllEditorTileGrid",
                typeof(Image), typeof(GridLayoutGroup));
            container.transform.SetParent(_body, false);
            container.transform.localScale = Vector3.one;
            container.GetComponent<RectTransform>().sizeDelta =
                new Vector2(PanelWidth, 0f);
            Image bg = container.GetComponent<Image>();
            bg.sprite = LoadSprite("ui/special/windowInnerSliced");
            bg.type = Image.Type.Sliced;
            bg.color = Color.white;
            // 枠の余白上でホイール／ドラッグが止まらないよう raycast は切る
            bg.raycastTarget = false;
            GridLayoutGroup grid = container.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(cell, cell);
            grid.spacing = spacing;
            grid.padding = padding;
            grid.childAlignment = TextAnchor.UpperCenter;
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.constraint = GridLayoutGroup.Constraint.Flexible;
            var element = container.AddComponent<LayoutElement>();
            element.preferredWidth = PanelWidth;
            element.minWidth = PanelWidth;
            element.flexibleWidth = 0f;
            element.flexibleHeight = 0f;
            _tileGrid = container.transform;
        }

        public void EndTileGrid()
        {
            if (_tileGrid != null)
            {
                // 高さは公式と同じく行数から決め切る
                // （AugmentationCategory.updateValues が
                // grid 高さ+15 を手動で書くのと同じ理由で、
                // 親 VLG の preferred height 任せにしない）
                int rows = _tileCount == 0
                    ? 0
                    : (_tileCount + _tileColumns - 1) / _tileColumns;
                float height = rows == 0
                    ? 0f
                    : _tilePadTop + _tilePadBottom
                        + rows * _tileCell + (rows - 1) * _tileSpacingY;
                _tileGrid.GetComponent<RectTransform>().sizeDelta =
                    new Vector2(PanelWidth, height);
                LayoutElement element =
                    _tileGrid.GetComponent<LayoutElement>();
                element.preferredHeight = height;
                element.minHeight = height;
            }
            _tileGrid = null;
            _tileCount = 0;
        }

        public void AddIconTile(string label, Sprite icon, Color iconColor,
            Color? frameColor, Action<GameObject> tooltip, Action onClick,
            object asset = null, Color? badgeColor = null)
        {
            CreateTile(label, icon, iconColor, frameColor, tooltip, onClick,
                asset, badgeColor, null, null);
        }

        public void AddToggleTile(string label, Sprite icon,
            Action<GameObject> tooltip, Func<bool> get, Action<bool> set,
            Func<Color> iconColor, Func<Color?> frameColor,
            object asset = null, Func<Color?> badgeColor = null,
            Action<bool> onAfterToggle = null)
        {
            GameObject tile = CreateTile(label, icon,
                iconColor != null ? iconColor() : Color.white,
                frameColor != null ? frameColor() : null, tooltip, null,
                asset, badgeColor != null ? badgeColor() : null,
                get, badgeColor);
            Image frameImage = tile.transform.Find("AllEditorTileFrameContainer/AllEditorTileFrame")
                ?.GetComponent<Image>();
            Image iconImage = tile.transform.Find("OfficialIconFrame/OfficialIcon")
                ?.GetComponent<Image>();
            Image badgeImage = tile.transform.Find("AllEditorTileBadge")
                ?.GetComponent<Image>();
            OfficialUi.OfficialTileButton official =
                tile.GetComponentInChildren<OfficialUi.OfficialTileButtonMarker>()
                    ?.Button;
            int lastToggleFrame = -1;
            Action toggle = () =>
            {
                // 外側タイルと内側公式ボタンの両方に登録するため、
                // 同じクリックで二重発火したら2回反転して無反応に見える。
                // 同フレームの2回目は捨てる（当たり判定はセル全面を保つ）
                if (Time.frameCount == lastToggleFrame)
                {
                    return;
                }
                lastToggleFrame = Time.frameCount;
                set(!get());
                // 再構築せずタイル自身の明度・枠・バッジだけ更新する
                // （スクロール位置と検索フォーカスを保つため。
                // 切替に失敗した場合は get() の実値で色が戻る）
                if (official != null)
                {
                    official.UpdateSelected?.Invoke(get());
                }
                else if (iconImage != null && iconColor != null)
                {
                    iconImage.color = iconColor();
                }
                if (frameImage != null && frameColor != null)
                {
                    frameImage.color = frameColor()
                        ?? new Color(0f, 0f, 0f, 0f);
                }
                if (badgeImage != null && badgeColor != null)
                {
                    Color? color = badgeColor();
                    badgeImage.gameObject.SetActive(color.HasValue);
                    if (color.HasValue)
                    {
                        badgeImage.color = color.Value;
                    }
                }
                onAfterToggle?.Invoke(get());
                OnEdited?.Invoke();
            };
            tile.GetComponent<Button>().onClick.AddListener(() => toggle());
            if (official != null && official.Button != null)
            {
                official.Button.onClick.AddListener(() => toggle());
            }
        }

        private GameObject CreateTile(string label, Sprite icon,
            Color iconColor, Color? frameColor,
            Action<GameObject> tooltip, Action onClick,
            object asset, Color? badgeColor, Func<bool> get,
            Func<Color?> badgeColorFunc)
        {
            if (_tileGrid == null)
            {
                BeginTileGrid();
            }
            _tileCount++;

            // セルそのものがボタン。背景は透明で、公式と同じく
            // アイコンと選択枠だけが見える
            var tile = new GameObject("AllEditorTile", typeof(Image), typeof(Button));
            tile.transform.SetParent(_tileGrid, false);
            tile.transform.localScale = Vector3.one;
            tile.GetComponent<RectTransform>().sizeDelta =
                new Vector2(_tileCell, _tileCell);
            Image bg = tile.GetComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0f);
            bg.raycastTarget = true;
            Button button = tile.GetComponent<Button>();
            button.targetGraphic = bg;
            button.transition = Selectable.Transition.None;
            // 外側タイルと内側公式ボタンの両方に登録するため、
            // 同じクリックで二重発火しないよう同フレームの2回目を捨てる
            // （当たり判定はセル全面を保つ）
            int lastClickFrame = -1;
            Action clickOnce = onClick == null ? (Action)null : () =>
            {
                if (Time.frameCount == lastClickFrame)
                {
                    return;
                }
                lastClickFrame = Time.frameCount;
                onClick();
                OnEdited?.Invoke();
            };
            if (clickOnce != null)
            {
                button.onClick.AddListener(() => clickOnce());
            }
            tile.AddComponent<ScrollableButton>();
            SetLayout(tile, _tileCell, _tileCell);

            bool selected = get != null && get();
            OfficialUi.OfficialTileButton official = asset != null
                ? OfficialUi.CreateAugmentationButton(
                    tile.transform, asset, selected)
                : null;
            bool hasIcon = official != null || icon != null;
            if (official != null)
            {
                // 公式ボタン根はセル寸法。中の TiltEffect / icon は
                // 22.4×22.4 のままセル中央から溢れる（公式と同じ）
                RectTransform officialRect =
                    official.Object.GetComponent<RectTransform>();
                officialRect.anchorMin = new Vector2(0.5f, 0.5f);
                officialRect.anchorMax = new Vector2(0.5f, 0.5f);
                officialRect.pivot = new Vector2(0.5f, 0.5f);
                officialRect.anchoredPosition = Vector2.zero;
                officialRect.sizeDelta = new Vector2(_tileCell, _tileCell);
                var officialElement = official.Object
                    .GetComponent<LayoutElement>()
                    ?? official.Object.AddComponent<LayoutElement>();
                officialElement.ignoreLayout = true;
                var marker = tile.AddComponent<
                    OfficialUi.OfficialTileButtonMarker>();
                marker.Button = official;
                if (clickOnce != null && official.Button != null)
                {
                    official.Button.onClick.AddListener(() => clickOnce());
                }
            }
            else if (icon != null)
            {
                GameObject frame = EditorRowButton.AddIcon(tile.transform,
                    icon, iconColor, null);
                RectTransform frameRect = frame.GetComponent<RectTransform>();
                frameRect.anchorMin = new Vector2(0.5f, 0.5f);
                frameRect.anchorMax = new Vector2(0.5f, 0.5f);
                frameRect.pivot = new Vector2(0.5f, 0.5f);
                frameRect.anchoredPosition = Vector2.zero;
                // 公式アイコン実寸 22.4。AddIcon は枠の内側1px余白で
                // アイコンを置くため、枠は 24.4 にして実寸を合わせる
                frameRect.sizeDelta = new Vector2(24.4f, 24.4f);
            }

            // 選択枠は公式 SelectedIcon 相当（セル+4、中央）
            float frameSize = _tileCell + 4f;
            var frameContainer = new GameObject("AllEditorTileFrameContainer",
                typeof(RectTransform), typeof(LayoutElement));
            frameContainer.transform.SetParent(tile.transform, false);
            frameContainer.transform.localScale = Vector3.one;
            frameContainer.GetComponent<LayoutElement>().ignoreLayout = true;
            RectTransform frameContainerRect =
                frameContainer.GetComponent<RectTransform>();
            frameContainerRect.anchorMin = new Vector2(0.5f, 0.5f);
            frameContainerRect.anchorMax = new Vector2(0.5f, 0.5f);
            frameContainerRect.pivot = new Vector2(0.5f, 0.5f);
            frameContainerRect.anchoredPosition = Vector2.zero;
            frameContainerRect.sizeDelta = new Vector2(frameSize, frameSize);
            Image selectionFrame = OfficialUi.CreateSelectionFrame(
                frameContainer.transform, frameSize, frameColor);
            selectionFrame.gameObject.name = "AllEditorTileFrame";

            // 状態バッジ（強制中・付与不可・座種別など）
            var badgeObject = new GameObject("AllEditorTileBadge",
                typeof(Image), typeof(LayoutElement));
            badgeObject.transform.SetParent(tile.transform, false);
            badgeObject.transform.localScale = Vector3.one;
            badgeObject.GetComponent<LayoutElement>().ignoreLayout = true;
            RectTransform badgeRect = badgeObject.GetComponent<RectTransform>();
            badgeRect.anchorMin = new Vector2(1f, 1f);
            badgeRect.anchorMax = new Vector2(1f, 1f);
            badgeRect.pivot = new Vector2(1f, 1f);
            badgeRect.anchoredPosition = Vector2.zero;
            badgeRect.sizeDelta = new Vector2(5f, 5f);
            Image badge = badgeObject.GetComponent<Image>();
            badge.sprite = LoadSprite("ui/special/windowInnerSliced");
            badge.type = Image.Type.Sliced;
            badge.raycastTarget = false;
            badge.color = badgeColor ?? Color.white;
            badgeObject.SetActive(badgeColor.HasValue);

            // ラベルは原則出さない（名前はツールチップ）。
            // 例外はアイコンで区別できないものだけ:
            // 修飾子のランク「+」と遺伝子座番号「#n」は小さい重ね表示、
            // アイコン自体が無い場合は名前を全面に出す
            string overlay = null;
            bool overlayBottom = false;
            if (!hasIcon)
            {
                overlay = label;
            }
            else if (!string.IsNullOrEmpty(label)
                && label.Trim('+').Length == 0)
            {
                overlay = label;
                overlayBottom = true;
            }
            else if (!string.IsNullOrEmpty(label)
                && label.StartsWith("#"))
            {
                overlay = label;
            }
            if (!string.IsNullOrEmpty(overlay))
            {
                Text text = CreateText(tile.transform, overlay,
                    hasIcon ? 6 : 7,
                    hasIcon && !overlayBottom
                        ? TextAnchor.UpperLeft
                        : TextAnchor.MiddleCenter,
                    hasIcon
                        ? EditorRowButton.ValueColor
                        : EditorRowButton.LabelColor);
                text.resizeTextMinSize = 5;
                text.horizontalOverflow = HorizontalWrapMode.Overflow;
                RectTransform textRect = text.GetComponent<RectTransform>();
                if (!hasIcon)
                {
                    textRect.anchorMin = Vector2.zero;
                    textRect.anchorMax = Vector2.one;
                    textRect.offsetMin = new Vector2(1f, 0f);
                    textRect.offsetMax = new Vector2(-1f, 0f);
                }
                else if (overlayBottom)
                {
                    textRect.anchorMin = new Vector2(0f, 0f);
                    textRect.anchorMax = new Vector2(1f, 0f);
                    textRect.pivot = new Vector2(0.5f, 0f);
                    textRect.offsetMin = new Vector2(0f, -2f);
                    textRect.offsetMax = new Vector2(0f, 6f);
                }
                else
                {
                    textRect.anchorMin = new Vector2(0f, 1f);
                    textRect.anchorMax = new Vector2(1f, 1f);
                    textRect.pivot = new Vector2(0.5f, 1f);
                    textRect.offsetMin = new Vector2(0f, -7f);
                    textRect.offsetMax = Vector2.zero;
                }
            }

            if (official == null)
            {
                EditorRowButton.AttachTooltip(tile, tooltip);
            }
            // 公式ボタンがある場合は TipButton の公式ツールチップが効く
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
            text.resizeTextMinSize = 5;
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

        /// <summary>
        /// 戻るボタン（高さ18・枠付き均一背景＋ホバー）。左向き矢印は
        /// 本体の iconArrowDOWN（実物は上向き）を+90°回して作る。
        /// ホームは廃止したため戻るだけを置く。
        /// 戻り先が無いページでは行自体を出さない。home 引数は互換用に残す。
        /// </summary>
        public void AddNavRow(string backLabel, Action onBack,
            string homeLabel, Action onHome)
        {
            if (onBack == null)
            {
                return;
            }
            Sprite arrow = EditorRowButton.ArrowSprite();
            RowParts back = CreateBodyRow(18f, backLabel, arrow,
                EditorRowButton.ValueColor, null, null, onBack, null,
                EditorRowButton.ValueColor, style: RowStyle.Button);
            if (back.Icon != null)
            {
                // 上向き矢印を反時計回りに90度回すと左向きになる
                back.Icon.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
        }

        public void AddNumberRow(string label, Func<float> get, Action<float> set,
            float step = 1f, float min = float.MinValue, float max = float.MaxValue)
        {
            RowParts parts = CreateBodyRow(15f, label, null, Color.white,
                null, null, null, null, EditorRowButton.LabelColor);
            AddNumberControls(parts.Row, get, set, step, min, max);
        }

        public void AddTextRow(string label, Func<string> get, Action<string> set)
        {
            RowParts parts = CreateBodyRow(15f, label, null, Color.white,
                null, null, null, null, EditorRowButton.LabelColor);
            // ラベル幅は文字数から見積もって可変にし、残りを入力欄へ回す。
            // 固定60だと長いラベル（好物・名前テンプレート等）が潰れ、
            // 短いラベルでは入力欄が無駄に狭くなっていた。
            // 行内寸は padding(2,2)・spacing1 を引いた205。
            float labelWidth = 44f;
            if (!string.IsNullOrEmpty(label))
            {
                float estimated = 4f;
                foreach (char c in label)
                {
                    estimated += c > 0xFF ? 8f : 4.5f;
                }
                labelWidth = Mathf.Clamp(estimated, 44f, 108f);
            }
            if (parts.Label != null)
            {
                SetLayout(parts.Kv != null
                    ? parts.Label.transform.parent.gameObject
                    : parts.Label.gameObject, labelWidth, 15f);
            }
            CreateInput(parts.Row, 205f - labelWidth, get() ?? "", value =>
            {
                set(value ?? "");
                OnEdited?.Invoke();
            });
        }

        public void AddToggleRow(string label, Func<bool> get, Action<bool> set)
        {
            RowParts parts = CreateBodyRow(18f, label, null, Color.white,
                null, null, null, null, EditorRowButton.LabelColor);
            AddSwitch(parts.Row, get, set, null, null);
        }

        public void AddSearchRow(Action<string> onChanged)
        {
            RowParts parts = CreateBodyRow(15f,
                Loc.Get("alleditor_search", "検索"), null, Color.white,
                null, null, null, null, EditorRowButton.LabelColor);
            if (parts.Label != null)
            {
                SetLayout(parts.Kv != null
                    ? parts.Label.transform.parent.gameObject
                    : parts.Label.gameObject, 32f, 15f);
            }
            InputField input = CreateInput(parts.Row, 173f, _search, null);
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
        /// <summary>
        /// パネルを差し込む。本物の編集タブ（WindowMetaTab）を作れたら true。
        /// タブ列が無い画面では従来の折りたたみパネル＋鉛筆ボタン方式になる。
        /// </summary>
        internal static bool Ensure(MonoBehaviour window, string kind)
        {
            try
            {
                if (window == null)
                {
                    return false;
                }
                ScrollWindow scrollWindow = window.GetComponentInParent<ScrollWindow>();
                if (scrollWindow == null)
                {
                    return false;
                }
                Action<NativePanel> build = panel => BuildFor(panel, window, kind);
                Transform parent;
                int siblingIndex;
                Transform anchor;
                bool hasAnchor = FindAnchor(scrollWindow, kind,
                    out parent, out siblingIndex, out anchor);
                bool hasTabs = scrollWindow.tabs != null
                    && scrollWindow.tabs.GetComponentsInChildren<WindowMetaTab>(true).Length > 0;

                NativePanel existing = FindPanel(scrollWindow);
                if (existing != null)
                {
                    existing.OnEdited = RefreshNative(window);
                    bool editorTab = hasTabs
                        && CreateEditorTab(scrollWindow, existing);
                    if (!editorTab)
                    {
                        RegisterToTab(scrollWindow, existing, anchor);
                    }
                    existing.SetBuild(build);
                    if (kind == "city")
                    {
                        EnsureCityPlusButtons(scrollWindow, existing);
                    }
                    return editorTab;
                }

                if (!hasAnchor)
                {
                    return false;
                }
                var panelObject = new GameObject(NativePanel.PanelName, typeof(RectTransform));
                panelObject.transform.SetParent(parent, false);
                panelObject.transform.localScale = Vector3.one;
                panelObject.transform.SetSiblingIndex(siblingIndex);
                var panel = panelObject.AddComponent<NativePanel>();
                panel.OnEdited = RefreshNative(window);
                panel.HideHeader = hasTabs;
                panel.Init(build, startCollapsed: !hasTabs);
                bool createdTab = hasTabs
                    && CreateEditorTab(scrollWindow, panel);
                if (!createdTab)
                {
                    if (hasTabs)
                    {
                        // タブ化に失敗したら折りたたみヘッダー方式へ戻す
                        panel.SetHideHeader(false);
                        if (panel.transform.Find("AllEditorNativeHeader") == null)
                        {
                            // ヘッダーは Init 時に作られていないため、
                            // 次回 Ensure で既存パネルとして拾われても
                            // 開閉手段が無い。鉛筆ボタン（TogglePanel）で
                            // 展開できるよう折りたたみだけ解除する
                            panel.Expand();
                        }
                    }
                    RegisterToTab(scrollWindow, panel, anchor);
                }
                if (kind == "city")
                {
                    EnsureCityPlusButtons(scrollWindow, panel);
                }
                return createdTab;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AllEditor] Failed to inject native panel (" + kind + "): " + e);
                return false;
            }
        }

        /// <summary>
        /// 公式タブ列へ本物の WindowMetaTab「編集」タブを追加する。
        /// 既存タブを複製し、tab_elements にパネルを入れて
        /// WindowMetaTabButtonsContainer の private _tabs へ登録する
        /// （addTabContent は _tabs.Contains を検査するため必須）。
        /// 選択スプライト・他タブの非表示・スクロールリセットは
        /// 本体 startTabAction がそのまま行う。
        /// </summary>
        private static bool CreateEditorTab(ScrollWindow scrollWindow,
            NativePanel panel)
        {
            try
            {
                WindowMetaTabButtonsContainer container = scrollWindow.tabs;
                if (container == null || panel == null)
                {
                    return false;
                }
                // 既存の編集タブがあれば再利用する
                WindowMetaTab editorTab = null;
                foreach (WindowMetaTab tab in
                    container.GetComponentsInChildren<WindowMetaTab>(true))
                {
                    if (tab.gameObject.name == "tab_alleditor")
                    {
                        editorTab = tab;
                        break;
                    }
                }
                if (editorTab == null)
                {
                    WindowMetaTab[] tabs =
                        container.GetComponentsInChildren<WindowMetaTab>(true);
                    if (tabs.Length == 0)
                    {
                        return false;
                    }
                    WindowMetaTab source = tabs[tabs.Length - 1];
                    GameObject clone = UnityEngine.Object.Instantiate(
                        source.gameObject, source.transform.parent);
                    clone.name = "tab_alleditor";
                    clone.transform.SetAsLastSibling();
                    clone.transform.localScale = Vector3.one;
                    clone.SetActive(true);
                    // PlatformRemover があると OnDestroy で
                    // container.removeTab が走るため外す
                    PlatformRemover remover =
                        clone.GetComponent<PlatformRemover>();
                    if (remover != null)
                    {
                        UnityEngine.Object.DestroyImmediate(remover);
                    }
                    editorTab = clone.GetComponent<WindowMetaTab>();
                    if (editorTab == null)
                    {
                        UnityEngine.Object.Destroy(clone);
                        return false;
                    }
                    CanvasGroup canvasGroup =
                        clone.GetComponent<CanvasGroup>();
                    if (canvasGroup != null)
                    {
                        canvasGroup.alpha = 1f;
                        canvasGroup.interactable = true;
                        canvasGroup.blocksRaycasts = true;
                    }
                    // アイコンを鉛筆へ差し替える
                    Sprite pencil = EditorIcon.Get();
                    foreach (Image image in
                        clone.GetComponentsInChildren<Image>(true))
                    {
                        if (image.gameObject == clone
                            || image.transform.parent != clone.transform)
                        {
                            continue;
                        }
                        if (pencil != null)
                        {
                            image.sprite = pencil;
                            image.color = Color.white;
                            image.preserveAspect = true;
                        }
                        break;
                    }
                    // 非選択スプライトへ戻す（選択中タブの複製対策）
                    Image tabImage = clone.GetComponent<Image>();
                    Sprite offSprite = SpriteTextureLoader
                        .getSprite("ui/tab_button_vertical");
                    if (tabImage != null && offSprite != null)
                    {
                        tabImage.sprite = offSprite;
                    }
                    TipButton tip = clone.GetComponent<TipButton>();
                    if (tip != null)
                    {
                        tip.textOnClick = "alleditor_edit";
                        tip.textOnClickDescription =
                            "alleditor_edit_description";
                        tip.text_description_2 = "";
                    }
                    // Awake がキャッシュした複製元の worldtip を更新する
                    System.Reflection.FieldInfo worldTipField =
                        typeof(WindowMetaTab).GetField("_worldtip_text",
                            System.Reflection.BindingFlags.NonPublic
                            | System.Reflection.BindingFlags.Instance);
                    if (worldTipField != null)
                    {
                        try
                        {
                            worldTipField.SetValue(editorTab,
                                editorTab.getWorldTipText());
                        }
                        catch (Exception) { }
                    }
                    Button button = clone.GetComponent<Button>();
                    if (button != null)
                    {
                        button.onClick.RemoveAllListeners();
                        button.onClick.AddListener(editorTab.doAction);
                        button.interactable = true;
                    }
                }

                // パネルを編集タブの表示対象にし、他タブからは外す
                foreach (WindowMetaTab tab in
                    container.GetComponentsInChildren<WindowMetaTab>(true))
                {
                    if (tab == editorTab)
                    {
                        continue;
                    }
                    tab.tab_elements?.Remove(panel.transform);
                }
                // 対象名・バナー（header_top / alliance_top）は公式の
                // 全タブが tab_elements に含めている（仕様書56 §2）。
                // 鉛筆タブでも維持するため含める。ただし既存タブの
                // tab_elements に載っているものだけ（unit の header_top は
                // どのタブにも載らず常時表示なので、載せると他タブで消える）。
                // hideAllTabContent→選択タブ要素の有効化という公式手順
                // なので、他タブと共有しても表示は競合しない。
                var elements = new List<Transform>();
                foreach (WindowMetaTab tab in
                    container.GetComponentsInChildren<WindowMetaTab>(true))
                {
                    if (tab == editorTab || tab.tab_elements == null)
                    {
                        continue;
                    }
                    foreach (Transform element in tab.tab_elements)
                    {
                        if (element != null
                            && (element.name == "header_top"
                                || element.name == "alliance_top")
                            && !elements.Contains(element))
                        {
                            elements.Add(element);
                        }
                    }
                }
                elements.Add(panel.transform);
                editorTab.tab_elements = elements;
                editorTab.container = container;
                // 複製された永続リスナーを捨て、公式と同じ
                // container.showTab だけにする
                editorTab.tab_action = new WindowMetaTabEvent();
                editorTab.tab_action.AddListener(
                    tab => container.showTab(tab));

                // private _tabs へ登録し、コンテンツ対応を再構築する
                System.Reflection.FieldInfo tabsField =
                    typeof(WindowMetaTabButtonsContainer).GetField("_tabs",
                        System.Reflection.BindingFlags.NonPublic
                        | System.Reflection.BindingFlags.Instance);
                if (tabsField != null
                    && tabsField.GetValue(container)
                        is List<WindowMetaTab> tabList
                    && !tabList.Contains(editorTab))
                {
                    tabList.Add(editorTab);
                }
                System.Reflection.MethodInfo refill =
                    typeof(WindowMetaTabButtonsContainer).GetMethod(
                        "refillTabsWithContent",
                        System.Reflection.BindingFlags.NonPublic
                        | System.Reflection.BindingFlags.Instance);
                refill?.Invoke(container, null);

                // 編集タブ追加で列が枠からはみ出さないようセル高さを詰める
                TabLayoutFix.EnsureEditorTabFit(container.transform);

                panel.TabTarget = editorTab;
                panel.TabContainer = container;
                panel.IsEditorTab = true;
                panel.SetHideHeader(true);
                // 現在の選択タブに合わせて表示状態を同期する
                bool active = container.getActiveTab() == editorTab;
                panel.gameObject.SetActive(active);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AllEditor] Failed to create editor tab: " + e);
                return false;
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
                if (panel.IsEditorTab)
                {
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
                panel.IsEditorTab = false;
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
        /// ルート（カテゴリ一覧）を構築する。カテゴリ選択後の専用ページ・
        /// ピッカーは鉛筆タブ内で完結する（NativePanel.ShowPage）。
        /// 対象はウィンドウ表示時点のものを閉じ込め、再表示時に
        /// SetBuild でルートへ戻して組み直す。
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
        /// 資源・食料欄の Title（行中央の透かしラベル）は、アイコンが
        /// 並ぶとアイコン列と重なって読みにくい。表示中のアイコンが
        /// ある間だけ Title を隠し、空のときだけラベルを残す。
        /// </summary>
        internal static void UpdateCityRowTitle(Transform container)
        {
            Transform title = container.Find("Title");
            Transform grid = container.Find("content_grid");
            if (title == null || grid == null)
            {
                return;
            }
            bool hasVisibleItem = false;
            foreach (Transform item in grid)
            {
                // prefab 初期配置の ResourceElement は数えず、
                // プール生成分（ButtonResource ...）だけを見る
                if (item.gameObject.activeSelf
                    && item.name.StartsWith("ButtonResource"))
                {
                    hasVisibleItem = true;
                    break;
                }
            }
            title.gameObject.SetActive(!hasVisibleItem);
        }

        /// <summary>
        /// 都市ウィンドウの資源・食料欄へ「+」ボタンを右上オーバーレイで置く。
        /// 本体の content_grid は移動しない（構造変更の影響を避ける）。
        /// ignoreLayout でレイアウト計算から外し、container 右上へ固定する。
        /// 押すと都市ウィンドウの鉛筆タブへ切り替わり、その中で
        /// 資源・食料在庫ページが開く（タブ無し時だけ独自ウィンドウ）。
        /// </summary>
        private static void EnsureCityPlusButtons(ScrollWindow scrollWindow, NativePanel panel)
        {
            foreach (string containerName in new[] { "content_resources", "content_food" })
            {
                // 資源欄は資源ページ、食料欄は食料ページへ（混在ページは廃止）
                string page = containerName == "content_food"
                    ? "meta:city:food" : "meta:city:resources";
                try
                {
                    // 同名要素が他パネルにもあるため Content 直下だけを探す
                    Transform container = scrollWindow.transform_content != null
                        ? scrollWindow.transform_content.Find(containerName) : null;
                    if (container == null)
                    {
                        continue;
                    }
                    UpdateCityRowTitle(container);
                    if (container.Find("AllEditorPlusButton") != null)
                    {
                        continue;
                    }
                    GameObject button = EditorRowButton.Create("+", 13f, 13f,
                        Color.white, EditorRowButton.ValueColor, 8,
                        TextAnchor.MiddleCenter, () =>
                    {
                        // 表示中ウィンドウの都市を対象にする。
                        // SelectedMetas 依存だと他MOD等が選択を変えた
                        // とき表示と編集対象がずれる。パネルもクリック
                        // 時点のものを引き直す（再生成で古い参照を掴まない）。
                        City city = (scrollWindow as IMetaWindow)
                            ?.getCoreObject() as City
                            ?? SelectedMetas.selected_city;
                        NativePanel current = FindPanel(scrollWindow) ?? panel;
                        if (city != null && !city.isRekt()
                            && current != null && current.IsEditorTab)
                        {
                            // 公式作法: container.showTab(tab) が
                            // hideAllTabContent→要素有効化→resetScroll を行う
                            ShowPanelTab(current);
                            current.OpenPage(page, city);
                        }
                        else if (city != null && !city.isRekt())
                        {
                            EditorWindow.OpenDirect(page, city);
                        }
                        else if (current != null)
                        {
                            ShowPanelTab(current);
                            current.Expand();
                            current.Rebuild();
                        }
                    }, framed: true);
                    button.name = "AllEditorPlusButton";
                    // 何を開くボタンか分かるようツールチップを付ける。
                    // TipButton 直接付与は EventTrigger でスクロールを
                    // 止めるため、他所と同じ AttachTooltip へ統一する
                    string tipTitleKey = containerName == "content_food"
                        ? "alleditor_meta_food"
                        : "alleditor_meta_resources";
                    EditorRowButton.AttachTooltip(button, obj =>
                        Tooltip.show(obj, "tip", new TooltipData
                        {
                            tip_name = tipTitleKey,
                            tip_description = "alleditor_edit_description"
                        }));
                    button.transform.SetParent(container, false);
                    button.transform.localScale = Vector3.one;
                    RectTransform buttonRect = button.GetComponent<RectTransform>();
                    // Sandbox の「+」はグリッド右側にあるため、こちらは
                    // 左上に置いて重ならないようにする
                    buttonRect.anchorMin = new Vector2(0f, 1f);
                    buttonRect.anchorMax = new Vector2(0f, 1f);
                    buttonRect.pivot = new Vector2(0f, 1f);
                    buttonRect.anchoredPosition = new Vector2(2f, -2f);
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

    /// <summary>
    /// 都市の資源・食料アイコン表示後に Title ラベルの表示を合わせる。
    /// showResources はコルーチン経由で呼ばれるため、ウィンドウ表示時の
    /// Ensure だけではアイコン有無が確定していない。
    /// </summary>
    [HarmonyPatch(typeof(UICityResources), "showResources")]
    internal static class CityResourcesTitlePatch
    {
        private static void Postfix(UICityResources __instance)
        {
            Transform container = __instance.transform.parent;
            if (container != null)
            {
                NativeInject.UpdateCityRowTitle(container);
            }
        }
    }
}
