using System.ComponentModel.DataAnnotations;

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
}
