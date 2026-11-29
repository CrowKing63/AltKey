using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;

namespace AltKey.Services;

public class ModelStore
{
    public string EnginePath => Path.Combine(PathResolver.DataDir, "engine", "llama-server.exe");

    public string ModelPath(string fileName) => Path.Combine(PathResolver.DataDir, "models", fileName);

    public string ManifestPath => Path.Combine(PathResolver.DataDir, "manifest.json");

    public async Task<bool> VerifySha256Async(string filePath, string expectedSha256)
    {
        await using var stream = File.OpenRead(filePath);
        var hash = await SHA256.HashDataAsync(stream);
        string actual = Convert.ToHexString(hash).ToLowerInvariant();
        return string.Equals(actual, expectedSha256.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    public async Task DownloadAsync(string url, string destinationPath, string expectedSha256,
        IProgress<double>? progress = null, CancellationToken ct = default)
    {
        string partPath = destinationPath + ".part";
        Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);

        using var httpClient = new HttpClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, url);

        long resumeFrom = 0;
        if (File.Exists(partPath))
        {
            resumeFrom = new FileInfo(partPath).Length;
            request.Headers.Add("Range", $"bytes={resumeFrom}-");
        }

        using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        if (response.StatusCode != HttpStatusCode.OK && response.StatusCode != HttpStatusCode.PartialContent)
            throw new InvalidOperationException($"다운로드 실패 (HTTP {(int)response.StatusCode}).");

        bool isResume = response.StatusCode == HttpStatusCode.PartialContent;
        long totalBytes = resumeFrom + (response.Content.Headers.ContentLength ?? 0);

        var fileStream = new FileStream(
            partPath, isResume ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.None);
        try
        {
            var contentStream = await response.Content.ReadAsStreamAsync(ct);
            var buffer = new byte[81920];
            long received = resumeFrom;
            int read;
            while ((read = await contentStream.ReadAsync(buffer.AsMemory(), ct)) > 0)
            {
                await fileStream.WriteAsync(buffer.AsMemory(0, read), ct);
                received += read;
                if (totalBytes > 0)
                    progress?.Report(Math.Min(100.0, received * 100.0 / totalBytes));
            }
            await fileStream.FlushAsync(ct);
        }
        finally
        {
            await fileStream.DisposeAsync();
        }

        if (!await VerifySha256Async(partPath, expectedSha256))
        {
            File.Delete(partPath);
            throw new InvalidOperationException("다운로드된 파일의 SHA-256이 일치하지 않습니다. (파일이 손상되었거나 잘못되었을 수 있음)");
        }

        File.Move(partPath, destinationPath, overwrite: true);
    }
}
