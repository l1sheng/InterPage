# 页间 InterPage

> 本地 PDF 学习资料库 + 可解释知识图谱 + 自由文字选区关联。  
> 项目状态：**M5 完成；阅读器已切换到 PDF.js + WebView2**。

## 项目简介

InterPage 是一个只在本地运行的 PDF 学习工具，面向有文本层的电子版 PDF：

- 扫描本地学习文件夹，建立 PDF 资料库
- 使用 PDF.js 阅读 PDF，支持目录、翻页、缩放、页内搜索
- 在 PDF 原生文字层上用鼠标选择任意文字
- 把一段文字关联到另一篇文档中的目标内容
- 查看文档、章节、关键词组成的可解释图谱
- 搜索文档、正文和知识点
- 查看资料库统计、管理本地数据位置

不做联网、不做 OCR、不接入大模型。

## 当前功能

### 资料库

- 选择学习文件夹并记忆路径
- 递归扫描 `.pdf`，跳过 `bin`、`obj`、`.git`、`.data` 等目录
- SHA-256 文件哈希，未变化 PDF 跳过
- PdfPig 提取页、页宽高、文本行块、文本长度
- 扫描版 PDF 检测（无文本层/无词）
- SQLite + Dapper 持久化
- 列表显示标题、文件名、页数、大小、修改时间、扫描版标记
- 扫描进度和失败摘要

### PDF 阅读器（PDF.js）

- 文件名和路径显示在页面左上角
- PDF.js 负责页面渲染和原生文字层
- WebView2 承载 PDF.js 页面
- 支持上一页/下一页
- 支持 75%–250% 缩放
- 缩放带平滑过渡动画
- **打开文件或进入分屏时，页面默认按横向可用宽度铺满**
- 支持 Ctrl + 滚轮缩放
- 支持 PDF 原生文字选择、双击选词、三击选段、Ctrl+C 复制
- 选中文字后，页面内显示“建立关联”按钮
- 点击 PDF 空白区域可取消选择
- 不再使用自绘图片 + 自绘字符命中区

### 跨文档关联

- 选中的任意文字可保存为锚点
- 点击“建立关联”后，**右侧栏打开候选文件面板，不新开页面/窗口**
- 点击候选文件后，左侧当前文件 + 右侧目标文件双屏展示
- 双屏时隐藏原文件目录栏，两个文件各占 50% 宽度
- 目标文件不展示句子列表，用户直接在目标 PDF 中自由选择文字
- 目标选区上方显示“完成关联”按钮
- 关系类型在双屏顶部选择
- 关联保存到 `sentence_links`
- 已有关联的句子在 PDF 文字层中显示蓝色下划线
- 源文件和目标文件都会显示下划线
- 点击下划线句子，右侧栏显示该句子的入向/出向关联
- 点击右侧关联项跳到另一端文档、页码、句子
- 右侧关联项可直接删除，删除后 PDF 下划线同步刷新
- 点击关联跳到目标文档、页码、目标句子

### 知识图谱

- 文档节点
- PDF 书签章节树；无书签时使用页范围回退
- 章节按层级缩进
- 中英文关键词提取
- 文档 → 关键词边
- 共享关键词高亮边
- 三列布局：文档 / 章节 / 关键词
- 点击文档/章节节点跳到 PDF 页
- 点击关键词节点带入搜索页

> 图谱是规则图谱，不是向量语义图谱；关键词来自本地词频。

### 搜索 / 统计 / 设置

- 搜索文档标题、文件名
- 搜索正文句子
- 搜索知识图谱关键词
- 搜索结果按文档/正文/知识点分类
- 点击结果跳转到目标文档、页、句子
- 统计：文档数、页数、句子锚点、关联数、扫描版数、数据库大小
- 设置：学习文件夹、数据目录、数据库路径/大小、缓存说明
- 使用帮助、版本、技术栈、授权说明已整合进设置页

### 导航与界面

- 导航栏支持收起/展开
- 打开文档自动折叠为图标栏
- 返回资料库自动展开
- 0.22s `CubicEaseOut` 宽度过渡
- 选中导航图标变蓝并放大
- 所有图标来自 Material.Icons.Avalonia

