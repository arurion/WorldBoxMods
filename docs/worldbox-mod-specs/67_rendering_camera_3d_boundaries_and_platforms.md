# 67. レンダリング置換・カメラ・3D 化境界・空間オーディオ・マルチプラットフォーム描画

大規模オーバーホール MOD（2D→3D 化・一人称視点化・独自シェーダー／GPU インスタンシング導入等）が本体レンダリング・カメラ・入力・オーディオと衝突せず安全にフック／差し替えするための技術仕様です。

---

## 1. フレーム描画エントリポイント

### 1.1 `MapBox.calculateVisibleObjects()` & `MapBox.renderStuff()`（`MapBox.cs:2144-2178`）
```csharp
private void calculateVisibleObjects()
{
    buildings.calculateVisibleBuildings();
    units.calculateVisibleActors();
}

private void renderStuff()
{
    QuantumSpriteManager.update();
    Bench.bench("redraw_mini_map", "game_total");
    if (_redraw_timer > 0f)
    {
        _redraw_timer -= Time.deltaTime;
    }
    else
    {
        _redraw_timer = 0.001f;
        if (tiles_dirty.Count > 0)
        {
            redrawMiniMap();
        }
    }
    Bench.benchEnd("redraw_mini_map", "game_total", pSaveCounter: false, 0L);
    Bench.bench("redraw_tiles", "game_total");
    tilemap.redrawTiles();
    Bench.benchEnd("redraw_tiles", "game_total", pSaveCounter: false, 0L);
    Bench.bench("update_debug_texts", "game_total");
    updateDebugGroupSystem();
    Bench.benchEnd("update_debug_texts", "game_total", pSaveCounter: false, 0L);
}
```
- **2D 描画を抑制／差し替える最上流フック**:
  - `MapBox.renderStuff`（Prefix で `QuantumSpriteManager.update()` や `tilemap.redrawTiles()` をスキップ、または `WorldTilemap.enableTiles(false)` を併用）
  - `MapBox.calculateVisibleObjects`（3D カメラ視錐台カリングに差し替える場合はここで `visible_actors` / `visible_buildings` 算出を制御）

---

## 2. 描画・カメラ・マテリアル・ポストプロセス主要クラス

| クラス | 行数 | 役割・フック要点 |
|---|---:|---|
| `CameraRender.cs` | 29 | `Start()` で `Screen.width x Screen.height`（16bit depth, `ARGB32`）の `mainRenderTexture` を作成し `BackgroundCamera` / `MainCamera` の `targetTexture` に割当。`OnPostRender()` で `Graphics.Blit(mainRenderTexture, PostProcessMaterial)` |
| `MoveCamera.cs` | 952 | パン／ズーム／カメラ追従（`ControllableUnit` 連動）。3D カメラ導入時は `MoveCamera` の入力・`orthographicSize` 更新と競合する |
| `WorldTilemap.cs` | 347 | `create()` / `needsRedraw(WorldTile)` / `addToQueueToRedraw(WorldTile)` / `redrawTiles(bool pForceAll = false)` / `enableTiles(bool pValue)` / `checkEnableForWaterRunups(bool pIsLowRes)` |
| `LightRenderer.cs` | 27 | UI `RawImage.texture` に `effectsCamera.renderTexture` を割り当て、`World.world_era.light_color` の α を `era_manager.getNightMod() * 0.6f` に設定して `_rawImage.color` へ適用（UI レイヤーの α 乗算ティント） |
| `QualityChanger.cs` | 309 | ズーム度に応じた低解像度切替（`getTweenBuildingsValue()`, `shouldRenderBuildings()` 等）。`isLowRes` 時は `WorldTilemap` や建物・ユニット描画を間引く |
| `LibraryMaterials.cs` | 127 | `Resources.Load<Material>(pPath)` で全 13 マテリアルを `dict` 管理。`updateMat()` で `GlobalTime` シェーダー定数と夜間色ブレンド（`mat_buildings`, `mat_tree`, `mat_jelly`, `mat_world_object`, `camera.backgroundColor`）を更新 |
| `CircleIconShaderMod.cs` | 25 | `prefab_radial_fill` をインスタンス化し `_FillAmount` に `Mathf.PingPong(pVal, 1f)` を設定 |
| `PixelFlashEffects.cs` | 98 | `MapLayer` 継承。`colors_amount = 30`, 3 色配列（`White`, `Purple`, `Blue`=`#3BCC55`）でタイル単位の点滅を更新（`_timer = 0.01f` 間隔、`updatePixels()` で反映） |

