# Apache Log Aggregator

Приложение для агрегации, хранения и анализа access-логов веб-сервера Apache.

## Возможности
- ✅ Парсинг логов Apache (Combined Log Format)
- ✅ Сохранение в MySQL
- ✅ JWT-авторизация пользователей
- ✅ Принудительный парсинг по запросу
- ✅ Автоматический парсинг по cron (Hangfire)
- ✅ Фильтрация по IP, датам, ключевым словам
- ✅ Группировка статистики по IP и по дате
- ✅ Загрузка логов по URL с прогрессом в реальном времени (SignalR)
- ✅ Просмотр содержимого загруженных файлов
- ✅ Обработка всех ошибок с удобным выводом

## Стек
- C# / ASP.NET Core 8.0
- MySQL 8 + Entity Framework Core (Pomelo)
- Hangfire (cron)
- SignalR (WebSocket для прогресса)
- JWT (авторизация)
- HTML + Fetch API + Bootstrap (клиент)

## Требования
- .NET 8 SDK
- MySQL 8.0+

## Установка и запуск

1. Клонируйте репозиторий и перейдите в папку:
   ```bash
   git clone <repo>
   cd ApacheLogAggregator/src/ApacheLogAggregator.Api
   ```

2. Настройте `appsettings.json`:
   - Укажите строку подключения к MySQL (`ConnectionStrings:DefaultConnection`)
   - Укажите путь к логам (`LogSettings:LogDirectory`) и маску файлов
   - Задайте секретный ключ JWT (`Jwt:Secret`)

3. Создайте базу данных:
   ```sql
   CREATE DATABASE apache_logs CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
   ```
   Таблицы создадутся автоматически при первом запуске.

4. Запустите приложение:
   ```bash
   dotnet run
   ```

5. Откройте в браузере: `http://localhost:5000`

6. Зарегистрируйтесь и войдите в систему.

## Cron-задача
Hangfire автоматически парсит логи согласно расписанию в `LogSettings:CronSchedule` (по умолчанию — каждый час).
Дашборд Hangfire доступен по адресу `/hangfire`.

## API

| Метод | URL | Описание |
|-------|-----|----------|
| POST | `/api/auth/register` | Регистрация |
| POST | `/api/auth/login` | Получение JWT |
| GET | `/api/logs?from=&to=&ip=&keyword=` | Список записей |
| GET | `/api/stats/by-ip` | Группировка по IP |
| GET | `/api/stats/by-date` | Группировка по дате |
| POST | `/api/parse/force` | Принудительный парсинг |
| POST | `/api/download/start` | Загрузка лога по URL |
| GET | `/api/download` | Список загрузок |
| GET | `/api/download/{id}/content` | Содержимое файла |

## Обработка ошибок
Все ошибки возвращаются в формате:
```json
{
  "success": false,
  "error": {
    "code": "VALIDATION_ERROR",
    "message": "Описание ошибки"
  }
}
```
Клиент показывает alert с сообщением об ошибке.