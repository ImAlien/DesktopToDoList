using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Input;
using System.Windows.Threading;
using ToDoList.Models;
using ToDoList.Services;

namespace ToDoList.ViewModels;

public enum ViewMode { All, Calendar, CompletedHistory, Abandoned, Pomodoro }

public class CompletedGroup
{
    public string GroupName { get; set; } = string.Empty;
    public ObservableCollection<TodoItem> Items { get; set; } = new();
}

public class MainViewModel : INotifyPropertyChanged
{
    private string _newTodoText = string.Empty;
    private ViewMode _currentViewMode = ViewMode.All;
    private DateTime? _selectedDate;
    private DateTime? _newTodoPlannedDate;

    // Pomodoro state
    private readonly DispatcherTimer _pomodoroTimer;
    private int _pomodoroTotalSeconds = 25 * 60;
    private int _pomodoroRemainingSeconds = 25 * 60;
    private bool _isPomodoroRunning;
    private bool _isPomodoroActive;

    public ObservableCollection<TodoItem> TodoItems { get; } = new();
    public ObservableCollection<TodoItem> FilteredTodoItems { get; } = new();
    public ObservableCollection<CompletedGroup> CompletedGroups { get; } = new();
    public ObservableCollection<TodoItem> AbandonedItems { get; } = new();

    public string NewTodoText
    {
        get => _newTodoText;
        set
        {
            if (_newTodoText != value)
            {
                _newTodoText = value;
                OnPropertyChanged(nameof(NewTodoText));
            }
        }
    }

    public ViewMode CurrentViewMode
    {
        get => _currentViewMode;
        set
        {
            if (_currentViewMode != value)
            {
                _currentViewMode = value;
                OnPropertyChanged(nameof(CurrentViewMode));
                UpdateFilter();
            }
        }
    }

    public DateTime? SelectedDate
    {
        get => _selectedDate;
        set
        {
            if (_selectedDate != value)
            {
                _selectedDate = value;
                OnPropertyChanged(nameof(SelectedDate));
            }
            if (CurrentViewMode == ViewMode.Calendar)
                UpdateFilter();
        }
    }

    public DateTime? NewTodoPlannedDate
    {
        get => _newTodoPlannedDate;
        set
        {
            if (_newTodoPlannedDate != value)
            {
                _newTodoPlannedDate = value;
                OnPropertyChanged(nameof(NewTodoPlannedDate));
            }
        }
    }

    /// <summary>Countdown display, e.g. "25:00".</summary>
    public string PomodoroDisplay => TimeSpan.FromSeconds(_pomodoroRemainingSeconds).ToString(@"mm\:ss");

    /// <summary>Text shown on the floating ball: countdown when active, otherwise "T".</summary>
    public string FloatingBallText => _isPomodoroActive ? PomodoroDisplay : "T";

    public bool IsPomodoroRunning
    {
        get => _isPomodoroRunning;
        private set
        {
            if (_isPomodoroRunning != value)
            {
                _isPomodoroRunning = value;
                OnPropertyChanged(nameof(IsPomodoroRunning));
            }
        }
    }

    public bool IsPomodoroActive
    {
        get => _isPomodoroActive;
        private set
        {
            if (_isPomodoroActive != value)
            {
                _isPomodoroActive = value;
                OnPropertyChanged(nameof(IsPomodoroActive));
                OnPropertyChanged(nameof(FloatingBallText));
            }
        }
    }

    /// <summary>Raised when a pomodoro reaches zero.</summary>
    public event Action? PomodoroCompleted;

    public ICommand AddTodoCommand { get; }
    public ICommand DeleteTodoCommand { get; }
    public ICommand AbandonTodoCommand { get; }
    public ICommand SwitchViewCommand { get; }
    public ICommand SetPlannedDateCommand { get; }
    public ICommand ClearPlannedDateCommand { get; }
    public ICommand SetPomodoroDurationCommand { get; }
    public ICommand StartPomodoroCommand { get; }
    public ICommand PausePomodoroCommand { get; }
    public ICommand ResetPomodoroCommand { get; }

