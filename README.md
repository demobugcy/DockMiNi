# 🖥️ DockMiNi

> 一款运行在 Windows 任务栏上方的 **多功能监控工具条**，支持小说阅读、基金监控、视频播放三大模式，专为"摸鱼"设计！

---

## 📌 目录

- [功能特性](#-功能特性)
- [快速开始](#-快速开始)
- [使用说明](#-使用说明)
- [快捷键](#-快捷键)
- [技术栈](#-技术栈)
- [截图](#-截图)
- [许可证](#-许可证)

---

## ✨ 功能特性

### 📖 小说模式
- 📚 读取本地 txt 文件，支持多行显示（1/2/3/5/8行）
- 🖱️ 鼠标滚轮滚动翻页，流畅阅读体验
- 📝 自动记住阅读进度，下次打开继续阅读
- 📂 小说书架功能，快速切换书籍

### 💰 基金模式
- 📈 实时查询基金估值数据，表格形式展示
- 📊 自定义份额输入，自动计算预估收益
- 🔄 支持手动刷新和定时刷新（30秒-10分钟）
- 🟢🔴 涨跌颜色区分，一目了然

### 🎬 视频模式
- 🎥 内置视频播放器，支持多种格式
- ⏯️ 播放/暂停控制，进度条拖动
- 🔊 音量调节，声音开关
- 🔁 无限循环播放

### 🔧 窗口功能
- 🌊 无边框透明悬浮窗，完美融入任务栏
- ✨ 鼠标穿透技术，不影响任务栏操作
- 🖱️ 拖拽定位并锁定，自由摆放
- 🎨 自定义透明度、字体大小、颜色
- ⌨️ 老板键 **Ctrl+Alt+H** 一键隐藏

---

## 🚀 快速开始

### 下载安装

1. 前往 [Releases](https://github.com/demobugcy/DockMiNi/releases) 页面
2. 下载最新版本的 `DockMini-vx.x.x.zip`
3. 解压到任意目录
4. 运行 `DockMini.exe`

### 从源码构建

```bash
# 克隆仓库
git clone https://github.com/demobugcy/DockMiNi.git

# 进入项目目录
cd DockMiNi

# 编译
dotnet build -c Release

# 运行
dotnet run -c Release
```

---

## 📖 使用说明

### 切换模式
- 右键托盘图标 → **显示模式** → 选择小说/基金/视频模式
- 使用快捷键 **Ctrl+Alt+1/2/3** 快速切换

### 小说模式
- 设置小说文件夹后，右键托盘 → **📖 小说书架** 选择书籍
- 使用鼠标滚轮或 **Ctrl+Alt+←/→** 翻页

### 基金模式
- 在输入框中输入基金代码，点击"添加"
- 在份额列输入持有的基金份额
- 点击"刷新"获取最新数据

### 视频模式
- 设置视频文件夹后，右键托盘 → **🎬 视频播放列表** 选择视频
- 视频播放时自动显示控制栏（进度条、音量、播放/暂停）

### 窗口设置
- 右键托盘 → **🔓 解锁拖拽** 可拖动窗口位置
- 右键托盘 → **🔒 锁定位置** 固定窗口位置
- 右键托盘 → **文字设置** 调整字体大小、颜色
- 右键托盘 → **窗口尺寸** 调整窗口大小
- 右键托盘 → **隐身设置** 调整透明度、自动隐藏

---

## ⌨️ 快捷键

| 快捷键 | 功能 |
|--------|------|
| `Ctrl+Alt+H` | 显示/隐藏窗口（老板键） |
| `Ctrl+Alt+L` | 锁定/解锁窗口位置 |
| `Ctrl+Alt+←` | 上一行/上一页（小说模式） |
| `Ctrl+Alt+→` | 下一行/下一页（小说模式） |
| `Ctrl+Alt+1` | 切换到小说模式 |
| `Ctrl+Alt+2` | 切换到基金模式 |
| `Ctrl+Alt+3` | 切换到视频模式 |

---

## 🛠️ 技术栈

- **语言**: C# .NET 8.0
- **框架**: WPF (Windows Presentation Foundation)
- **API**: Win32 API（窗口定位、透明度、鼠标穿透）
- **UI**: Hardcodet.NotifyIcon.Wpf（系统托盘图标）
- **数据**: JSON（配置文件、阅读进度）
- **基金 API**: `fundgz.1234567.com.cn`

---

## 📷 截图

> 截图待补充...

---

## 📄 许可证

[MIT License](LICENSE)

---

---

# 🖥️ DockMiNi (English)

> A **multi-functional monitoring toolbar** that runs above the Windows taskbar, supporting three modes: Novel Reading, Fund Monitoring, and Video Playback. Designed for "stealth work"!

---

## 📌 Table of Contents

- [Features](#-features)
- [Quick Start](#-quick-start)
- [Usage](#-usage)
- [Keyboard Shortcuts](#-keyboard-shortcuts)
- [Tech Stack](#-tech-stack)
- [Screenshots](#-screenshots)
- [License](#-license)

---

## ✨ Features

### 📖 Novel Mode
- 📚 Read local txt files, supports multi-line display (1/2/3/5/8 lines)
- 🖱️ Mouse wheel scrolling for page navigation
- 📝 Auto-save reading progress
- 📂 Novel bookshelf for quick book switching

### 💰 Fund Mode
- 📈 Real-time fund valuation data with table display
- 📊 Custom share input with auto-calculated estimated profit
- 🔄 Manual refresh and scheduled refresh (30s-10min)
- 🟢🔴 Color-coded rise/fall indicators

### 🎬 Video Mode
- 🎥 Built-in video player supporting multiple formats
- ⏯️ Play/pause control with progress bar
- 🔊 Volume adjustment and mute control
- 🔁 Infinite loop playback

### 🔧 Window Features
- 🌊 Borderless transparent floating window
- ✨ Mouse-through technology (click through to taskbar)
- 🖱️ Drag positioning with lock
- 🎨 Customizable opacity, font size, color
- ⌨️ Boss key **Ctrl+Alt+H** for instant hide

---

## 🚀 Quick Start

### Download & Install

1. Go to the [Releases](https://github.com/demobugcy/DockMiNi/releases) page
2. Download the latest `DockMini-vx.x.x.zip`
3. Extract to any directory
4. Run `DockMini.exe`

### Build from Source

```bash
# Clone repository
git clone https://github.com/demobugcy/DockMiNi.git

# Enter project directory
cd DockMiNi

# Build
dotnet build -c Release

# Run
dotnet run -c Release
```

---

## 📖 Usage

### Switch Modes
- Right-click tray icon → **Display Mode** → Select Novel/Fund/Video
- Use **Ctrl+Alt+1/2/3** for quick switching

### Novel Mode
- Set novel folder, then right-click tray → **📖 Novel Bookshelf** to select book
- Use mouse wheel or **Ctrl+Alt+←/→** to navigate

### Fund Mode
- Enter fund code in the input box, click "Add"
- Enter share amount in the share column
- Click "Refresh" for latest data

### Video Mode
- Set video folder, then right-click tray → **🎬 Video Playlist** to select video
- Control bar (progress, volume, play/pause) appears during playback

### Window Settings
- Right-click tray → **🔓 Unlock Drag** to move window
- Right-click tray → **🔒 Lock Position** to fix window
- Right-click tray → **Text Settings** to adjust font size, color
- Right-click tray → **Window Size** to adjust dimensions
- Right-click tray → **Stealth Settings** to adjust opacity, auto-hide

---

## ⌨️ Keyboard Shortcuts

| Shortcut | Function |
|----------|----------|
| `Ctrl+Alt+H` | Show/Hide window (Boss Key) |
| `Ctrl+Alt+L` | Lock/Unlock window position |
| `Ctrl+Alt+←` | Previous line/page (Novel Mode) |
| `Ctrl+Alt+→` | Next line/page (Novel Mode) |
| `Ctrl+Alt+1` | Switch to Novel Mode |
| `Ctrl+Alt+2` | Switch to Fund Mode |
| `Ctrl+Alt+3` | Switch to Video Mode |

---

## 🛠️ Tech Stack

- **Language**: C# .NET 8.0
- **Framework**: WPF (Windows Presentation Foundation)
- **API**: Win32 API (window positioning, transparency, mouse-through)
- **UI**: Hardcodet.NotifyIcon.Wpf (system tray icon)
- **Data**: JSON (configuration, reading progress)
- **Fund API**: `fundgz.1234567.com.cn`

---

## 📷 Screenshots

> Screenshots coming soon...

---

## 📄 License

[MIT License](LICENSE)

---

Made with ❤️ for stealth workers everywhere! 🕶️
