# 页间 InterPage · 开发规划

> 项目名：**页间（InterPage）**
>
> 本地 PDF 学习资料库 + 可解释知识图谱 + 句子级双向关联
>
> 版本：v0.2（按当前实现修订）
>
> 修订时间：2026-11-29
>
> 范围：本地运行；PDF-only；不接大模型；不做 OCR；不联网。

---

## 0. 当前实现摘要

项目已从最初的“PDFtoImage 位图 + 自绘文本层”方案，升级为：

```text
WebView2 + 离线 PDF.js
  → PDF.js canvas 渲染
  → 浏览器原生文字层选择
  → 双屏对照
  → 双向关联下划线
  → 可删除关联
```

核心目标没有变化：

```text
扫描本地 PDF 文件夹
  → 在应用内阅读
  → 选择文字
  → 建立跨文档句子关联
  → 查看双向关联
  → 图谱/搜索/统计
```

### v0.1 计划的主要修订

| 项目 | v0.1 计划 | v0.2 当前实现 |
|---|---|---|
| PDF 渲染 | PDFtoImage / PDFium + SkiaSharp | PDF.js + WebView2 |
| 文本选择 | 自绘字符命中区 | PDF.js 原生 textLayer |
| 关联入口 | LinkEditorView 页面 | 右侧候选文件栏 |
| 目标选择 | 搜索目标句子列表 | 双屏目标 PDF 自由选字 |
| 关联标记 | 目标句高亮 | 源/目标文件双向蓝色下划线 |
| 链接删除 | 计划中 | 已实现 |
| LinkEditorView | 独立页面 | 已移除 |
| 数据模型 | anchors + knowledge 表 | 5 张核心表，运行时构建图谱 |
| 当前测试 | 16 条 | 18 条 |

---

## 1. 项目目标

### 1.1 用户目标

- 不把 PDF 内容手动搬进笔记软件
- 在一个应用里管理、阅读、关联 PDF
- 从章节和关键词快速看到资料结构
- 让“文档 A 的这句话”直接关联“文档 B 的那句话”
- 两边都能看到同一条关联

### 1.2 技术目标

- 实践 MVVM、依赖注入、面向接口
- 实践三层导航、ServiceLocator、ViewLocator
- 实践 PDF 解析、文本锚点、SQLite 持久化
- 实践 WebView2 / PDF.js 本地集成
- 产出可演示、可测试、可写报告的完整项目

### 1.3 非目标

- 不做通用 PDF 编辑器
- 不做 Word/PPT 原生查看或转换
- 不做 OCR
- 不做文献引用管理
- 不做账号、云同步、多人协作
- 不接大模型 / Embedding / 联网搜索

---

## 2. 课程要求对照

参考项目 DailyPoetryA：

```text
约 9 个页面
约 78 个 class/record
约 10 个接口
```

当前项目：

```text
9 个 View
76 个 class/record
17 个接口
18 条测试
构建 0 警告
源码约 4.5MB（含 PDF.js）
```

| 要求 | 当前实现 | 判断 |
|---|---|---|
| 页面数不低于参考项目 | 9 个 View + MainWindow/App | 达到 |
| 类型数不低于参考项目 70% | 76 class/record + 17 interface | 达到 |
| 功能自洽 | 本地 PDF 学习流程完整 | 达到 |
| MVVM | 每页 ViewModel | 达到 |
| `SetParameter` | Document / Search | 达到 |
| IXxx 接口 | 17 个 | 达到 |
| ServiceLocator | 集中组装 | 达到 |
| 三层导航 | Root / Menu / Content | 达到 |
| ViewLocator | 命名约定映射 | 达到 |
| 异步 IO | 扫描、解析、数据库、PDF | 达到 |
| 源码包 <10MB | 源码约 4.5MB | 达到 |
| 不含编译结果 | 打包时排除 `bin/obj/.data` | 需在提交时保证 |

### 页面清单

```text
MainWindow
MainView
LibraryView
DocumentView
GraphView
SearchView
StatisticsView
SettingsView
LinkSidebarView
```

`LinkEditorView` 已删除，关联创建统一走 `LinkSidebarView` + 双屏。

---

## 3. 技术方案

### 3.1 技术栈

| 层 | 选型 |
|---|---|
| UI | Avalonia 11.0.10 |
| MVVM | CommunityToolkit.Mvvm |
| DI | Microsoft.Extensions.DependencyInjection |
| PDF 阅读 | PDF.js 4.10.38 |
| WebView | WebView.Avalonia 11.0.0.1 + WebView2 Runtime |
| PDF 文本 | PdfPig 0.1.16 |
| 数据库 | SQLite + Dapper |
| 图标 | Material.Icons.Avalonia 2.1.0 |
| 测试 | xUnit + NSubstitute |

