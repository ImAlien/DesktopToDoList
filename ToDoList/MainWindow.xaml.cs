using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace ToDoList;

public partial class MainWindow : Window
{
    private bool _isExpanded = false;
    private bool _isAnimating = false;
    private bool _isDragging = false;
    private readonly DispatcherTimer _collapseTimer;
    private readonly DispatcherTimer _expandTimer;

    public MainWindow()
    {
        InitializeComponent();

        // Timer to delay collapse (gives user time to move mouse into the expanded panel)
        _collapseTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(300)
        };
        _collapseTimer.Tick += CollapseTimer_Tick;

        // Timer to delay expand (gives user time to drag the ball)
        _expandTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(400)
        };
        _expandTimer.Tick += ExpandTimer_Tick;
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
            // Start a timer before collapsing to avoid flickering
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

        // Check if mouse is still outside the window
        var mousePos = Mouse.GetPosition(MainGrid);
        var gridWidth = MainGrid.ActualWidth;
        var gridHeight = MainGrid.ActualHeight;

        if (mousePos.X < 0 || mousePos.X > gridWidth ||
            mousePos.Y < 0 || mousePos.Y > gridHeight)
        {
            Collapse();
        }
    }

    private void Expand()
    {
        _isAnimating = true;
        _isExpanded = true;

        // Update window size to accommodate expanded content
        this.Width = 300;
        this.Height = 400;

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

        var storyboard = (Storyboard)FindResource("CollapseStoryboard");
        storyboard.Completed += (s, e) =>
        {
            _isAnimating = false;
            // Restore window size for collapsed state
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
        }
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
        {
            this.DragMove();
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Application.Current.Shutdown();
    }

    private void InputTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            var viewModel = (ViewModels.MainViewModel)DataContext;
            if (viewModel.AddTodoCommand.CanExecute(null))
            {
                viewModel.AddTodoCommand.Execute(null);
            }
        }
    }
}
