# TESTING

Короткий чек-лист для проверки проекта.

## 1. Запустить PostgreSQL

```bash
cd backend
docker compose up -d
```

## 2. Применить миграции

```bash
cd backend/src/Helpdesk.Api
dotnet ef database update --project ../Helpdesk.Infrastructure/Helpdesk.Infrastructure.csproj --startup-project ./Helpdesk.Api.csproj
```

## 3. Запустить API

```bash
cd backend/src/Helpdesk.Api
dotnet run
```

Проверка:

- `https://localhost:7204/swagger`
- `http://localhost:5204/health`

## 4. Запустить Frontend

```bash
cd frontend
npm run dev
```

Проверка: `http://localhost:5173`

## 5. Прогнать автотесты backend

```bash
cd backend/tests/Helpdesk.Api.IntegrationTests
dotnet test
```

Ожидаемо: `total: 5, failed: 0, succeeded: 5`

## 6. Быстрый smoke test через UI

1. Регистрация/логин Requester.
2. Создание тикета.
3. Логин `admin@helpdesk.local / Admin123!`.
4. В Admin Panel перевести пользователя в `Agent`.
5. Под Agent: назначить тикет, сменить статус, добавить комментарий.
6. Под Requester: проверить обновления в тикете.

## Troubleshooting

- Если `dotnet test` пишет про lock файла `Helpdesk.Api.exe`: остановить запущенный API (`Ctrl+C` или `Stop-Process`), затем повторить тест.
- Если в браузере CORS ошибка с редиректом preflight: перезапустить API и сделать hard reload страницы (`Ctrl+F5`).
