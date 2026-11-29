using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using InterPage.Library.Models;

namespace InterPage.Library.Services;

public class SqliteDocumentStorage : IDocumentStorage
{
    private readonly IDatabase _database;

    public SqliteDocumentStorage(IDatabase database)
    {
        _database = database;
    }

    public async Task<IReadOnlyList<DocumentRecord>> GetAllAsync()
    {
        using var connection = _database.CreateConnection();
        var rows = await connection.QueryAsync<DocumentRecord>(
            "select * from documents order by last_modified desc, id desc");
        return rows.AsList();
    }

    public async Task<DocumentRecord> GetByIdAsync(int id)
    {
        using var connection = _database.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<DocumentRecord>(
            "select * from documents where id = @id", new { id });
    }

    public async Task<DocumentRecord> GetByPathAsync(string filePath)
    {
        using var connection = _database.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<DocumentRecord>(
            "select * from documents where file_path = @filePath", new { filePath });
    }

    public async Task<IReadOnlyList<DocumentPageRecord>> GetPagesAsync(int documentId)
    {
        using var connection = _database.CreateConnection();
        var rows = await connection.QueryAsync<DocumentPageRecord>(
            "select * from document_pages where document_id = @documentId order by page_number",
            new { documentId });
        return rows.AsList();
    }

    public async Task<IReadOnlyList<DocumentBlockRecord>> GetBlocksAsync(int documentId)
    {
        using var connection = _database.CreateConnection();
        var rows = await connection.QueryAsync<DocumentBlockRecord>(
            "select * from document_blocks where document_id = @documentId order by page_number, block_order",
            new { documentId });
        return rows.AsList();
    }

    public async Task<IReadOnlyList<SentenceRecord>> GetSentencesAsync(int documentId, int pageNumber)
    {
        using var connection = _database.CreateConnection();
        var rows = await connection.QueryAsync<SentenceRecord>(
            "select * from sentences where document_id = @documentId and page_number = @pageNumber order by sentence_order",
            new { documentId, pageNumber });
        return rows.AsList();
    }

    public async Task<SentenceRecord> GetSentenceByIdAsync(int sentenceId)
    {
        using var connection = _database.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<SentenceRecord>(
            "select * from sentences where id = @sentenceId", new { sentenceId });
    }

    public async Task<IReadOnlyList<SentenceRecord>> GetSentencesForDocumentAsync(int documentId)
    {
        using var connection = _database.CreateConnection();
        var rows = await connection.QueryAsync<SentenceRecord>(
            "select * from sentences where document_id = @documentId order by page_number, sentence_order",
            new { documentId });
        return rows.AsList();
    }

    public async Task<IReadOnlyList<SentenceSearchResult>> SearchSentencesAsync(
        string keyword, int limit = 20)
    {
        using var connection = _database.CreateConnection();
        var pattern = $"%{keyword.Trim()}%";
        var rows = await connection.QueryAsync<SentenceSearchResult>("""
            select s.id, s.document_id, d.title as document_title,
                   s.page_number, s.text
            from sentences s
            join documents d on d.id = s.document_id
            where s.text like @pattern
            order by d.title, s.page_number, s.sentence_order
            limit @limit
            """, new { pattern, limit });
        return rows.AsList();
    }

    public async Task<bool> HasSentencesAsync(int documentId)
    {
        using var connection = _database.CreateConnection();
        var count = await connection.ExecuteScalarAsync<long>(
            "select count(*) from sentences where document_id = @documentId",
            new { documentId });
        return count > 0;
    }

    public async Task<SentenceRecord> AddAnchorAsync(SentenceRecord anchor,
        CancellationToken cancellationToken = default)
    {
        using var connection = _database.CreateConnection();
        anchor.Id = (int)await connection.ExecuteScalarAsync<long>("""
            insert into sentences
                (document_id, page_number, block_id, block_order, sentence_order,
                 text, start_offset, end_offset, text_hash)
            values
                (@DocumentId, @PageNumber, @BlockId, @BlockOrder, @SentenceOrder,
                 @Text, @StartOffset, @EndOffset, @TextHash);
            select last_insert_rowid();
            """, anchor);
        return anchor;
    }

