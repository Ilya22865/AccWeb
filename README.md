# ApexGrid

ApexGrid — микросервисная платформа для любительских автогонок: вход через Steam,
профили пилотов, команды, заявки на гонки, результаты и рейтинг Elo.

## Состав

| Сервис | Назначение | База |
| --- | --- | --- |
| `AuthService` | Steam OpenID, JWT, refresh-токены, роли | `accweb_auth` |
| `DriverService` | пилоты, команды, приглашения, заявки, уведомления, рейтинг | `accweb_drivers` |
| `RaceDirectorService` | гонки, статусы, результаты, outbox | `accweb_races` |
| `Shared` | JWT, Kafka, health checks, CORS, общие контракты | — |

Сервисы общаются через Kafka (`user.registered`, `user.updated`, `race.finished`,
`race.cancelled`) и синхронный HTTP только там, где нужна немедленная проверка
(например, статус гонки при создании заявки).

## Быстрый старт

```bash
cp .env.example .env
# заполни JWT_KEY и строки подключения к локальному PostgreSQL
docker compose up -d kafka            # Kafka для локальных сервисов
dotnet run --project Backend/AuthService
dotnet run --project Backend/DriverService
dotnet run --project Backend/RaceDirectorService
```

Локальные сервисы ходят в PostgreSQL по `*_CONNECTION_STRING` (обычно системный
PostgreSQL на `localhost:5432`), а из Docker берут только Kafka. Порт контейнера
`postgres` наружу не публикуется, чтобы не конфликтовать с локальным сервером.

Или весь стек в Docker (контейнерные PostgreSQL + Kafka + миграции):

```bash
docker compose --profile app up -d --build
```

Фронтенд (React + Vite + TypeScript + Tailwind):

```bash
cd frontend
npm install
npm run dev        # http://localhost:5173
```

В dev-режиме Vite проксирует `/api/auth`, `/api/drivers`, `/api/teams`,
`/api/notifications` и `/api/races` на локальные сервисы, поэтому браузеру не
нужен CORS. Адреса можно переопределить через `VITE_AUTH_API_URL`,
`VITE_DRIVER_API_URL` и `VITE_RACE_API_URL` (см. `frontend/.env.example`).

После Steam-входа браузер возвращается на `http://localhost:5173/auth/callback`.
Эти адреса задаются в `.env`:

```dotenv
STEAM_REALM=http://localhost:5173
STEAM_RETURN_URL=http://localhost:5173/api/auth/steam/callback
FRONTEND_CALLBACK_URL=http://localhost:5173/auth/callback
CORS_ALLOWED_ORIGINS=http://localhost:5173,http://127.0.0.1:5173
```

Сборка и проверки фронтенда:

```bash
cd frontend
npm run build
npm run lint
```

## Проверки

```bash
dotnet build Backend/AccWeb.sln
dotnet test Backend/Tests/AccWeb.Tests/AccWeb.Tests.csproj
```

CI (`.github/workflows/ci.yml`) собирает solution, запускает тесты и Docker-образы.

## Роли и доступ

- Любой авторизованный пилот может создать гонку или команду.
- Управлять гонкой (изменить, начать, отменить, завершить, удалить) может только
  её создатель. Администраторы платформы могут управлять любой гонкой.
- Отдельной админ-панели нет: администратор видит те же страницы, но с
  расширенными правами. Для удобства добавлена страница `/admin` со списком всех
  гонок; ссылка на неё показывается только администраторам.
- Роль `Admin` выдаётся по SteamID64 из `ADMIN_STEAM_IDS` (через запятую) при
  входе. После изменения списка нужно перелогиниться, чтобы обновить токен.

## Безопасность

- JWT: RS256 при заданных `JWT_PRIVATE_KEY_PATH` / `JWT_PUBLIC_KEY_PATH`;
  HS256 (`JWT_KEY`) — только для локальной разработки.
- CORS: только origin из `CORS_ALLOWED_ORIGINS`; в Development без настройки
  разрешены локальные адреса фронтенда (`localhost:5173`, `127.0.0.1:5173`).