    public MainViewModel()
    {
        AddTodoCommand = new RelayCommand(AddTodo, () => !string.IsNullOrWhiteSpace(NewTodoText));
        DeleteTodoCommand = new RelayCommand<TodoItem>(DeleteTodo);
        AbandonTodoCommand = new RelayCommand<TodoItem>(AbandonTodo);
        SwitchViewCommand = new RelayCommand<string>(SwitchView);
        SetPlannedDateCommand = new RelayCommand<DateTime?>(date => NewTodoPlannedDate = date);
        ClearPlannedDateCommand = new RelayCommand(() => NewTodoPlannedDate = null);
        SetPomodoroDurationCommand = new RelayCommand<string>(SetPomodoroDuration);
        StartPomodoroCommand = new RelayCommand(StartPomodoro);
        PausePomodoroCommand = new RelayCommand(PausePomodoro);
        ResetPomodoroCommand = new RelayCommand(ResetPomodoro);

        _pomodoroTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _pomodoroTimer.Tick += PomodoroTimer_Tick;

        // Load persisted data
        var loaded = DataService.LoadTodos();
        if (loaded.Count > 0)
        {
            foreach (var item in loaded)
            {
                SubscribeItem(item);
                TodoItems.Add(item);
            }
        }
        else
        {
            // First-time sample data
            var sample1 = new TodoItem { Title = "Welcome to ToDoList!" };
            var sample2 = new TodoItem { Title = "Hover over the ball to expand" };
            SubscribeItem(sample1);
            SubscribeItem(sample2);
            TodoItems.Add(sample1);
            TodoItems.Add(sample2);
        }

        TodoItems.CollectionChanged += TodoItems_CollectionChanged;
        UpdateFilter();
    }

