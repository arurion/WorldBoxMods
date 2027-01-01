# SpeedControl Workshop説明文案（未承認）

タイトル案: SpeedControl
タグ案: UI & QoL、Quality of Life、Utility、AI-Made（+ Mod は自動）

```text
SpeedControl adds custom speed steps to the WorldBox clock button cycle. You type the multiplier yourself: 0 freezes the simulation, 0.1 is slow motion, 7.5 sits between x5 and x10, and 100 or more goes beyond the debug-only x40. The effective speed is capped at x1000 by default; an optional setting removes the cap after a warning confirmation.

By default two steps are added, x0.1 and x100, so the cycle becomes:
x0.1, x0.5, x1, x2, x3, x4, x5, x10, x15, x20, x40, x100
(The debug-only x40 also becomes reachable while this mod is enabled.)

How it works:
[list]
[*]Up to 3 custom slots in the mod settings. Type any multiplier (0, 0.1, 7.5, 100, 1000, x100 and 1e3 also work). Leave a slot empty to disable it.
[*]Custom steps are inserted into the cycle in multiplier order, so slow motion goes before x0.5 and high speeds go after x20.
[*]High multipliers use the same method as the vanilla x40 (20x elapsed time, repeated simulation steps): x100 runs 5 steps per frame, x1000 runs 50.
[*]Ctrl+mouse wheel adjusts the speed in fine steps: 0.1 steps below x1, then 1 step at a time up to x100. Going below x0.1 pauses the game (same as the pause button); scrolling up resumes at x0.1. Ctrl+Shift+wheel keeps the vanilla step switching.
[*]The official clock speed panel gains a fine-adjustment bar on top: current speed, - / + buttons (hold to repeat) and a slider from x0 to x100 including slow motion. Custom speed buttons sit next to the vanilla presets. Nothing is shown permanently. Above x100, use the custom speed slots.
[*]The effective speed is capped at x1000 by default so extreme values do not freeze the game. The "Remove speed limits" setting removes the cap after a warning confirmation; extreme multipliers can freeze the game.
[*]Optional render skipping while the effective speed is above x20 (renders every third frame) to help frame rate at very high multipliers.
[*]Turning the mod off in the settings restores the vanilla speed cycle.
[/list]
Requirements:
[list]
[*]NeoModLoader (install it once by hand, following its Workshop page)
[*]Experimental Mode enabled in the game settings
[/list]
Notes:
[list]
[*]Warning: if the speed is too high, the simulation calculations cannot keep up and life can die out. Do not raise the multiplier too far on worlds you care about.
[*]Large multipliers are heavy: each frame simulates that much time, so frame rate drops, and extreme values can make the game appear frozen. Lower the value, or restart the game if it stops responding. Speed is not stored in saves, so removing the mod does not break saves.
[*]While a window is open, the base game limits simulation to one step per frame, so very high speeds run slower than their multiplier (same as vanilla x40).
[*]Supports all 38 languages of the base game. Translations other than English and Japanese are machine-translated.
[/list]
Source code: https://github.com/arurion/WorldBoxMods

[hr][/hr]
SpeedControlは、WorldBoxの時計ボタンの速度切り替えに、倍率を自分で指定できるカスタム速度の段を追加するMODです。0でシミュレーション停止、0.1でスローモーション、7.5ならx5とx10の間、100以上はデバッグ専用のx40を超える速さになります。実効倍率は既定でx1000で頭打ちになり、任意設定で警告確認のうえ頭打ちを外せます。

既定ではx0.1とx100の2段が追加され、速度の並びは次のようになります。
x0.1、x0.5、x1、x2、x3、x4、x5、x10、x15、x20、x40、x100
（このMODが有効な間は、デバッグ専用のx40も選べます）

仕組み:
[list]
[*]MOD設定にカスタム枠が3つあります。倍率を自由に入力できます（0、0.1、7.5、100、1000のほか、x100や1e3のような書き方も可）。空欄にするとその枠は無効になります。
[*]カスタム段は倍率順に並びへ差し込まれます。スローモーションはx0.5の前、高速はx20の後に入ります。
[*]高速側は本体x40と同じ方式（経過時間20倍×シミュレーション更新の繰り返し）です。x100なら1フレーム5回、x1000なら50回更新します。
[*]Ctrl+マウスホイールで倍率を細かく増減できます。x1未満は0.1刻み、それ以上はx100まで1刻みです。x0.1からさらに下げると一時停止（本体の一時停止ボタンと同じ）になり、上へ回すとx0.1で再開します。Ctrl+Shift+ホイールでは本体どおり段送りになります。
[*]公式の速度選択パネルの上段に1刻み調整バーが付きます。現在倍率表示と− / ＋ボタン（長押しで連打可）、スライダー（x0〜x100、スローモーション域も調整可）で調整でき、カスタム速度ボタンは公式プリセットの横に並びます。常時表示はしません。x100を超える倍率はカスタム速度枠を使ってください。
[*]実効倍率は既定でx1000で頭打ちにし、極端な値でゲームが固まらないようにしています。設定「制限を解除」を警告確認のうえでONにすると頭打ちを外せます。極端な倍率ではゲームが固まることがあります。
[*]任意で、実効倍率がx20を超えている間だけ描画を3フレームに1回へ間引けます。超高速時のフレームレート改善用です。
[*]設定でOFFにすると、本体の速度切り替えに戻ります。
[/list]
必要環境:
[list]
[*]NeoModLoader（初回のみ、Workshopページの手順で手動導入してください）
[*]ゲーム設定のExperimental Modeを有効化
[/list]
注意点:
[list]
[*]注意: 速度を速くしすぎるとシミュレーション計算が追いつかず、生命が死に絶えることがあります。大事なワールドでは倍率を上げすぎないでください。
[*]大きな倍率は重くなります。1フレームでその分を計算するためフレームレートが下がり、極端な倍率ではゲームが止まったように見えることがあります。その場合は倍率を下げるか、反応がなければ再起動してください。速度はセーブに保存されないため、MODを外してもセーブは壊れません。
[*]ウィンドウを開いている間は本体の仕様で更新が1フレーム1回に制限されるため、超高速は倍率どおりにはなりません（本体のx40も同じです）。
[*]本体の対応言語38言語すべてに対応しています。英語・日本語以外は機械翻訳水準です。
[/list]
ソースコード: https://github.com/arurion/WorldBoxMods

[hr][/hr][b]AI Content Disclosure (AI-Made):[/b]
This mod utilizes generative AI for:
[b]•[/b] Code / Logic
[b]•[/b] Textures / Sprites
[b]•[/b] Translations / Text
(in compliance with Steam Workshop guidelines)
[hr][/hr]
```
