using System;
using System.Collections.Generic;
using System.Windows;
using Dreamward.Models;

namespace Dreamward.Services;

/// <summary>
/// Фабрика мира «Dreamward (Somnium)»: 5 локаций, 15 комнат,
/// случайная генерация врагов и предметов на локациях, пиксельное оформление окружения.
/// </summary>
public static class WorldFactory
{
    public static Dictionary<string, RoomData> CreateWorld(Random? rng = null)
    {
        rng ??= new Random();

        var rooms = new Dictionary<string, RoomData>
        {
            // =========================================================================
            // 1. WHITE NOOK (Лобби — Белый покой, 1 зацикленная комната без врагов)
            // =========================================================================
            ["white_nook_1"] = new RoomData
            {
                Id = "white_nook_1",
                Title = "White Nook — Белый покой",
                Location = LocationType.WhiteNook,
                IsLoopingSpace = true,
                BackgroundHex = "#121216",
                FloorPatternKey = "white_nook",
                FloorAccentHex = "#2A2A35",
                Objects = new List<WorldObject>
                {
                    new()
                    {
                        Id = "wn_tv_save",
                        SpriteKey = "tv_save",
                        Title = "Красный телевизор",
                        InteractionText = "* (Старый красный телевизор тихо шипит белым шумом. HP и SP восстановлены, Страх отступил. Прогресс сохранён.)",
                        Type = WorldObjectType.SavePoint,
                        X = 160, Y = 110, HomeX = 160, HomeY = 110, Width = 48, Height = 48, ColorHex = "#FF4444"
                    },
                    new()
                    {
                        Id = "wn_notebook",
                        SpriteKey = "notebook",
                        Title = "Старый блокнот",
                        InteractionText = "* (На полях тетради выведено углём: «Пройди через 4 сна и встреть свою тень. Прошлое не исчезнет, пока ты бежишь».)",
                        Type = WorldObjectType.LoreSymbol,
                        X = 270, Y = 290, HomeX = 270, HomeY = 290, Width = 44, Height = 44, ColorHex = "#FFFFFF"
                    },
                    new()
                    {
                        Id = "wn_player",
                        SpriteKey = "player_device",
                        Title = "Сломанный плеер",
                        InteractionText = "* (Из потёртых наушников доносится замедленная колыбельная. Кажется, это мелодия из детства.)",
                        Type = WorldObjectType.LoreSymbol,
                        X = 540, Y = 115, HomeX = 540, HomeY = 115, Width = 44, Height = 44, ColorHex = "#00FFFF"
                    },
                    new()
                    {
                        Id = "wn_white_door",
                        SpriteKey = "white_door",
                        Title = "Белая дверь",
                        InteractionText = "* (Вы открываете Белую дверь. За порогом шелестит бумажный ветер...)",
                        Type = WorldObjectType.DoorToNextRoom,
                        TargetRoomId = "paper_forest_1",
                        X = 720, Y = 175, HomeX = 720, HomeY = 175, Width = 48, Height = 72, ColorHex = "#FFFFFF"
                    }
                }
            },

            // =========================================================================
            // 2. PAPER FOREST (Лес Бумажных Деревьев, 3 комнаты)
            // =========================================================================
            ["paper_forest_1"] = new RoomData
            {
                Id = "paper_forest_1",
                Title = "Paper Forest — Тетрадная опушка (1/3)",
                Location = LocationType.PaperForest,
                BackgroundHex = "#101924",
                FloorPatternKey = "paper_forest",
                FloorAccentHex = "#243B55",
                PrevRoomId = "white_nook_1",
                NextRoomId = "paper_forest_2",
                Objects = new List<WorldObject>
                {
                    new() { Id = "pf1_save", SpriteKey = "save_star", Title = "Светящийся гриб", InteractionText = "* (Шелест бумажных крон успокаивает мысли. Силы восстановлены, игра сохранена.)", Type = WorldObjectType.SavePoint, X = 135, Y = 270, HomeX = 135, HomeY = 270, ColorHex = "#FFFF00" },
                    new() { Id = "pf1_tree_1", SpriteKey = "paper_tree", Title = "Бумажное дерево", Type = WorldObjectType.Decor, X = 230, Y = 70, HomeX = 230, HomeY = 70, Width = 48, Height = 56 },
                    new() { Id = "pf1_tree_2", SpriteKey = "paper_tree", Title = "Бумажное дерево", Type = WorldObjectType.Decor, X = 670, Y = 310, HomeX = 670, HomeY = 310, Width = 48, Height = 56 }
                }
            },
            ["paper_forest_2"] = new RoomData
            {
                Id = "paper_forest_2",
                Title = "Paper Forest — Роща Оригами (2/3)",
                Location = LocationType.PaperForest,
                BackgroundHex = "#111C28",
                FloorPatternKey = "paper_forest",
                FloorAccentHex = "#243B55",
                PrevRoomId = "paper_forest_1",
                NextRoomId = "paper_forest_3",
                Objects = new List<WorldObject>
                {
                    new() { Id = "pf2_lore", SpriteKey = "notebook", Title = "Тетрадный указатель", InteractionText = "* (На полях написано: «Если враг дрожит — попробуй поговорить с ним через ACT / SKILL».)", Type = WorldObjectType.LoreSymbol, X = 210, Y = 110, HomeX = 210, HomeY = 110, ColorHex = "#A8DADC" },
                    new() { Id = "pf2_tree_1", SpriteKey = "paper_tree", Title = "Бумажное дерево", Type = WorldObjectType.Decor, X = 420, Y = 75, HomeX = 420, HomeY = 75, Width = 48, Height = 56 },
                    new() { Id = "pf2_tree_2", SpriteKey = "paper_tree", Title = "Бумажное дерево", Type = WorldObjectType.Decor, X = 310, Y = 305, HomeX = 310, HomeY = 305, Width = 48, Height = 56 }
                }
            },
            ["paper_forest_3"] = new RoomData
            {
                Id = "paper_forest_3",
                Title = "Paper Forest — Край Тетради (3/3)",
                Location = LocationType.PaperForest,
                BackgroundHex = "#121E2C",
                FloorPatternKey = "paper_forest",
                FloorAccentHex = "#243B55",
                PrevRoomId = "paper_forest_2",
                NextRoomId = "sugar_beach_1",
                Objects = new List<WorldObject>
                {
                    new() { Id = "pf3_lore", SpriteKey = "paper_tree", Title = "Оригами-указатель", InteractionText = "* (Бумажная стрелка указывает на восток: «К Пляжу из Сахара →».)", Type = WorldObjectType.LoreSymbol, X = 710, Y = 265, HomeX = 710, HomeY = 265, Width = 48, Height = 56, ColorHex = "#E0E0E0" },
                    new() { Id = "pf3_tree_1", SpriteKey = "paper_tree", Title = "Бумажное дерево", Type = WorldObjectType.Decor, X = 190, Y = 85, HomeX = 190, HomeY = 85, Width = 48, Height = 56 }
                }
            },

            // =========================================================================
            // 3. SUGAR BEACH (Пляж из Сахара, 3 комнаты)
            // =========================================================================
            ["sugar_beach_1"] = new RoomData
            {
                Id = "sugar_beach_1",
                Title = "Sugar Beach — Карамельный берег (1/3)",
                Location = LocationType.SugarBeach,
                BackgroundHex = "#221526",
                FloorPatternKey = "sugar_beach",
                FloorAccentHex = "#482B52",
                PrevRoomId = "paper_forest_3",
                NextRoomId = "sugar_beach_2",
                Objects = new List<WorldObject>
                {
                    new() { Id = "sb1_save", SpriteKey = "save_star", Title = "Карамельный маяк", InteractionText = "* (Сладкий запах лимонада и тёплый свет маяка убаюкивают тревогу. Прогресс сохранён.)", Type = WorldObjectType.SavePoint, X = 140, Y = 135, HomeX = 140, HomeY = 135, ColorHex = "#FFFF00" },
                    new() { Id = "sb1_palm_1", SpriteKey = "sugar_palm", Title = "Леденцовая пальма", Type = WorldObjectType.Decor, X = 290, Y = 70, HomeX = 290, HomeY = 70, Width = 48, Height = 56 },
                    new() { Id = "sb1_palm_2", SpriteKey = "sugar_palm", Title = "Леденцовая пальма", Type = WorldObjectType.Decor, X = 680, Y = 300, HomeX = 680, HomeY = 300, Width = 48, Height = 56 }
                }
            },
            ["sugar_beach_2"] = new RoomData
            {
                Id = "sugar_beach_2",
                Title = "Sugar Beach — Лимонадная лагуна (2/3)",
                Location = LocationType.SugarBeach,
                BackgroundHex = "#26172B",
                FloorPatternKey = "sugar_beach",
                FloorAccentHex = "#482B52",
                PrevRoomId = "sugar_beach_1",
                NextRoomId = "sugar_beach_3",
                Objects = new List<WorldObject>
                {
                    new() { Id = "sb2_palm_1", SpriteKey = "sugar_palm", Title = "Леденцовая пальма", Type = WorldObjectType.Decor, X = 210, Y = 290, HomeX = 210, HomeY = 290, Width = 48, Height = 56 },
                    new() { Id = "sb2_palm_2", SpriteKey = "sugar_palm", Title = "Леденцовая пальма", Type = WorldObjectType.Decor, X = 620, Y = 80, HomeX = 620, HomeY = 80, Width = 48, Height = 56 }
                }
            },
            ["sugar_beach_3"] = new RoomData
            {
                Id = "sugar_beach_3",
                Title = "Sugar Beach — Леденцовый пирс (3/3)",
                Location = LocationType.SugarBeach,
                BackgroundHex = "#211626",
                FloorPatternKey = "sugar_beach",
                FloorAccentHex = "#482B52",
                PrevRoomId = "sugar_beach_2",
                NextRoomId = "toy_parking_1",
                Objects = new List<WorldObject>
                {
                    new() { Id = "sb3_lore", SpriteKey = "sugar_palm", Title = "Граница берега", InteractionText = "* (Сахарный песок сменяется холодным серым асфальтом. Впереди — Парковка Игрушек.)", Type = WorldObjectType.LoreSymbol, X = 710, Y = 195, HomeX = 710, HomeY = 195, Width = 48, Height = 56, ColorHex = "#FFD166" }
                }
            },

            // =========================================================================
            // 4. TOY PARKING (Заброшенная Парковка Игрушек, 4 комнаты)
            // =========================================================================
            ["toy_parking_1"] = new RoomData
            {
                Id = "toy_parking_1",
                Title = "Toy Parking — Въезд на парковку (1/4)",
                Location = LocationType.ToyParking,
                BackgroundHex = "#181B20",
                FloorPatternKey = "toy_parking",
                FloorAccentHex = "#343A46",
                PrevRoomId = "sugar_beach_3",
                NextRoomId = "toy_parking_2",
                Objects = new List<WorldObject>
                {
                    new() { Id = "tp1_save", SpriteKey = "save_star", Title = "Мерцающий светофор", InteractionText = "* (Жёлтый сигнал светофора мягко мигает в полумраке. Силы восстановлены, прогресс сохранён.)", Type = WorldObjectType.SavePoint, X = 140, Y = 215, HomeX = 140, HomeY = 215, ColorHex = "#FFFF00" },
                    new() { Id = "tp1_car", SpriteKey = "toy_car", Title = "Сломанная машинка", InteractionText = "* (Пластиковое колесо отвалилось. Кто-то давно оставил её здесь, спеша повзрослеть.)", Type = WorldObjectType.LoreSymbol, X = 320, Y = 95, HomeX = 320, HomeY = 95, Width = 52, Height = 44, ColorHex = "#FF6666" }
                }
            },
            ["toy_parking_2"] = new RoomData
            {
                Id = "toy_parking_2",
                Title = "Toy Parking — Ряд сломанных механизмов (2/4)",
                Location = LocationType.ToyParking,
                BackgroundHex = "#17191E",
                FloorPatternKey = "toy_parking",
                FloorAccentHex = "#343A46",
                PrevRoomId = "toy_parking_1",
                NextRoomId = "toy_parking_3",
                Objects = new List<WorldObject>
                {
                    new() { Id = "tp2_car1", SpriteKey = "toy_car", Title = "Ржавая машинка", Type = WorldObjectType.Decor, X = 220, Y = 295, HomeX = 220, HomeY = 295, Width = 52, Height = 44 },
                    new() { Id = "tp2_car2", SpriteKey = "toy_car", Title = "Педальное авто", Type = WorldObjectType.Decor, X = 640, Y = 90, HomeX = 640, HomeY = 90, Width = 52, Height = 44 }
                }
            },
            ["toy_parking_3"] = new RoomData
            {
                Id = "toy_parking_3",
                Title = "Toy Parking — Сектор разряженных огней (3/4)",
                Location = LocationType.ToyParking,
                BackgroundHex = "#15171C",
                FloorPatternKey = "toy_parking",
                FloorAccentHex = "#343A46",
                PrevRoomId = "toy_parking_2",
                NextRoomId = "toy_parking_4",
                Objects = new List<WorldObject>
                {
                    new() { Id = "tp3_car1", SpriteKey = "toy_car", Title = "Игрушечный фургон", Type = WorldObjectType.Decor, X = 250, Y = 105, HomeX = 250, HomeY = 105, Width = 52, Height = 44 }
                }
            },
            ["toy_parking_4"] = new RoomData
            {
                Id = "toy_parking_4",
                Title = "Toy Parking — Ворота в Тень (4/4)",
                Location = LocationType.ToyParking,
                BackgroundHex = "#13151B",
                FloorPatternKey = "toy_parking",
                FloorAccentHex = "#343A46",
                PrevRoomId = "toy_parking_3",
                NextRoomId = "shadow_castle_1",
                Objects = new List<WorldObject>
                {
                    new() { Id = "tp4_lore", SpriteKey = "stained_glass", Title = "Врата Замка Тени", InteractionText = "* (Впереди возвышаются тёмные шпили Замка Ночной Тени. Обратный путь всё ещё открыт.)", Type = WorldObjectType.LoreSymbol, X = 710, Y = 185, HomeX = 710, HomeY = 185, Width = 48, Height = 56, ColorHex = "#C77DFF" }
                }
            },

            // =========================================================================
            // 5. SHADOW CASTLE (Замок Ночной Тени, 4 комнаты + Финальный Босс)
            // =========================================================================
            ["shadow_castle_1"] = new RoomData
            {
                Id = "shadow_castle_1",
                Title = "Shadow Castle — Галерея Витражей (1/4)",
                Location = LocationType.ShadowCastle,
                BackgroundHex = "#140C22",
                FloorPatternKey = "shadow_castle",
                FloorAccentHex = "#361D57",
                PrevRoomId = "toy_parking_4",
                NextRoomId = "shadow_castle_2",
                Objects = new List<WorldObject>
                {
                    new() { Id = "sc1_glass1", SpriteKey = "stained_glass", Title = "Витраж памяти", Type = WorldObjectType.Decor, X = 230, Y = 65, HomeX = 230, HomeY = 65, Width = 48, Height = 56 },
                    new() { Id = "sc1_glass2", SpriteKey = "stained_glass", Title = "Витраж надежды", Type = WorldObjectType.Decor, X = 610, Y = 65, HomeX = 610, HomeY = 65, Width = 48, Height = 56 }
                }
            },
            ["shadow_castle_2"] = new RoomData
            {
                Id = "shadow_castle_2",
                Title = "Shadow Castle — Коридор Шёпота (2/4)",
                Location = LocationType.ShadowCastle,
                BackgroundHex = "#11091E",
                FloorPatternKey = "shadow_castle",
                FloorAccentHex = "#361D57",
                PrevRoomId = "shadow_castle_1",
                NextRoomId = "shadow_castle_3",
                Objects = new List<WorldObject>
                {
                    new() { Id = "sc2_glass1", SpriteKey = "stained_glass", Title = "Витраж страха", Type = WorldObjectType.Decor, X = 415, Y = 65, HomeX = 415, HomeY = 65, Width = 48, Height = 56 }
                }
            },
            ["shadow_castle_3"] = new RoomData
            {
                Id = "shadow_castle_3",
                Title = "Shadow Castle — Последний Коридор (3/4)",
                Location = LocationType.ShadowCastle,
                BackgroundHex = "#0E0719",
                FloorPatternKey = "shadow_castle",
                FloorAccentHex = "#361D57",
                PrevRoomId = "shadow_castle_2",
                NextRoomId = "shadow_castle_4",
                Objects = new List<WorldObject>
                {
                    new() { Id = "sc3_save", SpriteKey = "save_star", Title = "Осколок витража", InteractionText = "* (Конец пути совсем близко. Золотой луч сквозь витраж восстанавливает все силы. Игра сохранена.)", Type = WorldObjectType.SavePoint, X = 420, Y = 195, HomeX = 420, HomeY = 195, ColorHex = "#FFFF00" },
                    new() { Id = "sc3_glass1", SpriteKey = "stained_glass", Title = "Золотой витраж", Type = WorldObjectType.Decor, X = 220, Y = 65, HomeX = 220, HomeY = 65, Width = 48, Height = 56 },
                    new() { Id = "sc3_glass2", SpriteKey = "stained_glass", Title = "Золотой витраж", Type = WorldObjectType.Decor, X = 620, Y = 65, HomeX = 620, HomeY = 65, Width = 48, Height = 56 }
                }
            },
            ["shadow_castle_4"] = new RoomData
            {
                Id = "shadow_castle_4",
                Title = "Shadow Castle — Тронный зал Сновидения (4/4)",
                Location = LocationType.ShadowCastle,
                BackgroundHex = "#080410",
                FloorPatternKey = "shadow_castle",
                FloorAccentHex = "#361D57",
                PrevRoomId = "shadow_castle_3",
                Objects = new List<WorldObject>
                {
                    new() { Id = "sc4_glass1", SpriteKey = "stained_glass", Title = "Тронный витраж", Type = WorldObjectType.Decor, X = 200, Y = 60, HomeX = 200, HomeY = 60, Width = 48, Height = 56 },
                    new() { Id = "sc4_glass2", SpriteKey = "stained_glass", Title = "Тронный витраж", Type = WorldObjectType.Decor, X = 630, Y = 60, HomeX = 630, HomeY = 60, Width = 48, Height = 56 },
                    new()
                    {
                        Id = "sc4_boss",
                        SpriteKey = "shadow_boss",
                        Title = "Внутренний Кошмар (Shadow Self)",
                        InteractionText = "* (Ваше собственное отражение встаёт с трона: «Ты правда готов проснуться и встретить правду?»)",
                        Type = WorldObjectType.EnemyEncounter,
                        X = 560, Y = 185, HomeX = 560, HomeY = 185,
                        PatrolRangeX = 24, PatrolRangeY = 48, MoveSpeed = 1.6, AggroRadius = 210,
                        Width = 60, Height = 60, ColorHex = "#FF2A85",
                        EnemyData = new EnemyModel
                        {
                            Id = "boss_shadow_self",
                            SpriteKey = "shadow_boss",
                            Name = "Внутренний Кошмар (Shadow Self)",
                            Description = "ФИНАЛЬНЫЙ БОСС | АТК 25 | Страх +28%. Ваше отражение. Его можно победить силой или принять через ACT и MERCY.",
                            FlavorText = "* Внутренний Кошмар смотрит прямо в вашу душу. Воздух тяжелеет.",
                            AccentHex = "#FF2A85",
                            IsBoss = true,
                            MaxHp = 160,
                            Hp = 160,
                            AttackDamage = 25,
                            FearInflicted = 28
                        }
                    }
                }
            }
        };

        // Процедурная генерация случайного количества врагов (1-3) и предметов (0-2)
        // во всех боевых комнатах (кроме стартовой White Nook и тронного зала босса).
        foreach (var room in rooms.Values)
        {
            if (room.Location == LocationType.WhiteNook || room.Id == "shadow_castle_4")
                continue;

            PopulateRandomEncountersAndLoot(room, rng);
        }

        return rooms;
    }

