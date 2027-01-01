# AllEditor Workshop説明文案（未承認）

タイトル案: AllEditor
タグ案: UI & QoL、Quality of Life、Utility、AI-Made（+ Mod は自動）

```text
AllEditor is an editor mod for WorldBox. Editing is done inside the game's own screens.

How it works:
[list]
[*]Double-click a displayed number on a detail screen to edit it in place.
[*]Official editor screens (traits, equipment, genes, world laws) get a "Force edit" ON/OFF toggle at the top. With it on, locked (not yet unlocked), species-restricted and opposing traits can be applied, equipment can be given to species that normally cannot equip it, and genes can be placed in amplifier and void loci.
[*]A pencil "Edit" tab is added to detail screens (unit, subspecies, kingdom, city, culture, religion, clan, language, alliance, army, family, war, plot, item). The plot screen is the exception: instead of a pencil tab, it gets a collapsible panel with a standalone pencil button. It covers what the official screens do not: affiliation changes, profession and job fixing, deletion prevention, city resources and food stocks, warehouse equipment, diplomacy and wars, and more.
[*]City resource and food panels get a "+" button that opens the corresponding stock editor.
[/list]
Requirements:
[list]
[*]NeoModLoader (install it once by hand, following its Workshop page)
[*]Experimental Mode enabled in the game settings
[/list]
Notes:
[list]
[*]Edits are saved into your world save. Back up your save before editing if you may want to revert.
[*]Force edit is on by default (it can be turned off in the mod settings and per screen). While it is on, locked content is treated as unlocked, which can also affect random grants and spawn candidates.
[*]In trait, equipment and gene grids, locked items are darkened, forced selections have a red frame, and normally unassignable items have a warning-colored frame.
[*]Direct number editing is always available regardless of the force edit setting.
[*]Supports all 38 languages of the base game. Translations other than English and Japanese are machine-translated.
[*]Can be used together with Sandbox. If both mods edit the same stat, the values combine.
[/list]
Source code: https://github.com/arurion/WorldBoxMods

[hr][/hr]
AllEditorはWorldBoxの編集MODです。編集は本体の画面の中で完結します。

使い方:
[list]
[*]詳細画面に表示されている数値をダブルクリックすると、その場で編集できます。
[*]特徴・装備・遺伝子・世界法則などの公式エディタ画面には「強制編集」ON/OFFトグルが付きます。ONでは、ロックされていた項目、種族限定・未解放・対立する特徴、装備不可種族への装備、増幅座・空虚座への遺伝子配置などができます。
[*]各詳細画面（ユニット・亜種・王国・都市・文化・宗教・派閥・言語・同盟・軍団・家族・戦争・陰謀・アイテム）に鉛筆アイコンの「編集」タブが追加されます。ただし陰謀画面は鉛筆タブではなく、折りたたみパネルと単独の鉛筆ボタンで編集します。所属付け替え、職業・仕事の固定、削除防止、都市の資源・食料の在庫、倉庫装備、外交・戦争など、公式画面に無い項目を編集できます。
[*]都市の資源欄・食料欄の「+」ボタンから、それぞれの在庫エディタへ直接飛べます。
[/list]
必要環境:
[list]
[*]NeoModLoader（初回のみ、Workshopページの手順で手動導入してください）
[*]ゲーム設定のExperimental Modeを有効化
[/list]
注意点:
[list]
[*]編集結果はセーブに残ります。元に戻す可能性がある場合は、編集前にセーブのバックアップを取ってください。
[*]強制編集は既定でONです（MOD設定と画面ごとのトグルでOFFにできます）。ON中は未解禁要素が解禁済み扱いになり、ランダム付与やスポーン候補にも波及する場合があります。
[*]特徴・装備・遺伝子の格子では、未解放の項目は暗く表示され、強制選択中は赤枠、通常付けられない項目は警告色の枠で示されます。
[*]数値の直接編集は、強制編集の設定によらず常時有効です。
[*]本体の対応言語38言語すべてに対応しています。英語・日本語以外は機械翻訳水準です。
[*]Sandboxと併用できます。同じステータスを両方で編集した場合は値が合成されます。
[/list]
ソースコード: https://github.com/arurion/WorldBoxMods

[hr][/hr][b]AI Content Disclosure (AI-Made):[/b]
This mod utilizes generative AI for:
[b]•[/b] Code / Logic
[b]•[/b] Textures / Sprites (icon)
[b]•[/b] Translations / Text
(in compliance with Steam Workshop guidelines)
[hr][/hr]
```

## README更新案（公開時に追記する分）

- 見出し直下にWorkshopリンクと必要環境（WorldBox 0.51.2確認、NML v1.2.1以降推奨）
- 導入方法をWorkshop購読手順（NML初回手動導入＋Experimental Mode＋購読）と手動導入の併記に
- ライセンス節（MIT）・AI生成明記・対応言語は監査修正で先行追加済み
