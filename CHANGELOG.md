# Changelog

## 1.1.0 — 2026-12-27

**Cadence 变成可独立安装的 Windows 桌面软件**（DSH 插件继续保留）。

- 新增原生 WinForms 桌面应用 `Cadence.exe`（C# / .NET Framework 4.x，单文件，无 DSH / Node / 安装 SDK 运行依赖）
- 深色三页界面：总览（状态、曲名、floor/total、渐变进度、当前按键、实时统计）、设置（按键预设/自定义、指法模式、Precision & 自然手感预设、随机时差/按压时长/和弦展开）、活动日志
- 托盘图标 + 最小化到托盘 + 单实例；**F8** 全局启用/停止，**F10** 全局紧急停止并立即松键；关闭窗口自动保存并松键
- 独立数据目录 `%LOCALAPPDATA%\Cadence`（可用 `CADENCE_DATA` 覆盖）；首次启动 Precision 默认值，不覆盖 DSH 插件自己的 `%USERPROFILE%\.dsh\adofai-cadence\` 配置
- 单文件安装器 `Cadence-Setup-1.1.0.exe`：静默/交互安装、桌面与开始菜单快捷方式（`--arm` 打开即待命）、开始菜单卸载入口、Windows“已安装的应用”注册项；卸载保留用户设置与日志
- 便携版 `Cadence-portable-1.1.0-win-x64.zip`；`--self-test` 自检；`--uninstall`；启动异常写 `error.log`
- 全新 Cadence 图标（多尺寸 `.ico` + 1024px PNG）、深色 DWM 标题栏、DPI 感知、125% 缩放下布局校验
- 固定桌面版设置页按钮文字截断、首次启动数据目录解析、空日志行过滤等细节
- `build.ps1 -Test -Package` 一条命令重建 exe / 安装包 / 便携压缩包并跑自检；README 增加桌面版安装/使用/截图/构建说明

## 1.0.0 — 2026-12-20

首个公开发行版，命名 **Cadence**（`dsh-adofai-cadence`）。

- 从运行中的 ADOFAI 进程读取实时谱面/歌曲时钟，真实键盘输入演奏官方与工坊关卡
- Precision 默认：8 键，ExactTiming，Jitter 0，ChordSpread 0，Hold 10–18ms
- `adofai_live_arm` / `_status` / `_tail` / `_stop` 四个 DSH 工具
- WMI 独立进程宿主，避免 DSH 工具调用结束导致引擎被 Job Object 终止
- 250ms 状态新鲜度 watchdog（修复繁忙桌面上 30ms 误杀全 XPerfect 进度的问题）
- 桌面/命令行启动脚本 `start-live.ps1`（默认自动待命，`-Manual` 用 F8）
- 完整活动日志 + 逐音符 CSV 遥测 + 单元测试
- 实机记录：R (Plum) 729/729，0 死亡，0 检查点，XPerfect 638 / 726

## 0.1.x — 2026-12-19 至 2026-12-20（开发代号 dsh-adofai-live）

- 初始实时后端、WMI 启动修复、CSV 遥测、B-X 尝试（旧配置最好 159/259）
- 增加桌面快捷方式与 `start-live.ps1`
