using System;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Dreamward.Models;
using Dreamward.ViewModels;
using Microsoft.Win32;

namespace Dreamward.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private readonly DispatcherTimer _aiTimer;
    private readonly DispatcherTimer _typewriterTimer;
    private string _fullDialogTarget = string.Empty;
    private int _typewriterIndex;

    public MainWindow()
    {
        InitializeComponent();
        _viewModel = new MainViewModel();
        _viewModel.RequestRoomFadeTransition += PlayFadeTransitionAsync;
        _viewModel.RequestExportFilePath = ShowExportJsonDialog;
        _viewModel.RequestImportFilePath = ShowImportJsonDialog;
        _viewModel.PropertyChanged += ViewModel_PropertyChanged;
        DataContext = _viewModel;

        // Игровой цикл движения и преследования врагов (30 FPS)
        _aiTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
        _aiTimer.Tick += (_, _) => _viewModel.UpdateEnemiesTick();
        _aiTimer.Start();

        // Эффект печатной машинки для диалогов
        _typewriterTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(18) };
        _typewriterTimer.Tick += TypewriterTimer_Tick;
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
        else if (e.PropertyName == nameof(MainViewModel.DialogMessage))
        {
            StartDialogDisplay(_viewModel.DialogMessage);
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
            _typewriterIndex = Math.Min(_fullDialogTarget.Length, _typewriterIndex + 2);
            DialogTextBlock.Text = _fullDialogTarget[.._typewriterIndex];
        }
        else
        {
            _typewriterTimer.Stop();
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

    private async void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F4)
        {
            _viewModel.ToggleFullscreenCommand.Execute(null);
            e.Handled = true;
            return;
        }

        // Управление на стартовом меню, экране ввода имени и настройках
        if (_viewModel.ScreenState == GameScreenState.StartMenu)
        {
            if (e.Key is Key.Enter or Key.Z or Key.Space)
            {
                _viewModel.OpenNamePromptCommand.Execute(null);
                e.Handled = true;
            }
            return;
        }

        if (_viewModel.ScreenState == GameScreenState.NameInput)
        {
            if (e.Key == Key.Enter)
            {
                _viewModel.ConfirmHeroNameAndStartCommand.Execute(null);
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                _viewModel.BackToStartMenuCommand.Execute(null);
                e.Handled = true;
            }
            return;
        }

        if (_viewModel.ScreenState == GameScreenState.Settings)
        {
            if (e.Key == Key.Escape)
            {
                _viewModel.BackToStartMenuCommand.Execute(null);
                e.Handled = true;
            }
            return;
        }

        // Тёмный экран поражения: возврат в White Nook по Enter / пробелу
        if (_viewModel.IsGameOver)
        {
            if (e.Key is Key.Enter or Key.Space)
            {
                _viewModel.RespawnAfterGameOverCommand.Execute(null);
                e.Handled = true;
            }
            return;
        }

        if (e.Key == Key.Tab)
        {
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
                _viewModel.BackToStartMenuCommand.Execute(null);
            }
            e.Handled = true;
            return;
        }

        if (_viewModel.IsInBattle || _viewModel.IsDbModalOpen || _viewModel.IsVictory)
            return;

        const double step = 16.0;
        switch (e.Key)
        {
            case Key.W or Key.Up:
                await _viewModel.MovePlayerAsync(0, -step);
                e.Handled = true;
                break;
            case Key.S or Key.Down:
                await _viewModel.MovePlayerAsync(0, step);
                e.Handled = true;
                break;
            case Key.A or Key.Left:
                await _viewModel.MovePlayerAsync(-step, 0);
                e.Handled = true;
                break;
            case Key.D or Key.Right:
                await _viewModel.MovePlayerAsync(step, 0);
                e.Handled = true;
                break;
            case Key.E or Key.Enter:
                await _viewModel.InteractAsync();
                e.Handled = true;
                break;
        }
    }
}
