from pathlib import Path

from docx import Document
from docx.enum.section import WD_SECTION
from docx.enum.table import WD_CELL_VERTICAL_ALIGNMENT, WD_TABLE_ALIGNMENT
from docx.enum.text import WD_ALIGN_PARAGRAPH, WD_BREAK
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Cm, Pt, RGBColor

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT.parent / "期末项目报告-页间InterPage.docx"
SHOTS = ROOT / "docs" / "screenshots"

BODY_FONT = "宋体"
HEAD_FONT = "黑体"
ACCENT = RGBColor(0x2F, 0x5F, 0x9F)
MUTED = RGBColor(0x66, 0x66, 0x66)

doc = Document()

# ---------- page setup ----------
section = doc.sections[0]
section.page_width = Cm(21)
section.page_height = Cm(29.7)
section.top_margin = Cm(2.4)
section.bottom_margin = Cm(2.2)
section.left_margin = Cm(2.6)
section.right_margin = Cm(2.4)
section.header_distance = Cm(1.1)
section.footer_distance = Cm(1.1)
section.different_first_page_header_footer = True

# ---------- styles ----------
normal = doc.styles["Normal"]
normal.font.name = "宋体"
normal.font.size = Pt(10.5)
normal._element.rPr.rFonts.set(qn("w:eastAsia"), BODY_FONT)
normal.paragraph_format.line_spacing = 1.45
normal.paragraph_format.space_after = Pt(4)

for style_name, size, color in [
    ("Heading 1", 16, ACCENT),
    ("Heading 2", 13, RGBColor(0x22, 0x22, 0x22)),
    ("Heading 3", 11.5, RGBColor(0x22, 0x22, 0x22)),
]:
    style = doc.styles[style_name]
    style.font.name = HEAD_FONT
    style.font.size = Pt(size)
    style.font.bold = True
    style.font.color.rgb = color
    style._element.rPr.rFonts.set(qn("w:eastAsia"), HEAD_FONT)
    style.paragraph_format.space_before = Pt(14 if style_name == "Heading 1" else 10)
    style.paragraph_format.space_after = Pt(6)

# ---------- helpers ----------
def set_cell_bg(cell, color):
    tc_pr = cell._tc.get_or_add_tcPr()
    shd = OxmlElement("w:shd")
    shd.set(qn("w:fill"), color)
    tc_pr.append(shd)


def set_cell_text(cell, text, bold=False, size=9, color=None):
    cell.text = ""
    p = cell.paragraphs[0]
    p.paragraph_format.space_after = Pt(0)
    p.paragraph_format.line_spacing = 1.1
    run = p.add_run(str(text))
    run.bold = bold
    run.font.name = BODY_FONT
    run._element.rPr.rFonts.set(qn("w:eastAsia"), BODY_FONT)
    run.font.size = Pt(size)
    if color:
        run.font.color.rgb = color
    cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER


def table(headers, rows, widths=None, font_size=9):
    t = doc.add_table(rows=1, cols=len(headers))
    t.alignment = WD_TABLE_ALIGNMENT.CENTER
    t.style = "Table Grid"
    hdr = t.rows[0]
    tr_pr = hdr._tr.get_or_add_trPr()
    tbl_header = OxmlElement("w:tblHeader")
    tbl_header.set(qn("w:val"), "true")
    tr_pr.append(tbl_header)
    for index, header in enumerate(headers):
        set_cell_text(hdr.cells[index], header, bold=True, size=font_size,
                      color=RGBColor(0xFF, 0xFF, 0xFF))
        set_cell_bg(hdr.cells[index], "2F5F9F")
    for row in rows:
        cells = t.add_row().cells
        for index, value in enumerate(row):
            set_cell_text(cells[index], value, size=font_size)
    if widths:
        for row in t.rows:
            for index, width in enumerate(widths):
                row.cells[index].width = Cm(width)
    doc.add_paragraph().paragraph_format.space_after = Pt(2)
    return t


def para(text, indent=True, size=10.5, color=None, align=None, bold=False, space_after=4):
    p = doc.add_paragraph()
    p.paragraph_format.line_spacing = 1.45
    p.paragraph_format.space_after = Pt(space_after)
    if indent:
        p.paragraph_format.first_line_indent = Pt(21)
    if align is not None:
        p.alignment = align
    run = p.add_run(text)
    run.font.name = BODY_FONT
    run._element.rPr.rFonts.set(qn("w:eastAsia"), BODY_FONT)
    run.font.size = Pt(size)
    run.bold = bold
    if color:
        run.font.color.rgb = color
    return p


