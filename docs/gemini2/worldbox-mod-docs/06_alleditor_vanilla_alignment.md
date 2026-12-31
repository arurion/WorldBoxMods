# 06. AllEditor × 公式コード突き合わせ解析

## 1. 実寸・階層・タブ列マトリクス（C#確定値 vs Prefab記録値）

| 項目 | 公式（C#確定 / Prefab記録） | AllEditor 現行 | 状態 | 備考 |
|---|---|---|---|---|
| decompiled.zip 内の資産範囲 | .cs 2,656件 / .dll 25件 / .png 13件 / .json 3件（.prefab / .unity なし） | NativeInject.cs 等のコメントに Prefab 実測値を記録 | Prefab由来 | RectTransform 実寸の再実測には AssetRipper や UnityExplorer の実行時ダンプが別途必要。 |
| グループ見出しと高さ加算 | AugmentationCategory.LateUpdate: height.y = grid.sizeDelta.y + 15f | AddCategoryHeader(PanelWidth=210, h=15) + EndTileGrid() で手動高さ設定 | 食い違い | 公式は LateUpdate で自動追従。AllEditor は構築時1回計算。 |
| 見出し / カウンター（Prefab実測） | AllEditor 記録: 幅210・高さ15・中央 fontSize5(1-9) / 右端 43.2×14.8 灰0.706 fontSize5(1-8) | 同じ値で再現 | Prefab由来 | C#コード単体では裏取り不可。Prefab 由来定数として扱うこと。 |
| グリッドレイアウト部品 | GridLayoutGroupExtended（rectTransform.sizeDelta = cellSize を強制） | 標準 GridLayoutGroup + 固定 sizeDelta / LayoutElement | 食い違い | 公式独自拡張の座標キャッシュや ShowLayoutGroupGrid デバッグ枠の挙動は標準と異なる。 |
| 特徴9列 / 遺伝子座6列 / 候補8列 | 9列: 19×19, gap 4×4, pad(3,3,4,4) / 6列: 25×25, gap 6×5, pad(0,0,5,5) / 8列: 25×25, gap 0.8×0, pad(0,0,2,0) | BeginTileGrid(9 / 6 / 8) で一致させる設計 | Prefab由来 | 9列時は 9×19+8×4=203 ≤ 内寸204。ボタン内アイコン 22.4×22.4 はセルからはみ出す。 |
| WindowCreator EmptyWindow | Scroll View = 232×270 / Viewport = sizeDelta(30,0), localPos(-131,135) | EditorWindow.Init() で VLG spacing=2.6, padTop/Bottom=10, UpperCenter, childControlWidth=false | 一致/対策済 | WindowCreator.cs の実測コード確定値。 |
| タブ列（高さ・セル・上限） | WindowMetaTabButtonsContainer は縮小処理なし（高さ225・セル22×22 で10件上限） | TabCellFitUpdater が LateUpdate で有効子数に合わせ cellSize.y を切捨縮小 | 一致/対策済 | 11件で 11×22=242 > 225 になり下端がはみ出す。 |
| WindowToolbar（左2列一覧） | Viewport の端揃えなし。scrollToButton() のみ DOTween 制御 | TabLayoutFix.EnsureWindowToolbar で effectiveHeight % pitch 分だけ下端を詰める | 一致/対策済 | drag_power_bar=false の PowerButton はドラッグを親へ転送しないため Prefix 転送が必要。 |

## 2. AllEditor 現行UIで公式と食い違っている箇所・流用落とし穴

### 1. 未解禁×所持中アイコンの色判定が公式と違う
- 根拠: `OfficialUi.cs:35 vs AugmentationButton.cs (updateIconColor)`

公式は !getElementAsset().isAvailable() なら pSelected に関わらず無条件で Toolbox.color_black に落とす。AllEditor の IconColor() は !available && !selected のため、未解禁でも所持中は白（IconSelected）になり公式より明るい。

### 2. OfficialUi.cs の ui/selector 未確認コメントと用途混同
- 根拠: `OfficialUi.cs:385 vs LayoutGroupExt/LayoutGroupExtended.cs:336`

AllEditor は「本体コードに ui/selector の参照は無く実在は未確認」と記述しているが、実際は LayoutGroupExtended.DebugInit() が Resources.Load<RectTransform>("ui/selector") を呼んでいる（ShowLayoutGroupGrid デバッグ用）。公式エディタの選択枠自体は AugmentationEditorButton.selected_icon であり、フォールバックの ui/special/windowInnerSliced とは別物。

### 3. CreateTile / AddToggleTile の二重 Button 構成とスケールズレ
- 根拠: `NativeInject.cs:1498-1502, 1547-1573 vs AugmentationButton.cs:showTooltip`

外側 tile（透明 Button）の内側に公式ボタン official.Object（独自 Button）を ignoreLayout=true で入れ、同じ onClick/toggle を双方の Button.onClick に登録している。さらに公式の showTooltip() はボタン自身を DOScale(0.8f) させるため、親側にある AllEditorTileFrameContainer とサイズ・位置がずれる。

### 4. 選択枠寸法が _tileCell + 4f の一律計算
- 根拠: `NativeInject.cs:1589 vs AugmentationEditorButton.cs`

9列（19px）では 23×23 だが、6列・8列（25px）では 29×29 に一律拡大される。中の公式 TiltEffect/icon は 22.4×22.4 のままのため、列数ごとに余白比が公式の selected_icon と一致しない。

