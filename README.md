# 页间 InterPage

> 本地 PDF 学习资料知识库 + 可解释知识图谱 + 句子级双向链接。  
> 当前处于 **M0：技术验证与工程骨架**。

## 当前完成（M0）

- [x] `InterPage.sln`：UI、Library、UnitTest 三工程
- [x] MVVM 基础设施：`ViewModelBase`、`SetParameter`、`MainViewModel` 返回栈
- [x] 三层导航接口与实现：Root / Menu / Content
- [x] 轻量 `ServiceLocator` + Microsoft.Extensions.DependencyInjection
- [x] `ViewLocator` 命名约定映射
- [x] 5 个可切换占位页：资料库 / 文档 / 图谱 / 搜索 / 设置
- [x] `--smoke` 自动切换 5 页并截图
- [x] 4 条基础单元测试
- [x] PDF 技术 spike：中文文本提取 + 页面渲染

## PDF 技术验证结果

选择：

- 文本提取：`PdfPig 0.1.16`
- 页面渲染：`PDFtoImage 4.1.1`
- 图形栈：`SkiaSharp 2.88.8`

原因：

- Avalonia 11.0.10 依赖 `SkiaSharp 2.88.7`；
- `PDFtoImage 5.4.0` 要求 `SkiaSharp 4.150.1`，会与 Avalonia 冲突；
- `PDFtoImage 4.1.1` 使用 `SkiaSharp 2.88.8`，与 Avalonia 兼容。

Spike 结果：

```text
pages: 1
page 1: textLength=53, words=10
first=[页间 InterPagePDF 文本提取与页面渲染验证This is a local PDF spike.]
render: page-1.png (2479x3508)
```

说明中文可以正常提取和渲染。Spike 生成的 PDF 内嵌了中文字体，文件约 12MB，仅用于验证，不提交。

## 运行

```powershell
cd InterPage
dotnet restore
dotnet run --project src/InterPage
```

自动冒烟：

```powershell
dotnet run --project src/InterPage --no-build -- --smoke
```

截图输出：`src/InterPage/bin/Debug/net8.0/smoke/`

## 测试

当前环境的 VSTest 进程访问受限，使用直接 runner：

```powershell
dotnet run --project tools/TestRunner/TestRunner.csproj
```

结果：

```text
PASS MainViewModelTests.SetMenuAndContent_ShouldSelectMenuAndClearBackStack
PASS MainViewModelTests.PushContent_ShouldAllowGoBack
PASS ViewModelBaseTests.SetParameter_ShouldStoreDocumentPath
PASS ViewModelBaseTests.PlaceholderPages_ShouldExposeTitles
passed=4 failed=0
```

在正常环境可运行 `dotnet test InterPage.sln`。

## PDF spike

```powershell
dotnet run --project tools/PdfSpike/PdfSpike.csproj
```

输出到 `tools/PdfSpike/bin/Debug/net8.0/spike-out/`。

## 第三方声明

PDF 解析、渲染、UI、MVVM、DI 和测试依赖的授权说明见：

[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)

Reicon 图标库目前尚未接入 InterPage；M0 占位页使用的是 Unicode 字符。后续接入图标时会补充 Reicon 的 MIT 声明。

## 下一步（M1）

- 文件夹扫描
- 文档元数据/文档列表
- PDF 页/块/句子提取
- 扫描版检测
- 文档资料库页面

详细规划见项目根目录的 `InterPage-PLAN.md`。