def bullet(text):
    p = doc.add_paragraph(style="List Bullet")
    p.paragraph_format.space_after = Pt(2)
    p.paragraph_format.line_spacing = 1.35
    run = p.add_run(text)
    run.font.name = BODY_FONT
    run._element.rPr.rFonts.set(qn("w:eastAsia"), BODY_FONT)
    run.font.size = Pt(10.5)


def code(text):
    p = doc.add_paragraph()
    p.paragraph_format.left_indent = Cm(0.8)
    p.paragraph_format.space_before = Pt(2)
    p.paragraph_format.space_after = Pt(6)
    run = p.add_run(text)
    run.font.name = "Consolas"
    run._element.rPr.rFonts.set(qn("w:eastAsia"), "宋体")
    run.font.size = Pt(9)
    pPr = p._p.get_or_add_pPr()
    shd = OxmlElement("w:shd")
    shd.set(qn("w:fill"), "F3F5F8")
    pPr.append(shd)


def caption(text):
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.space_after = Pt(8)
    run = p.add_run(text)
    run.font.name = BODY_FONT
    run._element.rPr.rFonts.set(qn("w:eastAsia"), BODY_FONT)
    run.font.size = Pt(9)
    run.font.color.rgb = MUTED


def image(name, width=15.2):
    path = SHOTS / name
    if not path.exists():
        return
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.space_before = Pt(4)
    p.paragraph_format.space_after = Pt(2)
    p.add_run().add_picture(str(path), width=Cm(width))


def page_break():
    doc.add_page_break()


def add_page_number(paragraph):
    run = paragraph.add_run()
    fld_begin = OxmlElement("w:fldChar")
    fld_begin.set(qn("w:fldCharType"), "begin")
    instr = OxmlElement("w:instrText")
    instr.set(qn("xml:space"), "preserve")
    instr.text = " PAGE "
    fld_sep = OxmlElement("w:fldChar")
    fld_sep.set(qn("w:fldCharType"), "separate")
    fld_end = OxmlElement("w:fldChar")
    fld_end.set(qn("w:fldCharType"), "end")
    run._r.append(fld_begin)
    run._r.append(instr)
    run._r.append(fld_sep)
    run._r.append(fld_end)
    run.font.name = BODY_FONT
    run.font.size = Pt(9)


# ---------- header/footer ----------
header = section.header.paragraphs[0]
header.alignment = WD_ALIGN_PARAGRAPH.CENTER
run = header.add_run("全栈开发技术期末项目报告  ·  页间 InterPage")
run.font.name = BODY_FONT
run._element.rPr.rFonts.set(qn("w:eastAsia"), BODY_FONT)
run.font.size = Pt(8.5)
run.font.color.rgb = MUTED
footer = section.footer.paragraphs[0]
footer.alignment = WD_ALIGN_PARAGRAPH.CENTER
add_page_number(footer)

# ---------- cover ----------
p = doc.add_paragraph()
p.alignment = WD_ALIGN_PARAGRAPH.CENTER
p.paragraph_format.space_before = Pt(50)
r = p.add_run("全栈开发技术期末项目报告")
r.font.name = HEAD_FONT
r._element.rPr.rFonts.set(qn("w:eastAsia"), HEAD_FONT)
r.font.size = Pt(28)
r.bold = True
r.font.color.rgb = ACCENT

p = doc.add_paragraph()
p.alignment = WD_ALIGN_PARAGRAPH.CENTER
p.paragraph_format.space_before = Pt(18)
r = p.add_run("页间 InterPage")
r.font.name = HEAD_FONT
r._element.rPr.rFonts.set(qn("w:eastAsia"), HEAD_FONT)
r.font.size = Pt(24)
r.bold = True

p = doc.add_paragraph()
p.alignment = WD_ALIGN_PARAGRAPH.CENTER
r = p.add_run("本地 PDF 学习资料库 · 双向句子关联 · 可解释知识图谱")
r.font.name = BODY_FONT
r._element.rPr.rFonts.set(qn("w:eastAsia"), BODY_FONT)
r.font.size = Pt(12)
r.font.color.rgb = MUTED

p = doc.add_paragraph()
p.paragraph_format.space_before = Pt(55)

cover_table = doc.add_table(rows=5, cols=2)
cover_table.alignment = WD_TABLE_ALIGNMENT.CENTER
cover_table.style = "Table Grid"
cover_rows = [
    ("项目名称", "页间 InterPage"),
    ("姓名", "________________"),
    ("学号", "________________"),
    ("班级", "________________"),
    ("日期", "2026 年 11 月 29 日"),
]
for index, (key, value) in enumerate(cover_rows):
    set_cell_text(cover_table.rows[index].cells[0], key, bold=True, size=11)
    set_cell_text(cover_table.rows[index].cells[1], value, size=11)
    set_cell_bg(cover_table.rows[index].cells[0], "EAF0F8")
