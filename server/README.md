# Сервер

ASP.NET Core Web API (.NET 10) + PostgreSQL (EF Core) + авторизация по JWT. Хранит аккаунты игроков и пойманные трофеи, отдаёт рекорды игре и сайту.

Отвечает: Ярослав Кирдун.

## Запуск

Всё вместе (база, сервер, сайт) из корня репозитория (нужен запущенный Docker Desktop):

```bash
docker compose up --build
```

- Сайт с рекордами: http://localhost:8080
- Проверка сервера: http://localhost:5000/api/health

Остановить: `Ctrl+C`, затем `docker compose down` (с очисткой базы: `docker compose down -v`).

Только сервер, без Docker и PostgreSQL (база в памяти, сбрасывается после остановки):

```bash
cd server/Omut.Api
dotnet run
```

Автотесты (**16 тестов** на xUnit):

```bash
cd server/Omut.Api.Tests
dotnet test
```

## Эндпоинты API

| Запрос | Назначение | Авторизация |
|---|---|---|
| `GET /api/health` | Проверка работы сервера | — |
| `POST /api/auth/register` `{ "name", "password" }` | Регистрация, возвращает `{ token, name }` | — |
| `POST /api/auth/login` `{ "name", "password" }` | Вход, возвращает `{ token, name }` | — |
| `POST /api/catches` `{ fishId, fishName, weightKg, night, zone, gameDay, price }` | Отправка трофея из игры | JWT |
| `GET /api/catches/me` | Мои трофеи (до 200 последних) | JWT |
| `GET /api/catches/recent?top=20` | Последние трофеи всех игроков | — |
| `GET /api/leaderboard?fish=pike&top=10` | Самые тяжёлые трофеи (можно фильтровать по виду) | — |
| `GET /api/leaderboard/players` | Лучшие рыбаки (количество и общий вес) | — |
| `GET /api/leaderboard/fish` | Рекорд веса по каждому виду рыбы | — |
| `GET /api/stats` | Общая статистика: игроки, трофеи, килограммы | — |

JWT передаётся в заголовке `Authorization: Bearer <токен>`. Токен действует 30 дней.

## Структура кода

- `Program.cs` — настройка сервисов и все маршруты Minimal API.
- `OmutDb.cs` — контекст EF Core (таблицы `Players` и `Catches`, создаются через `EnsureCreated`).
- `Models/` — сущности БД и DTO запросов/ответов.
- `Services/PasswordHasher.cs` — хеширование паролей PBKDF2 с солью.
- `Services/TokenService.cs` — генерация JWT (ключ из `JWT__KEY`, см. `.env.example`).
- `Services/Validation.cs` — проверка имени, пароля и полей улова.
- `Omut.Api.Tests/` — интеграционные тесты на `WebApplicationFactory` с базой в памяти.
