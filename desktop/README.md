# Cadence Desktop

Cadence v1.1.0 的独立 Windows 应用：原生 WinForms（C# 5 / .NET Framework 4.x），单文件 `Cadence.exe`。不需要 DSH、Node、Visual Studio 或 dotnet SDK；Windows 10/11 自带 .NET Framework 4.x 即可运行。

## Build

```powershell
cd desktop
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Test -Package
```

- 编译器：`%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`
- 引擎源码直接取自 `../engine/upstream-src/`（`AppSettings.cs`、`Core.cs`、`GameReader.cs`、`Playback.cs`、`RhythmFingering.cs`）。
- 不编译上游 `Program.cs` / `MainWindow.cs`；桌面版自带 `src/Program.cs`、`src/CadenceWindow.cs`、`src/Theme.cs`、`src/Installer.cs`。
- `/resource:` 内嵌根目录 `README.md`、`LICENSE`、`THIRD_PARTY_NOTICES.md`，安装器会解出到安装目录。

## Outputs (`dist/`)

| 文件 | 说明 |
|---|---|
| `Cadence.exe` | 便携/直接运行版；不自动待命，按 F8 启用 |
| `Cadence-Setup-1.1.0.exe` | 安装器；文件名包含 `Setup`（或传 `--install`）时进入安装模式 |
| `Cadence-portable-1.1.0-win-x64.zip` | 便携包（exe + 文档） |
| `SHA256SUMS.txt` | 发布校验值（发布打包时随附） |

## Modes / CLI

| 参数 | 行为 |
|---|---|
| 无参数 | 打开窗口，不自动启用 |
| `--arm`（快捷方式使用） | 打开窗口并自动待命；游戏开始后自动跟拍 |
| `--self-test` | 无界面自检，写 `<数据目录>\self-test.txt`；退出码 0/1 |
| `--silent` / `/S`（配合安装/卸载） | 静默安装/卸载，不弹确认 |
| `--install` | 从任意文件名进入安装器模式 |
| `--uninstall` | 卸载（删除程序、快捷方式、注册表；保留用户数据） |

## 数据目录

`%LOCALAPPDATA%\Cadence`（环境变量 `CADENCE_DATA` 可覆盖）：

- `settings.xml` — `AppSettings`（默认 Precision，8 键、ExactTiming、0 ms jitter、Hold 10–18 ms）
- `logs\activity.log`、`logs\*.csv` — `Playback` 引擎写入的日志/遥测
- `self-test.txt` — `--self-test` 结果
- `install.log` — 最近一次安装记录
- `error.log` — 启动或界面未处理异常

安装位置默认 `%LOCALAPPDATA%\Programs\Cadence`，文档（README/LICENSE/THIRD_PARTY_NOTICES）随 exe 一起放这里。卸载不会删除 `%LOCALAPPDATA%\Cadence` 的用户数据。

## Source map

- `src/Program.cs` — 入口、`Program.DataDirectory`、单实例、DPI 感知、自检、异常日志
- `src/CadenceWindow.cs` — 主窗口与三个页面、托盘、全局热键、设置存取、状态刷新
- `src/Theme.cs` — 调色板与自绘控件（圆角面板、按钮、导航、状态药丸、进度条、开关、品牌图标）
- `src/Installer.cs` — 安装/卸载、快捷方式（WScript.Shell COM）、卸载注册表项
- `src/AppInfo.cs` — 程序集版本/说明
- `assets/make_icon.py` — 用 Pillow 生成 `Cadence.ico` / `Cadence.png`（已在仓库内提供生成结果，无需重新运行）

## Notes

- 桌面版与 DSH 插件使用同一套引擎源码，但数据目录独立：插件是 `%USERPROFILE%\.dsh\adofai-cadence`，桌面版是 `%LOCALAPPDATA%\Cadence`。桌面版不会自动读取/覆盖插件旧设置。
- 真键盘输入通过 `SendInput`；游戏需在前台。工具→引擎仍只读游戏内存，不注入、不修改游戏文件。
- 全局热键通过 `RegisterHotKey` 注册；若 F10 被占用，启动时会记录并在启用时拒绝，避免没有急停手段。
- 当前构建无代码签名证书；首次运行可能出现 SmartScreen 提示，发布附件附 `SHA256SUMS.txt`。
