# 页间 InterPage

> 本地 PDF 学习资料知识库 + 可解释知识图谱 + 句子级双向链接。  
> 当前处于 **M5：搜索 / 统计 / 设置 · 功能收尾**。

![M5 搜索](docs/screenshots/08-m5-search.png)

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

> M2 页面渲染为图片；M3 已在右侧增加句子文本层，并在页面图上高亮选中句子所属的文本块。

### M3：句子锚点与跨文档关联

- [x] `SentenceSplitter` 按中英文终止符号分句
- [x] 句子落库：`sentences` 表保存 block、页码、字符偏移、文本哈希
- [x] 阅读器右侧显示当前页句子列表
- [x] 选中句子后在页面图上高亮对应文本块
- [x] 建立关联：源句子 → 搜索目标句子 → 选择关系 → 保存
- [x] 关系类型：解释 / 前置 / 例子 / 对比 / 引用
- [x] `sentence_links` 表保存跨文档句子链接
- [x] 文档页显示已有关联，点击关联跳转到目标文档/页/句子
- [x] 4 条 M3 测试：分句、关联保存、页码/分页、链接跳转

> 当前“文本层”是“句子列表 + 文本块高亮”，不是浏览器式逐字选择；这是本地 PDF 坐标与文本层对齐后的折中实现。

### M4：知识图谱

- [x] 文档节点
- [x] PDF 书签章节树；无书签时使用页范围作为回退章节
- [x] 章节按层级缩进布局
- [x] 中英文关键词提取（本地规则，无 NLP 依赖）
- [x] 章节边和文档→关键词边
- [x] 共享关键词边：同一关键词出现在多个文档时高亮
- [x] 分层画布布局：文档 / 章节 / 关键词三列
- [x] 点击文档/章节节点跳到对应 PDF 页
- [x] 点击关键词节点带入搜索页
- [x] 图谱页加载状态、空资料库提示、统计信息

> 图谱是“可解释的规则图谱”，不是向量语义图谱；关键词来自词频，不做联网/大模型推断。

### M5：搜索 / 统计 / 设置

- [x] 搜索文档标题、文件名
- [x] 搜索正文句子
- [x] 搜索知识图谱关键词
- [x] 搜索结果按文档/正文/知识点分类
- [x] 点击结果跳到目标文档、页、句子
- [x] 统计页：文档数、页数、句子锚点、关联数、扫描版数、数据库大小
- [x] 设置页：学习文件夹、数据目录、数据库路径、数据库大小、缓存说明
- [x] 帮助页：基本流程和能力边界
- [x] 关于页：版本、技术栈、授权说明
- [x] 页面数量：8 个菜单页 + 句子关联编辑页 = 9 个功能页
- [x] 1 条搜索服务测试

> M5 的搜索是本地 SQLite + 规则关键词检索；不做联网、OCR 或语义向量检索。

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

## 数据设计

```text
documents
  id, title, file_path, file_hash, page_count,
  file_size, last_modified, created_at, last_opened_at, is_scanned

document_pages
  id, document_id, page_number, width, height, text_length, is_scanned

document_blocks
  id, document_id, page_id, page_number, block_order,
  text, x, y, width, height

sentences
  id, document_id, page_number, block_id, block_order,
  sentence_order, text, start_offset, end_offset, text_hash

sentence_links
  id, from_sentence_id, to_sentence_id, relation_type, note,
  is_manual, created_at
```

`SentenceRecord` 同时充当句子锚点：`document_id + page_number + block_id + offsets + text_hash`。  
`text_hash` 使用 SHA-256，后续可用于文本变化后的锚点恢复。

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

当前 14 条测试：

```text
PASS DocumentViewModelTests.OpenLink_ShouldNavigateToTargetPageAndSentence
PASS DocumentViewModelTests.Load_PagesAndPaging_ShouldWork
PASS KeywordExtractorTests.Extract_ShouldReturnFrequentKeywords
PASS KnowledgeGraphServiceTests.Build_ShouldCreateChaptersAndSharedKeywordEdges
PASS LibraryScanServiceTests.Scan_NewPdf_AddsDocumentAndPersistsPagesAndBlocks
PASS LibraryScanServiceTests.Scan_UnchangedPdf_SkipsIt
PASS LinkEditorViewModelTests.SearchAndSave_ShouldCreateManualLink
PASS MainViewModelTests.SetMenuAndContent_ShouldSelectMenuAndClearBackStack
PASS MainViewModelTests.PushContent_ShouldAllowGoBack
PASS SearchServiceTests.Search_ShouldReturnDocumentSentenceAndKeywordResults
PASS SentenceSplitterTests.Split_ShouldKeepPunctuationAndOffsets
PASS SentenceSplitterTests.Split_EmptyOrWhitespace_ShouldReturnNothing
PASS ViewModelBaseTests.SetParameter_ShouldStoreDocument
PASS ViewModelBaseTests.PlaceholderPages_ShouldExposeTitles
passed=14 failed=0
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

图标统一使用开源库 **Material.Icons.Avalonia**（MIT，图标集 Material Design Icons），覆盖导航、返回、翻页、缩放、搜索和空状态。详见 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)。

## 下一步（M6）

- 最终截图与演示数据
- 课程报告
- 源码压缩包检查：排除 bin/obj/.data，控制在 10MB 内
- 最终启动与构建验证

详细规划见项目根目录的 `InterPage-PLAN.md`。
- 文档资料库页面

详细规划见项目根目录的 `InterPage-PLAN.md`。
