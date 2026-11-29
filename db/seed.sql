INSERT INTO equipment (id, inventory_number, name, location, is_deleted) VALUES
(1, 'INV-001', 'Принтер HP', 'Каб. 204', FALSE),
(2, 'INV-002', 'ПК Dell', 'Каб. 105', FALSE),
(3, 'INV-003', 'Сканер Mustek', 'Склад', TRUE);

INSERT INTO employees (id, full_name, department, email, is_deleted) VALUES
(1, 'Иванова А.С.', 'Бухгалтерия', 'ivanova@mail.ru', FALSE),
(2, 'Петров Д.А.', 'ИТ-отдел', 'petrov@mail.ru', FALSE),
(3, 'Сидоров О.В.', 'Отдел кадров', 'sidorov@mail.ru', FALSE);

-- 5 заявок во всех статусах (заявка 2 просрочена)
INSERT INTO tickets (id, title, description, priority, status, equipment_id, author_id, assignee_id, created_at, sla_deadline, closed_at) VALUES
(1, 'Не печатает принтер', 'Замятие бумаги', 'High', 'New', 1, 1, NULL, NOW() - INTERVAL '1 hour', NOW() + INTERVAL '7 hours', NULL),
(2, 'Тормозит ПК', 'Высокая нагрузка на диск', 'Critical', 'InProgress', 2, 3, 2, NOW() - INTERVAL '6 hours', NOW() - INTERVAL '2 hours', NULL),
(3, 'Нет доступа к папке', 'Нужен доступ в общий каталог', 'Normal', 'Resolved', 2, 1, 2, NOW() - INTERVAL '1 day', NOW() - INTERVAL '2 hours', NULL),
(4, 'Замена картриджа', 'Закончился тонер', 'Low', 'Closed', 1, 1, 2, NOW() - INTERVAL '5 days', NOW() - INTERVAL '2 days', NOW() - INTERVAL '3 days'),
(5, 'Перенос монитора', 'Создано по ошибке', 'Low', 'Cancelled', 2, 3, NULL, NOW() - INTERVAL '2 days', NOW() + INTERVAL '1 day', NOW() - INTERVAL '1 day');

INSERT INTO ticket_status_history (ticket_id, old_status, new_status, changed_by_id, changed_at, comment) VALUES
(2, 'New', 'InProgress', 2, NOW() - INTERVAL '5 hours', 'Принято в работу'),
(3, 'New', 'InProgress', 2, NOW() - INTERVAL '20 hours', 'Принято в работу'),
(3, 'InProgress', 'Resolved', 2, NOW() - INTERVAL '3 hours', 'Доступ настроен'),
(4, 'Resolved', 'Closed', 1, NOW() - INTERVAL '3 days', 'Проверено, работает'),
(5, 'New', 'Cancelled', 3, NOW() - INTERVAL '1 day', 'Отменено автором');

INSERT INTO comments (ticket_id, author_id, text, created_at) VALUES
(2, 3, 'Нужно сделать до обеда', NOW() - INTERVAL '5 hours'),
(2, 2, 'Требуется замена SSD', NOW() - INTERVAL '4 hours');

SELECT setval(pg_get_serial_sequence('equipment', 'id'), (SELECT MAX(id) FROM equipment));
SELECT setval(pg_get_serial_sequence('employees', 'id'), (SELECT MAX(id) FROM employees));
SELECT setval(pg_get_serial_sequence('tickets', 'id'), (SELECT MAX(id) FROM tickets));
SELECT setval(pg_get_serial_sequence('ticket_status_history', 'id'), (SELECT MAX(id) FROM ticket_status_history));
SELECT setval(pg_get_serial_sequence('comments', 'id'), (SELECT MAX(id) FROM comments));
