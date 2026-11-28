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

    public async Task<int> UpsertAsync(DocumentRecord document,
        IReadOnlyList<DocumentPageRecord> pages,
        IReadOnlyList<DocumentBlockRecord> blocks,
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

        foreach (var block in blocks)
        {
            block.DocumentId = documentId;
            if (pageIds.TryGetValue(block.PageNumber, out var pageId))
            {
                block.PageId = pageId;
            }

            await connection.ExecuteAsync("""
                insert into document_blocks
                    (document_id, page_id, page_number, block_order, text, x, y, width, height)
                values
                    (@DocumentId, @PageId, @PageNumber, @BlockOrder, @Text, @X, @Y, @Width, @Height)
                """, block, transaction);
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
