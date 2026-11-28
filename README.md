# 页间 InterPage

> 本地 PDF 学习资料库 + 可解释知识图谱 + 自由文字选区关联。  
> 项目状态：**M5 完成，核心功能闭环**。

![InterPage 自由文字选择](docs/screenshots/16-inline-sentence-selection.png)

## 项目简介

InterPage 是一个只在本地运行的 PDF 学习工具，面向有文本层的电子版 PDF：

- 扫描本地学习文件夹，建立 PDF 资料库
- 阅读 PDF，支持目录、翻页、缩放、页内搜索
- 在 PDF 页面上直接拖动鼠标，选择任意文字范围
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

### PDF 阅读器

- PDFtoImage 将当前页渲染为 PNG
- 上一页 / 下一页
- 75%–200% 缩放
- **Ctrl + 滚轮缩放**
- PDF 书签目录
- 页内搜索，点击结果跳页
- 页码、加载、失败提示

### 自由文字选择

- 使用 PdfPig `Page.Letters` 的字符级几何信息定位文字
- 在 PDF 页面上按住鼠标左键拖动
- 可选择一个字、一个词、一句话、一整段
- 选区按行绘制底色，不是整页一个大矩形
- “建立关联”按钮紧贴选区上方居中
- 点击页面未选中区域取消选择
- 右侧句子列表已移除，阅读区域更大

### 跨文档关联

- 自由文字选区可保存为锚点
- 搜索目标文档中的句子/文字
- 关系类型：解释 / 前置 / 例子 / 对比 / 引用
- 关联保存到 `sentence_links`
- 文档页左侧显示已有关联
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
| PDF 文本 | PdfPig 0.1.16 |
| PDF 渲染 | PDFtoImage 4.1.1 |
| 图形 | SkiaSharp 2.88.8 |
| 数据库 | SQLite + Dapper + Microsoft.Data.Sqlite |
| 图标 | Material.Icons.Avalonia 2.1.0（MIT） |
| 测试 | xUnit + NSubstitute |

## 项目结构

```text
InterPage/
├── src/
│   ├── InterPage/
│   │   ├── Views/                 # XAML 页面与极薄 code-behind
│   │   ├── Services/              # 文件选择、导航实现
│   │   ├── Converters/            # 图标、位图转换
│   │   ├── ViewLocator.cs
│   │   └── ServiceLocator.cs
│   └── InterPage.Library/
│       ├── Models/                # 文档、页、块、句子、图谱模型
│       ├── Services/              # 扫描、解析、渲染、存储、搜索、图谱
│       ├── ViewModels/            # 页面 ViewModel
│       └── Helpers/               # 分句、关键词、路径
├── tests/
│   └── InterPage.UnitTest/
├── tools/
│   ├── PdfSpike/                  # PDF 技术验证
│   └── TestRunner/                # 当前环境的测试 runner
├── docs/screenshots/
├── InterPage.sln
└── README.md
```

## 分层说明

- `InterPage.Library` 不引用 Avalonia，负责业务、PDF、SQLite、图谱和 ViewModel
- `InterPage` 只负责 Views、导航实现、文件对话框、图标和转换器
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

1. 点击「选择文件夹」
2. 选择包含电子版 PDF 的目录
3. 等待扫描
4. 点击 PDF 卡片
5. 在页面上拖动选择文字
6. 点击上方「建立关联」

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

当前 16 条测试：

```text
PASS DocumentViewModelTests.OpenLink_ShouldNavigateToTargetPageAndSentence
PASS DocumentViewModelTests.SelectTextRange_ShouldSupportCharacterAndWordSelection
PASS DocumentViewModelTests.SelectSentenceAt_ShouldSelectSentenceFromPageArea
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
passed=16 failed=0
```

正常环境也可使用：

```powershell
dotnet test InterPage.sln
```

## 自动冒烟

```powershell
$env:INTERPAGE_DATA_DIR = "$PWD\.data"
$env:INTERPAGE_SMOKE_FOLDER = "$PWD\samples\your-pdf-folder"
dotnet run --project src/InterPage --no-build -- --smoke
```

截图输出到 `src/InterPage/bin/Debug/net8.0/smoke/`。

## 已知限制

- 仅支持本地 PDF，不联网
- 仅支持有文本层的 PDF；扫描版只检测、不做 OCR
- 文本选择依赖 PDF 字符层；旋转页、复杂排版或异常字体的坐标可能有偏差
- 高亮按字符/行绘制，不是 PDF 阅读器原生排版选择
- 关联为手动单向关系，暂不支持编辑/删除
- 图谱和搜索使用规则/词频，不是语义向量检索
- 页面按需渲染，没有持久化页面缓存

## 第三方声明

PDF 解析、渲染、UI、MVVM、DI、图标和测试依赖的授权说明见：

[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)

图标统一使用开源库 **Material.Icons.Avalonia**（MIT，Material Design Icons）。

## 开发记录

详细里程碑、验收标准和技术决策见项目根目录的 [InterPage-PLAN.md](../InterPage-PLAN.md)。
