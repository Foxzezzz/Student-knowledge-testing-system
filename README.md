# Система тестирования знаний студентов

Клиент-серверное приложение: студент проходит тесты и видит результат с разбором, преподаватель создаёт тесты и смотрит результаты и статистику.

- API: ASP.NET Core 9, Entity Framework Core, JWT.
- База данных: PostgreSQL 16.
- Клиент: настольное WPF-приложение (.NET 9, Windows).
- Развёртывание: Docker Compose (база и API).
- Тесты: xUnit, интеграционные тесты на настоящей PostgreSQL.

## Структура решения

| Проект | Назначение |
|---|---|
| KnowledgeTesting.Core | Модель вопроса, сеанс тестирования, подсчёт результата |
| KnowledgeTesting.Api | HTTP API, доступ к базе, аутентификация, начальные данные |
| KnowledgeTesting.Desktop | WPF-клиент |
| KnowledgeTesting.Tests | Модульные и интеграционные тесты |

## Системные требования

| Часть | Требования |
|---|---|
| Сервер в Docker | Docker Engine и Docker Compose v2, 1 ГБ ОЗУ и больше |
| Сервер без Docker | .NET SDK 9, PostgreSQL 16 |
| Клиент | Windows 10 или 11, .NET 9 Desktop Runtime (для сборки дополнительно .NET SDK 9) |

## Переменные окружения (файл .env)

| Переменная | Назначение |
|---|---|
| POSTGRES_PASSWORD | Пароль PostgreSQL (обязательно) |
| JWT_KEY | Секрет подписи токенов, не короче 32 символов (обязательно) |
| JWT_LIFETIME_MINUTES | Срок действия токена, по умолчанию 480 |
| SEED_TEACHER_LOGIN, SEED_TEACHER_PASSWORD, SEED_TEACHER_NAME | Первый преподаватель, пароль не короче 8 символов |
| SEED_STUDENT_LOGIN, SEED_STUDENT_PASSWORD, SEED_STUDENT_NAME | Учебный студент (необязательно) |
| SEED_ALLOW_DEMO | true разрешает демонстрационные пароли, только для локальной проверки |
| API_BIND, API_PORT | Адрес и порт API; по умолчанию 127.0.0.1 и 5080 |
| RATE_LIMIT_AUTH_PER_MINUTE, RATE_LIMIT_GENERAL_PER_MINUTE | Ограничение запросов с одного адреса: вход и всё API |
| BEHIND_PROXY, REQUIRE_HTTPS | Работа за прокси с HTTPS |

## Запуск через Docker

Демонстрационный запуск (локально, с известными паролями teacher / Teacher#2026 и student / Student#2026):

```bash
git clone https://github.com/Foxzezzz/Student-knowledge-testing-system.git
cd Student-knowledge-testing-system
cp .env.demo.example .env
docker compose up --build -d
```

PowerShell:

```powershell
git clone https://github.com/Foxzezzz/Student-knowledge-testing-system.git
cd Student-knowledge-testing-system
Copy-Item .env.demo.example .env
docker compose up --build -d
```

Рабочий запуск: вместо .env.demo.example берётся .env.example, все значения заполняются вручную. Демонстрационные пароли в рабочем режиме не принимаются: API не запустится, причина будет в `docker compose logs api`.

Проверка: `docker compose ps`, затем http://localhost:5080/health (ответ ok, включая проверку PostgreSQL) и http://localhost:5080/openapi/v1.json.

## Запуск без Docker

```powershell
createdb knowledge_testing
$env:ConnectionStrings__Default = "Host=localhost;Port=5432;Database=knowledge_testing;Username=postgres;Password=ваш_пароль"
$env:Jwt__Key = "случайная строка не короче 32 символов"
$env:Seed__Teacher__Login = "teacher"
$env:Seed__Teacher__Password = "ваш_пароль_преподавателя"
dotnet run --project KnowledgeTesting.Api
```

При старте API применяет миграции и добавляет три учебных теста, если база пуста. Первая учётная запись преподавателя создаётся из SEED_TEACHER_* (студенты регистрируются в окне входа).

## Клиент WPF

Запуск из исходников: `dotnet run --project KnowledgeTesting.Desktop`.

Сборка и публикация для установки на другом компьютере:

```powershell
dotnet publish KnowledgeTesting.Desktop/KnowledgeTesting.Desktop.csproj -c Release -r win-x64 --self-contained false -o publish
```

Папку publish можно копировать на любой компьютер с .NET 9 Desktop Runtime и запускать KnowledgeTesting.Desktop.exe без среды разработки. Готовая сборка каждого коммита лежит в артефактах GitHub Actions (desktop-client-win-x64).

Подключение к серверу с другого компьютера: адрес API задаётся переменной KT_API_URL (по умолчанию http://localhost:5080):

```powershell
$env:KT_API_URL = "https://адрес-сервера"
.\\KnowledgeTesting.Desktop.exe
```

Для сетевого развёртывания на сервере укажите API_BIND=0.0.0.0, поставьте перед API обратный прокси с HTTPS (например Caddy или nginx), включите BEHIND_PROXY=true и REQUIRE_HTTPS=true и укажите в клиенте адрес https://. Клиент предупреждает, если адрес не локальный и без HTTPS.

## Резервное копирование и восстановление базы

```bash
docker compose exec -T db pg_dump -U postgres knowledge_testing > backup.sql
docker compose exec -T db psql -U postgres -d knowledge_testing < backup.sql
```

Восстановление выполняйте в пустую базу (сначала `docker compose down -v`, затем запуск только базы: `docker compose up -d db`).

## Тесты

Нужен запущенный PostgreSQL. Тесты создают временную базу с уникальным именем knowledge_testing_tests_xxxx и удаляют только её, рабочая база не затрагивается.

```powershell
$env:KT_TEST_DB = "Host=localhost;Port=5432;Username=postgres;Password=ваш_пароль"
dotnet test
```

После каждого коммита тесты, сборка WPF на Windows и развёртывание через Docker Compose проверяются в GitHub Actions (файл .github/workflows/ci.yml).

## Частые ошибки

| Проблема | Решение |
|---|---|
| compose пишет «Укажите POSTGRES_PASSWORD» | Заполните .env по шаблону |
| API сразу падает, в логе «Некорректная конфигурация» | Исправьте JWT_KEY или пароли по сообщению в логе |
| Клиент пишет «Не удалось связаться с сервером» | Проверьте `docker compose ps`, адрес в KT_API_URL и брандмауэр |
| «Слишком много запросов» | Подождите минуту, или увеличьте RATE_LIMIT_AUTH_PER_MINUTE |
| «Срок действия сессии истёк» | Войдите заново (токен живёт JWT_LIFETIME_MINUTES) |

## Что проверено и что нет

Проверено в GitHub Actions (запуск CI для коммита a1a0167 завершился успехом): автотесты на PostgreSQL 16, сборка и публикация WPF на Windows, `docker compose up --build -d`, вход, прохождение теста, сохранность данных после `docker compose restart` и после `down` / `up -d`, отказ запуска с демонстрационными паролями в рабочем режиме.

Не проверялось: ручной запуск окна WPF на Windows, подключение клиента с другого компьютера, работа за обратным прокси с HTTPS, резервное копирование и восстановление.

## Документация

- docs/architecture.md, docs/contracts.md, docs/stages/ и docs/coursework/ содержат исторические материалы этапов разработки.