for row in cover_table.rows:
    row.cells[0].width = Cm(4.5)
    row.cells[1].width = Cm(8.5)

p = doc.add_paragraph()
p.alignment = WD_ALIGN_PARAGRAPH.CENTER
p.paragraph_format.space_before = Pt(45)
r = p.add_run("Avalonia 11 · .NET 8 · PDF.js · WebView2 · SQLite")
r.font.name = BODY_FONT
r._element.rPr.rFonts.set(qn("w:eastAsia"), BODY_FONT)
r.font.size = Pt(10)
r.font.color.rgb = MUTED

page_break()

# ---------- 1 ----------
doc.add_heading("1 项目背景与意义", level=1)
para("PDF 是课程资料、论文、技术文档和职业规划材料最常见的分发格式。实际学习中，资料往往分散在多个文件夹里，阅读时需要频繁切换文件、记录笔记和回看上下文。Obsidian、Logseq 等工具强调“先把内容整理成笔记”，MarginNote、LiquidText 强调在 PDF 上做标注，Zotero 强调文献元数据与引用管理，而 AI 第二大脑类产品通常依赖模型或联网服务。")
para("本项目的出发点是：不要求用户把 PDF 内容搬进另一套笔记系统，而是直接在本地 PDF 文件夹上建立轻量的知识结构。InterPage（页间）以原始 PDF 为数据源，扫描资料库、提取文本、建立章节/关键词图谱，并允许用户把文档 A 中的任意一段文字与文档 B 中的任意一段文字建立句子级关联。")
para("项目的主要意义如下：")
bullet("低迁移成本：不复制、不改写原始 PDF，用户只需选择已有资料文件夹。")
bullet("面向原文：阅读、选区和关联都围绕原始 PDF 进行，适合课程资料和论文。")
bullet("可解释：图谱使用书签、章节、关键词和词频，不依赖大模型，结果可检查、可答辩。")
bullet("离线与隐私：应用完全本地运行，不登录、不联网、不上传资料。")
bullet("工程实践：覆盖 MVVM、依赖注入、面向接口、三层导航、ViewLocator、SQLite、异步 IO 和原生 WebView 桥接。")

doc.add_heading("2 需求分析", level=1)
doc.add_heading("2.1 功能需求", level=2)
para("系统面向“有文本层的电子版 PDF”，不处理扫描版 OCR，不处理 Word/PPT 转 PDF。核心功能需求如下表所示。")
table(
    ["模块", "功能需求", "验收要点"],
    [
        ("资料库", "选择学习文件夹、递归扫描 PDF、计算哈希、提取页/文本、持久化", "能看到 PDF 列表；重复扫描未变化文件不重复入库"),
        ("阅读器", "PDF.js 渲染、翻页、缩放、目录、页内搜索、原生文字选择", "可连续阅读；文字可选择、复制"),
        ("跨文档关联", "选文字、选候选文件、双屏选目标文字、保存关系", "源/目标两端均显示下划线；可跳转、可删除"),
        ("关联查看", "点击下划线显示入向/出向关联", "右侧显示本句关联，不新开窗口"),
        ("知识图谱", "文档/章节/关键词节点、共享关键词边", "点击节点可跳转文档页或搜索页"),
        ("搜索", "文档标题、文件名、正文、知识点搜索", "结果分类并可跳转"),
        ("统计/设置", "文档数、页数、锚点、关联、数据库大小；学习目录设置", "统计与数据库一致；设置可保存"),
    ],
    widths=[2.8, 7.4, 5.4],
    font_size=8.5,
)

doc.add_heading("2.2 非功能需求", level=2)
table(
    ["类别", "要求", "实现方式"],
    [
        ("本地性", "不联网、不上传数据", "无外部 HTTP；PDF.js 本地资源；仅 127.0.0.1 回环服务"),
        ("可用性", "文字选择接近浏览器 PDF；翻页/缩放不崩", "PDF.js 原生 textLayer；页面按需渲染；缩放过渡"),
        ("可维护性", "业务与 UI 分离；接口可替换", "InterPage.Library 不引用 Avalonia；IXxx + ServiceLocator"),
        ("可测试性", "不依赖真实 UI、网络或大 PDF", "xUnit + NSubstitute；TestRunner 直接运行"),
        ("兼容性", "Windows 10/11；WebView2 可检测", "启动时检查 Runtime；缺失时提示下载"),
        ("数据安全", "原始 PDF 只读；本地数据库", "PDF 不写回；SQLite 保存索引与关联"),
        ("可扩展性", "新增页面/服务不影响导航", "ViewModelBase.SetParameter；ContentStack；ViewLocator"),
    ],
    widths=[2.6, 7.2, 5.8],
    font_size=8.5,
)