    private void TodoItems_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.NewItems != null)
        {
            foreach (TodoItem item in e.NewItems)
                SubscribeItem(item);
        }
        if (e.OldItems != null)
        {
            foreach (TodoItem item in e.OldItems)
                UnsubscribeItem(item);
        }

        DataService.ScheduleSaveTodos(TodoItems);
        UpdateFilter();
    }

    private void SubscribeItem(TodoItem item)
    {
        item.PropertyChanged += TodoItem_PropertyChanged;
    }

    private void UnsubscribeItem(TodoItem item)
    {
        item.PropertyChanged -= TodoItem_PropertyChanged;
    }

    private void TodoItem_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is TodoItem item && e.PropertyName == nameof(TodoItem.IsCompleted))
        {
            if (item.IsCompleted)
                item.CompletedDate = DateTime.Now;
            else
                item.CompletedDate = null;
        }

        DataService.ScheduleSaveTodos(TodoItems);
        UpdateFilter();
    }

    private void AbandonTodo(TodoItem? item)
    {
        if (item != null && !item.IsAbandoned)
        {
            item.IsAbandoned = true;
            item.AbandonedDate = DateTime.Now;
            DataService.ScheduleSaveTodos(TodoItems);
            UpdateFilter();
        }
    }

    private void SwitchView(string? mode)
    {
        if (Enum.TryParse<ViewMode>(mode, out var viewMode))
        {
            if (viewMode == ViewMode.Calendar && !SelectedDate.HasValue)
                SelectedDate = DateTime.Today;
            CurrentViewMode = viewMode;
        }
    }

    private void PomodoroTimer_Tick(object? sender, EventArgs e)
    {
        if (_pomodoroRemainingSeconds > 0)
        {
            _pomodoroRemainingSeconds--;
            OnPropertyChanged(nameof(PomodoroDisplay));
            OnPropertyChanged(nameof(FloatingBallText));

            if (_pomodoroRemainingSeconds == 0)
                CompletePomodoro();
        }
    }

    private void SetPomodoroDuration(string? minutes)
    {
        if (int.TryParse(minutes, out var m) && m > 0)
        {
            _pomodoroTimer.Stop();
            _pomodoroTotalSeconds = m * 60;
            _pomodoroRemainingSeconds = _pomodoroTotalSeconds;
            IsPomodoroRunning = false;
            IsPomodoroActive = false;
            OnPropertyChanged(nameof(PomodoroDisplay));
            OnPropertyChanged(nameof(FloatingBallText));
        }
    }

    private void StartPomodoro()
    {
        if (_pomodoroRemainingSeconds <= 0)
            _pomodoroRemainingSeconds = _pomodoroTotalSeconds;

        IsPomodoroActive = true;
        IsPomodoroRunning = true;
        _pomodoroTimer.Start();
        OnPropertyChanged(nameof(PomodoroDisplay));
        OnPropertyChanged(nameof(FloatingBallText));
    }

    private void PausePomodoro()
    {
        _pomodoroTimer.Stop();
        IsPomodoroRunning = false;
    }

    private void ResetPomodoro()
    {
        _pomodoroTimer.Stop();
        IsPomodoroRunning = false;
        IsPomodoroActive = false;
        _pomodoroRemainingSeconds = _pomodoroTotalSeconds;
        OnPropertyChanged(nameof(PomodoroDisplay));
        OnPropertyChanged(nameof(FloatingBallText));
    }

    private void CompletePomodoro()
    {
        _pomodoroTimer.Stop();
        IsPomodoroRunning = false;
        IsPomodoroActive = false;
        _pomodoroRemainingSeconds = _pomodoroTotalSeconds;
        OnPropertyChanged(nameof(PomodoroDisplay));
        OnPropertyChanged(nameof(FloatingBallText));
        PomodoroCompleted?.Invoke();
    }

    private void AddTodo()
    {
        if (!string.IsNullOrWhiteSpace(NewTodoText))
        {
            var item = new TodoItem
            {
                Id = Guid.NewGuid(),
                Title = NewTodoText.Trim(),
                CreatedDate = DateTime.Now,
                PlannedDate = NewTodoPlannedDate
            };
            TodoItems.Add(item);
            NewTodoText = string.Empty;
            NewTodoPlannedDate = null;
        }
    }

    private void DeleteTodo(TodoItem? item)
    {
        if (item != null)
        {
            TodoItems.Remove(item);
        }
    }

    public void UpdateFilter()
    {
        switch (CurrentViewMode)
        {
            case ViewMode.All:
                FilteredTodoItems.Clear();
                foreach (var item in TodoItems.Where(t => !t.IsCompleted && !t.IsAbandoned))
                    FilteredTodoItems.Add(item);
                break;

            case ViewMode.Calendar:
                FilteredTodoItems.Clear();
                if (SelectedDate.HasValue)
                {
                    var date = SelectedDate.Value.Date;
                    // Match by planned date; fall back to creation date when not planned
                    foreach (var item in TodoItems.Where(t => !t.IsAbandoned && (t.PlannedDate?.Date ?? t.CreatedDate.Date) == date))
                        FilteredTodoItems.Add(item);
                }
                break;

            case ViewMode.CompletedHistory:
                UpdateCompletedGroups();
                break;

            case ViewMode.Abandoned:
                AbandonedItems.Clear();
                foreach (var item in TodoItems
                             .Where(t => t.IsAbandoned)
                             .OrderByDescending(t => t.AbandonedDate))
                    AbandonedItems.Add(item);
                break;
        }
    }

    private void UpdateCompletedGroups()
    {
        CompletedGroups.Clear();

        var today = DateTime.Today;
        var completedItems = TodoItems
            .Where(t => t.IsCompleted && t.CompletedDate.HasValue)
            .OrderByDescending(t => t.CompletedDate)
            .ToList();

        var todayItems = completedItems.Where(t => t.CompletedDate!.Value.Date == today).ToList();
        var yesterdayItems = completedItems.Where(t => t.CompletedDate!.Value.Date == today.AddDays(-1)).ToList();
        var dayBeforeItems = completedItems.Where(t => t.CompletedDate!.Value.Date == today.AddDays(-2)).ToList();

        // 本周：本周内但不含今天/昨天/前天
        var startOfWeek = today.AddDays(-(int)today.DayOfWeek + (int)DayOfWeek.Monday);
        if (today.DayOfWeek == DayOfWeek.Sunday)
            startOfWeek = today.AddDays(-6);
        var thisWeekItems = completedItems.Where(t =>
        {
            var d = t.CompletedDate!.Value.Date;
            return d >= startOfWeek && d < today.AddDays(-2);
        }).ToList();

        var earlierItems = completedItems.Where(t =>
        {
            var d = t.CompletedDate!.Value.Date;
            return d < startOfWeek;
        }).ToList();

        if (todayItems.Count > 0)
            CompletedGroups.Add(new CompletedGroup { GroupName = "今天", Items = new ObservableCollection<TodoItem>(todayItems) });
        if (yesterdayItems.Count > 0)
            CompletedGroups.Add(new CompletedGroup { GroupName = "昨天", Items = new ObservableCollection<TodoItem>(yesterdayItems) });
        if (dayBeforeItems.Count > 0)
            CompletedGroups.Add(new CompletedGroup { GroupName = "前天", Items = new ObservableCollection<TodoItem>(dayBeforeItems) });
        if (thisWeekItems.Count > 0)
            CompletedGroups.Add(new CompletedGroup { GroupName = "本周", Items = new ObservableCollection<TodoItem>(thisWeekItems) });
        if (earlierItems.Count > 0)
            CompletedGroups.Add(new CompletedGroup { GroupName = "更早", Items = new ObservableCollection<TodoItem>(earlierItems) });
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

public class RelayCommand : ICommand
{
    private readonly Action _execute;
    private readonly Func<bool>? _canExecute;

    public RelayCommand(Action execute, Func<bool>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public bool CanExecute(object? parameter) => _canExecute?.Invoke() ?? true;

    public void Execute(object? parameter) => _execute();

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }
}

public class RelayCommand<T> : ICommand
{
    private readonly Action<T?> _execute;
    private readonly Func<T?, bool>? _canExecute;

    public RelayCommand(Action<T?> execute, Func<T?, bool>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public bool CanExecute(object? parameter) => _canExecute?.Invoke((T?)parameter) ?? true;

    public void Execute(object? parameter) => _execute((T?)parameter);

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }
}
