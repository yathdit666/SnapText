# SnapText

简体中文 | [English](README.en.md)

**SnapText** 是一个轻量、纯本地离线运行的 Windows 屏幕框选 OCR 复制工具。  
按下快捷键（默认 **`Ctrl+Alt+Q`**）→ 屏幕冻结变暗 → 拖动鼠标框选任意区域的文字 → 使用内置 **RapidOCR（PaddleOCR PP-OCRv5 模型）** 离线识别 → 自动清理多余空格并**直接写入剪贴板**。

非常适合从不可选中文字的弹窗、图片、视频画面、远程桌面或 PDF 截图中快速复制**兑换码、验证码、网址、报错信息与中英文段落**。

<!-- 录制演示动图后放到 docs/demo.gif 即可自动显示 -->
<!-- ![SnapText 演示](docs/demo.gif) -->

---

## ✨ 特性

- **框选即复制，结果可预测**：框哪里就复制哪里——只框住兑换码就只复制兑换码，只框住网址就只复制网址，不做意外的自动截断；自动去除中文字符之间多识别出的空格，并保留英文单词间距。
- **100% 本地离线识别**：基于 [RapidOcrNet](https://github.com/BobLd/RapidOcrNet) 与 **PP-OCRv5** 中英文移动端 ONNX 模型，无需联网、无需 API Key，截图绝不上传。
- **针对小字号与深浅色界面优化**：框选单行小字时自动超分放大并按边缘背景色自适应留白，提升大小写字母与数字混排（如 `1`/`I`、`0`/`O`）及深色模式下的识别准确率。
- **多显示器与高 DPI 原生适配**：开启 `PerMonitorV2` 物理像素级感知，在 125%、150%、200% 缩放及多屏拼接环境下框选位置零偏移。
- **无焦点干扰提示**：复制完成后在右下角弹出 1.5 秒轻量提示（`WS_EX_NOACTIVATE`），不会抢走当前输入框的光标焦点——框完直接按 `Ctrl+V` 即可粘贴。
- **单文件绿色版**：无需安装 .NET 运行时，单个 `SnapText.exe` 内置全部模型与原生依赖，双击即用，常驻系统托盘，支持开机自启与配置文件保存即热生效。

---

## 📦 下载与运行

1. 前往本仓库的 **[Releases](../../releases)** 页面，下载最新版本的 `SnapText-v*-win-x64.zip`。
2. 解压后双击 **`SnapText.exe`**，任务栏右下角系统托盘会出现 SnapText 图标（后台会自动完成模型首次解压与预热）。
3. 按下 **`Ctrl+Alt+Q`** 即可开始框选识字！

> [!NOTE]
> **关于 Windows SmartScreen 提示**：由于开源个人项目未购买商业代码签名证书，首次双击 `SnapText.exe` 时 Windows 可能会提示“Windows 已保护你的电脑”。请点击 **“更多信息” → “仍要运行”** 即可正常启动。你也可以核对 Release 页面附带的 `SHA256SUMS.txt` 校验文件完整性，或直接从源码自行编译。

---

## 🚀 使用方法

| 操作 | 说明 |
|---|---|
| **`Ctrl+Alt+Q`**（或双击托盘图标） | 冻结当前屏幕进入框选模式 |
| **左键拖动松开** | 识别选区内文字并自动复制到剪贴板（选区小于 `4×4` 像素视为误触自动取消） |
| **`Esc` 或鼠标右键** | 取消本次框选 |
| **右键托盘图标** | 手动触发截图识字、勾选/取消**开机自启**、**打开配置文件**、查看版本或退出 |

### 命令行无界面模式（可选）

`SnapText.exe` 同时支持无界面图片识别，便于脚本调用或自动化校验：

```powershell
SnapText.exe --ocr "path\to\image.png" --out "result.txt"
```

---

## ⚙️ 配置文件

配置文件位于 `%APPDATA%\SnapText\config.json`（首次启动自动生成，也可通过托盘菜单 **“打开配置文件...”** 直接打开）。**保存文件后无需重启程序即可自动热生效**：

```json
{
  "Hotkey": "Ctrl+Alt+Q",
  "ShowToast": true,
  "ToastDurationMs": 1500
}
```

- **`Hotkey`**：全局快捷键。支持 `Ctrl`、`Alt`、`Shift`、`Win` 组合（如 `"Ctrl+Shift+T"`、`"Alt+Q"`）或单独功能键（如 `"F9"`、`"PrintScreen"`）。若快捷键已被其他软件占用，托盘会弹出冲突提醒。
- **`ShowToast`**：是否在右下角显示识别结果提示（`true` / `false`）。
- **`ToastDurationMs`**：右下角提示持续时长（毫秒，范围 `500`–`10000`）。

> 首次运行时，内置的 ONNX 模型会自动解压缓存至 `%LOCALAPPDATA%\SnapText\models\<版本号>\`。

---

## 🛠️ 从源码编译与测试

环境要求：**Windows 10/11 (x64)** 与 **[.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)**。仓库已内置 `models/` 模型文件，克隆后可直接离线编译：

```powershell
# 1. 编译解决方案
dotnet build SnapText.sln -c Release

# 2. 运行全部单元测试与合成图像 OCR 集成测试
dotnet test SnapText.sln -c Release

# 3. 打包自包含单文件绿色版 SnapText.exe（输出到 out/ 目录）
dotnet publish src/SnapText/SnapText.csproj -c Release -r win-x64 -p:PublishSingleFile=true -p:SelfContained=true -o out
```

---

## 📄 开源协议与致谢

- 本项目源码基于 **[MIT License](LICENSE)** 开源。
- 内置 OCR 模型来自 [PaddleOCR](https://github.com/PaddlePaddle/PaddleOCR)（PP-OCRv5，Apache-2.0）及 [RapidOCR](https://github.com/RapidAI/RapidOCR) / [RapidOcrNet](https://github.com/BobLd/RapidOcrNet)。完整的第三方组件与模型许可声明见 **[THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)** 与 **[models/README.md](models/README.md)**。
