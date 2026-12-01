namespace FocusFlow.BLL.DTOs;

public record LibraryItemDto(int ItemId, string Name, string FileType, long FileSize, DateTime UploadedAt, string DownloadUrl);
public record RenameLibraryItemRequest(string Name);
public record FileUpload(string FileName, string ContentType, long Length, Stream Content);
public record FileDownloadResult(Stream Content, string ContentType, string FileName);
