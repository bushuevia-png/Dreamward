using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Dreamward.Models;

public enum FearState
{
    Stable = 0,   // 0–30%
    Anxiety = 1,  // 31–70%
    Panic = 2     // 71–100%
}

public enum ItemCategory
{
    RestoreHP,
    RestoreSP,
    ReduceFear
}

public class PlayerProfile
{
    [Key]
    public int Id { get; set; }
    public string PlayerName { get; set; } = "Шторм";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

public class SaveSlot
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int SlotId { get; set; }
    public string HeroName { get; set; } = "Шторм";
    public string LocationId { get; set; } = "white_nook_1";
    public string LocationTitle { get; set; } = "White Nook — Белый покой";
    public double PlayerX { get; set; } = 420;
    public double PlayerY { get; set; } = 195;
    public int CurrentHP { get; set; } = 100;
    public int MaxHP { get; set; } = 100;
    public int CurrentSP { get; set; } = 60;
    public int MaxSP { get; set; } = 60;
    public int FearLevel { get; set; } = 0;
    public string InventoryJson { get; set; } = "[]";
    public string StoryFlagsJson { get; set; } = "[]";
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    [JsonIgnore]
    public string SummaryLine =>
        $"Слот #{SlotId} [{HeroName}] | {LocationTitle} | HP {CurrentHP}/{MaxHP} | SP {CurrentSP}/{MaxSP} | Страх {FearLevel}% | {UpdatedAt:dd.MM HH:mm}";
}

public class PlaythroughStats
{
    [Key]
    public int Id { get; set; }
    public int BattlesWon { get; set; }
    public int EnemiesSpared { get; set; }
    public int ItemsUsed { get; set; }
    public int PeakFearLevel { get; set; }
}

public class Achievement
{
    [Key]
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsUnlocked { get; set; }

    [JsonIgnore]
    public string StatusMarker => IsUnlocked ? "[★]" : "[ ]";
}

public class HighScoreRecord
{
    [Key]
    public int Id { get; set; }
    public string PlayerName { get; set; } = string.Empty;
    public int Score { get; set; }
    public string RoomName { get; set; } = string.Empty;
    public DateTime AchievedAt { get; set; } = DateTime.Now;
}

public partial class InventoryItem : ObservableObject
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public ItemCategory Category { get; set; }
    public int EffectValue { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DisplayTitle))]
    private int _quantity = 1;

    [JsonIgnore]
    public string EffectBadge => Category switch
    {
        ItemCategory.RestoreHP => $"+{EffectValue} HP",
        ItemCategory.RestoreSP => $"+{EffectValue} SP",
        ItemCategory.ReduceFear => $"-{EffectValue}% FEAR",
        _ => string.Empty
    };

    [JsonIgnore]
    public string DisplayTitle => $"{Name} (x{Quantity}) [{EffectBadge}]";
}
