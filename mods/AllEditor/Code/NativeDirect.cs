using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AllEditor
{
    /// <summary>
    /// 本体詳細画面の表示数値をダブルクリックでその場編集する。
    ///
    /// 仕組み:
    /// - 統計行は StatsRowsContainer.showStatRow の Postfix で行キーと
    ///   所属ウィンドウ種別から対応表を引く（メタ遷移行には付けない）。
    ///   行はプール再利用されるため、対象外の行では既存の対応を消す。
    /// - StatsIcon とユニットのバーは各詳細ウィンドウ OnEnable 後に走査し、
    ///   GameObject 名（バーは要素の private フィールド）で対応表を引く。
    /// - 検知は対象自体に付けた IPointerClickHandler。イベントは消費しない
    ///   ので、本体の単クリック（ツールチップ・遷移・カウント再生）はそのまま。
    /// - ダブルクリックで対象 Rect に重なる InputField オーバーレイ
    ///   （ignoreLayout、寸法は対象実寸）を出し、初期値は現在値。
    ///   Enter / フォーカス外しで確定、Esc・空入力・パース失敗はキャンセル。
    /// - 対象オブジェクトは開く時と確定時に再解決する
    ///   （SelectedUnit.unit / ウィンドウのメタ対象）。二重付与は
    ///   既存コンポーネント確認で防ぎ、対応は上書きする。
    ///
    /// 編集値の意味（表示スケールで受け取る）:
    /// - 合成値（能力値・ステータス・亜種 base_stats）は「希望表示値」とし、
    ///   新デルタ = 希望値 - (現在合成値 - 現在デルタ) で
    ///   StatPatch.SetDelta / SetSubDelta へ書く。能力値も素キーではなく
    ///   デルタ方式に統一する（表示値どおりになる点は同じで、経路が1つになる）。
    /// - ユニット i_critical_chance は % 表示なので内部値 = 入力 / 100。
    ///   i_armor は % 接尾辞だが値自体がパーセントポイントなので換算なし。
    ///   亜種 i_critical_chance は本体が内部値（0.05 等）をそのまま表示する
    ///   ため、入力も内部値で受け取る。
    /// - i_damage は表示が「最小-最大」なので、最大値（damage 合成値）を
    ///   編集対象とし、初期値も最大値を出す。i_children は表示が
    ///   「現在の子供数 / 上限」なので上限（offspring 合成値）を編集する。
    /// - 幸福バーは % 表示（data.happiness -100..100 を 0..100% に正規化。
    ///   Actor.getHappinessPercent 参照）なので、入力 % から
    ///   happiness = % * 2 - 100 へ逆換算する。空腹バーも % 表示で、
    ///   nutrition = % / 100 * getMaxNutrition() へ換算する。
    /// - 亜種 i_mana は (int)intelligence * MANA_PER_INTELLIGENCE の派生表示
    ///   なので、入力マナ / 係数を intelligence の希望値としてデルタへ書く。
    ///   本体表示が知性を整数化するため、表示は係数の倍数に丸まる。
    /// - 年齢はユニットが age_overgrowth 差分、メタが created_time 換算
    ///   （1年 = 60 時間単位、MetaPages.BuildBasic と同じ）。
    ///
    /// force_edit 設定との関係: 数値の直接編集は本体に無い操作であり、
    /// パネル側の数値行（UnitPages.BuildCurrent 等）も force_edit で
    /// ゲートされていない。force_edit は特徴・所属等の制限迂回用なので、
    /// ダブルクリック編集は設定によらず常時有効にする。
    /// </summary>
    internal enum NativeDirectSource
    {
        Row,
        Icon,
        Bar,
    }

    internal sealed class NativeDirectBinding
    {
        internal string Kind;
        internal string Id;
        internal NativeDirectSource Source;
        internal StatsWindow Window;
        // アイコン編集後の直接再設定用（最大値だけ変わる場合の取りこぼし防止）
        internal StatsIcon Icon;
        internal TextAnchor Alignment = TextAnchor.MiddleCenter;
    }

    /// <summary>
    /// ダブルクリック検知。対象自体に付ける。イベントを消費しないため、
    /// 同じ GameObject の Button（ツールチップ・遷移・カウント再生）も
    /// 通常どおり発火する。単クリックでは何もしない。
    /// </summary>
    internal class NativeDirectClick : MonoBehaviour, IPointerClickHandler
    {
        internal NativeDirectBinding Binding;

        private float _lastClickTime = -10f;

        internal void ResetClickTimer()
        {
            _lastClickTime = -10f;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (Binding == null || eventData == null
                || eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }
            float now = Time.unscaledTime;
            // clickCount が取れない環境向けに短時間2回も拾う
            bool doubleClick = eventData.clickCount >= 2
                || now - _lastClickTime <= 0.35f;
            _lastClickTime = now;
            if (!doubleClick)
            {
                return;
            }
            // 開いた直後の単クリックで再び開かないようタイマーを戻す
            _lastClickTime = -10f;
            NativeDirect.OpenEditor(transform, Binding);
        }
    }

    /// <summary>
    /// 対象 Rect に重なる入力オーバーレイ。Enter / フォーカス外しで確定、
    /// Esc（wasCanceled）・空入力・パース失敗はキャンセル。
    /// </summary>
    internal class NativeDirectOverlay : MonoBehaviour
    {
        private static NativeDirectOverlay _current;

        // Escape キャンセルで閉じたフレーム。本体の HotkeyLibrary は
        // InputField のキャンセル処理より後に同フレームで Escape を
        // 拾うことがあるため、そのフレームだけ escapeAction を止める
        private static int _lastCanceledFrame = -1;

        internal static bool ShouldSuppressEscape()
        {
            return _current != null || Time.frameCount == _lastCanceledFrame;
        }

        private NativeDirectBinding _binding;
        private InputField _field;
        private bool _finished;

        internal static void Open(Transform target, NativeDirectBinding binding,
            string initial)
        {
            if (target == null || binding == null)
            {
                return;
            }
            if (_current != null)
            {
                _current.Finish(false);
            }

            var obj = new GameObject("AllEditorDirectInput",
                typeof(Image), typeof(InputField), typeof(LayoutElement));
            obj.transform.SetParent(target, false);
            obj.transform.localScale = Vector3.one;
            RectTransform rect = obj.GetComponent<RectTransform>();
            // 対象実寸に重ねる（全面ストレッチ）
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            obj.GetComponent<LayoutElement>().ignoreLayout = true;

            Image bg = obj.GetComponent<Image>();
            bg.sprite = NativePanel.LoadSprite("ui/special/darkInputFieldEmpty");
            bg.type = Image.Type.Sliced;
            bg.color = bg.sprite != null
                ? Color.white
                : new Color(0.08f, 0.08f, 0.08f, 0.95f);
            // 下の本体ボタンを押させない
            bg.raycastTarget = true;

            var textObject = new GameObject("Text", typeof(Text));
            textObject.transform.SetParent(obj.transform, false);
            textObject.transform.localScale = Vector3.one;
            RectTransform textRect = textObject.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(2f, 0f);
            textRect.offsetMax = new Vector2(-2f, 0f);
            Text text = textObject.GetComponent<Text>();
            text.font = LocalizedTextManager.current_font;
            text.fontSize = 8;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 4;
            text.resizeTextMaxSize = 8;
            text.alignment = binding.Alignment;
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
            field.text = initial ?? "";

            var overlay = obj.AddComponent<NativeDirectOverlay>();
            overlay._binding = binding;
            overlay._field = field;
            _current = overlay;
            field.onEndEdit.AddListener(overlay.OnEndEdit);
            obj.transform.SetAsLastSibling();

            // ダブルクリックの単クリック側で出たツールチップを入力欄に
            // 被せない（hideTooltip の遅延非表示ではなく即時）
            Tooltip.hideTooltipNow();
            field.ActivateInputField();
            // そのまま打ち替えられるよう全選択する
            field.selectionAnchorPosition = 0;
            field.selectionFocusPosition = field.text.Length;
        }

        private void OnEndEdit(string value)
        {
            Finish(true);
        }

        private void OnDisable()
        {
            // ウィンドウを閉じる・タブ切替などで消えた場合は確定しない
            if (!_finished)
            {
                _finished = true;
                if (_current == this)
                {
                    _current = null;
                }
            }
        }

        internal void Finish(bool commit)
        {
            if (_finished)
            {
                return;
            }
            _finished = true;
            if (_current == this)
            {
                _current = null;
            }
            string text = _field != null ? _field.text : null;
            bool canceled = _field != null && _field.wasCanceled;
            if (canceled)
            {
                _lastCanceledFrame = Time.frameCount;
            }
            if (_field != null)
            {
                _field.onEndEdit.RemoveAllListeners();
                if (_field.isFocused)
                {
                    _field.DeactivateInputField();
                }
            }
            Destroy(gameObject);
            if (commit && !canceled
                && NativeDirect.TryParseValue(text, out double value)
                && NativeDirect.ApplyAndRefresh(_binding, value))
            {
                // 本体ボタンと同じ確定フィードバック（アイコンの
                // テキスト拡縮は再描画後の RefreshRoutine 側）
                SoundBox.click();
            }
        }
    }

    internal static class NativeDirect
    {
        private static readonly Dictionary<Type, string> KindByWindowType =
            new Dictionary<Type, string>
            {
                { typeof(UnitWindow), "unit" },
                { typeof(KingdomWindow), "kingdom" },
                { typeof(CityWindow), "city" },
                { typeof(CultureWindow), "culture" },
                { typeof(ReligionWindow), "religion" },
                { typeof(ClanWindow), "clan" },
                { typeof(LanguageWindow), "language" },
                { typeof(SubspeciesWindow), "subspecies" },
                { typeof(AllianceWindow), "alliance" },
            };

        private static readonly HashSet<string> UnitIcons = new HashSet<string>
        {
            "i_age", "i_diplomacy", "i_stewardship", "i_intelligence",
            "i_warfare", "i_damage", "i_armor", "i_speed",
            "i_critical_chance", "i_attack_speed", "i_kills", "i_births",
            "i_renown", "i_lifespan", "i_level", "i_experience", "i_children",
        };

        // showGeneralIcons のうち直接書けるもの（集計系は対象外）
        private static readonly HashSet<string> MetaCommonIcons =
            new HashSet<string>
            {
                "i_renown", "i_age", "i_births", "i_deaths", "i_kills",
            };

        private static readonly HashSet<string> SubspeciesIcons =
            new HashSet<string>
            {
                "i_offspring", "i_birth_rate", "i_health", "i_armor",
                "i_speed", "i_damage", "i_critical_chance", "i_attack_speed",
                "i_diplomacy", "i_warfare", "i_stewardship", "i_intelligence",
                "i_stamina", "i_lifespan_male", "i_lifespan_female",
                "i_mutation_rate", "i_maturation", "i_mana",
            };

        private static readonly FieldInfo HealthBarField =
            AccessTools.Field(typeof(UnitHealthBarElement), "_health");
        private static readonly FieldInfo HappinessBarField =
            AccessTools.Field(typeof(UnitBarsElement), "_happiness");
        private static readonly FieldInfo HungerBarField =
            AccessTools.Field(typeof(UnitBarsElement), "_hunger");
        private static readonly FieldInfo StaminaBarField =
            AccessTools.Field(typeof(UnitBarsElement), "_stamina");
        private static readonly FieldInfo ManaBarField =
            AccessTools.Field(typeof(UnitBarsElement), "_mana");

        internal static string KindOf(Type windowType)
        {
            return windowType != null
                && KindByWindowType.TryGetValue(windowType, out string kind)
                ? kind
                : null;
        }

        internal static bool IsEditableRow(string kind, string id)
        {
            switch (kind)
            {
                case "unit":
                    return id == "generation" || id == "loot" || id == "money";
                case "kingdom":
                case "city":
                    return id == "ruler_money";
                case "subspecies":
                    return id == "generation";
                default:
                    return false;
            }
        }

        internal static bool IsEditableIcon(string kind, string id)
        {
            if (kind == "unit")
            {
                return UnitIcons.Contains(id);
            }
            if (MetaCommonIcons.Contains(id))
            {
                return true;
            }
            if ((kind == "clan" || kind == "language")
                && id == "i_books_written")
            {
                return true;
            }
            return kind == "subspecies" && SubspeciesIcons.Contains(id);
        }

        /// <summary>
        /// 対象へ検知コンポーネントを付ける／対応を上書きする。
        /// binding が null なら既存の対応を消す（プール再利用・対象外対策）。
        /// </summary>
        internal static void Bind(GameObject target, NativeDirectBinding binding)
        {
            if (target == null)
            {
                return;
            }
            NativeDirectClick click = target.GetComponent<NativeDirectClick>();
            if (binding == null)
            {
                if (click != null)
                {
                    click.Binding = null;
                    click.enabled = false;
                    click.ResetClickTimer();
                }
                return;
            }
            if (click == null)
            {
                click = target.AddComponent<NativeDirectClick>();
            }
            click.Binding = binding;
            click.enabled = true;
            click.ResetClickTimer();
        }

        /// <summary>
        /// ウィンドウ内の StatsIcon（とユニットはバー）を走査して付与する。
        /// 既存 WindowButtons の OnEnable パッチとは独立した別パッチから呼ぶ。
        /// </summary>
        internal static void ScanWindow(MonoBehaviour window, string kind)
        {
            try
            {
                if (window == null || kind == null)
                {
                    return;
                }
                StatsWindow statsWindow = window as StatsWindow
                    ?? window.GetComponentInParent<StatsWindow>();
                foreach (StatsIcon icon in
                    window.GetComponentsInChildren<StatsIcon>(true))
                {
                    if (icon == null)
                    {
                        continue;
                    }
                    string id = icon.gameObject.name;
                    NativeDirectBinding binding = null;
                    if (IsEditableIcon(kind, id))
                    {
                        binding = new NativeDirectBinding
                        {
                            Kind = kind,
                            Id = id,
                            Source = NativeDirectSource.Icon,
                            Window = statsWindow,
                            Icon = icon,
                            Alignment = icon.text != null
                                ? icon.text.alignment
                                : TextAnchor.MiddleCenter,
                        };
                    }
                    Bind(icon.gameObject, binding);
                }
                if (kind == "unit")
                {
                    ScanBars(window, statsWindow);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AllEditor] Native direct scan failed ("
                    + kind + "): " + e);
            }
        }

        private static void ScanBars(MonoBehaviour window, StatsWindow statsWindow)
        {
            foreach (UnitHealthBarElement element in
                window.GetComponentsInChildren<UnitHealthBarElement>(true))
            {
                BindBar(GetBar(element, HealthBarField), statsWindow, "bar_health");
            }
            foreach (UnitBarsElement element in
                window.GetComponentsInChildren<UnitBarsElement>(true))
            {
                BindBar(GetBar(element, HappinessBarField), statsWindow,
                    "bar_happiness");
                BindBar(GetBar(element, HungerBarField), statsWindow, "bar_hunger");
                BindBar(GetBar(element, StaminaBarField), statsWindow,
                    "bar_stamina");
                BindBar(GetBar(element, ManaBarField), statsWindow, "bar_mana");
            }
        }

        private static StatBar GetBar(object element, FieldInfo field)
        {
            try
            {
                return field != null ? field.GetValue(element) as StatBar : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static void BindBar(StatBar bar, StatsWindow statsWindow, string id)
        {
            if (bar == null)
            {
                return;
            }
            Bind(bar.gameObject, new NativeDirectBinding
            {
                Kind = "unit",
                Id = id,
                Source = NativeDirectSource.Bar,
                Window = statsWindow,
                Alignment = bar.textField != null
                    ? bar.textField.alignment
                    : TextAnchor.MiddleCenter,
            });
        }

        internal static void OpenEditor(Transform target,
            NativeDirectBinding binding)
        {
            try
            {
                if (!TryResolve(binding, out Func<double> get,
                        out Action<double> set,
                        out Func<string> initialOverride)
                    || get == null)
                {
                    return;
                }
                string initial = initialOverride != null
                    ? initialOverride()
                    : Format(get());
                NativeDirectOverlay.Open(target, binding, initial);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AllEditor] Native direct open failed: " + e);
            }
        }

        internal static bool TryParseValue(string text, out double value)
        {
            value = 0.0;
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }
            string cleaned = text.Trim().Replace(",", "").Replace(" ", "");
            if (cleaned.EndsWith("%", StringComparison.Ordinal))
            {
                cleaned = cleaned.Substring(0, cleaned.Length - 1);
            }
            if (cleaned.Length == 0)
            {
                return false;
            }
            return double.TryParse(cleaned, NumberStyles.Float,
                    CultureInfo.InvariantCulture, out value)
                && !double.IsNaN(value) && !double.IsInfinity(value);
        }

        /// <returns>実際に書き込めた場合だけ true（確定音の判定用）。</returns>
        internal static bool ApplyAndRefresh(NativeDirectBinding binding,
            double value)
        {
            try
            {
                // 確定時に再解決する（対象が変わっていたら新しい対象へ書く）
                if (!TryResolve(binding, out Func<double> get,
                        out Action<double> set,
                        out Func<string> initialOverride)
                    || set == null)
                {
                    return false;
                }
                set(value);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AllEditor] Native direct apply failed: " + e);
                return false;
            }
            if (binding.Window != null
                && binding.Window.gameObject.activeInHierarchy)
            {
                binding.Window.StartCoroutine(RefreshRoutine(binding));
            }
            else
            {
                AnimateIcon(binding);
            }
            return true;
        }

        private static void AnimateIcon(NativeDirectBinding binding)
        {
            // text が無いアイコンは _default_text_scale が未初期化
            // （zero）のまま拡縮して消えてしまうため対象外
            if (binding.Icon != null && binding.Icon.text != null)
            {
                binding.Icon.textScaleAnimation();
            }
        }

        private static IEnumerator RefreshRoutine(NativeDirectBinding binding)
        {
            // 入力欄の後始末・オーバーレイ破棄と競合しないよう次フレームへ
            yield return null;
            try
            {
                StatsWindow window = binding.Window;
                if (window == null)
                {
                    yield break;
                }
                window.updateStats();
                if (binding.Kind == "unit" && binding.Id == "i_age"
                    && window is UnitWindow unitWindow)
                {
                    // ヘッダーの i_age は updateStats の対象外
                    unitWindow.showMainInfo();
                }
                RefreshIconDirect(binding);
                // setValue 側の checkDestroyTween で拡縮 Tween が
                // 止められないよう、再描画が済んでから拡縮する
                AnimateIcon(binding);
                if (binding.Source == NativeDirectSource.Row
                    || (binding.Id == "i_age" && binding.Kind != "unit"))
                {
                    // 統計行の再生成（メタ年齢は founded 行も変わる）
                    window.updateStatsRows();
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AllEditor] Native direct refresh failed: " + e);
            }
        }

        /// <summary>
        /// StatsIconContainer.setIconValue は主値がほぼ同じだと最大値の
        /// 変化もスキップするため、最大値側を編集したアイコンは直接再設定する。
        /// </summary>
        private static void RefreshIconDirect(NativeDirectBinding binding)
        {
            if (binding.Source != NativeDirectSource.Icon
                || binding.Kind != "unit")
            {
                return;
            }
            Actor actor = ResolveUnit();
            if (actor == null)
            {
                return;
            }
            if (binding.Id == "i_children" && binding.Icon != null)
            {
                binding.Icon.setValue(actor.current_children_count,
                    actor.getMaxOffspring());
            }
            else if (binding.Id == "i_damage" && binding.Icon != null)
            {
                int damage = (int)actor.stats["damage"];
                binding.Icon.setValue(
                    (int)(damage * actor.stats["damage_range"]), damage,
                    "", false, "", '-');
            }
            else if (binding.Id == "i_experience" && binding.Icon != null)
            {
                binding.Icon.setValue(actor.data.experience,
                    actor.getExpToLevelup());
            }
            else if (binding.Id == "i_level" && binding.Window != null)
            {
                // レベル変更で経験値アイコンの上限が変わる
                StatsIcon experience = FindIcon(binding.Window, "i_experience");
                if (experience != null)
                {
                    experience.setValue(actor.data.experience,
                        actor.getExpToLevelup());
                }
            }
        }

        private static StatsIcon FindIcon(StatsWindow window, string id)
        {
            foreach (StatsIcon icon in
                window.GetComponentsInChildren<StatsIcon>(true))
            {
                if (icon != null && icon.gameObject.name == id)
                {
                    return icon;
                }
            }
            return null;
        }

        // ---- 対象解決と値の読み書き ----

        private static Actor ResolveUnit()
        {
            Actor actor = SelectedUnit.unit;
            return actor != null && !actor.isRekt() && actor.data != null
                ? actor
                : null;
        }

        private static object ResolveMeta(NativeDirectBinding binding)
        {
            object meta = (binding.Window as IMetaWindow)?.getCoreObject();
            if (meta == null)
            {
                return null;
            }
            if (meta is NanoObject nano && nano.isRekt())
            {
                return null;
            }
            return meta;
        }

        private static MetaObjectData ResolveMetaData(NativeDirectBinding binding)
        {
            object meta = ResolveMeta(binding);
            return meta != null
                ? MetaPages.GetDataOf(meta) as MetaObjectData
                : null;
        }

        private static string Format(double value)
        {
            return value.ToString("0.###", CultureInfo.InvariantCulture);
        }

        private static int ClampInt(double value, int min, int max)
        {
            if (value < min)
            {
                value = min;
            }
            if (value > max)
            {
                value = max;
            }
            return (int)Math.Round(value);
        }

        private static long ClampLong(double value, long min, long max)
        {
            // (double)long.MaxValue は丸めで 2^63 になり、long へ戻すと
            // long.MinValue に折り返すため、範囲外は先に返す
            if (double.IsNaN(value) || value <= min)
            {
                return min;
            }
            if (value >= max)
            {
                return max;
            }
            return (long)Math.Round(value);
        }

        // 巨大な有限の希望値から逆算したデルタが float 化で Infinity に
        // ならないよう、StatPatch の上限と同じ有限範囲へクランプする
        private static float ClampDelta(double delta)
        {
            if (double.IsNaN(delta))
            {
                return 0f;
            }
            double max = StatPatch.MaxDeltaMagnitude;
            if (delta > max)
            {
                delta = max;
            }
            else if (delta < -max)
            {
                delta = -max;
            }
            return (float)delta;
        }

        private static void RefreshActorStats(Actor actor)
        {
            actor.setStatsDirty();
            actor.updateStats();
        }

        // 希望表示値（合成値）になるようデルタを書き直す。
        // 初回は「目標 - (現在 - 現在デルタ)」で逆算するが、normalize の
        // クランプや乗算デルタとの相互作用で1回では目標に届かないことが
        // あるため、残差分だけデルタを補正して最大3回まで再試行する。
        // クランプ上限等で残差が縮まなくなったら、デルタだけが膨らむのを
        // 防ぐため最も目標に近かったデルタへ戻す。
        private static void SetActorStat(Actor actor, string statId, double target)
        {
            float current = actor.stats[statId];
            float currentDelta = StatPatch.GetDelta(actor, statId);
            float delta = ClampDelta(target - (current - currentDelta));
            float bestDelta = delta;
            double bestResidual = double.MaxValue;
            for (int i = 0; i < 3; i++)
            {
                StatPatch.SetDelta(actor, statId, delta);
                double residual = target - actor.stats[statId];
                if (Math.Abs(residual) < Math.Abs(bestResidual))
                {
                    bestResidual = residual;
                    bestDelta = delta;
                }
                if (Math.Abs(residual) <= Math.Max(0.001, Math.Abs(target) * 1e-6))
                {
                    return;
                }
                delta = ClampDelta(delta + residual);
            }
            if (bestDelta != StatPatch.GetDelta(actor, statId))
            {
                StatPatch.SetDelta(actor, statId, bestDelta);
            }
        }

        private static void SetSubStat(Subspecies sub, string statId, bool meta,
            double target)
        {
            float current = meta
                ? sub.base_stats_meta[statId]
                : sub.base_stats[statId];
            float currentDelta = StatPatch.GetSubDelta(sub, statId, meta);
            float delta = ClampDelta(target - (current - currentDelta));
            float bestDelta = delta;
            double bestResidual = double.MaxValue;
            for (int i = 0; i < 3; i++)
            {
                StatPatch.SetSubDelta(sub, statId, meta, delta);
                double residual = target - (meta
                    ? sub.base_stats_meta[statId]
                    : sub.base_stats[statId]);
                if (Math.Abs(residual) < Math.Abs(bestResidual))
                {
                    bestResidual = residual;
                    bestDelta = delta;
                }
                if (Math.Abs(residual) <= Math.Max(0.001, Math.Abs(target) * 1e-6))
                {
                    return;
                }
                delta = ClampDelta(delta + residual);
            }
            if (bestDelta != StatPatch.GetSubDelta(sub, statId, meta))
            {
                StatPatch.SetSubDelta(sub, statId, meta, bestDelta);
            }
        }

        private static float ManaPerIntelligence()
        {
            float value = SimGlobals.m != null
                ? SimGlobals.m.MANA_PER_INTELLIGENCE
                : 10f;
            return value > 0f ? value : 10f;
        }

        /// <summary>
        /// 対応表から現在値の取得と書き込みを解決する。対象オブジェクトは
        /// この呼び出し時点で再解決するため、開く時と確定時で別々に呼ぶ。
        /// get / set の値はいずれも表示スケール（% は % のまま等）。
        /// </summary>
        private static bool TryResolve(NativeDirectBinding binding,
            out Func<double> get, out Action<double> set,
            out Func<string> initialOverride)
        {
            get = null;
            set = null;
            initialOverride = null;
            if (binding == null)
            {
                return false;
            }
            try
            {
                switch (binding.Source)
                {
                    case NativeDirectSource.Row:
                        return TryResolveRow(binding, out get, out set,
                            out initialOverride);
                    case NativeDirectSource.Bar:
                        return TryResolveBar(binding, out get, out set);
                    default:
                        return TryResolveIcon(binding, out get, out set,
                            out initialOverride);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AllEditor] Native direct resolve failed ("
                    + binding.Kind + "/" + binding.Id + "): " + e);
                get = null;
                set = null;
                initialOverride = null;
                return false;
            }
        }

        private static bool TryResolveRow(NativeDirectBinding binding,
            out Func<double> get, out Action<double> set,
            out Func<string> initialOverride)
        {
            get = null;
            set = null;
            initialOverride = null;
            if (binding.Kind == "unit")
            {
                Actor actor = ResolveUnit();
                if (actor == null)
                {
                    return false;
                }
                switch (binding.Id)
                {
                    case "generation":
                        get = () => actor.data.generation;
                        set = v => actor.data.generation =
                            ClampInt(v, 1, int.MaxValue);
                        return true;
                    case "loot":
                        get = () => actor.data.loot;
                        set = v => actor.data.loot = ClampInt(v, 0, 99999);
                        return true;
                    case "money":
                        get = () => actor.data.money;
                        set = v => actor.data.money = ClampInt(v, 0, 99999);
                        return true;
                    default:
                        return false;
                }
            }
            if (binding.Id == "ruler_money"
                && (binding.Kind == "kingdom" || binding.Kind == "city"))
            {
                object meta = ResolveMeta(binding);
                Actor ruler = binding.Kind == "kingdom"
                    ? (meta as Kingdom)?.king
                    : (meta as City)?.leader;
                if (ruler == null || ruler.isRekt() || ruler.data == null)
                {
                    return false;
                }
                get = () => ruler.data.money;
                set = v => ruler.data.money = ClampInt(v, 0, 99999);
                return true;
            }
            if (binding.Kind == "subspecies" && binding.Id == "generation")
            {
                Subspecies sub = ResolveMeta(binding) as Subspecies;
                if (sub == null || sub.data == null)
                {
                    return false;
                }
                get = () => sub.data.generation;
                set = v => sub.data.generation = ClampInt(v, 1, int.MaxValue);
                return true;
            }
            return false;
        }

        private static bool TryResolveBar(NativeDirectBinding binding,
            out Func<double> get, out Action<double> set)
        {
            get = null;
            set = null;
            Actor actor = ResolveUnit();
            if (actor == null)
            {
                return false;
            }
            switch (binding.Id)
            {
                case "bar_health":
                    get = () => actor.getHealth();
                    set = v => actor.setHealth(
                        ClampInt(v, 1, actor.getMaxHealth()));
                    return true;
                case "bar_happiness":
                    // 表示は %（-100..100 を 0..100% に正規化）
                    get = () => actor.getHappinessPercent();
                    set = v => actor.setHappiness(ClampInt(v, 0, 100) * 2 - 100);
                    return true;
                case "bar_hunger":
                    // 表示は栄養の %（本体 UnitBarsElement と同じ計算）
                    get = () =>
                    {
                        int max = actor.getMaxNutrition();
                        return max > 0
                            ? (int)((float)actor.getNutrition() / max * 100f)
                            : 0;
                    };
                    set = v => actor.setNutrition(ClampInt(
                        Math.Max(0.0, Math.Min(100.0, v)) / 100.0
                            * actor.getMaxNutrition(),
                        0, actor.getMaxNutrition()));
                    return true;
                case "bar_stamina":
                    get = () => actor.getStamina();
                    set = v => actor.setStamina(
                        ClampInt(v, 0, actor.getMaxStamina()));
                    return true;
                case "bar_mana":
                    get = () => actor.getMana();
                    set = v => actor.setMana(ClampInt(v, 0, actor.getMaxMana()));
                    return true;
                default:
                    return false;
            }
        }

        private static bool TryResolveIcon(NativeDirectBinding binding,
            out Func<double> get, out Action<double> set,
            out Func<string> initialOverride)
        {
            get = null;
            set = null;
            initialOverride = null;
            if (binding.Kind == "unit")
            {
                return TryResolveUnitIcon(binding, out get, out set);
            }

            // メタ共通（showGeneralIcons の直接書ける分）
            MetaObjectData data = ResolveMetaData(binding);
            if (data == null)
            {
                return false;
            }
            switch (binding.Id)
            {
                case "i_renown":
                    get = () => data.renown;
                    set = v => data.renown = ClampInt(v, int.MinValue,
                        int.MaxValue);
                    return true;
                case "i_age":
                    get = () => Date.getYearsSince(data.created_time);
                    set = v =>
                    {
                        if (World.world != null)
                        {
                            data.created_time = World.world.getCurWorldTime()
                                - ClampInt(v, 0, 1000000) * 60.0;
                        }
                    };
                    return true;
                case "i_births":
                    get = () => data.total_births;
                    initialOverride = () => data.total_births.ToString(
                        CultureInfo.InvariantCulture);
                    set = v => data.total_births =
                        ClampLong(v, 0, long.MaxValue);
                    return true;
                case "i_deaths":
                    get = () => data.total_deaths;
                    initialOverride = () => data.total_deaths.ToString(
                        CultureInfo.InvariantCulture);
                    set = v => data.total_deaths =
                        ClampLong(v, 0, long.MaxValue);
                    return true;
                case "i_kills":
                    get = () => data.total_kills;
                    initialOverride = () => data.total_kills.ToString(
                        CultureInfo.InvariantCulture);
                    set = v => data.total_kills =
                        ClampLong(v, 0, long.MaxValue);
                    return true;
                case "i_books_written":
                    if (binding.Kind == "clan")
                    {
                        Clan clan = ResolveMeta(binding) as Clan;
                        if (clan == null || clan.data == null)
                        {
                            return false;
                        }
                        get = () => clan.data.books_written;
                        set = v => clan.data.books_written =
                            ClampInt(v, 0, int.MaxValue);
                        return true;
                    }
                    if (binding.Kind == "language")
                    {
                        Language language = ResolveMeta(binding) as Language;
                        if (language == null || language.data == null)
                        {
                            return false;
                        }
                        get = () => language.data.books_written;
                        set = v => language.data.books_written =
                            ClampInt(v, 0, int.MaxValue);
                        return true;
                    }
                    return false;
            }

            if (binding.Kind == "subspecies")
            {
                return TryResolveSubspeciesIcon(binding, out get, out set);
            }
            return false;
        }

        private static bool TryResolveUnitIcon(NativeDirectBinding binding,
            out Func<double> get, out Action<double> set)
        {
            get = null;
            set = null;
            Actor actor = ResolveUnit();
            if (actor == null)
            {
                return false;
            }

            // 合成値アイコン（表示スケール = 合成値 * scale）
            string statId = null;
            double scale = 1.0;
            switch (binding.Id)
            {
                case "i_diplomacy":
                    statId = "diplomacy";
                    break;
                case "i_stewardship":
                    statId = "stewardship";
                    break;
                case "i_intelligence":
                    statId = "intelligence";
                    break;
                case "i_warfare":
                    statId = "warfare";
                    break;
                case "i_damage":
                    // 表示「最小-最大」の最大値側を編集する
                    statId = "damage";
                    break;
                case "i_armor":
                    // % 接尾辞だが値自体がパーセントポイント
                    statId = "armor";
                    break;
                case "i_speed":
                    statId = "speed";
                    break;
                case "i_critical_chance":
                    statId = "critical_chance";
                    scale = 100.0;
                    break;
                case "i_attack_speed":
                    statId = "attack_speed";
                    break;
                case "i_lifespan":
                    statId = "lifespan";
                    break;
            }
            if (statId != null)
            {
                string capturedStat = statId;
                double capturedScale = scale;
                get = () => actor.stats[capturedStat] * capturedScale;
                set = v => SetActorStat(actor, capturedStat,
                    v / capturedScale);
                return true;
            }

            switch (binding.Id)
            {
                case "i_age":
                    get = () => actor.getAge();
                    set = v =>
                    {
                        actor.data.age_overgrowth +=
                            ClampInt(v, 0, 100000) - actor.getAge();
                        // 幼体判定（isBaby）は再計算時にしか切り替わらない。
                        // 年齢を上げても次回定期更新まで幼体半減が残るため
                        // ここで再計算する。
                        RefreshActorStats(actor);
                    };
                    return true;
                case "i_kills":
                    get = () => actor.data.kills;
                    set = v => actor.data.kills = ClampInt(v, 0, int.MaxValue);
                    return true;
                case "i_births":
                    get = () => actor.data.births;
                    set = v => actor.data.births = ClampInt(v, 0, int.MaxValue);
                    return true;
                case "i_renown":
                    get = () => actor.data.renown;
                    set = v => actor.data.renown =
                        ClampInt(v, int.MinValue, int.MaxValue);
                    return true;
                case "i_level":
                    get = () => actor.data.level;
                    set = v =>
                    {
                        actor.data.level = ClampInt(v, 1, 9999);
                        RefreshActorStats(actor);
                    };
                    return true;
                case "i_experience":
                    get = () => actor.data.experience;
                    set = v => actor.data.experience =
                        ClampInt(v, 0, int.MaxValue);
                    return true;
                case "i_children":
                    // 表示「現在の子供数 / 上限」の上限側を編集する
                    get = () => actor.getMaxOffspring();
                    set = v => SetActorStat(actor, "offspring",
                        ClampInt(v, 0, int.MaxValue));
                    return true;
                default:
                    return false;
            }
        }

        private static bool TryResolveSubspeciesIcon(NativeDirectBinding binding,
            out Func<double> get, out Action<double> set)
        {
            get = null;
            set = null;
            Subspecies sub = ResolveMeta(binding) as Subspecies;
            if (sub == null || sub.data == null)
            {
                return false;
            }

            // base_stats / base_stats_meta の合成値（表示は内部値そのまま。
            // i_critical_chance も % 換算なしで本体が内部値を表示する）
            string statId = null;
            bool meta = false;
            switch (binding.Id)
            {
                case "i_offspring":
                    statId = "offspring";
                    break;
                case "i_birth_rate":
                    statId = "birth_rate";
                    break;
                case "i_health":
                    statId = "health";
                    break;
                case "i_armor":
                    statId = "armor";
                    break;
                case "i_speed":
                    statId = "speed";
                    break;
                case "i_damage":
                    statId = "damage";
                    break;
                case "i_critical_chance":
                    statId = "critical_chance";
                    break;
                case "i_attack_speed":
                    statId = "attack_speed";
                    break;
                case "i_diplomacy":
                    statId = "diplomacy";
                    break;
                case "i_warfare":
                    statId = "warfare";
                    break;
                case "i_stewardship":
                    statId = "stewardship";
                    break;
                case "i_intelligence":
                    statId = "intelligence";
                    break;
                case "i_stamina":
                    statId = "stamina";
                    break;
                case "i_mutation_rate":
                    statId = "mutation";
                    meta = true;
                    break;
                case "i_maturation":
                    statId = "maturation";
                    meta = true;
                    break;
            }
            if (statId != null)
            {
                string capturedStat = statId;
                bool capturedMeta = meta;
                get = () => capturedMeta
                    ? sub.base_stats_meta[capturedStat]
                    : sub.base_stats[capturedStat];
                set = v => SetSubStat(sub, capturedStat, capturedMeta, v);
                return true;
            }

            switch (binding.Id)
            {
                case "i_lifespan_male":
                    // 表示 = base lifespan + 男性補正。補正を引いて希望値にする
                    get = () => sub.base_stats["lifespan"]
                        + sub.base_stats_male["lifespan"];
                    set = v => SetSubStat(sub, "lifespan", false,
                        v - sub.base_stats_male["lifespan"]);
                    return true;
                case "i_lifespan_female":
                    get = () => sub.base_stats["lifespan"]
                        + sub.base_stats_female["lifespan"];
                    set = v => SetSubStat(sub, "lifespan", false,
                        v - sub.base_stats_female["lifespan"]);
                    return true;
                case "i_mana":
                    // 表示 = (int)intelligence * 係数。知性へ逆換算して書く
                    get = () => (int)((int)sub.base_stats["intelligence"]
                        * ManaPerIntelligence());
                    set = v => SetSubStat(sub, "intelligence", false,
                        v / ManaPerIntelligence());
                    return true;
                default:
                    return false;
            }
        }
    }

    /// <summary>
    /// 統計行への付与。行キーと所属ウィンドウ種別で対応表を引く。
    /// メタ遷移行など対象外の行では既存の対応を消す（プール再利用対策）。
    /// </summary>
    [HarmonyPatch(typeof(StatsRowsContainer), "showStatRow")]
    internal static class NativeDirectStatRowPatch
    {
        private static void Postfix(StatsRowsContainer __instance, string pId,
            KeyValueField __result)
        {
            try
            {
                if (__result == null || __result.value == null)
                {
                    return;
                }
                StatsWindow window = __instance != null
                    ? __instance.GetComponentInParent<StatsWindow>()
                    : null;
                string kind = window != null
                    ? NativeDirect.KindOf(window.GetType())
                    : null;
                NativeDirectBinding binding = null;
                if (kind != null && NativeDirect.IsEditableRow(kind, pId))
                {
                    binding = new NativeDirectBinding
                    {
                        Kind = kind,
                        Id = pId,
                        Source = NativeDirectSource.Row,
                        Window = window,
                        Alignment = TextAnchor.MiddleRight,
                    };
                }
                NativeDirect.Bind(__result.value.gameObject, binding);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AllEditor] Native direct row bind failed: "
                    + e);
            }
        }
    }

    /// <summary>
    /// ユニットウィンドウの StatsIcon / バーへの付与。
    /// WindowButtons の OnEnable パッチとは別のパッチとして独立させる。
    /// </summary>
    [HarmonyPatch(typeof(UnitWindow), "OnEnable")]
    internal static class NativeDirectUnitWindowPatch
    {
        private static void Postfix(UnitWindow __instance)
        {
            NativeDirect.ScanWindow(__instance, "unit");
        }
    }

    /// <summary>
    /// メタ系ウィンドウの StatsIcon への付与。OnEnable は閉ジェネリック
    /// 基底 WindowMetaGeneric&lt;,&gt; 側にあるため TargetMethods で解決する。
    /// </summary>
    [HarmonyPatch]
    internal static class NativeDirectMetaWindowPatch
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
            MonoBehaviour window = __instance as MonoBehaviour;
            string kind = window != null
                ? NativeDirect.KindOf(window.GetType())
                : null;
            if (kind != null)
            {
                NativeDirect.ScanWindow(window, kind);
            }
        }
    }

    /// <summary>
    /// 入力中の Escape は入力キャンセルだけにし、本体ウィンドウを
    /// 閉じさせない。HotkeyLibrary.checkHotKeyActions は入力中
    /// （isInputActive）と入力終了直後のフレームを自前で弾くが、
    /// InputField のキャンセル処理とホットキー判定の実行順によっては
    /// 同フレームで escapeAction へ届くため、オーバーレイ表示中と
    /// キャンセルしたフレームだけ明示的に止める。
    /// </summary>
    [HarmonyPatch(typeof(HotkeyLibrary), "escapeAction")]
    internal static class NativeDirectEscapePatch
    {
        private static bool Prefix()
        {
            return !NativeDirectOverlay.ShouldSuppressEscape();
        }
    }
}
