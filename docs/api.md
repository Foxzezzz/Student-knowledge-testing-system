# HTTP-контракты API (версия 3)

Актуальные маршруты сервера. Локальные контракты ядра (`IQuestionBank`, `TestSession`) описаны в [contracts.md](contracts.md). Раздел HTTP в contracts.md — версия 2, сохранённая как история.

## Общие правила

| Пункт | Содержание |
|---|---|
| Транспорт | HTTP, JSON (UTF-8). Адрес задаётся настройкой развёртывания, в клиенте - `KT_API_URL`. |
| Аутентификация | `Authorization: Bearer <JWT>`; токен выдают `POST /api/auth/login` и `POST /api/auth/register`. |
| Роли | `Student`, `Teacher`. Регистрация создаёт только студента. |
| Ошибки | `ProblemDetails` (`title`, `status`): 400 неверные данные, 401 нет токена, 403 нет прав, 404 не найдено, 409 конфликт, 429 слишком много запросов, 503 база данных недоступна. |
| Состояние | `GET /health` без авторизации; проверяет второй раз доступность PostgreSQL. |
| Таймаут клиента | Задаётся в `ApiClient`; автоматических повторов нет. |

## Аутентификация

| Маршрут | Роль | Запрос | Успех |
|---|---|---|---|
| `POST /api/auth/login` | любая | `{login, password}` | 200, `AuthResponse` |
| `POST /api/auth/register` | любая | `{login, fullName, password}` | 200, `AuthResponse` с ролью `Student` |

`AuthResponse`: `token`, `userId`, `login`, `fullName`, `role`, `expiresAt`. Правила полей при регистрации: логин 3-50 символов (`a-z`, `0-9`, `.`, `_`, `-`), имя 3-120, пароль 8-100. Занятый логин - 409.

## Тесты

| Маршрут | Роль | Описание |
|---|---|---|
| `GET /api/tests` | любая | Список активных тестов: `id`, `title`, `description`, `questionCount` |
| `GET /api/tests/{id}` | любая | Вопросы без правильных ответов |
| `GET /api/tests/{id}/edit` | преподаватель | Вопросы вместе с `correctOptionIndex` |
| `POST /api/tests` | преподаватель | Создание, 201 |
| `PUT /api/tests/{id}` | преподаватель | Замена вопросов; уже начатые и завершённые попытки не меняются; 409 при конфликте параллельного изменения |
| `DELETE /api/tests/{id}` | преподаватель | Архивирует тест, 204; попытки сохраняются |

Тело `POST` и `PUT`: `title` (3-150 символов после обрезки пробелов), `description` (до 500), `questions[]` (1-100): `text` (1-500), `options[]` (2-10, каждый 1-300 символов), `correctOptionIndex` в пределах списка вариантов. Нарушение даёт 400 с номером вопроса.

## Попытки и статистика

| Маршрут | Роль | Описание |
|---|---|---|
| `POST /api/tests/{testId}/attempts` | студент | Начать попытку. Ответ: `AttemptStartDto` (`attemptId`, `test` с вопросами без правильных ответов). 404 для несуществующего или архивного теста, 409 если в тесте нет вопросов |
| `POST /api/attempts/{attemptId}/finish` | студент | Тело `{"answers":[0,1,...]}` - по одному индексу на вопрос. Ответ: `AttemptResultDto`. Повтор возвращает уже сохранённый результат. 400: число ответов не совпадает с числом вопросов или вариант не существует. 404: попытка чужая |
| `GET /api/attempts/{attemptId}` | владелец или преподаватель | Разбор завершённой попытки по сохранённой копии вопросов |
| `GET /api/attempts/my` | любая | Завершённые попытки текущего пользователя |
| `GET /api/attempts` | преподаватель | Все завершённые попытки с именем студента |
| `GET /api/stats` | преподаватель | По тесту: `attempts`, `averagePercentage`, `bestPercentage` |

`AttemptResultDto`: `attemptId`, `testId`, `testTitle`, `correct`, `total`, `percentage`, `finishedAt`, `review[]` (`questionId`, `questionText`, `options`, `selectedIndex`, `correctIndex`, `isCorrect`). `AttemptRowDto`: `id`, `testId`, `testTitle`, `userId`, `studentName`, `correct`, `total`, `percentage`, `finishedAt`.

## Пример

```http
POST /api/tests/1/attempts
200 OK
{"attemptId":15,"test":{"id":1,"title":"...","questions":[{"id":1,"text":"...","options":["...","..."]}]}}

POST /api/attempts/15/finish
{"answers":[0]}
200 OK
{"attemptId":15,"correct":1,"total":1,"percentage":100,"review":[...]}
```
