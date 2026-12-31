# AnarchyMod Workshop説明文案（未承認）

タイトル案: AnarchyMod
タグ案: UI & QoL、Quality of Life、Utility、AI-Made（+ Mod は自動）
公開時メモ: Steam Workshop公開時にNeoModLoaderへの依存指定を行う（現時点では未指定）。v0.4.0で建造物コンストラクタ等のツールはBuilderToolsへ分離済みで、本MOD単体でも配置ルール緩和は働く。

```text
AnarchyMod relaxes WorldBox placement and limit rules, one rule at a time, in the spirit of the Anarchy mods for Cities: Skylines. Every rule is a toggle in the mod settings.

Default rules:
[list]
[*]Stack buildings: place any number of buildings on the same tile, including on top of flora. Existing buildings and flora are not destroyed.
[*]Stack flora: bushes, trees and flowers can also be stacked any number of times, including on top of buildings.
[*]Ignore spacing: the rule that keeps certain buildings apart is disabled.
[/list]
Optional rules (off by default):
[list]
[*]Ignore terrain limits: liquid, blocks, lava, fire and farm ground no longer block placement. Docks no longer need a shoreline.
[*]Ignore biome limits: biome growth tags and adaptation tags are ignored.
[*]Ignore territory limits: city AI may build outside its territory and on other islands.
[*]Ignore zone limits / global limits: per-zone, radius and unique-building limits are ignored.
[*]Protect buildings from terraforming: changing the terrain no longer ruins or destroys buildings and flora on it.
[*]Ignore population limits: subspecies population limits and the 100-population world law no longer stop reproduction.
[*]Apply to city AI: the relaxations also apply to city AI construction. By default only player placement is affected.
[/list]
The building constructor, demolish-by-kind, move and road brush tools moved to the separate BuilderTools mod in v0.4.0. BuilderTools works on its own under vanilla rules; used together with AnarchyMod, these settings apply to its placement too.

Requirements:
[list]
[*]NeoModLoader (install it once by hand, following its Workshop page)
[*]Experimental Mode enabled in the game settings
[/list]
Notes:
[list]
[*]The game can only reference one building per tile, so clicking a tile selects the last placed building. Stacked buildings all exist, render and function.
[*]Stacked saves load safely even if stacking is turned off later.
[*]Natural flora growth, spreading and farmer planting stay vanilla.
[*]Supports all 38 languages of the base game. Translations other than English and Japanese are machine-translated.
[/list]
Source code: https://github.com/arurion/WorldBoxMods

[hr][/hr]
AnarchyModは、Cities: SkylinesのAnarchy MODと同じ考え方で、WorldBoxの配置・上限ルールをルールごとに緩めるMODです。すべてのルールはMOD設定でON/OFFできます。

既定のルール:
[list]
[*]建物の重ね置き: 同じタイルに何個でも建物を重ねられます。植物の上にも置け、既存の建物や植物は壊れません。
[*]植物の重ね置き: 茂み・木・花なども何個でも重ねられ、建物の上にも置けます。
[*]近接間隔の無視: 建物同士を離す間隔ルールを無効化します。
[/list]
任意のルール（既定OFF）:
[list]
[*]地形制限の無視: 水上・ブロック・溶岩・火災・農地などの制限を緩めます。港も水辺でなくてよくなります。
[*]バイオーム制限の無視: バイオーム生育タグ・適応タグを無視します。
[*]領地制限の無視: 都市AIが領地外・他島にも建てられます。
[*]ゾーン上限・全体上限の無視: ゾーンあたり・半径内・ユニーク建物の上限を無視します。
[*]地形改変から建物を守る: 地形を変えても建物・植物が廃墟化・破壊されません。
[*]人口上限の無視: 亜種の人口上限と人口100人法則で繁殖が止まらなくなります。
[*]都市AIにも適用: 緩和を都市AIの建築にも適用します。既定はプレイヤー配置のみです。
[/list]
建造物コンストラクタ・種類別取り壊し・移動・道路ブラシのツールは、v0.4.0で別MOD「BuilderTools」へ分離しました。BuilderToolsは単体でも通常ルール下で動き、AnarchyModと併用するとコンストラクタ配置にも上記の設定が効きます。

必要環境:
[list]
[*]NeoModLoader（初回のみ、Workshopページの手順で手動導入してください）
[*]ゲーム設定のExperimental Modeを有効化
[/list]
注意点:
[list]
[*]本体はタイルごとに建物を1件しか参照できないため、クリック選択は最後に置いた建物が対象になります。重なった建物自体はすべて存在し、描画・機能します。
[*]重ね置きをOFFに戻しても、重なったセーブは建物を失わずに読み込めます。
[*]植物の自然発生・繁殖・農民の作付けは本体のままです。
[*]本体の対応言語38言語すべてに対応しています。英語・日本語以外は機械翻訳水準です。
[/list]
ソースコード: https://github.com/arurion/WorldBoxMods

[hr][/hr][b]AI Content Disclosure (AI-Made):[/b]
This mod utilizes generative AI for:
[b]•[/b] Code / Logic
[b]•[/b] Textures / Sprites
[b]•[/b] Translations / Text
```
