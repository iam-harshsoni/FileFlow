using Uploads.Core.Enums;

namespace Uploads.Core.Contracts.Jobs;

public sealed record JobDocumentResponseDto(
     Guid DocumentId,
     string FileName,
     string DocumentType,
     long SizeBytes,
     DocumentStatus Status);
