# ローカライズ・設定ファイル・アイコン規約と監査結果

`reference_repo/mods/AllEditor/` のメタデータ・設定・翻訳・アイコンの仕様と、コード突き合わせ監査結果です。

---

## 1. MOD メタデータ（`mod.json`）

```json
{
  "RepoUrl": "https://github.com/arurion/WorldBoxMods",
  "author": "arurion",
  "description": "Edit every parameter: units, subspecies, kingdoms, cities, cultures, religions, clans, languages and world laws.",
  "name": "AllEditor",
  "version": "0.1.0",
  "iconPath": "GameResources/ui/icons/alleditor.png"
}
```

### アイコン読み込みとフォールバック（`Main.cs` `EditorIcon.Get()`）
1. まず `SpriteTextureLoader.getSprite("ui/icons/alleditor")` を試す（`GameResources/ui/icons/alleditor.png` が NeoModLoader 経由で解決される前提）。
2. 取得できない・例外が出た場合は `SpriteTextureLoader.getSprite("ui/Icons/iconColorCustomization")` にフォールバック。
3. ウィンドウ自体の `WindowAsset.icon_path` は `"alleditor"` を設定（`Main.cs`）。
   - ※ WorldBox のパスは大文字小文字（`ui/icons/` vs `ui/Icons/`）が混在するため、新規本体アイコンを参照する際は必ず `Assembly-CSharp/` で実パスを確認する。

---

## 2. 設定ファイル（`default_config.json`）

```json
{
  "alleditor": [
    {
      "BoolVal": true,
      "Id": "force_edit",
      "Type": "SWITCH"
    }
  ]
}
```

### `force_edit` ON / OFF 挙動マトリクス（現状の実装）

| 機能 | `force_edit = true` | `force_edit = false` | 備考・課題 |
| --- | --- | --- | --- |
| `BaseUnlockableAsset.isAvailable()` | 強制 `true`（`unlock()` 実行中を除く） | 本体通り | `LockUnlock.cs` |
| プレミアム判定（`ReplacePremiumCheck`） | 強制 `true` | 本体の `Config.hasPremium` | `LockUnlock.cs:94-98` |
| 反対特性共存・`traits_to_remove` 抑止 | エディタクリック中・特性レイン中は迂回 | 本体通り | `Finalizer` 修正必要（BUG-03） |
| 計画タブ・選択ユニットボタン・亜種フィルタ解除 | 有効 | 本体通り | `LockUnlock.cs` |
| `Actor.canEditEquipment()` | 常に編集可 | **⚠️ 不整合あり** | `LockUnlock.cs:868` は `Force()` でゲートしているが、`UnitPages.cs:1836` がアイテム所持時に常時 `true` にしてしまう（BUG-09） |
| `Actor.canUseItems()` | 所持アイテムがあれば `true` | 所持アイテムがあれば `true` | `UnitPages.cs:1817`（`force_edit` 非依存） |
| 独自パネル編集・ダブルクリック直接編集 | 有効 | 有効 | `NativeDirect` / `UnitPages` / `MetaPages` |
| メタ削除防止・同盟解散防止・所属ロック | フラグ設定済みなら有効 | フラグ設定済みなら有効 | セーブデータ側フラグに従う |

> **設計原則**: 新規のロック解除パッチを追加する際は、必ず `LockUnlock.Force()` でゲートすべきか、それとも `force_edit = false` でも残すべき救済挙動なのかをこの表に追記してください。

---

## 3. ローカライズ仕組みと監査結果

### 呼び出し経路
- `Main.cs`: `Loc.Get(string key, string fallback)`（`LM.Has(key)` → `LM.Get(key)`、未登録またはキー一致時は `fallback` を返す）。
- `UnitPages.cs:41`: `L(string key, string fallback)` が内部で **`"alleditor_unit_" + key`** を組み立てて `Loc.Get` を呼ぶ。
- `MetaPages.cs:59`: `L(string key, string fallback)` はプレフィックスを付けず、そのまま `Loc.Get(key, fallback)` を呼ぶ。

### 自動監査結果（`Locales/en.json` & `Locales/ja.json` — コミット `30434b2` 時点）

- **`en.json` キー数**: **267**（`c8a141e` で 3 件、`30434b2` で `alleditor_unit_chromosome_size` を追加）
- **`ja.json` キー数**: **267**
- **言語間パリティ**: 完全一致（片側のみのキーは **0 件**）
- **`UnitPages.cs` / `MetaPages.cs` からの欠落キー**: **0 件**（BUG-11 解消済み）

#### `ef378f8` で追加・解消されたキー（5 件）

| 追加キー | 参照箇所 | 用途 |
| --- | --- | --- |
| `alleditor_category_keep_alive_template` | `MetaPages.cs` | 削除防止・名前テンプレート |
| `alleditor_category_alliance_keep` | `MetaPages.cs` | 解散防止・強制同盟タイプ |
| `alleditor_category_keep_alive` | `MetaPages.cs` | 削除防止 |
| `alleditor_unit_other` | `UnitPages.cs` (`L("other", ...)`) | その他（性別・好物・頭・表現型等） |
| `alleditor_meta_show_more` | `MetaPages.cs` | さらに表示（他 {0} 件） |

#### コードからの直接参照がないキー（NML 予約キー / 将来用）
以下は C# 側からの `Loc.Get` / `L()` 直接参照には現れませんが、NeoModLoader の設定 UI や MOD 一覧表示で自動参照される予約キーが含まれます。**削除前に NML 仕様を確認すること**。

- `force_edit`, `force_edit Description`（`default_config.json` の設定スイッチ用）
- `alleditor`, `alleditor_description`, `alleditor_info`, `alleditor_edit_description`
- `alleditor_category_basic`（`MetaPages.cs:1037` のカテゴリ変更で現在未使用になった可能性が高い）

---

## 4. 新規キー追加時のチェックリスト

1. `UnitPages.cs` で `L("foo", "...")` を書いたら、JSON には **`"alleditor_unit_foo"`** と書く。
2. `MetaPages.cs` で `L("alleditor_foo", "...")` を書いたら、JSON には **`"alleditor_foo"`** と書く。
3. **`Locales/en.json` と `Locales/ja.json` の両方**に必ず同じキーを追加する。
4. 日本語フォールバック文字列に依存せず、必ず両言語 JSON を更新する（英語環境での文字化け・日本語混入防止）。
