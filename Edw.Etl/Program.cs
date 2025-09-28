using System;
using System.IO;
using Microsoft.Extensions.Configuration;

namespace Edw.Etl
{
    internal class Program
    {
        static int Main(string[] args)
        {
            try
            {
                var cfg = new ConfigurationBuilder()
                    .SetBasePath(AppContext.BaseDirectory)
                    .AddJsonFile("appsettings.json", optional: true)
                    .AddEnvironmentVariables()
                    .Build();

                var rawPath = cfg["Paths:RawLogs"];
                var parquetOut = cfg["Paths:ParquetOut"];
                var storageConn = cfg["Azure:StorageConnectionString"];
                var container = cfg["Azure:BlobContainer"];
                var blobPath = cfg["Azure:BlobPath"];
                var sqlConn = cfg["AzureSql:ConnectionString"];

                Console.WriteLine("Transform -> Parquet...");
                Transformer.Run(rawPath, parquetOut);

                if (!string.IsNullOrWhiteSpace(storageConn))
                {
                    Console.WriteLine("Upload -> Azure Blob...");
                    BlobUploader.Upload(storageConn, container, blobPath, parquetOut);
                }

                if (!string.IsNullOrWhiteSpace(sqlConn))
                {
                    Console.WriteLine("Load -> Azure SQL...");
                    SqlLoader.Load(sqlConn, Path.GetDirectoryName(parquetOut));
                }

                Console.WriteLine("Done.");
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
                return 1;
            }
        }
    }
}