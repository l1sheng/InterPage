# 页间 InterPage

> 本地 PDF 学习资料知识库 + 可解释知识图谱 + 句子级双向链接。  
> 当前处于 **M2：PDF 阅读器**。

![M2 阅读器](docs/screenshots/03-m2-reader.png)

## 当前完成

### M0：工程骨架

- [x] `InterPage.sln`：UI、Library、UnitTest 三工程
- [x] MVVM 基础设施：`ViewModelBase`、`SetParameter`、`MainViewModel` 返回栈
- [x] 三层导航接口与实现：Root / Menu / Content
- [x] 轻量 `ServiceLocator` + Microsoft.Extensions.DependencyInjection
- [x] `ViewLocator` 命名约定映射
- [x] 5 个可切换页面：资料库 / 文档 / 图谱 / 搜索 / 设置
- [x] `--smoke` 自动切换页面并截图
- [x] PDF 技术 spike：中文文本提取 + 页面渲染

### M1：PDF 资料库

- [x] 选择学习文件夹并记住路径
- [x] 递归扫描 `.pdf`，跳过 `bin`、`obj`、`.git`、`.data` 等目录
- [x] SHA-256 文件哈希，未变化文件跳过
- [x] PdfPig 提取页、页宽高、文本行块、文本长度
- [x] 扫描版 PDF 检测（无文本层/无词）
- [x] SQLite + Dapper 持久化 `documents / document_pages / document_blocks`
- [x] 资料库列表：标题、文件名、页数、大小、修改时间、扫描版标记
- [x] 点击文档进入详情页，验证 `SetParameter` 与内容导航
- [x] 扫描进度、失败摘要
- [x] 2 条扫描编排测试 + 原有基础测试

### M2：PDF 阅读器

- [x] `PDFtoImage` 渲染当前页为 PNG，Avalonia `Image` 显示
- [x] 上一页/下一页
- [x] 75%–200% 缩放（渲染固定 144 DPI，显示宽度缩放）
- [x] PDF 书签/目录提取（PdfPig `TryGetBookmarks`）
- [x] 页内搜索：按文本块匹配，结果显示页码和上下文
- [x] 页码指示、加载状态、渲染失败提示
- [x] 阅读器左侧目录/搜索栏，右侧页面画布

> M2 暂未做正文文本层选择；M3 会在页面图上叠加文本层并做句子锚点。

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

中文文字可以正常提取和渲染。Spike 生成的 PDF 内嵌中文字体，约 12MB，仅用于验证，不提交。

## M1 数据设计

```text
documents
  id, title, file_path, file_hash, page_count,
  file_size, last_modified, created_at, last_opened_at, is_scanned

document_pages
  id, document_id, page_number, width, height, text_length, is_scanned

document_blocks
  id, document_id, page_id, page_number, block_order,
  text, x, y, width, height
```

服务分层：

```text
LibraryScanService
  ├── IFileHashService      → Sha256FileHashService
  ├── IPdfDocumentReader    → PdfPigDocumentReader
  └── IDocumentStorage      → SqliteDocumentStorage
```

这是 Repository + Service 的组合：扫描服务只编排，PDF 解析和存储各自可替换、可测试。

## 运行

```powershell
cd InterPage
dotnet restore
dotnet run --project src/InterPage
```

首次打开：

1. 点「选择文件夹」
2. 选一个包含电子版 PDF 的目录
3. 等待扫描完成
4. 点击文档卡片查看元数据

数据目录可用环境变量覆盖：

```powershell
$env:INTERPAGE_DATA_DIR = "$PWD\.data"
dotnet run --project src/InterPage
```

## 自动冒烟

```powershell
$env:INTERPAGE_DATA_DIR = "$PWD\.data"
$env:INTERPAGE_SMOKE_FOLDER = "$PWD\samples\your-pdf-folder"
dotnet run --project src/InterPage --no-build -- --smoke
```

截图输出：`src/InterPage/bin/Debug/net8.0/smoke/`。

## 测试

当前环境的 VSTest 进程访问受限，使用直接 runner：

```powershell
dotnet run --project tools/TestRunner/TestRunner.csproj
```

当前 7 条测试：

```text
PASS DocumentViewModelTests.Load_PagesAndPaging_ShouldWork
PASS LibraryScanServiceTests.Scan_NewPdf_AddsDocumentAndPersistsPagesAndBlocks
PASS LibraryScanServiceTests.Scan_UnchangedPdf_SkipsIt
PASS MainViewModelTests.SetMenuAndContent_ShouldSelectMenuAndClearBackStack
PASS MainViewModelTests.PushContent_ShouldAllowGoBack
PASS ViewModelBaseTests.SetParameter_ShouldStoreDocument
PASS ViewModelBaseTests.PlaceholderPages_ShouldExposeTitles
passed=7 failed=0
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

Reicon 图标库目前尚未接入 InterPage；当前页面使用的是 Unicode 字符。后续接入图标时会补充 Reicon 的 MIT 声明。

## 下一步（M3）

- 页面文本层叠加
- 句子切分与 Anchor
- 选中句子高亮
- 手动建立跨文档句子链接
- 点击链接跳转并高亮

详细规划见项目根目录的 `InterPage-PLAN.md`。
- 文档资料库页面

详细规划见项目根目录的 `InterPage-PLAN.md`。
