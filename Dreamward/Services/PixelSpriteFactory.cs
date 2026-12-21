using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Dreamward.Services;

/// <summary>
/// Процедурный генератор пиксельной графики (16x16 и 24x24) в стиле Undertale / OMORI.
/// Использует WriteableBitmap без внешних PNG-файлов для 100% автономности сборки.
/// </summary>
public static class PixelSpriteFactory
{
    private static readonly ConcurrentDictionary<string, ImageSource> Cache = new();

    private static readonly Dictionary<char, Color> Palette = new()
    {
        ['.'] = Colors.Transparent,
        ['K'] = Color.FromRgb(12, 12, 16),      // Чёрный контур
        ['W'] = Color.FromRgb(250, 250, 252),   // Чистый белый
        ['G'] = Color.FromRgb(150, 158, 172),   // Серый металл/асфальт
        ['D'] = Color.FromRgb(65, 70, 84),      // Тёмно-серый
        ['S'] = Color.FromRgb(255, 214, 170),   // Кожа персонажа
        ['H'] = Color.FromRgb(58, 38, 28),      // Тёмные волосы
        ['B'] = Color.FromRgb(56, 118, 214),    // Синий свитер
        ['M'] = Color.FromRgb(186, 85, 211),    // Сиреневая полоска свитера
        ['P'] = Color.FromRgb(42, 48, 86),      // Штаны
        ['R'] = Color.FromRgb(235, 45, 58),     // Красный (ТВ, будильник, душа)
        ['O'] = Color.FromRgb(255, 165, 36),    // Оранжевый / карамель / дерево
        ['Y'] = Color.FromRgb(255, 242, 40),    // Ярко-жёлтый (Save / батарейка)
        ['C'] = Color.FromRgb(64, 232, 240),    // Голубой / лимонад / стекло
        ['E'] = Color.FromRgb(62, 214, 114),    // Изумрудный / листва
        ['V'] = Color.FromRgb(156, 66, 245),    // Фиолетовый / Тень / Витраж
        ['F'] = Color.FromRgb(255, 118, 178),   // Розовый желейный медведь
        ['T'] = Color.FromRgb(138, 86, 46),     // Коричневый (медвежонок / сундук)
    };

