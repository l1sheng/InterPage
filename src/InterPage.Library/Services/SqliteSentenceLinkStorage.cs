using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using InterPage.Library.Models;

namespace InterPage.Library.Services;

public class SqliteSentenceLinkStorage : ISentenceLinkStorage
{
    private readonly IDatabase _database;

    public SqliteSentenceLinkStorage(IDatabase database)
    {
        _database = database;
    }

    public async Task<int> AddAsync(SentenceLinkRecord link,
        CancellationToken cancellationToken = default)
    {
        using var connection = _database.CreateConnection();
        return (int)await connection.ExecuteScalarAsync<long>("""
            insert into sentence_links
                (from_sentence_id, to_sentence_id, relation_type, note, is_manual, created_at)
            values
                (@FromSentenceId, @ToSentenceId, @RelationType, @Note, @IsManual, @CreatedAt);
            select last_insert_rowid();
            """, link);
    }

    public async Task<IReadOnlyList<SentenceLinkView>> GetForDocumentAsync(int documentId)
    {
        using var connection = _database.CreateConnection();
        var rows = await connection.QueryAsync<SentenceLinkView>("""
            select l.id,
                   l.from_sentence_id,
                   l.to_sentence_id,
                   fs.text as from_text,
                   ts.text as to_text,
                   fs.document_id as from_document_id,
                   fd.title as from_document_title,
                   fs.page_number as from_page_number,
                   ts.document_id as to_document_id,
                   td.title as to_document_title,
                   ts.page_number as to_page_number,
                   l.relation_type,
                   l.note
            from sentence_links l
            join sentences fs on fs.id = l.from_sentence_id
            join sentences ts on ts.id = l.to_sentence_id
            join documents fd on fd.id = fs.document_id
            join documents td on td.id = ts.document_id
            where fs.document_id = @documentId or ts.document_id = @documentId
            order by l.id desc
            """, new { documentId });
        return rows.AsList();
    }

    public async Task<IReadOnlyList<SentenceLinkView>> GetForSentenceAsync(int sentenceId)
    {
        using var connection = _database.CreateConnection();
        var rows = await connection.QueryAsync<SentenceLinkView>("""
            select l.id,
                   l.from_sentence_id,
                   l.to_sentence_id,
                   fs.text as from_text,
                   ts.text as to_text,
                   fs.document_id as from_document_id,
                   fd.title as from_document_title,
                   fs.page_number as from_page_number,
                   ts.document_id as to_document_id,
                   td.title as to_document_title,
                   ts.page_number as to_page_number,
                   l.relation_type,
                   l.note
            from sentence_links l
            join sentences fs on fs.id = l.from_sentence_id
            join sentences ts on ts.id = l.to_sentence_id
            join documents fd on fd.id = fs.document_id
            join documents td on td.id = ts.document_id
            where l.from_sentence_id = @sentenceId or l.to_sentence_id = @sentenceId
            order by l.id desc
            """, new { sentenceId });
        return rows.AsList();
    }

    public async Task DeleteAsync(int id)
    {
        using var connection = _database.CreateConnection();
        await connection.ExecuteAsync("delete from sentence_links where id = @id", new { id });
    }
}
