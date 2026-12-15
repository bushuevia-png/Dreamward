using System;
using System.Collections.Generic;
using System.Linq;
using Dreamward.Data;
using Dreamward.Models;

namespace Dreamward.Services;

public class SqliteGameDataService : IGameDataService
{
    private readonly Func<DreamwardDbContext> _contextFactory;
    private readonly Dictionary<int, SaveSlot> _memoryFallbackSlots = new();
    private string _cachedHeroName = "Шторм";
    private bool _dbAvailable;

    public SqliteGameDataService(Func<DreamwardDbContext>? contextFactory = null)
    {
        _contextFactory = contextFactory ?? (() => new DreamwardDbContext());
    }

    public bool Initialize(out string statusMessage)
    {
        using var db = _contextFactory();
        _dbAvailable = db.EnsureDatabaseInitializedSafe(out statusMessage);
        if (_dbAvailable)
        {
            try
            {
                var profile = db.PlayerProfiles.FirstOrDefault();
                if (profile is not null && !string.IsNullOrWhiteSpace(profile.PlayerName))
                {
                    _cachedHeroName = profile.PlayerName;
                }
            }
            catch { }
        }
        return _dbAvailable;
    }

    public string GetHeroName() => _cachedHeroName;

    public void SetHeroName(string heroName)
    {
        string cleanName = string.IsNullOrWhiteSpace(heroName) ? "Шторм" : heroName.Trim();
        _cachedHeroName = cleanName;
        if (!_dbAvailable) return;
        try
        {
            using var db = _contextFactory();
            var profile = db.PlayerProfiles.FirstOrDefault();
            if (profile is null)
            {
                db.PlayerProfiles.Add(new PlayerProfile { PlayerName = cleanName });
            }
            else
            {
                profile.PlayerName = cleanName;
            }
            db.SaveChanges();
        }
        catch { }
    }

    public List<SaveSlot> GetAllSlots()
    {
        if (!_dbAvailable) return _memoryFallbackSlots.Values.OrderBy(s => s.SlotId).ToList();
        try
        {
            using var db = _contextFactory();
            return db.SaveSlots.OrderBy(s => s.SlotId).ToList();
        }
        catch
        {
            return _memoryFallbackSlots.Values.OrderBy(s => s.SlotId).ToList();
        }
    }

    public SaveSlot? GetSlot(int slotId)
    {
        if (!_dbAvailable) return _memoryFallbackSlots.GetValueOrDefault(slotId);
        try
        {
            using var db = _contextFactory();
            return db.SaveSlots.FirstOrDefault(s => s.SlotId == slotId);
        }
        catch
        {
            return _memoryFallbackSlots.GetValueOrDefault(slotId);
        }
    }

    public bool SaveSlot(SaveSlot slot, out string message)
    {
        _memoryFallbackSlots[slot.SlotId] = slot;

        if (!_dbAvailable)
        {
            message = $"Слот #{slot.SlotId} сохранён в резервном буфере памяти.";
            return true;
        }

        try
        {
            using var db = _contextFactory();
            var existing = db.SaveSlots.FirstOrDefault(s => s.SlotId == slot.SlotId);
            if (existing is null)
            {
                db.SaveSlots.Add(slot);
            }
            else
            {
                existing.HeroName = slot.HeroName;
                existing.LocationId = slot.LocationId;
                existing.LocationTitle = slot.LocationTitle;
                existing.PlayerX = slot.PlayerX;
                existing.PlayerY = slot.PlayerY;
                existing.CurrentHP = slot.CurrentHP;
                existing.MaxHP = slot.MaxHP;
                existing.CurrentSP = slot.CurrentSP;
                existing.MaxSP = slot.MaxSP;
                existing.FearLevel = slot.FearLevel;
                existing.InventoryJson = slot.InventoryJson;
                existing.StoryFlagsJson = slot.StoryFlagsJson;
                existing.UpdatedAt = slot.UpdatedAt;
            }

            db.SaveChanges();
            message = $"Прогресс записан в SQLite (Слот #{slot.SlotId}).";
            return true;
        }
        catch (Exception ex)
        {
            message = $"Ошибка записи в SQLite (использован буфер памяти): {ex.Message}";
            return false;
        }
    }

    public PlaythroughStats GetStats()
    {
        if (!_dbAvailable) return new PlaythroughStats();
        try
        {
            using var db = _contextFactory();
            return db.PlaythroughStats.FirstOrDefault() ?? new PlaythroughStats();
        }
        catch
        {
            return new PlaythroughStats();
        }
    }

    public void UpdateStats(Action<PlaythroughStats> updater)
    {
        if (!_dbAvailable) return;
        try
        {
            using var db = _contextFactory();
            var stats = db.PlaythroughStats.FirstOrDefault();
            if (stats is null)
            {
                stats = new PlaythroughStats { Id = 1 };
                db.PlaythroughStats.Add(stats);
            }
            updater(stats);
            db.SaveChanges();
        }
        catch { }
    }

    public List<Achievement> GetAchievements()
    {
        if (!_dbAvailable) return new List<Achievement>();
        try
        {
            using var db = _contextFactory();
            return db.Achievements.OrderByDescending(a => a.IsUnlocked).ThenBy(a => a.Code).ToList();
        }
        catch
        {
            return new List<Achievement>();
        }
    }

    public bool UnlockAchievement(string code, out string? unlockedTitle)
    {
        unlockedTitle = null;
        if (!_dbAvailable) return false;
        try
        {
            using var db = _contextFactory();
            var ach = db.Achievements.FirstOrDefault(a => a.Code == code);
            if (ach is not null && !ach.IsUnlocked)
            {
                ach.IsUnlocked = true;
                db.SaveChanges();
                unlockedTitle = ach.Title;
                return true;
            }
        }
        catch { }
        return false;
    }

    public List<HighScoreRecord> GetHighScores()
    {
        if (!_dbAvailable) return new List<HighScoreRecord>();
        try
        {
            using var db = _contextFactory();
            return db.HighScores.OrderByDescending(h => h.Score).Take(10).ToList();
        }
        catch
        {
            return new List<HighScoreRecord>();
        }
    }

    public void AddHighScore(string playerName, int score, string roomName)
    {
        if (!_dbAvailable) return;
        try
        {
            using var db = _contextFactory();
            db.HighScores.Add(new HighScoreRecord
            {
                PlayerName = playerName,
                Score = score,
                RoomName = roomName,
                AchievedAt = DateTime.Now
            });
            db.SaveChanges();
        }
        catch { }
    }
}
