using System;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.DependencyInjection;

namespace AppTechCommerce.ProductImports;

public class GoogleDriveDownloader : ITransientDependency
{
    // Matches /file/d/{fileId}/  in share URLs
    private static readonly Regex FilePathRegex =
        new(@"/file/d/([^/?#]+)", RegexOptions.Compiled);

    // Matches ?id={fileId} or &id={fileId} in open/uc URLs
    private static readonly Regex QueryIdRegex =
        new(@"[?&]id=([^&]+)", RegexOptions.Compiled);

    private readonly IHttpClientFactory _httpClientFactory;

    public GoogleDriveDownloader(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    /// <summary>
    /// Downloads a publicly shared Google Drive file.
    /// Accepts a bare file ID or any Google Drive share URL.
    /// </summary>
    public async Task<(byte[] Bytes, string FileName)> DownloadAsync(
        string fileIdOrUrl,
        CancellationToken cancellationToken = default)
    {
        var fileId = ParseFileId(fileIdOrUrl);
        var client = _httpClientFactory.CreateClient(GoogleDriveHttpClientName.Name);

        // confirm=t bypasses the antivirus warning page for large files
        var url = $"https://drive.google.com/uc?export=download&id={Uri.EscapeDataString(fileId)}&confirm=t";

        using var response = await client.GetAsync(url, cancellationToken);

        if (!response.IsSuccessStatusCode)
            throw new BusinessException(AppTechCommerceDomainErrorCodes.GoogleDriveDownloadFailed)
                .WithData("FileId", fileId)
                .WithData("StatusCode", (int)response.StatusCode);

        // If Google returns HTML it means the file requires sign-in or the ID is wrong
        var contentType = response.Content.Headers.ContentType?.MediaType ?? string.Empty;
        if (contentType.StartsWith("text/html", StringComparison.OrdinalIgnoreCase))
            throw new BusinessException(AppTechCommerceDomainErrorCodes.GoogleDriveFileNotPublic)
                .WithData("FileId", fileId);

        var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        var fileName = response.Content.Headers.ContentDisposition?.FileNameStar
                    ?? response.Content.Headers.ContentDisposition?.FileName
                    ?? $"{fileId}.csv";

        return (bytes, fileName.Trim('"'));
    }

    private static string ParseFileId(string fileIdOrUrl)
    {
        var match = FilePathRegex.Match(fileIdOrUrl);
        if (match.Success) return match.Groups[1].Value;

        match = QueryIdRegex.Match(fileIdOrUrl);
        if (match.Success) return match.Groups[1].Value;

        // Assume it's already a bare file ID
        return fileIdOrUrl.Trim();
    }
}

public static class GoogleDriveHttpClientName
{
    public const string Name = "GoogleDrive";
}
