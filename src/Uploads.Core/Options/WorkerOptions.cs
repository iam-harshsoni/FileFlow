namespace Uploads.Core.Options
{
    public class WorkerOptions
    {
        public const string SectionName = "Workers";

        public int VerifyWorkers { get; set; } = 4;
        public int ScanWorkers { get; set; } = 2;
        public int NotifyWorker { get; set; } = 2;

        // Uploaded but still not processed after this time: queue it again.
        public int StuckAfterMinutes { get; set; } = 10;

        // Still not finished after this time: give up and tell the user.
        public int GiveUpAfterMinutes { get; set; } = 120;
    }
}
