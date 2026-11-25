namespace Uploads.Core.Enums
{
    public enum DocumentStatus
    {
        Pending   = 0,
        Uploading = 1,
        Uploaded  = 2,
        Scanning  = 3,
        Clean     = 4,
        Infected  = 5,
        Failed    = 6,
        Expired   = 7
    }
}
