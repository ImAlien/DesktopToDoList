@echo off
chcp 65001 >nul
echo 正在编译 ToDoList...
dotnet publish ToDoList\ToDoList.csproj -c Release -r win-x64 --self-contained false -o publish
if %errorlevel% neq 0 (
    echo 编译失败！错误代码: %errorlevel%
    pause
    exit /b %errorlevel%
)
echo 编译完成！可执行文件位于 publish\ToDoList.exe
pause
