using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;

namespace Uploads.Core.Entities
{
    public class Job
    {
        public Guid Id { get; set; }
        public string JobNo { get; set; } = default!;
        public string PartyName { get; set; } = default!;

        // Used later to send SignalR notification to the right user.
        public string CreatedByUserId { get; set; } = default!;
        public DateTime CreatedAtUtc { get; set; }

        public List<JobDocument> Documents { get; set; } = new();
    }
}
