# 07. アルゴリズム解析と細かいUIバグ（遺伝子メニューのフォーカス固着原因）

## 1. 遺伝子メニューでカーソルがフォーカス後に戻らない原因と修正

### 01 最有力: showTooltip() と clickAnimation() の Tween 競合 & _default_scale 未同期（本家 + AllEditor）
- 根拠: `AugmentationButton.cs:87-93,125-142 / TipButton.cs:41-48,77-84,131-142 / OfficialUi.cs:351-358`
- 機構: AugmentationButton.initTooltip() は setHoverAction(showTooltip) を pAddAnimation=true（既定）で呼ぶため、ホバー時に showTooltip() と clickAnimation() の両方が連続実行される。showTooltip() が localScale=1 → transform.DOKill() → transform.DOScale(0.8f, 0.1f) を開始した直後、clickAnimation() が localScale=_default_scale*1.1f へ飛ばし、_scale_anim.Kill()（直前の 0.8f Tween は未保持なので消えない）のあと DOScale(_default_scale, 0.1f) を同時実行する。さらに AllEditor の OfficialUi.CreateAugmentationButton() は Instantiate()（ここで TipButton.Awake() が元スケールを _default_scale に記録）の後に localScale=Vector3.one だけ上書きし、tip.setDefaultScale(Vector3.one) を呼ばない（本家 LocusElement.cs:155 は呼んでいる）。OnHoverOut 側にはスケール復帰処理がない。
- 修正: Instantiate 後に tip.setDefaultScale(Vector3.one) を呼ぶ。さらに GeneButton のホバー縮拡の競合を避けるには、tip.setHoverAction(btn.showTooltip, pAddAnimation: false) として clickAnimation を外すか、OnPointerExit / OnDisable で transform.DOKill() して localScale = Vector3.one に戻す。

```csharp
// OfficialUi.CreateAugmentationButton (修正案)
button.transform.localScale = Vector3.one;
if (tip != null) {
    tip.setDefaultScale(Vector3.one);
    tip.showOnClick = false;
    tip.clickAction = null;
    // 競合する clickAnimation を外す（または OnPointerExit で復帰）
    tip.setHoverAction(button.showTooltip, false);
}
```

### 02 有力: 公式 Button の Navigation.Automatic / Transition が未解除（Selected 残留）（AllEditor）
- 根拠: `NativeInject.cs:1529,1547-1573 / OfficialUi.cs:341-378`
- 機構: AllEditor/Code/ 全体で navigation や EventSystem.current.SetSelectedGameObject(null) を呼ぶ箇所が 0 件。外側の tile.Button（NativeInject.cs:1529）だけは transition = None だが、内側の official.Button（GeneButton 等）はプレハブの Navigation / Transition をそのまま引き継ぐため、一度フォーカス・クリックすると EventSystem.currentSelectedGameObject に残り続け、見た目上「フォーカス状態」から抜けないことがある。
- 修正: CreateAugmentationButton() 内で official.Button の navigation を Mode.None に設定し、必要なら transition = Selectable.Transition.None に揃える。クリック直後または Rebuild() 前に currentSelectedGameObject が破棄対象配下なら SetSelectedGameObject(null) で明示解除する。

```csharp
var btn = button.button ?? button.GetComponent<Button>();
if (btn != null) {
    btn.navigation = new Navigation { mode = Navigation.Mode.None };
    btn.transition = Selectable.Transition.None;
}
```

### 03 確定: official != null で TooltipHover 不付与 + TipButton に OnDisable なし + Rebuild で未非表示（AllEditor + 本家）
- 根拠: `NativeInject.cs:768-796,1684 / TipButton.cs:144-158 / UnitPages.cs:2000,2081`
- 機構: NativeInject.CreateTile() は if (official == null) のときだけ OnDisable() で Tooltip.hideTooltip() を呼ぶ TooltipHover を付ける。遺伝子タイルは official != null なので TipButton が担当するが、TipButton.cs には OnDisable() が無く OnDestroy() でも _scale_anim.Kill() のみ。UnitPages.BuildGenes() が座や候補のクリック直後に w.Rebuild() を呼ぶと、NativeInject.Rebuild() は Tooltip.hideTooltipNow() を呼ばず child.SetParent(null); Destroy(child.gameObject); を実行する。Unity は破棄時に PointerExit を送らないため、ツールチップと _last_object（破棄済み参照）が残留する。
- 修正: NativeInject.Rebuild() の子破棄ループ前に Tooltip.hideTooltipNow() を呼ぶ。加えて official タイルにも最小の OnDisable ガード（ホバー中なら hideTooltip + scale 復帰）を足す。