# ---------- 3 ----------
doc.add_heading("3 系统设计", level=1)
doc.add_heading("3.1 架构设计", level=2)
para("项目采用“UI 壳 + Library 业务核心”的双工程结构。UI 壳负责 Avalonia 视图、导航实现、文件对话框和 WebView2 适配；Library 负责模型、业务服务、SQLite 访问和 ViewModel，不引用 Avalonia。")
table(
    ["层", "工程", "主要职责"],
    [
        ("表现层", "InterPage", "Views、导航实现、WebView、样式、转换器"),
        ("视图模型层", "InterPage.Library/ViewModels", "页面状态、命令、导航参数、交互编排"),
        ("业务服务层", "InterPage.Library/Services", "扫描、PDF 解析、SQLite、图谱、搜索、统计、提示"),
        ("数据/文件层", "SQLite / 本地 PDF", "文档、页、块、句子、关联；原始 PDF 只读"),
    ],
    widths=[3, 5.8, 6.8],
    font_size=9,
)
para("导航采用三层结构：Root 负责窗口切换，Menu 负责侧边菜单主内容切换，Content 负责把文档、图谱等内容页压入 ContentStack。返回栈由 MainViewModel 维护，导航接口只暴露“跳转能力”，不暴露具体 ViewModel 类型。")
code("""View → ViewModel → IXxx Service → Implementation
                 ↑
          ServiceLocator / DI
""")
para("所有业务服务通过 IXxx 接口注入；ViewModel 不直接 new 具体服务。ServiceLocator 使用 Microsoft.Extensions.DependencyInjection 的 ServiceCollection 集中注册。ViewLocator 按 XxxViewModel → XxxView 的命名约定加载视图。")

doc.add_heading("3.2 功能模块设计", level=2)
table(
    ["模块", "关键类/服务", "说明"],
    [
        ("资料库", "LibraryViewModel、LibraryScanService、SqliteDocumentStorage", "文件夹偏好、扫描、哈希、持久化"),
        ("PDF 文本", "PdfPigDocumentReader", "页/块/句子、书签、字符坐标"),
        ("阅读器", "DocumentViewModel、PdfViewerServer、viewer.html", "PDF.js、原生文字层、选区/下划线桥"),
        ("关联", "LinkSidebarViewModel、SqliteSentenceLinkStorage、LinkAnnotationBuilder", "候选文件、双屏、双向查询、删除"),
        ("图谱", "SqliteKnowledgeGraphService、KeywordExtractor", "书签章节 + 词频关键词 + 共享边"),
        ("搜索/统计", "SqliteSearchService、SqliteStatisticsService", "标题/正文/关键词、聚合统计"),
        ("提示", "IAlertService、AlertService", "业务层发消息，MainView Toast 展示"),
    ],
    widths=[2.7, 7.5, 5.4],
    font_size=8.5,
)

doc.add_heading("3.3 数据/数据库设计", level=2)
para("数据库使用 SQLite + Dapper，共有 5 张核心表。原始 PDF 以路径引用，不复制到数据库。")
table(
    ["表", "主要字段", "用途"],
    [
        ("documents", "id, title, file_path, file_hash, page_count, file_size, last_modified, is_scanned", "文档元数据与扫描标记"),
        ("document_pages", "id, document_id, page_number, width, height, text_length, is_scanned", "页尺寸与文本状态"),
        ("document_blocks", "id, document_id, page_id, page_number, block_order, text, x, y, width, height", "文本块与布局"),
        ("sentences", "id, document_id, page_number, block_id, block_order, sentence_order, text, start_offset, end_offset, text_hash", "自动分句与自由选区锚点"),
        ("sentence_links", "id, from_sentence_id, to_sentence_id, relation_type, note, is_manual, created_at", "句子级关系"),
    ],
    widths=[3.2, 9.6, 3.0],
    font_size=8.2,
)
para("关联在数据库中是一条有向记录，但查询时同时匹配 from_sentence_id 与 to_sentence_id，并在两个文档中分别给对应端点画下划线，因此用户看到的是双向关联。自由选区也保存为 sentences 中的一条锚点记录，链接直接引用 sentence id，避免额外的 anchors 表。")

