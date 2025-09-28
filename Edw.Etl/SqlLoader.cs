using System;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using Parquet;
using Parquet.Data;

namespace Edw.Etl
{
    public static class SqlLoader
    {
        private const string CreateDimUser = @"
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[dim_user]') AND type in (N'U'))
BEGIN
    CREATE TABLE dbo.dim_user (
        user_id INT PRIMARY KEY,
        country NVARCHAR(8)
    );
END";
        private const string CreateFactEvents = @"
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[fact_events]') AND type in (N'U'))
BEGIN
    CREATE TABLE dbo.fact_events (
        ts DATETIMEOFFSET NOT NULL,
        user_id INT NOT NULL,
        event NVARCHAR(32),
        amount FLOAT,
        CONSTRAINT fk_user FOREIGN KEY (user_id) REFERENCES dbo.dim_user(user_id)
    );
END";

        public static void Load(string connectionString, string folder)
        {
            var dimPath = Path.Combine(folder, "dim_user.parquet");
            var factPath = Path.Combine(folder, "fact_events.parquet");

            using (var cn = new SqlConnection(connectionString))
            {
                cn.Open();
                using (var cmd = new SqlCommand(CreateDimUser, cn)) cmd.ExecuteNonQuery();
                using (var cmd = new SqlCommand(CreateFactEvents, cn)) cmd.ExecuteNonQuery();

                Truncate(cn, "dbo.dim_user");
                Truncate(cn, "dbo.fact_events");

                BulkInsert(cn, "dbo.dim_user", ReadParquet(dimPath));
                BulkInsert(cn, "dbo.fact_events", ReadParquet(factPath));
            }
        }

        private static void Truncate(SqlConnection cn, string table)
        {
            using (var cmd = new SqlCommand($"TRUNCATE TABLE {table}", cn)) cmd.ExecuteNonQuery();
        }

        private static DataTable ReadParquet(string path)
        {
            using (var fs = File.OpenRead(path))
            using (var reader = new ParquetReader(fs))
            {
                var dt = new DataTable();
                foreach (var f in reader.Schema.GetDataFields())
                    dt.Columns.Add(f.Name, GetTypeFor(f));

                for (int g = 0; g < reader.RowGroupCount; g++)
                {
                    using (var rg = reader.OpenRowGroupReader(g))
                    {
                        var cols = new DataColumn[reader.Schema.GetDataFields().Length];
                        var idx = 0;
                        foreach (var f in reader.Schema.GetDataFields())
                        {
                            cols[idx++] = rg.ReadColumn(f);
                        }
                        int rowCount = cols[0].Data.Length;
                        for (int r = 0; r < rowCount; r++)
                        {
                            var row = dt.NewRow();
                            for (int c = 0; c < cols.Length; c++)
                            {
                                row[c] = (cols[c].Data.GetValue(r) ?? DBNull.Value);
                            }
                            dt.Rows.Add(row);
                        }
                    }
                }
                return dt;
            }
        }

        private static Type GetTypeFor(DataField field)
        {
            var t = field.ClrType;
            if (t == typeof(DateTimeOffset)) return typeof(DateTimeOffset);
            if (t == typeof(int)) return typeof(int);
            if (t == typeof(double)) return typeof(double);
            if (t == typeof(string)) return typeof(string);
            return typeof(string);
        }

        private static void BulkInsert(SqlConnection cn, string table, DataTable dt)
        {
            using (var bulk = new SqlBulkCopy(cn))
            {
                bulk.DestinationTableName = table;
                foreach (DataColumn c in dt.Columns)
                    bulk.ColumnMappings.Add(c.ColumnName, c.ColumnName);
                bulk.WriteToServer(dt);
            }
        }
    }
}