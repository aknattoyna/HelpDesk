using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using HelpDesk.Core.Exceptions;
using HelpDesk.Core.Interfaces;
using HelpDesk.Core.Models;
using HelpDesk.Core.Services;
using Xunit;

namespace HelpDesk.Tests.Unit
{
    #region In-Memory Fakes (Изолированные заглушки БД)
    public class FakeTicketRepository : ITicketRepository
    {
        public List<Ticket> Tickets { get; } = new();
        public List<StatusHistory> History { get; } = new();
        private int _nextId = 1;

        public Task<List<Ticket>> GetAllAsync() => Task.FromResult(Tickets.ToList());
        public Task<Ticket?> GetByIdAsync(int id) => Task.FromResult(Tickets.FirstOrDefault(t => t.Id == id));

        public Task<int> AddAsync(Ticket ticket)
        {
            ticket.Id = _nextId++;
            Tickets.Add(ticket);
            return Task.FromResult(ticket.Id);
        }

        public Task UpdateAsync(Ticket ticket)
        {
            var idx = Tickets.FindIndex(t => t.Id == ticket.Id);
            if (idx >= 0) Tickets[idx] = ticket;
            return Task.CompletedTask;
        }

        public Task UpdateStatusWithHistoryAsync(Ticket ticket, StatusHistory historyEntry)
        {
            var idx = Tickets.FindIndex(t => t.Id == ticket.Id);
            if (idx >= 0) Tickets[idx] = ticket;
            History.Add(historyEntry);
            return Task.CompletedTask;
        }

        public Task<List<StatusHistory>> GetHistoryByTicketIdAsync(int ticketId) =>
            Task.FromResult(History.Where(h => h.TicketId == ticketId).ToList());
    }

    public class FakeEmployeeRepository : IEmployeeRepository
    {
        public List<Employee> Employees { get; } = new();
        public Task<List<Employee>> GetActiveAsync() => Task.FromResult(Employees.Where(e => !e.IsDeleted).ToList());
        public Task<Employee?> GetByIdAsync(int id) => Task.FromResult(Employees.FirstOrDefault(e => e.Id == id));
        public Task SoftDeleteAsync(int id)
        {
            var emp = Employees.FirstOrDefault(e => e.Id == id);
            if (emp != null) emp.IsDeleted = true;
            return Task.CompletedTask;
        }
    }

    public class FakeEquipmentRepository : IEquipmentRepository
    {
        public List<Equipment> Items { get; } = new();
        public Task<List<Equipment>> GetActiveAsync() => Task.FromResult(Items.Where(e => !e.IsDeleted).ToList());
        public Task<Equipment?> GetByIdAsync(int id) => Task.FromResult(Items.FirstOrDefault(e => e.Id == id));
        public Task SoftDeleteAsync(int id)
        {
            var item = Items.FirstOrDefault(e => e.Id == id);
            if (item != null) item.IsDeleted = true;
            return Task.CompletedTask;
        }
    }

    public class FakeCommentRepository : ICommentRepository
    {
        public List<Comment> Comments { get; } = new();
        public Task<List<Comment>> GetByTicketIdAsync(int ticketId) =>
            Task.FromResult(Comments.Where(c => c.TicketId == ticketId).ToList());
        public Task AddAsync(Comment comment)
        {
            Comments.Add(comment);
            return Task.CompletedTask;
        }
    }

    #endregion

    public class SlaCalculatorTests
    {
        private readonly SlaCalculator _calculator = new();

        [Theory]
        [InlineData(Priority.Critical, 4)]
        [InlineData(Priority.High, 8)]
        [InlineData(Priority.Normal, 24)]
        [InlineData(Priority.Low, 72)]
        public void CalculateSlaDeadline_KnownPriority_ReturnsExpectedHoursOffset(Priority priority, int expectedHours)
        {
            // Arrange
            var createdAt = new DateTimeOffset(2026, 11, 30, 10, 0, 0, TimeSpan.Zero);

            // Act
            var deadline = _calculator.CalculateSlaDeadline(createdAt, priority);

            // Assert
            Assert.Equal(createdAt.AddHours(expectedHours), deadline);
        }

        [Fact]
        public void IsOverdue_ActiveTicketPastDeadline_ReturnsTrue()
        {
            // Arrange
            var now = new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);
            var ticket = new Ticket { Status = TicketStatus.InProgress, SlaDeadline = now.AddMinutes(-1) };

            // Act
            var result = _calculator.IsOverdue(ticket, now);

            // Assert
            Assert.True(result);
        }

