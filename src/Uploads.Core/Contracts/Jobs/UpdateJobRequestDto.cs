using System.ComponentModel.DataAnnotations;

namespace Uploads.Core.Contracts.Jobs
{
    public class UpdateJobRequestDto
    {
        [Required, StringLength(200)]
        public string PartyName { get; set; } = default!;

        [MaxLength(200)]
        public List<CreateJobFileRequestDto> Files { get; set; } = new();
    }
}
