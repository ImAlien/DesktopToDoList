using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using ToDoList.Services;
using ToDoList.Models;
using ToDoList.ViewModels;

namespace ToDoList;

public partial class MainWindow : Window
{
    private bool _isExpanded = false;
    private bool _isAnimating = false;
    private bool _isDragging = false;
    private bool _isEditing = false;
    private readonly DispatcherTimer _collapseTimer;
    private readonly DispatcherTimer _expandTimer;

    public MainWindow()
    {
        InitializeComponent();

        // Load window position
        var settings = DataService.LoadSettings();
        if (settings.WindowLeft >= 0 && settings.WindowTop >= 0)
        {
            Left = settings.WindowLeft;
            Top = settings.WindowTop;
        }
        else
        {
            Left = 10;
            Top = 10;
        }

        // Timer to delay collapse
        _collapseTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(300)
        };
        _collapseTimer.Tick += CollapseTimer_Tick;

        // Timer to delay expand
        _expandTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(400)
        };
        _expandTimer.Tick += ExpandTimer_Tick;

        // Listen to view mode changes for tab highlighting
        if (DataContext is MainViewModel vm)
        {
            vm.PropertyChanged += ViewModel_PropertyChanged;
            vm.FilteredTodoItems.CollectionChanged += (s, e) => UpdateEmptyStates();
            vm.CompletedGroups.CollectionChanged += (s, e) => UpdateEmptyStates();
            vm.AbandonedItems.CollectionChanged += (s, e) => UpdateEmptyStates();
            vm.PomodoroCompleted += OnPomodoroCompleted;
            UpdateTabHighlight(vm.CurrentViewMode);
        }

        this.LocationChanged += MainWindow_LocationChanged;
        this.Closing += MainWindow_Closing;
    }

    private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        DataService.SaveSettings(new AppSettings { WindowLeft = Left, WindowTop = Top });
    }

    private void MainWindow_LocationChanged(object? sender, EventArgs e)
    {
        if (_isExpanded || _isDragging)
        {
            DataService.SaveSettings(new AppSettings { WindowLeft = Left, WindowTop = Top });
        }
    }

    private void ViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.CurrentViewMode) && sender is MainViewModel vm)
        {
            UpdateTabHighlight(vm.CurrentViewMode);
            UpdateEmptyStates();
        }
    }

    private void UpdateTabHighlight(ViewMode mode)
    {
        // Reset all
        TabAll.Background = new SolidColorBrush(Colors.Transparent);
        TabAll.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#AAA"));
        TabCalendar.Background = new SolidColorBrush(Colors.Transparent);
        TabCalendar.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#AAA"));
        TabCompleted.Background = new SolidColorBrush(Colors.Transparent);
        TabCompleted.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#AAA"));
        TabAbandoned.Background = new SolidColorBrush(Colors.Transparent);
        TabAbandoned.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#AAA"));
        TabPomodoro.Background = new SolidColorBrush(Colors.Transparent);
        TabPomodoro.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#AAA"));

        // Highlight active
        var accentBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF6C63FF"));
        var whiteBrush = new SolidColorBrush(Colors.White);

        switch (mode)
        {
            case ViewMode.All:
                TabAll.Background = accentBrush;
                TabAll.Foreground = whiteBrush;
                break;
            case ViewMode.Calendar:
                TabCalendar.Background = accentBrush;
                TabCalendar.Foreground = whiteBrush;
                break;
            case ViewMode.CompletedHistory:
                TabCompleted.Background = accentBrush;
                TabCompleted.Foreground = whiteBrush;
                break;
            case ViewMode.Abandoned:
                TabAbandoned.Background = accentBrush;
                TabAbandoned.Foreground = whiteBrush;
                break;
            case ViewMode.Pomodoro:
                TabPomodoro.Background = accentBrush;
                TabPomodoro.Foreground = whiteBrush;
                break;
        }
    }

    private void OnPomodoroCompleted()
    {
        MessageBox.Show("🍅 番茄钟完成！休息一下吧。", "ToDoList",
            MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void UpdateEmptyStates()
    {
        if (DataContext is MainViewModel vm)
        {
            EmptyCalendarText.Visibility = (vm.CurrentViewMode == ViewMode.Calendar && vm.FilteredTodoItems.Count == 0)
                ? Visibility.Visible
                : Visibility.Collapsed;

            EmptyCompletedText.Visibility = (vm.CurrentViewMode == ViewMode.CompletedHistory && vm.CompletedGroups.Count == 0)
                ? Visibility.Visible
                : Visibility.Collapsed;

            EmptyAbandonedText.Visibility = (vm.CurrentViewMode == ViewMode.Abandoned && vm.AbandonedItems.Count == 0)
                ? Visibility.Visible
                : Visibility.Collapsed;
        }
    }

    private void MainGrid_MouseEnter(object sender, MouseEventArgs e)
    {
        _collapseTimer.Stop();

        if (!_isExpanded && !_isAnimating && !_isDragging)
        {
            _expandTimer.Start();
        }
    }

    private void MainGrid_MouseLeave(object sender, MouseEventArgs e)
    {
        _expandTimer.Stop();

        if (_isExpanded && !_isAnimating)
        {
            _collapseTimer.Start();
        }
    }

    private void ExpandTimer_Tick(object? sender, EventArgs e)
    {
        _expandTimer.Stop();

        if (!_isExpanded && !_isAnimating && !_isDragging)
        {
            Expand();
        }
    }

    private void CollapseTimer_Tick(object? sender, EventArgs e)
    {
        _collapseTimer.Stop();

        if (ShouldKeepExpandedForInteraction())
        {
            return;
        }

        var mousePos = Mouse.GetPosition(MainGrid);
        var gridWidth = MainGrid.ActualWidth;
        var gridHeight = MainGrid.ActualHeight;

        if (mousePos.X < 0 || mousePos.X > gridWidth ||
            mousePos.Y < 0 || mousePos.Y > gridHeight)
        {
            Collapse();
        }
    }

    private bool ShouldKeepExpandedForInteraction()
    {
        return _isEditing || TodoPanel.IsKeyboardFocusWithin || DatePickerPopup.IsOpen;
    }

    private void InputTextBox_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        _isEditing = true;
        _collapseTimer.Stop();
    }

    private void InputTextBox_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        _isEditing = false;
    }

    private void Expand()
    {
        _isAnimating = true;
        _isExpanded = true;

        // Update window size to accommodate expanded content
        this.Width = 320;
        this.Height = 480;

        // Update border corner radius for expanded state
        BackgroundBorder.CornerRadius = new CornerRadius(15);

        // Toggle hit-test visibility for state transition
        FloatingBallContent.IsHitTestVisible = false;
        TodoPanel.IsHitTestVisible = true;

        var storyboard = (Storyboard)FindResource("ExpandStoryboard");
        storyboard.Completed += (s, e) => { _isAnimating = false; };
        storyboard.Begin();
    }

    private void Collapse()
    {
        _isAnimating = true;
        _isExpanded = false;

        // Toggle hit-test visibility for state transition
        TodoPanel.IsHitTestVisible = false;
        FloatingBallContent.IsHitTestVisible = true;

        DataService.SaveSettings(new AppSettings { WindowLeft = Left, WindowTop = Top });

        var storyboard = (Storyboard)FindResource("CollapseStoryboard");
        storyboard.Completed += (s, e) =>
        {
            _isAnimating = false;
            this.Width = 50;
            this.Height = 50;
            BackgroundBorder.CornerRadius = new CornerRadius(25);
        };
        storyboard.Begin();
    }

    private void FloatingBall_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
        {
            _expandTimer.Stop();
            _isDragging = true;
            this.DragMove();
            _isDragging = false;

            // Save position after drag
            DataService.SaveSettings(new AppSettings { WindowLeft = Left, WindowTop = Top });
        }
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
        {
            this.DragMove();
            // Save position after drag
            DataService.SaveSettings(new AppSettings { WindowLeft = Left, WindowTop = Top });
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        // Save position before closing
        DataService.SaveSettings(new AppSettings { WindowLeft = Left, WindowTop = Top });
        Application.Current.Shutdown();
    }

    private void InputTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            var viewModel = (MainViewModel)DataContext;
            if (viewModel.AddTodoCommand.CanExecute(null))
            {
                viewModel.AddTodoCommand.Execute(null);
            }
        }
    }

    private void CustomMinutes_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is MainViewModel vm)
        {
            vm.SetPomodoroDurationCommand.Execute(CustomMinutesBox.Text);
        }
    }

    private void NewTodoCalendar_SelectedDatesChanged(object? sender, SelectionChangedEventArgs e)
    {
        // Close popup after date selection
        DatePickerToggle.IsChecked = false;
    }

    private void CalendarView_SelectedDatesChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (sender is System.Windows.Controls.Calendar calendar && DataContext is MainViewModel vm)
        {
            vm.SelectedDate = calendar.SelectedDate;
        }
    }

    private void ClearDate_Click(object sender, RoutedEventArgs e)
    {
        // Close popup after clearing date
        DatePickerToggle.IsChecked = false;
    }
}
