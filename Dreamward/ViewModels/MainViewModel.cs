using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dreamward.Models;
using Dreamward.Services;

namespace Dreamward.ViewModels;

public partial class MainViewModel : ObservableObject
{
    public const double CanvasWidth = 880;
    public const double CanvasHeight = 420;
    public const double PlayerSize = 36;

    private readonly IGameDataService _dataService;
    private readonly Dictionary<string, RoomData> _world;
    private readonly HashSet<string> _clearedObjectIds = new();
    private readonly HashSet<LocationType> _visitedLocations = new();
    private readonly Random _rng;

    private WorldObject? _activeEncounterObject;
    private bool _isTransitioning;
    private int _walkFrameTick;
    private int _stepSoundCooldown;

    public event Func<Task>? RequestRoomFadeTransition;
    public event Func<Task>? RequestIntroDropAnimation;
    public Func<string, string?>? RequestExportFilePath { get; set; }
    public Func<string?>? RequestImportFilePath { get; set; }

    public ObservableCollection<InventoryItem> Inventory { get; } = new();
    public ObservableCollection<WorldObject> CurrentRoomObjects { get; } = new();
    public ObservableCollection<SaveSlot> SaveSlots { get; } = new();
    public ObservableCollection<Achievement> Achievements { get; } = new();
    public ObservableCollection<HighScoreRecord> HighScores { get; } = new();