### 04 本家側: GeneEditor.Update() の null 未チェック & empty 遺伝子不在（本家）
- 根拠: `GeneEditor.cs:124-139,233-251 / LockUnlock.cs:1306-1375`
- 機構: 本家 GeneEditor.loadGeneButtons() は item.is_empty を辞書 _dictionary_gene_buttons から除外するにもかかわらず、Update() は currentGeneAssetButton.transform.position を null チェック無しで毎フレーム参照するため、空座を選ぶと毎フレーム NRE になり選択枠更新が壊れる。AllEditor は LockUnlockGeneEditorUpdateGuardPatch で回避済み。
- 修正: AllEditor の既存ガードパッチは有効。本家 GeneEditor を直接触る他MODでも必ず getCurrentGeneAssetButton() の null ガードを入れる。

## 2. その他の細かいUIバグ

| 対象 | 問題 | 根拠 | 修正 |
|---|---|---|---|
| AllEditor | 外側 tile.Button と内側 official.Button への二重リスナー登録 — AddToggleTile() / CreateTile() の双方で、外枠 Button と内側 official.Button の両方に同じ toggle / onClick を登録している。通常は内側が raycast を吸うが、配置ズレや透過状態の変化で二重発火するリスクがある（トグルの場合は2回反転して無反応に見える）。 | `NativeInject.cs:1498-1502, 1565-1572` | official != null の場合は内側 official.Button のみに登録し、外側 tile.Button.interactable = false（または raycastTarget = false）にする。 |
| 本家 | Tooltip.show() の中クリック判定ミス（Button(1) 重複） — Input.GetMouseButton(0) || Input.GetMouseButton(1) || Input.GetMouseButton(1) と記述されており、中クリック（2）のドラッグ中にツールチップ表示を抑制できていない。 | `Tooltip.cs:176` | 本家不具合として認識し、中ドラッグ操作を伴うカスタムUIでは独自に Tooltip.hideTooltipNow() を呼ぶ。 |
| 本家 | Tooltip.getDirection() 非タッチ時の上下フリップが死んでいる — tooltipDirection = ((!flag2) ? (tooltipDirection | TooltipDirection.Down) : (tooltipDirection | TooltipDirection.Down)); と両分岐が Down になっているため、画面上端でも非タッチ時は上に反転しない。 | `Tooltip.cs:438` | 画面上端に近い自作要素のツールチップ位置ズレは本家由来の仕様として扱うか、必要なら Harmony で補正する。 |
| AllEditor | 「最後の染色体を削除」後に選択インデックスが残る — sub.nucleus.chromosomes.RemoveAt(...) 後に _geneChromIndex / _geneLocusIndex を -1 に戻さない。描画時は >= Count ガード（:2030）で落ちないが、直後に「染色体を追加」すると以前の選択座が勝手に復活する。 | `UnitPages.cs:2020-2025` | 最後の染色体を削除したときに _geneChromIndex >= Count なら _geneChromIndex = -1; _geneLocusIndex = -1; にリセットする。 |
| AllEditor | 空虚座へ変換しても裏の genes[locus] が残る — SetLocusType(Empty) は _loci_empty へ追加するだけで chrom.genes[locus] を "empty" にクリアしない。後で通常座へ戻すと、以前入っていた遺伝子がサイレントに復活する。また SetLocusTypeRaw は AccessTools.Field を毎回検索している（ChromosomeColumnsField はキャッシュ済みなのに不統一）。 | `UnitPages.cs:2115-2147` | 空虚座変換時に意図どおりクリアするかUI注記を明示する。_loci_amplifiers / _loci_empty の FieldInfo は static readonly でキャッシュする。 |
| AllEditor | StatPatch Postfix の空 catch による例外黙殺 — 並行ジョブ対策として空 catch (Exception) で全例外を握り潰しているため、統計キー不正やアセット未登録が起きてもログに出ず原因追跡が困難。 | `StatPatch.cs:221-224, 237-240` | 少なくとも初回・一定回数制限付きで Debug.LogWarning を出す（またはデバッグフラグ時のみ出力）。 |

## 3. アルゴリズム解析とバグ・設計差

