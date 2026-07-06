using System.ComponentModel;

namespace ToDoList.Models;

public class TodoItem : INotifyPropertyChanged
{
    private string _title = string.Empty;
    private bool _isCompleted;
    private bool _isAbandoned;
    private DateTime? _plannedDate;
    private DateTime? _completedDate;
    private DateTime? _abandonedDate;

    public Guid Id { get; set; } = Guid.NewGuid();

    public string Title
    {
        get => _title;
        set
        {
            if (_title != value)
            {
                _title = value;
                OnPropertyChanged(nameof(Title));
            }
        }
    }

    public bool IsCompleted
    {
        get => _isCompleted;
        set
        {
            if (_isCompleted != value)
            {
                _isCompleted = value;
                OnPropertyChanged(nameof(IsCompleted));
            }
        }
    }

    public DateTime? PlannedDate
    {
        get => _plannedDate;
        set
        {
            if (_plannedDate != value)
            {
                _plannedDate = value;
                OnPropertyChanged(nameof(PlannedDate));
            }
        }
    }

    public DateTime? CompletedDate
    {
        get => _completedDate;
        set
        {
            if (_completedDate != value)
            {
                _completedDate = value;
                OnPropertyChanged(nameof(CompletedDate));
            }
        }
    }

    public bool IsAbandoned
    {
        get => _isAbandoned;
        set
        {
            if (_isAbandoned != value)
            {
                _isAbandoned = value;
                OnPropertyChanged(nameof(IsAbandoned));
            }
        }
    }

    public DateTime? AbandonedDate
    {
        get => _abandonedDate;
        set
        {
            if (_abandonedDate != value)
            {
                _abandonedDate = value;
                OnPropertyChanged(nameof(AbandonedDate));
            }
        }
    }

    public DateTime CreatedDate { get; set; } = DateTime.Now;

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