## 技术栈

| 层 | 技术 |
|---|---|
| UI | Avalonia 11.0.10、FluentTheme、Inter |
| MVVM | CommunityToolkit.Mvvm |
| DI | Microsoft.Extensions.DependencyInjection |
| PDF 阅读器 | PDF.js 4.10.38 + WebView2 |
| WebView 控件 | WebView.Avalonia 11.0.0.1 |
| PDF 文本提取 | PdfPig 0.1.16 |
| PDF 页面渲染 | PDF.js canvas |
| 数据库 | SQLite + Dapper + Microsoft.Data.Sqlite |
| 图标 | Material.Icons.Avalonia 2.1.0（MIT） |
| 测试 | xUnit + NSubstitute |

## 项目结构

```text
InterPage/
├── src/
│   ├── InterPage/
│   │   ├── Assets/pdfjs/          # 离线 PDF.js 资源
│   │   ├── Views/                 # XAML 页面与极薄 code-behind
│   │   │   ├── DocumentView       # PDF.js WebView + 左侧目录 + 右侧关联栏
│   │   │   └── LinkSidebarView    # 候选文件/关系/备注
│   │   ├── Services/              # 文件选择、导航、本地 PDF 静态服务
│   │   ├── Converters/
│   │   ├── ViewLocator.cs
│   │   ├── ServiceLocator.cs
│   │   └── app.manifest           # NativeControlHost/WebView2 需要
│   └── InterPage.Library/
│       ├── Models/
│       ├── Services/
│       ├── ViewModels/
│       └── Helpers/
├── tests/
│   └── InterPage.UnitTest/
├── tools/
│   ├── PdfSpike/
│   └── TestRunner/
├── docs/screenshots/
├── InterPage.sln
└── README.md
```

## PDF.js 运行方式

阅读器由三部分组成：

```text
DocumentView
  └── WebView (WebView2)
        └── http://127.0.0.1:<port>/viewer.html
              ├── PDF.js canvas
              ├── PDF.js textLayer
              └── 选区按钮 / JS bridge
```

本机启动一个只监听 `127.0.0.1` 的随机端口静态服务器：

- `/viewer.html`：阅读器页面
- `/pdf.min.mjs`、`/pdf.worker.min.mjs`：PDF.js 资源
- `/cmaps/`、`/standard_fonts/`：PDF.js 字体资源
- `/document.pdf`：当前打开的 PDF

这样 PDF.js 的 Worker、CMap 和字体都能通过同源 HTTP 加载，不受本地文件 CORS 限制。

### 前置条件

- Windows
- 本机安装 Microsoft Edge WebView2 Runtime
- 项目自带 `Assets/pdfjs`，不需要联网

## 分层说明

- `InterPage.Library` 不引用 Avalonia，负责业务、PDF 文本、SQLite、图谱和 ViewModel
- `InterPage` 负责 Views、导航实现、文件对话框、PDF.js WebView、图标和转换器
- `DocumentView` 负责源/目标双 WebView；`LinkSidebarViewModel` 负责候选文件、关系、备注和保存目标选区
- 所有业务能力通过 `IXxx` 接口注入，`ServiceLocator` 统一注册
- `ViewModelBase.SetParameter` 负责页面参数传递
- `IContentNavigationService` + `MainViewModel.ContentStack` 维护页面返回栈
- `ViewLocator` 按命名约定把 `XxxViewModel` 映射到 `XxxView`

主要服务接口：

```text
IDocumentStorage
IPdfDocumentReader
IPdfPageRenderer
IFileHashService
ILibraryScanService
ISentenceLinkStorage
IKnowledgeGraphService
ISearchService
IStatisticsService
IPreferenceStorage
IFileDialogService
```

## 数据库设计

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

`SentenceRecord` 既用于自动分句，也用于保存用户自由选择产生的文字锚点。  
`text_hash` 使用 SHA-256，为后续文本变化后的锚点恢复预留字段。

