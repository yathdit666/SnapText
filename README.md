# SnapText

简体中文 | [English](README.en.md)

**SnapText** 是一个极简轻量的 Windows 屏幕框选 **VLM（多模态视觉大模型）识图复制工具**。  
按下快捷键（默认 **`Ctrl+Alt+Q`**）→ 屏幕冻结变暗 → 拖动鼠标框选任意区域 → 通过 **DeepSeek 官方视觉模型（`deepseek-flash`）** 或任意 OpenAI 兼容视觉接口精准识别 → **直接写入剪贴板**。

相比传统轻量本地 OCR，基于 VLM 的 SnapText 不仅能秒识**屏幕小字、兑换码、网址与报错信息**，还能准确识别**手写笔记、代码/Linux 命令行、信纸横线拍照、涂改后补写修正以及 90°/180°/270° 旋转图片**。

---

## ✨ 特性

- **VLM 语义级高精识别**：默认预设 **DeepSeek 官方视觉 (`deepseek-flash`)**，同时内置 **阿里云通义千问 (`qwen-vl-max`)、硅基流动 (`Qwen2.5-VL`)、Google Gemini、OpenAI (`gpt-4o-mini`) 与本地 Ollama (`qwen2.5vl`)** 一键预设，手写连笔、符号（`|`、`:`、`"`）、代码缩进与涂改纠错准确率大幅提升。
- **大幅瘦身、零第三方运行时依赖**：移除笨重的本地 ONNX 推理库与模型文件，纯 .NET 9 原生单文件绿色版，双击即用，常驻系统托盘。
- **可视化设置面板 + 连接测试**：右键托盘图标打开 **“VLM 识别设置...”**，即可切换服务商预设、填写 API Key（也支持自动读取环境变量 `DEEPSEEK_API_KEY`）并一键测试连通性；首次框选若未配 Key 会自动引导填写并紧接着完成本次识别。
- **智能图像编码预处理**：针对单行小字截图自动超分放大并按边缘背景色补边，针对高分辨率大图自动等比缩放与高质量压缩，兼顾精细笔迹清晰度与网络传输速度。
- **多显示器与高 DPI 原生适配**：开启 `PerMonitorV2` 物理像素级感知，在 125%、150%、200% 缩放及多屏拼接环境下框选位置零偏移。
- **无焦点干扰进度与结果提示**：框选松开后右下角即时显示不抢焦点的识别中状态与复制成功提示（`WS_EX_NOACTIVATE`），框完直接按 `Ctrl+V` 即可粘贴。

---

## 📦 快速开始

1. 运行 **`SnapText.exe`**，任务栏右下角系统托盘会出现 SnapText 图标。
2. 右键托盘图标 → 点击 **“VLM 识别设置...”**：
   - 默认已选 **DeepSeek 官方视觉 (`deepseek-flash`)**（`https://api.deepseek.com`）。
   - 粘贴您的 DeepSeek **API Key**（若系统已配置环境变量 `DEEPSEEK_API_KEY`，留空即可自动识别），可点 **“测试连接”** 验证，然后点击 **“保存”**。
3. 按下 **`Ctrl+Alt+Q`** 拖动框选屏幕任意文字或图片即可识别并自动复制到剪贴板！

> [!TIP]
> **关于 DeepSeek 模型选择**：DeepSeek 官方接口请使用支持多模态视觉输入的 **`deepseek-flash`** 模型。SnapText 默认将 `EnableThinking` 设为 `false`（非思考模式），以获得约 1 秒级的极速识字体验；遇到极其复杂的手写或推理场景可在设置中勾选“开启深度思考模式”。

---

## 🚀 使用方法

| 操作 | 说明 |
|---|---|
| **`Ctrl+Alt+Q`**（或双击托盘图标） | 冻结当前屏幕进入框选模式 |
| **左键拖动松开** | 调用 VLM 识别选区内文字并自动复制到剪贴板（选区小于 `4×4` 像素自动取消） |
| **`Esc` 或鼠标右键** | 取消本次框选 |
| **右键托盘 → 修改快捷键** | 打开按键录制小窗，**直接按下键盘组合键 + 回车**即可秒改快捷键（无需手敲键名） |
| **右键托盘图标** | 截图识字、**修改快捷键**、打开 **VLM 识别设置**、勾选/取消**开机自启**、查看版本或退出 |

### 命令行无界面模式（可选）

`SnapText.exe` 支持无界面图片识别，便于脚本批处理或自动化测试：

```powershell
SnapText.exe --ocr "path\to\image.jpg" --out "result.txt"
# 也可通过命令行临时指定接口或密钥：
SnapText.exe --ocr "note.jpg" --api-base "https://api.deepseek.com" --model "deepseek-flash" --api-key "sk-..."
```

---

## ⚙️ 配置文件

配置文件位于 `%APPDATA%\SnapText\config.json`（可通过托盘菜单可视化设置面板修改，或手动编辑并保存即热生效）：

```json
{
  "Hotkey": "Ctrl+Alt+Q",
  "ShowToast": true,
  "ToastDurationMs": 1500,
  "ApiBaseUrl": "https://api.deepseek.com",
  "ApiKey": "sk-...",
  "Model": "deepseek-flash",
  "EnableThinking": false,
  "ImageDetail": "high",
  "TimeoutSeconds": 45,
  "CustomPrompt": ""
}
```

---

## 🛠️ 从源码编译与测试

环境要求：**Windows 10/11 (x64)** 与 **[.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)**：

```powershell
# 1. 编译解决方案
dotnet build SnapText.sln -c Release

# 2. 运行全部单元测试与 VLM 协议集成测试
dotnet test SnapText.sln -c Release

# 3. 打包自包含单文件绿色版 SnapText.exe（输出到 out/ 目录）
dotnet publish src/SnapText/SnapText.csproj -c Release -r win-x64 -p:PublishSingleFile=true -p:SelfContained=true -o out
```

---

## 📄 开源协议

本项目源码基于 **[MIT License](LICENSE)** 开源。第三方声明详见 **[THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)**。
