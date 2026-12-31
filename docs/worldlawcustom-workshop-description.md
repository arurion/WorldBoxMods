# WorldLawCustom Workshop説明文案（未承認）

タイトル案: WorldLawCustom
タグ案: UI & QoL、Quality of Life、Utility、AI-Made（+ Mod は自動）

```text
WorldLawCustom splits the Gaia's Covenant world law into per-element switches. In the base game the covenant does more than block terrain damage: it also stops fire spread, grey goo spread, heat terraforming, lava solidifying, the grass seeds spell and rite world transformation. This mod lets you toggle each of those separately.

How it works:
[list]
[*]Enable per-element settings (off by default): while off, nothing changes and the world law works exactly as in the base game. While on, the switches below decide each element instead of the world law.
[*]Each element switch means "suppress this" and defaults to on, which is the same combination as the covenant being on. Turn the custom settings on and switch off only the exceptions you want.
[*]The reverse also works: keep the covenant off and suppress only one element (custom settings on, everything else off).
[/list]
Elements:
[list]
[*]Suppress terrain damage: terrain height damage from earthquakes, tornadoes, antimatter, heat, etc. is blocked, except on living or explodable tiles, as in the base game.
[*]Suppress fire spread: fire does not spread to neighbouring tiles. Existing fires still burn and go out as usual.
[*]Suppress grey goo spread: grey goo does not spread to neighbouring tiles. Its music then only plays while grey goo is visible on screen, as under the covenant.
[*]Suppress heat terraforming: high heat no longer turns soil and roads into sand or melts tiles into lava. Fire, building and unit heat damage stays as usual.
[*]Suppress lava solidifying: lava at its lowest level does not turn into hills when cooled or doused with water. The Forever Lava law still applies separately.
[*]Suppress grass seeds spell: the grass seeds spell (cast_grass_seeds) cannot be cast.
[*]Suppress rite world transformation: religion rites no longer transform part of the world into their transformation biome.
[/list]
Requirements:
[list]
[*]NeoModLoader (install it once by hand, following its Workshop page)
[*]Experimental Mode enabled in the game settings
[/list]
Notes:
[list]
[*]While the custom settings are on, toggling the Gaia's Covenant world law itself does not affect the elements above.
[*]Things the covenant never stopped stay unstopped: existing grey goo eating tiles into deep ocean, lava cooling step by step (only the final solidifying is covered), and heat igniting or damaging buildings and units.
[*]If AnarchyMod's "Ignore Gaia's Covenant" is also on, terrain damage always goes through; the other elements are unaffected.
[*]Supports all 38 languages of the base game. Translations other than English and Japanese are machine-translated.
[/list]
Source code: https://github.com/arurion/WorldBoxMods

[hr][/hr]
WorldLawCustomは、世界法則「ガイアの契約」を要素ごとのスイッチに分けるMODです。本体ではこの法則は地形ダメージを止めるだけでなく、火災の延焼、灰色粘液の拡散、熱による地形変化、溶岩の固化、草の種の魔法、宗教儀式による世界変容も止めています。このMODではそれらを個別にON/OFFできます。

使い方:
[list]
[*]細分指定を有効化（既定OFF）: OFFの間は何も変わらず、世界法則が本体どおり効きます。ONの間は世界法則の代わりに下のスイッチが各要素を決めます。
[*]要素ごとのスイッチは「抑制するかどうか」で、既定はすべてONです。これは法則ONと同じ組み合わせなので、細分指定をONにして例外にしたい要素だけOFFにしてください。
[*]逆もできます。法則OFFのまま1要素だけ抑えることもできます（細分指定ON、その要素以外OFF）。
[/list]
要素:
[list]
[*]地形ダメージを抑制: 地震・竜巻・反物質・熱などによる地形の高さへのダメージを止めます。生命タイルと爆発可能タイルは本体どおり例外です。
[*]火災の延焼を抑制: 火が隣のタイルへ燃え広がらなくなります。燃えている火自体は本体どおり燃えて消えます。
[*]灰色粘液の拡散を抑制: 灰色粘液が隣のタイルへ広がらなくなります。その音楽は画面内に灰色粘液が見えるときだけ流れます。
[*]熱による地形変化を抑制: 高温で土や道路が砂になったり、タイルが溶岩に溶けたりしなくなります。火災や建物・ユニットへの熱ダメージは本体どおりです。
[*]溶岩の固化を抑制: 最も低い段階の溶岩が、冷やされたり水をかけられたりしても丘に変わらなくなります。「永遠の溶岩」法則は別に効きます。
[*]草の種の魔法を抑制: 草の種の魔法（cast_grass_seeds）が使えなくなります。
[*]儀式による世界変容を抑制: 宗教の儀式で世界の一部が変容バイオームに変わらなくなります。
[/list]
必要環境:
[list]
[*]NeoModLoader（初回のみ、Workshopページの手順で手動導入してください）
[*]ゲーム設定のExperimental Modeを有効化
[/list]
注意点:
[list]
[*]細分指定がONの間、世界法則「ガイアの契約」自体のON/OFFは上記要素に影響しません。
[*]本体でも法則で止まらないものは止まりません。既存の灰色粘液がタイルを食べて深海化する処理、溶岩の段階的な冷却（対象は最下段の固化のみ）、熱による発火や建物・ユニットへのダメージは本体どおりです。
[*]AnarchyModの「ガイアの契約を無視」を同時にONにすると、地形ダメージは常時通るようになります。他の要素には影響しません。
[*]本体の対応言語38言語すべてに対応しています。英語・日本語以外は機械翻訳水準です。
[/list]
ソースコード: https://github.com/arurion/WorldBoxMods

[hr][/hr][b]AI Content Disclosure (AI-Made):[/b]
This mod utilizes generative AI for:
[b]•[/b] Code / Logic
[b]•[/b] Textures / Sprites
[b]•[/b] Translations / Text
```
