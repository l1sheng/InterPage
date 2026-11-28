using System.IO;
using Dapper;
using InterPage.Library.Helpers;
using Microsoft.Data.Sqlite;

namespace InterPage.Library.Services;

/// <summary>
/// SQLite 连接工厂与建表逻辑。M1 只建文档/页/块三张表。
/// </summary>
public class SqliteDatabase : IDatabase
{
    private const string Schema = """
        create table if not exists documents (
            id integer primary key autoincrement,
            title text not null,
            file_path text not null unique,
            file_hash text not null,
            page_count integer not null default 0,
            file_size integer not null default 0,
            last_modified text not null,
            created_at text not null,
            last_opened_at text,
            is_scanned integer not null default 0
        );

        create table if not exists document_pages (
            id integer primary key autoincrement,
            document_id integer not null,
            page_number integer not null,
            width real not null default 0,
            height real not null default 0,
            text_length integer not null default 0,
            is_scanned integer not null default 0,
            foreign key (document_id) references documents (id) on delete cascade
        );

        create table if not exists document_blocks (
            id integer primary key autoincrement,
            document_id integer not null,
            page_id integer not null,
            page_number integer not null,
            block_order integer not null default 0,
            text text not null,
            x real not null default 0,
            y real not null default 0,
            width real not null default 0,
            height real not null default 0,
            foreign key (document_id) references documents (id) on delete cascade,
            foreign key (page_id) references document_pages (id) on delete cascade
        );

        create table if not exists sentences (
            id integer primary key autoincrement,
            document_id integer not null,
            page_number integer not null,
            block_id integer not null,
            block_order integer not null default 0,
            sentence_order integer not null default 0,
            text text not null,
            start_offset integer not null default 0,
            end_offset integer not null default 0,
            text_hash text not null default '',
            foreign key (document_id) references documents (id) on delete cascade,
            foreign key (block_id) references document_blocks (id) on delete cascade
        );

        create table if not exists sentence_links (
            id integer primary key autoincrement,
            from_sentence_id integer not null,
            to_sentence_id integer not null,
            relation_type text not null,
            note text,
            is_manual integer not null default 1,
            created_at text not null,
            foreign key (from_sentence_id) references sentences (id) on delete cascade,
            foreign key (to_sentence_id) references sentences (id) on delete cascade
        );

        create index if not exists ix_documents_hash on documents (file_hash);
        create index if not exists ix_pages_document on document_pages (document_id, page_number);
        create index if not exists ix_blocks_document_page on document_blocks (document_id, page_number);
        create index if not exists ix_sentences_document_page on sentences (document_id, page_number);
        create index if not exists ix_sentences_block on sentences (block_id);
        create index if not exists ix_sentence_links_from on sentence_links (from_sentence_id);
        create index if not exists ix_sentence_links_to on sentence_links (to_sentence_id);
        """;

    static SqliteDatabase()
    {
        DefaultTypeMap.MatchNamesWithUnderscores = true;
    }

    public SqliteDatabase()
    {
        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = PathHelper.DatabasePath,
            ForeignKeys = true
        };
        ConnectionString = builder.ToString();
    }

    public string ConnectionString { get; }

    public SqliteConnection CreateConnection()
    {
        Directory.CreateDirectory(PathHelper.DataDirectory);
        return new SqliteConnection(ConnectionString);
    }

    public void Initialize()
    {
        using var connection = CreateConnection();
        connection.Open();

        using (var pragma = connection.CreateCommand())
        {
            pragma.CommandText = "pragma journal_mode = wal;";
            pragma.ExecuteNonQuery();
        }

        using var command = connection.CreateCommand();
        command.CommandText = Schema;
        command.ExecuteNonQuery();
    }
}
