# BuilderTools Workshop説明文案（未承認）

タイトル案: BuilderTools
タグ案: UI & QoL、Quality of Life、Utility、AI-Made（+ Mod は自動）
公開時メモ: Steam Workshop公開時にNeoModLoaderへの依存指定を行う（現時点では未指定）。AnarchyModへの依存指定は行わない（任意の併用）。

```text
BuilderTools adds building tools to a "Builder" tab in the god powers bar: a building constructor, demolish by kind, move building, and a road brush. It works on its own under vanilla placement rules, and has no settings of its own.

Tools:
[list]
[*]Building constructor: pick any building or flora kind from an icon grid (city buildings grouped by civilization, in building-purpose order) and click a tile to place it. Placement follows vanilla rules (occupancy, spacing, terrain, biome, flora zone/radius limits and global limits).
[*]Demolish by kind: pick a kind and click a tile to demolish matching buildings or flora, topmost first, one per click. Category buttons demolish all matching at once: all, buildings only, flora only, or city buildings only.
[*]Move building: click a building or flora to pick it up, then click a tile to move it there. Its city follows the destination zone. The destination goes through the same placement check as constructor placement, so under vanilla rules it cannot be moved onto water or onto an existing building.
[*]Road brush: paint road tiles anywhere, including over water, mountains and buildings.
[/list]
Used together with AnarchyMod, its rule relaxations (stacking, spacing, terrain, biome, zone and global limits) apply to constructor placement and moving, and demolish can target every stacked building by kind. AnarchyMod is not required.

Requirements:
[list]
[*]NeoModLoader (install it once by hand, following its Workshop page)
[*]Experimental Mode enabled in the game settings
[/list]
Notes:
[list]
[*]A building's city is decided by the zone of the tile it sits on, as in vanilla: inside a city zone it belongs to that city, outside it belongs to none.
[*]Placing a unique building beyond its global limit destroys the oldest one, as in vanilla (unless AnarchyMod's global-limit toggle is on).
[*]Supports all 38 languages of the base game. Civilization names use the base game's official names; building kind names are provided in English and Japanese, with official translations used where available and English otherwise.
[/list]
Source code: https://github.com/arurion/WorldBoxMods

[hr][/hr]
BuilderToolsは、神の力タブ列の「ビルダー」タブに建造物コンストラクタ・種類別取り壊し・移動・道路ブラシを追加するMODです。単体でも通常ルール下で動き、設定項目はありません。

ツール:
[list]
[*]建造物コンストラクタ: 建物・植物の種類をアイコン格子（都市建物は種族別・用途順）で選んで、クリックしたタイルへ配置します。配置判定は本体どおりです（占有・近接間隔・地形・バイオーム・植物のゾーン/半径上限・全体上限）。
[*]種類別取り壊し: 種類を選んでクリックしたタイルの該当分を、上に置かれたものから1クリックに1件ずつ取り壊します。「すべて」「建物のみ」「植物のみ」「都市建物のみ」のカテゴリ指定は該当分をまとめて取り壊します。
[*]移動: 建物や植物をクリックして持ち上げ、別のタイルをクリックして移せます。所属都市は移動先のゾーンに従います。移動先はコンストラクタ配置と同じ配置判定を通るため、通常ルールでは海上や既存建物の上には移せません。
[*]道路ブラシ: 水上・山・建物の上にも道路を引けます。
[/list]
AnarchyModと併用すると、その制限解除（重ね置き・近接間隔・地形・バイオーム・ゾーン上限・全体上限）がコンストラクタ配置と移動に効き、取り壊しは重なった全件を種類で絞り込めます。AnarchyModは必須ではありません。

必要環境:
[list]
[*]NeoModLoader（初回のみ、Workshopページの手順で手動導入してください）
[*]ゲーム設定のExperimental Modeを有効化
[/list]
注意点:
[list]
[*]建物の所属都市は本体仕様で置いたタイルのゾーンから決まります。都市のゾーン内に置けばその都市の建物になり、ゾーン外では無所属になります。
[*]全体上限のある建物を上限を超えて配置すると、本体どおり一番古いものが壊れます（AnarchyModの全体上限無視がONの場合は除きます）。
[*]本体の対応言語38言語すべてに対応しています。種族名は本体の公式名を使い、建物種名は日本語・英語を用意し、他言語では公式訳があるものはそれを、無いものは英語名を表示します。
[/list]
ソースコード: https://github.com/arurion/WorldBoxMods

[hr][/hr][b]AI Content Disclosure (AI-Made):[/b]
This mod utilizes generative AI for:
[b]•[/b] Code / Logic
[b]•[/b] Textures / Sprites
[b]•[/b] Translations / Text
```
