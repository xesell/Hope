# AGENTS.md — Hope

Репозиторий **Hope** (Приют). Solution: `Hope.sln`.

Три сервиса:

| Сервис | Проект | Порт |
|--------|--------|------|
| Авторизация | `src/auth/Hope.Auth.Api` | 5021 |
| Ядро | `src/core/Hope.Core.Api` | 5022 |
| Фотографии | `src/photos/Hope.Photos.Api` | 5023 |

Стек: .NET 8, ASP.NET Core, Blazor Interactive Server, PostgreSQL, Docker, JWT, S3-совместимое хранилище, Serilog и Seq. Сайт: `src/web/Hope.Web` (порт 5020). Общие компоненты: `src/web/Hope.Ui`. Описание: [docs/18-microservices-architecture.md](docs/18-microservices-architecture.md). Каталог MVP: [docs/features/hope-kst-mvp.md](docs/features/hope-kst-mvp.md).

Не коммитить `.env.local`, `secrets/`, `docker/.env` и значения паролей, ключей JWT и S3.

После изменений backend запусти `dotnet test Hope.sln`. После изменений сайта запусти `dotnet build src/web/Hope.Web/Hope.Web.csproj`.
