using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Dreamward.Models;

public enum LocationType
{
    WhiteNook,
    PaperForest,
    SugarBeach,
    ToyParking,
    ShadowCastle
}

public enum WorldObjectType
{
    SavePoint,
    LoreSymbol,
    Chest,
    DoorToNextRoom,
    EnemyEncounter,
    Decor
}

public enum BattleMenuMode
{
    Log,
    Act,
    Item,
    Mercy
}

public enum GameScreenState
{
    StartMenu,
    NameInput,
    Settings,
    Stats,
    Playing
}

public enum DifficultyLevel
{
    Calm,
    Normal,
    Nightmare
}

public partial class EnemyModel : ObservableObject
{
    public string Id { get; init; } = string.Empty;
    public string SpriteKey { get; init; } = "shadow";
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string FlavorText { get; init; } = string.Empty;
    public string AccentHex { get; init; } = "#FFFFFF";
    public bool IsBoss { get; init; }

    [ObservableProperty] private int _hp;
    [ObservableProperty] private int _maxHp;
    [ObservableProperty] private int _attackDamage;
    [ObservableProperty] private int _fearInflicted;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanBeSpared))]
    private int _mercyProgress;

    public bool CanBeSpared => MercyProgress >= 100;

    public EnemyModel Clone() => new()
    {
        Id = Id,
        SpriteKey = SpriteKey,
        Name = Name,
        Description = Description,
        FlavorText = FlavorText,
        AccentHex = AccentHex,
        IsBoss = IsBoss,
        Hp = MaxHp,
        MaxHp = MaxHp,
        AttackDamage = AttackDamage,
        FearInflicted = FearInflicted,
        MercyProgress = 0
    };
}

/// <summary>
/// Интерактивный объект или подвижный НПС/враг на карте.
/// Поддерживает патрулирование и преследование игрока при приближении.
/// </summary>
public partial class WorldObject : ObservableObject
{
    public string Id { get; init; } = string.Empty;
    public string SpriteKey { get; init; } = "chest";
    public string Title { get; init; } = string.Empty;
    public string InteractionText { get; init; } = string.Empty;
    public WorldObjectType Type { get; init; }

    [ObservableProperty] private double _x;
    [ObservableProperty] private double _y;

    public double HomeX { get; init; }
    public double HomeY { get; init; }
    public double PatrolRangeX { get; init; }
    public double PatrolRangeY { get; init; }
    public double MoveSpeed { get; init; }
    public double AggroRadius { get; init; } = 165;
    public double DirX { get; set; } = 1;
    public double DirY { get; set; } = 0.5;

    [ObservableProperty] private bool _isChasing;
    [ObservableProperty] private bool _facingLeft;

    public double Width { get; init; } = 44;
    public double Height { get; init; } = 44;
    public string ColorHex { get; init; } = "#FFFFFF";
    public string? TargetRoomId { get; init; }
    public InventoryItem? RewardItem { get; init; }
    public EnemyModel? EnemyData { get; init; }

    public bool ShowNameLabel => Type != WorldObjectType.Decor;
    public bool IsSolidObstacle => Type == WorldObjectType.Decor;
}

public class RoomData
{
    public string Id { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public LocationType Location { get; init; }
    public bool IsLoopingSpace { get; init; }
    public string BackgroundHex { get; init; } = "#000000";
    public string FloorPatternKey { get; init; } = "default";
    public string FloorAccentHex { get; init; } = "#222222";
    public string? PrevRoomId { get; init; }
    public string? NextRoomId { get; init; }
    public List<WorldObject> Objects { get; init; } = new();
}
