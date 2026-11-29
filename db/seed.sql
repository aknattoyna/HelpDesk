INSERT INTO equipment (id, inventory_number, name, location, is_deleted) VALUES
(1, 'INV-1001', 'МФУ HP LaserJet Pro', 'Кабинет 204, Бухгалтерия', FALSE),
(2, 'INV-1002', 'Рабочая станция Dell OptiPlex', 'Кабинет 105, Отдел кадров', FALSE),
(3, 'INV-9999', 'Старый сканер Mustek (списан)', 'Склад', TRUE);

INSERT INTO employees (id, full_name, department, email, is_deleted) VALUES
(1, 'Иванова Анна Сергеевна', 'Бухгалтерия', 'ivanova@company.ru', FALSE),
(2, 'Петров Дмитрий Алексеевич', 'ИТ-отдел', 'petrov@company.ru', FALSE),
(3, 'Сидоров Олег Викторович', 'Отдел кадров', 'sidorov@company.ru', FALSE);

-- 5 заявок во всех статусах (одна из них намеренно просрочена для тестов)
INSERT INTO tickets (id, title, description, priority, status, equipment_id, author_id, assignee_id, created_at, sla_deadline, closed_at) VALUES
(1, 'Не печатает принтер в бухгалтерии', 'Зажевало бумагу, горит красный индикатор', 'High', 'New', 1, 1, NULL, NOW() - INTERVAL '1 hour', NOW() + INTERVAL '7 hours', NULL),
(2, 'Сильно тормозит компьютер при запуске 1С', 'Проверить загрузку диска и оперативную память', 'Critical', 'InProgress', 2, 3, 2, NOW() - INTERVAL '6 hours', NOW() - INTERVAL '2 hours', NULL),
(3, 'Настроить сетевой доступ к общей папке', 'Нужен доступ на чтение к папке Отчёты', 'Normal', 'Resolved', 2, 1, 2, NOW() - INTERVAL '1 day', NOW() - INTERVAL '2 hours', NULL),
(4, 'Замена картриджа в МФУ', 'Закончился тонер, заменили на новый', 'Low', 'Closed', 1, 1, 2, NOW() - INTERVAL '5 days', NOW() - INTERVAL '2 days', NOW() - INTERVAL '3 days'),
(5, 'Ошибочная заявка на перенос монитора', 'Передумали делать перестановку', 'Low', 'Cancelled', 2, 3, NULL, NOW() - INTERVAL '2 days', NOW() + INTERVAL '1 day', NOW() - INTERVAL '1 day');

INSERT INTO ticket_status_history (ticket_id, old_status, new_status, changed_by_id, changed_at, comment) VALUES
(2, 'New', 'InProgress', 2, NOW() - INTERVAL '5 hours', 'Взял в работу, иду смотреть'),
(3, 'New', 'InProgress', 2, NOW() - INTERVAL '20 hours', 'В работе'),
(3, 'InProgress', 'Resolved', 2, NOW() - INTERVAL '3 hours', 'Права доступа выданы'),
(4, 'Resolved', 'Closed', 1, NOW() - INTERVAL '3 days', 'Всё работает, спасибо'),
(5, 'New', 'Cancelled', 3, NOW() - INTERVAL '1 day', 'Отменено автором');

INSERT INTO comments (ticket_id, author_id, text, created_at) VALUES
(2, 3, 'Очень срочно, нужно сдать отчёт до обеда!', NOW() - INTERVAL '5 hours 30 minutes'),
(2, 2, 'Диагностика показала проблему с SSD, меняю диск.', NOW() - INTERVAL '4 hours');

-- Обновляем счётчики автоинкремента после ручной вставки ID
SELECT setval(pg_get_serial_sequence('equipment', 'id'), (SELECT MAX(id) FROM equipment));
SELECT setval(pg_get_serial_sequence('employees', 'id'), (SELECT MAX(id) FROM employees));
SELECT setval(pg_get_serial_sequence('tickets', 'id'), (SELECT MAX(id) FROM tickets));
SELECT setval(pg_get_serial_sequence('ticket_status_history', 'id'), (SELECT MAX(id) FROM ticket_status_history));
SELECT setval(pg_get_serial_sequence('comments', 'id'), (SELECT MAX(id) FROM comments));