        [Theory]
        [InlineData(TicketStatus.Closed)]
        [InlineData(TicketStatus.Cancelled)]
        public void IsOverdue_FinishedTicketPastDeadline_ReturnsFalse(TicketStatus status)
        {
            // Arrange
            var now = new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);
            var ticket = new Ticket { Status = status, SlaDeadline = now.AddDays(-5) };

            // Act
            var result = _calculator.IsOverdue(ticket, now);

            // Assert
            Assert.False(result);
        }
    }

    public class StatusTransitionValidatorTests
    {
        private readonly StatusTransitionValidator _validator = new();

        public static IEnumerable<object[]> TransitionMatrixData =>
            new List<object[]>
            {
            new object[] { TicketStatus.New, TicketStatus.InProgress, true },
            new object[] { TicketStatus.New, TicketStatus.Cancelled, true },
            new object[] { TicketStatus.New, TicketStatus.Closed, false },
            new object[] { TicketStatus.InProgress, TicketStatus.Resolved, true },
            new object[] { TicketStatus.InProgress, TicketStatus.Cancelled, true },
            new object[] { TicketStatus.Resolved, TicketStatus.Closed, true },
            new object[] { TicketStatus.Resolved, TicketStatus.InProgress, false },
            new object[] { TicketStatus.Closed, TicketStatus.InProgress, false },
            new object[] { TicketStatus.Cancelled, TicketStatus.New, false }
            };

        [Theory]
        [MemberData(nameof(TransitionMatrixData))]
        public void IsTransitionAllowed_TransitionMatrix_ReturnsExpectedResult(TicketStatus from, TicketStatus to, bool expected)
        {
            // Act
            var actual = _validator.IsTransitionAllowed(from, to);

            // Assert
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void ValidateTransition_InvalidTransition_ThrowsDomainExceptionWithMessage()
        {
            // Act & Assert
            var ex = Assert.Throws<DomainException>(() =>
                _validator.ValidateTransition(TicketStatus.Closed, TicketStatus.New));
            Assert.Contains("Недопустимый переход", ex.Message);
        }
    }

    public class TicketServiceTests
    {
        private readonly FakeTicketRepository _tickets = new();
        private readonly FakeEmployeeRepository _employees = new();
        private readonly FakeEquipmentRepository _equipment = new();
        private readonly FakeCommentRepository _comments = new();
        private readonly TicketService _service;
        private readonly DateTimeOffset _now = new(2026, 11, 30, 10, 0, 0, TimeSpan.Zero);

        public TicketServiceTests()
        {
            _employees.Employees.Add(new Employee { Id = 1, FullName = "Автор", Department = "Бух", Email = "a@test.ru", IsDeleted = false });
            _employees.Employees.Add(new Employee { Id = 2, FullName = "Исполнитель", Department = "ИТ", Email = "b@test.ru", IsDeleted = false });
            _employees.Employees.Add(new Employee { Id = 3, FullName = "Уволенный", Department = "ИТ", Email = "c@test.ru", IsDeleted = true });

            _equipment.Items.Add(new Equipment { Id = 1, InventoryNumber = "001", Name = "Принтер", Location = "Каб 1", IsDeleted = false });
            _equipment.Items.Add(new Equipment { Id = 2, InventoryNumber = "002", Name = "Списан", Location = "Склад", IsDeleted = true });

            _service = new TicketService(_tickets, _employees, _equipment, _comments, new SlaCalculator(), new StatusTransitionValidator());
        }

        [Fact]
        public async Task CreateTicketAsync_ValidData_CreatesNewTicketWithSla()
        {
            // Act
            var ticket = await _service.CreateTicketAsync("Поломка", "Описание", Priority.High, 1, 1, _now);

            // Assert
            Assert.Equal(TicketStatus.New, ticket.Status);
            Assert.Equal(_now.AddHours(8), ticket.SlaDeadline);
            Assert.Single(_tickets.Tickets);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public async Task CreateTicketAsync_EmptyTitle_ThrowsDomainExceptionWithMessage(string badTitle)
        {
            // Act & Assert
            var ex = await Assert.ThrowsAsync<DomainException>(() =>
                _service.CreateTicketAsync(badTitle, "Описание", Priority.Normal, 1, 1, _now));
            Assert.Contains("Title", ex.Message);
        }

        [Fact]
        public async Task CreateTicketAsync_TitleOver200Chars_ThrowsDomainExceptionWithMessage()
        {
            // Arrange
            var longTitle = new string('A', 201);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<DomainException>(() =>
                _service.CreateTicketAsync(longTitle, "Описание", Priority.Normal, 1, 1, _now));
            Assert.Contains("200", ex.Message);
        }

        [Fact]
        public async Task CreateTicketAsync_DeletedEquipment_ThrowsDomainExceptionWithMessage()
        {
            // Act & Assert
            var ex = await Assert.ThrowsAsync<DomainException>(() =>
                _service.CreateTicketAsync("Заявка", "Описание", Priority.Normal, 2, 1, _now));
            Assert.Contains("Оборудование", ex.Message);
        }

        [Fact]
        public async Task AssignExecutorAsync_DeletedEmployee_ThrowsDomainExceptionWithMessage()
        {
            // Arrange
            var ticket = await _service.CreateTicketAsync("Заявка", "", Priority.Low, 1, 1, _now);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<DomainException>(() =>
                _service.AssignExecutorAsync(ticket.Id, 3));
            Assert.Contains("сотрудник", ex.Message);
        }

        [Fact]
        public async Task ChangeStatusAsync_CloseWithoutAssignee_ThrowsDomainExceptionWithMessage()
        {
            // Arrange
            var ticket = await _service.CreateTicketAsync("Заявка", "", Priority.Normal, 1, 1, _now);
            await _service.ChangeStatusAsync(ticket.Id, TicketStatus.InProgress, 2, _now);
            await _service.ChangeStatusAsync(ticket.Id, TicketStatus.Resolved, 2, _now);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<DomainException>(() =>
                _service.ChangeStatusAsync(ticket.Id, TicketStatus.Closed, 2, _now));
            Assert.Contains("исполнитель", ex.Message);
        }

        [Fact]
        public async Task ChangeStatusAsync_ValidCloseWithAssignee_SetsClosedAtAndWritesHistory()
        {
            // Arrange
            var ticket = await _service.CreateTicketAsync("Заявка", "", Priority.Normal, 1, 1, _now);
            await _service.AssignExecutorAsync(ticket.Id, 2);
            await _service.ChangeStatusAsync(ticket.Id, TicketStatus.InProgress, 2, _now.AddMinutes(10));
            await _service.ChangeStatusAsync(ticket.Id, TicketStatus.Resolved, 2, _now.AddMinutes(20));
            // Act
            await _service.ChangeStatusAsync(ticket.Id, TicketStatus.Closed, 1, _now.AddMinutes(30), "Принято");
            // Assert
            var updated = await _tickets.GetByIdAsync(ticket.Id);
            Assert.Equal(TicketStatus.Closed, updated!.Status);
            Assert.Equal(_now.AddMinutes(30), updated.ClosedAt);
            Assert.Equal(3, _tickets.History.Count);
        }
        [Fact]
        public async Task SoftDeleteEmployeeAsync_WithActiveTickets_ThrowsDomainExceptionWithMessage()
        {
            // Arrange
            var ticket = await _service.CreateTicketAsync("Заявка", "", Priority.Normal, 1, 1, _now);
            await _service.AssignExecutorAsync(ticket.Id, 2);
            // Act & Assert
            var ex = await Assert.ThrowsAsync<DomainException>(() =>
    _service.SoftDeleteEmployeeAsync(2));
            Assert.Contains("незакрытые заявки", ex.Message);
        }
        [Fact]
        public async Task SoftDeleteEmployeeAsync_WithoutActiveTickets_MarksEmployeeDeleted()
        {
            // Act
            await _service.SoftDeleteEmployeeAsync(2);
            // Assert
            var emp = await _employees.GetByIdAsync(2);
            Assert.True(emp!.IsDeleted);
        }
        [Fact]
        public async Task AddCommentAsync_EmptyText_ThrowsDomainExceptionWithMessage()
        {
            // Arrange
            var ticket = await _service.CreateTicketAsync("Заявка", "", Priority.Normal, 1, 1, _now);
            // Act & Assert
            var ex = await Assert.ThrowsAsync<DomainException>(() =>
    _service.AddCommentAsync(ticket.Id, 1, "   ", _now));
            Assert.Contains("комментария", ex.Message);
        }
        [Fact]
        public async Task GetStatisticsAsync_MixedTickets_ReturnsCorrectTotalsAndOverdueCount()
        {
            // Arrange
            await _service.CreateTicketAsync("Активная просроченная", "", Priority.Critical, 1, 1, _now.AddHours(-10));
            var t2 = await _service.CreateTicketAsync("Активная в срок", "", Priority.Low, 1, 1, _now);
            await _service.ChangeStatusAsync(t2.Id, TicketStatus.Cancelled, 1, _now);
            // Act
            var stats = await _service.GetStatisticsAsync(_now);
            // Assert
            Assert.Equal(2, stats.TotalCount);
            Assert.Equal(1, stats.OverdueCount);
            Assert.Equal(1, stats.CountByStatus[TicketStatus.New]);
            Assert.Equal(1, stats.CountByStatus[TicketStatus.Cancelled]);
        }
    }
}
