В CI (`.github/workflows/ci.yml`) выполняются: сборка и тесты сервера на PostgreSQL, сборка и публикация WPF-клиента на Windows, запуск через docker compose с проверкой сохранения данных после перезапуска.

Документ описывает текущую клиент-серверную реализацию. Первоначальная локальная версия и промежуточное описание этапа 6 сохранены в [architecture.md](architecture.md) как история проекта. HTTP-маршруты описаны в [api.md](api.md).

## Модули

| Модуль | Ответственность |
|---|---|
| `KnowledgeTesting.Core` | Вопрос, `IQuestionBank`, `TestSession`, подсчёт результата. Не знает о HTTP и базе. |
| `KnowledgeTesting.Api` | Контроллеры `Auth`, `Tests`, `Attempts`; EF Core и миграции; JWT; хэширование паролей; проверка входных данных (`InputValidation`); копии вопросов попыток (`QuestionSnapshots`, `SnapshotQuestionBank`); проверка конфигурации при старте (`ConfigurationChecks`); обработка ошибок БД (`DatabaseExceptionHandler`); `/health`. |
| `KnowledgeTesting.Desktop` | WPF-окна и представления; `ApiClient` - единственная точка обращения к серверу. |
| `KnowledgeTesting.Tests` | Модульные и интеграционные тесты сервера на реальной PostgreSQL. |
| PostgreSQL | Таблицы `users`, `tests`, `questions`, `attempts`. |

## Модель данных

```mermaid
erDiagram
    USERS ||--o{ ATTEMPTS : makes
    TESTS ||--o{ QUESTIONS : contains
    TESTS ||--o{ ATTEMPTS : taken_in
    USERS {
        int Id PK
        string Login UK
        string FullName
        string PasswordHash
        string Role
        datetime CreatedAt
    }
    TESTS {
        int Id PK
        string Title
        string Description
        bool IsArchived
        datetime CreatedAt
    }
    QUESTIONS {
        int Id PK
        int TestId FK
        int Position
        string Text
        string[] Options
        int CorrectOptionIndex
    }
    ATTEMPTS {
        int Id PK
        int UserId FK
        int TestId FK
        string TestTitle
        json QuestionsJson
        datetime StartedAt
        datetime FinishedAt
        bool IsFinished
        int Correct
        int Total
        double Percentage
        int[] Answers
    }
```

Связь `attempts` -> `tests` имеет правило Restrict: тест с попытками нельзя удалить каскадом. Схема управляется миграциями EF Core (последняя: `AttemptSnapshots`).

## История попыток и версионирование тестов

- При старте попытки сервер сохраняет название теста и копию вопросов (`TestTitle`, `QuestionsJson`). Проверка ответов и просмотр результата идут по этой копии, поэтому редактирование теста историю не меняет.
- `DELETE /api/tests/{id}` архивирует тест (`IsArchived`): его нельзя начать, но результаты студентов и статистика остаются.
- Завершение попытки идемпотентно: результат записывается условным обновлением, повторный запрос возвращает сохранённый результат.

## Аутентификация и безопасность

- JWT с ролью `Student` или `Teacher`; регистрация создаёт только студента. Пароли хранятся как PBKDF2-SHA256 с солью.
- Регистрация: логин 3-50 символов (`a-z`, `0-9`, `.`, `_`, `-`, приводится к нижнему регистру), имя 3-120 символов, пароль 8-100 символов. Повторный логин, в том числе при гонке запросов, даёт 409.
- Ограничение частоты запросов: авторизация 10 в минуту, общий лимит 300 в минуту (параметры `RateLimit:*`); превышение даёт 429.
- При старте проверяется конфигурация (`ConfigurationChecks`). Секреты не хранятся в репозитории; демо-данные включаются только переменной `SEED_ALLOW_DEMO=true`. Параметры `Security:BehindProxy` и `Security:RequireHttps` управляют работой за прокси и обязательным HTTPS.
- Порт сервиса в `docker-compose.yml` по умолчанию привязан к 127.0.0.1.
- Чужая попытка для студента даёт 404; правильные ответы клиенту до завершения попытки не передаются.
- Ошибки базы данных возвращаются как 503 без технических подробностей.

## Варианты использования

```mermaid
flowchart LR
    Student([Студент])
    Teacher([Преподаватель])
    Student --> A[Регистрация и вход]
    Student --> B[Пройти тест]
    Student --> C[Смотреть свои результаты]
    Teacher --> A
    Teacher --> D[Создавать и редактировать тесты]
    Teacher --> E[Архивировать тест]
    Teacher --> F[Смотреть попытки всех и статистику]
```

## Последовательность прохождения теста

```mermaid
sequenceDiagram
    participant W as WPF-клиент
    participant A as API
    participant D as PostgreSQL
    W->>A: POST /api/tests/{id}/attempts
    A->>D: чтение вопросов, запись попытки с копией вопросов
    A-->>W: attemptId и вопросы без правильных ответов
    W->>A: POST /api/attempts/{attemptId}/finish (answers)
    A->>A: TestSession на копии вопросов
    A->>D: условное обновление (только если не завершена)
    A-->>W: результат и разбор ответов
```

## Как проверяется

В CI (`.github/workflows/ci.yml`) выполняются: сборка и тесты сервера на PostgreSQL, сборка и публикация WPF-клиента на Windows, запуск через docker compose с проверкой сохранения данных после перезапуска. Ручная проверка интерфейса WPF на реальном компьютере в этой работе не проводилась.