### 2.1 `LibraryMaterials` 全 13 マテリアル（`LibraryMaterials.cs:53-65`）
`materials/damaged` (copy), `materials/highlighted` (copy), `materials/building` (copy), `materials/tree` (copy), `materials/socialize`, `materials/minis`, `materials/tree_celestial` (copy), `materials/jelly` (copy), `materials/OverlappedShadows` (copy), `materials/MatBuildingsLight`, `materials/mat_world_object`, `materials/mat_world_object_lit`, `materials/lava_glow` (copy)

---

## 3. `Resources/effects/` プレハブ構造（全 55 プレハブ）

- **ルート（5 件）**: `BaseEffectController`, `PrefabUnitSelectionEffect`, `TrailerMonolith`, `WorldEraEffects`, `p_drop`
- **`cursor/`（2 件）**: `cursor_object_manager`, `effect_particles_cursor`
- **`particles/`（3 件）**: `Age Particles Systems`, `Sun blobs`, `Sun rays`
- **`prefabs/`（45 件）**: `PrefabAntimatterEffect`, `PrefabBoatExplosion`, `PrefabBoulder`, `PrefabBoulderImpact`, `PrefabBoulderImpactWater`, `PrefabCloud`, `PrefabEffectBasic`, `PrefabEffectDivineLight`, `PrefabExplosionBig`, `PrefabExplosionSmall`, `PrefabExplosionWave`, `PrefabFireballExplosion`, `PrefabFireworks`, `PrefabFishnet`, `PrefabHearts`, `PrefabHit`, `PrefabHitCritical`, `PrefabHmm`, `PrefabInfinityCoin`, `PrefabLightning`, `PrefabLightningMedium`, `PrefabLightningSmall`, `PrefabMetaEvent`, `PrefabMeteorite`, `PrefabMiss`, `PrefabMoneyGotLoot`, `PrefabMoneyGotMoney`, `PrefabMoneyPaidTax`, `PrefabMoneyPaidTribute`, `PrefabMoneySpendMoney`, `PrefabNapalmFlash`, `PrefabNewBorder`, `PrefabNukeFlash`, `PrefabPlotProgress`, `PrefabProjectile`, `PrefabSanta`, `PrefabSlash`, `PrefabSpawnBig`, `PrefabSpawnSmall`, `PrefabSpores`, `PrefabStatusParticle`, `PrefabThunderFlash`, `PrefabTileEffect`, `PrefabTornado`, `PrefabZoneFlash`

---

## 4. `QuantumSpriteLibrary` 代表描画パターン（全 99 ID）

`QuantumSpriteLibrary.cs`（4,694 行）は `id = "..."` で **99 アセット** を登録し（`magnet_units` を含む）、`QuantumSpriteManager.update()` が毎フレーム一括描画する。