doc.add_heading("3.4 接口与类设计", level=2)
para("当前项目约有 76 个 class/record、17 个接口、9 个 View。主要接口如下。")
table(
    ["接口", "职责"],
    [
        ("IDocumentStorage", "文档、页、块、句子、锚点的查询与保存"),
        ("ISentenceLinkStorage", "关联新增、按文档/句子查询、删除"),
        ("IPdfDocumentReader", "PDF 文本/书签读取"),
        ("ILibraryScanService / IFileHashService", "资料库扫描编排、SHA-256"),
        ("IKnowledgeGraphService / IKeywordExtractor", "图谱构建、关键词提取"),
        ("ISearchService / IStatisticsService", "搜索、统计"),
        ("IPreferenceStorage / IFileDialogService", "偏好、文件夹选择"),
        ("IAlertService", "轻量 UI 反馈"),
        ("IRootNavigationService / IMenuNavigationService / IContentNavigationService", "三层导航"),
    ],
    widths=[7.3, 7.8],
    font_size=8.5,
)
para("关键 ViewModel 通过构造函数注入服务；MainViewModel 维护 ContentStack、PushContent、GoBack 和 CanGoBack，并在 CurrentContent 变化时同步刷新 GoBackCommand 的可执行状态。")

doc.add_heading("3.5 技术选型说明", level=2)
table(
    ["领域", "选型", "理由"],
    [
        ("桌面 UI", "Avalonia 11.0.10", "跨平台 XAML、MVVM 生态、与课程参考项目一致"),
        ("MVVM", "CommunityToolkit.Mvvm", "轻量、命令/属性生成、易测试"),
        ("PDF 阅读", "PDF.js 4.10.38 + WebView2", "原生 textLayer 选择体验好，避免自绘字符命中区"),
        ("PDF 文本", "PdfPig 0.1.16", "中文文本、书签、字符坐标可用，MIT/ Apache 友好"),
        ("数据库", "SQLite + Dapper + Microsoft.Data.Sqlite", "单机零配置、查询直接、体积小"),
        ("图标", "Material.Icons.Avalonia", "统一图标，避免图片资源"),
        ("测试", "xUnit + NSubstitute", "课程参考生态，接口替身方便"),
    ],
    widths=[2.5, 5.5, 7.2],
    font_size=8.5,
)
para("最初曾计划使用 PDFtoImage/PDFium 渲染位图并自绘文本层，但在换行、字符边界和选择体验上不如浏览器原生文字层。最终改为 PDF.js + WebView2：PDF.js 负责 canvas 和 textLayer，Avalonia 只负责 WebView 容器、侧栏和导航。代价是需要 Windows WebView2 Runtime，因此应用启动时增加了运行时检测和安装提示。")

doc.add_heading("3.5.1 技术验证过程", level=3)
para("项目在正式实现前进行了分阶段技术验证，验证结果直接影响了最终架构和依赖选择。")
table(
    ["阶段", "验证内容", "结果", "结论"],
    [
        ("M0 PDF 文本", "PdfPig 读取中文 PDF 的页、文本块、句子和书签", "中文可提取；坐标和书签可用", "保留 PdfPig 作为文本层"),
        ("PDF 渲染库", "PDFtoImage + SkiaSharp 渲染中文页面；对比 PDFtoImage 5.4 与 4.1.1", "4.1.1 可渲染；5.4 与 Avalonia 的 SkiaSharp 版本冲突", "当时暂定 PDFtoImage 4.1.1"),
        ("位图文本层", "位图页面 + 自绘字符命中区，验证拖动选择和换行", "换行/字符边界不稳，选择体验差", "放弃位图自绘文本层"),
        ("PDF.js 本地服务", "TcpListener 127.0.0.1 提供 PDF.js、Worker、CMap、字体和 PDF", "Worker/字体/CORS 均正常，无需外网", "采用 PDF.js + WebView2"),
        ("原生文字选择", "PDF.js textLayer 拖动选择 + HTML 按钮 + postMessage", "可选中、可复制、可回传文本/页码", "保留原生选择方案"),
        ("双屏与下划线", "源/目标双 WebView、50/50 布局、Range 按行下划线", "双屏和目标选区可用；换行句子下划线正确", "固定为当前交互"),
        ("同页跳转", "源/目标同页时验证链接跳转和锚点刷新", "发现单例 ViewModel 的异步竞态", "增加版本号、Document 监听和延迟补发"),
    ],
    widths=[2.6, 6.0, 5.2, 3.0],
    font_size=8.2,
)
para("技术验证的最终结果是：当前运行只使用 PdfPig 做文本/书签提取，使用 PDF.js + WebView2 做页面渲染和文字选择；PDFtoImage、SkiaSharp、PdfSpike 等历史验证依赖已从项目代码中清理，避免保留两套渲染实现。")

page_break()

# ---------- 4 ----------
doc.add_heading("4 系统实现", level=1)
doc.add_heading("4.1 关键模块的核心实现", level=2)