    public async Task<int> UpsertAsync(DocumentRecord document,
        IReadOnlyList<DocumentPageRecord> pages,
        IReadOnlyList<DocumentBlockRecord> blocks,
        IReadOnlyList<SentenceRecord> sentences,
        CancellationToken cancellationToken = default)
    {
        using var connection = _database.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        var existing = await connection.QuerySingleOrDefaultAsync<DocumentRecord>(
            "select * from documents where file_path = @FilePath",
            document, transaction);

        int documentId;
        if (existing is null)
        {
            documentId = (int)await connection.ExecuteScalarAsync<long>("""
                insert into documents
                    (title, file_path, file_hash, page_count, file_size, last_modified,
                     created_at, last_opened_at, is_scanned)
                values
                    (@Title, @FilePath, @FileHash, @PageCount, @FileSize, @LastModified,
                     @CreatedAt, @LastOpenedAt, @IsScanned);
                select last_insert_rowid();
                """, document, transaction);
        }
        else
        {
            documentId = existing.Id;
            await connection.ExecuteAsync("""
                update documents
                set title = @Title,
                    file_hash = @FileHash,
                    page_count = @PageCount,
                    file_size = @FileSize,
                    last_modified = @LastModified,
                    is_scanned = @IsScanned
                where id = @documentId
                """, new
            {
                document.Title,
                document.FileHash,
                document.PageCount,
                document.FileSize,
                document.LastModified,
                document.IsScanned,
                documentId
            }, transaction);

            await connection.ExecuteAsync("""
                delete from sentence_links
                where from_sentence_id in (select id from sentences where document_id = @documentId)
                   or to_sentence_id in (select id from sentences where document_id = @documentId)
                """, new { documentId }, transaction);
            await connection.ExecuteAsync(
                "delete from sentences where document_id = @documentId",
                new { documentId }, transaction);
            await connection.ExecuteAsync(
                "delete from document_blocks where document_id = @documentId",
                new { documentId }, transaction);
            await connection.ExecuteAsync(
                "delete from document_pages where document_id = @documentId",
                new { documentId }, transaction);
        }

        document.Id = documentId;

        var pageIds = new Dictionary<int, int>();
        foreach (var page in pages)
        {
            page.DocumentId = documentId;
            page.Id = (int)await connection.ExecuteScalarAsync<long>("""
                insert into document_pages
                    (document_id, page_number, width, height, text_length, is_scanned)
                values
                    (@DocumentId, @PageNumber, @Width, @Height, @TextLength, @IsScanned);
                select last_insert_rowid();
                """, page, transaction);
            pageIds[page.PageNumber] = page.Id;
        }

        var blockIds = new Dictionary<(int PageNumber, int BlockOrder), int>();
        foreach (var block in blocks)
        {
            block.DocumentId = documentId;
            if (pageIds.TryGetValue(block.PageNumber, out var pageId))
            {
                block.PageId = pageId;
            }

            block.Id = (int)await connection.ExecuteScalarAsync<long>("""
                insert into document_blocks
                    (document_id, page_id, page_number, block_order, text, x, y, width, height)
                values
                    (@DocumentId, @PageId, @PageNumber, @BlockOrder, @Text, @X, @Y, @Width, @Height);
                select last_insert_rowid();
                """, block, transaction);
            blockIds[(block.PageNumber, block.BlockOrder)] = block.Id;
        }

        foreach (var sentence in sentences)
        {
            sentence.DocumentId = documentId;
            if (blockIds.TryGetValue((sentence.PageNumber, sentence.BlockOrder), out var blockId))
            {
                sentence.BlockId = blockId;
            }

            await connection.ExecuteAsync("""
                insert into sentences
                    (document_id, page_number, block_id, block_order, sentence_order,
                     text, start_offset, end_offset, text_hash)
                values
                    (@DocumentId, @PageNumber, @BlockId, @BlockOrder, @SentenceOrder,
                     @Text, @StartOffset, @EndOffset, @TextHash)
                """, sentence, transaction);
        }

        await transaction.CommitAsync(cancellationToken);
        return documentId;
    }

    public async Task DeleteAsync(int id)
    {
        using var connection = _database.CreateConnection();
        await connection.ExecuteAsync("delete from documents where id = @id", new { id });
    }
}
