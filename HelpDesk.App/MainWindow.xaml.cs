using HelpDesk.Core.Exceptions;
using HelpDesk.Core.Models;
using HelpDesk.Core.Services;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace HelpDesk.App
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private List<Ticket> _allTickets = new();
        private readonly SlaCalculator _sla = new();
        public MainWindow()
        {
            InitializeComponent();
            InitDropdowns();
            Loaded += async (_, _) => await ReloadAllDataAsync();
        }
        private void InitDropdowns()
        {
            var statuses = new List<string> { "Все" };
            statuses.AddRange(Enum.GetNames<TicketStatus>());
            FilterStatusBox.ItemsSource = statuses;
            FilterStatusBox.SelectedIndex = 0;

            var priorities = new List<string> { "Все" };
            priorities.AddRange(Enum.GetNames<Priority>());
            FilterPriorityBox.ItemsSource = priorities;
            FilterPriorityBox.SelectedIndex = 0;

            NextStatusBox.ItemsSource = Enum.GetValues<TicketStatus>();
            NextStatusBox.SelectedIndex = 1;

            NewPriorityBox.ItemsSource = Enum.GetValues<Priority>();
            NewPriorityBox.SelectedItem = Priority.Normal;
        }

        private async Task ReloadAllDataAsync()
        {
            try
            {
                var ctx = ServiceFactory.Create();
                _allTickets = await ctx.Tickets.GetAllAsync();

                //var testTicket42 = new Ticket { Id = 42, Priority = Priority.Critical, CreatedAt = DateTimeOffset.UtcNow };
                //testTicket42.SlaDeadline = _sla.CalculateSlaDeadline(testTicket42);

                //var employees = await ctx.Employees.GetActiveAsync();
                //List<Employee>? emptyEmployees = null;
                //var firstEmpName = emptyEmployees.First().FullName;
                var employees = await ctx.Employees.GetActiveAsync() ?? Enumerable.Empty<Employee>().ToList();
                var firstEmpName = employees.FirstOrDefault()?.FullName ?? "Нет активных исполнителей";

                AssigneeBox.ItemsSource = employees;
                NewAuthorBox.ItemsSource = employees;
                if (employees.Count > 0)
                {
                    AssigneeBox.SelectedIndex = 0;
                    NewAuthorBox.SelectedIndex = 0;
                }

                var equipment = await ctx.Equipment.GetActiveAsync();
                NewEquipmentBox.ItemsSource = equipment;
                if (equipment.Count > 0) NewEquipmentBox.SelectedIndex = 0;

                ApplyFilters();
                await LoadStatsAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ApplyFilters()
        {
            if (_allTickets == null) return;

            IEnumerable<Ticket> query = _allTickets;

            if (FilterStatusBox.SelectedItem is string st && st != "Все")
                query = query.Where(t => t.Status.ToString() == st);

            if (FilterPriorityBox.SelectedItem is string pr && pr != "Все")
                query = query.Where(t => t.Priority.ToString() == pr);

            if (FilterOverdueCheck.IsChecked == true)
                query = query.Where(t => _sla.IsOverdue(t, DateTimeOffset.UtcNow));

            TicketsGrid.ItemsSource = query.ToList();
        }

        private void Filter_Changed(object sender, SelectionChangedEventArgs e) => ApplyFilters();

        private async void RefreshButton_Click(object sender, RoutedEventArgs e) => await ReloadAllDataAsync();

        private async void TicketsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (TicketsGrid.SelectedItem is not Ticket selected)
            {
                DescriptionTextBlock.Text = "—";
                DetailsListBox.ItemsSource = null;
                return;
            }

            DescriptionTextBlock.Text = string.IsNullOrWhiteSpace(selected.Description)
                ? "(без описания)"
                : selected.Description;

            try
            {
                var ctx = ServiceFactory.Create();
                var history = await ctx.Tickets.GetHistoryByTicketIdAsync(selected.Id);
                var comments = await ctx.Comments.GetByTicketIdAsync(selected.Id);

                var lines = new List<string>();
                foreach (var h in history)
                    lines.Add($"[Статус {h.ChangedAt:dd.MM HH:mm}] {h.OldStatus} -> {h.NewStatus} ({h.Comment ?? "без комментария"})");

                foreach (var c in comments)
                    lines.Add($"[Комментарий {c.CreatedAt:dd.MM HH:mm}] Сотрудник #{c.AuthorId}: {c.Text}");

                DetailsListBox.ItemsSource = lines;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void AssignButton_Click(object sender, RoutedEventArgs e)
        {
            if (TicketsGrid.SelectedItem is not Ticket selected || AssigneeBox.SelectedValue is not int empId)
            {
                MessageBox.Show("Выберите заявку и исполнителя.", "Внимание");
                return;
            }

            await ExecuteSafeAsync(async () =>
            {
                var ctx = ServiceFactory.Create();
                await ctx.Service.AssignExecutorAsync(selected.Id, empId);
                await ReloadAllDataAsync();
            });
        }

        private async void ChangeStatusButton_Click(object sender, RoutedEventArgs e)
        {
            if (TicketsGrid.SelectedItem is not Ticket selected || NextStatusBox.SelectedItem is not TicketStatus nextStatus)
            {
                MessageBox.Show("Выберите заявку и новый статус.", "Внимание");
                return;
            }

            var actorId = (AssigneeBox.SelectedValue as int?) ?? selected.AuthorId;
            var comment = CommentInputBox.Text;

            await ExecuteSafeAsync(async () =>
            {
                var ctx = ServiceFactory.Create();
                await ctx.Service.ChangeStatusAsync(selected.Id, nextStatus, actorId, DateTimeOffset.UtcNow, comment);
                CommentInputBox.Clear();
                await ReloadAllDataAsync();
            });
        }

        private async void AddCommentButton_Click(object sender, RoutedEventArgs e)
        {
            if (TicketsGrid.SelectedItem is not Ticket selected)
            {
                MessageBox.Show("Выберите заявку.", "Внимание");
                return;
            }

            var actorId = (AssigneeBox.SelectedValue as int?) ?? selected.AuthorId;
            var text = CommentInputBox.Text;

            await ExecuteSafeAsync(async () =>
            {
                var ctx = ServiceFactory.Create();
                await ctx.Service.AddCommentAsync(selected.Id, actorId, text, DateTimeOffset.UtcNow);
                CommentInputBox.Clear();
                TicketsGrid_SelectionChanged(TicketsGrid, null!);
            });
        }

        private async void CreateTicketButton_Click(object sender, RoutedEventArgs e)
        {
            if (NewEquipmentBox.SelectedValue is not int eqId || NewAuthorBox.SelectedValue is not int authorId)
            {
                MessageBox.Show("Выберите оборудование и автора.", "Внимание");
                return;
            }

            var priority = (Priority)NewPriorityBox.SelectedItem;

            await ExecuteSafeAsync(async () =>
            {
                var ctx = ServiceFactory.Create();
                await ctx.Service.CreateTicketAsync(NewTitleBox.Text, NewDescBox.Text, priority, eqId, authorId, DateTimeOffset.UtcNow);
                NewTitleBox.Clear();
                NewDescBox.Clear();
                MessageBox.Show("Заявка успешно создана!", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
                await ReloadAllDataAsync();
            });
        }

        private async void LoadStatsButton_Click(object sender, RoutedEventArgs e) => await LoadStatsAsync();
        private async Task LoadStatsAsync()
        {
            var ctx = ServiceFactory.Create();
            var stats = await ctx.Service.GetStatisticsAsync(DateTimeOffset.UtcNow);

            var lines = new List<string>
            {
                $"Всего заявок в системе: {stats.TotalCount}",
                $"Просрочено по SLA: {stats.OverdueCount}",
                "------------------------------------"
            };

            foreach (var pair in stats.CountByStatus)
                lines.Add($"Статус {pair.Key}: {pair.Value} шт.");

            StatsTextBlock.Text = string.Join(Environment.NewLine, lines);
        }

        private static async Task ExecuteSafeAsync(Func<Task> action)
        {
            try
            {
                await action();
            }
            catch (DomainException ex)
            {
                MessageBox.Show(ex.Message, "Нарушение бизнес-правил", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (NotFoundException ex)
            {
                MessageBox.Show(ex.Message, "Не найдено", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Системная ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Filter_Changed(object sender, RoutedEventArgs e) => ApplyFilters();

        private async void DeleteEmployeeButton_Click(object sender, RoutedEventArgs e)
        {
            if (AssigneeBox.SelectedValue is not int empId)
            {
                MessageBox.Show("Выберите сотрудника в списке.", "Внимание");
                return;
            }

            await ExecuteSafeAsync(async () =>
            {
                var ctx = ServiceFactory.Create();
                await ctx.Service.SoftDeleteEmployeeAsync(empId);
                MessageBox.Show("Сотрудник помечен как удалённый.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
                await ReloadAllDataAsync();
            });
        }
    }
}