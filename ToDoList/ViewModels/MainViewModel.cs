using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using ToDoList.Models;

namespace ToDoList.ViewModels;

public class MainViewModel : INotifyPropertyChanged
{
    private string _newTodoText = string.Empty;

    public ObservableCollection<TodoItem> TodoItems { get; } = new();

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

    public ICommand AddTodoCommand { get; }
    public ICommand DeleteTodoCommand { get; }

    public MainViewModel()
    {
        AddTodoCommand = new RelayCommand(AddTodo, () => !string.IsNullOrWhiteSpace(NewTodoText));
        DeleteTodoCommand = new RelayCommand<TodoItem>(DeleteTodo);

        // Add some sample items
        TodoItems.Add(new TodoItem { Title = "Welcome to ToDoList!" });
        TodoItems.Add(new TodoItem { Title = "Hover over the ball to expand" });
    }

    private void AddTodo()
    {
        if (!string.IsNullOrWhiteSpace(NewTodoText))
        {
            TodoItems.Add(new TodoItem { Title = NewTodoText.Trim() });
            NewTodoText = string.Empty;
        }
    }

    private void DeleteTodo(TodoItem? item)
    {
        if (item != null)
        {
            TodoItems.Remove(item);
        }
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
