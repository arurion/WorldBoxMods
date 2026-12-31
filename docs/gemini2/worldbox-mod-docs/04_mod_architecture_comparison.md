# 04. 既存MODの実装比較（arurion氏 AllEditor 全構成＋他3系統）

## AllEditor 全12ファイル構成（計 13,487 行）

| ファイル | 行数 | 役割 | 主な対象クラス・手法 |
|---|---:|---|---|
| `Main.cs` | 116 | エントリー・パッチ個別適用・EditorWindow作成 | `BasicMod<Main>, CreateClassProcessor, WindowToolbar` |
| `EditorWindow.cs` | 458 | SingleAutoLayoutWindow ベースの独自編集画面 | `SingleAutoLayoutWindow<EditorWindow>` |
| `WindowButtons.cs` | 348 | 公式詳細ウィンドウへの編集タブ/ボタン差し込み | `UnitWindow, SubspeciesWindow 等` |
| `MetaPages.cs` | 2780 | 王国・都市・文化・宗教・言語・氏族・同盟・時代ページと維持パッチ | `MetaTrait*, Alliance.checkActive, WorldAgeManager, Kingdom/City/Clan lock` |
| `UnitPages.cs` | 2620 | ユニット・亜種・装備6枠・修飾子・染色体サイズ編集と維持パッチ | `Chromosome.load/cloneFrom, Actor.canUseItems/canEditEquipment, ActorEquipmentSlot` |
| `NativeInject.cs` | 2552 | EditorRowButton 等の公式色準拠コンポーネント＆ネイティブ注入 | `KeyValueField色, ScrollableButton, iconArrowDOWN, windowInnerSliced` |
| `LockUnlock.cs` | 1492 | プレミアム/未解禁/フィルタ/反対特性/編集マーカーの局所解除 | `Transpiler(hasPremium), BaseUnlockableAsset, _dirtyEditors, EditorClickDepth` |
| `NativeDirect.cs` | 1330 | 公式詳細画面上の数値行/アイコンのダブルクリック直接編集 | `NativeDirectClick, NativeDirectOverlay, StatsRowsContainer` |
| `RenderGuard.cs` | 567 | アバター描画・空遺伝子ツールチップ等のバニラ例外ガード | `UnitAvatarLoader(FieldRefAccess), NucleobaseHelper, TooltipLibrary.showGene` |
| `OfficialUi.cs` | 543 | 公式アイコン明度・選択枠色・TooltipData生成ヘルパー | `Toolbox.color_augmentation_*, FrameColor` |
| `TabLayoutFix.cs` | 439 | 公式タブ列11件目のはみ出し縮小＆WindowToolbarドラッグ転送 | `TabCellFitUpdater, WindowToolbar, PowerButton.On*Drag` |
| `StatPatch.cs` | 242 | custom_data_float を使った個体/亜種ステータス補正デルタ永続化 | `Actor.data.custom_data_float, forceRecalcBaseStats` |

## 4系統の設計比較

### AllEditor / SandboxScrollFix / UnlockAll
- 作者: arurion
- 主な参照ファイル: `LockUnlock.cs / TabLayoutFix.cs / RenderGuard.cs / OfficialUi.cs / StatPatch.cs`
- 入口・構成: BasicMod<Main> + SingleAutoLayoutWindow<EditorWindow>（全12ファイル・13,487行）
- Harmony方針: クラス単位 try/catch の CreateClassProcessor() + Transpiler（置換0件検知）+ 深度カウンタ（EditorClickDepth / SuppressAvailableDepth）
- UI戦略: 公式色実測値（KeyValueField / AugmentationButton）＋ ScrollableButton ＋ TabCellFitUpdater ＋ TooltipData毎回新規生成
- 真似したい良い設計: 副作用スコープの切り分け、OFF時の元値復元、バニラ自身のバグガード（GeneEditor / NucleobaseHelper / UnitAvatarLoader）が極めて丁寧。
- そのままコピーすべきでない点: Config / アセットフラグ書き換えや 13,000行規模の維持パッチは強力だが、通常の新規コンテンツMODには過剰。必要な技法だけ切り出すべき。

### PowerBox (v1.5.1)
- 作者: Keymasterer, IFailedLife, don_nikon
- 主な参照ファイル: `PowerBox.cs / PowerboxTab.cs / EditResourcesWindow.cs / PreventSettingActorToNullInUiUnitAvatarOnDisablePatch.cs`
- 入口・構成: BasicMod<PowerBox> + ModFeature / ModPowerTabFeature / ModObjectFeature
- Harmony方針: ModFeature 経由でパッチ管理。UiUnitAvatarElement.OnDisable を Transpiler で防ぐなど高度な手法も併用
- UI戦略: TabManager.CreateTab + セクション切替ボタン、独自 WindowBase<T> の手動座標配置（StartXPos / XStep）
- 真似したい良い設計: 多数の GodPower・カスタムボタン・アクターを ModFeature 単位で整理しており、大規模コンテンツ追加MODのディレクトリ設計として見通しが良い。
- そのままコピーすべきでない点: Update() の 120フレーム待機による他MOD位置調整、DetachChildren() によるリーク、GameObject.Find("NameInputElement")、Postfix内での自己 Unpatch は真似すべきでない。

### ModExample
- 作者: Inmny (WorldBoxOpenMods)
- 主な参照ファイル: `ExampleModCode.cs / ExampleAutoLayoutWindow.cs / ExampleTab.cs`
- 入口・構成: BasicMod<ExampleModMain>, IReloadable, IUnloadable
- Harmony方針: イベントハンドラ・NML公式API中心（最小パッチ）
- UI戦略: AutoLayoutWindow<T> / AbstractWideWindow<T> / BeginHoriGroup・BeginVertGroup・BeginGridGroup + TabManager.SetLayout()
- 真似したい良い設計: NML作者自身のリファレンス。[Hotfixable] 制約、LocalizedText の autoField 登録、Prefabライブラリ分離など公式推奨の型が揃っている。
- そのままコピーすべきでない点: 公式画面への大規模注入や 0.50+ 固有のタブ溢れ・TooltipData.Dispose 対策・遺伝子バグガードは含まないため、出発点として読むのが適切。

### ChineseName (v2.5.3)
- 作者: 一米 (WorldBoxOpenMods)
- 主な参照ファイル: `Source/ModClass.cs / NativeOnomastics / NativeNamingTab`
- 入口・構成: BasicMod<ModClass> + OnModLoad() / PostInit() の明確な二段初期化
- Harmony方針: 50超のパッチクラスを配列に列挙し、1つずつ try/catch で CreateClassProcessor().Patch()
- UI戦略: 公式 OnomasticsEditor へのネイティブ拡張、PreparePooledGlyph によるプール再利用対策
- 真似したい良い設計: 長期運用する大規模MODの模範。パッチ失敗時のフォールバックログ、PostInit へのUI・設定分離、自動テストスクリプト（.tests/）の充実度が高い。
- そのままコピーすべきでない点: 命名エンジン規模の抽象化を小規模MODにそのまま持ち込むと過剰設計になる。パッチ分離と二段初期化のエッセンスだけ採用するのが現実的。
