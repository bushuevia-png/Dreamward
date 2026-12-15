using System;
using System.IO;
using System.Linq;
using Dreamward.Models;
using Microsoft.EntityFrameworkCore;

namespace Dreamward.Data;

public class DreamwardDbContext : DbContext
{
    public DbSet<PlayerProfile> PlayerProfiles => Set<PlayerProfile>();
    public DbSet<SaveSlot> SaveSlots => Set<SaveSlot>();
    public DbSet<PlaythroughStats> PlaythroughStats => Set<PlaythroughStats>();
    public DbSet<Achievement> Achievements => Set<Achievement>();
    public DbSet<HighScoreRecord> HighScores => Set<HighScoreRecord>();

    private readonly string _dbPath;

    public DreamwardDbContext()
    {
        _dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "dreamward.db");
    }

    public DreamwardDbContext(DbContextOptions<DreamwardDbContext> options) : base(options)
    {
        _dbPath = string.Empty;
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseSqlite($"Data Source={_dbPath}");
        }
    }

    public bool EnsureDatabaseInitializedSafe(out string statusMessage)
    {
        try
        {
            Database.EnsureCreated();

            if (!PlayerProfiles.Any())
            {
                PlayerProfiles.Add(new PlayerProfile { PlayerName = "Шторм" });
            }

            if (!SaveSlots.Any())
            {
                SaveSlots.Add(new SaveSlot
                {
                    SlotId = 1,
                    HeroName = "Шторм",
                    LocationId = "white_nook_1",
                    LocationTitle = "White Nook — Белый покой",
                    PlayerX = 420,
                    PlayerY = 195
                });
            }

            if (!PlaythroughStats.Any())
            {
                PlaythroughStats.Add(new PlaythroughStats { Id = 1 });
            }

            if (!Achievements.Any())
            {
                Achievements.AddRange(
                    new Achievement { Code = "FIRST_STEP", Title = "Первый шаг во сне", Description = "Очнуться в локации White Nook", IsUnlocked = true },
                    new Achievement { Code = "LOOP_WALKER", Title = "Петля Бесконечности", Description = "Бесшовно пересечь границу White Nook", IsUnlocked = false },
                    new Achievement { Code = "PEACEMAKER", Title = "Миротворец Сомниума", Description = "Пощадить противника через MERCY", IsUnlocked = false },
                    new Achievement { Code = "PANIC_SKILL", Title = "Прорыв Паники", Description = "Применить отчаянное умение при Страхе 71–100%", IsUnlocked = false },
                    new Achievement { Code = "SHADOW_CONQUERED", Title = "Пробуждение", Description = "Одолеть или принять Внутренний Кошмар (Shadow Self)", IsUnlocked = false }
                );
            }

            SaveChanges();
            statusMessage = "БД SQLite (dreamward.db) инициализирована.";
            return true;
        }
        catch (Exception ex)
        {
            statusMessage = $"Предупреждение СУБД (п. 4.2 ТЗ): {ex.Message}. Включён безопасный режим в памяти.";
            return false;
        }
    }
}
