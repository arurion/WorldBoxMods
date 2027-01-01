using System;
using System.Collections.Generic;
using System.Reflection;
using NeoModLoader.General;
using NeoModLoader.General.UI.Tab;
using NeoModLoader.General.UI.Window;
using NeoModLoader.General.UI.Window.Layout;
using NeoModLoader.General.UI.Window.Utils.Extensions;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BuilderTools
{
    /// <summary>
    /// 建造物の配置・種類別取り壊し・移動・道路ブラシ・鍬の
    /// ツール群。
    /// AnarchyMod から分離したもので、単体でも通常ルール下で動く。
    ///
    /// 入口は神の力タブ列の専用タブ「ビルダー」に置き、ボタンから
    /// アイコン格子の選択ウィンドウを開く。種類を選ぶとその種類専用の
    /// 神の力が選択され、マップをクリックしたタイルへ配置／取り壊しが
    /// 行われる。名前はツールチップで出す。
    ///
    /// 配置は本体の BuildingManager.addBuilding(pCheckForBuild: true) を
    /// 通り、本体が canBuildFrom(tile, asset, null) で判定する
    /// （都市AI文脈ではないプレイヤー配置）。そのため単体では本体どおりの
    /// 配置判定になり、AnarchyMod 併用時はその重ね置き・近接間隔・
    /// 地形・バイオーム・ゾーン上限・全体上限の設定が自然に効く。
    /// AnarchyMod への参照は持たない（ハード依存なし）。重なった建物の
    /// 列挙だけ、AnarchyMod が居ればその重なり台帳をリフレクションで
    /// 読むソフト連携にする（居なければタイル参照の1件だけが対象）。
    ///
    /// 所属都市は本体仕様でタイルのゾーンから決まる（Building.city は
    /// current_tile.zone.city）。都市のゾーン内に置けばその都市の建物に
    /// なり、ゾーン外では放棄状態（野生王国 abandoned）になる
    /// （下記 BuildingKingdomPatch 参照）。保存される所属フィールドは
    /// 無いため、設定での切り替えは設けていない。
    ///
    /// 取り壊しは種類（建物アセット）で絞れる。AnarchyMod 併用で
    /// 重なっている場合は重なり台帳の全件から該当種類を探し、
    /// 一番上に置かれたものから1クリックに1件ずつ取り壊す。
    /// 「すべて」「建物のみ」「植物のみ」「都市建物のみ」は
    /// そのタイルの該当分をまとめて取り壊す。
    /// </summary>
    internal static class BuilderToolset
    {
        internal const string BuildPrefix = "builder_build_";
        internal const string DemolishPrefix = "builder_demolish_";
        private const string BuildWindowId = "builder_build_window";
        private const string DemolishWindowId = "builder_demolish_window";

        internal static void Init()
        {
            // 1件失敗しても残りのウィンドウ・ボタン・タブまで止めない
            TryInit(() => BuildSelectorWindow.CreateWindow(
                BuildWindowId, "builder_build_tool"));
            TryInit(() => DemolishSelectorWindow.CreateWindow(
                DemolishWindowId, "builder_demolish_tool"));

            PowerButton buildButton = null;
            PowerButton demolishButton = null;
            PowerButton moveButton = null;
            PowerButton roadButton = null;
            PowerButton fieldButton = null;
            TryInit(() => buildButton = PowerButtonCreator.CreateWindowButton(
                "builder_build_tool", BuildWindowId, Icon("ui/Icons/iconCity")));
            TryInit(() => demolishButton = PowerButtonCreator.CreateWindowButton(
                "builder_demolish_tool", DemolishWindowId, Icon("ui/Icons/iconAxe")));
            TryInit(() =>
            {
                GodPower movePower = EnsurePower("builder_move_tool",
                    () => LocText("builder_move_tool", "Move building"),
                    () => LocText("builder_move_tool_description",
                        "Click a building or flora to pick it up, then click a tile to move it there."),
                    MoveBuilding);
                // 掴み判定はクリックしたタイル一点だけにする。
                // circ_1 は十字5タイルに click_power_action が呼ばれ、
                // 掴んだ直後に隣タイルへ置いてしまうため circ_0（1タイル）。
                movePower.force_brush = "circ_0";
                moveButton = PowerButtonCreator.CreateGodPowerButton(
                    "builder_move_tool", Icon("ui/Icons/iconGodFinger"));
            });
            TryInit(() =>
            {
                GameObject hint = new GameObject("BuilderToolsMoveHint");
                hint.AddComponent<MoveHintOverlay>();
                UnityEngine.Object.DontDestroyOnLoad(hint);
            });
            TryInit(() =>
            {
                GodPower roadPower = EnsurePower("builder_road_tool",
                    () => LocText("builder_road_tool", "Road brush"),
                    () => LocText("builder_road_tool_description",
                        "Paint road tiles anywhere, including over water and mountains."),
                    PaintRoad);
                roadPower.force_brush = null;
                roadPower.show_tool_sizes = true;
                roadPower.hold_action = true;
                // 表示されるブラシ範囲全体へ塗る。click_power_action は
                // 中心タイルに1回だけ呼ばれるため、ブラシ用アクションで
                // 現在のブラシ形状を走査する（本体の loopWithCurrentBrush
                // と同じ考え方）。表示と実際の配置範囲を一致させる。
                roadPower.click_power_action = null;
                roadPower.click_power_brush_action = PaintRoadBrush;
                roadButton = PowerButtonCreator.CreateGodPowerButton(
                    "builder_road_tool", Icon("ui/Icons/citizen_jobs/iconCitizenJobRoadBuilder"));
            });
            TryInit(() =>
            {
                GodPower fieldPower = EnsurePower("builder_field_tool",
                    () => LocText("builder_field_tool", "Hoe"),
                    () => LocText("builder_field_tool_description",
                        "Till farm fields with a hoe so wheat can be planted on them. Only farmable terrain (soil, grass and the like) can be painted, and tiles with buildings are skipped. With AnarchyMod's ignore-terrain setting on, the terrain restriction is lifted."),
                    PaintField);
                fieldPower.force_brush = null;
                fieldPower.show_tool_sizes = true;
                fieldPower.hold_action = true;
                // 道路ブラシと同じく、表示されるブラシ範囲全体へ塗る
                fieldPower.click_power_action = null;
                fieldPower.click_power_brush_action = PaintFieldBrush;
                fieldButton = PowerButtonCreator.CreateGodPowerButton(
                    "builder_field_tool", HoeIcon());
            });
            try
            {
                PowersTab tab = TabManager.CreateTab("builder", "builder_tab",
                    "builder_tab_description", Icon("ui/Icons/iconCity"));
                tab.SetLayout(new List<string> { "builder_tools" });
                if (buildButton != null)
                {
                    tab.AddPowerButton("builder_tools", buildButton);
                }
                if (demolishButton != null)
                {
                    tab.AddPowerButton("builder_tools", demolishButton);
                }
                if (moveButton != null)
                {
                    tab.AddPowerButton("builder_tools", moveButton);
                }
                if (roadButton != null)
                {
                    tab.AddPowerButton("builder_tools", roadButton);
                }
                if (fieldButton != null)
                {
                    tab.AddPowerButton("builder_tools", fieldButton);
                }
                tab.UpdateLayout();
            }
            catch (Exception)
            {
                // 専用タブを作れない環境では「その他」タブ末尾へ置く
                PowersTab other = PowerButtonCreator.GetTab("other");
                if (other != null)
                {
                    if (buildButton != null)
                    {
                        PowerButtonCreator.AddButtonToTab(buildButton, other);
                    }
                    if (demolishButton != null)
                    {
                        PowerButtonCreator.AddButtonToTab(demolishButton, other);
                    }
                    if (moveButton != null)
                    {
                        PowerButtonCreator.AddButtonToTab(moveButton, other);
                    }
                    if (roadButton != null)
                    {
                        PowerButtonCreator.AddButtonToTab(roadButton, other);
                    }
                    if (fieldButton != null)
                    {
                        PowerButtonCreator.AddButtonToTab(fieldButton, other);
                    }
                }
            }
        }

        private static void TryInit(Action action)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                Debug.LogError("[BuilderTools] Failed to init tool part: " + e);
            }
        }

        internal static Sprite Icon(string path)
        {
            try
            {
                Sprite sprite = SpriteTextureLoader.getSprite(path);
                if (sprite != null)
                {
                    return sprite;
                }
            }
            catch (Exception)
            {
                // フォールバックへ
            }
            try
            {
                return SpriteTextureLoader.getSprite("ui/icons/iconQuestionMark");
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static Sprite _hoeIcon;

        /// <summary>鍬アイコン。ユーザーが渡した280×280の
        /// ドット絵を、10×10ピクセル単位の最近傍で他のパワー
        /// アイコンと同じ28×28へ縮小したもの。透過と色は元のまま。
        /// 生成に失敗したら農民ジョブアイコンへ落とす。</summary>
        internal static Sprite HoeIcon()
        {
            if (_hoeIcon != null)
            {
                return _hoeIcon;
            }
            try
            {
                string[] rows =
                {
                "............................",
                "............................",
                "............................",
                "............................",
                "............................",
                ".............AB..CD.........",
                "............AABBEFD.........",
                ".............ABBGDGG........",
                ".............ABBBBGGG.......",
                "..............AGGGGGGG......",
                ".............EAGGGGGGG......",
                "............EDAGGGHHGGG.....",
                "...........CFD.HHHHHHHG.....",
                "..........CFD..AIIIJJHH.....",
                ".........CFD.....IIJJJK.....",
                "........CFD..........JJK....",
                ".......CFD..................",
                "......CFD...................",
                ".....CFD....................",
                "....CFD.....................",
                "...CFD......................",
                "...FD.......................",
                "............................",
                "............................",
                "............................",
                "............................",
                "............................",
                "............................",
                };
                Texture2D texture = new Texture2D(28, 28,
                    TextureFormat.RGBA32, false);
                texture.filterMode = FilterMode.Point;
                texture.anisoLevel = 0;
                for (int y = 0; y < 28; y++)
                {
                    for (int x = 0; x < 28; x++)
                    {
                        texture.SetPixel(x, 27 - y,
                            HoePixel(rows[y][x]));
                    }
                }
                texture.Apply();
                _hoeIcon = Sprite.Create(texture,
                    new Rect(0f, 0f, 28f, 28f),
                    new Vector2(0.5f, 0.5f), 1f);
                return _hoeIcon;
            }
            catch (Exception)
            {
                return Icon("ui/Icons/citizen_jobs/iconCitizenJobFarmer");
            }
        }

        private static Color32 HoePixel(char c)
        {
            switch (c)
            {
                case 'A': return new Color32(142, 149, 158, 255);
                case 'B': return new Color32(71, 76, 84, 255);
                case 'C': return new Color32(222, 160, 96, 255);
                case 'D': return new Color32(94, 56, 27, 255);
                case 'E': return new Color32(188, 124, 68, 255);
                case 'F': return new Color32(145, 90, 46, 255);
                case 'G': return new Color32(56, 59, 66, 255);
                case 'H': return new Color32(172, 182, 189, 255);
                case 'I': return new Color32(206, 216, 222, 255);
                case 'J': return new Color32(234, 242, 245, 255);
                case 'K': return new Color32(255, 255, 255, 255);
                default: return new Color32(0, 0, 0, 0);
            }
        }

        /// <summary>選択肢に出す建物アセット（テンプレートを除く）。</summary>
        internal static List<BuildingAsset> SelectableAssets()
        {
            List<BuildingAsset> assets = new List<BuildingAsset>();
            foreach (BuildingAsset asset in AssetManager.buildings.list)
            {
                if (asset == null || string.IsNullOrEmpty(asset.id) ||
                    asset.id.StartsWith("$"))
                {
                    continue;
                }
                assets.Add(asset);
            }
            assets.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
            return assets;
        }

        // ---- カテゴリと名前（種族別区分＋多言語表示） ----
        //
        // 都市建物は種族（文明）別に分ける。区分の根拠は本体の
        // BuildingAsset.civ_kingdom（建築様式 ArchitectureAsset の id。
        // 古典4文明 human/orc/elf/dwarf と、生成文明 civ_* の全てに
        // 入っている）。種族セクション内は用途順（テント→家→ホール→
        // 神殿→図書館→市場→兵舎→監視塔→漁港→港→風車）に並べ、
        // 用途はツールチップ名にも入るため、種族と用途の両方で
        // 探せる。種族に属さない都市建物（焚き火・井戸・像・備蓄庫・
        // 鉱山・訓練用ダミー等、civ_kingdom が空）は「共通の都市建物」、
        // それ以外は本体の BuildingType で木・植物・食料系・鉱物・
        // 自然・その他に分ける。
        //
        // 名前表示: 本体ロケールに建物個別の名前キーは無い
        // （house_human_0 等のキーは存在しないことを実データで確認）。
        // そのため次の順で組み立てる。
        //   1. 公式キー（building_<id> / <id>）があればそれを使う
        //      （beehive、wheat、volcano 等の一部は公式名がある）
        //   2. 文明建物は「種族名（公式キー civ_kingdom 自体、無ければ
        //      civ_ を外したキー）＋建物種名（自前ロケール
        //      builder_kind_*。ja/en 以外では公式 tech_building_* が
        //      あればそちらを優先）＋段階番号」を
        //      builder_name_format で合成する
        //   3. それ以外は自前ロケール builder_asset_<id>
        //   4. どれも無ければ id をそのまま出す（英語フォールバック）
        // 種族名は公式キーなので38言語で公式名が出る。建物種名と
        // 個別名は ja/en を用意し、他言語は公式キー優先＋英語
        // フォールバックになる。
        //
        // ツールチップ名は GodPower.name をキーとして引かれるため、
        // 表示名をロケール辞書へ動的に登録する。ただし言語切替で
        // 本体が辞書を作り直す（loadLocalizedText）ため、登録した
        // キーは消える。そこで名前の生成関数を保持し、言語切替の
        // たびに現在の言語で再登録する（LanguageChangePatch）。

        internal sealed class SelectorSection
        {
            internal string Key;
            internal string Fallback;
            internal readonly List<BuildingAsset> Assets =
                new List<BuildingAsset>();
        }

        private static readonly (string Key, string Fallback)[] NatureCategories =
        {
            ("builder_category_tree", "Trees"),
            ("builder_category_plant", "Plants"),
            ("builder_category_food", "Food flora"),
            ("builder_category_mineral", "Minerals"),
            ("builder_category_nature", "Nature"),
            ("builder_category_other", "Other"),
        };

        private static int NatureCategoryOf(BuildingAsset asset)
        {
            switch (asset.building_type)
            {
                case BuildingType.Building_Tree:
                    return 0;
                case BuildingType.Building_Plant:
                    return 1;
                case BuildingType.Building_Fruits:
                case BuildingType.Building_Wheat:
                case BuildingType.Building_Hives:
                    return 2;
                case BuildingType.Building_Mineral:
                    return 3;
                case BuildingType.Building_Nature:
                case BuildingType.Building_Creep:
                    return 4;
                default:
                    return 5;
            }
        }

        // 種族セクション内の用途順。建物種（id から種族と段階を
        // 外したもの）で決める。
        private static readonly string[] KindOrder =
        {
            "tent", "house", "hall", "temple", "library", "market",
            "barracks", "watch_tower", "fishing_docks", "docks",
            "windmill",
        };

        private static int PurposeOrder(BuildingAsset asset)
        {
            string kind = KindOf(asset, out _);
            int index = Array.IndexOf(KindOrder, kind);
            return index >= 0 ? index : KindOrder.Length;
        }

        /// <summary>
        /// 選択ウィンドウのセクション構成を作る。文明建物は種族別
        /// （本体の建築様式ライブラリの登録順）、次に共通の都市建物、
        /// 最後に自然系カテゴリ。
        /// </summary>
        internal static List<SelectorSection> BuildSections(
            List<BuildingAsset> assets)
        {
            var sections = new List<SelectorSection>();
            var byCiv = new Dictionary<string, SelectorSection>();
            var cityCommon = new SelectorSection
            {
                Key = "builder_category_city_common",
                Fallback = "Common city buildings",
            };
            var nature = new SelectorSection[NatureCategories.Length];
            for (int i = 0; i < nature.Length; i++)
            {
                nature[i] = new SelectorSection
                {
                    Key = NatureCategories[i].Key,
                    Fallback = NatureCategories[i].Fallback,
                };
            }

            foreach (BuildingAsset asset in assets)
            {
                if (asset.city_building &&
                    !string.IsNullOrEmpty(asset.civ_kingdom))
                {
                    if (!byCiv.TryGetValue(asset.civ_kingdom,
                            out SelectorSection section))
                    {
                        string civ = asset.civ_kingdom;
                        section = new SelectorSection
                        {
                            Key = "builder_civ_" + civ,
                            Fallback = SpeciesName(civ),
                        };
                        byCiv[civ] = section;
                        // 見出しは本体 LocalizedText がキーで引くため、
                        // 公式種族名を動的キーとして登録しておく
                        // （言語切替時は再登録される）。
                        RegisterDynamicLocale(section.Key,
                            () => SpeciesName(civ));
                    }
                    section.Assets.Add(asset);
                }
                else if (asset.city_building)
                {
                    cityCommon.Assets.Add(asset);
                }
                else
                {
                    nature[NatureCategoryOf(asset)].Assets.Add(asset);
                }
            }

            var civSections = new List<SelectorSection>(byCiv.Values);
            civSections.Sort((a, b) =>
            {
                int order = CivOrder(a.Key).CompareTo(CivOrder(b.Key));
                return order != 0
                    ? order
                    : string.CompareOrdinal(a.Key, b.Key);
            });
            foreach (SelectorSection section in civSections)
            {
                section.Assets.Sort((a, b) =>
                {
                    int purpose =
                        PurposeOrder(a).CompareTo(PurposeOrder(b));
                    return purpose != 0
                        ? purpose
                        : string.CompareOrdinal(a.id, b.id);
                });
                sections.Add(section);
            }
            if (cityCommon.Assets.Count > 0)
            {
                sections.Add(cityCommon);
            }
            foreach (SelectorSection section in nature)
            {
                if (section.Assets.Count > 0)
                {
                    sections.Add(section);
                }
            }
            return sections;
        }

        // 種族の表示順は本体の建築様式ライブラリの登録順
        // （human、orc、elf、dwarf、生成文明…）に寄せる。
        private static int CivOrder(string sectionKey)
        {
            string civ = sectionKey.Substring("builder_civ_".Length);
            try
            {
                var list = AssetManager.architecture_library.list;
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i].id == civ)
                    {
                        return i;
                    }
                }
            }
            catch (Exception)
            {
                // 順序が取れなければ末尾扱い
            }
            return int.MaxValue;
        }

        /// <summary>
        /// 種族（文明）の表示名。公式キーは civ_kingdom 自体
        /// （civ_cat → ネコ型亜人、human → 人間）。生成文明の一部は
        /// civ_ 付きキーが無く、civ_ を外したキー（necromancer 等）
        /// に公式名があるため、そちらも試す。
        /// </summary>
        internal static string SpeciesName(string civ)
        {
            string text = OfficialText(civ);
            if (text != null)
            {
                return text;
            }
            if (civ.StartsWith("civ_"))
            {
                text = OfficialText(civ.Substring(4));
                if (text != null)
                {
                    return text;
                }
            }
            return civ.Replace('_', ' ');
        }

        // 建物種（house、fishing_docks 等）と段階（1始まり、無ければ0）。
        // id から種族部分と末尾の段階数字を外して求める。
        // 例: house_civ_cat_0 → house / 1、watch_tower_human → watch_tower / 0
        private static string KindOf(BuildingAsset asset, out int level)
        {
            level = 0;
            string id = asset.id;
            if (!string.IsNullOrEmpty(asset.civ_kingdom))
            {
                id = id.Replace("_" + asset.civ_kingdom, string.Empty);
            }
            int lastUnderscore = id.LastIndexOf('_');
            if (lastUnderscore > 0 && lastUnderscore == id.Length - 2 &&
                char.IsDigit(id[id.Length - 1]))
            {
                level = id[id.Length - 1] - '0' + 1;
                id = id.Substring(0, lastUnderscore);
            }
            return id;
        }

        // 建物種名。ja/en は自前ロケール、それ以外の言語では公式の
        // tech_building_* キーがあれば公式訳を優先する。
        private static string KindName(string kind)
        {
            string language = null;
            try
            {
                language = LocalizedTextManager.instance?.language;
            }
            catch (Exception)
            {
                // 言語が取れなければ自前ロケールを使う
            }
            if (language != "ja" && language != "en")
            {
                string official = OfficialText("tech_building_" + kind);
                if (official != null)
                {
                    return official;
                }
            }
            return LocText("builder_kind_" + kind, kind.Replace('_', ' '));
        }

        private static string OfficialText(string key)
        {
            try
            {
                if (LocalizedTextManager.stringExists(key))
                {
                    string text = LocalizedTextManager.getText(key);
                    if (!string.IsNullOrEmpty(text) && text != key)
                    {
                        return text;
                    }
                }
            }
            catch (Exception)
            {
                // 無いものとして扱う
            }
            return null;
        }

        internal static string DisplayName(BuildingAsset asset)
        {
            string official = OfficialText("building_" + asset.id) ??
                              OfficialText(asset.id);
            if (official != null)
            {
                return official;
            }
            if (asset.city_building &&
                !string.IsNullOrEmpty(asset.civ_kingdom))
            {
                string kind = KindOf(asset, out int level);
                string kindName = KindName(kind);
                if (level > 0)
                {
                    kindName += " " + level;
                }
                string format = LocText("builder_name_format", "{0} {1}");
                try
                {
                    return string.Format(format,
                        SpeciesName(asset.civ_kingdom), kindName);
                }
                catch (Exception)
                {
                    return SpeciesName(asset.civ_kingdom) + " " + kindName;
                }
            }
            string own = OfficialText("builder_asset_" + asset.id);
            if (own != null)
            {
                return own;
            }
            return asset.id.Replace('_', ' ');
        }

        // ---- 動的ロケール（言語切替で消えるため再登録する） ----

        private static readonly Dictionary<string, Func<string>>
            DynamicLocales = new Dictionary<string, Func<string>>();

        internal static void RegisterDynamicLocale(string key,
            Func<string> textFunc)
        {
            DynamicLocales[key] = textFunc;
            ApplyDynamicLocale(key, textFunc);
        }

        private static void ApplyDynamicLocale(string key,
            Func<string> textFunc)
        {
            try
            {
                LocalizedTextManager.add(key, textFunc(), pReplace: true);
            }
            catch (Exception)
            {
                // ツールチップ名が引けなくても配置自体は動く
            }
        }

        internal static void RefreshDynamicLocales()
        {
            foreach (KeyValuePair<string, Func<string>> entry in
                     DynamicLocales)
            {
                ApplyDynamicLocale(entry.Key, entry.Value);
            }
        }

        internal static Sprite AssetIcon(BuildingAsset asset)
        {
            try
            {
                Sprite[] sprites = asset.loadBuildingSpriteList();
                if (sprites != null)
                {
                    foreach (Sprite sprite in sprites)
                    {
                        if (sprite == null)
                        {
                            continue;
                        }
                        string name = sprite.name.ToLowerInvariant();
                        if (name.Contains("ruin") || name.Contains("construction") ||
                            name.Contains("spawn") || name.Contains("mini") ||
                            name.Contains("shadow") || name.Contains("disabled"))
                        {
                            continue;
                        }
                        return sprite;
                    }
                    if (sprites.Length > 0 && sprites[0] != null)
                    {
                        return sprites[0];
                    }
                }
            }
            catch (Exception)
            {
                // フォールバックへ
            }
            return Icon("ui/icons/iconQuestionMark");
        }

        /// <summary>
        /// 種類専用の神の力を登録する（未登録のときだけ）。
        /// ツールチップ名は name をキーとして引かれるため、表示名と
        /// 説明文をロケールへ動的に登録する。名前は生成関数で持ち、
        /// 言語切替のたびに現在の言語で再登録される
        /// （RegisterDynamicLocale / LanguageChangePatch）。
        /// </summary>
        internal static GodPower EnsurePower(string powerId,
            Func<string> displayName, Func<string> description,
            PowerAction action)
        {
            RegisterDynamicLocale(powerId, displayName);
            RegisterDynamicLocale(powerId + "_description", description);
            GodPower existing = AssetManager.powers.getSimple(powerId);
            if (existing != null)
            {
                return existing;
            }
            GodPower power = new GodPower
            {
                id = powerId,
                name = powerId,
                type = PowerActionType.PowerSpecial,
                // 判定はクリックしたタイル一点だけにする。circ_1 は
                // 十字5タイル表示で、移動・取り壊し・配置とも
                // ピンポイントで狙いづらいため circ_0（1タイル）。
                // 道路ブラシだけ後から force_brush を外して範囲塗りにする。
                force_brush = "circ_0",
                mouse_hold_animation = MouseHoldAnimation.Sprinkle,
                set_used_camera_drag_on_long_move = true,
                click_power_action = action
            };
            AssetManager.powers.add(power);
            return power;
        }

        // ---- 配置 ----

        internal static bool PlaceBuilding(WorldTile tile, GodPower power)
        {
            if (tile == null || power == null ||
                !power.id.StartsWith(BuildPrefix))
            {
                return false;
            }
            BuildingAsset asset = AssetManager.buildings.getSimple(
                power.id.Substring(BuildPrefix.Length));
            if (asset == null)
            {
                return false;
            }
            // 植物のゾーン・半径上限は addBuilding 経路では判定されない
            // ため、自然発生と同じ入口判定をここで行う。単体では本体
            // どおり上限が効き、AnarchyMod 併用時は ignore_zone_limits
            // がこの判定を外す。
            if (asset.flora && tile.zone != null &&
                tile.zone.hasReachedBuildingLimit(tile, asset))
            {
                EffectsLibrary.spawnAtTile("fx_bad_place", tile, 0.25f);
                return false;
            }
            // addBuilding(pCheckForBuild: true) は本体 canBuildFrom を通る。
            // 単体では本体判定、AnarchyMod 併用時はその設定が効く。
            // checkLimits も同様で、全体上限の無視が併用時に効く。
            Building building = World.world.buildings.addBuilding(
                asset, tile, pCheckForBuild: true, pSfx: true);
            if (building == null)
            {
                EffectsLibrary.spawnAtTile("fx_bad_place", tile, 0.25f);
                return false;
            }
            asset.checkLimits(building);
            return true;
        }

        internal static string LocText(string key, string fallback)
        {
            try
            {
                if (LocalizedTextManager.stringExists(key))
                {
                    string text = LocalizedTextManager.getText(key);
                    if (!string.IsNullOrEmpty(text) && text != key)
                    {
                        return text;
                    }
                }
            }
            catch (Exception)
            {
                // フォールバックを使う
            }
            return fallback;
        }

        // ---- 移動（Move It 相当） ----

        private static Building _pickedBuilding;

        /// <summary>
        /// 1回目のクリックで一番上の建物・植物を持ち上げ、2回目の
        /// クリックでそのタイルへ移す。所属都市は移動先のゾーンから
        /// 決まる本体仕様どおりに変わる。移動先はコンストラクタ配置と
        /// 同じ canBuildFrom 判定を通すため、単体・アナーキーオフでは
        /// 海上など本体判定で置けない場所へは移せず、既存建物の上にも
        /// 置けない。AnarchyMod 併用時はその設定（重ね置き・地形制限
        /// 無視など）が効く。判定で弾かれたら掴んだままにする。
        /// </summary>
        internal static bool MoveBuilding(WorldTile tile, GodPower power)
        {
            if (tile == null)
            {
                return false;
            }
            if (_pickedBuilding == null || !_pickedBuilding.isAlive() ||
                _pickedBuilding.isOnRemove())
            {
                List<Building> candidates = BuildingsOnTile(tile);
                if (candidates.Count == 0)
                {
                    EffectsLibrary.spawnAtTile("fx_bad_place", tile, 0.25f);
                    return false;
                }
                _pickedBuilding = candidates[candidates.Count - 1];
                EffectsLibrary.spawnAtTile("fx_spawn", tile, 0.25f);
                return true;
            }

            Building building = _pickedBuilding;
            if (building.current_tile == tile)
            {
                _pickedBuilding = null;
                return true;
            }
            if (!IsMovePlaceable(building, tile))
            {
                // 置けない場所では掴んだままにして、別のタイルを
                // クリックし直せるようにする
                EffectsLibrary.spawnAtTile("fx_bad_place", tile, 0.25f);
                return false;
            }
            _pickedBuilding = null;

            try
            {
                building.current_tile.zone.removeBuildingMain(building);
                building.clearTiles();
                building.zones.Clear();
                building.current_tile = tile;
                building.data.mainX = tile.pos.x;
                building.data.mainY = tile.pos.y;
                tile.zone.addBuildingMain(building);
                System.Reflection.MethodInfo fillTiles =
                    typeof(Building).GetMethod("fillTiles",
                        System.Reflection.BindingFlags.NonPublic |
                        System.Reflection.BindingFlags.Instance);
                if (fillTiles != null)
                {
                    fillTiles.Invoke(building, null);
                }
                building.current_position = tile.pos;
                building.setPositionDirty();
                building.updatePosition();
                if (tile.zone_city != null && tile.zone_city.kingdom != null)
                {
                    building.setKingdom(tile.zone_city.kingdom);
                }
                EffectsLibrary.spawnAtTile("fx_spawn", tile, 0.25f);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("[BuilderTools] Failed to move building: " + e);
                return false;
            }
        }

        /// <summary>
        /// 移動先に置けるか。コンストラクタ配置と同じ canBuildFrom
        /// （AnarchyMod 併用時はその設定、単体・アナーキーオフ時は
        /// 本体判定）と、植物のゾーン上限判定で決める。
        /// 掴んだ建物自身が移動先と重なる場合に自分自身で弾かれない
        /// よう、判定の間だけ自分のタイル参照を外してから戻す
        /// （近接間隔判定が隣タイルの自分を見て弾く場合も含む）。
        /// 植物のゾーン上限は、同じゾーン内の移動では件数が増えない
        /// ため判定しない。
        /// </summary>
        private static bool IsMovePlaceable(Building building, WorldTile tile)
        {
            if (building == null || tile == null)
            {
                return false;
            }
            if (building.current_tile == tile)
            {
                return true;
            }
            List<WorldTile> detached = new List<WorldTile>();
            try
            {
                foreach (WorldTile own in building.tiles)
                {
                    if (own != null && own.building == building)
                    {
                        own.building = null;
                        detached.Add(own);
                    }
                }
                BuildingAsset asset = building.asset;
                if (asset.flora && tile.zone != null &&
                    (building.current_tile == null ||
                     tile.zone != building.current_tile.zone) &&
                    tile.zone.hasReachedBuildingLimit(tile, asset))
                {
                    return false;
                }
                return World.world.buildings.canBuildFrom(tile, asset, null);
            }
            catch (Exception)
            {
                return false;
            }
            finally
            {
                foreach (WorldTile own in detached)
                {
                    if (own.building == null)
                    {
                        own.building = building;
                    }
                }
            }
        }

        // ---- 移動の選択表示 ----

        private static GameObject _ghostObject;
        private static SpriteRenderer _ghostRenderer;

        internal static bool MoveToolSelected =>
            World.world != null &&
            World.world.getSelectedPowerID() == "builder_move_tool";

        /// <summary>ズームが浅く1タイルが小さい状態か。</summary>
        internal static bool ZoomTooShallow
        {
            get
            {
                try
                {
                    // orthographicSize は小さいほど拡大。15 で約40px/タイル
                    // （高さ1200px時）、28 を超えると約21px/タイル以下で
                    // ピンポイントに掴みにくい。
                    return World.world != null && World.world.camera != null &&
                           World.world.camera.orthographicSize > 28f;
                }
                catch (Exception)
                {
                    return false;
                }
            }
        }

        /// <summary>
        /// 選択表示の更新。移動ツールで掴んでいる間は掴んだ建物・植物の
        /// 基礎範囲と移動先ゴーストを、コンストラクタで種類を選択中は
        /// 配置先の基礎範囲とゴーストを表示する。本体のカーソル
        /// ハイライト（PlayerControl.highlightCursor）と同じ flashPixel で
        /// 基礎範囲を光らせ、マウス位置に半透明ゴーストを追従させる。
        /// 置ける位置は緑、置けない位置は赤で示す。
        /// 別ツールへ切り替えたら掴み状態も解除する。
        /// </summary>
        internal static void UpdatePreview()
        {
            try
            {
                if (_pickedBuilding != null)
                {
                    UpdateMovePreview();
                    return;
                }
                UpdateBuildPreview();
            }
            catch (Exception)
            {
                // 表示だけの処理なので失敗しても操作は止めない
            }
        }

        private static void UpdateMovePreview()
        {
            if (!MoveToolSelected || !_pickedBuilding.isAlive() ||
                _pickedBuilding.isOnRemove())
            {
                _pickedBuilding = null;
                HideGhost();
                return;
            }

            Building building = _pickedBuilding;
            WorldTile origin = building.current_tile;
            if (origin != null)
            {
                FlashFundament(building.asset, origin);
            }

            WorldTile mouse = World.world.getMouseTilePos();
            if (mouse == null)
            {
                HideGhost();
                return;
            }
            // 配置可否は実際の移動と同じ判定で示す（海上など置けない
            // 場所は赤）。判定はマウス位置か掴んだ建物が変わった
            // ときだけ行う。
            if (_movePreviewTile != mouse ||
                _movePreviewBuilding != building)
            {
                _movePreviewTile = mouse;
                _movePreviewBuilding = building;
                _movePreviewPlaceable = IsMovePlaceable(building, mouse);
            }
            ShowGhost(building.asset, mouse, _movePreviewPlaceable);
        }

        private static WorldTile _movePreviewTile;
        private static Building _movePreviewBuilding;
        private static bool _movePreviewPlaceable;

        // 配置可否の判定はマウス位置か種類が変わったときだけ行う
        // （毎フレーム canBuildFrom を回すと、小さい植物のランダム判定で
        // 色がちらつくため）。
        private static WorldTile _previewTile;
        private static BuildingAsset _previewAsset;
        private static bool _previewPlaceable;

        /// <summary>
        /// コンストラクタで種類を選択中の配置先表示。マウス位置に
        /// 基礎範囲を光らせ、半透明ゴーストを追従させる。配置判定は
        /// 実際の配置と同じ canBuildFrom（AnarchyMod 併用時はその設定が
        /// 効く）と、植物のゾーン上限判定で行い、置ける位置は緑、
        /// 置けない位置は赤で示す。
        /// </summary>
        private static void UpdateBuildPreview()
        {
            string powerId = World.world != null
                ? World.world.getSelectedPowerID()
                : null;
            if (powerId == null || !powerId.StartsWith(BuildPrefix))
            {
                _previewTile = null;
                _previewAsset = null;
                HideGhost();
                return;
            }
            BuildingAsset asset = AssetManager.buildings.getSimple(
                powerId.Substring(BuildPrefix.Length));
            WorldTile mouse = World.world.getMouseTilePos();
            if (asset == null || mouse == null)
            {
                HideGhost();
                return;
            }

            if (_previewTile != mouse || _previewAsset != asset)
            {
                _previewTile = mouse;
                _previewAsset = asset;
                _previewPlaceable = IsPlaceable(asset, mouse);
            }

            ShowGhost(asset, mouse, _previewPlaceable);
        }

        private static bool IsPlaceable(BuildingAsset asset, WorldTile tile)
        {
            try
            {
                if (asset.flora && tile.zone != null &&
                    tile.zone.hasReachedBuildingLimit(tile, asset))
                {
                    return false;
                }
                return World.world.buildings.canBuildFrom(tile, asset, null);
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static void FlashFundament(BuildingAsset asset, WorldTile center)
        {
            BuildingFundament fundament = asset.fundament;
            for (int i = 0; i < fundament.width; i++)
            {
                for (int j = 0; j < fundament.height; j++)
                {
                    WorldTile tile = World.world.GetTile(
                        center.x - fundament.left + i,
                        center.y - fundament.bottom + j);
                    if (tile != null)
                    {
                        World.world.flash_effects.flashPixel(tile, 20);
                    }
                }
            }
        }

        private static void ShowGhost(BuildingAsset asset, WorldTile mouse,
            bool placeable)
        {
            EnsureGhost();
            _ghostRenderer.color = placeable
                ? new Color(0.2f, 1f, 0.2f, 0.45f)
                : new Color(1f, 0.2f, 0.2f, 0.45f);
            // 建物スプライトは余白込みの実寸が種類で大きく違うため、
            // ゴーストは基礎範囲そのものの矩形で示す。配置される範囲が
            // そのまま見える形になる。
            BuildingFundament fundament = asset.fundament;
            float centerX = mouse.pos.x - fundament.left +
                            (fundament.width - 1) / 2f;
            float centerY = mouse.pos.y - fundament.bottom +
                            (fundament.height - 1) / 2f;
            _ghostObject.transform.localScale =
                new Vector3(fundament.width, fundament.height, 1f);
            _ghostObject.transform.position =
                new Vector3(centerX, centerY, -1f);
            _ghostObject.SetActive(true);
        }

        private static void EnsureGhost()
        {
            if (_ghostObject != null)
            {
                return;
            }
            _ghostObject = new GameObject("BuilderToolsMoveGhost");
            _ghostRenderer = _ghostObject.AddComponent<SpriteRenderer>();
            _ghostRenderer.sortingOrder = 10000;
            Texture2D texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            _ghostRenderer.sprite = Sprite.Create(texture,
                new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
            UnityEngine.Object.DontDestroyOnLoad(_ghostObject);
        }

        private static void HideGhost()
        {
            if (_ghostObject != null)
            {
                _ghostObject.SetActive(false);
            }
        }

        // ---- 道路ブラシ ----

        /// <summary>
        /// 本体にプレイヤー用道路パワーが無いため新設する。道路は
        /// topタイルなので、水上・山・建物の上にも引ける。
        /// </summary>
        internal static bool PaintRoad(WorldTile tile, GodPower power)
        {
            if (tile == null)
            {
                return false;
            }
            MapAction.createRoadTile(tile);
            return false;
        }

        /// <summary>
        /// 現在のブラシ形状の全タイルへ道路を塗る。カーソル表示
        /// （highlightFrom が Config.current_brush_data を光らせる）と
        /// 同じ範囲になる。
        /// </summary>
        internal static bool PaintRoadBrush(WorldTile tile, GodPower power)
        {
            ForEachBrushTile(tile, MapAction.createRoadTile);
            return false;
        }

        /// <summary>
        /// 現在のブラシ形状の全タイルへ処理を適用する。カーソル表示
        /// （highlightFrom が Config.current_brush_data を光らせる）と
        /// 同じ範囲になるため、表示と実際の配置範囲が一致する。
        /// </summary>
        private static void ForEachBrushTile(WorldTile tile,
            Action<WorldTile> action)
        {
            if (tile == null)
            {
                return;
            }
            BrushData brush = Config.current_brush_data;
            if (brush == null || brush.pos == null || brush.pos.Length == 0)
            {
                action(tile);
                return;
            }
            foreach (BrushPixelData pixel in brush.pos)
            {
                WorldTile target = World.world.GetTile(
                    tile.x + pixel.x, tile.y + pixel.y);
                if (target != null)
                {
                    action(target);
                }
            }
        }

        // ---- 鍬 ----

        /// <summary>
        /// 本体にプレイヤー用畑パワーが無いため新設する。畑は topタイル
        /// field で、穀物（wheat）は biome_tags_growth=Field のため畑の
        /// 上にしか植えられない（肥料ドロップ tryToGrowWheat も
        /// farm_field タイルに建物が無ければ wheat を生やす）。都市も
        /// CityBehCheckFarms でゾーン内の farm_field タイルを畑として
        /// 集めるため、都市のゾーン内に塗れば農民の作付け・収穫の
        /// 対象になる。
        ///
        /// 置ける条件は本体の農民（BehMakeFarm）に合わせる。地形は
        /// can_be_farm なタイル（土・砂・草地系 topタイル・凍土など）
        /// のみで、既存建物があるタイルは植物（canRemoveForFarms=
        /// flora）の場合だけ塗れる。植物は本体の農民と同じく
        /// terraformTop のバイオーム判定で取り除かれる（wheat は
        /// Field タグが重なるため残る）。建物（廃墟含む）のある
        /// タイルは塗らずに飛ばす。AnarchyMod 併用時は地形制限無視
        /// （ignore_terrain）が有効なときだけ地形条件を外す
        /// （AnarchyIgnoreTerrain のソフト連携）。建物の扱いは
        /// 制限解除時も本体どおりにする（畑は can_build_on=false で、
        /// 建物の下に敷く形は本体に無いため）。
        /// </summary>
        internal static bool PaintField(WorldTile tile, GodPower power)
        {
            PaintFieldTile(tile, AnarchyIgnoreTerrain());
            return false;
        }

        /// <summary>現在のブラシ形状の全タイルへ畑を塗る（道路ブラシと同じ範囲）。</summary>
        internal static bool PaintFieldBrush(WorldTile tile, GodPower power)
        {
            bool ignoreTerrain = AnarchyIgnoreTerrain();
            ForEachBrushTile(tile,
                target => PaintFieldTile(target, ignoreTerrain));
            return false;
        }

        private static void PaintFieldTile(WorldTile tile,
            bool ignoreTerrain)
        {
            if (tile == null || tile.Type == null ||
                tile.Type.farm_field)
            {
                // 既に畑のタイルは塗り直さない
                return;
            }
            if (!ignoreTerrain && !tile.Type.can_be_farm)
            {
                return;
            }
            foreach (Building building in BuildingsOnTile(tile))
            {
                if (!building.canRemoveForFarms())
                {
                    return;
                }
            }
            // 本体の農民と同じ入口（BehMakeFarm）
            MapAction.terraformTop(tile, TopTileLibrary.field);
        }

        private static PropertyInfo _anarchyIgnoreTerrainProperty;

        /// <summary>
        /// AnarchyMod の地形制限無視（ignore_terrain）が有効か。
        /// ハード依存を持たないため、重なり台帳と同じく
        /// リフレクションで読むソフト連携にする。AnarchyMod が
        /// 無ければ常に false（本体判定）。
        /// </summary>
        private static bool AnarchyIgnoreTerrain()
        {
            try
            {
                if (_anarchyIgnoreTerrainProperty == null)
                {
                    foreach (Assembly assembly in
                             AppDomain.CurrentDomain.GetAssemblies())
                    {
                        Type config = assembly.GetType(
                            "AnarchyMod.AnarchyConfig", false);
                        if (config != null)
                        {
                            _anarchyIgnoreTerrainProperty =
                                config.GetProperty("IgnoreTerrain",
                                    BindingFlags.Public |
                                    BindingFlags.NonPublic |
                                    BindingFlags.Static);
                            break;
                        }
                    }
                }
                return _anarchyIgnoreTerrainProperty != null &&
                       _anarchyIgnoreTerrainProperty.GetValue(null)
                           is bool enabled && enabled;
            }
            catch (Exception)
            {
                return false;
            }
        }

        // ---- 取り壊し ----

        internal static bool Demolish(WorldTile tile, GodPower power)
        {
            if (tile == null || power == null ||
                !power.id.StartsWith(DemolishPrefix))
            {
                return false;
            }
            string key = power.id.Substring(DemolishPrefix.Length);
            List<Building> candidates = BuildingsOnTile(tile);
            List<Building> targets = new List<Building>();

            if (key.StartsWith("_"))
            {
                // カテゴリ指定は該当分をまとめて取り壊す
                foreach (Building building in candidates)
                {
                    if (MatchesCategory(building, key))
                    {
                        targets.Add(building);
                    }
                }
            }
            else
            {
                // 種類指定は一番上に置かれた該当種類を1件だけ取り壊す
                for (int i = candidates.Count - 1; i >= 0; i--)
                {
                    if (candidates[i].asset.id == key)
                    {
                        targets.Add(candidates[i]);
                        break;
                    }
                }
            }

            if (targets.Count == 0)
            {
                EffectsLibrary.spawnAtTile("fx_bad_place", tile, 0.25f);
                return false;
            }
            foreach (Building building in targets)
            {
                if (building.isAlive() && !building.isOnRemove())
                {
                    building.startDestroyBuilding();
                }
            }
            return true;
        }

        private static bool MatchesCategory(Building building, string key)
        {
            switch (key)
            {
                case "_all":
                    return true;
                case "_buildings":
                    return !building.asset.flora;
                case "_flora":
                    return building.asset.flora;
                case "_city":
                    return building.asset.city_building;
                default:
                    return false;
            }
        }

        /// <summary>
        /// タイル上の建物を下から置かれた順に返す。本体はタイル参照に
        /// 1件しか保持しないため、AnarchyMod 併用時はその重なり台帳
        /// （AnarchyMod.StackRegistry.Snapshot）をリフレクションで読んで
        /// 合わせる。AnarchyMod が無ければタイル参照の1件だけになる。
        /// </summary>
        private static List<Building> BuildingsOnTile(WorldTile tile)
        {
            List<Building> result = StackedBuildings(tile);
            Building current = tile.building;
            if (current != null && !result.Contains(current))
            {
                result.Add(current);
            }
            result.RemoveAll(b => b == null || !b.isAlive() || b.isOnRemove());
            return result;
        }

        private static MethodInfo _stackSnapshotMethod;
        private static bool _stackSnapshotSearched;

        private static List<Building> StackedBuildings(WorldTile tile)
        {
            if (!_stackSnapshotSearched)
            {
                _stackSnapshotSearched = true;
                try
                {
                    foreach (Assembly assembly in
                             AppDomain.CurrentDomain.GetAssemblies())
                    {
                        Type registry = assembly.GetType(
                            "AnarchyMod.StackRegistry", false);
                        if (registry != null)
                        {
                            _stackSnapshotMethod = registry.GetMethod(
                                "Snapshot",
                                BindingFlags.Public | BindingFlags.NonPublic |
                                BindingFlags.Static);
                            break;
                        }
                    }
                }
                catch (Exception)
                {
                    // 台帳が読めなければタイル参照だけに任せる
                }
            }
            if (_stackSnapshotMethod == null)
            {
                return new List<Building>();
            }
            try
            {
                if (_stackSnapshotMethod.Invoke(null,
                        new object[] { tile }) is List<Building> stacked)
                {
                    return stacked;
                }
            }
            catch (Exception)
            {
                // 失敗時はタイル参照だけに任せる
            }
            return new List<Building>();
        }
    }

    /// <summary>
    /// 都市建物を都市ゾーン外へ置いたときの王国未設定を塞ぐ。
    ///
    /// 本体 Building.setBuilding は、都市建物について「都市があれば
    /// その王国」「都市が無く放棄状態なら makeAbandoned()」の2分岐
    /// しか持たない。ところが生成直後の state_ownership は None で、
    /// isAbandoned() は World のときだけ true のため、都市ゾーン外へ
    /// 新規配置された都市建物はどちらの分岐にも入らず kingdom が
    /// null のまま残る（本体の都市AIはゾーン内にしか建てないため
    /// 通常は表面化しない）。この状態でミニマップ再描画が走ると
    /// BuildingMapIcon.getColor が pBuilding.kingdom.getColor() で
    /// NullReferenceException を出す（2027-01-02 実機ログ）。
    ///
    /// 配置・読込の両経路が通る setBuilding の直後に、王国未設定の
    /// 都市建物へ放棄王国（abandoned）を割り当てる。makeAbandoned()
    /// は使わない（can_be_abandoned=false の焚き火等を廃墟化・破壊
    /// してしまうため）。既に壊れた状態で保存された建物も、次回
    /// 読込時にここで直る。
    /// </summary>
    [HarmonyLib.HarmonyPatch(typeof(Building), "setBuilding")]
    internal static class BuildingKingdomPatch
    {
        private static void Postfix(Building __instance)
        {
            try
            {
                if (__instance.kingdom == null &&
                    __instance.asset != null &&
                    __instance.asset.city_building &&
                    WildKingdomsManager.abandoned != null)
                {
                    __instance.setKingdom(WildKingdomsManager.abandoned);
                }
            }
            catch (Exception e)
            {
                Debug.LogError(
                    "[BuilderTools] Failed to assign abandoned kingdom: " + e);
            }
        }
    }

    /// <summary>
    /// 本体のカーソルハイライトに相乗りして、移動・配置の選択表示を
    /// 毎フレーム更新する。
    /// </summary>
    [HarmonyLib.HarmonyPatch(typeof(PlayerControl), "highlightCursor")]
    internal static class MovePreviewPatch
    {
        private static void Postfix()
        {
            BuilderToolset.UpdatePreview();
        }
    }

    /// <summary>
    /// 言語切替時の動的ロケール再登録。本体は言語切替でロケール
    /// 辞書を作り直すため、配置物の名前など動的に登録したキーは
    /// 消えてしまう。辞書再読込の直後（loadLocalizedText）と
    /// 切替完了後（setLanguage）の両方で、現在の言語で名前を
    /// 生成し直して登録し直す。setLanguage 側では見出し等の
    /// LocalizedText も更新し直す（本体の updateTexts は辞書再読込
    /// 直後に走るため、動的キーの再登録より先に表示が確定して
    /// しまう場合がある）。
    /// </summary>
    [HarmonyLib.HarmonyPatch(typeof(LocalizedTextManager),
        nameof(LocalizedTextManager.loadLocalizedText))]
    internal static class LanguageReloadPatch
    {
        private static void Postfix()
        {
            BuilderToolset.RefreshDynamicLocales();
        }
    }

    [HarmonyLib.HarmonyPatch(typeof(LocalizedTextManager),
        nameof(LocalizedTextManager.setLanguage))]
    internal static class LanguageChangePatch
    {
        private static void Postfix()
        {
            BuilderToolset.RefreshDynamicLocales();
            try
            {
                LocalizedTextManager.updateTexts();
            }
            catch (Exception)
            {
                // 表示更新に失敗しても名前登録自体は済んでいる
            }
        }
    }

    /// <summary>
    /// 選択ウィンドウのスクロール修正。PowerButton は IScrollHandler
    /// のためホイールイベントがボタンで止まり、ウィンドウ側の
    /// ScrollRect へ届かない（Sandbox の選択ウィンドウと同じ問題。
    /// 本体の PowerButton.OnScroll はドラッグ可能なパワーバー内の
    /// ボタンから ScrollRectExtended へしか転送しない）。
    /// BuilderTools の選択格子内のボタンだけ、祖先の ScrollRect へ
    /// 転送する。対象を自前の格子に限ることで、SandboxScrollFix
    /// 併用時の二重スクロールを避ける。
    /// </summary>
    [HarmonyLib.HarmonyPatch(typeof(PowerButton), nameof(PowerButton.OnScroll))]
    internal static class SelectorScrollPatch
    {
        private static bool Prefix(PowerButton __instance,
            PointerEventData pEventData)
        {
            bool inSelectorGrid = false;
            for (Transform t = __instance.transform.parent; t != null;
                 t = t.parent)
            {
                if (t.name == SelectorWindowBase<BuildSelectorWindow>.GridName)
                {
                    inSelectorGrid = true;
                    break;
                }
            }
            if (!inSelectorGrid)
            {
                return true;
            }
            ScrollRect scrollRect =
                __instance.GetComponentInParent<ScrollRect>();
            if (scrollRect == null)
            {
                return true;
            }
            scrollRect.OnScroll(pEventData);
            return false;
        }
    }

    /// <summary>
    /// 移動ツール選択中にズームが浅いとき、拡大を促す案内を出す。
    /// 掴み判定はタイル一点のため、画面をある程度拡大した状態が前提。
    /// </summary>
    internal sealed class MoveHintOverlay : MonoBehaviour
    {
        private GameObject _panel;
        private Text _label;

        private void Awake()
        {
            try
            {
                Canvas canvas = gameObject.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 10000;
                gameObject.AddComponent<CanvasScaler>();

                _panel = new GameObject("BuilderToolsMoveHintPanel");
                _panel.transform.SetParent(transform, false);
                Image background = _panel.AddComponent<Image>();
                background.color = new Color(0f, 0f, 0f, 0.55f);
                background.raycastTarget = false;
                RectTransform panelRect =
                    _panel.GetComponent<RectTransform>();
                panelRect.anchorMin = new Vector2(0.5f, 0f);
                panelRect.anchorMax = new Vector2(0.5f, 0f);
                panelRect.pivot = new Vector2(0.5f, 0f);
                panelRect.anchoredPosition = new Vector2(0f, 70f);
                panelRect.sizeDelta = new Vector2(640f, 36f);

                GameObject labelObject =
                    new GameObject("BuilderToolsMoveHintLabel");
                labelObject.transform.SetParent(_panel.transform, false);
                _label = labelObject.AddComponent<Text>();
                _label.alignment = TextAnchor.MiddleCenter;
                _label.fontSize = 18;
                _label.resizeTextForBestFit = true;
                _label.resizeTextMinSize = 10;
                _label.resizeTextMaxSize = 18;
                _label.horizontalOverflow = HorizontalWrapMode.Wrap;
                _label.verticalOverflow = VerticalWrapMode.Truncate;
                _label.color = Color.white;
                _label.raycastTarget = false;
                try
                {
                    // 本体フォントに寄せる（言語切替時は Update で当て直す）
                    if (LocalizedTextManager.current_font != null)
                    {
                        _label.font = LocalizedTextManager.current_font;
                    }
                }
                catch (Exception)
                {
                    // フォントが取れなければ既定に任せる
                }
                RectTransform labelRect =
                    labelObject.GetComponent<RectTransform>();
                labelRect.anchorMin = Vector2.zero;
                labelRect.anchorMax = Vector2.one;
                labelRect.offsetMin = Vector2.zero;
                labelRect.offsetMax = Vector2.zero;
                _panel.SetActive(false);
            }
            catch (Exception)
            {
                // 案内表示だけなので失敗しても止めない
            }
        }

        private void Update()
        {
            try
            {
                if (_panel == null)
                {
                    return;
                }
                bool show = BuilderToolset.MoveToolSelected &&
                            BuilderToolset.ZoomTooShallow;
                if (show && _label != null)
                {
                    if (LocalizedTextManager.current_font != null &&
                        _label.font != LocalizedTextManager.current_font)
                    {
                        _label.font = LocalizedTextManager.current_font;
                    }
                    _label.text = BuilderToolset.LocText(
                        "builder_move_zoom_hint",
                        "Zoom in to pick a building precisely.");
                }
                if (_panel.activeSelf != show)
                {
                    _panel.SetActive(show);
                }
            }
            catch (Exception)
            {
                // 案内表示だけなので失敗しても止めない
            }
        }
    }

    /// <summary>
    /// アイコン格子の選択ウィンドウ共通部。都市建物は種族（文明）別
    /// セクション（中は用途順）、共通の都市建物と自然系はカテゴリ別
    /// セクションにし、見出し＋格子を縦に並べる。
    /// </summary>
    internal abstract class SelectorWindowBase<T> : AutoLayoutWindow<T>
        where T : SelectorWindowBase<T>
    {
        internal const string GridName = "BuilderToolsSelectorGrid";

        private int _builtAssetCount = -1;

        protected abstract bool DemolishMode { get; }

        protected override void Init()
        {
            // 中身は OnNormalEnable の RebuildIfNeeded でセクション別に作る
        }

        public override void OnNormalEnable()
        {
            RebuildIfNeeded();
        }

        // セクション構成と名前解決は BuilderToolset 側

        private void RebuildIfNeeded()
        {
            List<BuildingAsset> assets = BuilderToolset.SelectableAssets();
            if (_builtAssetCount == assets.Count)
            {
                return;
            }
            _builtAssetCount = assets.Count;

            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Destroy(transform.GetChild(i).gameObject);
            }

            if (DemolishMode)
            {
                AutoGridLayoutGroup grid = AddSection(
                    "builder_category_demolish", "Demolish categories");
                AddCategoryButton(grid, "_all", "builder_demolish_all",
                    "ui/Icons/iconAxe");
                AddCategoryButton(grid, "_buildings",
                    "builder_demolish_buildings", "ui/Icons/iconCity");
                AddCategoryButton(grid, "_flora", "builder_demolish_flora",
                    "ui/Icons/iconSickle");
                AddCategoryButton(grid, "_city", "builder_demolish_city",
                    "ui/Icons/iconHoused");
            }

            foreach (BuilderToolset.SelectorSection section in
                     BuilderToolset.BuildSections(assets))
            {
                AutoGridLayoutGroup grid =
                    AddSection(section.Key, section.Fallback);
                foreach (BuildingAsset asset in section.Assets)
                {
                    // 名前は生成関数で渡し、言語切替時に現在の言語で
                    // 再登録される（種族名は公式キー、建物種名は
                    // 自前ロケール／公式 tech_building_*）。
                    BuildingAsset captured = asset;
                    string powerId;
                    if (DemolishMode)
                    {
                        powerId = BuilderToolset.DemolishPrefix + asset.id;
                        BuilderToolset.EnsurePower(powerId,
                            () => Loc("builder_demolish_prefix",
                                      "Demolish: ") +
                                  BuilderToolset.DisplayName(captured),
                            () => Loc("builder_demolish_kind_description",
                                "Click a tile to demolish this kind, topmost first."),
                            BuilderToolset.Demolish);
                    }
                    else
                    {
                        powerId = BuilderToolset.BuildPrefix + asset.id;
                        BuilderToolset.EnsurePower(powerId,
                            () => BuilderToolset.DisplayName(captured),
                            () => Loc("builder_build_kind_description",
                                "Click a tile to build this here."),
                            BuilderToolset.PlaceBuilding);
                    }
                    AddPowerButton(grid, powerId,
                        BuilderToolset.AssetIcon(asset));
                }
            }
        }

        /// <summary>
        /// 見出しラベル＋アイコン格子のセクションを追加する。
        /// 見出しは公式カテゴリ見出し（AugmentationCategory の Title）
        /// 実測に寄せる: 高さ15・中央・fontSize5 bestFit1-9。
        /// 文字は本体の LocalizedText に任せ、本体フォント・言語切替・
        /// RTL 整形をそのまま使う（自前フォントだと本体UIから浮く）。
        /// </summary>
        private AutoGridLayoutGroup AddSection(string localeKey, string fallback)
        {
            GameObject labelObject = new GameObject("BuilderToolsCategoryLabel");
            Text label = labelObject.AddComponent<Text>();
            label.text = Loc(localeKey, fallback);
            label.alignment = TextAnchor.MiddleCenter;
            label.fontSize = 5;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 1;
            label.resizeTextMaxSize = 9;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            // ウィンドウタイトルと同じ橙
            label.color = new Color(1f, 0.62f, 0.2f, 1f);
            label.raycastTarget = false;
            try
            {
                if (LocalizedTextManager.current_font != null)
                {
                    label.font = LocalizedTextManager.current_font;
                }
                LocalizedText localized =
                    labelObject.AddComponent<LocalizedText>();
                localized.key = localeKey;
            }
            catch (Exception)
            {
                // 本体フォントが取れなければ既定に任せる
            }
            LayoutElement layout = labelObject.AddComponent<LayoutElement>();
            layout.preferredWidth = 207f;
            layout.preferredHeight = 15f;
            labelObject.GetComponent<RectTransform>().sizeDelta =
                new Vector2(207f, 15f);
            AddChild(labelObject);

            // BeginSubGroup は ContentSizeFitter を付けないため、そのまま
            // AutoGridLayoutGroup.Setup を呼ぶと fitter 参照でNREになる
            // （Setup はプレハブ側に fitter がある前提）。NML自身の
            // BeginGridGroup 拡張は fitter を足してから設定する正規経路。
            // 公式PowerButton実寸32x32、間隔3、6列で幅207（内容幅210に収まる）
            AutoGridLayoutGroup grid = this.BeginGridGroup(6,
                GridLayoutGroup.Constraint.FixedColumnCount,
                default(Vector2), new Vector2(32f, 32f), new Vector2(3f, 3f));
            grid.gameObject.name = GridName;
            return grid;
        }

        private void AddCategoryButton(AutoGridLayoutGroup grid, string key,
            string localeKey, string iconPath)
        {
            string powerId = BuilderToolset.DemolishPrefix + key;
            BuilderToolset.EnsurePower(powerId,
                () => Loc(localeKey, localeKey),
                () => Loc("builder_demolish_category_description",
                    "Click a tile to demolish all matching buildings on it."),
                BuilderToolset.Demolish);
            AddPowerButton(grid, powerId, BuilderToolset.Icon(iconPath));
        }

        private void AddPowerButton(AutoGridLayoutGroup grid, string powerId,
            Sprite icon)
        {
            PowerButton button = PowerButtonCreator.CreateGodPowerButton(
                powerId, icon);
            if (button == null)
            {
                return;
            }
            grid.AddChild(button.gameObject);
            Button unityButton = button.GetComponent<Button>();
            if (unityButton != null)
            {
                unityButton.onClick.AddListener(() =>
                {
                    if (ScrollWindowComponent != null)
                    {
                        ScrollWindowComponent.clickHide();
                    }
                });
            }
        }

        private static string Loc(string key, string fallback)
        {
            try
            {
                if (LocalizedTextManager.stringExists(key))
                {
                    string text = LocalizedTextManager.getText(key);
                    if (!string.IsNullOrEmpty(text) && text != key)
                    {
                        return text;
                    }
                }
            }
            catch (Exception)
            {
                // フォールバックを使う
            }
            return fallback;
        }
    }

    internal sealed class BuildSelectorWindow : SelectorWindowBase<BuildSelectorWindow>
    {
        protected override bool DemolishMode => false;
    }

    internal sealed class DemolishSelectorWindow : SelectorWindowBase<DemolishSelectorWindow>
    {
        protected override bool DemolishMode => true;
    }
}
