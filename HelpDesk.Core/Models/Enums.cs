using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HelpDesk.Core.Models
{
    public enum Priority
    {
        Low,
        Normal,
        High,
        Critical
    }

    public enum TicketStatus
    {
        New,
        InProgress,
        Resolved,
        Closed,
        Cancelled
    }
}