    private static readonly Dictionary<string, string[]> Sprites = new()
    {
        // Чиби-герой (вниз / лицом к камере)
        ["hero_down_idle"] = new[]
        {
            "....KKKKKKKK....",
            "..KKHHHHHHHHKK..",
            ".KHHHHHHHHHHHHK.",
            ".KHHKKKKKKKKHHK.",
            "KHHKSSSSSSSSKHHK",
            "KHKSSSSSSSSSSKHK",
            "KHKSKKSSSSKKSKHK",
            "KHKSSSSSSSSSSKHK",
            ".KKSSSSSSSSSSKK.",
            "...KKSSSSSSKK...",
            "...KWWWWWWWWK...",
            "..KWKKKKKKKKWK..",
            "..KWKDDDDDDKWK..",
            "..KKKDDDDDDKKK..",
            "...KPPPPPPPPK...",
            "...KPPK..KPPK...",
            "...KSSK..KSSK...",
            "...KKKK..KKKK..."
        },
        ["hero_down_walk1"] = new[]
        {
            "....KKKKKKKK....",
            "..KKHHHHHHHHKK..",
            ".KHHHHHHHHHHHHK.",
            ".KHHKKKKKKKKHHK.",
            "KHHKSSSSSSSSKHHK",
            "KHKSSSSSSSSSSKHK",
            "KHKSKKSSSSKKSKHK",
            "KHKSSSSSSSSSSKHK",
            ".KKSSSSSSSSSSKK.",
            "...KKSSSSSSKK...",
            "...KWWWWWWWWK...",
            "..KWKKKKKKKKWK..",
            "..KWKDDDDDDKWK..",
            "..KKKDDDDDDKKK..",
            "...KPPPPPPPPK...",
            "..KPPK....KPPK..",
            ".KSSK.....KSSK..",
            ".KKKK.....KKKK.."
        },
        ["hero_down_walk2"] = new[]
        {
            "....KKKKKKKK....",
            "..KKHHHHHHHHKK..",
            ".KHHHHHHHHHHHHK.",
            ".KHHKKKKKKKKHHK.",
            "KHHKSSSSSSSSKHHK",
            "KHKSSSSSSSSSSKHK",
            "KHKSKKSSSSKKSKHK",
            "KHKSSSSSSSSSSKHK",
            ".KKSSSSSSSSSSKK.",
            "...KKSSSSSSKK...",
            "...KWWWWWWWWK...",
            "..KWKKKKKKKKWK..",
            "..KWKDDDDDDKWK..",
            "..KKKDDDDDDKKK..",
            "...KPPPPPPPPK...",
            "...KPPK..KPPK...",
            "...KSSK...KSSK..",
            "...KKKK...KKKK.."
        },
        // Чиби-герой (вверх / спиной)
        ["hero_up_idle"] = new[]
        {
            "....KKKKKKKK....",
            "..KKHHHHHHHHKK..",
            ".KHHHHHHHHHHHHK.",
            ".KHHHHHHHHHHHHK.",
            "KHHHHHHHHHHHHHHK",
            "KHHHHHHHHHHHHHHK",
            "KHHHHHHHHHHHHHHK",
            "KHHHHHHHHHHHHHHK",
            ".KKHHHHHHHHHHKK.",
            "...KKKKKKKKKK...",
            "...KDDDDDDDDK...",
            "..KDDDDDDDDDDK..",
            "..KDDDDDDDDDDK..",
            "..KKKDDDDDDKKK..",
            "...KPPPPPPPPK...",
            "...KPPK..KPPK...",
            "...KSSK..KSSK...",
            "...KKKK..KKKK..."
        },
        ["hero_up_walk1"] = new[]
        {
            "....KKKKKKKK....",
            "..KKHHHHHHHHKK..",
            ".KHHHHHHHHHHHHK.",
            ".KHHHHHHHHHHHHK.",
            "KHHHHHHHHHHHHHHK",
            "KHHHHHHHHHHHHHHK",
            "KHHHHHHHHHHHHHHK",
            "KHHHHHHHHHHHHHHK",
            ".KKHHHHHHHHHHKK.",
            "...KKKKKKKKKK...",
            "...KDDDDDDDDK...",
            "..KDDDDDDDDDDK..",
            "..KDDDDDDDDDDK..",
            "..KKKDDDDDDKKK..",
            "...KPPPPPPPPK...",
            "..KPPK....KPPK..",
            ".KSSK.....KSSK..",
            ".KKKK.....KKKK.."
        },
        ["hero_up_walk2"] = new[]
        {
            "....KKKKKKKK....",
            "..KKHHHHHHHHKK..",
            ".KHHHHHHHHHHHHK.",
            ".KHHHHHHHHHHHHK.",
            "KHHHHHHHHHHHHHHK",
            "KHHHHHHHHHHHHHHK",
            "KHHHHHHHHHHHHHHK",
            "KHHHHHHHHHHHHHHK",
            ".KKHHHHHHHHHHKK.",
            "...KKKKKKKKKK...",
            "...KDDDDDDDDK...",
            "..KDDDDDDDDDDK..",
            "..KDDDDDDDDDDK..",
            "..KKKDDDDDDKKK..",
            "...KPPPPPPPPK...",
            "...KPPK..KPPK...",
            "...KSSK...KSSK..",
            "...KKKK...KKKK.."
        },
        // Чиби-герой (вправо; для влево отражается по горизонтали)
        ["hero_side_idle"] = new[]
        {
            "....KKKKKKKK....",
            "..KKHHHHHHHHKK..",
            ".KHHHHHHHHHHHHK.",
            ".KHHHHHHHHHHKKK.",
            "KHHHHHHHHKSSSHK.",
            "KHHHHHHHKSKKSSK.",
            "KHHHHHHHKSSSSSK.",
            "KHHHHHHHHSSSSSK.",
            ".KKHHHHHHSSSSKK.",
            "...KKSSSSSSKK...",
            "...KWWWWWWWWK...",
            "...KWKDDDDKWK...",
            "...KWKDDDDKWK...",
            "...KKKDDDDKKK...",
            "....KPPPPPPK....",
            "....KPP..PPK....",
            "....KSS..SSK....",
            "....KKKK.KKK...."
        },
        ["hero_side_walk1"] = new[]
        {
            "....KKKKKKKK....",
            "..KKHHHHHHHHKK..",
            ".KHHHHHHHHHHHHK.",
            ".KHHHHHHHHHHKKK.",
            "KHHHHHHHHKSSSHK.",
            "KHHHHHHHKSKKSSK.",
            "KHHHHHHHKSSSSSK.",
            "KHHHHHHHHSSSSSK.",
            ".KKHHHHHHSSSSKK.",
            "...KKSSSSSSKK...",
            "...KWWWWWWWWK...",
            "...KWKDDDDKWK...",
            "...KWKDDDDKWK...",
            "...KKKDDDDKKK...",
            "....KPPPPPPK....",
            "...KPP...KPPK...",
            "..KSSK....KSSK..",
            "..KKKK....KKKK.."
        },
        ["hero_side_walk2"] = new[]
        {
            "....KKKKKKKK....",
            "..KKHHHHHHHHKK..",
            ".KHHHHHHHHHHHHK.",
            ".KHHHHHHHHHHKKK.",
            "KHHHHHHHHKSSSHK.",
            "KHHHHHHHKSKKSSK.",
            "KHHHHHHHKSSSSSK.",
            "KHHHHHHHHSSSSSK.",
            ".KKHHHHHHSSSSKK.",
            "...KKSSSSSSKK...",
            "...KWWWWWWWWK...",
            "...KWKDDDDKWK...",
            "...KWKDDDDKWK...",
            "...KKKDDDDKKK...",
            "....KPPPPPPK....",
            ".....KPPKPPK....",
            ".....KSSKSSK....",
            ".....KKKKKKK...."
        },
        // Барьер в стиле Undertale (вместо Белой двери)
        ["barrier"] = new[]
        {
            "..WW..WWWW..WW..",
            "..WW..WWWW..WW..",
            ".GGGGGGGGGGGGGG.",
            "..WW..WWWW..WW..",
            "..WW..CCCC..WW..",
            ".GGGGWWCCWWGGGG.",
            "..WW..WWWW..WW..",
            "..WW..WWWW..WW..",
            ".GGGGWWCCWWGGGG.",
            "..WW..CCCC..WW..",
            "..WW..WWWW..WW..",
            ".GGGGGGGGGGGGGG.",
            "..WW..WWWW..WW..",
            "..WW..CCCC..WW..",
            ".GGGGWWCCWWGGGG.",
            "..WW..WWWW..WW..",
            "..WW..WWWW..WW..",
            "..WW..WWWW..WW.."
        },
        // Красный телевизор (SavePoint в White Nook)
        ["tv_save"] = new[]
        {
            "..KK........KK..",
            "...KK......KK...",
            "....KKKKKKKK....",
            "..KKRRRRRRRRKK..",
            ".KRRRRRRRRRRRRK.",
            ".KRCCCCCCCCCCRK.",
            ".KRCWWCCCCWWCRK.",
            ".KRCCCCCCCCCCRK.",
            ".KRCGGGGGGGGCRK.",
            ".KRCCCCCCCCCCRK.",
            ".KRRRRRRRRRRRRK.",
            "..KKKKKKKKKKKK..",
            "...KK......KK...",
            "..KKKK....KKKK..",
            "................",
            "................"
        },
        // Светящийся гриб / маяк / осколок (SavePoint)
        ["save_star"] = new[]
        {
            ".......KK.......",
            "......KYYK......",
            "......KYYK......",
            ".....KYYYYK.....",
            ".KKKKYYYYYYKKKK.",
            "KYYYYYYWWYYYYYYK",
            ".KYYYYWWWWYYYYK.",
            "..KYYYWWWWYYYK..",
            "...KYYYYYYYYK...",
            "..KYYYYKKYYYYK..",
            "..KYYYK..KYYYK..",
            ".KYYYK....KYYYK.",
            ".KKKK......KKKK.",
            "................",
            "................",
            "................"
        },
        // Старый блокнот
        ["notebook"] = new[]
        {
            "...KKKKKKKKKK...",
            "..KWWWWWWWWWWK..",
            "..KRWWWWWWWWWK..",
            "..KWDDDDDDDDWK..",
            "..KRWWWWWWWWWK..",
            "..KWDDDDDDWWWK..",
            "..KRWWWWWWWWWK..",
            "..KWDDDDDDDDWK..",
            "..KRWWWWWWWWWK..",
            "..KWDDDDDWWWWK..",
            "..KRWWWWWWWWWK..",
            "..KWWWWWWWWWWK..",
            "...KKKKKKKKKK...",
            "................",
            "................",
            "................"
        },
        // Сломанный плеер
        ["player_device"] = new[]
        {
            "....KKKKKKKK....",
            "...KCCCCCCCCK...",
            "..KCK......KCK..",
            "..KK........KK..",
            "....KKKKKKKK....",
            "...KGGGGGGGGK...",
            "...KGCCCCCCGK...",
            "...KGCCCCCCGK...",
            "...KGGGGGGGGK...",
            "...KGGWWWWGGK...",
            "...KGGWKKWGGK...",
            "...KGGWWWWGGK...",
            "...KGGGGGGGGK...",
            "....KKKKKKKK....",
            "................",
            "................"
        },
        // Белая дверь
        ["white_door"] = new[]
        {
            "...KKKKKKKKKK...",
            "..KWWWWWWWWWWK..",
            "..KWGGGGGGGGWK..",
            "..KWGWWWWWWGWK..",
            "..KWGWWWWWWGWK..",
            "..KWGWWWWWWGWK..",
            "..KWGWWWWWWGWK..",
            "..KWGWWKKWWGWK..",
            "..KWGWWKKWWGWK..",
            "..KWGWWWWWWGWK..",
            "..KWGWWWWWWGWK..",
            "..KWGWWWWWWGWK..",
            "..KWGWWWWWWGWK..",
            "..KWGGGGGGGGWK..",
            "..KWWWWWWWWWWK..",
            "..KKKKKKKKKKKK.."
        },
        // Сундук / коробка
        ["chest"] = new[]
        {
            "................",
            "..KKKKKKKKKKKK..",
            ".KOOOOOOOOOOOOK.",
            ".KOTTTTTTTTTTOK.",
            ".KOOOOOOOOOOOOK.",
            ".KKKKKYYYYKKKKK.",
            ".KTTTTYWWYTTTTK.",
            ".KTTTTYYYYTTTTK.",
            ".KTTTTTTTTTTTTK.",
            ".KOTTTTTTTTTTOK.",
            ".KOOOOOOOOOOOOK.",
            "..KKKKKKKKKKKK..",
            "................",
            "................",
            "................",
            "................"
        },
        // Дерево оригами (декор)
        ["paper_tree"] = new[]
        {
            ".......KK.......",
            "......KWWK......",
            ".....KWCCWK.....",
            "....KWCCCCWK....",
            "...KWCCCCCCWK...",
            "....KKWWWWKK....",
            "...KWCCCCCCWK...",
            "..KWCCCCCCCCWK..",
            ".KWCCCCCCCCCCWK.",
            "..KKKKKKKKKKKK..",
            "......KTTK......",
            "......KTTK......",
            "......KTTK......",
            ".....KKKKKK.....",
            "................",
            "................"
        },
        // Леденцовая пальма (декор пляжа)
        ["sugar_palm"] = new[]
        {
            "..KKKK....KKKK..",
            ".KEEEEKKKKCEEEK.",
            "KEEEEEEKKCCCCEEK",
            ".KK..KTTTTK..KK.",
            ".....KOOOOOK....",
            ".....KTTTTTK....",
            "......KOOOK.....",
            "......KTTTK.....",
            "......KOOOK.....",
            "......KTTTK.....",
            ".....KOOOOOK....",
            "....KKKKKKKKK...",
            "................",
            "................",
            "................",
            "................"
        },
        // Сломанная машинка (декор парковки)
        ["toy_car"] = new[]
        {
            "................",
            "................",
            "....KKKKKKKK....",
            "...KRCCCCCCRK...",
            "..KRRCCCCCCRRK..",
            ".KRRRRRRRRRRRRK.",
            ".KRYYRRRRRRYYRK.",
            ".KRRRRRRRRRRRRK.",
            ".KKDKKK..KKDKKK.",
            "..KGGK....KGGK..",
            "...KK......KK...",
            "................",
            "................",
            "................",
            "................",
            "................"
        },
        // Готический витраж (декор замка)
        ["stained_glass"] = new[]
        {
            ".....KKKKKK.....",
            "....KVVCCVVK....",
            "...KVVYWWYVVK...",
            "..KVVYYWWYYVVK..",
            "..KCCVVRRVVCCK..",
            "..KCCVVRRVVCCK..",
            "..KVVYYWWYYVVK..",
            "..KVVCCRRCCVVK..",
            "..KVVCCRRCCVVK..",
            "..KVVCCRRCCVVK..",
            "..KVVCCRRCCVVK..",
            "..KGGGGGGGGGGK..",
            "..KKKKKKKKKKKK..",
            "................",
            "................",
            "................"
        },
        // Враг 1: Забытый Будильник
        ["alarm"] = new[]
        {
            ".KKKK......KKKK.",
            "KYYYYK....KYYYYK",
            ".KKKK.KKKK.KKKK.",
            "....KKRRRRKK....",
            "..KKRRRRRRRRKK..",
            ".KRRWWWWWWWWRRK.",
            ".KRWWKKKKKWWWRK.",
            ".KRWKKWWWKWWWRK.",
            ".KRWWWKWWWWWWWK.",
            ".KRWWWWKKKKWWRK.",
            ".KRRWWWWWWWWRRK.",
            "..KKRRRRRRRRKK..",
            "...KK......KK...",
            "..KKKK....KKKK..",
            "................",
            "................"
        },
        // Враг 2: Шуршащий Лист
        ["paper_leaf"] = new[]
        {
            "...KKKKKKKKKK...",
            "..KWWWWWWWWWWK..",
            "..KWCCCCCCCCWK..",
            "..KWWWWWWWWWWK..",
            "..KWKKWWWWKKWK..",
            "..KWKKWWWWKKWK..",
            "..KWCCCCCCCCWK..",
            "..KWWWWKKWWWWK..",
            "..KWCCCCCCCCWK..",
            "..KWWWWWWWWWWK..",
            "...KWWWWWWWWK...",
            "....KWWWWWWK....",
            ".....KKKKKK.....",
            "................",
            "................",
            "................"
        },
        // Враг 3: Грустный Желейный Медведь
        ["jelly_bear"] = new[]
        {
            "..KKK......KKK..",
            ".KFFFK....KFFFK.",
            ".KFFFFKKKKFFFFK.",
            ".KFFFFFFFFFFFFK.",
            ".KFFKKFFFFKKFFK.",
            ".KFFCCFFFFCCFFK.",
            ".KFFFFKKKKFFFFK.",
            "..KFFFFFFFFFFK..",
            ".KFFFFFFFFFFFFK.",
            ".KFFKFFFFFFKFFK.",
            ".KFFKFFFFFFKFFK.",
            "..KKFFFFFFFFKK..",
            "...KFFK..KFFK...",
            "...KKKK..KKKK...",
            "................",
            "................"
        },
        // Враг 4: Разбитая Ракушка
        ["broken_shell"] = new[]
        {
            "....KKKKKKKK....",
            "..KKOOOOOOOOOK..",
            ".KOOYYYYYYYYOOK.",
            "KOOYYKKOOYYKKOOK",
            "KOOYKKKOOYKKKOOK",
            "KOOYYKKOOYYKKOOK",
            ".KOOOOOOOOOOOOK.",
            ".KOOCCCCCCCCOOK.",
            "..KKCCCCCCCCKK..",
            "...KKKKKKKKKK...",
            "................",
            "................",
            "................",
            "................",
            "................",
            "................"
        },
        // Враг 5: Заводной Рыцарь
        ["clockwork_knight"] = new[]
        {
            "......KKKK......",
            ".....KGGGGK.....",
            "....KGGGGGGK....",
            "....KGKKKKGK....",
            "....KGKRRKGK....",
            ".....KGGGGK.....",
            "..KKKGGGGGGKKK..",
            ".KYYKGGGGGGKGGK.",
            ".KYYKGGGGGGKGGK.",
            "..KKKGGGGGGKKK..",
            "....KGGGGGGK....",
            "....KGG..GGK....",
            "....KGG..GGK....",
            "...KKKK..KKKK...",
            "................",
            "................"
        },
        // Враг 6: Потерянная Батарейка
        ["battery"] = new[]
        {
            ".....KKKKKK.....",
            ".....KGGGGK.....",
            "...KKKKKKKKKK...",
            "..KYYYYYYYYYYK..",
            "..KYYYYYYYYYYK..",
            "..KYYKKYYKKYYK..",
            "..KYYYYYYYYYYK..",
            "..KDDDDDDDDDDK..",
            "..KDDDDDDDDDDK..",
            "..KDDDDDDDDDDK..",
            "..KRRRRRRRRRRK..",
            "..KRRRRRRRRRRK..",
            "...KKKKKKKKKK...",
            "................",
            "................",
            "................"
        },
        // Враг 7: Тень Сомнения
        ["shadow_doubt"] = new[]
        {
            "....KKKKKKKK....",
            "...KVVVVVVVVK...",
            "..KVVDDDDDDVVK..",
            "..KVDWWDDWWDVK..",
            "..KVDWWDDWWDVK..",
            "..KVVDDDDDDVVK..",
            "...KVVDDDDVVK...",
            "..KVVVVVVVVVVK..",
            ".KVV.KVVVVK.VVK.",
            "KVV..KVVVVK..VVK",
            ".....KVVVVK.....",
            "....KVV..VVK....",
            "...KVV....VVK...",
            "................",
            "................",
            "................"
        },
        // Враг 8: Шепчущий Бюст
        ["whisper_bust"] = new[]
        {
            "....KKKKKKKK....",
            "...KGGGGGGGGK...",
            "..KGGWWWWWWGGK..",
            "..KGWVVGGVVWGK..",
            "..KGGWWWWWWGGK..",
            "..KGGWKKKKWGGK..",
            "...KGGGGGGGGK...",
            "..KGGGGGGGGGGK..",
            ".KGGGGGGGGGGGGK.",
            ".KGGGGGGGGGGGGK.",
            "..KKKKKKKKKKKK..",
            "...KDDDDDDDDK...",
            "..KKKKKKKKKKKK..",
            "................",
            "................",
            "................"
        },
        // Финальный Босс: Внутренний Кошмар (Shadow Self)
        ["shadow_boss"] = new[]
        {
            "..KK..KKKK..KK..",
            ".KRRKKVVVVKKRRK.",
            ".KRRRRVVVVRRRRK.",
            "..KKVVVVVVVVKK..",
            "..KVVRRRRRRVVK..",
            ".KVVRRWWWWWRRVVK",
            ".KVVRRWKKWWRRVVK",
            ".KVVRRRRRRRRRVVK",
            "..KVVVKKKKVVVK..",
            ".KVVVVVVVVVVVVK.",
            "KVV.KVVVVVVVK.VVK",
            "KVV.KVVVVVVVK.VVK",
            "....KVVV.VVVK...",
            "...KVVV...VVVK..",
            "..KKKK.....KKKK.",
            "................"
        }
    };

