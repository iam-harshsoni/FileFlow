namespace Uploads.Core.Options
{
    public class CleanUpOptions
    {
        public const string SectionName = "Cleanup";

        public int QuarentineRetentionHours { get; set; } = 24;
        public int OrphanGraceMinutes { get; set; } = 60;
    }
}
