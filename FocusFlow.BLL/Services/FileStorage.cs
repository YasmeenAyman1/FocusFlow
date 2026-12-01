using FocusFlow.BLL.DTOs;
using FocusFlow.BLL.Interfaces;
using FocusFlow.BLL.Options;
using Microsoft.Extensions.Options;

namespace FocusFlow.BLL.Services;

public class FileStorage : IFileStorage
{
    private static readonly Dictionary<string, string> ContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["pdf"] = "application/pdf",
        ["docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        ["pptx"] = "application/vnd.openxmlformats-officedocument.presentationml.presentation",
        ["xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        ["txt"] = "text/plain",
        ["png"] = "image/png",
        ["jpg"] = "image/jpeg",
        ["jpeg"] = "image/jpeg"
    };

    private readonly string _root;

    public FileStorage(IOptions<FileStorageOptions> options)
    {
        _root = Path.GetFullPath(options.Value.RootPath);
        Directory.CreateDirectory(_root);
    }

    public async Task<string> SaveLibraryFileAsync(int userId, FileUpload upload, CancellationToken cancellationToken = default)
    {
        var extension = GetExtension(upload.FileName);
        var relative = $"library/{userId}/{Guid.NewGuid():N}{extension}";
        var absolute = GetAbsolutePath(relative);
        Directory.CreateDirectory(Path.GetDirectoryName(absolute)!);
        await using var stream = new FileStream(absolute, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        await upload.Content.CopyToAsync(stream, cancellationToken);
        return relative;
    }

    public async Task<string> SaveAvatarAsync(int userId, FileUpload upload, CancellationToken cancellationToken = default)
    {
        var extension = GetExtension(upload.FileName);
        var relative = $"avatars/{userId}{extension}";
        var absolute = GetAbsolutePath(relative);
        Directory.CreateDirectory(Path.GetDirectoryName(absolute)!);

        foreach (var existing in Directory.GetFiles(Path.GetDirectoryName(absolute)!, $"{userId}.*"))
        {
            if (!string.Equals(existing, absolute, StringComparison.OrdinalIgnoreCase))
            {
                File.Delete(existing);
            }
        }

        await using var stream = new FileStream(absolute, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        await upload.Content.CopyToAsync(stream, cancellationToken);
        return relative;
    }

    public Task DeleteAsync(string relativePath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return Task.CompletedTask;
        }

        var absolute = GetAbsolutePath(relativePath);
        if (File.Exists(absolute))
        {
            File.Delete(absolute);
        }

        return Task.CompletedTask;
    }

    public Task<FileDownloadResult?> OpenReadAsync(string relativePath, string contentType, string fileName, CancellationToken cancellationToken = default)
    {
        var absolute = GetAbsolutePath(relativePath);
        if (!File.Exists(absolute))
        {
            return Task.FromResult<FileDownloadResult?>(null);
        }

        Stream stream = new FileStream(absolute, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
        return Task.FromResult<FileDownloadResult?>(new FileDownloadResult(stream, contentType, fileName));
    }

    public string GetContentType(string fileName)
    {
        var extension = GetExtension(fileName).TrimStart('.');
        return ContentTypes.GetValueOrDefault(extension, "application/octet-stream");
    }

    public string GetAbsolutePath(string relativePath)
    {
        var normalized = relativePath.Replace('\\', '/').TrimStart('/');
        var absolute = Path.GetFullPath(Path.Combine(_root, normalized));
        var rootWithSeparator = _root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!absolute.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Invalid file path.");
        }

        return absolute;
    }

    private static string GetExtension(string fileName)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        return extension.Length <= 10 ? extension : string.Empty;
    }
}
