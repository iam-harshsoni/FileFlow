namespace Uploads.Core.Options
{
    public class BlobStorageOptions
    {
        public const string SectionName = "BlobStorage";

        // Local development (Azurite) or key based access.
        public string? ConnectionString { get; set; }

        // Azure production. Uses Managed Identity, no keys in config.
        public string? AccountUrl { get; set; }

        public string QuarentineContainer { get; set; } = "quarentine";
        public string CleanContainer { get; set; } = "clean";
        public int SasMinutes { get; set; } = 15;
        public int BlockSizeBytes { get; set; } = 4 * 1024 * 1024;
    }
}
