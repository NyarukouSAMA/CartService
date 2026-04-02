# CartService

Сервис корзины маркетплейса. REST API для управления корзиной пользователя: добавление/удаление товаров, изменение количества, оформление заказа.

## Стек

- .NET 8, ASP.NET Core (Controllers + Swagger)
- PostgreSQL 16 (EF Core 8, Npgsql, Fluent API)
- Redis 7 (пока не используется, подготовлен для кэширования)
- Kafka (Confluent.Kafka, KRaft mode)
- gRPC (клиенты к CatalogService и WarehouseService)
- Docker Compose

## Структура проекта

```
CartService/
├── Cart.Domain/                — POCO-сущности, без логики, без зависимостей
├── Cart.Infrastructure/        — DbContext, репозиторий, gRPC-клиенты, Kafka
├── Cart.Api/                   — Контроллер, бизнес-логика, DTO, Swagger
└── docs/                       — Документация (бриф от PM, задачи, описание API)
```

## Требования

- .NET 8 SDK
- Docker Desktop
- Visual Studio 2022 (Community или выше)
- EF Core Tools: `dotnet tool install --global dotnet-ef`

## Запуск

### Вариант 1: Docker Compose через VS2022

1. Открой `CartService.sln`
2. В выпадающем списке запуска выбери **docker-compose**
3. F5

VS соберёт образ и поднимет все контейнеры (postgres, redis, kafka, kafka-ui, cart-api).

### Вариант 2: Локальный Kestrel + инфраструктура в Docker

```powershell
# Поднять инфраструктуру
docker-compose up -d postgres redis kafka kafka-ui

# Запустить сервис
dotnet run --project Cart.Api
```

Порты будут в выводе консоли.

## Миграции

Применить один раз после первого запуска или после изменений схемы.

**Package Manager Console (VS2022):**

Default project = `Cart.Infrastructure`

```
Update-Database -StartupProject Cart.Api
```

**CLI:**

```powershell
dotnet ef database update --project Cart.Infrastructure --startup-project Cart.Api
```

### Создание новой миграции

```
Add-Migration НазваниеМиграции -Project Cart.Infrastructure -StartupProject Cart.Api
```

### Сброс БД

```
Drop-Database -StartupProject Cart.Api
Update-Database -StartupProject Cart.Api
```

### Генерация SQL для ревью

```powershell
dotnet ef migrations script --idempotent --project Cart.Infrastructure --startup-project Cart.Api -o migration.sql
```

## Доступные сервисы

| Сервис       | URL                          |
|--------------|------------------------------|
| Swagger UI   | http://localhost:5100/swagger |
| Kafka UI     | http://localhost:8080         |
| PostgreSQL   | localhost:5432                |
| Redis        | localhost:6379                |

PostgreSQL: база `cart_db`, юзер `cart_user`, пароль `cart_pass`.

## API

### GET /api/Cart/{userId}

Получить корзину с актуальными ценами из каталога.

### POST /api/Cart/{userId}/items

Добавить товар в корзину. Если товар уже есть — увеличивает количество.

```json
{ "productId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa", "quantity": 2 }
```

### PUT /api/Cart/{userId}/items/{productId}

Изменить количество товара. При quantity ≤ 0 — удаляет товар.

```json
{ "quantity": 5 }
```

### DELETE /api/Cart/{userId}/items/{productId}

Удалить товар из корзины.

### POST /api/Cart/{userId}/checkout

Оформить заказ: резервирование на складе → очистка корзины → событие в Kafka.

Подробное описание API с примерами ответов — в [docs/API.md](docs/API.md).

## Проверка через консоль

```powershell
# Получить корзину
curl http://localhost:5100/api/Cart/11111111-1111-1111-1111-111111111111

# Добавить товар
Invoke-RestMethod -Method POST `
  -Uri "http://localhost:5100/api/Cart/11111111-1111-1111-1111-111111111111/items" `
  -ContentType "application/json" `
  -Body '{"productId":"aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa","quantity":2}'

# Оформить заказ
Invoke-RestMethod -Method POST `
  -Uri "http://localhost:5100/api/Cart/11111111-1111-1111-1111-111111111111/checkout"
```

## Просмотр данных

**PostgreSQL:**
```powershell
docker exec -it cartservice-postgres-1 psql -U cart_user -d cart_db -c "SELECT * FROM carts;"
```

**Kafka:** открой http://localhost:8080, топик `order.created`.

## Управление контейнерами

```powershell
docker-compose down            # остановить всё
docker-compose down -v         # остановить + удалить данные
docker-compose stop cart-api   # остановить только сервис (для локальной отладки)
docker ps                      # посмотреть запущенные
```

## Документация

- [docs/PM_BRIEF.md](docs/PM_BRIEF.md) — бриф от PM с описанием проблем
- [docs/TASKS.md](docs/TASKS.md) — техническая декомпозиция и задачи
- [docs/API.md](docs/API.md) — подробное описание API

## Известные нюансы

- **EF Core Tools:** при установке через NuGet указывай `-Version 8.0.0`, иначе подтянет 10.x несовместимую с net8.0
- **Kafka startup:** стартует 10-15 секунд, при первом запуске cart-api может ругнуться на connection
- **Docker в VS2022:** если контейнеры не останавливаются через UI — используй `docker-compose down`