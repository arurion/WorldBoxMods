# AllEditor 最新 HEAD (`b41074e`) への正確な組み込み手順

## 前提（絶対に守るルール）
- **`NativeInject.cs`・`WindowButtons.cs`・`EditorWindow.cs` の独自メニュー入口（編集タブ・鉛筆ボタン）は絶対に消さない**。
  - 生ステータス数値（`StatPatch`）・所持品（`inventory`）・装備個別修飾子・外交操作など、公式画面が存在しない項目は従来どおり独自メニューを使う。
- **「強制編集する」ボタンは別ページへ飛ばさず、今開いている公式画面の中で ON/OFF と強制編集を完結させる**。
- なお、`4f0a744`（HEAD に収録済）で以下は**既に対応済み**なので重複パッチを書かないこと：
  - 全 7 特性エディタの `edited_marker_augmentation` 停止（`scar_of_divinity` / `gmo` / `geb` / `ethno_sculpted` / `divine_encryption` / `divine_insight`）
  - `Subspecies.eventGMO()` の `gmo` 付与停止
  - `EquipmentEditor` / `ItemWindow` の `divine_rune` 自動付与停止（`AddModUnlessForce`）
  - `PlotsEditor` の `voices_in_my_head` 自動付与停止（`AddStatusUnlessForce`）
  - `NativeInject.Rebuild()` の `Tooltip.hideTooltipNow()`・`SetSelectedGameObject(null)`・同フレーム二重発火ガード
  - `OfficialUi.OfficialTileHoverGuard`

---

## 手順（5 ステップ）

### Step 1: `c52914d` から「公式遺伝子画面の直接編集」ファイルだけを取り出す
```bash
git checkout c52914d -- mods/AllEditor/Code/OfficialGeneForce.cs
```
> **注意**: `c52914d` の `NativeInject.cs` / `WindowButtons.cs` / `EditorWindow.cs` は **絶対に checkout しない**（独自メニュー入口を消したコミット部分のため）。

### Step 2: `ForceEditState.cs` と `GeneHoverFocusFix.cs` を追加
- `/docs/patches/ForceEditState.cs` → `mods/AllEditor/Code/ForceEditState.cs`
- `/docs/patches/GeneHoverFocusFix.cs` → `mods/AllEditor/Code/GeneHoverFocusFix.cs`

### Step 3: `OfficialGeneForce.cs` のゲートを画面スコープ別へ切り替える
`OfficialGeneForce.cs` 内の `LockUnlock.Force()` 呼び出しを以下に置換：
```csharp
ForceEditState.IsOn(ForceScope.SubspeciesGenes)
```
（また `EnsureEmptyButton` の `button.load(empty)` の直後に `GeneHoverFocusFix.ApplyToButton(button, button.showTooltip, Vector3.one);` を呼ぶと空ボタンのフォーカス固着も防げる。）

### Step 4: `NativeInject.cs` の `EnsureGeneForceEditButton` だけを差し替え
`NativeInject.cs` の `EnsureGeneForceEditButton()`（別ページ `EditorWindow.OpenDirect("subspecies_genes", sub)` へ飛ばす処理）を削除し、代わりに `ForceToggleGeneEditorPatch`（`ForceEditState.cs` 内）に任せる。
**※ `NativeInject.Ensure` 本体の編集タブ・差し込みパネル処理と、`WindowButtons.cs` の鉛筆ボタン処理は 1 行も触らないこと。**

### Step 5: `LockUnlock.cs` の各パッチの判定を `ForceEditState.IsOn(scope)` に接続
- `LockUnlockEditedMarkerPatch` 系（7エディタ）: `LockUnlock.Force()` → `ForceEditState.IsOn(ForceEditState.ScopeOfEditor(__instance))`
- `LockUnlockEquipmentRunePatch` / `LockUnlockItemWindowRunePatch`: `ForceEditState.IsOn(ForceScope.Equipment)`
- `LockUnlockPlotsVoicesPatch`: `ForceEditState.IsOn(ForceScope.Plots)`
- `LockUnlockEventGmoPatch`: `ForceEditState.IsOn(ForceScope.SubspeciesGenes)`
- `LockUnlockWorldLawClickPatch` / `LockUnlockCursedWorldReadyPatch`: `ForceEditState.IsOn(ForceScope.WorldLaws)`
- `OfficialUi.CreateAugmentationButton()` 内で `tip.setDefaultScale(Vector3.one); tip.setHoverAction(button.showTooltip, false);` と `Navigation.Mode.None` を適用する。

---

## 動作チェックリスト
1. 編集タブ・鉛筆ボタンが従来どおり表示され、数値・所持品・外交編集を開けること。
2. 公式 `GeneEditor` のタイトル直下に「遺伝子を強制編集する: ON / OFF」があり、別画面へ飛ばずその場で以下が動くこと：
   - ON: `empty` 追加・増幅座/空虚座への配置/ドロップ・アイコン再表示・座種別（通常/増幅/空虚）・染色体±/座数±6・GMO/全回復抑止
   - OFF: 本家どおりの制限に戻る
3. 特性・装備・計画・世界法則の各画面にも「強制編集する: ON / OFF」があり、ON 中は全 9 経路の自動マーカーが付かないこと。
4. 遺伝子アイコンにホバー→離脱→クリックを繰り返しても、縮小・拡大・ツールチップ・選択枠が固着しないこと。