### 3.2 工程结构

```text
InterPage.sln
├── src/
│   ├── InterPage/
│   │   ├── Assets/pdfjs/          # 离线 PDF.js
│   │   ├── Services/              # 导航、文件选择、PDF 静态服务
│   │   ├── Views/                 # XAML + 极薄 code-behind
│   │   ├── Converters/
│   │   ├── ServiceLocator.cs
│   │   ├── ViewLocator.cs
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
└── README.md
```

### 3.3 架构约束

- `InterPage.Library` 不引用 Avalonia
- ViewModel 只依赖接口
- 文件 IO、PDF IO、数据库、UI 反馈通过 Service 注入
- 所有耗时操作异步
- 单元测试不依赖真实 UI、网络和大 PDF
- 导航常量与导航实现分离

---

## 4. PDF.js 阅读器

### 4.1 运行方式

```text
DocumentView
  └── WebView2
        └── http://127.0.0.1:<port>/viewer.html
              ├── PDF.js canvas
              ├── 原生 textLayer
              ├── 选区“建立关联”按钮
              └── JS ↔ .NET 消息桥
```

本地静态服务器只监听 `127.0.0.1`：

```text
/viewer.html
/pdf.min.mjs
/pdf.worker.min.mjs
/cmaps/
/standard_fonts/
/source.pdf
/target.pdf
```

PDF.js 完全离线，不访问 CDN。

### 4.2 阅读功能

- 首次启动自动扫描并打开 `Assets/test-docs` 测试文档
- 自带两个约 1.7KB 的测试 PDF，各 2 页
- 单文件打开
- 上一页 / 下一页
- 75%–250% 缩放
- Ctrl + 滚轮缩放
- 默认按横向宽度铺满
- 缩放过渡动画
- 文件名/路径显示在左上角
- 目录、页内搜索
- PDF.js 原生文字选择、复制
- 单文件和双屏共用同一 PDF.js viewer

### 4.3 为什么改为 PDF.js

原方案自绘文本层在换行、字符边界和选择体验上不如浏览器原生文字层。PDF.js 方案：

- 文字选择更接近浏览器 PDF
- 不需要自己维护每个字符的命中区
- 选区按钮和复制更自然
- 代价是增加 WebView2 运行时依赖

---

## 5. 跨文档关联

### 5.1 创建流程

```text
源 PDF 选中文字
  → 点击“建立关联”
  → 保存源文字锚点
  → 右侧候选文件栏
  → 点击目标文件
  → 左右 50/50 双屏
  → 隐藏源目录栏
  → 在目标 PDF 自由选择文字
  → 点击“完成关联”
  → 保存 target anchor + sentence_link
```

### 5.2 关联方向

数据库保存一条记录：

```text
sentence_links
  from_sentence_id
  to_sentence_id
```

显示层双向查询：

```sql
where from_sentence_id = @id
   or to_sentence_id = @id
```

因此：

```text
A 的句子 ←→ B 的句子
```

打开 A 时 A 句子有下划线；打开 B 时 B 句子也有下划线。

### 5.3 下划线

- PDF.js textLayer 上按句子 quote 查找文本范围
- 使用 `Range.getClientRects()` 按行生成下划线覆盖层
- 跨行句子每行一条下划线
- 不修改 textLayer DOM
- 点击文字或下划线均可打开右侧「本句关联」
- 翻页、缩放后重新应用

### 5.4 查看与删除

点击带下划线的句子：

```text
右侧栏 → 本句关联
  → 入向关联
  → 出向关联
  → 点击跳转另一端
  → 删除按钮
```

保存/删除后：

- 刷新 SQLite
- 刷新下划线
- 通过 `IAlertService` 显示轻量提示

### 5.5 IAlertService

```csharp
IAlertService
  → AlertService
  → AlertRaised 事件
  → MainView Toast
```

业务层只发消息，UI 层负责展示，避免 ViewModel 直接操作控件。

---

## 6. 数据设计

当前实际表：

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
  id, from_sentence_id, to_sentence_id, relation_type,
  note, is_manual, created_at
```

没有单独 `anchors` 表：

- 自动分句直接写入 `sentences`
- 自由选区也作为一条 `sentences` 记录保存
- 链接直接引用 `sentences.id`

### 与 v0.1 的差异

v0.1 计划的 `anchors / knowledge_nodes / knowledge_edges / tags / reading_sessions` 未实现。
当前图谱在运行时根据文档、书签和关键词计算，不持久化节点/边。

---

## 7. 服务接口

当前接口：

```text
IDatabase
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

其中：

