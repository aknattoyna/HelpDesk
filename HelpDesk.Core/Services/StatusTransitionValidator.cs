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
        public bool CanTransition(TicketStatus current, TicketStatus next)
        {
            return (current, next) switch
            {
                (TicketStatus.New, TicketStatus.InProgress) => true,
                (TicketStatus.New, TicketStatus.Cancelled) => true,

                (TicketStatus.InProgress, TicketStatus.Resolved) => true,
                (TicketStatus.InProgress, TicketStatus.Cancelled) => true,

                (TicketStatus.Resolved, TicketStatus.Closed) => true,
                (TicketStatus.Resolved, TicketStatus.InProgress) => true,

                _ => false
            };
        }

        public void ValidateTransition(TicketStatus current, TicketStatus next, string? comment = null)
        {
            if (!CanTransition(current, next))
            {
                throw new DomainException($"Недопустимый переход статуса из '{current}' в '{next}'.");
            }

            // возврат из Resolved в InProgress требует обязательного комментария
            if (current == TicketStatus.Resolved && next == TicketStatus.InProgress && string.IsNullOrWhiteSpace(comment))
            {
                throw new DomainException("При возврате решённой заявки в работу необходимо указать комментарий.");
            }
        }
    }
}