## 运行

```powershell
cd InterPage
dotnet restore
dotnet run --project src/InterPage
```

热重载：

```powershell
dotnet watch --project src/InterPage run
```

首次使用：

1. 首次启动会自动扫描并打开项目自带的测试文档文件夹 `Assets/test-docs`
2. 测试文档包含 `01-knowledge-graph.pdf` 和 `02-reading-strategies.pdf`，各 2 页，体积约 1.7KB
3. 点击 PDF 卡片即可阅读
4. 在 PDF 文字层拖动选择
5. 点击选区上方的「建立关联」
6. 选择候选文件，在双屏目标 PDF 中自由选择文字
7. 点击目标选区上方的「完成关联」

之后可点击「选择文件夹」切换到自己的学习目录：

1. 点击「选择文件夹」
2. 选择包含电子版 PDF 的目录
3. 等待扫描
4. 点击 PDF 卡片

数据目录可通过环境变量覆盖：

```powershell
$env:INTERPAGE_DATA_DIR = "$PWD\.data"
dotnet run --project src/InterPage
```

## 测试

当前环境的 VSTest 进程访问受限，项目内提供了直接 runner：

```powershell
dotnet run --project tools/TestRunner/TestRunner.csproj
```

当前 18 条测试：

```text
PASS DocumentViewModelTests.OpenLink_ShouldNavigateToTargetPageAndSentence
PASS DocumentViewModelTests.SelectTextRange_ShouldSupportCharacterAndWordSelection
PASS DocumentViewModelTests.SelectSentenceAt_ShouldSelectSentenceFromPageArea
PASS DocumentViewModelTests.Load_PagesAndPaging_ShouldWork
PASS KeywordExtractorTests.Extract_ShouldReturnFrequentKeywords
PASS KnowledgeGraphServiceTests.Build_ShouldCreateChaptersAndSharedKeywordEdges
PASS LibraryScanServiceTests.Scan_NewPdf_AddsDocumentAndPersistsPagesAndBlocks
PASS LibraryScanServiceTests.Scan_UnchangedPdf_SkipsIt
PASS LinkAnnotationBuilderTests.Build_ShouldIncludeBothEndpointsForBothDocuments
PASS LinkAnnotationBuilderTests.Build_ShouldDeduplicateRepeatedSentence
PASS LinkSidebarViewModelTests.DeleteLink_ShouldDeleteAndRefreshAndNotifyAlert
PASS MainViewModelTests.SetMenuAndContent_ShouldSelectMenuAndClearBackStack
PASS MainViewModelTests.PushContent_ShouldAllowGoBack
PASS SearchServiceTests.Search_ShouldReturnDocumentSentenceAndKeywordResults
PASS SentenceSplitterTests.Split_ShouldKeepPunctuationAndOffsets
PASS SentenceSplitterTests.Split_EmptyOrWhitespace_ShouldReturnNothing
PASS ViewModelBaseTests.SetParameter_ShouldStoreDocument
PASS ViewModelBaseTests.PlaceholderPages_ShouldExposeTitles
passed=18 failed=0
```

正常环境也可使用：

```powershell
dotnet test InterPage.sln
```

## 已知限制

- 需要 Windows WebView2 Runtime
- 仅支持本地 PDF，不联网
- 仅支持有文本层的 PDF；扫描版只检测、不做 OCR
- PDF.js 的文字选择接近浏览器 PDF，但仍受 PDF 本身的文本层质量影响
- 关联为手动单向关系，暂不支持编辑/删除
- 图谱和搜索使用规则/词频，不是语义向量检索
- 页面按需由 PDF.js 渲染，没有持久化页面缓存

## 第三方声明

PDF.js、WebView、PDF 解析、UI、MVVM、DI、图标和测试依赖的授权说明见：

[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)

图标统一使用开源库 **Material.Icons.Avalonia**（MIT，Material Design Icons）。

## 开发记录

详细里程碑、验收标准和技术决策见项目根目录的 [InterPage-PLAN.md](../InterPage-PLAN.md)。