doc.add_heading("4.1.1 资料库扫描与持久化", level=3)
para("扫描服务只做编排：文件枚举 → SHA-256 → PdfPig 读取 → SQLite 写入。未变化文件通过 file_hash 与句子存在性跳过，避免重复解析。扫描根目录的忽略判断只检查相对路径段，避免测试文档位于 bin 目录时被误跳过。")
code("""ScanAsync(folder)
  → EnumeratePdfFiles(folder)
  → ComputeAsync(file)
  → ReadAsync(file)              // PdfPig: pages/blocks/sentences
  → UpsertAsync(document, ...)   // SQLite
""")

doc.add_heading("4.1.2 PDF.js 本地阅读器", level=3)
para("阅读器由 DocumentView 承载 WebView2。应用在本机启动随机端口的 TcpListener，只监听 127.0.0.1，提供 viewer.html、PDF.js 模块、cmaps、standard_fonts、source.pdf 和 target.pdf。这样 PDF.js 的 Worker、字体和 CMap 都能通过同源 HTTP 加载，不受 file:// CORS 限制，也不需要外网。")
code("""DocumentView
  └── WebView2
        └── http://127.0.0.1:<port>/viewer.html?doc=source
              ├── PDF.js canvas
              ├── textLayer
              └── JS ↔ .NET (postMessage)
""")

doc.add_heading("4.1.3 原生文字选择与关联桥", level=3)
para("PDF.js 的 textLayer 使用透明文字 span 覆盖在 canvas 上，拖动选择由 Chromium 原生完成。选中文字后页面内显示“建立关联”按钮，点击后通过 chrome.webview.postMessage 把文本、页码发送给 .NET；DocumentView 反序列化消息并调用 DocumentViewModel.CreateLinkFromWebSelectionAsync。")
code("""PDF.js selection
  → #linkBtn click
  → postMessage({ type: 'create-link', text, page })
  → DocumentView.OnWebMessageReceived
  → DocumentViewModel.CreateLinkFromWebSelectionAsync
  → AddAnchorAsync + 右侧候选文件
""")

doc.add_heading("4.1.4 双屏与目标选区", level=3)
para("点击候选文件后，LinkSidebarViewModel 设置 IsSplitView，DocumentView 将源目录列宽设为 0，源 WebView 与目标 WebView 各占一列星号宽度，实现 50/50 分屏。目标 PDF 使用同一 viewer.html，以 doc=target 加载。目标选区上方显示“完成关联”，点击后 .NET 保存目标锚点并写入 sentence_links。")
para("候选侧栏、双屏和关系选择都保留在同一个页面内，不打开独立窗口。双屏顶部显示关系类型和取消按钮，避免侧栏占用宽度。")

doc.add_heading("4.1.5 双向关联与下划线", level=3)
para("链接查询使用 GetForDocumentAsync 同时匹配源文档和目标文档；LinkAnnotationBuilder 把当前文档的端点收集为 LinkAnchorAnnotation。DocumentView 通过 ExecuteScriptAsync 调用 window.setAnchors，PDF.js 在 textLayer 中按 quote 查找文本范围，并用 Range.getClientRects() 按行生成下划线覆盖层。覆盖层不修改 textLayer DOM，因此换行句子也能按行正确绘制，文字选择不受影响。")
code("""applyAnchor(sentenceId, quote)
  → 归一化空白并映射到 text node
  → Range.getClientRects()
  → 每行生成 .anchor-underline-rect
  → 点击 → anchor-click → 右侧“本句关联”
""")

doc.add_heading("4.1.6 关联跳转的竞态修复", level=3)
para("DocumentViewModel 是单例，关联跳转时可能复用同一个 DocumentView。若目标文档和源文档在同一页，页码不变，阅读器可能不重新加载；同时旧文档的异步 LoadAsync/RefreshLinksAsync 可能在目标之后完成，覆盖目标数据。最终采用三层保护：监听 Document 属性变化强制重载 WebView；LoadAsync 使用递增版本号并在每次 await 后校验；RefreshLinksAsync 完成后校验文档 id。页面加载后再延迟补发一次锚点，解决 PDF.js textLayer 未就绪的竞态。")

doc.add_heading("4.1.7 关联删除与轻量提示", level=3)
para("右侧「本句关联」列表的删除按钮调用 ISentenceLinkStorage.DeleteAsync，删除后重新查询并刷新 AnchorAnnotations，PDF 下划线立即消失。保存/删除成功或失败通过 IAlertService 发送消息，MainView 监听 AlertRaised 事件并显示底部 Toast，业务 ViewModel 不直接操作控件。")