| 領域 | 種別 | 項目 | 根拠 | 要旨 | 含意 |
|---|---|---|---|---|---|
| Chromosome (本家) | 重大な挙動差 | combineBonusesForSides() が累積 pBaseStatsMain 全体を半減する | `Chromosome.cs:426-446` | is_bonus_male / is_bonus_female 座が isNextToBad のとき、その座に隣接する4座のボーナスだけでなく、同じ染色体でそれまでに合算された pBaseStatsMain 全体を 0.5 倍（整数は Floor）してしまう。 | 遺伝子の並び順（前の座か後の座か）で最終ステータスが変わる。AllEditor のプレビューや最適化アルゴリズムを自作する際は本家どおりの走査順を再現する必要がある。 |
| Chromosome (本家) | 仕様 quirks | getBonusesFromGene() のフル相乗2倍化と bad 相殺 | `Chromosome.cs:457-497` | isNextToBad のときはフル相乗が取り消され getHalfStats() / getHalfStatsMeta() のみ加算。非 bad かつ hasFullSynergy && !synergy_sides_always のときは base_stats と base_stats_meta を 2 回 merge（×2）。 | 増幅座（synergy_sides_always）自体は2倍にならないが、周囲4方向の強制接続を成立させるために機能する。 |
| Chromosome (本家) | 仕様 quirks | 増幅座 / 常時相乗遺伝子どうしは互いに接続しない | `Chromosome.cs:1040-1043` | hasSynergyConnection() 内の if (!flag2 & flag & flag3) return false; により、両方とも増幅座または synergy_sides_always の場合は（どちらかが is_bad でない限り）接続が拒否される。 | 増幅座を2つ隣接させても相乗チェーンは増えない。配置エディタや自動最適化ツールはこの制約を前提に設計する。 |
| Chromosome (本家) | デッドコード | canBeConnectedTo() は常に false を返すスタブ | `Chromosome.cs:891-904` | if (!geneAt.is_empty) { _ = geneAt2.is_empty; } return false; と書かれており、常に false。接続判定には必ず hasSynergyConnection() 系を使うこと。 | メソッド名から流用すると完全に無力化される。 |
| Chromosome (本家) | データ破損リスク | load() で未登録 MOD 遺伝子をスキップすると座番号がずれる | `Chromosome.cs:260-273` | AssetManager.gene_library.get(item) が null だと genes.Add() を飛ばす一方、_loci_amplifiers / _loci_empty は元のインデックスのまま AddRange するため、削除した MOD 遺伝子の後ろの座種別がすべてズレる。 | カスタム遺伝子 MOD を外したセーブでは empty へ置換する保護パッチがないと配置が壊れる。 |
| Chromosome (本家) | クラッシュ | mutateRandomGene() は全座特殊座だと空プールで GetRandom() | `Chromosome.cs:775-789` | 通常座だけを listPool に集め、Count == 0 チェック無しで listPool.GetRandom() を呼ぶ。AllEditor 等で全座を増幅座・空虚座にできる環境では突然変異時にクラッシュする。 | 突然変異の可能性がある種では通常座を最低1つ残すか、Prefix で listPool 相当が空ならスキップする。 |
| Chromosome (本家) | クラッシュ | getNotConnectedText() の Length 0 例外 | `Chromosome.cs:718-731` | 剰余計算 (pTime + pChar * 100) * 8.0 % fullNucleobaseName.Length を実行。空文字（"\0" 等）が返るとゼロ除算 / IndexOutOfRangeException になる。 | AllEditor の RenderGuard（NucleobaseNameGuardPatch / GeneTooltipGuardPatch）がこの事故を防いでいる。 |
| Chromosome (本家) | 固定制約 | 格子幅は 6 列固定・isForcedSynergyAt は null 非安全 | `Chromosome.cs:127-138, 733-743` | getIndexFrom は pX + pY * 6、getXYFromIndex は % 6 / / 6 がハードコード。isForcedSynergyAt は getGeneAt(pX, pY).synergy_sides_always を null チェック無しで読む。 | AllEditor の ResizeChromosome() が 6 刻み（6〜60）に丸め、SyncChromosomeColumns() で _columns = genes.Count / 6 に同期しているのはこのため。 |
| StatPatch (AllEditor) | 数式差 | 2パス適用と本家 checkMultipliers() との複利差 | `StatPatch.cs:61-136` | pass 0 で乗算デルタ（actor.stats[target] += actor.stats[target] * v）、pass 1 で加算デルタを適用し辞書順の不定性を排除。ただし本家加算乗算 T*(1+m) に対し Postfix は複利 T*(1+m)*(1+d) になる。 | 逆算（SetActorStat）は Postfix 後の値を前提に整合する設計。Subspecies 側は base_stats → clamp(>=1f) → _cached_metabolic_rate → calculateAgeRelatedStats() → base_stats_meta の順を守り、年齢派生値の上書き消失を防いでいる。 |
| UnitPages (AllEditor) | 最適化設計 | GenesChanged() は本家 genesChangedEvent() を回避 | `UnitPages.cs:2256-2262` | 本家の genesChangedEvent() は所属ユニット全回復＋混乱を走らせて重いため、AllEditor は sub.nucleus.setDirty(); sub.forceRecalcBaseStats(); のみを呼ぶ。 | 編集レスポンスは快適だが、eventGMO()・実績チェック・一部の再構築副作用は発火しない。必要なら手動で呼ぶ。 |
| LockUnlock (AllEditor) | 安全設計 | 参照カウント + Harmony Finalizer による共有アセット退避復元 | `LockUnlock.cs:1123-1175` | ActorTrait は全個体共有シングルトンのため、相反特性バイパスや traits_to_remove 無効化を EditorClickDepth > 0 中だけ有効にし、再入カウント付き・例外時も走る Finalizer で復元する。 | AssetManager 配下の共有オブジェクトを一時的に書き換える MOD にそのまま応用できる優良パターン。 |
