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
                throw new DomainException("Заголовок (Title) заявки не может быть пустым.");

            if (title.Trim().Length > 200)
                throw new DomainException("Заголовок (Title) не может превышать 200 символов.");

            if (description != null && description.Length > 2000)
                throw new DomainException("Описание (Description) не может превышать 2000 символов.");

            var equipment = await _equipmentRepo.GetByIdAsync(equipmentId);
            if (equipment == null || equipment.IsDeleted)
                throw new DomainException("Оборудование не найдено или списано.");

            var author = await _employeeRepo.GetByIdAsync(authorId);
            if (author == null || author.IsDeleted)
                throw new DomainException("Автор не найден или удалён.");

            var ticket = new Ticket
            {
                Title = title.Trim(),
                Description = description?.Trim() ?? string.Empty,
                Priority = priority,
                Status = TicketStatus.New,
                EquipmentId = equipmentId,
                AuthorId = authorId,
                CreatedAt = now,
                SlaDeadline = _slaCalculator.CalculateSlaDeadline(now, priority)
            };

            ticket.Id = await _ticketRepo.AddAsync(ticket);
            return ticket;
        }

        public async Task AssignExecutorAsync(int ticketId, int executorId)
        {
            var ticket = await _ticketRepo.GetByIdAsync(ticketId)
                ?? throw new NotFoundException($"Заявка #{ticketId} не найдена.");

            if (ticket.Status is TicketStatus.Closed or TicketStatus.Cancelled)
                throw new DomainException("Нельзя назначить исполнителя на закрытую или отменённую заявку.");

            var employee = await _employeeRepo.GetByIdAsync(executorId);
            if (employee == null || employee.IsDeleted)
                throw new DomainException("Выбранный сотрудник не найден или удалён.");

            ticket.AssigneeId = executorId;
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

            var historyList = await _ticketRepo.GetHistoryByTicketIdAsync(ticketId);

            _statusValidator.ValidateTransition(ticket.Status, newStatus);

            if (newStatus == TicketStatus.Closed && ticket.AssigneeId == null)
                throw new DomainException("Нельзя закрыть заявку, пока не назначен исполнитель.");

            var oldStatus = ticket.Status;
            ticket.Status = newStatus;
            ticket.ClosedAt = newStatus is TicketStatus.Closed or TicketStatus.Cancelled ? now : null;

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

        public async Task<List<Ticket>> GetOverdueTicketsAsync(DateTimeOffset now)
        {
            var tickets = await _ticketRepo.GetAllAsync();
            return tickets.Where(t => _slaCalculator.IsOverdue(t, now)).ToList();
        }

        public async Task SoftDeleteEmployeeAsync(int employeeId)
        {
            var employee = await _employeeRepo.GetByIdAsync(employeeId)
                ?? throw new NotFoundException($"Сотрудник #{employeeId} не найден.");

            var tickets = await _ticketRepo.GetAllAsync();
            bool hasActiveTickets = tickets.Any(t =>
                t.AssigneeId == employeeId &&
                t.Status is not (TicketStatus.Closed or TicketStatus.Cancelled));

            if (hasActiveTickets)
                throw new DomainException("Нельзя удалить сотрудника, на которого назначены незакрытые заявки.");

            await _employeeRepo.SoftDeleteAsync(employeeId);
        }

        public async Task AddCommentAsync(int ticketId, int authorId, string text, DateTimeOffset now)
        {
            if (string.IsNullOrWhiteSpace(text))
                throw new DomainException("Текст комментария не может быть пустым.");

            var ticket = await _ticketRepo.GetByIdAsync(ticketId)
                ?? throw new NotFoundException($"Заявка #{ticketId} не найдена.");

            await _commentRepo.AddAsync(new Comment
            {
                TicketId = ticket.Id,
                AuthorId = authorId,
                Text = text.Trim(),
                CreatedAt = now
            });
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
                //stats.CountByStatus[status] = tickets.Count(t => t.Status == status);
                var count = tickets.Count(t => t.Status == status);
                stats.CountByStatus[status] = count;
            }

            return stats;
        }
    }
}
