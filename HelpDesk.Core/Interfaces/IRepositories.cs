using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using HelpDesk.Core.Models;

namespace HelpDesk.Core.Interfaces
{
    public interface ITicketRepository
    {
        Task<List<Ticket>> GetAllAsync();
        Task<Ticket?> GetByIdAsync(int id);
        Task<int> AddAsync(Ticket ticket);
        Task UpdateAsync(Ticket ticket);
        Task UpdateStatusWithHistoryAsync(Ticket ticket, StatusHistory historyEntry);
        Task<List<StatusHistory>> GetHistoryByTicketIdAsync(int ticketId);
    }

    public interface IEmployeeRepository
    {
        Task<List<Employee>> GetActiveAsync();
        Task<Employee?> GetByIdAsync(int id);
        Task SoftDeleteAsync(int id);
    }

    public interface IEquipmentRepository
    {
        Task<List<Equipment>> GetActiveAsync();
        Task<Equipment?> GetByIdAsync(int id);
        Task SoftDeleteAsync(int id);
    }

    public interface ICommentRepository
    {
        Task<List<Comment>> GetByTicketIdAsync(int ticketId);
        Task AddAsync(Comment comment);
    }
}
