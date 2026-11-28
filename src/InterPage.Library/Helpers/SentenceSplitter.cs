using System.Collections.Generic;
using System.Text;

namespace InterPage.Library.Helpers;

public class SentenceSegment
{
    public string Text { get; init; } = string.Empty;

    public int Start { get; init; }

    public int End { get; init; }
}

/// <summary>
/// 轻量分句：中文/英文终止符 + 收尾引号；不引入 NLP 依赖。
/// </summary>
public static class SentenceSplitter
{
    private const string Terminators = "。！？；.!?;";
    private const string Closing = "」』”’）】》";

    public static IReadOnlyList<SentenceSegment> Split(string text)
    {
        var result = new List<SentenceSegment>();
        if (string.IsNullOrWhiteSpace(text))
        {
            return result;
        }

        var start = 0;
        for (var index = 0; index < text.Length; index++)
        {
            if (!Terminators.Contains(text[index]))
            {
                continue;
            }

            var end = index + 1;
            while (end < text.Length && Closing.Contains(text[end]))
            {
                end++;
            }

            AddSegment(result, text, start, end);
            start = end;
            index = end - 1;
        }

        AddSegment(result, text, start, text.Length);
        return result;
    }

    private static void AddSegment(List<SentenceSegment> result, string text, int start, int end)
    {
        while (start < end && char.IsWhiteSpace(text[start]))
        {
            start++;
        }

        while (end > start && char.IsWhiteSpace(text[end - 1]))
        {
            end--;
        }

        if (end <= start)
        {
            return;
        }

        var value = text.Substring(start, end - start).Trim();
        if (value.Length == 0)
        {
            return;
        }

        result.Add(new SentenceSegment
        {
            Text = value,
            Start = start,
            End = end
        });
    }
}