doc.add_heading("4.1.8 知识图谱与搜索", level=3)
para("图谱由文档节点、书签章节节点和关键词节点组成。没有书签时按页范围回退生成章节；关键词由本地词频提取，共享关键词形成边。搜索覆盖文档标题/文件名、正文句子和图谱关键词，结果按类型分组并可跳转到对应文档页。")

doc.add_heading("4.2 核心功能与 UI 截图", level=2)
image("01-library.png")
caption("图 4-1 资料库列表：扫描本地 PDF，显示页数、大小和扫描版标记")
image("02-reader.png")
caption("图 4-2 PDF.js 阅读器：原生文字层、翻页、缩放和页内搜索")
image("03-link-sidebar.png")
caption("图 4-3 右侧候选文件与关系选择，不打开独立窗口")
image("05-existing-links.png")
caption("图 4-4 双向关联：源文件句子有下划线，右侧显示入向/出向关联")
image("06-graph.png")
caption("图 4-5 知识图谱：文档 / 章节 / 关键词三列布局")
image("07-search.png")
caption("图 4-6 搜索：文档、正文、知识点分类结果")
image("08-statistics.png")
caption("图 4-7 统计：文档、页、锚点、关联和数据库大小")
image("09-settings.png")
caption("图 4-8 设置：学习目录、数据位置、帮助和版本信息")

doc.add_heading("4.3 难点和解决方案", level=2)
table(
    ["难点", "问题表现", "解决方案", "结果"],
    [
        ("WebView2 原生宿主", "NativeControlHost 创建失败", "添加 Windows app.manifest 的 supportedOS 列表；使用 WebView.Avalonia 兼容版本", "窗口正常创建"),
        ("PDF.js Worker/字体", "file:// 下 Worker、CMap 加载失败", "本地 TcpListener 随机端口同源服务；MIME 正确设置", "离线渲染稳定"),
        ("原生选择桥接", "Avalonia 控件无法覆盖 WebView 原生表面", "选区按钮放在 PDF.js HTML 内；postMessage 回 .NET", "选择/按钮自然"),
        ("跨行下划线", "包 DOM 导致换行错位", "Range.getClientRects() 按行生成覆盖层，不包裹文本", "换行句子正确"),
        ("双屏布局", "目录栏和侧栏占用宽度", "双屏时目录列宽 0，源/目标各占 50%", "阅读区域最大化"),
        ("同页跳转", "目标文档下划线不刷新", "Document 属性监听 + LoadAsync 版本号 + 延迟补发锚点", "同页也能刷新"),
        ("删除同步", "删除后下划线残留", "删除后 RefreshLinksAsync 重建 AnchorAnnotations，JS 清空重建", "下划线即时消失"),
        ("运行时依赖", "别人电脑缺少 WebView2", "启动检测 GetAvailableBrowserVersionString；缺失弹窗+下载按钮", "不崩溃、可引导安装"),
    ],
    widths=[3.0, 4.2, 5.2, 2.6],
    font_size=8.0,
)

page_break()

# ---------- 5 ----------
doc.add_heading("5 系统测试", level=1)
doc.add_heading("5.1 测试环境", level=2)
table(
    ["项目", "配置"],
    [
        ("操作系统", "Windows 11"),
        ("运行时", ".NET 8 Desktop Runtime"),
        ("UI 框架", "Avalonia 11.0.10"),
        ("浏览器内核", "Microsoft Edge WebView2 Runtime 159.0.4402.13"),
        ("PDF 渲染", "PDF.js 4.10.38（离线）"),
        ("数据库", "SQLite（Microsoft.Data.Sqlite + Dapper）"),
        ("测试框架", "xUnit + NSubstitute；tools/TestRunner 直接运行"),
        ("测试文档", "01-knowledge-graph.pdf、02-reading-strategies.pdf，各 2 页、约 1.7KB"),
    ],
    widths=[4, 11.5],
    font_size=9,
)
para("当前环境的 VSTest 宿主进程访问受限，因此项目提供 tools/TestRunner 直接按反射调用测试方法；正常环境也可使用 dotnet test。")

