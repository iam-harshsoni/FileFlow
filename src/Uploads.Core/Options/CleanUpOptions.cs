namespace Uploads.Core.Options
{
    public class CleanupOptions
    {
        public const string SectionName = "Cleanup";

        public int QuarantineRetentionHours { get; set; } = 24;
        public int OrphanGraceMinutes { get; set; } = 60;
        public int MaxOrphanDeletesPerRun { get; set; } = 1000;
        public string TimeZone { get; set; } = "Asia/Kolkata";
    }
}