### 5. 行ボタン・押下色・矢印・色直値ハードコード
- 根拠: `NativeInject.cs:24-39, 80-86, 133-152, 1169 vs ColorStyleAsset.cs / KeyValueField.cs`

公式 KeyValueField に押下色 #262822 や windowInnerSliced 枠は無い。また LabelColor/ValueColor は ColorStyleLibrary.m null 回避のため直値固定（#ADADAD/#FFBC66 は一致）。AddButton() は文字列 ">" を渡すが EditorRowButton.Create() が 90°回転した iconArrowDOWN（10×10）へ差し替える。

### 6. 公式ボタン流用時の必須無効化（クリック遷移・EventTrigger・自動解禁）
- 根拠: `EquipmentButton.cs:initTooltip / TipButton.cs:Start / AugmentationButton.cs:showTooltip`

EquipmentButton は TipButton.clickAction に openItemWindow() を足すため Start() 前に showOnClick=false と clickAction=null が必須。TipButton.Start() が EventTrigger を付けるため ScrollableButton を同 GameObject に足さないとホイール/ドラッグが止まる。is_editor_button=true を load() 前に立てないとホバーだけで unlockElement() が勝手に走る。

## 3. AllEditor が必要とする本家コードの仕様

| 領域 | 本家シンボル | 挙動 | 実装上の含意 |
|---|---|---|---|
| ロック・編集制限 | `BaseUnlockableAsset / AugmentationsEditor.editorButtonClick / TraitsEditor.metaAugmentationClick` | isUnlocked()はデバッグ＋呪いの世界込み、isAvailable()は＋実績・探索不要、unlock()はisAvailable()で早期return。editorButtonClickは!Config.hasPremiumでpremium_menuへ飛ばし、can_be_given==falseを拒否。TraitsEditorはcan_be_removed==falseを弾き、付与時にopposite_traitsを除去。 | グローバルに hasPremium や isAvailable() を true にすると他系統・正規解禁を壊す。Transpiler局所置換＋深度カウンタ（EditorClickDepth / SuppressAvailableDepth）が必要。 |
| 編集済みマーカー | `*TraitsEditor.edited_marker_augmentation` | Actor/Birth: "scar_of_divinity"、Subspecies: "gmo"、Clan: "geb"、Language: "divine_encryption"、Culture: "ethno_sculpted"、Religion: "divine_insight"。Kingdom / Equipment / Plot は null。 | onNanoWasModified() 経由で自動付与されるため、マーカーを出したくない編集や除去機能では個別フックが必須。 |
| 装備6枠・修飾子 | `Actor.canUseItems / canEditEquipment / ActorEquipmentSlot / EquipmentEditor.addAugmentation` | canUseItems()・canEditEquipment() はどちらも return asset.use_items; のみ。ActorEquipmentSlot.canChangeSlot() は !getItem().isCursed()、setItem() は既存を takeAwayItem() 後に setUnitHasIt() と setStatsDirty()。公式 EquipmentEditor は生成時に item.addMod("divine_rune") を付与。 | 呪い装備差し替え・非装備種族への装着・純粋な修飾子なし付与を行うにはそれぞれ個別制御が必要。 |
| 個体・亜種ステータス | `Actor.updateStats / Subspecies.recalcBaseStats` | checkMultipliers() は加算合成 T*(1+m)。Subspecies.recalcBaseStats() は health/damage/lifespan/speed >= 1f の最低値クランプ、_cached_metabolic_rate、calculateAgeRelatedStats()（private）を末尾で実行。 | Postfix の乗算デルタは T*(1+m)*(1+d) の複利差が出る。亜種 base_stats 変更時は最低値・代謝キャッシュ・age_adult/age_breeding を meta デルタより前に再計算する必要がある。 |
| 染色体・遺伝子 | `Chromosome.load / GeneEditor.Update / NucleobaseHelper.getFullNucleobaseName` | getXYFromIndex = (i % 6, i / 6)。load() は存在しないMOD遺伝子をスキップし配列が縮む。getFullNucleobaseName() は A/C/G/T 以外で空ID→空文字。GeneEditor.Update() は getCurrentGeneAssetButton() 無チェックで .transform.position 参照。 | 6〜60座の可変サイズ維持・空/特殊遺伝子ツールチップ例外ガード・GeneEditor nullガードが必須。 |
| アバター・描画ガード | `Actor.checkHasRenderedItem / ItemRendering.getItemMainSpriteFrame / UnitAvatarLoader` | getItemMainSpriteFrame() は sprites.Length <= 1 で sprites[0] を無チェック返却。UnitAvatarLoader は _item_sprites[idx] / _item_show_frames[_last_frame_index] を境界未確認参照。checkHasRenderedItem() は !canUseItems() || _is_in_liquid || isEgg() で false。 | 任意装備を任意種族へ着せるMODでは、空スプライト・フレーム数不一致による NRE / IndexOutOfRangeException ガードが不可欠。 |
| 同盟・時代維持 | `Alliance.checkActive / WorldAgeManager.checkAge` | Alliance.checkActive() は生存王国数が 2 未満で false（解散）。WorldAgeManager.checkAge() は id == "age_unknown" のとき list_only_normal.GetRandom() に置換する。 | 1王国同盟や時代固定を保つには、これら判定メソッドへの介入とセーブ読込時の復元が必要。 |
