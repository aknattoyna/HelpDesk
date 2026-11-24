using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using HelpDesk.Core.Exceptions;
using HelpDesk.Core.Interfaces;
using HelpDesk.Core.Models;

namespace HelpDesk.Core.Services
{
    public class TicketStatistics
    {
        public int TotalCount { get; set; }
        public int OverdueCount { get; set; }
        public Dictionary<TicketStatus, int> CountByStatus { get; set; } = new();
    }

    public class TicketService
    {
        private readonly ITicketRepository _ticketRepo;
        private readonly IEmployeeRepository _employeeRepo;
        private readonly IEquipmentRepository _equipmentRepo;
        private readonly ICommentRepository _commentRepo;
        private readonly SlaCalculator _slaCalculator;
        private readonly StatusTransitionValidator _statusValidator;

        public TicketService(
            ITicketRepository ticketRepo,
            IEmployeeRepository employeeRepo,
            IEquipmentRepository equipmentRepo,
            ICommentRepository commentRepo,
            SlaCalculator slaCalculator,
            StatusTransitionValidator statusValidator)
        {
            _ticketRepo = ticketRepo;
            _employeeRepo = employeeRepo;
            _equipmentRepo = equipmentRepo;
            _commentRepo = commentRepo;
            _slaCalculator = slaCalculator;
            _statusValidator = statusValidator;
        }

        public async Task<Ticket> CreateTicketAsync(
            string title,
            string description,
            Priority priority,
            int equipmentId,
            int authorId,
            DateTimeOffset now)
        {
            if (string.IsNullOrWhiteSpace(title))
                throw new DomainException("Заголовок заявки не может быть пустым.");

            var equipment = await _equipmentRepo.GetByIdAsync(equipmentId);
            if (equipment == null || equipment.IsDeleted)
                throw new DomainException("Нельзя создать заявку: оборудование не найдено или списано.");

            var author = await _employeeRepo.GetByIdAsync(authorId);
            if (author == null || author.IsDeleted)
                throw new DomainException("Нельзя создать заявку: автор не найден или уволен.");

            var ticket = new Ticket
            {
                Title = title.Trim(),
                Description = description?.Trim() ?? string.Empty,
                Priority = priority,
                Status = TicketStatus.New,
                EquipmentId = equipmentId,
                AuthorId = authorId,
                CreatedAt = now,
                SlaDeadline = _slaCalculator.CalculateDeadline(now, priority)
            };

            ticket.Id = await _ticketRepo.AddAsync(ticket);
            return ticket;
        }

        public async Task AssignEmployeeAsync(int ticketId, int assigneeId)
        {
            var ticket = await _ticketRepo.GetByIdAsync(ticketId)
                ?? throw new NotFoundException($"Заявка #{ticketId} не найдена.");

            if (ticket.Status is TicketStatus.Closed or TicketStatus.Cancelled)
                throw new DomainException("Нельзя назначить исполнителя на закрытую или отменённую заявку.");

            var employee = await _employeeRepo.GetByIdAsync(assigneeId);
            if (employee == null || employee.IsDeleted)
                throw new DomainException("Выбранный сотрудник не найден или удалён.");

            ticket.AssigneeId = assigneeId;
            await _ticketRepo.UpdateAsync(ticket);
        }

        public async Task ChangeStatusAsync(
            int ticketId,
            TicketStatus newStatus,
            int changedById,
            DateTimeOffset now,
            string? comment = null)
        {
            var ticket = await _ticketRepo.GetByIdAsync(ticketId)
                ?? throw new NotFoundException($"Заявка #{ticketId} не найдена.");

            // 1. Проверяем допустимость перехода и наличие комментария при возврате
            _statusValidator.ValidateTransition(ticket.Status, newStatus, comment);

            // 2. По правилу задания: нельзя закрыть заявку без назначенного исполнителя
            if (newStatus == TicketStatus.Closed && ticket.AssigneeId == null)
                throw new DomainException("Нельзя закрыть заявку, пока не назначен исполнитель.");

            var oldStatus = ticket.Status;
            ticket.Status = newStatus;

            if (newStatus is TicketStatus.Closed or TicketStatus.Cancelled)
                ticket.ClosedAt = now;
            else
                ticket.ClosedAt = null;

            var history = new StatusHistory
            {
                TicketId = ticket.Id,
                OldStatus = oldStatus,
                NewStatus = newStatus,
                ChangedById = changedById,
                ChangedAt = now,
                Comment = comment
            };

            await _ticketRepo.UpdateStatusWithHistoryAsync(ticket, history);
        }

        public async Task AddCommentAsync(int ticketId, int authorId, string text, DateTimeOffset now)
        {
            if (string.IsNullOrWhiteSpace(text))
                throw new DomainException("Текст комментария не может быть пустым.");

            var ticket = await _ticketRepo.GetByIdAsync(ticketId)
                ?? throw new NotFoundException($"Заявка #{ticketId} не найдена.");

            var comment = new Comment
            {
                TicketId = ticket.Id,
                AuthorId = authorId,
                Text = text.Trim(),
                CreatedAt = now
            };

            await _commentRepo.AddAsync(comment);
        }

        public async Task<TicketStatistics> GetStatisticsAsync(DateTimeOffset now)
        {
            var tickets = await _ticketRepo.GetAllAsync();
            var stats = new TicketStatistics
            {
                TotalCount = tickets.Count,
                OverdueCount = tickets.Count(t => _slaCalculator.IsOverdue(t, now))
            };

            foreach (TicketStatus status in Enum.GetValues(typeof(TicketStatus)))
            {
                stats.CountByStatus[status] = tickets.Count(t => t.Status == status);
            }

            return stats;
        }
    }
}
