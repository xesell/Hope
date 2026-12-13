# Technical Vision — Hope

## Стек

| Слой | Технология |
|------|------------|
| Язык и runtime | C#, **.NET 8** (`global.json`, roll-forward по feature band) |
| HTTP API | **ASP.NET Core 8** |
| Данные | **PostgreSQL 16**, одна база `hope`, своя схема у каждого сервиса |
| Доступ к данным | EF Core 8, Npgsql |
| Авторизация сотрудников | логин и пароль, пароль хранится как хеш, доступ — **JWT** (HMAC-SHA256, claim `role`) |
| Фотографии | **S3-совместимое** хранилище, AWS SDK for .NET; перед записью JPEG через ImageSharp |
| Логи | **Serilog**: консоль и **Seq**, если задан `Seq:ServerUrl` |
| Контейнеры | **Docker**, образ `mcr.microsoft.com/dotnet/aspnet:8.0`, Compose |
| Тесты | **xUnit**, `WebApplicationFactory`, EF InMemory |
| CI | **GitHub Actions**: restore, build, test `Hope.sln` |

Публичного фронтенда в этом репозитории нет: три backend-сервиса отдают API. Адаптив, SEO и Open Graph относятся к будущему сайту, который читает эти API.

## Сервисы

| Сервис | Проект | Порт на хосте | Назначение |
|--------|--------|---------------|------------|
| Авторизация | `Hope.Auth.Api` | 5021 | Вход сотрудника |
| Ядро | `Hope.Core.Api` | 5022 | Анкеты, фильтры, тексты приюта |
| Фотографии | `Hope.Photos.Api` | 5023 | Файлы в S3 и ссылки на них |

Подробности границ: [18-microservices-architecture.md](18-microservices-architecture.md).

## Локальный запуск

```bash
docker compose -f docker/docker-compose.yml --env-file docker/.env up -d --build
```

Проверка: `http://localhost:5021/health`, `http://localhost:5022/health`, `http://localhost:5023/health`.

Секреты только из окружения (`Jwt__SecretKey`, `Admin__Password`, `S3__*`). В репозиторий не коммитятся `.env.local`, `secrets/` и `docker/.env`.
