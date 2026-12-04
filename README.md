# Система тестирования знаний студентов

Клиент-серверное приложение для проведения тестов: студент проходит тесты и видит результат с разбором ответов, преподаватель создаёт тесты и смотрит результаты и статистику.

- **API**: ASP.NET Core 9, Entity Framework Core, JWT-аутентификация.
- **База данных**: PostgreSQL 16.
- **Клиент**: настольное WPF-приложение (.NET 9).
- **Развёртывание**: Docker Compose (база и API).
- **Тесты**: xUnit, интеграционные тесты идут на настоящей PostgreSQL.

![Результат теста](docs/images/06-result.png)

## Структура решения

| Проект | Назначение |
|---|---|
| `KnowledgeTesting.Core` | Модель вопроса, сеанс тестирования, подсчёт результата |
| `KnowledgeTesting.Api` | HTTP API, доступ к базе, аутентификация, начальные данные |
| `KnowledgeTesting.Desktop` | WPF-клиент |
| `KnowledgeTesting.Tests` | Модульные и интеграционные тесты |

## Быстрый запуск через Docker

```bash
git clone https://github.com/Foxzezzz/Student-knowledge-testing-system.git
cd Student-knowledge-testing-system
cp .env.example .env
docker compose up --build -d
```

В `.env` замените `POSTGRES_PASSWORD` и `JWT_KEY`. Логины и пароли учебных пользователей задаются там же; значения из `.env.example`:

| Роль | Логин | Пароль |
|---|---|---|
| Преподаватель | `teacher` | `Teacher#2026` |
| Студент | `student` | `Student#2026` |

API будет доступен на `http://localhost:5080`, проверка состояния: `http://localhost:5080/health`, описание API: `http://localhost:5080/openapi/v1.json`. Если переменные `SEED_*` пустые, пользователи не создаются, студенты регистрируются из окна входа.

## Запуск без Docker

Нужны .NET SDK 9 и PostgreSQL 16.

```bash
createdb knowledge_testing
export ConnectionStrings__Default="Host=localhost;Port=5432;Database=knowledge_testing;Username=postgres;Password=ваш_пароль"
export Jwt__Key="случайная строка не короче 32 символов"
dotnet run --project KnowledgeTesting.Api
```

При старте API сам применяет миграции и добавляет три учебных теста по шесть вопросов.

## Запуск клиента

На Windows 10/11:

```bash
dotnet run --project KnowledgeTesting.Desktop
```

Адрес API берётся из переменной окружения `KT_API_URL`, по умолчанию `http://localhost:5080`. Управление при прохождении теста: цифры 1–9 выбирают вариант, Enter переходит дальше.

## Тесты

```bash
export KT_TEST_DB="Host=localhost;Port=5432;Database=knowledge_testing_tests;Username=postgres;Password=ваш_пароль"
dotnet test
```

Тестовая база создаётся и пересоздаётся тестами автоматически, рабочую базу не трогайте этой строкой.

## Документация

- [Курсовой проект](docs/coursework/README.md)
- [Архитектура](docs/architecture.md)
- [Контракты API](docs/contracts.md)
- [Правила Git](docs/version-control.md)
- [Отчёты этапов](docs/stages/)
