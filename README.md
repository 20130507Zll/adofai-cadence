<p align="center">
  <img src="icon.svg" width="96" alt="Cadence icon">
</p>

<h1 align="center">Cadence · ADOFAI Live Autoplay</h1>

> 两颗星球沿着轨道走，每一步都要踩在拍子上。  
> **Cadence** 是《冰与火之舞》（A Dance of Fire and Ice）的实时自动演奏引擎：它读取**正在运行的游戏**里的当前谱面与歌曲时钟，用**真实键盘输入**把谱打回来。  
> 现在是可独立安装的 Windows 桌面软件，也仍是 DeepSeek Harness 的插件。

<p align="center"><b>Windows 桌面版 v1.1.0</b> · WinForms / .NET Framework 4.x · 无 DSH、无 Node 运行依赖</p>

![Cadence 桌面版总览](docs/desktop-overview.png)

> 2026-12-20 实机：工坊曲 **R（Plum）** 从第 0 层完整通关 **729 / 729**，0 死亡、0 检查点，726 个音符全部命中，**X 完美 638**，X 分数 1355（MAX-97）。桌面版沿用这次验证过的同一套引擎源码。

## 桌面软件（推荐）

**Cadence v1.1.0 桌面版**把原来依赖 DSH + PowerShell 的控制窗口变成了双击即用的原生 Windows 应用：深色三页界面（总览 / 设置 / 活动日志）、托盘图标、全局热键、独立安装器和卸载程序。

### 下载与安装

从本仓库 Releases 下载：

| 文件 | 用途 |
|---|---|
| `Cadence-Setup-1.1.0.exe` | 安装版：双击安装，创建桌面与开始菜单快捷方式，并注册到 Windows“已安装的应用” |
| `Cadence-portable-1.1.0-win-x64.zip` | 便携版：解压后直接运行 `Cadence.exe`，不写注册表 |

- 系统：Windows 10 / 11 x64（使用系统自带的 .NET Framework 4.x，无需另装运行时）。
- 默认安装位置：`%LOCALAPPDATA%\Programs\Cadence`。
- 安装版快捷方式带 `--arm` 参数：**打开即自动待命**，游戏开始后自动跟拍。直接双击 `Cadence.exe` 则只打开窗口，按 **F8** 启用。
- **关于 SmartScreen**：当前构建没有商业代码签名证书，首次运行安装包或 exe 时 SmartScreen 可能提示“Windows 已保护你的电脑”。可点“更多信息 → 仍要运行”。发布页同时提供 `SHA256SUMS.txt` 供核对；介意未签名程序的话，可按下方“从源码构建”自行编译。

![Cadence 设置页](docs/desktop-settings.png)

### 使用

1. 打开《冰与火之舞》，进入想打的关卡，停在可开始状态。
2. 双击桌面快捷方式 **Cadence - ADOFAI Live Autoplay**（自动待命），或直接打开 `Cadence.exe` 后按 **F8** / 点“启用自动演奏”。
3. 在游戏里开始关卡，Cadence 会跟住游戏时钟自动发键。
4. 游戏中按 **F10** 可随时紧急停止并立即松开全部按键；关闭 Cadence 也会松键并保存设置。

| 操作 | 说明 |
|---|---|
| **F8** | 启用 / 停止自动演奏（全局） |
| **F10** | 紧急停止（全局，松开全部按键） |
| 最小化 | 收起到系统托盘；双击托盘图标恢复 |
| 托盘右键 | 打开窗口 / 启用或停止 / 紧急停止 / 退出 |
| 关闭窗口 | 停止演奏、保存设置并退出 |

- 总览页：当前状态、曲名、`floor / total`、渐变进度条、当前按键、按键次数、歌曲速率、当前 Precision 配置。
- 设置页：按键预设（八键 `A S D F / J K L ;`、四键 `D F / J K`、自定义）、左右手按键、指法模式（节奏指法 / 交替 / 循环 / 单键）、精准模式、随机时差、按压时长、和弦展开；“Precision 推荐”和“自然手感”一键填入。保存后下次启用生效；演奏启用期间设置区会锁定，防止中途改参。
- 活动日志页：实时事件、结算与错误；可清空显示或打开日志文件夹。
- 首次启动是源码默认的 **Precision** 配置：8 键、ExactTiming、Jitter 0、ChordSpread 0、Hold 10–18ms。设置独立保存在桌面版自己的数据目录，不会覆盖 DSH 插件的旧设置。

![Cadence 活动日志](docs/desktop-activity.png)

### 数据、更新与卸载