    public static ImageSource GetSprite(string key, bool flipHorizontal = false)
    {
        string cacheKey = $"{key}_{(flipHorizontal ? "L" : "R")}";
        return Cache.GetOrAdd(cacheKey, _ => BuildBitmap(key, flipHorizontal));
    }

    private static ImageSource BuildBitmap(string key, bool flipHorizontal)
    {
        if (!Sprites.TryGetValue(key, out var rows))
            rows = Sprites["chest"];

        int height = rows.Length;
        int width = rows[0].Length;
        var wb = new WriteableBitmap(width, height, 96, 96, PixelFormats.Bgra32, null);
        byte[] pixels = new byte[width * height * 4];

        for (int y = 0; y < height; y++)
        {
            string row = rows[y];
            for (int x = 0; x < width; x++)
            {
                int srcX = flipHorizontal ? (width - 1 - x) : x;
                char code = srcX < row.Length ? row[srcX] : '.';
                Color c = Palette.GetValueOrDefault(code, Colors.Transparent);

                int idx = (y * width + x) * 4;
                pixels[idx + 0] = c.B;
                pixels[idx + 1] = c.G;
                pixels[idx + 2] = c.R;
                pixels[idx + 3] = c.A;
            }
        }

        wb.WritePixels(new Int32Rect(0, 0, width, height), pixels, width * 4, 0);
        wb.Freeze();
        return wb;
    }
}