- **ワールド主体**: `draw_units`, `draw_healthbars`, `draw_units_avatars`, `unit_items`, `draw_unit_hit_effect`, `draw_parabolic_unload`, `draw_unit_highlight_effect`, `draw_buildings`, `draw_building_stockpiles`, `draw_walls`, `projectiles`, `projectile_shadows`, `throwing_items_shadows`, `shadows_buildings`, `shadows_unit`, `boats_big`, `boats_small`, `fire_sprites`
- **光源・環境**: `draw_light_walls_light_blobs`, `draw_lava_light_blobs`, `buildings_light_windows`, `light_areas`
- **選択・UI オーバーレイ**: `magnet_units`, `square_selection`, `square_selection_to_select`, `selected_units`, `selected_kingdom`, `unit_banners`, `favorites_game`, `favorites_items`, `favorites_map`, `unit_metas`, `happiness_icons`, `task_icons`, `family_species_icons`, `status_effects`, `wars_lines`, `wars_icons`, `plots`, `plot_removals`, `kings`, `leaders`, `armies`, `battles`, `arrows_army_targets`, `highlight_cursor_zones`, `whisper_of_war`, `whisper_of_war_line`, `unity_line`, `capturing_zones`, `ate_item`, `socialize`, `cursor_power`, `controlled_unit_attack_recharge`, `cursor_target_subspecies`, `unexplored_augmentations`, `draw_money`
- **矢印ガイド**: `arrows_unit_cursor_destination`, `arrows_unit_cursor_destination_selected`, `arrows_unit_cursor_lover`, `arrows_unit_cursor_family`, `arrows_unit_cursor_house`, `cursor_arrow_parents`, `cursor_arrow_kids`, `cursor_arrow_attack_target`
- **デバッグ可視化（34 件）**: `debug_raycasts_controlled`, `debug_arrows_settlers`, `debug_arrows_land_claim`, `debug_kingdom_attack_targets`, `debug_unit_attack_range`, `debug_unit_attack_size`, `debug_arrows_units_attack_targets`, `debug_arrows_units_actor_targets`, `debug_arrows_units_navigation_targets`, `debug_arrows_units_height`, `debug_arrows_units_navigation_path`, `debug_arrows_units_next_step_tile`, `debug_arrows_units_next_position`, `debug_arrows_units_current_position`, `debug_boat_passenger_lines`, `debug_boat_taxi_request`, `debug_building_residents`, `debug_lovers`, `debug_favorite_foods`, `debug_show_kingdom_icons`, `debug_holding_items`, `debug_show_zones_mush`, `debug_show_highlighted_zones`, `debug_show_godfinger_tiles`, `debug_show_dragon_attack_tiles`, `debug_show_swim_targets`, `debug_show_zones_zombie_infection`, `debug_show_zones_plague`, `debug_show_zones_curse`, `debug_dead_units`, `debug_draw_bad_links`, `debug_cursor_city_zone_range`, `debug_enemy_finder`, `debug_show_population`

---

## 5. 3D 化・一人称カメラ・`Cursor.lockState` 導入時の干渉点

1. **`CanvasMain`（216 行）**: Screen Space Canvas 4 レイヤーを前提とする。3D カメラ追加時は `worldCamera` / `Camera` の `depth`・`cullingMask`・`clearFlags` を分離する。
2. **`MouseCursor`（443 行）**: 独自カーソル制御・表示切替を持つため、FPS モードで `Cursor.lockState = CursorLockMode.Locked` を使う場合は `MouseCursor` 更新を抑制する必要がある。
3. **`Tooltip`（862 行）**: マウススクリーン座標と `isOverUI()` を毎フレーム参照する。ロック中は `Tooltip.hideTooltipNow()` 等で残存を防ぐ。
4. **`HotkeyLibrary`（1,733 行）**: WASD / 矢印 / Space / Q / F 等のショートカットを監視する。一人称移動入力中は `HotkeyLibrary` 側の発火条件（または `ScrollWindow.isWindowActive()` と同様の抑止フラグ）に Harmony Prefix を挟む。
5. **`CameraRender.cs`**: `MainCamera.targetTexture` を `mainRenderTexture` に上書きするため、別カメラで 3D シーンを描く場合は `CameraRender` を無効化するか独自 RenderTexture 合成順へ組み替える。

---

## 6. GPU / シェーダー同期（低 GC・差分読取境界）

- **タイル／標高／バイオーム**:
  - 変更検知は `MapBox.tiles_dirty`（`redrawMiniMap` と同一トリガ）および `WorldTilemap.needsRedraw` / `addToQueueToRedraw` をフックする。
  - 全タイルを毎フレーム走査せず、Dirty キュー経由で `StructuredBuffer` / `Texture2D.SetPixelData` を部分更新する。
