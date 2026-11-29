using HelpDesk.Core.Interfaces;
using HelpDesk.Core.Models;
using HelpDesk.Data.Entities;
using Microsoft.EntityFrameworkCore;

using CoreTicket = HelpDesk.Core.Models.Ticket;
using CoreEmployee = HelpDesk.Core.Models.Employee;
using CoreEquipment = HelpDesk.Core.Models.Equipment;
using CoreStatusHistory = HelpDesk.Core.Models.StatusHistory;
using CoreComment = HelpDesk.Core.Models.Comment;

using DbTicket = HelpDesk.Data.Entities.Ticket;
using DbEmployee = HelpDesk.Data.Entities.Employee;
using DbEquipment = HelpDesk.Data.Entities.Equipment;
using DbStatusHistory = HelpDesk.Data.Entities.TicketStatusHistory;
using DbComment = HelpDesk.Data.Entities.Comment;

namespace HelpDesk.Data.Repositories
{
    public class EfTicketRepository : ITicketRepository
    {
        private readonly HelpDeskDbContext _db;
        public EfTicketRepository(HelpDeskDbContext db) => _db = db;

        public async Task<List<CoreTicket>> GetAllAsync()
        {
            var items = await _db.Tickets.AsNoTracking().OrderByDescending(t => t.Id).ToListAsync();
            return items.Select(MapToCore).ToList();
        }

        public async Task<CoreTicket?> GetByIdAsync(int id)
        {
            var entity = await _db.Tickets.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id);
            return entity == null ? null : MapToCore(entity);
        }

        public async Task<int> AddAsync(CoreTicket ticket)
        {
            var entity = new DbTicket
            {
                Title = ticket.Title,
                Description = ticket.Description,
                Priority = ticket.Priority.ToString(),
                Status = ticket.Status.ToString(),
                EquipmentId = ticket.EquipmentId,
                AuthorId = ticket.AuthorId,
                AssigneeId = ticket.AssigneeId,
                CreatedAt = ticket.CreatedAt.UtcDateTime,
                SlaDeadline = ticket.SlaDeadline.UtcDateTime,
                ClosedAt = ticket.ClosedAt?.UtcDateTime
            };

            _db.Tickets.Add(entity);
            await _db.SaveChangesAsync();
            return entity.Id;
        }

        public async Task UpdateAsync(CoreTicket ticket)
        {
            var entity = await _db.Tickets.FirstOrDefaultAsync(t => t.Id == ticket.Id);
            if (entity == null) return;

            entity.Title = ticket.Title;
            entity.Description = ticket.Description;
            entity.Priority = ticket.Priority.ToString();
            entity.Status = ticket.Status.ToString();
            entity.EquipmentId = ticket.EquipmentId;
            entity.AssigneeId = ticket.AssigneeId;
            entity.ClosedAt = ticket.ClosedAt?.UtcDateTime;

            await _db.SaveChangesAsync();
        }

        public async Task UpdateStatusWithHistoryAsync(CoreTicket ticket, CoreStatusHistory historyEntry)
        {
            await using var tx = await _db.Database.BeginTransactionAsync();
            try
            {
                var entity = await _db.Tickets.FirstOrDefaultAsync(t => t.Id == ticket.Id);
                if (entity != null)
                {
                    entity.Status = ticket.Status.ToString();
                    entity.ClosedAt = ticket.ClosedAt?.UtcDateTime;
                }

                _db.TicketStatusHistories.Add(new DbStatusHistory
                {
                    TicketId = historyEntry.TicketId,
                    OldStatus = historyEntry.OldStatus?.ToString(),
                    NewStatus = historyEntry.NewStatus.ToString(),
                    ChangedById = historyEntry.ChangedById,
                    ChangedAt = historyEntry.ChangedAt.UtcDateTime,
                    Comment = historyEntry.Comment
                });

                await _db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }
        }

        public async Task<List<CoreStatusHistory>> GetHistoryByTicketIdAsync(int ticketId)
        {
            var items = await _db.TicketStatusHistories
                .AsNoTracking()
                .Where(h => h.TicketId == ticketId)
                .OrderBy(h => h.ChangedAt)
                .ToListAsync();

            return items.Select(h => new CoreStatusHistory
            {
                Id = h.Id,
                TicketId = h.TicketId,
                OldStatus = string.IsNullOrEmpty(h.OldStatus) ? null : Enum.Parse<TicketStatus>(h.OldStatus),
                NewStatus = Enum.Parse<TicketStatus>(h.NewStatus),
                ChangedById = h.ChangedById,
                ChangedAt = new DateTimeOffset(DateTime.SpecifyKind(h.ChangedAt, DateTimeKind.Utc)),
                Comment = h.Comment
            }).ToList();
        }

