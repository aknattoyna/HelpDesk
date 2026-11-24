using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using HelpDesk.Core.Models;

namespace HelpDesk.Core.Services
{
    public class SlaCalculator
    {
        public DateTimeOffset CalculateDeadline(DateTimeOffset createdAt, Priority priority)
        {
            return priority switch
            {
                Priority.Critical => createdAt.AddHours(4),
                Priority.High => createdAt.AddHours(8),
                Priority.Normal => createdAt.AddHours(24),
                Priority.Low => createdAt.AddHours(72),
                _ => throw new ArgumentOutOfRangeException(nameof(priority), "Неизвестный приоритет")
            };
        }

        public bool IsOverdue(Ticket ticket, DateTimeOffset currentTime)
        {
            if (ticket.Status is TicketStatus.Closed or TicketStatus.Cancelled)
                return false;

            return currentTime > ticket.SlaDeadline;
        }
    }
}
