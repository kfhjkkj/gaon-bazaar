using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

namespace GaonBazaar.Api.Services;

public interface IImageStorage
{
    Task<string> UploadAsync(Stream content, string contentType, string extension, CancellationToken cancellationToken);
}

public sealed class AzureBlobImageStorage(IConfiguration configuration) : IImageStorage
{
    public async Task<string> UploadAsync(Stream content, string contentType, string extension, CancellationToken cancellationToken)
    {
        var connectionString = configuration["AzureBlob:ConnectionString"];
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("AzureBlob:ConnectionString must be configured before image uploads are enabled.");

        var containerName = configuration["AzureBlob:Container"] ?? "gaon-bazaar-images";
        var container = new BlobContainerClient(connectionString, containerName);
        await container.CreateIfNotExistsAsync(PublicAccessType.Blob, cancellationToken: cancellationToken);

        var blob = container.GetBlobClient($"{Guid.NewGuid():N}{extension}");
        await blob.UploadAsync(content, new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders { ContentType = contentType }
        }, cancellationToken);
        return blob.Uri.ToString();
    }
}