    private static void PopulateRandomEncountersAndLoot(RoomData room, Random rng)
    {
        var occupied = new List<Rect>
        {
            // Зона появления игрока у левого и правого проходов
            new(0, 120, 140, 180),
            new(740, 120, 140, 180)
        };

        foreach (var existing in room.Objects)
        {
            occupied.Add(new Rect(existing.X - 24, existing.Y - 24, existing.Width + 48, existing.Height + 48));
        }

        // 1. Случайное количество врагов от 1 до 3
        int enemyCount = rng.Next(1, 4);
        var enemyPool = GetEnemyPoolForLocation(room.Location);

        for (int i = 0; i < enemyCount; i++)
        {
            if (!TryFindFreePosition(rng, occupied, 48, 48, out double x, out double y))
                break;

            var template = enemyPool[rng.Next(enemyPool.Length)];
            string uid = $"{room.Id}_rnd_enemy_{i}";

            room.Objects.Add(new WorldObject
            {
                Id = uid,
                SpriteKey = template.SpriteKey,
                Title = template.Name,
                InteractionText = $"* ({template.Name} замечает вас и бросается в атаку!)",
                Type = WorldObjectType.EnemyEncounter,
                X = x,
                Y = y,
                HomeX = x,
                HomeY = y,
                PatrolRangeX = rng.Next(45, 95),
                PatrolRangeY = rng.Next(30, 70),
                MoveSpeed = 1.3 + rng.NextDouble() * 0.9,
                AggroRadius = 155,
                DirX = rng.Next(2) == 0 ? 1 : -1,
                DirY = rng.Next(2) == 0 ? 0.6 : -0.6,
                Width = 48,
                Height = 48,
                ColorHex = template.AccentHex,
                EnemyData = template.Clone()
            });
        }

        // 2. Случайное количество предметов/сундуков от 0 до 2
        int lootCount = rng.Next(0, 3);
        var lootPool = GetLootPool();

        for (int j = 0; j < lootCount; j++)
        {
            if (!TryFindFreePosition(rng, occupied, 44, 44, out double x, out double y))
                break;

            var itemTemplate = lootPool[rng.Next(lootPool.Length)];
            string uid = $"{room.Id}_rnd_chest_{j}";

            room.Objects.Add(new WorldObject
            {
                Id = uid,
                SpriteKey = "chest",
                Title = "Сундук с припасами",
                InteractionText = $"* (Вы открыли сундук и нашли: {itemTemplate.Name} [{itemTemplate.EffectBadge}]!)",
                Type = WorldObjectType.Chest,
                X = x,
                Y = y,
                HomeX = x,
                HomeY = y,
                Width = 44,
                Height = 44,
                ColorHex = "#FFA500",
                RewardItem = new InventoryItem
                {
                    Id = $"{uid}_item",
                    Name = itemTemplate.Name,
                    Description = itemTemplate.Description,
                    Category = itemTemplate.Category,
                    EffectValue = itemTemplate.EffectValue,
                    Quantity = 1
                }
            });
        }
    }

