# AccWeb

Микросервисная платформа для любительских автогонок: вход через Steam, профили
пилотов, команды, заявки на гонки, результаты и рейтинг Elo.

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

Dev-консоль: `python3 -m http.server 5500 --directory Frontend/dev-console`.

## Проверки

```bash
dotnet build Backend/AccWeb.sln
dotnet test Backend/Tests/AccWeb.Tests/AccWeb.Tests.csproj
```

CI (`.github/workflows/ci.yml`) собирает solution, запускает тесты и Docker-образы.

## Безопасность

- JWT: RS256 при заданных `JWT_PRIVATE_KEY_PATH` / `JWT_PUBLIC_KEY_PATH`;
  HS256 (`JWT_KEY`) — только для локальной разработки.
- CORS: только origin из `CORS_ALLOWED_ORIGINS`; в Development без настройки
  разрешены локальные адреса dev-консоли.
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

## Ограничения и следующий шаг

- Миграции вынесены в отдельные one-shot job'ы docker compose
  (`auth-migrate`, `driver-migrate`, `racedirector-migrate`), приложения стартуют
  с `MIGRATE_ON_STARTUP=false`. Для локального `dotnet run` флаг можно включить.
- Полноценный фронтенд не входит в репозиторий: есть только dev-консоль.
- Для продакшена остаются TLS на reverse proxy, менеджер секретов, backup/restore
  PostgreSQL и проверенный restore-drill.
