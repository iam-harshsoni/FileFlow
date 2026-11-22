namespace Uploads.Core.Enums;

public static class DocumentStatuses
{
    // Nothing more will happen to these documents;
    public static readonly DocumentStatus[] Final = [DocumentStatus.Clean, DocumentStatus.Infected, DocumentStatus.Failed, DocumentStatus.Expired];

    // In quarantine and handled by the worker
    public static readonly DocumentStatus[] Processing = [DocumentStatus.Uploaded, DocumentStatus.Scanning];

    // The browser has not finished sending the file.
    public static readonly DocumentStatus[] NotUploaded = [DocumentStatus.Pending, DocumentStatus.Uploading];
}