    private static bool TryFindFreePosition(Random rng, List<Rect> occupied, double w, double h, out double x, out double y)
    {
        for (int attempt = 0; attempt < 40; attempt++)
        {
            double candidateX = rng.Next(150, 720);
            double candidateY = rng.Next(55, 330);
            var candidateRect = new Rect(candidateX - 18, candidateY - 18, w + 36, h + 36);

            bool overlaps = false;
            foreach (var rect in occupied)
            {
                if (rect.IntersectsWith(candidateRect))
                {
                    overlaps = true;
                    break;
                }
            }

            if (!overlaps)
            {
                occupied.Add(candidateRect);
                x = candidateX;
                y = candidateY;
                return true;
            }
        }

        x = 0;
        y = 0;
        return false;
    }

    private static EnemyModel[] GetEnemyPoolForLocation(LocationType location) => location switch
    {
        LocationType.PaperForest => new[]
        {
            new EnemyModel
            {
                SpriteKey = "alarm",
                Name = "Забытый Будильник",
                Description = "АТК 14 | Страх +16%. Бесконечно отсчитывает минуты до утра, которое не наступает.",
                FlavorText = "* Забытый Будильник нервно тикает. Его стрелки крутятся назад.",
                AccentHex = "#FF6666", MaxHp = 65, Hp = 65, AttackDamage = 14, FearInflicted = 16
            },
            new EnemyModel
            {
                SpriteKey = "paper_leaf",
                Name = "Шуршащий Лист",
                Description = "АТК 13 | Страх +18%. Вырванная страница, исписанная невысказанными извинениями.",
                FlavorText = "* Шуршащий Лист складывается в острый бумажный самолётик.",
                AccentHex = "#66E0FF", MaxHp = 60, Hp = 60, AttackDamage = 13, FearInflicted = 18
            }
        },
        LocationType.SugarBeach => new[]
        {
            new EnemyModel
            {
                SpriteKey = "jelly_bear",
                Name = "Грустный Желейный Медведь",
                Description = "АТК 16 | Страх +15%. Слишком сладкое воспоминание, от которого болят зубы.",
                FlavorText = "* Желейный Медведь дрожит, словно хочет, чтобы его обняли.",
                AccentHex = "#FF88CC", MaxHp = 85, Hp = 85, AttackDamage = 16, FearInflicted = 15
            },
            new EnemyModel
            {
                SpriteKey = "broken_shell",
                Name = "Разбитая Ракушка",
                Description = "АТК 18 | Страх +20%. Хранит эхо давней ссоры.",
                FlavorText = "* Внутри Разбитой Ракушки шумит чёрное море.",
                AccentHex = "#FFD166", MaxHp = 80, Hp = 80, AttackDamage = 18, FearInflicted = 20
            }
        },
        LocationType.ToyParking => new[]
        {
            new EnemyModel
            {
                SpriteKey = "clockwork_knight",
                Name = "Заводной Рыцарь",
                Description = "АТК 20 | Страх +22%. Игрушечный страж, всё ещё охраняющий пустую комнату.",
                FlavorText = "* Заводной Рыцарь поднимает пластмассовый щит и шагает вперёд.",
                AccentHex = "#A0C4FF", MaxHp = 100, Hp = 100, AttackDamage = 20, FearInflicted = 22
            },
            new EnemyModel
            {
                SpriteKey = "battery",
                Name = "Потерянная Батарейка",
                Description = "АТК 19 | Страх +24%. Разряжена почти до нуля, но боится погаснуть.",
                FlavorText = "* Потерянная Батарейка потрескивает статическим электричеством.",
                AccentHex = "#FFFF00", MaxHp = 95, Hp = 95, AttackDamage = 19, FearInflicted = 24
            }
        },
        _ => new[]
        {
            new EnemyModel
            {
                SpriteKey = "shadow_doubt",
                Name = "Тень Сомнения",
                Description = "АТК 22 | Страх +25%. Шепчет, что вы недостаточно старались.",
                FlavorText = "* Тень Сомнения повторяет ваши движения с задержкой в секунду.",
                AccentHex = "#C77DFF", MaxHp = 110, Hp = 110, AttackDamage = 22, FearInflicted = 25
            },
            new EnemyModel
            {
                SpriteKey = "whisper_bust",
                Name = "Шепчущий Бюст",
                Description = "АТК 23 | Страх +26%. Помнит каждую ошибку и не даёт забыть.",
                FlavorText = "* Шепчущий Бюст шелестит каменными губами.",
                AccentHex = "#E0AAFF", MaxHp = 115, Hp = 115, AttackDamage = 23, FearInflicted = 26
            }
        }
    };

