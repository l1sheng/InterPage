using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading;
using System.Threading.Tasks;
using InterPage.Library.Helpers;
using InterPage.Library.Models;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Outline;

namespace InterPage.Library.Services;

/// <summary>
/// PdfPig 适配器：把 PDF 页/词转换成页块模型。
/// 这里只做文本行，不做句子切分；句子留给 M3。
/// </summary>
public class PdfPigDocumentReader : IPdfDocumentReader
{
    public Task<PdfDocumentData> ReadAsync(string filePath,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var pages = new List<DocumentPageRecord>();
        var blocks = new List<DocumentBlockRecord>();
        var sentences = new List<SentenceRecord>();
        var sentenceOrder = 0;

        using var document = PdfDocument.Open(filePath);
        var title = string.IsNullOrWhiteSpace(document.Information?.Title)
            ? Path.GetFileNameWithoutExtension(filePath)
            : document.Information.Title;

        foreach (var page in document.GetPages())
        {
            cancellationToken.ThrowIfCancellationRequested();

            var words = page.GetWords()
                .Where(word => !string.IsNullOrWhiteSpace(word.Text))
                .ToList();

            var pageText = page.Text ?? string.Empty;
            pages.Add(new DocumentPageRecord
            {
                PageNumber = page.Number,
                Width = (double)page.Width,
                Height = (double)page.Height,
                TextLength = pageText.Length,
                IsScanned = string.IsNullOrWhiteSpace(pageText) && words.Count == 0
            });

            var order = 0;
            foreach (var line in GroupIntoLines(words))
            {
                var text = JoinWords(line);
                if (string.IsNullOrWhiteSpace(text))
                {
                    continue;
                }

                var left = line.Min(word => (double)word.BoundingBox.Left);
                var bottom = line.Min(word => (double)word.BoundingBox.Bottom);
                var right = line.Max(word => (double)word.BoundingBox.Right);
                var top = line.Max(word => (double)word.BoundingBox.Top);

                blocks.Add(new DocumentBlockRecord
                {
                    PageNumber = page.Number,
                    BlockOrder = order++,
                    Text = text,
                    X = left,
                    Y = bottom,
                    Width = Math.Max(0, right - left),
                    Height = Math.Max(0, top - bottom)
                });

                foreach (var segment in SentenceSplitter.Split(text))
                {
                    sentences.Add(new SentenceRecord
                    {
                        PageNumber = page.Number,
                        BlockOrder = order - 1,
                        SentenceOrder = sentenceOrder++,
                        Text = segment.Text,
                        StartOffset = segment.Start,
                        EndOffset = segment.End,
                        TextHash = Convert.ToHexString(
                            SHA256.HashData(Encoding.UTF8.GetBytes(segment.Text)))
                    });
                }
            }
        }

        return Task.FromResult(new PdfDocumentData
        {
            Title = title,
            Pages = pages,
            Blocks = blocks,
            Sentences = sentences,
            IsScanned = pages.Count > 0 && pages.All(page => page.IsScanned)
        });
    }

    public Task<IReadOnlyList<PdfTextCharacter>> ReadPageCharactersAsync(
        string filePath,
        int pageNumber,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var document = PdfDocument.Open(filePath);
        var page = document.GetPage(pageNumber);
        var characters = new List<PdfTextCharacter>();

        foreach (var letter in page.Letters)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (string.IsNullOrEmpty(letter.Value))
            {
                continue;
            }

            var box = letter.BoundingBox;
            characters.Add(new PdfTextCharacter
            {
                Text = letter.Value,
                X = (double)box.Left,
                Y = (double)box.Bottom,
                Width = Math.Max(1, (double)box.Width),
                Height = Math.Max(1, (double)box.Height)
            });
        }

        return Task.FromResult<IReadOnlyList<PdfTextCharacter>>(
            characters
                .OrderByDescending(item => item.Y)
                .ThenBy(item => item.X)
                .ToList());
    }

    public Task<IReadOnlyList<PdfOutlineItem>> ReadOutlineAsync(string filePath,
        CancellationToken cancellationToken = default)
    {        var items = new List<PdfOutlineItem>();

        using var document = PdfDocument.Open(filePath);
        if (!document.TryGetBookmarks(out var bookmarks))
        {
            return Task.FromResult<IReadOnlyList<PdfOutlineItem>>(items);
        }

        foreach (var node in bookmarks.GetNodes())
        {
            cancellationToken.ThrowIfCancellationRequested();

            var pageNumber = node switch
            {
                DocumentBookmarkNode documentNode => documentNode.PageNumber,
                _ => 0
            };

            if (pageNumber <= 0 || string.IsNullOrWhiteSpace(node.Title))
            {
                continue;
            }

            items.Add(new PdfOutlineItem
            {
                Title = node.Title.Trim(),
                PageNumber = pageNumber,
                Level = Math.Max(1, node.Level)
            });
        }

        return Task.FromResult<IReadOnlyList<PdfOutlineItem>>(items);
    }

    private static List<List<Word>> GroupIntoLines(IEnumerable<Word> words)
    {
        var lines = new List<List<Word>>();

        foreach (var word in words
                     .OrderByDescending(word => word.BoundingBox.Bottom)
                     .ThenBy(word => word.BoundingBox.Left))
        {
            var line = lines.FirstOrDefault(existing =>
                Math.Abs((double)(existing[0].BoundingBox.Bottom - word.BoundingBox.Bottom)) <= 2.0);

            if (line is null)
            {
                line = new List<Word>();
                lines.Add(line);
            }

            line.Add(word);
        }

        return lines;
    }

    private static string JoinWords(IEnumerable<Word> words)
    {
        var builder = new StringBuilder();
        char previous = '\0';

        foreach (var word in words.OrderBy(word => word.BoundingBox.Left))
        {
            var current = word.Text.Trim();
            if (current.Length == 0)
            {
                continue;
            }

            if (builder.Length > 0 && !IsCjk(previous) && !IsCjk(current[0]))
            {
                builder.Append(' ');
            }
            else if (builder.Length > 0 && IsCjk(previous) &&
                     !IsCjk(current[0]) && !IsPunctuation(current[0]))
            {
                builder.Append(' ');
            }

            builder.Append(current);
            previous = current[^1];
        }

        return builder.ToString().Trim();
    }

    private static bool IsCjk(char value) =>
        value is >= '\u4e00' and <= '\u9fff';

    private static bool IsPunctuation(char value) =>
        "。！？；：、，．,.!?;:()（）【】《》".Contains(value);
}
