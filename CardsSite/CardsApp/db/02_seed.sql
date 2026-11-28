-- Файл в UTF-8: кодировка задаётся явно, чтобы psql в консоли Windows (WIN1251/CP866)
-- не испортил русский текст и не пропустил вставки.
SET client_encoding = 'UTF8';

-- Начальные данные.

INSERT INTO paths (name, slug, description) VALUES
('Разрушение', 'destruction', ''),
('Охота',      'hunt',        ''),
('Эрудиция',   'erudition',   ''),
('Гармония',   'harmony',     ''),
('Небытие',    'nihility',    ''),
('Сохранение', 'preservation',''),
('Изобилие',   'abundance',   ''),
('Память',     'remembrance', ''),
('Радость',    'elation',     '');

-- Пароль: admin / Admin123 (PBKDF2-SHA256, 100 000 итераций).
INSERT INTO users (login, passwordhash, displayname, role) VALUES
('admin',  'pbkdf2-sha256$100000$bGlnaHRjb25lLWFkbWluMQ==$vXSmdQ3xFHZyCy5WNy4avAyiIebALHZgZGKNexFJFMg=', 'Администратор', 'admin');


