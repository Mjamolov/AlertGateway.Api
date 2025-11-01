# AlertGateway API

Масштабируемое микросервисное решение для централизованного управления и маршрутизации алертов через Telegram Bot API.

## 📋 Описание

AlertGateway — это высокопроизводительный REST API сервис, разработанный на ASP.NET Core, который обеспечивает:

- **Централизованный сбор алертов** от множества сервисов и проектов
- **Гибкая маршрутизация** уведомлений на основе критериев (окружение, сервис, уровень критичности)
- **Дедупликация событий** для предотвращения спама
- **Асинхронная обработка** через фоновые задачи
- **HMAC-подпись** для обеспечения целостности данных
- **Масштабируемость** через Redis для распределенной дедупликации

## 🏗️ Архитектура

Проект построен с использованием принципов Clean Architecture и следует современным практикам разработки:

```
┌─────────────────┐
│   API Clients   │
└────────┬────────┘
         │ HTTP/REST
         ▼
┌─────────────────┐      ┌──────────────┐
│  EventEndpoints │─────▶│ AuthService  │
└────────┬────────┘      └──────────────┘
         │
         ▼
┌─────────────────┐      ┌──────────────┐
│ EventProcessor  │─────▶│ RouteService │
└────────┬────────┘      └──────────────┘
         │
         ▼
┌─────────────────┐      ┌──────────────┐
│  DispatchQueue  │─────▶│   Database   │
└────────┬────────┘      └──────────────┘
         │
         ▼
┌─────────────────┐      ┌──────────────┐
│DispatcherService│─────▶│TelegramSender│
└─────────────────┘      └──────────────┘
```

### Компоненты

- **Endpoints** — минимальные API endpoints для обработки HTTP-запросов
- **Services** — бизнес-логика, разделенная по ответственности:
  - `EventProcessor` — обработка входящих событий
  - `RouteService` — определение маршрутов уведомлений
  - `ProjectAuthService` — аутентификация и валидация подписей
  - `TelegramSender` — отправка сообщений в Telegram
  - `DispatcherService` — фоновый сервис для асинхронной обработки
- **Data** — Entity Framework Core для работы с базой данных
- **Models** — DTO и модели данных

## 🚀 Требования

- .NET 6.0 SDK или выше
- SQL Server 2016+ (или Azure SQL Database)
- Windows Service (опционально, для работы как сервис)

## 📦 Установка

### 1. Клонирование репозитория

```bash
git clone <repository-url>
cd AlertGateway.Api.v1
```

### 2. Настройка базы данных

Создайте базу данных и примените миграции Entity Framework:

```bash
dotnet ef migrations add InitialCreate
dotnet ef database update
```

Или выполните SQL-скрипт для создания таблиц:

```sql
-- Projects
CREATE TABLE Projects (
    Id INT PRIMARY KEY IDENTITY(1,1),
    ProjectId NVARCHAR(100) NOT NULL UNIQUE,
    Name NVARCHAR(200) NOT NULL,
    ApiKey NVARCHAR(255) NOT NULL UNIQUE,
    Enabled BIT NOT NULL DEFAULT 1
);

-- AlertLogs
CREATE TABLE AlertLogs (
    Id BIGINT PRIMARY KEY IDENTITY(1,1),
    ProjectDbId INT NOT NULL,
    ProjectId NVARCHAR(100) NOT NULL,
    EventId NVARCHAR(255) NOT NULL,
    Service NVARCHAR(100) NOT NULL,
    Env NVARCHAR(50) NOT NULL,
    Severity NVARCHAR(50) NOT NULL,
    Title NVARCHAR(500) NOT NULL,
    Message NVARCHAR(MAX) NOT NULL,
    TagsJson NVARCHAR(MAX),
    Ts DATETIMEOFFSET,
    ReceivedAt DATETIMEOFFSET NOT NULL,
    SourceIp NVARCHAR(50),
    UserAgent NVARCHAR(500),
    Status NVARCHAR(50) NOT NULL,
    Routes NVARCHAR(1000),
    RawBody NVARCHAR(MAX) NOT NULL
);

-- NotificationRoutes
CREATE TABLE NotificationRoutes (
    Id INT PRIMARY KEY IDENTITY(1,1),
    ProjectDbId INT NOT NULL,
    Env NVARCHAR(50),
    Service NVARCHAR(100),
    Severity NVARCHAR(50),
    ChatIdsCsv NVARCHAR(1000) NOT NULL
);
```

### 3. Конфигурация

Скопируйте шаблон конфигурации и обновите настройки:

```bash
# Windows
copy appsettings.Example.json appsettings.json

# Linux/Mac  
cp appsettings.Example.json appsettings.json
```

