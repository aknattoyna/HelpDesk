using HelpDesk.Core.Services;
using HelpDesk.Data.Entities;
using HelpDesk.Data.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace HelpDesk.App
{
    public static class ServiceFactory
    {
        private static readonly string _connectionString;

        static ServiceFactory()
        {
            var config = new ConfigurationBuilder()
                .AddUserSecrets<App>()
                .Build();

            _connectionString = config.GetConnectionString("HelpDesk")
                ?? throw new InvalidOperationException("Строка подключения 'HelpDesk' не найдена в user-secrets.");
        }

        public static (TicketService Service, EfEmployeeRepository Employees, EfEquipmentRepository Equipment, EfTicketRepository Tickets, EfCommentRepository Comments) Create()
        {
            var options = new DbContextOptionsBuilder<HelpDeskDbContext>()
                .UseNpgsql(_connectionString)
                .Options;

            var db = new HelpDeskDbContext(options);
            var ticketRepo = new EfTicketRepository(db);
            var employeeRepo = new EfEmployeeRepository(db);
            var equipmentRepo = new EfEquipmentRepository(db);
            var commentRepo = new EfCommentRepository(db);

            var service = new TicketService(
                ticketRepo,
                employeeRepo,
                equipmentRepo,
                commentRepo,
                new SlaCalculator(),
                new StatusTransitionValidator());

            return (service, employeeRepo, equipmentRepo, ticketRepo, commentRepo);
        }
    }
}