- 数据目录：`%LOCALAPPDATA%\Cadence`（可用环境变量 `CADENCE_DATA` 覆盖）。
  - `settings.xml`：桌面版设置
  - `logs\activity.log`、`logs\*.csv`：活动日志与逐音符遥测
  - `install.log`：安装记录
- 卸载：在 Windows“设置 → 应用 → 已安装的应用”卸载 **Cadence — ADOFAI Live Autoplay**，或使用开始菜单里的“卸载 Cadence”。卸载会移除程序目录、快捷方式和注册表项，**保留** `%LOCALAPPDATA%\Cadence` 里的设置与日志。
- 安装命令（静默，可用于脚本）：
  ```powershell
  .\Cadence-Setup-1.1.0.exe --silent
  ```
- 其他参数：`--arm`（启动后待命）、`--self-test`（无界面自检，写 `self-test.txt`）、`--uninstall`（卸载）。

### 从源码构建桌面版

需要 Windows 自带的 .NET Framework 4.x `csc.exe`；不需要 Visual Studio、dotnet SDK 或网络：

```powershell
cd desktop
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Test -Package
```

产物在 `desktop\dist\`：`Cadence.exe`、`Cadence-Setup-1.1.0.exe`、`Cadence-portable-1.1.0-win-x64.zip`。`-Test` 会运行自检（Precision 默认值、设置 XML 往返、引擎时间轴/精确按住/和弦/Pitch 换算自检、内嵌文档资源）。桌面版直接编译 `engine\upstream-src\` 中验证过的引擎源码，不依赖 DSH 进程，也不需要另外部署 `AdofaiLiveLibrary.dll`。

> 验证范围：v1.1.0 已在本机验证安装器静默安装/卸载、快捷方式、桌面版默认数据目录、启动即待命、F8 启用、F10 紧急停止、设置保存、活动日志、优雅退出；自动演奏算法与 2026-12-20 R 通关记录同源。本次发布未重新跑整曲实打。

## 为什么叫 Cadence

**Cadence** 是音乐里的“终止式 / 韵律”，也是节奏与落点的意思。ADOFAI 的两个星球沿轨道前进，每一步都必须精准落在拍点上——Cadence 做的就是跟着游戏的节奏与时钟走完每一拍，把整首谱稳稳打回来。

## 它能做什么

- **读官方内置关卡**：从运行中游戏的内存里实时读当前谱面（如隐藏关 B-X），不再受“只有工坊 `.adofai` 文件可解析”的限制。
- **实时对轴**：不是按预先算死的绝对时间盲按，而是跟游戏实际的歌曲起始时钟与当前 floor。
- **真实键盘输入**：普通 Windows `SendInput`，只读游戏内存，不改游戏文件，不改存档。
- **Precision 精度配置**：8 键、零随机时差、10–18ms 短按、自适应/交替指法。
- **两种使用形态**：独立桌面软件（推荐普通使用）和 DeepSeek Harness 插件工具（`adofai_live_arm/status/tail/stop`）。
- **可搭配屏幕投屏**：`screen_look` / `screen_watch` 能实时看到判定、连击、失败与通关画面（需要用户自己的屏幕插件，不是本仓库依赖）。
- **完整遥测**：`activity.log` + 逐次演奏 CSV（按键请求延迟、判定统计）。

## 作为 DeepSeek Harness 插件

### 环境

- Windows 10/11 x64，PowerShell 5.1（`powershell.exe`）
- DeepSeek Harness `desktop` profile（0.3.0-rc.4 或更新）
- 《A Dance of Fire and Ice》Windows 版。上游 Auto Player v1.1.0 针对 **build 26397875** 适配；其他版本可能因内存布局变化而失效。
- 游戏需保持**前台**；切窗口/最小化会停止发键
- 仅建议在**单人、自己游玩/研究**时使用；不要用于排行榜或联机

### 安装

1. 从本仓库 Releases 下载 `dsh-adofai-cadence-1.1.0.tgz`（或自行 `pnpm pack`）。
2. 在 DSH 的插件管理/插件市场界面安装这个 `.tgz`，启用 `dsh-adofai-cadence`。
   - 本地调试也可以把本目录 link 进 `desktop` profile。
3. 确认 `adofai_live_arm` / `adofai_live_status` 等工具可用。

> 插件版仍使用 `%USERPROFILE%\.dsh\adofai-cadence\` 保存设置与日志；桌面版使用 `%LOCALAPPDATA%\Cadence\`，两者互不影响。

### 旧版 PowerShell 控制窗口

插件自带的 `start-live.ps1` 仍然保留，适合排查或不想安装桌面软件时使用：

```powershell
# 默认：打开 AutoPlayer 控制窗口，自动启用并等待游戏
powershell -NoProfile -ExecutionPolicy Bypass -File .\start-live.ps1

