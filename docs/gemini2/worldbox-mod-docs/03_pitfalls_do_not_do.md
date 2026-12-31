# 03. そのままやってはいけないこと（14の地雷・アンチパターン）

本体コード（Assembly-CSharp）および既存MOD（AllEditor / PowerBox / SandboxScrollFix / ModExample / ChineseName）の実読に基づく注意点一覧。

## 01. [クラッシュ・例外] TooltipData インスタンスを使い回す
- 根拠ソース: `Tooltip.cs:713 / AllEditor OfficialUi.cs`
- 現象: 1回目のホバーは正常だが、2回目以降が空表示になり、showGene 等で NullReferenceException が発生する。
- 原因: Tooltip.hide() が data?.Dispose() を呼び、中の gene / trait / actor / locus / CustomDataContainer をすべて null 化・プール返却するため。
- 回避策: hoverAction のラムダ内で毎回 new TooltipData { ... } を生成して渡す。

NG 例:
```csharp
var data = new TooltipData { gene = g };
tip.setHoverAction(() => Tooltip.show(this, "gene", data));
```

OK 例:
```csharp
tip.setHoverAction(() => Tooltip.show(this, "gene", new TooltipData { gene = g }));
```

## 02. [副作用・波及] Config.hasPremium をグローバルに true へ書き換える
- 根拠ソース: `AllEditor LockUnlock.cs / AugmentationsEditor.cs`
- 現象: UI編集ロック解除のつもりでも、神パワー・広告タイマー・マップ生成テンプレート・呪いの世界の実績判定まで全系統に波及する。
- 原因: Config.hasPremium は UI 以外でもゲーム中の至るところで参照されているグローバルフラグだから。
- 回避策: Harmony Transpiler で対象クリック経路の get_hasPremium 呼び出しだけを差し替え、置換件数 0 件時は LogError を出す。

## 03. [静かに壊れる] PowerButton の GameObject 名に "Button" を含める
- 根拠ソース: `PowerButton.cs`
- 現象: Active タイプのカスタムボタンだけアイコンと背景が勝手に暗い灰色になる。
- 原因: PowerButton.OnEnable() に gameObject.name.Contains("Button") で色を (0.5, 0.5, 0.5, 1) に落とす分岐がハードコードされているため。
- 回避策: PowerButton（特に Active）の GameObject 名（＝godPower.id）には "Button" を含めない。

## 04. [静かに壊れる] KeyValueField のイベントを初回生成時に1回だけ代入する
- 根拠ソース: `KeyValueField.cs`
- 現象: ウィンドウを閉じて開き直すと、ホバーツールチップやクリック処理が一切発火しなくなる。
- 原因: KeyValueField.OnDisable() が on_hover_value / on_hover_value_out / on_click_value を毎回 null クリアするため。
- 回避策: OnEnable() または毎回の行バインドでイベントを張り直す。

## 05. [クラッシュ・例外] Harmony.PatchAll() で全パッチを一括適用する
- 根拠ソース: `AllEditor Main.cs / ChineseName ModClass.cs`
- 現象: ゲーム更新で1つのメソッド名が変わった瞬間、他の無関係なパッチまで全滅する。
- 原因: PatchAll() は途中で例外を投げると後続のパッチ適用処理を中断してしまう。
- 回避策: パッチクラスごとにループし、try/catch 内で harmony.CreateClassProcessor(type).Patch() を実行する。

## 06. [クラッシュ・例外] GeneEditor や空遺伝子のツールチップ例外を放置する
- 根拠ソース: `GeneEditor.cs / NucleobaseHelper.cs / AllEditor RenderGuard.cs`
- 現象: 空遺伝子や特殊座位を触ると GeneEditor.Update() の NRE、または NucleobaseHelper.getFullNucleobaseName('\0') 由来の ArgumentOutOfRangeException で落ちる。
- 原因: getCurrentGeneAssetButton() 無チェック参照と、show_genepool_nucleobases=false の遺伝子で genetic_code_* が '\0' のまま残る仕様による。
- 回避策: null ガード・locus_index 範囲検証・NucleobaseHelper での異常文字フォールバックを常時入れておく。

## 07. [クラッシュ・例外] 非アクティブUI上のコンポーネントの Awake() 完了を仮定する
- 根拠ソース: `SandboxScrollFix Main.cs (Sandbox.UI.ForcedGeneInput)`
- 現象: 別タブを一度も開かずに操作すると、そのタブ内の static 参照が null のままで NRE になる。
- 原因: Unity は非アクティブな GameObject に付いたコンポーネントの Awake() を、初めてアクティブになるまで遅延するため。
- 回避策: タブをまたいで参照されるコンポーネントは遅延初期化（未初期化なら明示的に Init()）か、Awake 依存を排除する。

