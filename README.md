# 页间 InterPage

> **v1.0.0 发布版**
>
> 本地 PDF 学习资料库 + 双向句子关联 + 可解释知识图谱
>
> Windows · .NET 8 · Avalonia 11 · PDF.js / WebView2

InterPage 是一个完全本地运行的 PDF 学习工具。它不要求把 PDF 内容搬进笔记软件，而是直接在原始 PDF 上建立句子级跨文档关联，并把关联结果同步显示在源文件和目标文件中。

---

## 发布信息

| 项目 | 内容 |
|---|---|
| 版本 | `v1.0.0` |
| 发布日期 | 2026-11-29 |
| 运行平台 | Windows 10/11 |
| 运行时 | .NET 8 Desktop Runtime、Microsoft Edge WebView2 Runtime |
| 数据存储 | 本地 SQLite |
| 网络依赖 | 无，PDF.js 资源完全离线 |

### v1.0.0 主要能力

- PDF.js 原生阅读器，浏览器式文字选择
- 单文件阅读、翻页、缩放、目录、页内搜索
- 源文件 + 目标文件左右双屏
- 目标 PDF 中自由选择文字
- 双向关联下划线
- 右侧「本句关联」查看入向/出向链接
- 关联删除
- 轻量 `IAlertService` 成功/失败提示
- 知识图谱、搜索、统计、设置
- 首次启动自动加载两个内置测试 PDF

---

## 截图

### 资料库

![资料库](docs/screenshots/01-library.png)

### PDF.js 阅读器

![阅读器](docs/screenshots/02-reader.png)

### 右侧候选文件与关联面板

![关联面板](docs/screenshots/03-link-sidebar.png)

### 双向关联查看

![双向关联](docs/screenshots/05-existing-links.png)

更多截图：

- [知识图谱](docs/screenshots/06-graph.png)
- [搜索](docs/screenshots/07-search.png)
- [统计](docs/screenshots/08-statistics.png)
- [设置](docs/screenshots/09-settings.png)
- [测试输出](docs/screenshots/10-tests.png)

> 04-split.png 也保留在截图目录中；WebView2 的第二个原生画面在部分系统截屏方案下可能捕获不完整，实际窗口运行以应用为准。

---

## 快速开始

### 环境要求

- Windows 10/11
- .NET 8 SDK（运行源码）
- Microsoft Edge WebView2 Runtime

> 应用启动时会通过 `CoreWebView2Environment.GetAvailableBrowserVersionString()` 检测 WebView2 Runtime。缺少运行时会显示安装提示和下载按钮，不会直接崩溃。
>
> WebView2 Runtime 是系统级组件，本项目的源码包不包含它。

### WebView2 Runtime 下载与安装

#### 推荐：Evergreen Runtime

适合绝大多数 Windows 10/11 电脑：

