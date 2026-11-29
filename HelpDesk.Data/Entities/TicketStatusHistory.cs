using System;
using System.Collections.Generic;

namespace HelpDesk.Data.Entities;

public partial class TicketStatusHistory
{
    public int Id { get; set; }

    public int TicketId { get; set; }

    public string? OldStatus { get; set; }

    public string NewStatus { get; set; } = null!;

    public int ChangedById { get; set; }

    public DateTime ChangedAt { get; set; }

    public string? Comment { get; set; }

    public virtual Employee ChangedBy { get; set; } = null!;

    public virtual Ticket Ticket { get; set; } = null!;
}
