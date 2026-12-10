# SnapText

[简体中文](README.md) | English

**SnapText** is a lightweight, 100% offline screen-snip OCR clipboard utility for Windows.  
Press **`Ctrl+Alt+Q`** → screen freezes and dims → drag a rectangle over any text on screen → **RapidOCR (PaddleOCR PP-OCRv5)** recognizes the text locally → cleans up spacing artifacts and **copies the result straight to your clipboard**.

Ideal for grabbing **redemption codes, verification codes, URLs, error messages, and mixed Chinese/English text** from non-selectable dialogs, images, videos, remote desktops, or PDFs.

<!-- Place your recorded demo GIF at docs/demo.gif and uncomment the line below -->
<!-- ![SnapText Demo](docs/demo.gif) -->

---

## ✨ Features

- **Snip-to-Copy, Predictable Output**: What you frame is what gets copied—frame just a redemption code to copy just the code, or frame just a URL to copy just the URL. Automatically strips spurious OCR spaces between CJK characters while preserving normal English word spacing.
- **100% Offline & Private**: Powered by [RapidOcrNet](https://github.com/BobLd/RapidOcrNet) and **PP-OCRv5** mobile ONNX models. Zero network calls, no API keys, and screenshots never leave your machine.
- **Tuned for Small UI Fonts & Dark/Light Themes**: Automatically upscales tight single-line crops and pads edges using the sampled perimeter background color, improving accuracy on mixed-case alphanumeric codes (e.g., `1`/`I`, `0`/`O`) and dark-mode UIs.
- **Multi-Monitor & High-DPI Native**: `PerMonitorV2` physical-pixel capture ensures zero coordinate offset across 125%, 150%, or 200% scaling and multi-monitor layouts.
- **Non-Activating Toast Feedback**: Displays a subtle 1.5-second bottom-right toast (`WS_EX_NOACTIVATE`) that never steals keyboard focus from your active input box—snip and press `Ctrl+V` right away.
- **Portable Single-File Executable**: Self-contained single `SnapText.exe` with embedded models and native libraries. No .NET runtime installation required, runs quietly in the system tray, supports launch-at-startup, and hot-reloads config changes on save.

---

## 📦 Download & Quick Start

1. Go to **[Releases](../../releases)** and download the latest `SnapText-v*-win-x64.zip`.
2. Extract and run **`SnapText.exe`**. The SnapText icon will appear in your Windows system tray (models are extracted and warmed up in the background).
3. Press **`Ctrl+Alt+Q`** and drag over any text on screen to copy it!

> [!NOTE]
> **Windows SmartScreen Notice**: Because binaries are not signed with a paid commercial code-signing certificate, Windows SmartScreen may show a *"Windows protected your PC"* prompt on first launch. Click **"More info" → "Run anyway"** to proceed. You can verify the download against `SHA256SUMS.txt` attached to each release, or build from source below.

---

## 🚀 Usage

| Action | Description |
|---|---|
| **`Ctrl+Alt+Q`** (or double-click tray icon) | Freeze the screen and enter selection mode |
| **Left-click drag & release** | Run OCR on the selected region and copy text to clipboard (selections smaller than `4×4` px cancel automatically) |
| **`Esc` or Right-click** | Cancel selection |
| **Right-click tray icon** | Capture text, toggle **Launch at Startup**, **Open Config File**, view version info, or exit |

### Headless CLI Mode (Optional)

`SnapText.exe` also supports headless image OCR for scripts and automated smoke testing:

```powershell
SnapText.exe --ocr "path\to\image.png" --out "result.txt"
```

---

## ⚙️ Configuration

Configuration is stored at `%APPDATA%\SnapText\config.json` (created automatically on first launch and accessible via **"Open Config File..."** in the tray menu). **Saving the file hot-reloads settings immediately without restarting**:

```json
{
  "Hotkey": "Ctrl+Alt+Q",
  "ShowToast": true,
  "ToastDurationMs": 1500
}
```

- **`Hotkey`**: Global shortcut supporting `Ctrl`, `Alt`, `Shift`, `Win` modifiers (e.g. `"Ctrl+Shift+T"`, `"Alt+Q"`) or standalone function keys (`"F9"`, `"PrintScreen"`). Shows a tray warning if another application already claims the shortcut.
- **`ShowToast`**: Show or hide the bottom-right notification toast (`true` / `false`).
- **`ToastDurationMs`**: Toast display duration in milliseconds (`500`–`10000`).

> Embedded ONNX models are unpacked once on first run to `%LOCALAPPDATA%\SnapText\models\<version>\`.

---

## 🛠️ Build & Test from Source

Prerequisites: **Windows 10/11 (x64)** and **[.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)**. Model files are committed directly under `models/`, so builds work offline right after cloning:

```powershell
# 1. Build solution
dotnet build SnapText.sln -c Release

# 2. Run all unit & synthetic-image OCR integration tests
dotnet test SnapText.sln -c Release

# 3. Publish self-contained single-file SnapText.exe into out/
dotnet publish src/SnapText/SnapText.csproj -c Release -r win-x64 -p:PublishSingleFile=true -p:SelfContained=true -o out
```

---

## 📄 License & Credits

- Source code is licensed under the **[MIT License](LICENSE)**.
- Bundled pre-trained OCR models originate from [PaddleOCR](https://github.com/PaddlePaddle/PaddleOCR) (PP-OCRv5, Apache-2.0) via [RapidOCR](https://github.com/RapidAI/RapidOCR) and [RapidOcrNet](https://github.com/BobLd/RapidOcrNet). See **[THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)** and **[models/README.md](models/README.md)** for full attributions and SHA-256 checksums.
