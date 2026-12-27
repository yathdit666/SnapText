# SnapText

[简体中文](README.md) | English

**SnapText** is a lightweight **VLM-powered (Vision-Language Model)** screen-snip OCR clipboard utility for Windows.  
Press **`Ctrl+Alt+Q`** → screen freezes and dims → drag a rectangle over any region → **DeepSeek Official Vision (`deepseek-flash`)** or any OpenAI-compatible multimodal API transcribes the text accurately → **copies the result straight to your clipboard**.

Unlike tiny traditional OCR models that struggle with handwriting or ruled paper, SnapText accurately transcribes **UI dialogs, redemption codes, URLs, handwritten notes, shell commands/code, crossed-out corrections, and 90°/180°/270° rotated photos**.

---

## ✨ Features

- **Context-Aware VLM Recognition**: Pre-configured for **DeepSeek Official Vision (`deepseek-flash`)**, with built-in one-click presets for **Qwen-VL (DashScope), SiliconFlow, Google Gemini, OpenAI (`gpt-4o-mini`), and local Ollama (`qwen2.5vl`)**.
- **Slim & Zero Third-Party Runtime Bloat**: No bundled ONNX runtime or heavy local model weights—pure .NET 9 native portable single-file executable.
- **Graphical VLM Settings & Connection Test**: Right-click the tray icon → **"VLM Settings..."** to choose a provider preset, paste your API Key (or auto-detect `DEEPSEEK_API_KEY` from environment variables), and test connectivity in one click.
- **Smart Image Encoding**: Upscales tight single-line UI crops with adaptive perimeter background padding, while proportionally resizing and compressing large high-res photos for crisp glyph clarity and fast uploads.
- **Multi-Monitor & High-DPI Native**: `PerMonitorV2` physical-pixel capture ensures zero coordinate offset across 125%, 150%, or 200% scaling and multi-monitor layouts.
- **Non-Activating Toast Feedback**: Displays subtle progress and result toasts (`WS_EX_NOACTIVATE`) that never steal focus from your active input box—snip and press `Ctrl+V` right away.

---

## 📦 Quick Start

1. Run **`SnapText.exe`** (it starts quietly in the Windows system tray).
2. Right-click the tray icon → **"VLM Settings..."**:
   - **DeepSeek Official Vision (`deepseek-flash`)** (`https://api.deepseek.com`) is selected by default.
   - Paste your DeepSeek **API Key** (or leave empty if `DEEPSEEK_API_KEY` is set in your environment), optionally click **"Test API"**, and click **"Save"**.
3. Press **`Ctrl+Alt+Q`** and drag over any text or image on screen to copy it!

---

## 🚀 Usage

| Action | Description |
|---|---|
| **`Ctrl+Alt+Q`** (or double-click tray icon) | Freeze the screen and enter selection mode |
| **Left-click drag & release** | Recognize text via VLM and copy to clipboard (selections `< 4×4` px cancel automatically) |
| **`Esc` or Right-click** | Cancel selection |
| **Right-click tray → Change Hotkey** | Press any new key combination directly on the keyboard + `Enter` to save |
| **Right-click tray icon** | Capture text, **Change Hotkey**, open **VLM Settings**, toggle **Launch at Startup**, or exit |

### Headless CLI Mode (Optional)

```powershell
SnapText.exe --ocr "path\to\image.jpg" --out "result.txt"
SnapText.exe --ocr "note.jpg" --api-base "https://api.deepseek.com" --model "deepseek-flash" --api-key "sk-..."
```

---

## 🛠️ Build & Test from Source

Prerequisites: **Windows 10/11 (x64)** and **[.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)**:

```powershell
dotnet build SnapText.sln -c Release
dotnet test SnapText.sln -c Release
dotnet publish src/SnapText/SnapText.csproj -c Release -r win-x64 -p:PublishSingleFile=true -p:SelfContained=true -o out
```

---

## 📄 License

Source code is licensed under the **[MIT License](LICENSE)**. See **[THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)** for details.
