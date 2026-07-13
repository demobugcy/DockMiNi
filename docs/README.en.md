# 🖥️ DockMiNi

> A **multi-functional monitoring toolbar** that runs above the Windows taskbar, supporting three modes: Novel Reading, Fund Monitoring, and Video Playback. Designed for "stealth work"!

---

## 🌐 Language Switch

| Language | File |
|----------|------|
| 🇨🇳 Chinese | [README.md](../README.md) |
| 🇬🇧 English | [README.en.md](README.en.md) |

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
