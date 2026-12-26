@echo off
setlocal
pushd "%~dp0"
where uv >nul 2>nul
if errorlevel 1 (
  echo Open Window ^> MCP for Unity and finish the Python and uv setup first.
) else (
  uv run --quiet --no-project --python ">=3.10" Tools\unity_chatgpt.py
)
popd
pause
