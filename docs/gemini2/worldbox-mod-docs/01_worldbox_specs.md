# 01. WorldBox 詳細仕様（NML / 染色体・DNA / データ / 言語）

対象: WorldBox PC/Steam版 + NeoModLoader (NML)

## NML ライフサイクルと Harmony 適用・互換ルール

NeoModLoader（259ファイル）の実際のローダー挙動と、WorldBox 0.50 / 0.51 でのパッチ設計の標準パターンです。

### BasicMod<T> / IStagedLoad / IReloadable
- 関連シンボル: `NeoModLoader.api/BasicMod.cs`

BasicMod<T>.OnLoad() は ModConfig の MergeWith() を完了してから OnModLoad() を呼び、続けて ModFeatureManager.InstantiateFeatures() を実行します。その後 SmoothLoader 経由で全MODの Init() → PostInit() が順に呼ばれます。IReloadable 実装時はリロードボタン押下で OnModLoad() ではなく Reload() が呼ばれます。

```csharp
public class Main : BasicMod<Main>
{
    protected override void OnModLoad()
    {
        var harmony = new Harmony(GetDeclaration().UID);
        foreach (var type in Assembly.GetExecutingAssembly().GetTypes())
        {
            if (type.GetCustomAttributes(typeof(HarmonyPatch), false).Length == 0) continue;
            try { harmony.CreateClassProcessor(type).Patch(); }
            catch (Exception e) { LogError("Patch failed " + type.Name + ": " + e); }
        }
    }
    public override void PostInit() { base.PostInit(); /* 後段初期化 */ }
}
```

### Transpiler の置換0件検出
- 関連シンボル: `AllEditor LockUnlock.cs · ReplacePremiumCheck`

ゲーム更新で Config.hasPremium がフィールド化や別ヘルパー化された場合、Transpiler が静かに 0 件置換で通るとロック解除が無言で死にます。arurion の LockUnlock は instructions を List に実体化して置換件数を数え、0件なら LogError を出します。

### MonoBehaviour メソッドへの [Hotfixable] 禁止
- 関連シンボル: `ModExample · ExampleAutoLayoutWindow.cs`

[Hotfixable] は Unity が直接呼ぶ Awake / Start / Update 等には適用されません。ホットリロードさせたいロジックは Update() から別の update() メソッドへ委譲します。

### タブ管理の NML パッチ前提
- 関連シンボル: `NeoModLoader.General.UI.Tab/TabManager.cs`

NML 自身は PowerTabController.getNext / getPrev を Harmony Prefix で置き換え、tab_count_each_line=14、default_tab_width=43f、default_tab_height=18f、shrink_coef=0.79f で下部タブを自動縮小しています。TabManager._checkNewTabs() は initialized_successfully 後に 1秒間隔で監視します。

## Chromosome / GeneLibrary / DNA 相乗計算の内部仕様

WorldBox 0.50 (Monolith) の目玉機能である遺伝子系は、固定列幅・特殊座位・DNA文字初期化のルールが厳密に組み込まれています。

### 格子座標は横 6 列固定
- 関連シンボル: `Chromosome.cs:738 getXYFromIndex / _columns`

getXYFromIndex(pIndex) は (pIndex % 6, pIndex / 6) を返し、コンストラクタでは _columns = amount_loci / 6 です。公式の座数は 12 / 18 / 24 / 30（2〜5行）であり、6の倍数以外を入れると座標と行数が破綻します。AllEditor では 6〜60 座（6刻み）で load / cloneFrom をパッチして整合を取っています。

```csharp
public (int, int) getXYFromIndex(int pIndex)
{
    int x = pIndex % 6;
    int y = pIndex / 6;
    return (x, y);
}
```

### recalculate() の 4 系統 BaseStats と半減ルール
- 関連シンボル: `Chromosome.cs:390-480`

_dirty フラグが true の時だけ再計算し、_merged_base_stats / _merged_base_stats_meta / _merged_base_stats_male / _merged_base_stats_female を構築します。void 座はスキップ。bad 遺伝子の隣接 4 方向（isNextToBad）は強制的に full synergy を消し、整数値を Floor(value * 0.5f) で半減させます。

### 空・特殊遺伝子の "\0" クラッシュ機構
- 関連シンボル: `GeneLibrary.cs:367 / NucleobaseHelper.cs`