- Rate limiting: глобальный лимит по IP и отдельный строгий лимит на auth-эндпоинты.
- Steam OpenID защищён одноразовым `state` в HttpOnly-cookie.
- Сервисы доверяют `X-Forwarded-*`; в продакшене ставьте их за reverse proxy
  с TLS и ограничьте `KnownProxies`.
- Refresh-токены хранятся хешами, ротация и обнаружение повторного использования
  реализованы; `logout-all` отзывает все сессии.

## Надёжность

- Outbox: `FOR UPDATE SKIP LOCKED`, лимит попыток и `DeadLetteredAt` вместо
  бесконечного ретрая.
- Kafka: at-least-once, retry с backoff, DLQ, версия контракта в событиях.
- `race.finished` валидируется по заявкам; при отсутствии профиля создаётся
  заглушка, которую затем дозаполняет `user.registered`.
- Гонка использует `xmin` как optimistic concurrency token.
- Health: `/health/live` (процесс) и `/health/ready` (PostgreSQL + Kafka).
- Correlation ID: `X-Correlation-ID` пробрасывается и попадает в лог-скоуп.
- Метрики: `AccWeb` meter (HTTP, outbox pending/возраст/dead-letter, Kafka/DLQ)
  и `AccWeb.Kafka` ActivitySource; при заданном `OTEL_EXPORTER_OTLP_ENDPOINT`
  метрики и трейсы уходят в OTLP-коллектор.

## Мониторинг и эксплуатация

Профиль `monitoring` поднимает OTel Collector, Tempo, Prometheus и Grafana:

```bash
OTEL_EXPORTER_OTLP_ENDPOINT=http://otel-collector:4317 \
  docker compose --profile app --profile monitoring up -d --build
```

| Компонент | Адрес |
| --- | --- |
| Grafana, дашборд «AccWeb — обзор» | http://127.0.0.1:3000 |
| Prometheus, правила в `docker/observability/alerts.yml` | http://127.0.0.1:9090 |
| Tempo, трейсы | http://127.0.0.1:3200 |
| OTLP gRPC / HTTP | http://127.0.0.1:4317 / :4318 |

Логи переключаются в структурный JSON через `LOG_JSON=true`
(в конфигурации .NET — `Logging:Json`).

Ops-эндпоинты outbox регистрируются только при заданном `OPS_API_KEY` и требуют
заголовок `X-Ops-Api-Key`:

```bash
curl -H "X-Ops-Api-Key: $OPS_API_KEY" http://127.0.0.1:5065/internal/outbox/stats
curl -H "X-Ops-Api-Key: $OPS_API_KEY" \
  "http://127.0.0.1:5065/internal/outbox/dead-letters?limit=20"
curl -X POST -H "X-Ops-Api-Key: $OPS_API_KEY" \
  http://127.0.0.1:5065/internal/outbox/dead-letters/42/requeue
```

Те же эндпоинты есть у RaceDirector (`:5024`). Retention настраивается через
`OUTBOX_PUBLISHED_RETENTION_DAYS` (по умолчанию 7) и
`OUTBOX_DEAD_LETTER_RETENTION_DAYS` (30).

## Деплой

Production-стек поднимается одной командой: фронтенд собирается в nginx-образ,
Caddy терминирует HTTPS и проксирует `/api/*` на сервисы.

```bash
cp .env.production.example .env   # домен, пароли, JWT_KEY, Steam URL
docker compose -f docker-compose.yml -f docker-compose.prod.yml \
  --profile app up -d --build
```

Нужны домен, DNS-запись на сервер и открытые порты 80/443. Подробная инструкция
(подготовка VPS, Steam, обновления, бэкапы, RS256) — в [DEPLOY.md](DEPLOY.md).

## Ограничения и следующий шаг

- Миграции вынесены в отдельные one-shot job'ы docker compose
  (`auth-migrate`, `driver-migrate`, `racedirector-migrate`), приложения стартуют
  с `MIGRATE_ON_STARTUP=false`. Для локального `dotnet run` флаг можно включить.
- Фронтенд — SPA в каталоге `frontend/`; production-образ и reverse proxy
  описаны в `frontend/Dockerfile`, `docker/caddy/Caddyfile` и
  `docker-compose.prod.yml`.
- Для продакшена остаются менеджер секретов, регулярный backup/restore
  PostgreSQL и проверенный restore-drill.