1. 打开微软官方下载页：

   [Microsoft Edge WebView2 下载页](https://developer.microsoft.com/microsoft-edge/webview2/)

2. 在 **Evergreen Standalone Installer** 区域选择：

   - `x64`（绝大多数电脑）
   - `x86`（32 位系统）

3. 下载并运行：

   ```text
   MicrosoftEdgeWebview2Setup.exe
   ```

4. 安装完成后重新打开 InterPage。

也可以直接使用微软的 Evergreen Bootstrapper：

```text
https://go.microsoft.com/fwlink/p/?LinkId=2124703
```

该安装包体积较小，但安装过程需要联网。

#### 离线安装：Fixed Version

如果目标电脑不能联网：

1. 打开同一个下载页
2. 选择 **Fixed Version**
3. 下载对应架构的压缩包
4. 解压到固定目录
5. 通过环境变量指定运行时目录：

```powershell
$env:WEBVIEW2_BROWSER_EXECUTABLE_FOLDER = "D:\WebView2Runtime"
```

注意：Fixed Version 体积通常超过 100MB，不适合放进课程要求的 10MB 源码压缩包。

#### 检查电脑是否已安装

PowerShell：

```powershell
[Microsoft.Web.WebView2.Core.CoreWebView2Environment]::GetAvailableBrowserVersionString()
```

- 输出版本号：已安装
- 报错或没有输出：未安装

也可以查看注册表：

```text
HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}
```

其中 `pv` 值就是 WebView2 Runtime 版本。

Windows 11 和较新的 Windows 10 通常已经自带 WebView2 Runtime，但不要假设所有电脑都有。

#### .NET 8 Desktop Runtime

如果对方运行的是发布版而不是源码，还需要：

- [.NET 8 Desktop Runtime 下载](https://dotnet.microsoft.com/download/dotnet/8.0)

或者发布为自包含版本：

```powershell
dotnet publish src/InterPage -c Release -r win-x64 --self-contained true
```

自包含版本体积会明显变大。

### 运行源码

```powershell
cd InterPage
dotnet restore
dotnet run --project src/InterPage
```

热重载：

```powershell
dotnet watch --project src/InterPage run
```

### 发布构建

```powershell
dotnet publish src/InterPage -c Release -r win-x64 --self-contained false
```

发布目录需要保留：

```text
Assets/pdfjs/
Assets/test-docs/
app.manifest
```

---

## 首次启动与测试文档

首次启动、或之前保存的学习目录已经失效时，应用会自动使用：

```text
Assets/test-docs
```

并自动扫描。

内置两个测试 PDF：

```text
01-knowledge-graph.pdf     约 1.7 KB，2 页
02-reading-strategies.pdf  约 1.7 KB，2 页
```

两个文档都包含这一句：

```text
This sentence is shared by both demo documents.
```

可以用它演示：

1. 在文档 A 选择文字
2. 点击「建立关联」
3. 右侧选择文档 B
4. 双屏中在文档 B 选择文字
5. 点击「完成关联」
6. 两个文件都出现蓝色下划线
7. 点击下划线查看「本句关联」
8. 从任一端跳转、查看或删除关联

之后可以点击「选择文件夹」切换为自己的学习目录。

---

## 核心功能

### 资料库

- 选择学习文件夹并记忆
- 递归扫描 `.pdf`
- 跳过 `bin`、`obj`、`.git`、`.data` 等目录
- SHA-256 文件哈希，未变化文件跳过
- PdfPig 提取页、页宽高、文本块、句子
- 扫描版 PDF 检测
- SQLite + Dapper 持久化
- 显示标题、文件名、页数、大小、修改时间、扫描版标记

### PDF.js 阅读器

- PDF.js canvas 渲染
- 原生 textLayer 文字选择
- 双击选词、三击选段、`Ctrl+C` 复制
- 上一页 / 下一页
- 75%–250% 缩放
- 缩放过渡动画
- `Ctrl + 滚轮` 缩放
- 默认横向铺满可用宽度
- 文件名和路径显示在左上角
- 目录、页内搜索

### 跨文档关联

- 任意文字选区保存为锚点
- 点击「建立关联」打开右侧候选文件
- 候选文件点击后进入 50/50 双屏
- 双屏时隐藏原文件目录栏
- 目标 PDF 中自由选择文字，不限制目标句子
- 目标选区上方显示「完成关联」
- 关系类型：解释 / 前置 / 例子 / 对比 / 引用
- 源文件和目标文件都显示关联下划线
- 下划线按行绘制，支持换行句子
- 点击下划线句子显示入向/出向关联
- 点击关联项跳转到另一端
- 支持删除关联
- 保存/删除通过 `IAlertService` 显示提示

### 知识图谱

- 文档节点
- PDF 书签章节
- 无书签时页范围回退
- 中英文关键词
- 共享关键词边
- 三列布局：文档 / 章节 / 关键词
- 点击文档/章节跳 PDF 页
- 点击关键词进入搜索

> 图谱基于结构、关键词和词频，不是 AI 语义向量图谱。

### 搜索 / 统计 / 设置

- 搜索文档标题、文件名
- 搜索正文句子
- 搜索图谱关键词
- 结果分类和跳转
- 统计文档数、页数、句子锚点、关联数、扫描版数、数据库大小
- 设置学习文件夹、数据目录、数据库信息
- 帮助、版本、技术栈、授权说明整合进设置页

### 导航与界面

- 侧边栏收起/展开
- 打开文档自动折叠为图标栏
- 返回资料库自动展开
- 导航宽度过渡
- 资料库卡片悬停放大
- 右侧关联栏滑入/淡入
- 全部图标使用 Material.Icons.Avalonia

---

## 技术栈

| 层 | 技术 |
|---|---|
| UI | Avalonia 11.0.10、FluentTheme、Inter |
| MVVM | CommunityToolkit.Mvvm 8.2.2 |
| DI | Microsoft.Extensions.DependencyInjection |
| PDF 阅读 | PDF.js 4.10.38 |
| WebView | WebView.Avalonia 11.0.0.1 + WebView2 |
| PDF 文本 | PdfPig 0.1.16 |
| 数据库 | SQLite + Dapper + Microsoft.Data.Sqlite |
| 图标 | Material.Icons.Avalonia 2.1.0 |
| 测试 | xUnit + NSubstitute |

---

## 项目结构

```text
InterPage/
├── src/
│   ├── InterPage/
│   │   ├── Assets/
│   │   │   ├── pdfjs/                 # 离线 PDF.js
│   │   │   └── test-docs/             # 内置测试 PDF
│   │   ├── Services/                  # 导航、文件选择、PDF 静态服务
│   │   ├── Views/
│   │   │   ├── DocumentView           # 源/目标双 WebView
│   │   │   ├── LinkSidebarView        # 候选文件/关联/删除
│   │   │   └── ...
│   │   ├── Converters/
│   │   ├── ViewLocator.cs
│   │   ├── ServiceLocator.cs
│   │   └── app.manifest
│   └── InterPage.Library/
│       ├── Models/
│       ├── Services/
│       ├── ViewModels/
│       └── Helpers/
├── tests/InterPage.UnitTest/
├── tools/
│   ├── PdfSpike/
│   └── TestRunner/
├── docs/screenshots/
├── InterPage.sln
├── README.md
└── THIRD-PARTY-NOTICES.md
```

---

## 架构说明

```text
View
  → ViewModel
    → IXxx Service
      → Implementation
```

- `InterPage.Library` 不引用 Avalonia
- ViewModel 通过构造函数注入接口
- `ServiceLocator` 使用 `ServiceCollection` 集中注册
- `ViewModelBase.SetParameter` 负责页面参数
- `IContentNavigationService` + `MainViewModel.ContentStack` 管理返回栈
- `ViewLocator` 按命名约定映射 View
- `IAlertService` 负责业务层到 UI 的轻量反馈

主要服务接口：

```text
IDocumentStorage
ISentenceLinkStorage
IPdfDocumentReader
IPdfPageRenderer
IFileHashService
ILibraryScanService
IPreferenceStorage
IFileDialogService
IKnowledgeGraphService
IKeywordExtractor
ISearchService
IStatisticsService
IAlertService
IRootNavigationService
IMenuNavigationService
IContentNavigationService
```

---

## PDF.js 本地运行方式

```text
DocumentView
  ├── WebView（源 PDF）
  └── WebView（目标 PDF，双屏时）
        └── http://127.0.0.1:<port>/viewer.html
              ├── PDF.js canvas
              ├── 原生 textLayer
              ├── 选区“建立关联”按钮
              ├── 下划线覆盖层
              └── JS ↔ .NET 消息桥
```

本地服务器只监听 `127.0.0.1`：

```text
/viewer.html
/pdf.min.mjs
/pdf.worker.min.mjs
/cmaps/
/standard_fonts/
/source.pdf
/target.pdf
```

PDF.js 资源全部随项目分发，不需要 CDN 或外网。

---

## 数据设计

```text
documents
  id, title, file_path, file_hash, page_count,
  file_size, last_modified, created_at, last_opened_at, is_scanned

document_pages
  id, document_id, page_number, width, height,
  text_length, is_scanned

document_blocks
  id, document_id, page_id, page_number, block_order,
  text, x, y, width, height

sentences
  id, document_id, page_number, block_id, block_order,
  sentence_order, text, start_offset, end_offset, text_hash

sentence_links
  id, from_sentence_id, to_sentence_id, relation_type,
  note, is_manual, created_at
```

- 自动分句和自由选区都保存为 `sentences` 记录
- 链接保存为有向记录，但查询和 UI 双向展示
- `text_hash` 使用 SHA-256，为后续锚点恢复预留

---

## 测试

当前环境使用项目内置 TestRunner：

```powershell
dotnet run --project tools/TestRunner/TestRunner.csproj
```

正常环境也可使用：

```powershell
dotnet test InterPage.sln
```

当前 **18 条测试**：

```text
DocumentViewModelTests                    4
KeywordExtractorTests                     1
KnowledgeGraphServiceTests                1
LibraryScanServiceTests                   2
LinkAnnotationBuilderTests                2
LinkSidebarViewModelTests                 1
MainViewModelTests                        2
SearchServiceTests                        1
SentenceSplitterTests                     2
ViewModelBaseTests                        2
```

当前结果：

```text
passed=18 failed=0
```

---

## 已知限制

- 需要 Windows 和 WebView2 Runtime
- 仅支持有文本层的 PDF；扫描版只检测、不 OCR
- 不接大模型，不做语义向量搜索
- 图谱是规则图谱，不支持拖拽/力导向布局
- 没有标签、阅读时长、引用管理
- 同一页出现完全相同文本时，下划线默认标注第一处
- 关联可以删除，但暂不支持编辑关系类型
- PDF.js 页面按需渲染，没有持久化页面缓存
- WebView2 原生表面无法用 Avalonia `RenderTargetBitmap` 完整截图

---

## 第三方声明

PDF.js、WebView、PdfPig、Avalonia、SQLite、Material Icons 等依赖的许可证和用途见：

[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)

---

## 版本记录

### v1.0.0（2026-11-29）

- 完成 PDF.js + WebView2 阅读器迁移
- 原生文字选择
- 源/目标双屏关联
- 双向关联下划线
- 右侧「本句关联」
- 关联删除
- `IAlertService` 轻量提示
- 内置两个小型测试 PDF
- 首次启动自动加载测试文档
- 修复同页跨文档关联跳转后下划线不刷新的竞态
- 18 条单元测试通过

---

## 开发文档

完整里程碑、架构决策和当前实现说明见：

[InterPage-PLAN.md](../InterPage-PLAN.md)
