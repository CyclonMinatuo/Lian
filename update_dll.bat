@echo off
chcp 65001 >nul
cd /d "%~dp0"
if not exist "Assets\Plugins\x86_64\lian64.dll.new" (
  echo 找不到 lian64.dll.new，可能已经替换过了。
  pause
  exit /b 1
)
copy /y "Assets\Plugins\x86_64\lian64.dll.new" "Assets\Plugins\x86_64\lian64.dll" || (
  echo 替换失败：Unity 可能还开着。请先完全关闭 Unity 再运行。
  pause
  exit /b 1
)
del "Assets\Plugins\x86_64\lian64.dll.new"
echo 已更新 lian64.dll，重新打开 Unity 即可。
pause
