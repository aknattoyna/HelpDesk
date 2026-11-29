using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using HelpDesk.Core.Exceptions;
using HelpDesk.Core.Models;

namespace HelpDesk.Core.Services
{
    public class StatusTransitionValidator
    {
        public bool IsTransitionAllowed(TicketStatus from, TicketStatus to)
        {
            return (from, to) switch
            {
                (TicketStatus.New, TicketStatus.InProgress) => true,
                (TicketStatus.New, TicketStatus.Cancelled) => true,

                (TicketStatus.InProgress, TicketStatus.Resolved) => true,
                (TicketStatus.InProgress, TicketStatus.Cancelled) => true,

                (TicketStatus.Resolved, TicketStatus.Closed) => true,

                _ => false
            };
        }

        public void ValidateTransition(TicketStatus from, TicketStatus to)
        {
            if (!IsTransitionAllowed(from, to))
            {
                throw new DomainException($"Недопустимый переход статуса из '{from}' в '{to}'.");
            }
        }
    }
}
