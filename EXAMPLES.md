# Примеры использования API

## Быстрый старт

### 1. Проверка работоспособности

```bash
curl http://localhost:5562/healthz
```

**Ответ:**
```json
{
  "status": "ok",
  "timestamp": "2024-01-15T10:30:00Z"
}
```

### 2. Создание проекта

Сначала нужно создать проект в базе данных:

```bash
curl -X POST http://localhost:5562/projects \
  -H "Content-Type: application/json" \
  -d '{
    "projectId": "my-project",
    "name": "My Project",
    "apiKey": "my-secure-api-key-123",
    "enabled": true
  }'
```

**Ответ:**
```json
{
  "id": 1,
  "projectId": "my-project",
  "name": "My Project",
  "enabled": true
}
```

### 3. Получение списка проектов

```bash
curl http://localhost:5562/projects
```

### 4. Отправка события

```bash
curl -X POST http://localhost:5562/events \
  -H "Authorization: Bearer my-secure-api-key-123" \
  -H "Content-Type: application/json" \
  -d '{
    "eventId": "event-123",
    "projectId": "my-project",
    "service": "auth-service",
    "env": "production",
    "severity": "error",
    "title": "Authentication failed",
    "message": "Failed to authenticate user with ID 12345",
    "tags": {
      "userId": "12345",
      "ip": "192.168.1.1"
    },
    "ts": "2024-01-15T10:30:00Z"
  }'
```

**Успешный ответ (202 Accepted):**
```json
{
  "status": "queued",
  "routes": ["@AlertGatewayBM"]
}
```

## Примеры с использованием PowerShell

### Простой тест

```powershell
$apiKey = "my-secure-api-key-123"
$baseUrl = "http://localhost:5562"

# Отправка события
$event = @{
    eventId = "test-$(Get-Date -Format 'yyyyMMddHHmmss')"
    projectId = "my-project"
    service = "test-service"
    env = "development"
    severity = "info"
    title = "Test Alert"
    message = "Test message"
} | ConvertTo-Json

Invoke-RestMethod -Uri "$baseUrl/events" `
    -Method Post `
    -Body $event `
    -ContentType "application/json" `
    -Headers @{ "Authorization" = "Bearer $apiKey" }
```

### Использование готового скрипта

Запустите `test-api.ps1` для автоматического тестирования всех endpoints.

## Примеры с использованием C#

```csharp
using System.Net.Http;
using System.Text;
using System.Text.Json;

var client = new HttpClient();
var apiKey = "my-secure-api-key-123";
client.DefaultRequestHeaders.Authorization = 
    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);

var eventDto = new
{
    eventId = $"event-{Guid.NewGuid()}",
    projectId = "my-project",
    service = "my-service",
    env = "production",
    severity = "error",
    title = "Critical Error",
    message = "Something went wrong",
    tags = new Dictionary<string, string>
    {
        { "userId", "12345" }
    },
    ts = DateTimeOffset.UtcNow
};

var json = JsonSerializer.Serialize(eventDto);
var content = new StringContent(json, Encoding.UTF8, "application/json");

var response = await client.PostAsync("http://localhost:5562/events", content);
var responseBody = await response.Content.ReadAsStringAsync();

Console.WriteLine($"Status: {response.StatusCode}");
Console.WriteLine($"Response: {responseBody}");
```

## Примеры с использованием Python

```python
import requests
import json
from datetime import datetime, timezone

BASE_URL = "http://localhost:5562"
API_KEY = "my-secure-api-key-123"

# Отправка события
event = {
    "eventId": f"event-{datetime.now().strftime('%Y%m%d%H%M%S')}",
    "projectId": "my-project",
    "service": "python-service",
    "env": "production",
    "severity": "warning",
    "title": "Python Alert",
    "message": "This is a test alert from Python",
    "tags": {
        "source": "python",
        "version": "3.11"
    },
    "ts": datetime.now(timezone.utc).isoformat()
}

headers = {
    "Authorization": f"Bearer {API_KEY}",
    "Content-Type": "application/json"
}

response = requests.post(
    f"{BASE_URL}/events",
    headers=headers,
    json=event
)

print(f"Status: {response.status_code}")
print(f"Response: {response.json()}")
```

## Примеры с использованием JavaScript/Node.js

```javascript
const axios = require('axios');

const BASE_URL = 'http://localhost:5562';
const API_KEY = 'my-secure-api-key-123';

async function sendEvent() {
    const event = {
        eventId: `event-${Date.now()}`,
        projectId: 'my-project',
        service: 'node-service',
        env: 'production',
        severity: 'info',
        title: 'Node.js Alert',
        message: 'This is a test alert from Node.js',
        tags: {
            source: 'nodejs',
            version: '18.0.0'
        },
        ts: new Date().toISOString()
    };

    try {
        const response = await axios.post(
            `${BASE_URL}/events`,
            event,
            {
                headers: {
                    'Authorization': `Bearer ${API_KEY}`,
                    'Content-Type': 'application/json'
                }
            }
        );
        
        console.log('Status:', response.status);
        console.log('Response:', response.data);
    } catch (error) {
        console.error('Error:', error.response?.data || error.message);
    }
}

sendEvent();
```

## Примеры с HMAC подписью

Для дополнительной безопасности можно использовать HMAC-SHA256 подпись:

### C#

```csharp
using System.Security.Cryptography;
using System.Text;

var apiKey = "my-secure-api-key-123";
var rawBody = JsonSerializer.Serialize(eventDto);

using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(apiKey));
var signature = Convert.ToHexString(
    hmac.ComputeHash(Encoding.UTF8.GetBytes(rawBody))
).ToLowerInvariant();

client.DefaultRequestHeaders.Add("X-Event-Signature", $"sha256={signature}");
```

### Python

```python
import hmac
import hashlib

api_key = "my-secure-api-key-123"
raw_body = json.dumps(event)

signature = hmac.new(
    api_key.encode('utf-8'),
    raw_body.encode('utf-8'),
    hashlib.sha256
).hexdigest()

headers['X-Event-Signature'] = f'sha256={signature}'
```

## Типичные ошибки

### 401 Unauthorized

**Причина:** Неверный или отсутствующий API ключ.

**Решение:** Проверьте заголовок `Authorization: Bearer <api-key>` и убедитесь, что проект существует в базе данных.

### 400 Bad Request

**Причина:** Некорректный JSON или отсутствующие обязательные поля.

**Решение:** Проверьте формат JSON и наличие всех обязательных полей:
- `eventId`
- `service`
- `env`
- `severity`
- `title`
- `message`

### 202 Accepted с status "no_routes"

**Причина:** Нет настроенных маршрутов для данного события.

**Решение:** 
1. Проверьте таблицу `NotificationRoutes` в базе данных
2. Убедитесь, что есть маршруты, соответствующие критериям (env, service, severity)
3. Или настройте fallback `ChatId` в `appsettings.json`