doc.add_heading("5.2 测试用例", level=2)
para("自动化测试共 18 条，覆盖文档加载、选区、扫描、图谱、搜索、双向锚点、删除提示和返回导航。")
table(
    ["编号", "模块", "测试用例", "预期结果", "结果"],
    [
        ("T01", "阅读器", "Load_PagesAndPaging_ShouldWork", "页列表和翻页正确", "通过"),
        ("T02", "阅读器", "SelectSentenceAt_ShouldSelectSentenceFromPageArea", "点击区域命中句子", "通过"),
        ("T03", "阅读器", "SelectTextRange_ShouldSupportCharacterAndWordSelection", "字符范围/词选择正确", "通过"),
        ("T04", "关联", "OpenLink_ShouldNavigateToTargetPageAndSentence", "跳到目标页和句子", "通过"),
        ("T05", "关键词", "Extract_ShouldReturnFrequentKeywords", "返回高频关键词", "通过"),
        ("T06", "图谱", "Build_ShouldCreateChaptersAndSharedKeywordEdges", "章节和共享边生成", "通过"),
        ("T07", "资料库", "Scan_NewPdf_AddsDocumentAndPersistsPagesAndBlocks", "新 PDF 入库", "通过"),
        ("T08", "资料库", "Scan_UnchangedPdf_SkipsIt", "未变化文件跳过", "通过"),
        ("T09", "关联", "Build_ShouldIncludeBothEndpointsForBothDocuments", "两端锚点都生成", "通过"),
        ("T10", "关联", "Build_ShouldDeduplicateRepeatedSentence", "重复端点去重", "通过"),
        ("T11", "关联", "DeleteLink_ShouldDeleteAndRefreshAndNotifyAlert", "删除并提示", "通过"),
        ("T12", "导航", "SetMenuAndContent_ShouldSelectMenuAndClearBackStack", "菜单/栈正确", "通过"),
        ("T13", "导航", "PushContent_ShouldAllowGoBack", "GoBackCommand 可执行", "通过"),
        ("T14", "搜索", "Search_ShouldReturnDocumentSentenceAndKeywordResults", "三类结果", "通过"),
        ("T15", "分句", "Split_ShouldKeepPunctuationAndOffsets", "标点/偏移正确", "通过"),
        ("T16", "分句", "Split_EmptyOrWhitespace_ShouldReturnNothing", "空文本返回空", "通过"),
        ("T17", "参数", "SetParameter_ShouldStoreDocument", "文档参数注入", "通过"),
        ("T18", "页面", "PlaceholderPages_ShouldExposeTitles", "占位页标题", "通过"),
    ],
    widths=[1.2, 2.1, 7.3, 4.4, 1.4],
    font_size=7.8,
)
para("手工验收补充：首次启动自动加载测试文档；PDF 文字选择；候选文件→双屏→目标选区→完成关联；两个文件下划线；同页跨文档跳转后仍显示下划线；删除关联后下划线消失；返回按钮回到资料库。")

doc.add_heading("5.3 测试截图", level=2)
image("10-tests.png", width=14.5)
caption("图 5-1 TestRunner 运行结果：18 passed / 0 failed")
para("构建结果：0 个警告、0 个错误。源码约 5.04MB，包含 PDF.js 资源、两个测试 PDF 和截图，但远低于课程要求的 10MB。")

page_break()

# ---------- 6 ----------
doc.add_heading("6 总结与展望", level=1)
para("本项目完成了从本地 PDF 扫描、阅读、文本提取、句子级跨文档关联到知识图谱、搜索、统计和设置的完整闭环。与最初的自绘位图方案相比，最终采用的 PDF.js + WebView2 方案在文字选择、换行处理和阅读体验上更接近浏览器；与最初的独立 LinkEditor 页面相比，右侧候选栏 + 双屏目标选区的交互更自然，也更符合“关联两个文件”的实际使用方式。")
para("工程上，项目实践了 MVVM、构造函数注入、IXxx 接口、ServiceLocator、三层导航、ViewLocator、SetParameter、SQLite 持久化和异步 IO。关联删除、双向查询、IAlertService 和同页跳转竞态修复让功能从“能演示”进一步走向“可稳定使用”。")
para("仍存在以下改进空间：")
bullet("锚点恢复：目前用页码 + 文本匹配，重复文本只标注第一处；后续可引入 quote/prefix/suffix/occurrence。")
bullet("阅读标注：目前只支持关联下划线，没有普通高亮、批注和笔记。")
bullet("知识图谱：可增加拖拽、缩放、搜索定位和手动节点。")
bullet("数据管理：可增加标签、阅读时长、批量删除和导出。")
bullet("平台与分发：当前依赖 Windows WebView2；可评估固定版本运行时或跨平台 WebView 方案。")
para("总体而言，InterPage 达到了课程项目“功能自洽、结构分层、可运行、可测试、可解释”的目标，也为后续扩展成更完整的本地 PDF 学习工具留下了清晰的接口边界。")

# ---------- properties ----------
doc.core_properties.title = "全栈开发技术期末项目报告 - 页间 InterPage"
doc.core_properties.subject = "本地 PDF 学习资料库与双向句子关联"
doc.core_properties.author = "（请填写）"

doc.save(OUT)
print(OUT)
