using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HelpDesk.Core.Models
{
    public class Equipment
    {
        public int Id { get; set; }
        public string InventoryNumber { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public bool IsDeleted { get; set; }
    }

    public class Employee
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public bool IsDeleted { get; set; }
    }

    public class Ticket
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public Priority Priority { get; set; }
        public TicketStatus Status { get; set; }
        public int EquipmentId { get; set; }
        public int AuthorId { get; set; }
        public int? AssigneeId { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset SlaDeadline { get; set; }
        public DateTimeOffset? ClosedAt { get; set; }
    }

    public class StatusHistory
    {
        public int Id { get; set; }
        public int TicketId { get; set; }
        public TicketStatus? OldStatus { get; set; }
        public TicketStatus NewStatus { get; set; }
        public int ChangedById { get; set; }
        public DateTimeOffset ChangedAt { get; set; }
        public string? Comment { get; set; }
    }

    public class Comment
    {
        public int Id { get; set; }
        public int TicketId { get; set; }
        public int AuthorId { get; set; }
        public string Text { get; set; } = string.Empty;
        public DateTimeOffset CreatedAt { get; set; }
    }
}