    // --- Экран запуска, ввод имени героя и настройки ---
    [ObservableProperty] private GameScreenState _screenState = GameScreenState.StartMenu;
    [ObservableProperty] private int _startMenuIndex; // 0 = Начать игру, 1 = Продолжить, 2 = Настройки
    [ObservableProperty] private string _heroNameInput = "Шторм";
    [ObservableProperty] private string _heroName = "Шторм";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DifficultyLabel))]
    private DifficultyLevel _difficulty = DifficultyLevel.Normal;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TypewriterLabel))]
    private bool _isTypewriterEnabled = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FullscreenLabel))]
    private bool _isFullscreen;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MusicVolumeLabel))]
    private int _musicVolumePercent = 50;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SfxVolumeLabel))]
    private int _sfxVolumePercent = 70;

    [ObservableProperty]
    private string _menuDescriptionText = "Двойной клик по предмету или достижению покажет описание.";

    partial void OnMusicVolumePercentChanged(int value)
    {
        SoundService.MusicVolume = Math.Clamp(value, 0, 100) / 100.0 * 0.55;
    }

    partial void OnSfxVolumePercentChanged(int value)
    {
        SoundService.SfxVolume = Math.Clamp(value, 0, 100) / 100.0;
    }

    public string MusicVolumeLabel => $"{MusicVolumePercent}%";
    public string SfxVolumeLabel => $"{SfxVolumePercent}%";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CurrentLocationTitle))]
    [NotifyPropertyChangedFor(nameof(HasPrevRoom))]
    [NotifyPropertyChangedFor(nameof(HasNextRoom))]
    [NotifyPropertyChangedFor(nameof(IsLoopingRoom))]
    [NotifyPropertyChangedFor(nameof(FloorPatternKey))]
    private RoomData _currentRoom;

    [ObservableProperty] private double _playerX = 420;
    [ObservableProperty] private double _playerY = 195;
    [ObservableProperty] private string _playerSpriteKey = "hero_down_idle";
    private string _playerFacingDir = "down";
    [ObservableProperty] private bool _playerFacingLeft;

    [ObservableProperty] private int _currentHP = 100;
    [ObservableProperty] private int _maxHP = 100;
    [ObservableProperty] private int _currentSP = 60;
    [ObservableProperty] private int _maxSP = 60;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CurrentFearState))]
    [NotifyPropertyChangedFor(nameof(FearStateTitle))]
    [NotifyPropertyChangedFor(nameof(IsDesperateSkillUnlocked))]
    [NotifyPropertyChangedFor(nameof(CalmSkillSpCost))]
    [NotifyPropertyChangedFor(nameof(DesperateSkillSpCost))]
    [NotifyPropertyChangedFor(nameof(EscapeChancePercent))]
    private int _fearLevel = 0;

    [ObservableProperty] private bool _isInBattle;
    [ObservableProperty] private EnemyModel? _currentEnemy;
    [ObservableProperty] private BattleMenuMode _battleMenuMode = BattleMenuMode.Log;
    [ObservableProperty] private string _battleLog = string.Empty;

    [ObservableProperty] private string _dialogMessage = string.Empty;
    [ObservableProperty] private bool _isDialogVisible;
    [ObservableProperty] private string _locationBannerText = string.Empty;
    [ObservableProperty] private bool _isLocationBannerVisible;
    [ObservableProperty] private bool _isSavePromptVisible;
    [ObservableProperty] private string _savePromptLocationName = string.Empty;
    [ObservableProperty] private string _nearbyPrompt = string.Empty;

    [ObservableProperty] private bool _isDbModalOpen;
    [ObservableProperty] private bool _isGameOver;
    [ObservableProperty] private bool _isVictory;
    [ObservableProperty] private string _victorySummary = string.Empty;

    [ObservableProperty] private int _selectedSlotNumber = 1;
    [ObservableProperty] private InventoryItem? _selectedInventoryItem;
    [ObservableProperty] private PlaythroughStats _stats = new();

    public string CurrentLocationTitle => CurrentRoom.Title;
    public string FloorPatternKey => CurrentRoom.FloorPatternKey;
    public bool HasPrevRoom => !string.IsNullOrEmpty(CurrentRoom.PrevRoomId);
    public bool HasNextRoom => !string.IsNullOrEmpty(CurrentRoom.NextRoomId);
    public bool IsLoopingRoom => CurrentRoom.IsLoopingSpace;

    public string DifficultyLabel => Difficulty switch
    {
        DifficultyLevel.Calm => "Спокойный (урон x0.75)",
        DifficultyLevel.Normal => "Обычный (стандарт)",
        DifficultyLevel.Nightmare => "Кошмар (урон x1.35)",
        _ => "Обычный"
    };

    public string TypewriterLabel => IsTypewriterEnabled ? "Вкл (классика Undertale)" : "Мгновенно";
    public string FullscreenLabel => IsFullscreen ? "Во весь экран [F4]" : "Оконный 1280×740 [F4]";

    public FearState CurrentFearState => FearLevel switch
    {
        <= 30 => FearState.Stable,
        <= 70 => FearState.Anxiety,
        _ => FearState.Panic
    };

    public string FearStateTitle => CurrentFearState switch
    {
        FearState.Stable => "СТАБИЛЬНО",
        FearState.Anxiety => "ТРЕВОГА (-25% точность)",
        FearState.Panic => "ПАНИКА (+35% урон, +40% SP)",
        _ => string.Empty
    };

    public bool IsDesperateSkillUnlocked => CurrentFearState == FearState.Panic;
    public int CalmSkillSpCost => (int)Math.Round(12 * (CurrentFearState == FearState.Panic ? 1.4 : 1.0));
    public int DesperateSkillSpCost => (int)Math.Round(25 * (CurrentFearState == FearState.Panic ? 1.4 : 1.0));
    public int EscapeChancePercent => Math.Clamp(85 - FearLevel, 15, 85);
    public int MaxPercent => 100;

    public MainViewModel() : this(new SqliteGameDataService(), new Random())
    {
    }

    public MainViewModel(IGameDataService dataService, Random? rng = null)
    {
        _dataService = dataService;
        _rng = rng ?? new Random();
        _world = WorldFactory.CreateWorld(_rng);
        _currentRoom = _world["white_nook_1"];

        _dataService.Initialize(out string dbStatus);
        HeroName = _dataService.GetHeroName();
        HeroNameInput = HeroName;
        DialogMessage = string.Empty;
        IsDialogVisible = false;

        SeedStarterInventory();
        LoadRoom("white_nook_1");
        SoundService.MusicVolume = MusicVolumePercent / 100.0 * 0.55;
        SoundService.SfxVolume = SfxVolumePercent / 100.0;
        RefreshDatabaseViews();
    }

    private void SeedStarterInventory()
    {
        Inventory.Clear();
        Inventory.Add(new InventoryItem { Id = "mint_start", Name = "Мятная конфетка", Description = "Сладкий вкус возвращает силы", Category = ItemCategory.RestoreHP, EffectValue = 35, Quantity = 2 });
        Inventory.Add(new InventoryItem { Id = "cookie_start", Name = "Песочное печенье", Description = "Восстанавливает энергию умений", Category = ItemCategory.RestoreSP, EffectValue = 30, Quantity = 2 });
        Inventory.Add(new InventoryItem { Id = "flashlight_start", Name = "Карманный фонарик", Description = "Тёплый свет снижает Страх", Category = ItemCategory.ReduceFear, EffectValue = 30, Quantity = 2 });
        SelectedInventoryItem = Inventory.FirstOrDefault();
    }

    // =========================================================================
    // СТАРТОВОЕ МЕНЮ, ВВОД ИМЕНИ ГЕРОЯ И НАСТРОЙКИ
    // =========================================================================

    [RelayCommand]
    public void OpenNamePrompt()
    {
        StartMenuIndex = 0;
        ScreenState = GameScreenState.NameInput;
    }

    [RelayCommand]
    public void ConfirmHeroNameAndStart()
    {
        string name = string.IsNullOrWhiteSpace(HeroNameInput) ? "Шторм" : HeroNameInput.Trim();
        HeroName = name;
        HeroNameInput = name;
        _dataService.SetHeroName(name);

        _clearedObjectIds.Clear();
        CurrentHP = MaxHP;
        CurrentSP = MaxSP;
        FearLevel = 0;
        SeedStarterInventory();
        LoadRoom("white_nook_1");
        PlayerX = 420;
        PlayerY = 195;

        _visitedLocations.Clear();
        ScreenState = GameScreenState.Playing;
        SelectedSlotNumber = 1;
        SoundService.PlayLocationMusic(CurrentRoom.Location);
        TriggerLocationBannerIfFirstVisit(CurrentRoom.Location, "WHITE NOOK");
        _ = RequestIntroDropAnimation?.Invoke();
    }

    [RelayCommand]
    public void ContinueFromMenu()
    {
        StartMenuIndex = 1;
        var slot = _dataService.GetSlot(1);
        if (slot is null)
        {
            OpenNamePrompt();
            return;
        }

        ApplySaveSlot(slot);
        SelectedSlotNumber = 1;
        ScreenState = GameScreenState.Playing;
        SoundService.PlayLocationMusic(CurrentRoom.Location);
        TriggerLocationBannerIfFirstVisit(CurrentRoom.Location, GetLocationShortName(CurrentRoom.Location));
        _ = RequestIntroDropAnimation?.Invoke();
    }

    [RelayCommand]
    public void OpenSettings()
    {
        StartMenuIndex = 2;
        ScreenState = GameScreenState.Settings;
    }

    [RelayCommand]
    public void OpenStats()
    {
        RefreshDatabaseViews();
        StartMenuIndex = 3;
        ScreenState = GameScreenState.Stats;
    }

    [RelayCommand]
    public void BackToStartMenu()
    {
        IsInBattle = false;
        IsDbModalOpen = false;
        IsGameOver = false;
        IsVictory = false;
        IsDialogVisible = false;
        IsSavePromptVisible = false;
        IsLocationBannerVisible = false;
        SoundService.StopMusic();
        ScreenState = GameScreenState.StartMenu;
    }

    [RelayCommand]
    public void CycleDifficulty()
    {
        Difficulty = Difficulty switch
        {
            DifficultyLevel.Calm => DifficultyLevel.Normal,
            DifficultyLevel.Normal => DifficultyLevel.Nightmare,
            _ => DifficultyLevel.Calm
        };
    }

    [RelayCommand]
    public void ToggleTypewriter()
    {
        IsTypewriterEnabled = !IsTypewriterEnabled;
    }

    [RelayCommand]
    public void ToggleFullscreen()
    {
        IsFullscreen = !IsFullscreen;
    }

    [RelayCommand]
    public void AdjustMusicVolume(string deltaStr)
    {
        if (int.TryParse(deltaStr, out int delta))
            MusicVolumePercent = Math.Clamp(MusicVolumePercent + delta, 0, 100);
    }

    [RelayCommand]
    public void AdjustSfxVolume(string deltaStr)
    {
        if (int.TryParse(deltaStr, out int delta))
            SfxVolumePercent = Math.Clamp(SfxVolumePercent + delta, 0, 100);
    }

    public void ShowItemDescription(InventoryItem? item)
    {
        if (item is null) return;
        string desc = string.IsNullOrWhiteSpace(item.Description) ? "Описание отсутствует." : item.Description;
        MenuDescriptionText = $"{item.Name} [{item.EffectBadge}]: {desc}";
    }

    public void ShowAchievementDescription(Achievement? achievement)
    {
        if (achievement is null) return;
        string status = achievement.IsUnlocked ? "Получено" : "Не получено";
        MenuDescriptionText = $"{achievement.Title} ({status}): {achievement.Description}";
    }

    // =========================================================================
    // ПЕРЕМЕЩЕНИЕ ИГРОКА И ЖИВЫЕ ПАТРУЛИРУЮЩИЕ ВРАГИ (АГРО / ПОГОНЯ)
    // =========================================================================

    public async Task MovePlayerAsync(double dx, double dy)
    {
        if (ScreenState != GameScreenState.Playing || IsInBattle || IsDbModalOpen || IsGameOver || IsVictory || _isTransitioning)
            return;

        if (Math.Abs(dx) >= Math.Abs(dy))
        {
            _playerFacingDir = "side";
            PlayerFacingLeft = dx < 0;
        }
        else if (dy < 0)
        {
            _playerFacingDir = "up";
            PlayerFacingLeft = false;
        }
        else
        {
            _playerFacingDir = "down";
            PlayerFacingLeft = false;
        }

        _walkFrameTick = (_walkFrameTick + 1) % 24;
        string frame = (_walkFrameTick / 6) switch
        {
            0 => "walk1",
            2 => "walk2",
            _ => "idle"
        };
        PlayerSpriteKey = $"hero_{_playerFacingDir}_{frame}";

        if (++_stepSoundCooldown >= 9)
        {
            _stepSoundCooldown = 0;
            SoundService.PlayStep();
        }

        double nextX = PlayerX + dx;
        double nextY = PlayerY + dy;

        if (CurrentRoom.IsLoopingSpace)
        {
            bool looped = false;
            if (nextX < 0) { nextX = CanvasWidth - PlayerSize; looped = true; }
            else if (nextX > CanvasWidth - PlayerSize) { nextX = 0; looped = true; }

            if (nextY < 0) { nextY = CanvasHeight - PlayerSize; looped = true; }
            else if (nextY > CanvasHeight - PlayerSize) { nextY = 0; looped = true; }

            if (looped)
            {
                TryUnlockAchievement("LOOP_WALKER");
            }
        }
        else
        {
            if (nextX >= CanvasWidth - PlayerSize - 16 && !string.IsNullOrEmpty(CurrentRoom.NextRoomId))
            {
                await TransitionToRoomAsync(CurrentRoom.NextRoomId, 44, Math.Clamp(PlayerY, 36, CanvasHeight - PlayerSize - 36));
                return;
            }

            if (nextX <= 12 && !string.IsNullOrEmpty(CurrentRoom.PrevRoomId))
            {
                await TransitionToRoomAsync(CurrentRoom.PrevRoomId, CanvasWidth - PlayerSize - 44, Math.Clamp(PlayerY, 36, CanvasHeight - PlayerSize - 36));
                return;
            }

            nextX = Math.Clamp(nextX, 12, CanvasWidth - PlayerSize - 12);
            nextY = Math.Clamp(nextY, 12, CanvasHeight - PlayerSize - 12);
        }

        // Проверка столкновения с твёрдыми декорациями (деревья, машины, витражи)
        Rect candidateRect = new(nextX + 4, nextY + 12, PlayerSize - 8, PlayerSize - 14);
        bool blocked = CurrentRoomObjects.Any(o => o.IsSolidObstacle &&
            candidateRect.IntersectsWith(new Rect(o.X + 6, o.Y + 14, Math.Max(8, o.Width - 12), Math.Max(8, o.Height - 16))));

        if (!blocked)
        {
            PlayerX = nextX;
            PlayerY = nextY;
        }

        UpdateNearbyPrompt();
        CheckEnemyEncounterCollision();
    }

    /// <summary>
    /// Тик искусственного интеллекта НПС/врагов: патрулирование и атака при приближении игрока.
    /// </summary>

    public void ShowDialog(string message)
    {
        if (string.IsNullOrWhiteSpace(message)) return;
        IsSavePromptVisible = false;
        DialogMessage = string.Empty;
        IsDialogVisible = true;
        DialogMessage = message;
    }

    [RelayCommand]
    public void DismissDialog()
    {
        IsDialogVisible = false;
        DialogMessage = string.Empty;
    }

    private void TriggerLocationBannerIfFirstVisit(LocationType location, string displayName)
    {
        if (_visitedLocations.Add(location))
        {
            LocationBannerText = displayName;
            IsLocationBannerVisible = true;
        }
    }

    private static string GetLocationShortName(LocationType loc) => loc switch
    {
        LocationType.WhiteNook => "WHITE NOOK",
        LocationType.PaperForest => "PAPER FOREST",
        LocationType.SugarBeach => "SUGAR BEACH",
        LocationType.ToyParking => "TOY PARKING",
        LocationType.ShadowCastle => "SHADOW CASTLE",
        _ => "DREAMWARD"
    };

    public void HideLocationBanner()
    {
        IsLocationBannerVisible = false;
    }

    public void ResetPlayerToIdle()
    {
        PlayerSpriteKey = $"hero_{_playerFacingDir}_idle";
        _walkFrameTick = 0;
        _stepSoundCooldown = 8;
    }

    public void UpdateEnemiesTick()
    {
        if (ScreenState != GameScreenState.Playing || IsInBattle || IsDbModalOpen || IsGameOver || IsVictory || _isTransitioning)
            return;

        double playerCenterX = PlayerX + PlayerSize / 2.0;
        double playerCenterY = PlayerY + PlayerSize / 2.0;

        foreach (var obj in CurrentRoomObjects)
        {
            if (obj.Type != WorldObjectType.EnemyEncounter || obj.MoveSpeed <= 0)
                continue;

            double enemyCenterX = obj.X + obj.Width / 2.0;
            double enemyCenterY = obj.Y + obj.Height / 2.0;
            double dx = playerCenterX - enemyCenterX;
            double dy = playerCenterY - enemyCenterY;
            double dist = Math.Sqrt(dx * dx + dy * dy);

            if (dist <= obj.AggroRadius && dist > 1.0)
            {
                // Режим преследования: враг заметил игрока (!) и движется к нему
                if (!obj.IsChasing) SoundService.PlayAlert();
                obj.IsChasing = true;
                double chaseSpeed = obj.MoveSpeed * 1.45;
                double stepX = (dx / dist) * chaseSpeed;
                double stepY = (dy / dist) * chaseSpeed;

                obj.FacingLeft = stepX < 0;
                obj.X = Math.Clamp(obj.X + stepX, 16, CanvasWidth - obj.Width - 16);
                obj.Y = Math.Clamp(obj.Y + stepY, 16, CanvasHeight - obj.Height - 16);
            }
            else
            {
                // Спокойное патрулирование вокруг домашней точки
                obj.IsChasing = false;
                double nextX = obj.X + obj.DirX * obj.MoveSpeed;
                double nextY = obj.Y + obj.DirY * obj.MoveSpeed;

                if (obj.PatrolRangeX > 0 && Math.Abs(nextX - obj.HomeX) > obj.PatrolRangeX)
                {
                    obj.DirX = -obj.DirX;
                    nextX = obj.X + obj.DirX * obj.MoveSpeed;
                }
                if (obj.PatrolRangeY > 0 && Math.Abs(nextY - obj.HomeY) > obj.PatrolRangeY)
                {
                    obj.DirY = -obj.DirY;
                    nextY = obj.Y + obj.DirY * obj.MoveSpeed;
                }

                obj.FacingLeft = obj.DirX < 0;
                obj.X = Math.Clamp(nextX, 16, CanvasWidth - obj.Width - 16);
                obj.Y = Math.Clamp(nextY, 16, CanvasHeight - obj.Height - 16);
            }
        }

        CheckEnemyEncounterCollision();
    }

    private void CheckEnemyEncounterCollision()
    {
        if (IsInBattle) return;

        var collidedEnemy = CurrentRoomObjects.FirstOrDefault(o =>
            o.Type == WorldObjectType.EnemyEncounter && IsDirectCollision(o));

        if (collidedEnemy?.EnemyData is not null)
        {
            _activeEncounterObject = collidedEnemy;
            IsDialogVisible = false;
            StartBattle(collidedEnemy.EnemyData);
        }
    }

    private bool IsNearObject(WorldObject obj, double padding = 18)
    {
        if (obj.Type == WorldObjectType.Decor) return false;
        Rect playerRect = new(PlayerX - padding, PlayerY - padding, PlayerSize + padding * 2, PlayerSize + padding * 2);
        Rect objRect = new(obj.X, obj.Y, obj.Width, obj.Height);
        return playerRect.IntersectsWith(objRect);
    }

    private bool IsDirectCollision(WorldObject obj)
    {
        Rect playerRect = new(PlayerX + 5, PlayerY + 5, PlayerSize - 10, PlayerSize - 10);
        Rect objRect = new(obj.X + 5, obj.Y + 5, Math.Max(8, obj.Width - 10), Math.Max(8, obj.Height - 10));
        return playerRect.IntersectsWith(objRect);
    }

    private void UpdateNearbyPrompt()
    {
        var nearby = CurrentRoomObjects.FirstOrDefault(o => IsNearObject(o));
        NearbyPrompt = nearby is not null
            ? $"[E / ENTER] {nearby.Title}"
            : string.Empty;
    }

    [RelayCommand]
    public async Task InteractAsync()
    {
        if (ScreenState != GameScreenState.Playing || IsInBattle || IsDbModalOpen || IsGameOver || IsVictory || _isTransitioning)
            return;

        double pcx = PlayerX + PlayerSize / 2.0;
        double pcy = PlayerY + PlayerSize / 2.0;
        var nearby = CurrentRoomObjects
            .Where(o => IsNearObject(o))
            .OrderBy(o =>
            {
                double ox = o.X + o.Width / 2.0;
                double oy = o.Y + o.Height / 2.0;
                return (ox - pcx) * (ox - pcx) + (oy - pcy) * (oy - pcy);
            })
            .FirstOrDefault();
        if (nearby is null) return;

        SoundService.PlayInteract();
        if (nearby.Type != WorldObjectType.DoorToNextRoom &&
            nearby.Type != WorldObjectType.EnemyEncounter &&
            nearby.Type != WorldObjectType.SavePoint)
        {
            ShowDialog(nearby.InteractionText);
        }

        switch (nearby.Type)
        {
            case WorldObjectType.SavePoint:
                TriggerSavePoint();
                break;

            case WorldObjectType.LoreSymbol:
                break;

            case WorldObjectType.Chest:
                if (nearby.RewardItem is not null)
                {
                    AddItemToInventory(nearby.RewardItem);
                    _clearedObjectIds.Add(nearby.Id);
                    CurrentRoomObjects.Remove(nearby);
                    UpdateNearbyPrompt();
                }
                break;

            case WorldObjectType.DoorToNextRoom:
                if (!string.IsNullOrEmpty(nearby.TargetRoomId))
                {
                    await TransitionToRoomAsync(nearby.TargetRoomId, 44, 195);
                }
                break;

            case WorldObjectType.EnemyEncounter:
                if (nearby.EnemyData is not null)
                {
                    _activeEncounterObject = nearby;
                    StartBattle(nearby.EnemyData);
                }
                break;
        }
    }

    private void AddItemToInventory(InventoryItem item)
    {
        var existing = Inventory.FirstOrDefault(i => i.Name == item.Name && i.Category == item.Category);
        if (existing is not null)
        {
            existing.Quantity += Math.Max(1, item.Quantity);
        }
        else
        {
            Inventory.Add(new InventoryItem
            {
                Id = item.Id,
                Name = item.Name,
                Description = item.Description,
                Category = item.Category,
                EffectValue = item.EffectValue,
                Quantity = Math.Max(1, item.Quantity)
            });
        }
        SelectedInventoryItem ??= Inventory.FirstOrDefault();
    }

    public async Task TransitionToRoomAsync(string roomId, double targetX, double targetY)
    {
        if (!_world.ContainsKey(roomId) || _isTransitioning) return;

        _isTransitioning = true;
        try
        {
            SoundService.PlayTransition();
            if (RequestRoomFadeTransition is not null)
            {
                await RequestRoomFadeTransition.Invoke();
            }

            LoadRoom(roomId);
            PlayerX = targetX;
            PlayerY = targetY;
            SoundService.PlayLocationMusic(CurrentRoom.Location);
            TriggerLocationBannerIfFirstVisit(CurrentRoom.Location, GetLocationShortName(CurrentRoom.Location));
            UpdateNearbyPrompt();
        }
        finally
        {
            _isTransitioning = false;
        }
    }

    private void LoadRoom(string roomId)
    {
        if (!_world.TryGetValue(roomId, out var room))
            room = _world["white_nook_1"];

        CurrentRoom = room;
        CurrentRoomObjects.Clear();
        foreach (var obj in room.Objects.Where(o => !_clearedObjectIds.Contains(o.Id)))
        {
            obj.X = obj.HomeX;
            obj.Y = obj.HomeY;
            obj.IsChasing = false;
            CurrentRoomObjects.Add(obj);
        }
        UpdateNearbyPrompt();
    }

    // =========================================================================
    // ПОШАГОВАЯ БОЕВАЯ СИСТЕМА
    // =========================================================================

    public void StartBattle(EnemyModel template)
    {
        CurrentEnemy = template.Clone();
        BattleMenuMode = BattleMenuMode.Log;
        BattleLog = $"* Встреча с противником: {CurrentEnemy.Name}!\n{CurrentEnemy.FlavorText}";
        IsInBattle = true;
        SoundService.PlayBattleStart();
    }

    [RelayCommand]
    private void OpenActMenu()
    {
        if (!IsInBattle) return;
        BattleMenuMode = BattleMenuMode == BattleMenuMode.Act ? BattleMenuMode.Log : BattleMenuMode.Act;
    }

    [RelayCommand]
    private void OpenItemMenu()
    {
        if (!IsInBattle) return;
        BattleMenuMode = BattleMenuMode == BattleMenuMode.Item ? BattleMenuMode.Log : BattleMenuMode.Item;
    }

    [RelayCommand]
    private void OpenMercyMenu()
    {
        if (!IsInBattle) return;
        BattleMenuMode = BattleMenuMode.Mercy == BattleMenuMode ? BattleMenuMode.Log : BattleMenuMode.Mercy;
    }

    [RelayCommand]
    private void BackToBattleLog()
    {
        BattleMenuMode = BattleMenuMode.Log;
    }

    [RelayCommand]
    public void Attack()
    {
        if (!IsInBattle || CurrentEnemy is null) return;

        BattleMenuMode = BattleMenuMode.Log;
        double accuracy = CurrentFearState == FearState.Anxiety ? 0.75 : 1.0;

        if (_rng.NextDouble() > accuracy)
        {
            BattleLog = $"* Руки {HeroName} дрожат от тревоги (Страх {FearLevel}%) — ПРОМАХ!";
        }
        else
        {
            int damage = _rng.Next(22, 31);
            CurrentEnemy.Hp = Math.Max(0, CurrentEnemy.Hp - damage);
            SoundService.PlayHit();
            BattleLog = $"* [ATTACK] {HeroName} наносит удар по «{CurrentEnemy.Name}»: -{damage} HP!";
        }

        CheckBattleOutcomeOrEnemyTurn(spared: false);
    }

    [RelayCommand]
    public void InspectEnemy()
    {
        if (!IsInBattle || CurrentEnemy is null) return;
        BattleMenuMode = BattleMenuMode.Log;
        BattleLog = $"* [ОСМОТР] {CurrentEnemy.Name} — {CurrentEnemy.Description}";
    }

    [RelayCommand]
    public void UseSkill(string skillCode)
    {
        if (!IsInBattle || CurrentEnemy is null) return;

        BattleMenuMode = BattleMenuMode.Log;
        int actualCost = skillCode == "DESPERATE" ? DesperateSkillSpCost : CalmSkillSpCost;

        if (skillCode == "DESPERATE" && !IsDesperateSkillUnlocked)
        {
            BattleLog = "* [ЗАБЛОКИРОВАНО] Отчаянное умение «Прорыв Паники» открывается только при Страхе 71–100%!";
            return;
        }

        if (CurrentSP < actualCost)
        {
            BattleLog = $"* [НЕДОСТАТОЧНО SP] Требуется {actualCost} SP, доступно {CurrentSP} SP.";
            return;
        }

        CurrentSP -= actualCost;

        if (skillCode == "DESPERATE")
        {
            int dmg = _rng.Next(65, 81);
            CurrentEnemy.Hp = Math.Max(0, CurrentEnemy.Hp - dmg);
            FearLevel = Math.Max(0, FearLevel - 35);
            BattleLog = $"* [ПРОРЫВ ПАНИКИ] Отчаянный всплеск воли! -{dmg} HP врагу и -35% Страха!";
            TryUnlockAchievement("PANIC_SKILL");
        }
        else
        {
            FearLevel = Math.Max(0, FearLevel - 20);
            CurrentEnemy.MercyProgress = Math.Min(100, CurrentEnemy.MercyProgress + 50);
            string spareHint = CurrentEnemy.CanBeSpared
                ? " Противник готов принять ПОЩАДУ (MERCY)!"
                : $" Понимание: {CurrentEnemy.MercyProgress}%.";
            BattleLog = $"* [ГЛУБОКИЙ ВДОХ] {HeroName} спокойно обращается к «{CurrentEnemy.Name}» (-20% Страха).{spareHint}";
        }

        CheckBattleOutcomeOrEnemyTurn(spared: false);
    }

    [RelayCommand]
    public void UseSelectedItem()
    {
        UseItem(SelectedInventoryItem);
    }

    [RelayCommand]
    public void UseItem(InventoryItem? item)
    {
        if (item is null || item.Quantity <= 0 || !Inventory.Contains(item))
        {
            string msg = "* Выбранная ячейка инвентаря пуста!";
            if (IsInBattle)
            {
                BattleMenuMode = BattleMenuMode.Log;
                BattleLog = msg;
            }
            else if (IsDbModalOpen)
            {
                MenuDescriptionText = msg;
            }
            else
            {
                ShowDialog(msg);
            }
            return;
        }

        item.Quantity--;
        if (item.Quantity <= 0)
        {
            Inventory.Remove(item);
            SelectedInventoryItem = Inventory.FirstOrDefault();
        }

        string effectText;
        switch (item.Category)
        {
            case ItemCategory.RestoreHP:
                CurrentHP = Math.Min(MaxHP, CurrentHP + item.EffectValue);
                effectText = $"* Использован предмет «{item.Name}»: восстановлено +{item.EffectValue} HP.";
                break;
            case ItemCategory.RestoreSP:
                CurrentSP = Math.Min(MaxSP, CurrentSP + item.EffectValue);
                effectText = $"* Использован предмет «{item.Name}»: восстановлено +{item.EffectValue} SP.";
                break;
            case ItemCategory.ReduceFear:
                FearLevel = Math.Max(0, FearLevel - item.EffectValue);
                effectText = $"* Использован предмет «{item.Name}»: Страх снижен на -{item.EffectValue}%.";
                break;
            default:
                effectText = $"* Использован предмет «{item.Name}».";
                break;
        }

        SoundService.PlayHeal();
        _dataService.UpdateStats(s => s.ItemsUsed++);
        RefreshDatabaseViews();

        if (IsInBattle)
        {
            BattleMenuMode = BattleMenuMode.Log;
            BattleLog = effectText;
            CheckBattleOutcomeOrEnemyTurn(spared: false);
        }
        else if (IsDbModalOpen)
        {
            MenuDescriptionText = effectText;
        }
        else
        {
            ShowDialog(effectText);
        }
    }

    [RelayCommand]
    public void SpareEnemy()
    {
        if (!IsInBattle || CurrentEnemy is null) return;

        BattleMenuMode = BattleMenuMode.Log;
        if (CurrentEnemy.CanBeSpared)
        {
            TryUnlockAchievement("PEACEMAKER");
            FinishBattleVictory(spared: true);
        }
        else
        {
            BattleLog = $"* «{CurrentEnemy.Name}» ещё не готов отступить (Понимание {CurrentEnemy.MercyProgress}%). Используйте ACT / SKILL!";
            EnemyTurn();
        }
    }

    [RelayCommand]
    public void RunFromBattle()
    {
        if (!IsInBattle || CurrentEnemy is null) return;

        BattleMenuMode = BattleMenuMode.Log;
        if (CurrentEnemy.IsBoss)
        {
            BattleLog = "* От Внутреннего Кошмара нельзя сбежать — его можно только победить или принять!";
            EnemyTurn();
            return;
        }

        if (_rng.Next(100) < EscapeChancePercent)
        {
            IsInBattle = false;
            CurrentEnemy = null;
            if (_activeEncounterObject is not null)
            {
                _activeEncounterObject.X = _activeEncounterObject.HomeX;
                _activeEncounterObject.Y = _activeEncounterObject.HomeY;
                _activeEncounterObject.IsChasing = false;
            }
            PlayerX = Math.Clamp(PlayerX - 72, 16, CanvasWidth - PlayerSize - 16);
            _activeEncounterObject = null;
            ShowDialog("* Вы вырвались из схватки.");
            UpdateNearbyPrompt();
        }
        else
        {
            BattleLog = $"* Страх ({FearLevel}%) сковал ноги — сбежать не удалось!";
            EnemyTurn();
        }
    }

    private void CheckBattleOutcomeOrEnemyTurn(bool spared)
    {
        if (CurrentEnemy is null) return;

        if (spared || CurrentEnemy.Hp <= 0)
        {
            FinishBattleVictory(spared);
            return;
        }

        EnemyTurn();
    }

    private void EnemyTurn()
    {
        if (CurrentEnemy is null) return;

        double diffMult = Difficulty switch
        {
            DifficultyLevel.Calm => 0.75,
            DifficultyLevel.Nightmare => 1.35,
            _ => 1.0
        };
        double panicMult = CurrentFearState == FearState.Panic ? 1.35 : 1.0;

        int enemyDmg = (int)Math.Round(CurrentEnemy.AttackDamage * diffMult * panicMult);
        int fearGain = (int)Math.Round(CurrentEnemy.FearInflicted * diffMult);

        CurrentHP = Math.Max(0, CurrentHP - enemyDmg);
        SoundService.PlayHit();
        FearLevel = Math.Min(100, FearLevel + fearGain);

        _dataService.UpdateStats(s =>
        {
            if (FearLevel > s.PeakFearLevel) s.PeakFearLevel = FearLevel;
        });

        BattleLog += $"\n* «{CurrentEnemy.Name}» атакует: -{enemyDmg} HP, +{fearGain}% Страха!";

        if (CurrentHP <= 0)
        {
            IsInBattle = false;
            CurrentEnemy = null;
            _activeEncounterObject = null;
            IsGameOver = true;
            DialogMessage = string.Empty;
        }

        SoundService.MusicVolume = MusicVolumePercent / 100.0 * 0.55;
        SoundService.SfxVolume = SfxVolumePercent / 100.0;
        RefreshDatabaseViews();
    }

    private void FinishBattleVictory(bool spared)
    {
        bool wasBoss = CurrentEnemy?.IsBoss == true;
        string enemyName = CurrentEnemy?.Name ?? "Противник";

        IsInBattle = false;
        CurrentEnemy = null;

        if (_activeEncounterObject is not null)
        {
            _clearedObjectIds.Add(_activeEncounterObject.Id);
            CurrentRoomObjects.Remove(_activeEncounterObject);
            _activeEncounterObject = null;
        }

        _dataService.UpdateStats(s =>
        {
            s.BattlesWon++;
            if (spared) s.EnemiesSpared++;
        });

        ShowDialog(spared
            ? $"* {HeroName} проявляет сострадание. «{enemyName}» растворяется в тёплом свете!"
            : $"* ПОБЕДА! «{enemyName}» повержен.");

        if (wasBoss)
        {
            TryUnlockAchievement("SHADOW_CONQUERED");
            int finalScore = 1000 + CurrentHP * 5 + CurrentSP * 3 + (spared ? 500 : 0) + (100 - FearLevel) * 4;
            _dataService.AddHighScore(HeroName, finalScore, CurrentRoom.Title);
            VictorySummary = spared
                ? $"{HeroName} принимает свою тень миром и просыпается.\nИтоговый счёт: {finalScore}."
                : $"{HeroName} одолевает Внутренний Кошмар и вырывается из сна.\nИтоговый счёт: {finalScore}.";
            IsVictory = true;
        }

        UpdateNearbyPrompt();
        SoundService.MusicVolume = MusicVolumePercent / 100.0 * 0.55;
        SoundService.SfxVolume = SfxVolumePercent / 100.0;
        RefreshDatabaseViews();
    }

    [RelayCommand]
    public void RespawnAfterGameOver()
    {
        IsGameOver = false;
        CurrentHP = MaxHP;
        CurrentSP = MaxSP;
        FearLevel = 0;
        LoadRoom("white_nook_1");
        PlayerX = 420;
        PlayerY = 195;
        SoundService.PlayLocationMusic(CurrentRoom.Location);
        ShowDialog($"* {HeroName} снова открывает глаза в Белом покое.");
    }

    [RelayCommand]
    private void CloseVictoryOverlay()
    {
        IsVictory = false;
        BackToStartMenu();
    }

    // =========================================================================
    // СОХРАНЕНИЯ, ДОСТИЖЕНИЯ И РЕКОРДЫ
    // =========================================================================

    [RelayCommand]
    private void ToggleDbModal()
    {
        if (ScreenState != GameScreenState.Playing || IsInBattle) return;
        IsDbModalOpen = !IsDbModalOpen;
        if (IsDbModalOpen)
        {
            RefreshDatabaseViews();
        }
    }

    [RelayCommand]
    private void SelectSlot(string slotNumberStr)
    {
        if (int.TryParse(slotNumberStr, out int slotNum) && slotNum is >= 1 and <= 3)
        {
            SelectedSlotNumber = slotNum;
            ShowDialog("* Выбран слот сохранения.");
        }
    }

    [RelayCommand]
    public void TriggerSavePoint()
    {
        if (IsInBattle)
        {
            ShowDialog("* Нельзя сохраняться во время боя!");
            return;
        }

        CurrentHP = MaxHP;
        CurrentSP = MaxSP;
        FearLevel = 0;

        SoundService.PlaySave();
        SavePromptLocationName = GetLocationShortName(CurrentRoom.Location);
        IsDialogVisible = false;
        IsSavePromptVisible = true;
    }

    [RelayCommand]
    public void ConfirmSaveFromPrompt()
    {
        IsSavePromptVisible = false;
        SelectedSlotNumber = 1;
        var slot = BuildCurrentSaveSlot(1);
        _dataService.SaveSlot(slot, out _);
        RefreshDatabaseViews();
        SoundService.PlaySave();
        ShowDialog("* Файл сохранён.");
    }

    [RelayCommand]
    public void CancelSavePrompt()
    {
        IsSavePromptVisible = false;
    }

    [RelayCommand]
    public void SaveToSelectedSlot()
    {
        if (IsInBattle)
        {
            DialogMessage = "* Нельзя сохраняться во время боя!";
            return;
        }

        SelectedSlotNumber = 1;
        var slot = BuildCurrentSaveSlot(1);
        _dataService.SaveSlot(slot, out _);
        ShowDialog("* Файл сохранён.");
        SoundService.MusicVolume = MusicVolumePercent / 100.0 * 0.55;
        SoundService.SfxVolume = SfxVolumePercent / 100.0;
        RefreshDatabaseViews();
    }

    [RelayCommand]
    public void LoadFromSelectedSlot()
    {
        if (IsInBattle)
        {
            DialogMessage = "* Нельзя загружать сохранение во время боя!";
            return;
        }

        SelectedSlotNumber = 1;
        var slot = _dataService.GetSlot(1);
        if (slot is null)
        {
            ShowDialog("* Сохранение пока отсутствует.");
            return;
        }

        ApplySaveSlot(slot);
        IsDbModalOpen = false;
        SoundService.PlayLocationMusic(CurrentRoom.Location);
        ShowDialog("* Прогресс загружен.");
    }

    [RelayCommand]
    public void ExportSave()
    {
        if (IsInBattle)
        {
            DialogMessage = "* Нельзя экспортировать сохранение во время боя!";
            return;
        }

        string defaultName = $"dreamward_slot{SelectedSlotNumber}_{DateTime.Now:yyyyMMdd_HHmmss}.json";
        string? filePath = RequestExportFilePath is not null
            ? RequestExportFilePath(defaultName)
            : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "saves", defaultName);

        if (string.IsNullOrWhiteSpace(filePath)) return;

        SelectedSlotNumber = 1;
        var slot = BuildCurrentSaveSlot(1);
        SaveBackupService.TryExportSlotToFile(slot, filePath, out string message);
        ShowDialog($"* {message}");
    }

    [RelayCommand]
    public void ImportSave()
    {
        if (IsInBattle)
        {
            DialogMessage = "* Нельзя импортировать сохранение во время боя!";
            return;
        }

        string? filePath = RequestImportFilePath?.Invoke();
        if (filePath is null)
        {
            string savesDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "saves");
            if (Directory.Exists(savesDir))
            {
                filePath = Directory.GetFiles(savesDir, "*.json")
                    .OrderByDescending(File.GetLastWriteTime)
                    .FirstOrDefault();
            }
        }

        if (string.IsNullOrWhiteSpace(filePath))
        {
            DialogMessage = "* Файл резервной копии JSON не выбран.";
            return;
        }

        if (SaveBackupService.TryImportSlotFromFile(filePath, out SaveSlot? importedSlot, out string message) && importedSlot is not null)
        {
            importedSlot.SlotId = SelectedSlotNumber;
            _dataService.SaveSlot(importedSlot, out _);
            ApplySaveSlot(importedSlot);
            IsDbModalOpen = false;
            RefreshDatabaseViews();
        }

        ShowDialog($"* {message}");
    }

    private SaveSlot BuildCurrentSaveSlot(int slotId) => new()
    {
        SlotId = slotId,
        HeroName = HeroName,
        LocationId = CurrentRoom.Id,
        LocationTitle = CurrentRoom.Title,
        PlayerX = PlayerX,
        PlayerY = PlayerY,
        CurrentHP = CurrentHP,
        MaxHP = MaxHP,
        CurrentSP = CurrentSP,
        MaxSP = MaxSP,
        FearLevel = FearLevel,
        InventoryJson = JsonSerializer.Serialize(Inventory.ToList()),
        StoryFlagsJson = JsonSerializer.Serialize(_clearedObjectIds.ToList()),
        UpdatedAt = DateTime.Now
    };

    private void ApplySaveSlot(SaveSlot slot)
    {
        if (!string.IsNullOrWhiteSpace(slot.HeroName))
        {
            HeroName = slot.HeroName;
            HeroNameInput = slot.HeroName;
        }

        _clearedObjectIds.Clear();
        try
        {
            var flags = JsonSerializer.Deserialize<List<string>>(slot.StoryFlagsJson);
            if (flags is not null)
            {
                foreach (var id in flags) _clearedObjectIds.Add(id);
            }
        }
        catch { }

        Inventory.Clear();
        try
        {
            var items = JsonSerializer.Deserialize<List<InventoryItem>>(slot.InventoryJson);
            if (items is not null && items.Count > 0)
            {
                foreach (var item in items) Inventory.Add(item);
            }
            else
            {
                SeedStarterInventory();
            }
        }
        catch
        {
            SeedStarterInventory();
        }

        SelectedInventoryItem = Inventory.FirstOrDefault();
        MaxHP = Math.Max(1, slot.MaxHP);
        MaxSP = Math.Max(1, slot.MaxSP);
        CurrentHP = Math.Clamp(slot.CurrentHP, 1, MaxHP);
        CurrentSP = Math.Clamp(slot.CurrentSP, 0, MaxSP);
        FearLevel = Math.Clamp(slot.FearLevel, 0, 100);

        LoadRoom(slot.LocationId);
        PlayerX = Math.Clamp(slot.PlayerX, 0, CanvasWidth - PlayerSize);
        PlayerY = Math.Clamp(slot.PlayerY, 0, CanvasHeight - PlayerSize);
        UpdateNearbyPrompt();
    }

    private void TryUnlockAchievement(string code)
    {
        if (_dataService.UnlockAchievement(code, out string? title) && title is not null)
        {
            ShowDialog($"* ★ Достижение: «{title}»!");
            RefreshDatabaseViews();
        }
    }

    public void RefreshDatabaseViews()
    {
        Stats = _dataService.GetStats();

        SaveSlots.Clear();
        foreach (var s in _dataService.GetAllSlots()) SaveSlots.Add(s);

        Achievements.Clear();
        foreach (var a in _dataService.GetAchievements()) Achievements.Add(a);

        HighScores.Clear();
        foreach (var h in _dataService.GetHighScores()) HighScores.Add(h);
    }
}
