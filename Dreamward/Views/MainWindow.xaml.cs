using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Dreamward.Models;
using Dreamward.Services;
using Dreamward.ViewModels;
using Microsoft.Win32;

namespace Dreamward.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private readonly DispatcherTimer _aiTimer;
    private readonly DispatcherTimer _typewriterTimer;
    private readonly DispatcherTimer _bannerTimer;
    private string _fullDialogTarget = string.Empty;
    private int _typewriterIndex;
    private string _fullBannerTarget = string.Empty;
    private int _bannerIndex;
    private int _bannerHoldTicks;
    private readonly HashSet<Key> _pressedKeys = new();
    private DateTime? _escHoldStart;
    private const double WalkSpeedPerTick = 4.2;
    private const double RunSpeedPerTick = 6.8;

    public MainWindow()
    {
        InitializeComponent();
        _viewModel = new MainViewModel();
        _viewModel.RequestRoomFadeTransition += PlayFadeTransitionAsync;
        _viewModel.RequestIntroDropAnimation += PlayIntroDropAsync;
        _viewModel.RequestExportFilePath = ShowExportJsonDialog;
        _viewModel.RequestImportFilePath = ShowImportJsonDialog;
        _viewModel.PropertyChanged += ViewModel_PropertyChanged;
        DataContext = _viewModel;

        _aiTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
        _aiTimer.Tick += async (_, _) =>
        {
            UpdateHoldEscQuit();
            await UpdatePlayerMovementTickAsync();
            _viewModel.UpdateEnemiesTick();
        };
        _aiTimer.Start();

        _typewriterTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(26) };
        _typewriterTimer.Tick += TypewriterTimer_Tick;

        _bannerTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(55) };
        _bannerTimer.Tick += BannerTimer_Tick;
    }

    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.IsFullscreen))
        {
            ApplyWindowMode(_viewModel.IsFullscreen);
        }
        else if (e.PropertyName == nameof(MainViewModel.ScreenState) &&
                 _viewModel.ScreenState == GameScreenState.NameInput)
        {
            Dispatcher.BeginInvoke(() =>
            {
                HeroNameTextBox.Focus();
                HeroNameTextBox.SelectAll();
            });
        }
        else if (e.PropertyName == nameof(MainViewModel.DialogMessage) && _viewModel.IsDialogVisible)
        {
            if (!string.IsNullOrEmpty(_viewModel.DialogMessage))
                StartDialogDisplay(_viewModel.DialogMessage);
        }
        else if (e.PropertyName == nameof(MainViewModel.IsDialogVisible) && _viewModel.IsDialogVisible)
        {
            if (!string.IsNullOrEmpty(_viewModel.DialogMessage))
                StartDialogDisplay(_viewModel.DialogMessage);
        }
        else if (e.PropertyName == nameof(MainViewModel.IsLocationBannerVisible) && _viewModel.IsLocationBannerVisible)
        {
            StartBannerDisplay(_viewModel.LocationBannerText);
        }
    }

    private void StartDialogDisplay(string text)
    {
        _typewriterTimer.Stop();
        if (!_viewModel.IsTypewriterEnabled || string.IsNullOrEmpty(text))
        {
            DialogTextBlock.Text = text;
            return;
        }

        _fullDialogTarget = text;
        _typewriterIndex = 0;
        DialogTextBlock.Text = string.Empty;
        _typewriterTimer.Start();
    }

    private void TypewriterTimer_Tick(object? sender, EventArgs e)
    {
        if (_typewriterIndex < _fullDialogTarget.Length)
        {
            _typewriterIndex++;
            char ch = _fullDialogTarget[_typewriterIndex - 1];
            DialogTextBlock.Text = _fullDialogTarget[.._typewriterIndex];

            // Звук печати текста как в Undertale (пропускаем пробелы)
            if (!char.IsWhiteSpace(ch) && _typewriterIndex % 2 == 1)
            {
                SoundService.PlayTextBlip();
            }
        }
        else
        {
            _typewriterTimer.Stop();
        }
    }

    private void StartBannerDisplay(string text)
    {
        _bannerTimer.Stop();
        _fullBannerTarget = text;
        _bannerIndex = 0;
        _bannerHoldTicks = 0;
        LocationBannerTextBlock.Text = string.Empty;
        _bannerTimer.Start();
    }

    private void BannerTimer_Tick(object? sender, EventArgs e)
    {
        if (_bannerIndex < _fullBannerTarget.Length)
        {
            _bannerIndex++;
            LocationBannerTextBlock.Text = _fullBannerTarget[.._bannerIndex];
            if (!char.IsWhiteSpace(_fullBannerTarget[_bannerIndex - 1]))
            {
                SoundService.PlayTextBlip();
            }
        }
        else
        {
            _bannerHoldTicks++;
            if (_bannerHoldTicks >= 32)
            {
                _bannerTimer.Stop();
                _viewModel.HideLocationBanner();
            }
        }
    }

    private void ApplyWindowMode(bool fullscreen)
    {
        if (fullscreen)
        {
            WindowStyle = WindowStyle.None;
            WindowState = WindowState.Maximized;
        }
        else
        {
            WindowStyle = WindowStyle.SingleBorderWindow;
            WindowState = WindowState.Normal;
        }
    }

    /// <summary>
    /// Вступление в стиле OMORI: после ввода имени экран проявляется из темноты
    /// и плавно опускается к нашему персонажу.
    /// </summary>
    private async Task PlayIntroDropAsync()
    {
        CameraDropTransform.Y = -220;
        FadeOverlay.Opacity = 1.0;

        var fadeIn = new DoubleAnimation(1.0, 0.0, TimeSpan.FromMilliseconds(900))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        var dropAnim = new DoubleAnimation(-220, 0, TimeSpan.FromMilliseconds(950))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };

        FadeOverlay.BeginAnimation(UIElement.OpacityProperty, fadeIn);
        CameraDropTransform.BeginAnimation(TranslateTransform.YProperty, dropAnim);
        await Task.Delay(950);
    }

    private async Task PlayFadeTransitionAsync()
    {
        var fadeOut = new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(220));
        FadeOverlay.BeginAnimation(UIElement.OpacityProperty, fadeOut);
        await Task.Delay(230);

        var fadeIn = new DoubleAnimation(1.0, 0.0, TimeSpan.FromMilliseconds(220));
        FadeOverlay.BeginAnimation(UIElement.OpacityProperty, fadeIn);
    }

    private string? ShowExportJsonDialog(string defaultFileName)
    {
        var dialog = new SaveFileDialog
        {
            Title = "Экспорт резервной копии Dreamward (JSON)",
            Filter = "JSON сохранения (*.json)|*.json|Все файлы (*.*)|*.*",
            FileName = defaultFileName
        };
        return dialog.ShowDialog(this) == true ? dialog.FileName : null;
    }

    private string? ShowImportJsonDialog()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Импорт резервной копии Dreamward (JSON)",
            Filter = "JSON сохранения (*.json)|*.json|Все файлы (*.*)|*.*"
        };
        return dialog.ShowDialog(this) == true ? dialog.FileName : null;
    }

    private async Task UpdatePlayerMovementTickAsync()
    {
        if (_viewModel.ScreenState != GameScreenState.Playing ||
            _viewModel.IsInBattle || _viewModel.IsDbModalOpen ||
            _viewModel.IsDialogVisible || _viewModel.IsSavePromptVisible || _viewModel.IsGameOver || _viewModel.IsVictory)
        {
            if (_viewModel.ScreenState == GameScreenState.Playing && !_viewModel.IsInBattle)
                _viewModel.ResetPlayerToIdle();
            return;
        }

        double dx = 0, dy = 0;
        if (_pressedKeys.Contains(Key.W) || _pressedKeys.Contains(Key.Up)) dy -= 1;
        if (_pressedKeys.Contains(Key.S) || _pressedKeys.Contains(Key.Down)) dy += 1;
        if (_pressedKeys.Contains(Key.A) || _pressedKeys.Contains(Key.Left)) dx -= 1;
        if (_pressedKeys.Contains(Key.D) || _pressedKeys.Contains(Key.Right)) dx += 1;

        if (dx == 0 && dy == 0)
        {
            _viewModel.ResetPlayerToIdle();
            return;
        }

        double len = Math.Sqrt(dx * dx + dy * dy);
        double speed = (_pressedKeys.Contains(Key.LeftShift) || _pressedKeys.Contains(Key.RightShift))
            ? RunSpeedPerTick
            : WalkSpeedPerTick;

        await _viewModel.MovePlayerAsync((dx / len) * speed, (dy / len) * speed);
    }

    private void InventoryListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is System.Windows.Controls.ListBox { SelectedItem: InventoryItem item })
        {
            SoundService.PlayMenuSelect();
            _viewModel.ShowItemDescription(item);
        }
    }

    private void AchievementsListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is System.Windows.Controls.ListBox { SelectedItem: Achievement ach })
        {
            SoundService.PlayMenuSelect();
            _viewModel.ShowAchievementDescription(ach);
        }
    }

    private void Button_MouseEnter(object sender, MouseEventArgs e)
    {
        if (sender is System.Windows.Controls.Button { IsEnabled: true })
        {
            SoundService.PlayMenuMove();
        }
    }

    private void Button_Click(object sender, RoutedEventArgs e)
    {
        SoundService.PlayMenuSelect();
    }

    private void UpdateHoldEscQuit()
    {
        if (_viewModel.ScreenState == GameScreenState.StartMenu && _escHoldStart.HasValue)
        {
            double elapsed = (DateTime.Now - _escHoldStart.Value).TotalSeconds;
            HoldEscTextBlock.Visibility = Visibility.Visible;
            HoldEscTextBlock.Text = elapsed < 0.4 ? "Выход." : elapsed < 0.8 ? "Выход.." : "Выход...";
            if (elapsed >= 1.2)
            {
                _escHoldStart = null;
                Application.Current.Shutdown();
            }
        }
        else
        {
            HoldEscTextBlock.Visibility = Visibility.Collapsed;
        }
    }

    private void Window_PreviewKeyUp(object sender, KeyEventArgs e)
    {
        _pressedKeys.Remove(e.Key);
        if (e.Key == Key.Escape) _escHoldStart = null;
    }

    private async void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F4)
        {
            _viewModel.ToggleFullscreenCommand.Execute(null);
            e.Handled = true;
            return;
        }

        if (_viewModel.ScreenState == GameScreenState.StartMenu)
        {
            if (e.Key == Key.Escape)
            {
                if (!_escHoldStart.HasValue) _escHoldStart = DateTime.Now;
                e.Handled = true;
                return;
            }
            if (e.Key is Key.Enter or Key.Z or Key.Space)
            {
                SoundService.PlayMenuSelect();
                _viewModel.OpenNamePromptCommand.Execute(null);
                e.Handled = true;
            }
            return;
        }

        if (_viewModel.ScreenState == GameScreenState.NameInput)
        {
            if (e.Key == Key.Enter)
            {
                SoundService.PlayMenuSelect();
                _viewModel.ConfirmHeroNameAndStartCommand.Execute(null);
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                SoundService.PlayMenuCancel();
                _viewModel.BackToStartMenuCommand.Execute(null);
                e.Handled = true;
            }
            return;
        }

        if (_viewModel.ScreenState is GameScreenState.Settings or GameScreenState.Stats)
        {
            if (e.Key == Key.Escape)
            {
                SoundService.PlayMenuCancel();
                _viewModel.BackToStartMenuCommand.Execute(null);
                e.Handled = true;
            }
            return;
        }

        if (_viewModel.IsGameOver)
        {
            if (e.Key is Key.Enter or Key.Space)
            {
                _viewModel.RespawnAfterGameOverCommand.Execute(null);
                e.Handled = true;
            }
            return;
        }

        // Если открыто окно сохранения — Enter сохраняет, Esc закрывает
        if (_viewModel.IsSavePromptVisible)
        {
            if (e.Key is Key.E or Key.Enter)
            {
                SoundService.PlayMenuSelect();
                _viewModel.ConfirmSaveFromPromptCommand.Execute(null);
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                SoundService.PlayMenuCancel();
                _viewModel.CancelSavePromptCommand.Execute(null);
                e.Handled = true;
            }
            return;
        }

        // Если открыто диалоговое окно — Enter / E / Space сначала допечатывает текст, затем закрывает окно
        if (_viewModel.IsDialogVisible)
        {
            if (e.Key is Key.E or Key.Enter or Key.Space or Key.Escape)
            {
                if (_typewriterTimer.IsEnabled)
                {
                    _typewriterTimer.Stop();
                    DialogTextBlock.Text = _fullDialogTarget;
                }
                else
                {
                    _viewModel.DismissDialogCommand.Execute(null);
                }
                e.Handled = true;
            }
            return;
        }

        // Открытие/закрытие меню статуса, инвентаря и сохранения по C или TAB
        if (e.Key is Key.C or Key.Tab)
        {
            SoundService.PlayMenuMove();
            _viewModel.ToggleDbModalCommand.Execute(null);
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Escape)
        {
            if (_viewModel.IsDbModalOpen)
            {
                _viewModel.ToggleDbModalCommand.Execute(null);
            }
            else if (!_viewModel.IsInBattle)
            {
                SoundService.PlayMenuCancel();
                _viewModel.BackToStartMenuCommand.Execute(null);
            }
            e.Handled = true;
            return;
        }

        if (_viewModel.IsInBattle || _viewModel.IsDbModalOpen || _viewModel.IsVictory)
            return;

        if (e.Key is Key.W or Key.A or Key.S or Key.D or Key.Up or Key.Down or Key.Left or Key.Right or Key.LeftShift or Key.RightShift)
        {
            _pressedKeys.Add(e.Key);
            e.Handled = true;
            return;
        }

        if (e.Key is Key.E or Key.Enter)
        {
            await _viewModel.InteractAsync();
            e.Handled = true;
        }
    }
}
