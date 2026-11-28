using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace InterPage.Library.Helpers;

public interface IKeywordExtractor
{
    IReadOnlyList<string> Extract(IEnumerable<string> texts, int limit = 8);
}

/// <summary>
/// 轻量关键词提取：英文词 + 中文 2–6 字片段，按词频排序。
/// 不依赖分词模型，保证本地运行。
/// </summary>
public class KeywordExtractor : IKeywordExtractor
{
    private static readonly Regex TokenPattern = new(
        @"[\u4e00-\u9fff]{2,6}|[A-Za-z]{3,}",
        RegexOptions.Compiled);

    private static readonly HashSet<string> StopWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "the", "and", "this", "that", "with", "from", "for", "are", "was", "were",
        "have", "has", "but", "not", "you", "your", "can", "will", "all", "our",
        "一个", "我们", "你们", "他们", "可以", "进行", "通过", "以及", "这个",
        "那个", "这些", "那些", "没有", "就是", "还是", "如果", "因为", "所以",
        "但是", "并且", "或者", "其中", "对于", "关于", "使用", "实现", "需要"
    };

    public IReadOnlyList<string> Extract(IEnumerable<string> texts, int limit = 8)
    {
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var text in texts)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                continue;
            }

            foreach (Match match in TokenPattern.Matches(text))
            {
                var word = match.Value.Trim();
                if (word.Length < 2 || StopWords.Contains(word))
                {
                    continue;
                }

                counts[word] = counts.TryGetValue(word, out var count) ? count + 1 : 1;
            }
        }

        return counts
            .OrderByDescending(pair => pair.Value)
            .ThenByDescending(pair => pair.Key.Length)
            .Select(pair => pair.Key)
            .Take(Math.Max(1, limit))
            .ToList();
    }
}