        private static CoreTicket MapToCore(DbTicket e) => new()
        {
            Id = e.Id,
            Title = e.Title,
            Description = e.Description,
            Priority = Enum.Parse<Priority>(e.Priority),
            Status = Enum.Parse<TicketStatus>(e.Status),
            EquipmentId = e.EquipmentId,
            AuthorId = e.AuthorId,
            AssigneeId = e.AssigneeId,
            CreatedAt = new DateTimeOffset(DateTime.SpecifyKind(e.CreatedAt, DateTimeKind.Utc)),
            SlaDeadline = new DateTimeOffset(DateTime.SpecifyKind(e.SlaDeadline, DateTimeKind.Utc)),
            ClosedAt = e.ClosedAt.HasValue ? new DateTimeOffset(DateTime.SpecifyKind(e.ClosedAt.Value, DateTimeKind.Utc)) : null
        };
    }

    public class EfEmployeeRepository : IEmployeeRepository
    {
        private readonly HelpDeskDbContext _db;
        public EfEmployeeRepository(HelpDeskDbContext db) => _db = db;

        public async Task<List<CoreEmployee>> GetActiveAsync() =>
            await _db.Employees
                .AsNoTracking()
                .Where(e => !e.IsDeleted)
                .OrderBy(e => e.FullName)
                .Select(e => new CoreEmployee
                {
                    Id = e.Id,
                    FullName = e.FullName,
                    Department = e.Department,
                    Email = e.Email,
                    IsDeleted = e.IsDeleted
                }).ToListAsync();

        public async Task<CoreEmployee?> GetByIdAsync(int id)
        {
            var e = await _db.Employees.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            return e == null ? null : new CoreEmployee { Id = e.Id, FullName = e.FullName, Department = e.Department, Email = e.Email, IsDeleted = e.IsDeleted };
        }

        public async Task SoftDeleteAsync(int id)
        {
            var e = await _db.Employees.FirstOrDefaultAsync(x => x.Id == id);
            if (e != null) { e.IsDeleted = true; await _db.SaveChangesAsync(); }
        }
    }

    public class EfEquipmentRepository : IEquipmentRepository
    {
        private readonly HelpDeskDbContext _db;
        public EfEquipmentRepository(HelpDeskDbContext db) => _db = db;

        public async Task<List<CoreEquipment>> GetActiveAsync() =>
            await _db.Equipment
                .AsNoTracking()
                .Where(e => !e.IsDeleted)
                .OrderBy(e => e.Name)
                .Select(e => new CoreEquipment
                {
                    Id = e.Id,
                    InventoryNumber = e.InventoryNumber,
                    Name = e.Name,
                    Location = e.Location,
                    IsDeleted = e.IsDeleted
                }).ToListAsync();

        public async Task<CoreEquipment?> GetByIdAsync(int id)
        {
            var e = await _db.Equipment.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            return e == null ? null : new CoreEquipment { Id = e.Id, InventoryNumber = e.InventoryNumber, Name = e.Name, Location = e.Location, IsDeleted = e.IsDeleted };
        }

        public async Task SoftDeleteAsync(int id)
        {
            var e = await _db.Equipment.FirstOrDefaultAsync(x => x.Id == id);
            if (e != null) { e.IsDeleted = true; await _db.SaveChangesAsync(); }
        }
    }

    public class EfCommentRepository : ICommentRepository
    {
        private readonly HelpDeskDbContext _db;
        public EfCommentRepository(HelpDeskDbContext db) => _db = db;

        public async Task<List<CoreComment>> GetByTicketIdAsync(int ticketId) =>
            await _db.Comments
                .AsNoTracking()
                .Where(c => c.TicketId == ticketId)
                .OrderBy(c => c.CreatedAt)
                .Select(c => new CoreComment
                {
                    Id = c.Id,
                    TicketId = c.TicketId,
                    AuthorId = c.AuthorId,
                    Text = c.Text,
                    CreatedAt = new DateTimeOffset(DateTime.SpecifyKind(c.CreatedAt, DateTimeKind.Utc))
                }).ToListAsync();

        public async Task AddAsync(CoreComment comment)
        {
            _db.Comments.Add(new DbComment
            {
                TicketId = comment.TicketId,
                AuthorId = comment.AuthorId,
                Text = comment.Text,
                CreatedAt = comment.CreatedAt.UtcDateTime
            });
            await _db.SaveChangesAsync();
        }
    }
}
