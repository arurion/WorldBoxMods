# 45. 永続データ・多言語化・MOD 間連携・診断/最適化ガイド

本仕様書は `BaseSystemData` / `SaveManager` / `NeoModLoader` の実ソースに基づく、安全なデータ保存・国際化・他 MOD 共存・パフォーマンス設計の実践ガイドである。

---

## 1. 永続データ保存の 3 階層選択基準

| 保存スコープ | 推奨機構 | 特徴・注意点 |
|---|---|---|
| 個体 / 都市 / 王国 / 亜種 / 装備単位 | `BaseSystemData.custom_data_*` | セーブ（`SavedMap` v17）に自動同梱。空コンテナは `save()` 時に自動 `Dispose` & `null` 化 |
| 複雑な構造体（JSON 化したい場合） | `NeoModLoader.General.Game.extensions.DataExtension` | `TryGet<TCustomData>` / `Set<TCustomData>`（内部は `custom_data_string` + `Newtonsoft.Json`） |
| ワールド全体データ | `SaveManager.currentSavePath` 配下のサイドカー JSON | `saveWorldToDirectory` / `loadWorld` にフックして読み書き |
| MOD グローバル設定 | `ModConfig`（`BasicMod.GetConfig()`） | ワールドを跨ぐ設定。`Save()` で永続化 |

### `BaseSystemData` 実 API（仕様書 `39` 参照）

- コンテナ: `custom_data_int`, `custom_data_long`, `custom_data_float`, `custom_data_bool`, `custom_data_string`, `custom_data_flags`
- 読取: `data.get(pKey, out int/long/float/bool/string pResult, pDefault = ...)`
- 書込: `data.set(pKey, pValue)` / `data.change(pKey, pDelta, pMin, pMax)`
- 削除: `removeInt` / `removeLong` / `removeFloat` / `removeString` / `removeBool`
- フラグ: `addFlag(pID)` / `hasFlag(pID)` / `removeFlag(pID)`
- **注意**: `cloneCustomDataFrom(target)` を使うと全カスタムデータが複製されるため、個体分裂や継承時に意図しない固有ロックフラグまでコピーされないようキー設計に注意。

---

## 2. 多言語対応（`NeoModLoader.General.LM`）

### 実シグネチャ

- `string LM.Get(string key)`
- `bool LM.Has(string key, string lang = "")`
- `void LM.Add(string language, string key, string value)`
- `void LM.AddToCurrentLocale(string key, string value)`
- `void LM.LoadLocale(string pLanguage, string pFilePath)` / `LoadLocale(string pLanguage, Stream pStream)`
- `void LM.LoadLocales(string pFilePath, char pSep = ',')` / `LoadLocales(Stream pStream, char pSep = ',')`
- `void LM.ApplyLocale(string language, bool pUpdateTexts = true)`

### 推奨手順

1. `Locales/ja.json`, `Locales/en.json` 等を MOD ディレクトリへ配置（`BasicMod.GetLocaleFilesDirectory(ModDeclare)`）。
2. 未登録キーはゲーム側で **`"LOC_ER"`**（`LocalizedTextManager.MISSING_LOCALE`）として表示されるため、起動テスト時に検索確認する。
3. 動的登録のみ行う場合は `LM.Add("ja", key, val)` + `LM.Add("en", key, val)` → `LM.ApplyLocale()` を呼ぶ。

---

## 3. 他 MOD との共存・連携（`WorldBoxMod`）

- ロード済み MOD 一覧: `WorldBoxMod.LoadedMods`（`public static List<IMod>`）
- 特定 MOD の存在確認: `WorldBoxMod.TryGetLoadedMod(ModDeclare pModDeclare, out IMod pLoadedMod)`
- **ID / キー衝突防止チェックリスト**:
  - アセット ID（特性/装備/呪文/建物/神の力/ウィンドウ/タブ）に MOD 固有プレフィックスを付ける。
  - `custom_data_*` キー・フラグ名にも固有プレフィックスを付ける。
  - `Harmony` インスタンス ID は一意の逆ドメイン形式にする。
  - `Locales` キーにも固有プレフィックスを付ける。

---

## 4. 診断・安全ガード・パフォーマンス最適化

### 4.1 必須の安全ガード

1. **参照生存チェック**: `isRekt()` / `isAlive()` を必ず確認する（ウィンドウ表示中は破棄キューが遅延実行されるため）。
2. **装備・アイテム整合性**: ロード直後に `ItemManager.diagnostic()` が都市倉庫とユニット装備の二重所属をエラー出力する。アイテム移動時は `clearUnit()` / `clearCity()` や `takeAwayItem()` を経由すること。
3. **空集合ガード**: `Alliance.getRandomUnit()` など空リストに対して `.GetRandom()` を呼ぶ本体メソッドへ介入する際は件数チェックを入れる。
4. **ログ出力**: `BasicMod.LogInfo` / `LogWarning` / `LogError` を使う（無制限な毎フレームログはフレームレート低下の原因になる）。

### 4.2 GC 削減・プール活用

- 高頻度ループ（`MapBox.updateSimulation` / `Actor.updateStats` / `City.update`）では `new List<T>()` の毎フレーム確保を避け、本体提供の **`using ListPool<T> list = new ListPool<T>();`** または **`UnsafeCollectionPool<TDict, TKVP>.Get()` / `Release()`** を使用する。
- 全生存ユニット走査には `World.world.units` 全体ではなく **`World.world.units.units_only_alive`** を優先する。
- 大量更新を伴う処理は `pElapsed` タイマーやフレーム分散（数ティックに 1 回）で間引きする。

### 4.3 開発初期チェックリスト（`BasicMod<T>`）

- [ ] `mod.json` の GUID・バージョン・依存定義確認
- [ ] `Config.preload_windows = true`（既存 Prefab を複製・改造する場合）
- [ ] `Harmony` パッチ適用・例外キャッチ
- [ ] アセット追加＋必要ライブラリの `linkAssets()`
- [ ] ロケール登録・`LOC_ER` ゼロ確認
- [ ] セーブ → 再読込で `custom_data_*` / 装備 / 役職 / 特性が崩れないことの確認
- [ ] `ItemManager.diagnostic()` / コンソールに赤エラーが出ないことの確認
