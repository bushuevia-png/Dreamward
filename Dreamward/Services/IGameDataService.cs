using System;
using System.Collections.Generic;
using Dreamward.Models;

namespace Dreamward.Services;

public interface IGameDataService
{
    bool Initialize(out string statusMessage);
    string GetHeroName();
    void SetHeroName(string heroName);
    List<SaveSlot> GetAllSlots();
    SaveSlot? GetSlot(int slotId);
    bool SaveSlot(SaveSlot slot, out string message);
    PlaythroughStats GetStats();
    void UpdateStats(Action<PlaythroughStats> updater);
    List<Achievement> GetAchievements();
    bool UnlockAchievement(string code, out string? unlockedTitle);
    List<HighScoreRecord> GetHighScores();
    void AddHighScore(string playerName, int score, string roomName);
}
