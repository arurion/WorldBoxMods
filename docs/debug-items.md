# デバッグ項目一覧

開発用メニュー（デバッグウィンドウ）の項目 `DebugOption` 全件。ボタン表示は本体ではenum名そのままで未翻訳だったため、DebugLocale MODで日本語名とホバー説明を付けている。効果は逆コンパイルコードの使用箇所から確認した。

全199件、うち使用箇所が確認できず効果不明 28件。既存の日本語訳は無し（本体ロケールにデバッグ項目のキーが存在しない）。タブ名（tab_debug_*）は既存訳があるため変更していない。

| ID | 英語 | 日本語 | 説明 | 既存訳 |
|---|---|---|---|---|
| Nothing | Nothing | なし | デバッグ項目が未指定であることを表す内部用の値です。ONにしても効果はありません。 | 無し |
| DisablePremium | Disable Premium | プレミアム無効 | 購入済みでもプレミアム特典を無効化し、無料版の状態で確認できます。設定は保存され再起動後も残るため、戻すにはOFFにして再起動してください。 | 無し |
| TestAds | Test Ads | テスト広告 | テスト用広告を有効化し、インタースティシャル広告の表示条件を常に満たして間隔も短くします。設定は保存され再起動後も残るため、通常プレイではOFFにしてください。 | 無し |
| Connections | Connections | リージョン接続 | カーソル下のリージョン（経路探索用の区画）が上下左右の隣接リージョンと接続している辺を点滅表示します。接続情報はONの間に生成されるため、生成前に作られた接続は表示されないことがあります。 | 無し |
| LastPath | Last Path | 直近の経路探索 | 最後に実行されたタイル単位の経路探索を表示します。探索済みが緑、閉じたノードが赤、決定した経路が青で描かれます。 | 無し |
| CursorChunk | Cursor Chunk | カーソルのチャンク | カーソルがあるチャンク（マップを分割した大きな区画）全体を白くハイライトします。 | 無し |
| Region | Region | カーソルのリージョン | カーソルがあるリージョン（経路探索用の区画）を青く塗って表示します。 | 無し |
| ConnectedZones | Connected Zones | 接続ゾーン | カーソルのゾーンを青く塗り、リージョン経由で接続している隣接ゾーンを紫で表示します。 | 無し |
| RegionNeighbours | Region Neighbours | 隣接リージョン | カーソルのリージョンとその隣接リージョンを濃い紫、さらにその外側のリージョンを薄い紫で表示します。 | 無し |
| CityZones | City Zones | ゾーン表示 | マップ全体のゾーン（都市の領地判定などに使う区画）を市松状に色分けして表示します。ONの間はチャンク表示より優先されます。 | 無し |
| Chunks | Chunks | チャンク表示 | マップ全体のチャンクをチャンクごとの色で塗って表示します。ゾーン表示がONのときはそちらが優先され、こちらは描かれません。 | 無し |
| ChunksDirty | Chunks Dirty | 更新待ちチャンク | コード内に使用箇所が見つからず、効果は不明です。名前からは再計算待ち（dirty）のチャンク表示が想定されますが、現行コードでは参照されていません。 | 無し |
| RegionsDirty | Regions Dirty | 更新待ちリージョン | コード内に使用箇所が見つからず、効果は不明です。名前からは再計算待ち（dirty）のリージョン表示が想定されますが、現行コードでは参照されていません。 | 無し |
| CityPlaces | City Places | 都市候補地 | 都市が所有するゾーンを黄色、新しい都市の建設に適したゾーンを青で表示します。 | 無し |
| CitySettleCalc | City Settle Calc | 入植地計算 | 王が新しい都市の建設先を探す際、探索の波（最大4段階）を段階ごとに色分けしてハイライトします。計算が行われた瞬間にだけ表示が更新されます。 | 無し |
| ChunkEdges | Chunk Edges | チャンクの辺 | カーソルがあるチャンクの辺（境界タイル）を赤く表示します。 | 無し |
| ChunkBounds | Chunk Bounds | チャンク境界 | カーソルがあるチャンクの境界タイルを水色で表示します。 | 無し |
| PathRegions | Path Regions | 経路リージョン | 経路探索で使われたリージョンを黄色、直近の全体経路を青、開始リージョンを緑、目標リージョンを赤で表示します。 | 無し |
| ActivePaths | Active Paths | 進行中の経路 | 移動中の全ユニットについて、リージョン単位の全体経路を白く、タイル単位の経路を青で表示します。 | 無し |
| Greg | Greg | グレッグ出現 | 災害イベントでグレッグ（Greg）が鉱山のある都市に出現できるようになります。OFFの間はこの災害は発生しません。 | 無し |
| Graphy | Graphy | 性能グラフ | FPSなどの性能表示（Graphyオーバーレイ）を画面に表示します。OFFにすると非表示になります。 | 無し |
| UnlockAllTraits | Unlock All Traits | 全特性を解放 | 未発見・未解放の特性（トレイト）をすべて解放済みとして扱います。実際の解放記録は書き換えられず、OFFに戻すと元の状態に戻ります。 | 無し |
| UnlockAllEquipment | Unlock All Equipment | 全装備を解放 | 未発見・未解放の装備をすべて解放済みとして扱い、呪いの世界のようなチート条件も有効になります。解放記録自体は書き換えられません。 | 無し |
| UnlockAllGenes | Unlock All Genes | 全遺伝子を解放 | 未発見・未解放の遺伝子（ジーン）をすべて解放済みとして扱います。解放記録自体は書き換えられません。 | 無し |
| UnlockAllActors | Unlock All Actors | 全ユニット解放 | 未発見・未解放のユニット（生物）をすべて解放済みとして扱います。解放記録自体は書き換えられません。 | 無し |
| UnlockAllPlots | Unlock All Plots | 全プロット解放 | 未発見・未解放のプロット（陰謀）をすべて解放済みとして扱います。解放記録自体は書き換えられません。 | 無し |
| Buildings | Buildings | 建物表示 | 建物のあるタイルを王国の色（文明外は赤）で塗り、建物の中心を紫、ドアを黄色で表示します。 | 無し |
| FastSpawn | Fast Spawn | 高速スポーン | ユニット召喚の力を長押し連射できるようにします。マウス非対応環境では岩（ボルダー）の連射にも効きます。 | 無し |
| UltraFastSpawn | Ultra Fast Spawn | 超高速スポーン | 力を押し続けている間、1フレームに10回分クリックした扱いになり、召喚などが極端に速くなります。高速スポーンと併用する想定です。 | 無し |
| SonicSpeed | Sonic Speed | ソニックスピード | 世界の速度をx40にします。OFFにするとx1に戻ります。 | 無し |
| KillAllUnitsOnLoad | Kill All Units On Load | 読込時に全滅 | マップ読み込み時に全ユニットを死亡・削除します。セーブを読み込む前にONにすると世界が無人になるので注意してください。 | 無し |
| PauseOnStart | Pause On Start | 開始時に一時停止 | マップの生成・読み込み直後にゲームを一時停止状態にします。 | 無し |
| MemoryCaptureOnClearWorld | Memory Capture On Clear World | 消去時メモリ記録 | コード内に使用箇所が見つからず、効果は不明です。名前からはワールド消去時のメモリ記録が想定されますが、現行コードでは参照されていません。 | 無し |
| ExportAssetLibraries | Export Asset Libraries | アセット書き出し | 起動時のアセット初期化で、全アセットライブラリの内容をGenAssets/wbassetsフォルダへ書き出します。開発者向けの機能です。 | 無し |
| GenerateGameplayReport | Generate Gameplay Report | レポート生成 | 王国同士の友好・敵対関係やタグなどをGenAssets/wbdiag/kingdom_library.logへ書き出します。開発者向けの機能です。 | 無し |
| PauseDrops | Pause Drops | ドロップ停止 | コード内に使用箇所が見つからず、効果は不明です。名前からは落下物・ドロップの停止が想定されますが、現行コードでは参照されていません。 | 無し |
| PauseEffects | Pause Effects | 停止中エフェクト凍結 | ゲームを一時停止している間、エフェクト（爆発や魔法など）のアニメーション更新も止めます。OFFだと停止中もエフェクトだけ動き続けます。 | 無し |
| DebugZones | Debug Zones | ゾーン情報表示 | ゾーンに設定されたデバッグ数値（キーと値）をゾーン中心にテキスト表示します。値が設定されたゾーンだけが表示対象です。 | 無し |
| TargetedBy | Targeted By | 狙われているタイル | ユニットに目標として狙われているタイルを青く表示します。 | 無し |
| DrawCitizenJobIcons | Draw Citizen Job Icons | 市民の仕事アイコン | コード内に使用箇所が見つからず、効果は不明です。全仕事版（DrawCitizenJobIconsAll）や仕事別項目とは別に、この項目自体は参照されていません。 | 無し |
| DrawCitizenJobIconsAll | Draw Citizen Job Icons All | 全仕事アイコン | 市民の仕事を持つ全ユニットの上に、その仕事のアイコンを表示する判定に使われます。ただし現行コードでは描画関数が登録されておらず、実際に表示されない可能性があります。 | 無し |
| CitizenJobFireman | Citizen Job Fireman | 消防士アイコン | コード内に使用箇所が見つからず、効果は不明です。消防（消火）タスクは存在しますが、この項目に紐付く市民の仕事は定義されていません。 | 無し |
| CitizenJobBuilder | Citizen Job Builder | 建築者アイコン | 「建築者」の仕事を持つ市民の上に、その仕事のアイコンを表示する判定に使われます。ただし現行コードでは描画関数が登録されておらず、実際に表示されない可能性があります。 | 無し |
| CitizenJobGathererBushes | Citizen Job Gatherer Bushes | 茂み採取アイコン | 「茂み採取」の仕事を持つ市民の上に、その仕事のアイコンを表示する判定に使われます。ただし現行コードでは描画関数が登録されておらず、実際に表示されない可能性があります。 | 無し |
| CitizenJobGathererHerbs | Citizen Job Gatherer Herbs | 薬草採取アイコン | 「薬草採取」の仕事を持つ市民の上に、その仕事のアイコンを表示する判定に使われます。ただし現行コードでは描画関数が登録されておらず、実際に表示されない可能性があります。 | 無し |
| CitizenJobGathererHoney | Citizen Job Gatherer Honey | 蜂蜜採取アイコン | 「蜂蜜採取」の仕事を持つ市民の上に、その仕事のアイコンを表示する判定に使われます。ただし現行コードでは描画関数が登録されておらず、実際に表示されない可能性があります。 | 無し |
| CitizenJobFarmer | Citizen Job Farmer | 農民アイコン | 「農民」の仕事を持つ市民の上に、その仕事のアイコンを表示する判定に使われます。ただし現行コードでは描画関数が登録されておらず、実際に表示されない可能性があります。 | 無し |
| CitizenJobHunter | Citizen Job Hunter | 狩人アイコン | 「狩人」の仕事を持つ市民の上に、その仕事のアイコンを表示する判定に使われます。ただし現行コードでは描画関数が登録されておらず、実際に表示されない可能性があります。 | 無し |
| CitizenJobWoodcutter | Citizen Job Woodcutter | 木こりアイコン | 「木こり」の仕事を持つ市民の上に、その仕事のアイコンを表示する判定に使われます。ただし現行コードでは描画関数が登録されておらず、実際に表示されない可能性があります。 | 無し |
| CitizenJobMiner | Citizen Job Miner | 鉱夫アイコン | 「鉱夫」の仕事を持つ市民の上に、その仕事のアイコンを表示する判定に使われます。ただし現行コードでは描画関数が登録されておらず、実際に表示されない可能性があります。 | 無し |
| CitizenJobMinerDeposit | Citizen Job Miner Deposit | 鉱床採掘職表示 | 市民職「鉱床採掘（miner_deposit）」に就いているユニットの頭上にその職のアイコンを表示する。 | 無し |
| CitizenJobRoadBuilder | Citizen Job Road Builder | 道路建設職表示 | 市民職「道路建設（road_builder）」に就いているユニットの頭上にその職のアイコンを表示する。 | 無し |
| CitizenJobCleaner | Citizen Job Cleaner | 清掃職表示 | 市民職「清掃（cleaner）」に就いているユニットの頭上にその職のアイコンを表示する。 | 無し |
| CitizenJobManureCleaner | Citizen Job Manure Cleaner | 糞清掃職表示 | 市民職「糞清掃（manure_cleaner）」に就いているユニットの頭上にその職のアイコンを表示する。 | 無し |
| CitizenJobAttacker | Citizen Job Attacker | 攻撃職表示 | 市民職「攻撃（attacker）」に就いているユニットの頭上にその職のアイコンを表示する。 | 無し |
| UnitsInside | Units Inside | 建物内ユニット | 建物の中に入っているユニットのいるタイルを緑色で塗る。 | 無し |
| UnitKingdoms | Unit Kingdoms | ユニット所属国 | 各ユニットのタイルを、そのユニットが所属する王国の色で塗る。 | 無し |
| SystemUnitPathfinding | System Unit Pathfinding | 経路探索システム | ユニットの経路探索（A*等）を有効にする。OFFにすると探索せず目標タイルへ直行する経路になる。既定ON。 | 無し |
| SystemZoneGrowth | System Zone Growth | 領地拡張システム | 都市のゾーン（領地）成長と他都市からのゾーン奪取を有効にする。OFFで領地が広がらなくなる。既定ON。 | 無し |
| SystemBuildTick | System Build Tick | 建設処理システム | 都市の建設判定（buildTick：建物の建設・道路敷設など）を有効にする。OFFで都市が新たに建てなくなる。既定ON。 | 無し |
| SystemCityPlaceFinder | System City Place Finder | 都市候補地探索 | 新しい都市を建てられる場所（goodForNewCity）の再計算を有効にする。OFFでは候補地情報が更新されない。既定ON。 | 無し |
| SystemWorldBehaviours | System World Behaviours | 世界挙動システム | 世界挙動（WorldBehaviour：海・災害などの定期処理）の更新を有効にする。OFFでそれらが止まる。既定ON。 | 無し |
| SystemProduceNewCitizens | System Produce New Citizens | 市民生産システム | 名前からは市民の新規生産処理の有効/無効と推測されるが、現行コードに読み取り箇所がなく効果不明。既定ONに設定されるのみ。 | 無し |
| SystemCheckUnitAction | System Check Unit Action | 行動判定システム | 名前からはユニットの行動判定処理の有効/無効と推測されるが、現行コードに読み取り箇所がなく効果不明。既定ONに設定されるのみ。 | 無し |
| SystemUpdateUnits | System Update Units | ユニット更新 | 全ユニットの更新処理（units.update）を有効にする。OFFでユニットが動かなくなる。既定ON。 | 無し |
| SystemUpdateBuildings | System Update Buildings | 建物更新 | 全建物の更新処理（buildings.update）を有効にする。OFFで建物の処理が止まる。既定ON。 | 無し |
| SystemRedrawMap | System Redraw Map | マップ再描画 | ミニマップ表示時のタイル再描画（redrawMiniMap）を有効にする。OFFでは汚れたタイルが再描画されず表示が古いままになる。既定ON。 | 無し |
| SystemUpdateCities | System Update Cities | 都市更新 | 全都市の更新処理（cities.update）を有効にする。OFFで都市のAI・処理が止まる。既定ON。 | 無し |
| SystemCityTasks | System City Tasks | 都市タスク割当 | 都市が市民への仕事割当（採集・建設・兵士化などのタスク計算）を行う処理を有効にする。OFFでは仕事が割り当てられない。既定ON。 | 無し |
| AddJobManagerSkips | Add Job Manager Skips | ジョブ管理スキップ | 現行コードに使用箇所が一切なく、効果不明。 | 無し |
| ProKing | Pro King | 王の表示 | 職業が王（King）のユニットのタイルを青色で塗る。 | 無し |
| ProLeader | Pro Leader | 指導者の表示 | 職業が指導者（Leader）のユニットのタイルを青色で塗る。 | 無し |
| ProUnit | Pro Unit | 一般市民の表示 | 職業が一般ユニット（Unit）のユニットのタイルを青色で塗る。 | 無し |
| ProWarrior | Pro Warrior | 兵士の表示 | 職業が兵士（Warrior）のユニットのタイルを青色で塗る。 | 無し |
| SystemUpdateDirtyChunks | System Update Dirty Chunks | チャンク再計算 | 地形変更で汚れたマップチャンクのリージョン・島・リンク再計算を有効にする。OFFでは地形変更後も経路用データが更新されない。既定ON。 | 無し |
| DisplayUnitTiles | Display Unit Tiles | ユニット所在タイル | ユニットが1体以上いるタイルをすべて青色で塗る。 | 無し |
| UseGlobalPathLock | Use Global Path Lock | 大域経路ロック | 長距離移動でリージョン単位の大域経路（global path）を使い、経路上のリージョンをロックする方式を有効にする。既定ON。 | 無し |
| ConstructionTiles | Construction Tiles | 港建設候補タイル | 港（docks）建物について、建設可能と判定された周辺タイルを赤色で塗る。 | 無し |
| SystemMusic | System Music | 音楽システム | 名前からは音楽処理の有効/無効と推測されるが、現行コードに読み取り箇所がなく効果不明。既定OFFに設定されるのみ。 | 無し |
| RenderBigItems | Render Big Items | 持ち物を巨大化 | ユニットが手に持つアイテムの描画サイズを10倍にする。 | 無し |
| RenderFavoriteFoods | Render Favorite Foods | 好物表示 | 好物を持つユニットの位置に、その好物のアイコンを表示する。 | 無し |
| RenderHoldingResources | Render Holding Resources | 運搬資源表示 | 資源を運んでいるユニットの頭上に、運んでいる資源のアイコンを表示する。 | 無し |
| ShowMushInfection | Show Mush Infection | キノコ感染表示 | 特性「mush_spores」を持つユニットがいるゾーンを半透明の赤で塗る（マップ表示時）。 | 無し |
| ShowPlagueInfection | Show Plague Infection | 疫病感染表示 | 特性「plague」を持つユニットがいるゾーンを半透明の紫で塗る（マップ表示時）。 | 無し |
| ShowZombieInfection | Show Zombie Infection | ゾンビ感染表示 | 特性「infected」または「zombie」を持つユニットがいるゾーンを半透明の緑で塗る（マップ表示時）。 | 無し |
| ShowCursed | Show Cursed | 呪い表示 | 状態「cursed」のユニットがいるゾーンを半透明の紫で塗る（マップ表示時）。 | 無し |
| ShowPopulationTotal | Show Population Total | 人口密度表示 | 全ユニットのいるゾーンを半透明の白で塗り重ね、人口の集中具合を表示する（マップ表示時）。 | 無し |
| ShowDragonTargetting | Show Dragon Targetting | ドラゴン狙撃表示 | ドラゴン（およびアンデッド）の陸上攻撃・滑空攻撃の対象タイルと目標タイルを色分けして表示する。 | 無し |
| ShowGodFingerTargetting | Show God Finger Targetting | 神の指狙撃表示 | ゴッドフィンガーの標的タイルを表示し、行動種別ごとに色の違う軌跡パーティクルを出す。 | 無し |
| ShowSwimToIslandLogic | Show Swim To Island Logic | 泳ぎ先判定表示 | 水中のユニットが陸へ泳ぐ際に選んだ候補リージョンと最終目標タイルを表示する。ONの間は判定データが保持される。 | 無し |
| RenderMapRegionEdges | Render Map Region Edges | リージョン境界 | カーソル下のマップリージョンの縁タイルを赤色で塗る。 | 無し |
| SystemUpdateUnitAnimation | System Update Unit Animation | アニメ更新システム | 名前からはユニットアニメーション更新の有効/無効と推測されるが、現行コードに読み取り箇所がなく効果不明。既定ONに設定されるのみ。 | 無し |
| RenderIslands | Render Islands | 島の表示 | カーソル下のタイルが属する島全体を赤色で塗る。 | 無し |
| RenderConnectedIslands | Render Connected Islands | 接続島の表示 | カーソル下の島と接続している島々を青色で塗る。 | 無し |
| RenderIslandsTileCorners | Render Islands Tile Corners | 島内縁タイル | カーソル下の島の内側境界リージョン（insideRegionEdges）の縁タイルを赤色で塗る。 | 無し |
| RenderIslandCenterRegions | Render Island Center Regions | 島の非中心部 | カーソル下の島のうち、中心リージョンでないリージョンを赤色で塗る。 | 無し |
| RenderRegionOutsideRegionCorners | Render Region Outside Region Corners | リージョン外縁部 | カーソル下のリージョンに接する外側の縁リージョンを黄色で塗る。 | 無し |
| RenderIslandsInsideRegionCorners | Render Islands Inside Region Corners | 島内境界リージョン | カーソル下の島の内側境界リージョン（insideRegionEdges）全体をマゼンタで塗る。 | 無し |
| ShowAmountNearArmy | Show Amount Near Army | 軍の人数表示 | 軍の旗アイコンの横に、その軍のユニット数を数字で表示する。 | 無し |
| ShowWarriorsCityText | Show Warriors City Text | 兵士数テキスト | 王国・同盟・都市のネームプレートに、兵士数（都市と王国は上限付き）を追加表示する。 | 無し |
| ShowFoodCityText | Show Food City Text | 都市の食料表示 | 都市名プレートに食料総量を「F数値」として追加表示する。 | 無し |
| ShowCityWeaponsText | Show City Weapons Text | 都市の武器数表示 | 都市・王国名プレートに武器数を「w数値」として追加表示する。 | 無し |
| RenderCityDangerZones | Render City Danger Zones | 都市危険ゾーン | 各都市のdanger_zonesに含まれるゾーンを赤く塗る。 | 無し |
| RenderCityCenterZones | Render City Center Zones | 都市中心ゾーン | 各都市の中心タイルが属するゾーンを赤く塗る。 | 無し |
| RenderCityFarmPlaces | Render City Farm Places | 都市農地候補 | 都市の農地候補・畑・作物・育った小麦のタイルを色分けして塗る。 | 無し |
| PossibleCityReach | Possible City Reach | 都市到達可能島 | カーソル下の都市がある島から都市経由で到達可能な他島を青く塗る。 | 無し |
| RenderVisibleZones | Render Visible Zones | 可視ゾーン表示 | カメラに見えているゾーンを、中心寄りは緑、それ以外は青で塗る。 | 無し |
| ArrowsUnitsAttackTargets | Arrows Units Attack Targets | 攻撃対象矢印 | 表示中ユニットから生存している攻撃対象へ赤い矢印を引く。 | 無し |
| ArrowUnitsBehActorTarget | Arrow Units Beh Actor Target | 行動対象矢印 | 表示中ユニットから行動AIの対象ユニット（beh_actor_target）へ黄色い矢印を引く。 | 無し |
| ArrowsUnitsPaths | Arrows Units Paths | 移動経路矢印 | 表示中ユニットの現在経路（current_path）のタイルを順に線でつなぐ。 | 無し |
| ArrowsUnitsNavigationTargets | Arrows Units Navigation Targets | 移動目標矢印 | 表示中ユニットから移動目標タイル（tile_target）へ矢印を引く。 | 無し |
| ArrowsUnitsHeight | Arrows Units Height | ユニット高さ矢印 | 表示中ユニットの現在位置から高さ分だけ上へ緑の線を引く。 | 無し |
| ArrowsUnitsFavoritesOnly | Arrows Units Favorites Only | 矢印お気に入りのみ | ユニット矢印系デバッグ表示の対象をお気に入りユニットだけに絞る。 | 無し |
| ArrowsUnitsNextStepPosition | Arrows Units Next Step Position | 次移動位置矢印 | 移動中ユニットの現在位置から次ステップ位置（next_step_position）へ線を引く。 | 無し |
| ArrowsUnitsNextStepTile | Arrows Units Next Step Tile | 次移動タイル矢印 | ユニットの現在位置から次ステップタイル（debug_next_step_tile）へ線を引く。 | 無し |
| ArrowsUnitsCurrentPosition | Arrows Units Current Position | 現在タイル矢印 | ユニットの現在位置から現在タイル中心へ線を引く。 | 無し |
| ArrowsOnlyForCursorCities | Arrows Only For Cursor Cities | カーソル都市のみ矢印 | 領地主張・王国攻撃・軍攻撃の矢印をカーソル下の都市だけに絞る。 | 無し |
| CursorUnitAttackRange | Cursor Unit Attack Range | 選択ユニット射程 | 選択中ユニットの攻撃範囲を白い円で表示する。 | 無し |
| CursorUnitSize | Cursor Unit Size | 選択ユニット大きさ | 選択中ユニットのsizeステータスに応じた大きさを青い円で表示する。 | 無し |
| CursorUnitAttackChunks | Cursor Unit Attack Chunks | 攻撃チャンク表示 | デコンパイルコード内に使用箇所がなく、効果を確認できない。 | 無し |
| CursorCityZoneRange | Cursor City Zone Range | 都市拡張候補ゾーン | カーソル下の都市が次に領地化候補とするゾーンを表示し、計算時間をログに出す。 | 無し |
| CursorEnemyFinderChunks | Cursor Enemy Finder Chunks | 敵探索結果表示 | カーソル近くのユニットについて敵探索（EnemiesFinder）で見つかった対象に印を付ける。 | 無し |
| KingdomDrawAttackTarget | Kingdom Draw Attack Target | 王国攻撃目標矢印 | 各都市から攻撃目標ゾーン中心へ赤い矢印を引く。 | 無し |
| CivDrawSettleTarget | Civ Draw Settle Target | 入植目標矢印 | 入植者矢印として登録されているが描画関数は空で、現状何も表示されない。 | 無し |
| CivDrawCityClaimZone | Civ Draw City Claim Zone | 領地主張矢印 | claim_land中の王・都市リーダーから主張先タイルへ黄色い矢印を引く。 | 無し |
| KingdomHeads | Kingdom Heads | 王国首長表示 | デコンパイルコード内に使用箇所がなく、効果を確認できない。 | 無し |
| ActorGizmosBoatTaxiRequestTargets | Actor Gizmos Boat Taxi Request Targets | 船タクシー依頼矢印 | 輸送船のタクシー依頼について、乗客から乗船地点と目的地へ線を引く。 | 無し |
| ActorGizmosBoatTaxiTarget | Actor Gizmos Boat Taxi Target | 船タクシー目標表示 | プリセットで有効化されるのみで描画側の使用箇所がなく、効果を確認できない。 | 無し |
| SystemCheckGoodForBoat | System Check Good For Boat | 船適性チェック | 初期値設定のみで使用箇所がなく、効果を確認できない。 | 無し |
| MakeUnitsFollowCursor | Make Units Follow Cursor | お気に入り追従クリック | 左クリックで、同じ島のお気に入りユニット全員をカーソル位置へ移動させる。 | 無し |
| SystemSplitAstar | System Split Astar | A*分割処理 | 初期値設定のみで使用箇所がなく、効果を確認できない。 | 無し |
| ParallelJobsUpdater | Parallel Jobs Updater | ジョブ並列更新 | ジョブバッチの並列更新をParallel.ForEachで実行する（オフでは逐次実行）。 | 無し |
| ParallelChunks | Parallel Chunks | チャンク並列計算 | マップチャンクのリージョン・リンク・島などの再計算を並列実行する。 | 無し |
| ChunkBatches | Chunk Batches | チャンクバッチ処理 | 並列チャンク計算を動的バッチ単位にまとめて実行する（ParallelChunks有効時）。 | 無し |
| UseCacheForRegionPath | Use Cache For Region Path | リージョン経路キャッシュ | リージョン間経路をキャッシュし、同じ始点・終点では再計算せず再利用する。 | 無し |
| FastCultures | Fast Cultures | 文化高速化 | デコンパイルコード内に使用箇所がなく、効果を確認できない。 | 無し |
| CityFastZonesGrowth | City Fast Zones Growth | 都市領地高速拡張 | 領地主張時に隣接する未所有ゾーンもまとめて領地化する（expansionists特性と同等）。 | 無し |
| FmodZones | Fmod Zones | FMODゾーン表示 | FMOD用に登録されたゾーン（fmod_zones_to_draw）を黄色く塗る。ただし登録箇所は確認できない。 | 無し |
| CityInfiniteResources | City Infinite Resources | 都市資源無限 | 都市資源の増減を999扱いにし、建設コスト判定も常に充足とする。 | 無し |
| CityFastConstruction | City Fast Construction | 都市高速建設 | 新規建設を即時完了させ、道路建設も完成状態で生成する。 | 無し |
| CityFastUpgrades | City Fast Upgrades | 都市高速アップグレード | 都市の建設タイマーを5秒から0.2秒に短縮し、建設・アップグレード判定を高速化する。 | 無し |
| CityFastPopGrowth | City Fast Pop Growth | 都市人口高速成長 | デコンパイルコード内に使用箇所がなく、効果を確認できない。 | 無し |
| CityUnlimitedHouses | City Unlimited Houses | 都市住宅上限無制限 | 都市の最大住宅数を9999に固定する。 | 無し |
| CityUnlimitedZoneRange | City Unlimited Zone Range | 都市領地範囲無制限 | 都市のゾーン取得範囲（getZoneRange）を通常13から999にする。 | 無し |
| UnitsAlwaysFast | Units Always Fast | ユニット常時高速 | 全ユニットの移動速度を20倍にする。 | 無し |
| OverlaySoundsAttached | Overlay Sounds Attached | 付随サウンド表示 | オブジェクトに付随するFMODサウンドの名前を発生位置にテキスト表示する。 | 無し |
| OverlaySounds | Overlay Sounds | サウンド表示 | 再生されたサウンド名を発生位置にテキスト表示する（記録も有効化）。 | 無し |
| OverlaySoundsActive | Overlay Sounds Active | 再生中サウンド表示 | 記録されたサウンドのうち再生中のものだけを緑色でテキスト表示する。 | 無し |
| OverlayActorCivs | Overlay Actor Civs | 文明ユニット情報表示 | 知性のある（sapient）表示中ユニットの名前・体力・ジョブ等をテキスト表示する。 | 無し |
| OverlayBoatTransport | Overlay Boat Transport | 船情報表示 | 全ての船ユニットにジョブ・タスク・タイマー等のデバッグテキストを表示する。 | 無し |
| OverlayActorMobs | Overlay Actor Mobs | モブ情報表示 | 知性を持たないユニットの頭上に、名前・体力・ジョブ・タスクなどのデバッグ文字を表示します。 | 無し |
| OverlayCursorActor | Overlay Cursor Actor | カーソル個体情報 | カーソルで最後に選択されたユニットに、名前・体力・ジョブ・タスクなどのデバッグ文字を表示します。 | 無し |
| OverlayActorFavoritesOnly | Overlay Actor Favorites Only | お気に入り情報 | お気に入りに登録されたユニットだけに、名前・体力・ジョブ・タスクなどのデバッグ文字を表示します。 | 無し |
| OverlayActorGroupLeaderOnly | Overlay Actor Group Leader Only | 軍隊長情報 | 軍隊の隊長であるユニットだけに、名前・体力・ジョブ・タスクなどのデバッグ文字を表示します。 | 無し |
| OverlayArmies | Overlay Armies | 軍隊情報表示 | 各軍隊の隊長の位置に、隊長名・軍隊ID・ユニット数・所属都市などのデバッグ文字を表示します。 | 無し |
| OverlayCivBuildings | Overlay Civ Buildings | 文明建物情報 | 都市の建物に、ID・状態・アニメーション状態・所有状態・居住数などのデバッグ文字を表示します。 | 無し |
| OverlayTrees | Overlay Trees | 木情報表示 | 木に分類される建物オブジェクトに、ID・状態・所有状態などのデバッグ文字を表示します。 | 無し |
| OverlayPlants | Overlay Plants | 植物情報表示 | 植物に分類される建物オブジェクトに、ID・状態・所有状態などのデバッグ文字を表示します。 | 無し |
| OverlayOtherBuildings | Overlay Other Buildings | その他建物情報 | 都市建物・木・植物以外の建物に、ID・状態・所有状態などのデバッグ文字を表示します。 | 無し |
| OverlayCity | Overlay City | 都市情報表示 | 各都市の中心に人口・建物数・危険状態・建設候補・ジョブ・タスクなどのデバッグ文字を表示します。建設候補の記録もこの項目が有効なときだけ行われます。 | 無し |
| OverlayCityTasks | Overlay City Tasks | 都市タスク情報 | 各都市の中心に、伐採・採掘・農作業などのタスク数と市民ジョブの充足状況を表示します。 | 無し |
| OverlayKingdom | Overlay Kingdom | 王国情報表示 | 各王国の首都に、人口・ユニット数・建物数・新しい王のタイマー・ジョブ・タスクなどのデバッグ文字を表示します。 | 無し |
| BoatPassengerLines | Boat Passenger Lines | 船乗客ライン | 輸送船の乗客予定者から、その船へ向かう黄色の線を描きます。 | 無し |
| BuildingResidents | Building Residents | 住居ライン | 表示中のユニットから、そのユニットの住居である建物へ線を描きます。 | 無し |
| Lovers | Lovers | 恋人ライン | 恋人同士のユニット間に線を描きます。王国や都市が違う場合は線が薄くなります。 | 無し |
| ShowMoneyIcons | Show Money Icons | 所持金アイコン | お金または戦利品を持っている生存ユニットの頭上に金貨アイコンを表示します。 | 無し |
| ShowKingdomIcons | Show Kingdom Icons | 王国アイコン | 所属王国にアイコン表示設定があるユニットの頭上に、その王国のアイコンを表示します。 | 無し |
| DeadUnits | Dead Units | 死亡ユニット表示 | 死亡しているユニットの位置に骸骨アイコンを表示します。 | 無し |
| DrawBadLinksDiag | Draw Bad Links Diag | 不良リンク診断 | マップリージョン同士の隣接リンクのうち、チャンク距離が離れすぎているものを線で描いて示します。 | 無し |
| UseCameraAspect | Use Camera Aspect | カメラ比率補正 | ズーム量に応じた描画切り替えのしきい値を、カメラの画面比率やピクセルサイズで補正します。既定で有効です。 | 無し |
| ScaleEffectEnabled | Scale Effect Enabled | ズーム縮小効果 | ズームアウト時の影の透明度変化など、縮小表示に伴う描画効果を有効にします。無効時はマップ表示で建物が描かれなくなります。 | 無し |
| LavaGlow | Lava Glow | 溶岩グロー | 既定で有効に設定されていますが、確認したコード内にこの項目を参照して描画を切り替える箇所がなく、効果は不明です。 | 無し |
| TesterLibs | Tester Libs | テスター読込 | 自動テスター用のジョブとタスクのライブラリを読み込み、設定があれば起動時に自動テストを開始できるようにします。 | 無し |
| ShowLayoutGroupGrid | Show Layout Group Grid | レイアウト格子 | UIのレイアウトグループの配置位置・アンカー・グリッド位置を色付きの枠で表示します。 | 無し |
| ShowHiddenStats | Show Hidden Stats | 隠しステータス | 通常は非表示のステータスも一覧に表示し、名前の前に[HIDDEN]を付けます。 | 無し |
| OverrideUnitShooting | Override Unit Shooting | 全遠距離射撃 | 左クリックした位置へ、カーソル下の個体を除く遠距離攻撃可能な全生存ユニットに一斉射撃させます。ただし確認したコードではこの処理を呼び出す箇所が見つかりませんでした。 | 無し |
| OverrideUnitWalking | Override Unit Walking | 歩行上書き | 確認したコード内にこの項目の使用箇所がなく、効果は不明です。 | 無し |
| IgnoreDamage | Ignore Damage | ダメージ無効 | ユニットが攻撃を受けてもダメージ処理を途中で打ち切り、体力が減らなくなります。 | 無し |
| DebugTooltipUI | Debug Tooltip U I | UI大量表示試験 | ワールド読み込み時に、パワーボタンとトグルボタンの複製を大量に並べたデバッグ用キャンバスを作成します。キャンセル操作で消去されます。 | 無し |
| DebugTooltipActorAI | Debug Tooltip Actor A I | 個体AI詳細表示 | ユニットのツールチップに、待機タイマー・タスク・アクション・ジョブ・市民ジョブ・各種ID・職業を追加表示します。 | 無し |
| DebugCityReproduction | Debug City Reproduction | 都市繁殖詳細 | 都市のツールチップに、独身者数・カップル数・男女比・潜在的な親の数・空腹や妊娠などの繁殖関連情報を追加表示します。 | 無し |
| DebugPowerBarTooltipTaxonomy | Debug Power Bar Tooltip Taxonomy | 分類表示 | パワーバーのユニットツールチップに、界・門・綱・目・科・属・種の分類情報を追加表示します。 | 無し |
| DebugPowerBarTooltipStartingCivMetas | Debug Power Bar Tooltip Starting Civ Metas | 初期文明特性 | パワーバーのユニットツールチップに、その種族の初期の言語・氏族・文化・宗教特性の一覧を追加表示します。 | 無し |
| DebugPowerBarTooltipSpeciesTraits | Debug Power Bar Tooltip Species Traits | 種族特性表示 | パワーバーのユニットツールチップに、種族・亜種・氏族・言語・文化・宗教の特性アイコンと基礎ステータスを追加表示します。 | 無し |
| DebugTownPlans | Debug Town Plans | 町計画デバッグ | 確認したコード内にこの項目の使用箇所がなく、効果は不明です。 | 無し |
| InspectObjectsOnClick | Inspect Objects On Click | クリックで調査 | クリックやタップで対象を選択して調査画面を開く操作を有効にします。無効にするとその操作は行われません。 | 無し |
| BenchAiEnabled | Bench Ai Enabled | AI計測有効 | AIアクションとAIタスクのベンチマーク表示を起動時から表示し、AIベンチマーク有効フラグを立てます。 | 無し |
| ArtForceSkinLeader | Art Force Skin Leader | リーダー姿強制 | 確認したコード内にこの項目の使用箇所がなく、効果は不明です。 | 無し |
| ArtForceSkinKing | Art Force Skin King | 王の姿強制 | 確認したコード内にこの項目の使用箇所がなく、効果は不明です。 | 無し |
| ArtForceSkinWarrior | Art Force Skin Warrior | 戦士姿強制 | 確認したコード内にこの項目の使用箇所がなく、効果は不明です。 | 無し |
| ArtForceSkinBaby | Art Force Skin Baby | 赤ちゃん姿強制 | 確認したコード内にこの項目の使用箇所がなく、効果は不明です。 | 無し |
| DebugFocusUnitTasks | Debug Focus Unit Tasks | 注目個体タスク | 確認したコード内にこの項目の使用箇所がなく、効果は不明です。 | 無し |
| DebugUnitHotkeys | Debug Unit Hotkeys | 個体デバッグキー | ユニット用デバッグホットキーを有効にします。Ctrl+Vでカーソル下の個体に出芽効果を付け、Nキーで選択ユニットを即死させます。 | 無し |
| DebugWindowHotkeys | Debug Window Hotkeys | 窓デバッグキー | 建物アセット画面を開いている間、キー操作で建物の影の位置や歪みを調整し、設定値をログに出力できるようにします。 | 無し |
| DebugMonolith | Debug Monolith | モノリス強制発動 | Ctrl+Mのホットキーを有効にし、押すと全てのモノリスに強制的にモノリスのアクションを実行させます。 | 無し |
| DebugButton | Debug Button | デバッグボタン | 画面上のデバッグボタンを表示します。言語画面ではデバッグ専用の言語ボタンも表示されます。 | 無し |
| ControlledUnitsAttackRaycast | Controlled Units Attack Raycast | 攻撃レイ表示 | ユニット操作中に左Shiftを押すと、操作ユニットからマウス位置までの攻撃レイキャスト経路をアイコンで表示します。 | 無し |
| GenerateNewMapOnMapLoadingError | Generate New Map On Map Loading Error | 読込失敗時再生成 | マップ読み込み中に例外が発生したら、エラーを記録して新しいマップを生成し直します。既定で有効です。 | 無し |
| DebugIdleSounds | Debug Idle Sounds | 待機音デバッグ | 確認したコード内にこの項目の使用箇所がなく、効果は不明です。 | 無し |