Затем отредактируйте `appsettings.json` и укажите:
- Строку подключения к базе данных
- Токен Telegram бота (получите через [@BotFather](https://t.me/BotFather))
- Chat ID или username канала/чата для уведомлений

### 4. Сборка и запуск

```bash
dotnet restore
dotnet build
dotnet run
```

API будет доступен по адресу: `http://localhost:5562`

## 🔧 Конфигурация

### Telegram Bot

1. Создайте бота через [@BotFather](https://t.me/BotFather)
2. Получите токен бота
3. Добавьте бота в канал/группу или получите Chat ID
4. Укажите токен и Chat ID в `appsettings.json`

### Windows Service (опционально)

Для работы как Windows Service:

```powershell
# Создание EventLog Source (требуются права администратора)
New-EventLog -LogName Application -Source "AlertGateway.Api.v1"

# Публикация приложения
dotnet publish -c Release

# Установка как Windows Service
sc create AlertGateway.Api.v1 binPath="C:\path\to\AlertGateway.Api.v1.exe"
sc start AlertGateway.Api.v1
```

## 🚀 Быстрый старт

### Тестирование API

Примеры использования API доступны в файле [EXAMPLES.md](EXAMPLES.md) с подробными примерами для разных языков программирования (C#, Python, JavaScript, PowerShell, Bash).

## 📚 API Документация

### Health Check

```http
GET /healthz
```

**Ответ:**
```json
{
  "status": "ok",
  "timestamp": "2024-01-15T10:30:00Z"
}
```

### Создание проекта

```http
POST /projects
Content-Type: application/json
Authorization: Bearer <api-key>

{
  "projectId": "my-project",
  "name": "My Project",
  "apiKey": "secure-api-key-here",
  "enabled": true
}
```

### Получение списка проектов

```http
GET /projects
```

### Отправка события

```http
POST /events
Content-Type: application/json
Authorization: Bearer <project-api-key>
X-Event-Signature: sha256=<hmac-signature>  # опционально

{
  "eventId": "event-123",
  "projectId": "my-project",
  "service": "auth-service",
  "env": "production",
  "severity": "error",
  "title": "Authentication failed",
  "message": "Failed to authenticate user",
  "tags": {
    "userId": "12345",
    "ip": "192.168.1.1"
  },
  "ts": "2024-01-15T10:30:00Z"
}
```

**Возможные статусы ответа:**

- `202 Accepted` — событие принято и поставлено в очередь
  ```json
  {
    "status": "queued",
    "routes": ["@channel1", "@channel2"]
  }
  ```
- `200 OK` — дубликат события
  ```json
  {
    "status": "duplicate"
  }
  ```
- `202 Accepted` — нет маршрутов
  ```json
  {
    "status": "no_routes"
  }
  ```

### HMAC-подпись (опционально)

Для обеспечения целостности данных можно использовать HMAC-SHA256 подпись:

```csharp
using System.Security.Cryptography;
using System.Text;

var apiKey = "your-api-key";
var rawBody = "{\"eventId\":\"123\"}";

using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(apiKey));
var signature = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(rawBody))).ToLowerInvariant();

// В заголовке запроса:
// X-Event-Signature: sha256=<signature>
```

## 🗂️ Структура проекта

```
AlertGateway.Api.v1/
├── Data/
│   ├── Entities/          # Entity Framework сущности
│   └── AlertsDb.cs        # DbContext
├── Endpoints/             # Minimal API endpoints
├── Extensions/            # Extension методы
├── Models/                # DTO и модели
├── Options/               # Конфигурационные классы
├── Services/              # Бизнес-логика
└── Program.cs             # Точка входа
```

## 🛠️ Технологии

- **.NET 6.0** — платформа разработки
- **ASP.NET Core Minimal API** — веб-фреймворк
- **Entity Framework Core 6.0** — ORM для работы с БД
- **SQL Server** — реляционная база данных
- **Serilog** — структурированное логирование
- **StackExchange.Redis** — поддержка Redis (опционально)
- **Telegram Bot API** — отправка уведомлений

## 📊 Особенности реализации

### Дедупликация

Поддерживаются два варианта хранения:
- **MemoryDedupStore** — in-memory хранилище с автоматической очисткой (по умолчанию)
- **RedisDedupStore** — распределенное хранилище для горизонтального масштабирования

### Асинхронная обработка

События обрабатываются асинхронно через:
- `Channel<T>` для thread-safe очереди
- `BackgroundService` для фоновой обработки
- Retry-механизм с экспоненциальной задержкой (до 3 попыток)

### Безопасность

- Bearer token аутентификация
- Опциональная HMAC-SHA256 подпись с constant-time сравнением
- Валидация входящих данных
- SQL injection защита через параметризованные запросы EF Core

## 📝 Логирование

Логи записываются в:
- Консоль (для разработки)
- Файлы в директории `logs/` (ротация ежедневно, хранение 7 дней)
- Windows Event Log (при работе как Windows Service)

## 🔍 Мониторинг

Все события логируются в таблицу `AlertLogs` с информацией о:
- Статусе обработки (`received`, `queued`, `delivered`, `failed`, `duplicate`, `no_routes`)
- Времени получения и обработки
- IP-адресе и User-Agent клиента
- Сыром теле запроса

## 🤝 Вклад в проект

Проект создан для демонстрации навыков разработки на .NET и готов к дальнейшему развитию.

## 📄 Лицензия

Проект создан в образовательных целях.

## 👤 Автор

Разработано как часть портфолио проектов.

---

**Примечание:** Перед использованием в продакшене обязательно:
- Измените секретные ключи и пароли
- Настройте SSL/TLS
- Проверьте безопасность конфигурации
- Настройте мониторинг и алертинг

