# Apache Log Aggregator

Веб-приложение для агрегации, хранения и анализа access-логов веб-сервера Apache. 
Позволяет парсить логи, сохранять их в БД, анализировать статистику и загружать файлы логов по URL в реальном времени.

##  Возможности
- **Авторизация:** Регистрация и вход пользователей с использованием JWT-токенов.
- **Парсинг логов:** Автоматический (по cron через Hangfire) и принудительный разбор файлов в формате Combined Log Format.
- **Аналитика:** Фильтрация логов по IP, датам и ключевым словам. Группировка статистики по IP и датам.
- **Загрузка файлов:** Скачивание логов по URL с отображением прогресса в реальном времени (SignalR/WebSocket).
- **API:** Полноценный REST API для получения данных в формате JSON.
- **Обработка ошибок:** Глобальный middleware для удобного вывода ошибок.

## 🛠 Стек технологий
- **Backend:** C#, ASP.NET Core 8.0 Web API
- **База данных:** MySQL 8.0 + Entity Framework Core (Pomelo)
- **Фоновые задачи:** Hangfire (Cron)
- **Real-time:** SignalR (WebSocket)
- **Безопасность:** JWT (JSON Web Tokens), BCrypt
- **Frontend:** HTML5, CSS3 (Bootstrap 5), JavaScript (Fetch API)

## ⚙️ Конфигурация
Настройки приложения находятся в файле `appsettings.json`:
- `ConnectionStrings:DefaultConnection` — строка подключения к MySQL.
- `Jwt:Secret` — секретный ключ для подписи JWT-токенов.
- `LogSettings:LogDirectory` — путь к папке с логами Apache.
- `LogSettings:FileMask` — маска файлов для парсинга (по умолчанию `access*.log`).
- `LogSettings:CronSchedule` — расписание автоматического парсинга (Cron-выражение).

##  Как запустить

### Требования
- .NET 8.0 SDK
- MySQL Server 8.0+

### Пошаговая инструкция
1. Клонируйте репозиторий:
   ```bash
   git clone <URL_ВАШЕГО_РЕПОЗИТОРИЯ>
   cd ApacheLogAggregator