- 业务服务 14 个
- 导航服务 3 个
- 全部通过 `ServiceLocator` 注册
- ViewModel 通过构造函数注入

### 导航

```text
IRootNavigationService
IMenuNavigationService
IContentNavigationService
```

返回栈：

```text
MainViewModel.ContentStack
PushContent
GoBack
CanGoBack
```

`GoBackCommand` 的 `CanExecute` 会随 `CurrentContent` 变化同步刷新。

---

## 8. 知识图谱

当前实现：

```text
文档节点
  → PDF 书签章节
  → 无书签时页范围回退
  → 关键词节点
  → 共享关键词边
```

布局：

```text
三列：文档 / 章节 / 关键词
```

点击：

- 文档/章节 → 打开 PDF 对应页
- 关键词 → 搜索页

特点：

- 规则图谱，不是向量语义图谱
- 关键词来自本地词频
- 不依赖大模型
- 不持久化 knowledge_nodes / knowledge_edges

---

## 9. 搜索 / 统计 / 设置

### 搜索

- 文档标题
- 文件名
- 正文句子
- 图谱关键词
- 结果分类与跳转

### 统计

- 文档数
- 页数
- 句子锚点数
- 关联数
- 扫描版数
- 数据库大小

未实现阅读时长统计。

### 设置

- 学习文件夹
- 数据目录
- 数据库路径/大小
- 缓存说明
- 帮助/关于已整合进设置

---

## 10. 里程碑

### M0：技术 spike（完成）

- 建立 solution / 两工程 / 测试工程
- 三层导航、ServiceLocator、ViewModelBase、ViewLocator
- 页面骨架
- PDF 文本/渲染 spike

### M1：PDF 资料库（完成）

- 文件夹选择与记忆
- 递归扫描 PDF
- SHA-256 跳过未变化文件
- PdfPig 提取页/块/文本
- 扫描版检测
- SQLite 持久化
- 资料库列表

### M2：PDF 阅读器（完成，v0.2 已重构）

当前实现：

- PDF.js + WebView2
- 原生文字层
- 目录
- 页内搜索
- 翻页/缩放
- 宽度适配
- 缩放动画

### M3：关联（完成，v0.2 已重构）

当前实现：

- 自由选区
- 右侧候选文件
- 双屏自由选字
- 双向关联下划线
- 查看/跳转/删除
- IAlertService 反馈

### M4：知识图谱（完成）

- 文档/章节/关键词三列
- 共享关键词边
- 点击跳转

### M5：搜索/统计/设置（完成）

- 三类搜索
- 统计
- 设置
- 导航折叠
- 帮助/关于整合

### M6：收尾（进行中）

已完成：

- 构建 0 警告
- 18 条测试
- README
- THIRD-PARTY
- 删除旧 LinkEditor
- IAlertService

待完成：

- 当前版本 UI 截图
- 测试截图
- `InterPage-PLAN.md` 保持同步
- 最终源码清理

> 按当前要求，不自动生成源码压缩包和报告；由项目作者自行完成。

---

## 11. 测试

当前 18 条：

```text
DocumentViewModelTests          4
KeywordExtractorTests          1
KnowledgeGraphServiceTests     1
LibraryScanServiceTests        2
LinkAnnotationBuilderTests     2
LinkSidebarViewModelTests      1
MainViewModelTests             2
SearchServiceTests             1
SentenceSplitterTests          2
ViewModelBaseTests             2
```

重点覆盖：

- 扫描/持久化
- 分页/选择/跳转
- 图谱
- 搜索
- 双向锚点构建
- 关联删除 + IAlertService
- 导航返回命令状态

### 需要手工验证

- WebView2/PDF.js 加载
- PDF.js 原生选择
- 双屏 50/50
- 跨行下划线
- 保存/删除关联
- 返回资料库
- 缩放动画

---

## 12. 已知限制

- Windows + WebView2 Runtime
- 仅支持有文本层的 PDF
- 扫描版不 OCR
- 同一页重复文本只标注第一处
- 没有 anchor quote/prefix/suffix 失效恢复
- 无标签、无阅读时长
- 图谱不可拖拽/缩放
- 无云同步/移动端
- PDF.js 资源约 3.5MB
- WebView2 原生窗口无法用 `RenderTargetBitmap` 截图，需要系统截图

---

## 13. 交付物

按当前项目状态，交付物包括：

```text
InterPage.sln
src/InterPage
src/InterPage.Library
tests/InterPage.UnitTest
tools/TestRunner
README.md
THIRD-PARTY-NOTICES.md
docs/screenshots
```

不包含：

```text
bin/
obj/
.data/
.git/
tools/pdfpig-src/
大体积测试 PDF
```
