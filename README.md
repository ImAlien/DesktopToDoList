# ToDoList

A lightweight, always-on-top floating todo list for Windows, built with WPF (.NET 8).

The app lives as a small floating ball on your desktop. Hover to expand, move away to collapse — no window chrome, no taskbar clutter.

## Features

- **Floating Ball UI** — A draggable 50×50 ball that expands into a full todo panel on hover
- **Always on Top** — Stays above other windows for quick access
- **Three Views**
  - **All** — Active (uncompleted) tasks
  - **Calendar** — Tasks filtered by planned date
  - **Completed** — Completed tasks grouped by date (today, yesterday, this week, etc.)
- **Planned Dates** — Assign a target date to each task via an inline calendar picker
- **Persistent Storage** — Tasks and window position are saved to `%APPDATA%\ToDoList\` as JSON
- **Smooth Animations** — Expand/collapse transitions with easing

## Requirements

- Windows 10 or later
- [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0)

## Build

```bash
dotnet publish ToDoList\ToDoList.csproj -c Release -r win-x64 --self-contained false -o publish
```

Or simply run `build.bat`.

## Run

```bash
run.bat
```

Or launch `publish\ToDoList.exe` directly.

## Usage

| Action | How |
|---|---|
| Expand panel | Hover over the floating ball |
| Collapse panel | Move the mouse away |
| Move window | Drag the floating ball or the title bar |
| Add a task | Type in the input box and press `Enter` or click `+` |
| Set planned date | Click the calendar icon next to the input box |
| Complete a task | Check the checkbox |
| Delete a task | Click the trash icon |
| Switch views | Click the **All** / **Calendar** / **Completed** tabs |
| Close the app | Expand the panel and click the `✕` button |

## Project Structure

```
ToDoList/
├── App.xaml.cs                        # App entry point, global error handling
├── MainWindow.xaml                    # UI layout and animations
├── MainWindow.xaml.cs                 # Window logic (expand/collapse, drag, position)
├── Models/
│   ├── TodoItem.cs                    # Todo item model
│   └── AppSettings.cs                 # Window position settings
├── ViewModels/
│   └── MainViewModel.cs              # MVVM view model, commands, filtering
├── Converters/
│   └── ViewModeToVisibilityConverter.cs  # XAML value converters
└── Services/
    └── DataService.cs                 # JSON persistence (load/save)
```

## Data Storage

All data is stored in `%APPDATA%\ToDoList\`:

| File | Contents |
|---|---|
| `data.json` | Todo items |
| `settings.json` | Window position |
| `crash.log` | Error logs (if any) |

## License

MIT