## 08. [設計アンチパターン] content.transform.DetachChildren() で中身を張り替える
- 根拠ソース: `PowerBox EditResourcesWindow.cs`
- 現象: ウィンドウを開くたびに Unity オブジェクトがシーンに残り続け、メモリリークと処理落ちを起こす。
- 原因: DetachChildren() は親子関係を外すだけで Destroy() やプール返却をしないため。
- 回避策: ObjectPoolGenericMono<T> を再利用するか、確実に Destroy() して管理する。

## 09. [設計アンチパターン] Update() の固定フレーム待ちで他MODとの干渉を避ける
- 根拠ソース: `PowerBox PowerBox.cs (_lateInitCounter++ == 120)`
- 現象: フレームレートやPCスペック・ロード順によって初期化タイミングがずれたり位置が崩れる。
- 原因: 120フレーム待機というマジックナンバーで他MOD（CollectionMod）のボタン生成を待っているため。
- 回避策: PostInit() や対象ウィンドウの Start / OnEnable / Harmony Postfix、LayoutGroup による相対配置で解決する。

## 10. [設計アンチパターン] GameObject.Find() で他画面のPrefabを拾ってくる
- 根拠ソース: `PowerBox EditResourcesWindow.cs`
- 現象: 対象オブジェクトが非アクティブだったり名前変更された瞬間に null になり、ウィンドウ構築が失敗する。
- 原因: GameObject.Find("NameInputElement") はアクティブなシーン全体から文字列一致で探す脆弱なAPI。
- 回避策: Resources.Load<T>() や NML の ResourcesFinder / Prefab ライブラリ、明確なコンポーネント参照から取得する。

## 11. [静かに壊れる] WindowMetaTabButtonsContainer へ Awake 後にタブを素追加する
- 根拠ソース: `WindowMetaTabButtonsContainer.cs / AllEditor TabLayoutFix.cs`
- 現象: タブ切替時に非表示にならない・11個目のタブがウィンドウ枠の下へはみ出す。
- 原因: Awake() の init() が1回きりで _tabs を確定させ、公式コンテナも高さ225・セル22×22（10件上限付近）の固定レイアウトなため。
- 回避策: タブ登録時に _tabs と container の整合を取り、件数増加時はセル高さを有効件数へ合わせる。

## 12. [静かに壊れる] ObjectPoolGenericMono を非アクティブ解放 / 境界未確認で getFirstActive()
- 根拠ソース: `ObjectPoolGenericMono.cs`
- 現象: 再表示したときに並び順が狂う、または 0 件時に IndexOutOfRangeException で落ちる。
- 原因: release() は activeInHierarchy が true のときだけ SetAsLastSibling() を実行し（非アクティブ解放ではスキップ）、getFirstActive() は _elements_total[0] を無検査で返すため。
- 回避策: 要素数を確認してから取得し、並び順が重要なプールは表示中に再配置するか SetSiblingIndex する。

## 13. [副作用・波及] BaseUnlockableAsset.isAvailable() や反対特性解除を常時ONにする
- 根拠ソース: `AllEditor LockUnlock.cs / BaseUnlockableAsset.cs`
- 現象: unlock() が早期 return して正規の解禁進捗が保存されなくなる。さらに反対特性解除が自律シミュレーションまで壊す。
- 原因: UI判定とシミュレーション判定が同じメソッド（isAvailable / hasOppositeTraits / canAddTrait）を共用しているため。
- 回避策: EditorClickDepth / SuppressAvailableDepth のような深度カウンタを Prefix/Finalizer で立て、エディタ操作中・非unlock中だけに限定する。

## 14. [静かに壊れる] ScrollableButton 付け忘れ / MonoBehaviour.Update() への [Hotfixable] / has_locales=false 装備
- 根拠ソース: `PowerButton.cs / ScrollableButton.cs / ModExample / LockUnlock.cs`
- 現象: ホイールが詰まる / ホットリロードが効かない / 隠し装備ホバーで ArgumentNullException。
- 原因: OnScroll は drag_power_bar=false で親へ転送せず、NMLホットフィックスは Unity 呼び出し非対応。has_locales=false 装備は getLocaleID() が null。
- 回避策: スクロール内ボタンには ScrollableButton を付与し、ホットリロード処理は別メソッドへ分離、ロケールIDは null フォールバックを入れる。