# 手动模式：只打开窗口，按 F8 启用
powershell -NoProfile -ExecutionPolicy Bypass -File .\start-live.ps1 -Manual
```

该窗口标题为“ADOFAI AUTO PLAYER”，**F8** 开关，**F10** 紧急停止。关闭窗口即退出引擎。桌面版 v1.1.0 已替代它作为日常使用入口。

### 使用流程

1. 打开游戏，进入目标关卡，停在可开始状态。
2. 对 DSH 里的 AI 说“用 Cadence 打 R / 打 B-X”，或调用工具：
   - `adofai_live_arm`：启动引擎并自动待命（`autoEnable` 默认 `true`）
   - `adofai_live_status`：看引擎、游戏、最近/最好成绩
   - `adofai_live_tail`：看事件日志或最近 CSV
   - `adofai_live_stop`：停止并松键
3. 在游戏里开始关卡（按任意键 / 点击开始）。
4. 用 `adofai_live_status` 或屏幕插件观察。结束：`adofai_live_stop` 或 **F10**。

> **如果开始时机错过**：日志出现“错过演奏起点超过 100 毫秒”说明引擎同步前游戏已经开始了。重置到可开始画面；`adofai_live_stop` → `adofai_live_arm` 再开始。  
> **在关卡编辑器里试玩**也可以：点编辑器左下角播放键，等倒计时；引擎在运行中会按实时时钟接手。

## Precision 配置

源码默认值（`engine/upstream-src/AppSettings.cs`，桌面版与插件共用）：

```text
LeftKeys   = A,S,D,F
RightKeys  = J,K,L,SEMICOLON
Mode       = Adaptive       (8 键自适应)
ExactTiming= true
JitterMs   = 0
HoldMinMs  = 10
HoldMaxMs  = 18
ChordSpreadMs = 0
```

**重要**：插件运行数据在 `%USERPROFILE%\.dsh\adofai-cadence\settings.xml`，存在时会覆盖源码默认值；桌面版在 `%LOCALAPPDATA%\Cadence\settings.xml`，首次启动用上表默认值。推荐 R/B-X 使用 Precision 值；想恢复拟人手感可在桌面版设置页点“自然手感”或手动填写：

```xml
<ExactTiming>false</ExactTiming>
<JitterMs>2</JitterMs>
<HoldMinMs>40</HoldMinMs>
<HoldMaxMs>75</HoldMaxMs>
<ChordSpreadMs>0.5</ChordSpreadMs>
```

插件版修改设置后，若引擎已在运行，按 **F8 关 → F8 开** 重新读取并启用；或 `adofai_live_stop` → `adofai_live_arm`。桌面版保存后会在下次启用时生效。

## 实机记录

### R (Plum) — 完整通关

| 项目 | 结果 |
|---|---|
| outcome | **Won** |
| floor | **729 / 729**（`checkpoint=False, startFloor=0`） |
| 死亡 | **0** |
| X 完美 | **638** |
| EarlyPerfect / PerfectMinus / PerfectPlus / LatePerfect | 2 / 44 / 35 / 7 |
| TooEarly / VeryEarly / VeryLate / TooLate | 0 / 0 / 0 / 0 |
| FailMiss / FailOverload | 0 / 0 |
| 音符 | 726（全部命中；另有 3 次 Midspin 处理统计） |
| 按键请求延迟 | avg ≈ 0.079 ms，max ≈ 2.86 ms（SendInput 请求延迟，不是游戏判定误差） |

- 完整遥测：[`docs/run-2026-12-20-r-clear.log`](docs/run-2026-12-20-r-clear.log)
- 通关画面：[`docs/r-729-clear-victory.jpg`](docs/r-729-clear-victory.jpg)

**过程中的关键修复**

1. 最初 R 打到 42 层，全部 XPerfect，却被引擎 30ms 状态新鲜度 watchdog 中止；调到 250ms 后，从检查点 490 通关（0 死亡），随后自动开始整曲并完整通关。
2. `settings.xml` 里残留旧配置（Alternate、Jitter=2、Hold 40–75、Exact=false），只到 570/729；改成 Precision 后取得整曲全连。
3. `adofai_play` 离线助手连不上这次运行的进程，因此 R 实机验证走的是 `dsh-adofai-cadence` 的实时引擎；这推动了新插件独立成项目。

### B-X — 官方隐藏关

更早的版本（上游默认拟人配置）在 B-X 能达到 **159 / 259**（61.5%），`XPerfect 92`。目前没有清关记录，不把它算作已通关。Cadence 的实时读取能力让 B-X 成为可玩目标，Precision 版本还需要继续试/调参。

## 架构

```text
dsh-adofai-cadence/
├─ index.js                     DSH 工具 + 引擎生命周期 + 遥测汇总
├─ lib/telemetry.js             结算/最好成绩/事件/CSV 延迟解析
├─ start-live.ps1               旧版一键启动控制窗口（-Manual 手动 F8）
├─ engine/
│  ├─ AdofaiLiveLibrary.dll     编译出的 Precision 引擎（.NET Framework x64）
│  ├─ run-live.ps1              在 PowerShell 进程内加载 DLL 的宿主脚本
│  └─ upstream-src/             修改后的 C# 源码 + 上游 MIT LICENSE
├─ desktop/                     ★ 独立 Windows 桌面软件
│  ├─ src/                      CadenceWindow.cs / Theme.cs / Program.cs / Installer.cs
│  ├─ assets/                   Cadence.ico / Cadence.png / make_icon.py
│  ├─ build.ps1                 csc 单命令构建、自检、打包
│  └─ dist/                     Cadence.exe / Setup / portable zip
├─ docs/                        实现细节、实机证据与桌面版截图
├─ test/                        node:test（telemetry + host 注册 + 资源检查）
├─ cordis.patch.yml
└─ package.json
```

### 桌面版结构

- `desktop/src/Program.cs`：入口、独立数据目录、单实例、DPI 感知、自检、异常日志。
- `desktop/src/CadenceWindow.cs`：WinForms 主窗口；三页界面、托盘、F8/F10 全局热键、设置读写、日志刷新。
- `desktop/src/Theme.cs`：深色主题自绘控件（圆角卡片、渐变进度条、按钮、开关、状态药丸）。
- `desktop/src/Installer.cs`：同一 exe 的安装/卸载模式（复制程序、解出文档、快捷方式、卸载注册表项）。
- 引擎源码直接编入 `Cadence.exe`（`AppSettings.cs`、`Core.cs`、`GameReader.cs`、`Playback.cs`、`RhythmFingering.cs`）；桌面版额外提供 `Program.DataDirectory` 指向 `%LOCALAPPDATA%\Cadence`。
- 运行时**只读游戏内存**、发真实键盘输入；不注入 DLL、不改游戏文件/存档。

### DSH 插件结构

- DSH host 里 `adofai_live_arm` 通过 WMI `Win32_Process.Create` 启动独立 PowerShell 宿主（普通 `spawn` 会随工具调用结束被 Job Object 清理）。
- 宿主内的引擎从游戏进程读取当前音符/歌曲时钟，按精度调度发真实按键并写活动日志与逐音符 CSV。
- 插件状态目录 `%USERPROFILE%\.dsh\adofai-cadence\`：`settings.xml`、`logs\activity.log`、`logs\*.csv`。
- B-X 相关的排障与架构细节见 [`docs/DETAIL.md`](docs/DETAIL.md)。

## 测试

```powershell
# 1) 桌面版自检
cd desktop
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Test

