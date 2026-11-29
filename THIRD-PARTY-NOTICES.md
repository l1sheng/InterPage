# 第三方组件与授权说明

本文件记录 InterPage 当前使用的第三方库。  
版本以 `InterPage.Library.csproj`、`InterPage.csproj` 和测试工程中的 `PackageReference` 为准。

## 运行时依赖

### Avalonia

- 项目：https://github.com/AvaloniaUI/Avalonia
- 许可证：MIT
- 用途：桌面 UI、XAML、窗口与控件

### CommunityToolkit.Mvvm

- 项目：https://github.com/CommunityToolkit/dotnet
- 许可证：MIT
- 用途：`ObservableObject`、`RelayCommand` 等 MVVM 基础设施

### Microsoft.Extensions.DependencyInjection

- 项目：https://github.com/dotnet/runtime
- 许可证：MIT
- 用途：`ServiceCollection` / `ServiceLocator` 的依赖注入容器

### PdfPig

- 项目：https://github.com/UglyToad/PdfPig
- 许可证：Apache-2.0
- 用途：PDF 文本、页、词/块提取
- 版本：`0.1.16`

### PDFtoImage

- 项目：https://github.com/sungaila/PDFtoImage
- 许可证：MIT
- 用途：把 PDF 页面渲染为图片
- 版本：`4.1.1`
- 说明：选择 4.1.1 是为了兼容 Avalonia 11 使用的 SkiaSharp 2.88.x；5.x 依赖 SkiaSharp 4，会产生版本冲突

### SkiaSharp

- 项目：https://github.com/mono/SkiaSharp
- 许可证：MIT
- 用途：PDF 页面渲染、位图处理
- 版本：`2.88.8`

## 测试依赖

### xUnit

- 项目：https://github.com/xunit/xunit
- 许可证：Apache-2.0
- 用途：单元测试

### NSubstitute

- 项目：https://github.com/nsubstitute/NSubstitute
- 许可证：BSD-3-Clause
- 用途：测试替身/Mock

### Microsoft.NET.Test.Sdk

- 项目：https://github.com/microsoft/vstest
- 许可证：MIT
- 用途：测试运行基础设施

## PDF 阅读器

### PDF.js

- 项目：https://github.com/mozilla/pdf.js
- 许可证：Apache-2.0
- 版本：`pdfjs-dist 4.10.38`
- 用途：PDF 页面渲染、原生文字层、浏览器文字选择
- 资源：`src/InterPage/Assets/pdfjs/`
- 说明：已随项目离线分发，不依赖 CDN 或外网。

### WebView.Avalonia / WebView.Avalonia.Desktop

- 项目：https://github.com/MicroSugarDeveloperOrg/Webviews.Avalonia
- 许可证：MIT
- 版本：`11.0.0.1`
- 用途：在 Avalonia 中承载 WebView2
- 说明：Windows 使用系统 WebView2 Runtime。

### Microsoft Edge WebView2 Runtime

- 项目：https://developer.microsoft.com/microsoft-edge/webview2/
- 用途：Windows 上的 WebView2 运行环境
- 说明：由系统安装，不随项目打包；程序启动前需要本机可用的 WebView2 Runtime。

## 图标库

### Material.Icons.Avalonia / Material.Icons

- 项目：https://github.com/AvaloniaUtils/Material.Icons.Avalonia
- 图标集：https://materialdesignicons.com/
- 许可证：MIT
- 版本：`Material.Icons.Avalonia 2.1.0`（依赖 `Material.Icons 2.1.0`）
- 用途：导航、返回、翻页、缩放、搜索等全部图标
- 说明：图标以 `MaterialIconKind` 枚举和 SVG Path 形式提供，不引入字体图标文件。

### Reicon

- 项目：https://github.com/dqev/reicon
- 许可证：MIT
- 状态：InterPage 当前未使用 Reicon；图标统一使用 Material.Icons.Avalonia。

## 备注

- 完整的 MIT / Apache-2.0 / BSD-3-Clause 文本可从对应项目仓库或许可证链接获取。
- 如果后续新增第三方库、图标集、字体或示例 PDF，应同步更新本文件。
