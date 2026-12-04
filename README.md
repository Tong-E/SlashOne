<img src="logo.png" align="right" width="170" alt="SlashOne logo">

# SlashOne

**中文** | [English](#english)

**一键把 Windows 桌面图标按类型整理到你指定的区域，随时一键回退。**

SlashOne 直接操作 Windows Shell 的原生桌面视图，让桌面上的图标真的移动到位，而不是用一层自制面板盖住桌面。文件的路径、名称、内容始终不变。

<p align="center">
  <img src="demo.gif" width="700" alt="SlashOne 演示：散乱的桌面图标按类型归入四个区域，一键整理，一键回退">
</p>

---

## 目录

- [为什么不用现成的桌面整理工具](#为什么不用现成的桌面整理工具)
- [功能](#功能)
- [安装](#安装)
- [关于开机启动](#关于开机启动)
- [使用](#使用)
- [安全性](#安全性)
- [技术实现](#技术实现)
- [数据存放位置](#数据存放位置)
- [从源码构建](#从源码构建)
- [已知限制](#已知限制)
- [路线图](#路线图)
- [贡献](#贡献)
- [License](#license)

---

## 为什么不用现成的桌面整理工具

主流桌面整理工具的做法是：隐藏原生桌面图标，再自己画一个图标面板。代价是你看到的不再是 Windows 自己的桌面——它是另一层程序，和系统行为、多显示器、DPI 缩放、系统图标的交互都可能出问题。

SlashOne 走另一条路：通过 `IFolderView` 接口直接读写 Shell 桌面视图里图标的坐标。你看到的仍然是原生桌面、原生图标，只是它们被排成了整齐的区域。

因为只改坐标，所以**不移动文件、不删除文件、不改文件名**，一次整理等价于你用鼠标把图标拖到别的位置。

## 功能

**一键整理**
点击「整理桌面」，图标按类型归入对应区域。内置分类：文档、图片、压缩包、快捷方式、文件夹、音视频、其他。回收站、此电脑这类非文件系统对象会被单独识别为一类，不参与按扩展名的分类规则。

**区域自定义**
在「自定义桌面设置」里选择分区方式——三区域、五区域、六区域或经典九宫格——并为每一格指定存放什么类型。也可以为某个区域单独指定扩展名（如 `.psd, .ai`），覆盖默认分类。

**多套布局方案**
不同的桌面用途可以存成不同方案，随时切换、另存、删除。方案互不影响。

**一键回退**
每次整理前会记录所有图标的原始坐标。对结果不满意，点「回退」即可恢复到整理前的布局；整理中途失败时，已移动的图标也会自动复原。

**中英双语**
首次启动可选择界面语言，之后可随时切换。

**托盘常驻**
关闭主窗口时程序收起到通知区域，不会退出。鼠标悬停在托盘图标上即可快速整理或回退。

## 安装

从 [Releases](../../releases) 下载，二选一：

| 方式 | 文件 | 说明 |
|---|---|---|
| 安装版（推荐） | `SlashOne-<version>-win-x64.msi` | 安装到当前用户目录，生成开始菜单快捷方式，支持标准卸载 |
| 便携版 | `SlashOne-<version>-win-x64-portable.exe` | 单个可执行文件，双击即用，不写入安装信息 |

两个版本都是**自包含发布**，已内置 .NET 运行时，**不需要预先安装任何 .NET 组件**。

**系统要求**

- Windows 10 1607 及以上，或 Windows 11
- x64 架构（暂不支持 ARM64 与 32 位系统）

**卸载**

安装版通过「设置 → 应用 → 已安装的应用」卸载，或「控制面板 → 程序和功能」。卸载会一并移除程序文件和开始菜单快捷方式，但**不会删除**你保存在 `%LOCALAPPDATA%\SlashOne` 下的布局方案，如需彻底清理请手动删除该目录。

## 关于开机启动

**安装版会自动设置开机启动。** 安装程序会在当前用户的启动文件夹创建一个快捷方式：

```
%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup\SlashOne.lnk
```

这样做的目的是让整理动作随时可用——SlashOne 平时常驻托盘、不占屏幕，需要时悬停图标即可触发，不必每次手动去找程序。

**如果你不需要开机启动**，删除上面那个快捷方式即可，两种方式任选：

- 按 `Win + R`，输入 `shell:startup` 回车，删掉里面的 `SlashOne` 快捷方式
- 或在任务管理器的「启动应用」中将其禁用

删除快捷方式不会影响程序本身，之后仍可从开始菜单正常启动。

便携版**不会**设置任何开机启动项。

## 使用

**开始前请确认一件事**：桌面右键 →「查看」→ 取消勾选「自动排列图标」。开启了自动排列时，图标位置由系统接管，SlashOne 无法排列，程序会提示你先关闭该项。

1. 启动 SlashOne，选择界面语言。
2. 首次运行会自动生成一套默认布局（六区域）。
3. 需要调整？点「自定义桌面设置」，选择区域数量并指定每格存放的类型。
4. 点「整理桌面」，图标按规则排列。
5. 不满意？点「回退」，恢复到整理前的位置。

整理过程中如果某个图标移动失败，SlashOne 会停下并把已经移动的图标复原，不会留下半途而废的桌面。状态栏会说明原因。

## 安全性

- **不碰文件本体**：只修改图标在桌面视图中的坐标，不移动、不重命名、不删除任何文件。
- **不删除东西**：整理只是重新排列，没有「收进隐藏文件夹」这类行为。
- **完整可回退**：整理前保存全部图标坐标，失败时自动复原。
- **不联网**：程序没有任何网络请求，不上传桌面信息，不包含遥测。
- **配置可见**：所有设置以明文 JSON 存在本地，可随时查看、编辑或备份。

## 技术实现

SlashOne 是 C# / .NET 10 的 WinForms 应用，核心是与 Shell 的 COM 交互：

- 通过 `IShellWindows` 拿到桌面窗口，再经 `IServiceProvider` → `IShellBrowser` → `IShellView` 取得 `IFolderView`
- 用 `IFolderView::Item` / `ItemCount` / `GetItemPosition` / `SelectAndPositionItems` 读写图标坐标
- 用 `SHGetNameFromIDList`（`SIGDN_DESKTOPABSOLUTEPARSING`）取得图标的解析名作为唯一标识，保证整理与回退时能准确对应到同一个对象
- 布局计算按显示器工作区划分区域网格，处理 DPI 缩放与多显示器偏移
- 无第三方依赖，不使用 hook、不注入进程、不需要管理员权限

## 数据存放位置

```
%LOCALAPPDATA%\SlashOne\
├── profiles.json   布局方案（区域配置、扩展名规则、每格排列方式）
└── undo.json       上一次整理前的图标坐标快照，回退后自动清除
```

均为 UTF-8 明文 JSON，可自行备份或迁移。

## 从源码构建

**环境要求**

- Windows 10 1607+ / Windows 11，x64
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- WiX Toolset v5（仅构建 MSI 时需要）

**构建**

```bat
git clone <repository-url>
cd <repository-name>\codes
build.cmd
```

产出位于 `release<version>\`，与 `codes` 同级：

- `build.cmd` —— 生成自包含 MSI 安装包
- `build.cmd portable` —— 生成自包含单文件便携版

版本号只在 `codes\SlashOne.csproj` 的 `<Version>` 中维护，改完会自动输出到对应的 `release<version>` 目录。

**安装 WiX（仅首次）**

```bat
dotnet tool install --global wix --version 5.0.2
```

> 必须锁定 5.x。WiX v7 起要求接受 OSMF 商业授权协议，v5 是最后一个采用纯开源许可的版本。

**日常开发调试**

```bat
codes\Run-SlashOne.cmd
```

以 Debug 配置构建并直接启动，不走自包含发布流程，编译更快。

## 已知限制

- **桌面必须关闭「自动排列图标」**。该选项开启时由系统接管图标位置，任何程序都无法有效排列，SlashOne 会直接提示你先关闭。
- 目前仅支持 x64，ARM64 设备需通过 x64 模拟运行，尚未实测。
- 仅在 Windows 10 / 11 的默认 Shell 桌面视图上验证，第三方 Shell 替代品（如部分国产桌面美化工具）可能改变桌面窗口结构，导致取不到图标。
- 整理基于图标坐标，桌面若在整理期间被其他程序改动，可能需要重新整理。

## 路线图

- [x] 按类型一键排列桌面图标
- [x] 一键回退到整理前布局
- [x] 图形化区域自定义（三 / 五 / 六 / 九宫格）
- [x] 多套布局方案保存与切换
- [x] 多显示器支持
- [ ] 安装时可选是否开机启动
- [ ] ARM64 原生构建

## 贡献

欢迎提 Issue 和 PR。如果你熟悉 Windows Shell 桌面视图相关接口，尤其欢迎帮助完善 `IFolderView` 在不同系统版本、不同桌面环境下的兼容性处理。

提交代码前请确保 `build.cmd` 和 `build.cmd portable` 均能成功执行。

## License

[MIT](LICENSE)

---

# English

[中文](#slashone)

**Tidy your desktop into regions you define, in one click. Undo it with another.**

SlashOne drives the Windows Shell desktop view directly, so the icons on your desktop actually move into place. Nothing is drawn on top of the desktop, and no file is touched.

<p align="center">
  <img src="demo.gif" width="700" alt="SlashOne demo: scattered desktop icons sorted into four regions, tidied in one click and restored in another">
</p>

---

## Contents

- [Why not use an existing organizer](#why-not-use-an-existing-organizer)
- [Features](#features)
- [Installation](#installation)
- [About autostart](#about-autostart)
- [Usage](#usage)
- [Safety](#safety)
- [How it works](#how-it-works)
- [Where your data lives](#where-your-data-lives)
- [Building from source](#building-from-source)
- [Known limitations](#known-limitations)
- [Roadmap](#roadmap)
- [Contributing](#contributing)
- [License](#license-1)

---

## Why not use an existing organizer

Most desktop organizers hide the native icons and draw a panel of their own in place of them. What you see afterwards is not the Windows desktop. It is another program sitting on top, and it tends to drift from system behavior. Multi-monitor setups, DPI scaling, and system icons such as the Recycle Bin all start to misbehave in small ways.

SlashOne takes a different route. It reads and writes the coordinates of icons inside the Shell desktop view through `IFolderView`. The desktop you see is still the native one, with its native icons, only arranged into clean regions.

Because only coordinates change, SlashOne never moves, renames, or deletes a file. Tidying your desktop is equivalent to dragging each icon somewhere with your mouse.

## Features

**One-click tidy**
Press "Tidy desktop" and every icon moves into the region reserved for its type. Built-in categories cover documents, photos, archives, shortcuts, folders, and audio and video, plus a catch-all for everything else. Objects outside the file system, such as the Recycle Bin and This PC, form a category of their own and skip the extension-based rules.

**Custom regions**
Open "Customize layout" and choose a three, five, six, or nine-cell grid, then decide what each cell should hold. A region can also claim specific extensions such as `.psd, .ai`, which override the default classification.

**Multiple profiles**
Keep a separate layout for each way you use your desktop. Switch, duplicate, or delete profiles at any time, and profiles never interfere with one another.

**One-click undo**
SlashOne records every icon position before it rearranges anything. If you dislike the result, press "Restore layout" to put everything back. When tidying fails halfway, the icons already moved are returned automatically.

**Chinese and English UI**
Pick a language on first launch and switch whenever you like.

**Lives in the tray**
Closing the main window sends SlashOne to the notification area instead of quitting. Hover the tray icon to tidy or restore without opening the window.

## Installation

Download from [Releases](../../releases). Pick one:

| Option | File | Notes |
|---|---|---|
| Installer (recommended) | `SlashOne-<version>-win-x64.msi` | Installs per user, adds a Start menu shortcut, uninstalls cleanly |
| Portable | `SlashOne-<version>-win-x64-portable.exe` | Single executable, double-click to run, leaves no install footprint |

Both builds are **self-contained** and bundle the .NET runtime. You do **not** need to install any .NET component beforehand.

**Requirements**

- Windows 10 version 1607 or later, or Windows 11
- x64 (ARM64 and 32-bit systems are not supported yet)

**Uninstalling**

Remove the installer build through Settings → Apps → Installed apps, or Control Panel → Programs and Features. Uninstalling removes the program files and the Start menu shortcut but **keeps** the profiles stored under `%LOCALAPPDATA%\SlashOne`. Delete that folder manually if you want a complete cleanup.

## About autostart

**The installer enables autostart by default.** It places a shortcut in the current user's Startup folder:

```
%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup\SlashOne.lnk
```

The reason is convenience. SlashOne sits in the tray and takes no screen space. A hover on the tray icon is enough to tidy or restore. Starting with Windows means you never go looking for the program.

**If you do not want autostart**, delete that shortcut. Either approach works:

- Press `Win + R`, type `shell:startup`, and delete the `SlashOne` shortcut there
- Or disable it under Startup apps in Task Manager

Removing the shortcut does not affect the program itself. You can still launch SlashOne from the Start menu.

The portable build **never** creates an autostart entry.

## Usage

**Check one thing first.** Right-click the desktop, open View, and clear "Auto arrange icons". While auto arrange is on, Windows owns the icon positions and no program can place them. SlashOne detects this and asks you to turn it off before doing anything.

1. Launch SlashOne and choose a language.
2. A default six-region layout is created on first run.
3. To adjust it, open "Customize layout", pick the number of regions, and assign a type to each cell.
4. Press "Tidy desktop".
5. Not happy with the result? Press "Restore layout" to return every icon to where it was.

If an icon fails to move, SlashOne stops and restores the icons it already moved, so your desktop is never left half rearranged. The status bar explains what went wrong.

## Safety

- **Files are untouched.** Only icon coordinates change. Nothing is moved, renamed, or deleted.
- **Nothing is hidden.** Tidying rearranges icons and never sweeps files into a hidden folder.
- **Fully reversible.** Every position is recorded before a tidy and restored on failure.
- **No network access.** The program makes no requests, uploads nothing about your desktop, and contains no telemetry.
- **Settings you can read.** All configuration is plain JSON on your own disk, ready to inspect, edit, or back up.

## How it works

SlashOne is a C# and .NET 10 WinForms application. The core is COM interop with the Shell:

- It obtains the desktop window through `IShellWindows`, then walks `IServiceProvider` → `IShellBrowser` → `IShellView` to reach `IFolderView`
- Icon coordinates are read and written with `IFolderView::Item`, `ItemCount`, `GetItemPosition`, and `SelectAndPositionItems`
- Each icon is identified by its parsing name from `SHGetNameFromIDList` with `SIGDN_DESKTOPABSOLUTEPARSING`, which keeps tidy and undo pointing at the same object
- Layout math divides each monitor's work area into a region grid and accounts for DPI scaling and multi-monitor offsets
- No third-party dependencies, no hooks, no process injection, no administrator rights

## Where your data lives

```
%LOCALAPPDATA%\SlashOne\
├── profiles.json   layout profiles, region config, extension rules, per-cell arrangement
└── undo.json       icon positions captured before the last tidy, cleared after a restore
```

Both are UTF-8 JSON, safe to back up or move between machines.

## Building from source

**Requirements**

- Windows 10 1607+ or Windows 11, x64
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- WiX Toolset v5 (needed only for the MSI)

**Build**

```bat
git clone <repository-url>
cd <repository-name>\codes
build.cmd
```

Output lands in `release<version>\`, a sibling of `codes`:

- `build.cmd` produces the self-contained MSI
- `build.cmd portable` produces the self-contained single-file executable

The version number lives in one place, the `<Version>` element in `codes\SlashOne.csproj`. Change it there and the output folder follows.

**Install WiX (first time only)**

```bat
dotnet tool install --global wix --version 5.0.2
```

> Pin it to 5.x. WiX v7 requires accepting the OSMF commercial license, and v5 is the last release under a purely open source license.

**Day-to-day development**

```bat
codes\Run-SlashOne.cmd
```

This builds in Debug and launches the app directly, skipping the self-contained publish step.

## Known limitations

- **Auto arrange icons must be off.** While that option is enabled, Windows owns icon positions and no program can place them reliably. SlashOne tells you to turn it off.
- x64 only for now. ARM64 devices fall back to x64 emulation and have not been tested.
- Validated only against the default Shell desktop view on Windows 10 and 11. Third-party Shell replacements, including some desktop beautification tools, may restructure the desktop window and hide the icons from SlashOne.
- Tidying works on coordinates. If another program rearranges the desktop mid-operation, you may need to tidy again.

## Roadmap

- [x] Tidy desktop icons by type in one click
- [x] Restore the previous layout in one click
- [x] Graphical region designer (3, 5, 6, or 9 cells)
- [x] Multiple saved profiles
- [x] Multi-monitor support
- [ ] Optional autostart during installation
- [ ] Native ARM64 build

## Contributing

Issues and pull requests are welcome. If you know your way around the Windows Shell desktop interfaces, help with `IFolderView` compatibility across system versions and desktop environments is especially appreciated.

Please make sure both `build.cmd` and `build.cmd portable` succeed before submitting code.

## License

[MIT](LICENSE)
