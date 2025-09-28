using System.IO;
using Azure.Storage.Blobs;

namespace Edw.Etl
{
    public static class BlobUploader
    {
        public static void Upload(string connectionString, string container, string blobPath, string filePath)
        {
            var client = new BlobServiceClient(connectionString);
            var cont = client.GetBlobContainerClient(container);
            cont.CreateIfNotExists();
            var blob = cont.GetBlobClient(blobPath);
            using (var fs = File.OpenRead(filePath))
                blob.Upload(fs, overwrite: true);
        }
    }
}