# Архитектура микросервисов — Hope

Три сервиса в одном репозитории `Hope.sln`. Клиенты ходят в нужный сервис напрямую. Общие типы ограничены библиотекой `Hope.Shared` (JWT и Serilog). Бизнес-данные между сервисами не делятся таблицами.

## Стек

| Слой | Технология |
|------|------------|
| Backend | .NET 8, ASP.NET Core 8 |
| База | PostgreSQL 16, схемы `auth`, `core`, `photos` |
| Вход сотрудника | JWT, claim `role=Admin` |
| Фотографии | S3-совместимый API (`S3:ServiceUrl`, `S3:Bucket`, `S3:AccessKey`, `S3:SecretKey`, `S3:Region`, `S3:ForcePathStyle`) |
| Логи | Serilog в консоль и в Seq (`Seq:ServerUrl`, необязательно `Seq:ApiKey`) |
| Запуск | Docker Compose: postgres, seq, auth, core, photos |
| Публичный сайт | Blazor Interactive Server, `Hope.Web`, порт 5020; общие блоки в `Hope.Ui` |

## Схема

```text
Гость и сайт Hope.Web         Сотрудник
        │                         │ JWT
        ▼                         ▼
 Hope.Core.Api  ──────────  Hope.Auth.Api
   анкеты, тексты            логин + пароль
        │ photoId
        ▼
 Hope.Photos.Api ── файлы ── S3
        │
        ▼
 PostgreSQL (hope)          Seq
```

## 1. Авторизация (`Hope.Auth`)

- `POST /api/v1/auth/login` — логин и пароль сотрудника, ответ `accessToken`.
- Регистрации нет. Посетитель не является пользователем.
- Пароль в базе только как хеш.
- В Production пароль администратора задаётся окружением `Admin__Password`, не значением из примера.

## 2. Ядро (`Hope.Core`)

Вся предметная логика приюта, кроме файлов и входа.

Публично, без токена:

- `GET /health`
- `GET /api/v1/pets` — фильтры `species`, `sex`, `ageGroup`, `size`, необязательно `status`
- `GET /api/v1/pets/{id}` — карточка и текст для WhatsApp
- `GET /api/v1/shelter` — о приюте, контакты, правила, реквизиты, активные потребности

С токеном сотрудника:

- `GET/POST/PUT /api/v1/admin/pets` и `POST .../archive`, `POST .../restore`
- `PUT /api/v1/admin/pets/{id}/photos` — только идентификаторы фотографий, порядок и признак обложки
- `GET/PUT /api/v1/admin/shelter`

Ядро не принимает байты изображений.

## 3. Фотографии (`Hope.Photos`)

- `POST /api/v1/photos` — сотрудник загружает JPEG, PNG или WebP. Сервис жмёт кадр и миниатюру и кладёт их в S3.
- `GET /api/v1/photos/{id}` — публичная выдача временных ссылок на файл и миниатюру.
- `DELETE /api/v1/photos/{id}` — сотрудник удаляет запись и объекты.

Настройки читаются из секции `S3` (в окружении: `S3__ServiceUrl`, `S3__Bucket`, `S3__AccessKey`, `S3__SecretKey`, `S3__Region`, `S3__ForcePathStyle`). Значения в репозиторий не записываются.

## Логи

Каждый процесс пишет в консоль и, если задан `Seq__ServerUrl`, в Seq. В Compose это `http://seq:5341`. Интерфейс Seq на сервере слушает только localhost, порт **8081**. Свойство события: `Service` = `Auth`, `Core` или `Photos`.

## Чего сервисы не делают

Нет кабинета гостя, избранного, внутренних заявок, платежей, новостей и волонтёрства.
