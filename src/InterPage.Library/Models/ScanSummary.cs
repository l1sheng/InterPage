using System.Collections.Generic;

namespace InterPage.Library.Models;

public class ScanProgress
{
    public int Index { get; init; }

    public int Total { get; init; }

    public string FilePath { get; init; } = string.Empty;
}

public class ScanFailure
{
    public string FilePath { get; init; } = string.Empty;

    public string Message { get; init; } = string.Empty;
}

public class ScanSummary
{
    public string Folder { get; init; } = string.Empty;

    public int TotalFiles { get; init; }

    public int Added { get; set; }

    public int Updated { get; set; }

    public int Skipped { get; set; }

    public int Failed { get; set; }

    public List<ScanFailure> Failures { get; } = new();

    public string SummaryText =>
        $"扫描 {TotalFiles} 个 PDF：新增 {Added}，更新 {Updated}，跳过 {Skipped}，失败 {Failed}";
}
