using System.ComponentModel.DataAnnotations;
using Uploads.Core.Enums;

namespace Uploads.Core.Contracts.Jobs
{
    public class CreateJobRequestDto
    {
        [Required, StringLength(50)]
        public string JobNo { get; set; } = default!;

        [Required, StringLength(200)]
        public string PartyName { get; set; } = default!;

        [MaxLength(200)]
        public List<CreateJobFileRequestDto> Files { get; set; } = new();
    }

    public class CreateJobFileRequestDto
    {
        [Required, StringLength(50)]
        public string ClientRef { get; set; } = default!; // Local id from Angular. Echoed back so the client can match files.

        [Required, StringLength(260)]
        public string FileName { get; set; } = default!;

        [StringLength(150)]
        public string? ContentType { get; set; } // Browsers send empty type for unknown files. We handle that in the service.

        [Range(1, long.MaxValue)]
        public long SizeBytes { get; set; }

        [Required, EnumDataType(typeof(DocumentType))]
        public DocumentType? DocumentType { get; set; } // Nullable on purpose: a missing value must fail, not become the first enum item.

    }
}