GeneLibrary.regenerateBasicDNACodesWithLifeSeed() は show_genepool_nucleobases == true の遺伝子にしか generateDNA() を呼びません。empty / bad / bonus_male / bonus_female / mutagenic 等は genetic_code_* が "\0" のまま残ります。そのまま Chromosome.getSynergyTooltipText() から NucleobaseHelper.getFullNucleobaseName("\0") を呼ぶと空ID→空文字となり例外（ArgumentOutOfRangeException）を起こします。

### セーブ・クローン時の構造
- 関連シンボル: `Chromosome.cs:260 load / 275 getDataForSave / 767 cloneFrom`

ChromosomeData は loci (List<string>), super_loci (List<int>), void_loci (List<int>), chromosome_type を保持します。load() は AssetManager.gene_library.get(item) が null だとスキップするため、MOD遺伝子が外れたセーブでは loci 長が縮んで後続インデックスがズレる点に注意が必要です。

## AssetManager・BaseUnlockableAsset・CustomData・SaveManager

永続データの保存先、アンロック判定の4メソッドの違い、そして他MODとの衝突を避けるためのルールです。

### BaseUnlockableAsset の 4 つの判定の違い
- 関連シンボル: `BaseUnlockableAsset.cs`

isUnlocked() はデバッグ全解放＋呪いの世界（world_law_cursed_world）を含めます。isAvailable() はさらに unlocked_with_achievement と !needs_to_be_explored を見ます。isUnlockedByPlayer() はデバッグ・呪いを除外した純粋なプレイヤー進捗です。unlock() は isAvailable() == true で早期 return します。

### CustomDataContainer<T> のプール寿命
- 関連シンボル: `CustomDataContainer.cs`

内部の Dictionary<string, TType> は UnsafeCollectionPool から取得されており、Dispose() されると Clear() → Release() → dict = null になります。TooltipData.Dispose() などから解放された後に参照すると即 NullReferenceException になります。

### internal メンバー（GameProgress.data 等）と $ テンプレート
- 関連シンボル: `UnlockAll Main.cs / AssetLibrary.list`

GameProgress.data は internal です。publicized アセンブリに依存しないなら BindingFlags.NonPublic リフレクションか AccessTools.FieldRefAccess を使います。また AssetLibrary.list 走査時は id.StartsWith("$") のテンプレートを必ず除外してください。

### エンティティ生存確認と SaveManager パス
- 関連シンボル: `NanoObject.isRekt() / SaveManager.cs`

Actor・Kingdom・City・Subspecies 等は null チェックだけでは足りず .isRekt() で破棄/死亡判定を行います。CustomData に書いた値（例: AllEditor の alleditor_stat_*）は MOD を外してもセーブに残るため、プレフィックス衝突を避けて命名します。

## LocalizedTextManager・NML WindowCreator・MultiTabWindow

日本語フォント・未翻訳定数・NMLのウィンドウ固定寸法など、UI実装で必ず参照する数値とパスです。

### フォント・未翻訳キー・言語切替追従
- 関連シンボル: `LocalizedTextManager.cs`

default_font は Fonts/Roboto-Bold、japanese_font は Fonts/MPLUSRounded1c-Medium、未翻訳は "LOC_ER"。動的生成した Text は LocalizedTextManager.current_font を指定し、言語切替に追従させるなら LocalizedText.autoField = true にして addTextField() へ登録します。

### WindowCreator.CreateEmptyWindow() の実測固定値
- 関連シンボル: `NeoModLoader.General/WindowCreator.cs`

Resources.Load<ScrollWindow>("windows/empty") を CanvasMain.instance.transformWindows 配下に生成し、Scroll View の sizeDelta を (232f, 270f)、localPosition を (0, -6)、Viewport の sizeDelta を (30f, 0f)、localPosition を (-131f, 135f) に固定します。

### TabManager の Hierarchy パス
- 関連シンボル: `NeoModLoader.General.UI.Tab/TabManager.cs`

タブボタン親は CanvasBottom/BottomElements/BottomElementsMover/TabsButtons、タブ中身親は CanvasBottom/BottomElements/BottomElementsMover/CanvasScrollView/Scroll View/Viewport/Content/Power Tabs。GridLayoutGroup の startCorner は LowerLeft に強制変更されます。