# 2) DSH 插件单元测试（7 项）
$node = "$env:USERPROFILE\.dsh\dsh-runtimes\dsh-primary-runtime\dependencies\node\bin\node.exe"
& $node --test --test-isolation=none test/telemetry.test.mjs test/host.test.mjs
```

插件测试覆盖真实形状的 `activity.log` 解析、通关行识别、CSV 延迟统计、DSH 宿主注册、资源和 Precision 配置检查。桌面版 `--self-test` 覆盖 Precision 默认值、`AppSettings` XML 往返、精确按住端点、和弦数量、Pitch/Tick 换算、调度事件有序性与内嵌文档资源。引擎 DLL 可在装有 .NET Framework 4.x 的 Windows 上重新编译，命令见 `docs/DETAIL.md`。

## 免责声明 / 使用边界

- 非官方项目，与 7th Beat Games 无关。游戏更新后内存读取可能失效。
- 只做**本机单人自娱/研究**；请遵守游戏与平台规则，不要用于排行榜、联机或任何不公平竞争。
- 按键是真实 Windows 键盘输入，不是游戏内置 autoplay；如果启动器窗口抢了焦点，切回游戏或关闭窗口后重新启用。
- 桌面版安装包与 exe 当前**未进行商业代码签名**，SmartScreen 可能给出未知发布者提示；请从本仓库 Releases 下载并核对 `SHA256SUMS.txt`。
- 本插件基于 MIT 许可的上游 **JunkoLegend/Adofai-Auto-Player v1.1.0** 源码修改；修改点与许可全文见 [`THIRD_PARTY_NOTICES.md`](THIRD_PARTY_NOTICES.md) 与 [`engine/upstream-src/LICENSE`](engine/upstream-src/LICENSE)。

## 许可

MIT。欢迎 issue / PR / fork；请保留上游版权与许可声明。