- **ユニット・建物・飛翔物**:
  - シミュレーション側の一部バッチは `Parallel` 実行される（`55` 参照）。GPU 同期バッファへの書込は **メインスレッドの `LateUpdate` / `renderStuff` 後** に統一し、ワーカースレッドから Unity API や共通 `List` に触れない。
  - 座標・向き・状態は `units.visible_units` / `buildings` の内部配列を読み取り専用でサンプリングし、`ListPool<T>` / 再利用配列を使って毎フレームの GC アロケーションを避ける。

---

## 7. 3D 空間オーディオの 2D 距離前提と差し替え点

本体 `MusicBox.cs` と NML `CustomAudioManager.cs` は、いずれも **2D 平面＋`Camera.orthographicSize` を Z 軸に流用** している。

- **`MusicBox.cs:283`**: `new Vector3(0f, 0f, World.world.camera.orthographicSize * 1.5f)`
- **`MusicBox.cs:555-558`**:
  ```csharp
  Vector3 position = World.world.move_camera.transform.position;
  Vector3 pos = new Vector3(position.x, position.y, orthographicSize);
  result.set3DAttributes(pos.To3DAttributes());
  ```
- **`MusicBox.cs:662-669`（`setPan`）**: `_sound_object.transform.position = new Vector3(pX, pY, z);` → `To3DAttributes()`
- **`CustomAudioManager.cs:192-197`（`UpdateMonoVolume`）**:
  ```csharp
  Vector3 position = Camera.main.transform.position;
  float num = Vector3.Distance(
      new Vector3(position.x, position.y, Camera.main.orthographicSize),
      new Vector2(Channel.PosAndVolume.x, Channel.PosAndVolume.y)
  );
  Channel.Channel.setVolume(Mathf.Clamp01(Channel.PosAndVolume.z / num));
  ```
- **`CustomAudioManager.cs:221-234`（`SetChannelPosition`）**: `z = 0f` 固定。

→ 3D カメラ（透視投影）へ切り替える場合は、`MusicBox.setPan` / `PlayOneShot` および `CustomAudioManager.UpdateMonoVolume` / `SetChannelPosition` に Harmony Prefix を当て、3D 座標 `(x, y, z)` と 3D リスナー位置・向きから減衰／パンを再計算する。

---

## 8. `AssetBundle` / シェーダーのプラットフォーム分岐

- **`AssetBundleUtils.cs`（NML・56 行）**: `LoadFromFile(string pPath, bool pForceReload = false)` / `LoadFromFolder(string pFolder)` / `GetAssetBundle(string name)` で `WrappedAssetBundle` をキャッシュする。
- Unity `AssetBundle` は **シェーダーバイナリとグラフィック API（DX11 / Vulkan / Metal / OpenGL ES）がビルドターゲット依存** であるため、Windows（DX11）、macOS（Metal）、Linux（Vulkan/OpenGL）、Android（OpenGL ES/Vulkan）向けにバンドルを分けるか、`RuntimePlatform` / `SystemInfo.graphicsDeviceType` で読込先を切り替える必要がある。
### `WrappedAssetBundle.cs`（NML・147 行）＆ `MoveCamera.cs`（952 行）追補
- **`WrappedAssetBundle`**: `AssetBundle` を木構造 `AssetNode`（`children` / `resources_full_names` / `direct_visit`）へ索引化するラッパー。公開 API は `Name`, `GetAllAssetNames()`, `GetAllScenePaths()`, `GetObject(pName[, type])`, `GetObject<T>(pName)`, `GetAllObjects([pPath,] type)`, `GetAllObjects<T>([pPath])`。
- **`MoveCamera`**: `orthographicSize` を **`[10f, orthographic_size_max]`** でクランプし、`updateZoomControls()` で `_target_zoom += num * 0.2f * (orthographicSize * 0.015f)`、`camera_zoom_speed = 5f` で補間後に `World.world.setZoomOrthographic(main_camera.orthographicSize)` を通知。主要メソッドは `focusOn` / `focusOnAndFollow` / `forceZoom` / `zoomToBounds` / `updateMouseCameraDrag` / `updateMobileCamera`（ピンチ操作）/ `updateTrailerMode`（`R` キー演出ズーム）。
