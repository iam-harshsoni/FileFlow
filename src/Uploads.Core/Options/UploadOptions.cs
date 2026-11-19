namespace Uploads.Core.Options
{
    public class UploadOptions
    {
        public const string SectionName = "Upload";
        public long MaxFileSizeBytes { get; set; } = 5L * 1024 * 1024 * 1024;
        public int MaxFilesPerSubmit { get; set; } = 50;
        public string[] AllowedExtensions { get; set; } = [];
    }
}