    private static InventoryItem[] GetLootPool() => new[]
    {
        new InventoryItem { Name = "Мятная конфетка", Description = "Освежает разум и лечит раны", Category = ItemCategory.RestoreHP, EffectValue = 35 },
        new InventoryItem { Name = "Баночка газировки", Description = "Шипучий напиток из лета", Category = ItemCategory.RestoreHP, EffectValue = 45 },
        new InventoryItem { Name = "Теплое какао", Description = "Согревает душу", Category = ItemCategory.RestoreHP, EffectValue = 60 },
        new InventoryItem { Name = "Песочное печенье", Description = "Восстанавливает энергию умений", Category = ItemCategory.RestoreSP, EffectValue = 30 },
        new InventoryItem { Name = "Пачка леденцов", Description = "Прилив сил для способностей", Category = ItemCategory.RestoreSP, EffectValue = 40 },
        new InventoryItem { Name = "Плюшевый мишка", Description = "Снижает уровень Страха", Category = ItemCategory.ReduceFear, EffectValue = 35 },
        new InventoryItem { Name = "Карманный фонарик", Description = "Рассеивает тревогу", Category = ItemCategory.ReduceFear, EffectValue = 40 },
        new InventoryItem { Name = "Музыкальная шкатулка", Description = "Знакомая мелодия снимает панику", Category = ItemCategory.ReduceFear, EffectValue = 50 }
    };
}
