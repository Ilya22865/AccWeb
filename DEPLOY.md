# Деплой ApexGrid на сервер

Ниже — минимальный production-сценарий: один VPS с Docker, домен, HTTPS и весь
стек в `docker compose`. Фронтенд раздаётся nginx'ом, Caddy терминирует TLS и
проксирует `/api/*` на микросервисы.

## 1. Что понадобится

- VPS с Linux (Ubuntu 22.04/24.04 подойдёт), **минимум 2 vCPU / 4 ГБ RAM /
  20 ГБ SSD**. Kafka и три .NET-сервиса плюс Postgres — это заметный минимум;
  2 ГБ хватит только для теста.
- Домен и доступ к DNS.
- Открытые порты **80** и **443** (для Caddy/Let's Encrypt). Остальные наружу
  открывать не нужно.
- Установленные Docker Engine и плагин Compose:

```bash
curl -fsSL https://get.docker.com | sh
sudo usermod -aG docker "$USER"   # затем перелогиниться
```

## 2. DNS

Создай A-запись (и AAAA, если есть IPv6):

```text
accweb.example.com  →  <IP сервера>
```

Проверь: `dig +short accweb.example.com` должен вернуть IP сервера.

## 3. Код и окружение

```bash
git clone <repo-url> accweb
cd accweb
cp .env.production.example .env
```

Заполни `.env`:

| Переменная | Что указать |
| --- | --- |
| `DOMAIN` | домен без схемы, например `accweb.example.com` |
| `POSTGRES_PASSWORD` | сильный пароль (`openssl rand -base64 32`) |
| `JWT_KEY` | сильный секрет (`openssl rand -base64 64`) |
| `STEAM_REALM` | `https://accweb.example.com` |
| `STEAM_RETURN_URL` | `https://accweb.example.com/api/auth/steam/callback` |
| `FRONTEND_CALLBACK_URL` | `https://accweb.example.com/auth/callback` |
| `CORS_ALLOWED_ORIGINS` | `https://accweb.example.com` |
| `ADMIN_STEAM_IDS` | свой SteamID64 (можно несколько через запятую) |
| `OPS_API_KEY` | случайная строка, если нужны `/internal/outbox` |

> `.env` не коммитится. Не переиспользуй пароли из `.env.example`.

## 4. Запуск

```bash
docker compose -f docker-compose.yml -f docker-compose.prod.yml \
  --profile app up -d --build
```

Что произойдёт:

1. Соберутся образы `auth`, `driver`, `racedirector` и `frontend`.
2. Одноразовые job'ы `*-migrate` применят миграции к трём базам.
3. Поднимутся Postgres, Kafka, сервисы и Caddy.
4. Caddy выпустит TLS-сертификат для `DOMAIN` и начнёт проксировать трафик.

Проверка:

```bash
docker compose -f docker-compose.yml -f docker-compose.prod.yml --profile app ps
docker compose -f docker-compose.yml -f docker-compose.prod.yml --profile app logs -f caddy
curl -I https://accweb.example.com
```

`docker compose ps` должен показать `healthy` у `auth`, `driver`, `racedirector`,
`postgres`, `kafka`; `caddy` и `frontend` — `running`.

## 5. Steam-вход

Steam OpenID работает только с публично доступным URL. В `.env` уже заданы:

```dotenv
STEAM_REALM=https://accweb.example.com
STEAM_RETURN_URL=https://accweb.example.com/api/auth/steam/callback
FRONTEND_CALLBACK_URL=https://accweb.example.com/auth/callback
```

После изменения этих значений сервисы нужно пересоздать:

```bash
docker compose -f docker-compose.yml -f docker-compose.prod.yml \
  --profile app up -d --force-recreate auth
```

Проверь, что `https://accweb.example.com/api/auth/steam/login` редиректит на
`steamcommunity.com`, а после входа браузер возвращается на
`https://accweb.example.com/auth/callback#code=...`.

## 6. Обновление версии

```bash
git pull
docker compose -f docker-compose.yml -f docker-compose.prod.yml \
  --profile app up -d --build
```

Миграции выполнятся автоматически job'ами `*-migrate`. Данные лежат в named
volume'ах `postgres_data`, `caddy_data` и не удаляются при пересборке.

## 7. Резервные копии

Обязательно настрой регулярный `pg_dump` всех трёх баз:

```bash
docker compose exec -T postgres pg_dump -U accweb -d accweb_auth    | gzip > auth-$(date +%F).sql.gz
docker compose exec -T postgres pg_dump -U accweb -d accweb_drivers | gzip > drivers-$(date +%F).sql.gz
docker compose exec -T postgres pg_dump -U accweb -d accweb_races   | gzip > races-$(date +%F).sql.gz
```

Храни копии вне сервера (S3, другой хост). Раз в месяц проверяй восстановление
на отдельной базе.

## 8. Что не публиковать наружу

- Postgres и Kafka не должны быть доступны из интернета. В текущем compose у
  Kafka порт привязан к `127.0.0.1`, у Postgres порт не публикуется.
- `auth`, `driver`, `racedirector` тоже слушают только `127.0.0.1`; снаружи их
  закрывает Caddy.
- `/internal/*` в `docker/caddy/Caddyfile` явно отдаёт `404`.

## 9. JWT через RS256 (опционально, рекомендуется)

По умолчанию production-пример использует HS256 (`JWT_KEY`). Для RS256:

```bash
mkdir -p secrets
openssl genpkey -algorithm RSA -pkeyopt rsa_keygen_bits:3072 -out secrets/jwt-private.pem
openssl rsa -in secrets/jwt-private.pem -pubout -out secrets/jwt-public.pem
chmod 600 secrets/jwt-private.pem
```

В `docker-compose.prod.yml` добавь монтирование и пути:

```yaml
services:
  auth:
    volumes:
      - ./secrets/jwt-private.pem:/run/secrets/jwt-private.pem:ro
      - ./secrets/jwt-public.pem:/run/secrets/jwt-public.pem:ro
    environment:
      JWT_PRIVATE_KEY_PATH: /run/secrets/jwt-private.pem
      JWT_PUBLIC_KEY_PATH: /run/secrets/jwt-public.pem
  driver:
    volumes:
      - ./secrets/jwt-public.pem:/run/secrets/jwt-public.pem:ro
    environment:
      JWT_PUBLIC_KEY_PATH: /run/secrets/jwt-public.pem
  racedirector:
    volumes:
      - ./secrets/jwt-public.pem:/run/secrets/jwt-public.pem:ro
    environment:
      JWT_PUBLIC_KEY_PATH: /run/secrets/jwt-public.pem
```

Каталог `secrets/` уже в `.gitignore`. После изменения ключей все сервисы нужно
пересоздать — старые access-токены станут недействительны (это нормально,
пользователи просто переавторизуются).

## 10. Альтернативы

- **Раздельный хостинг**: фронтенд на Vercel/Netlify/Cloudflare Pages, API — на
  VPS. Тогда задай `VITE_AUTH_API_URL`, `VITE_DRIVER_API_URL`,
  `VITE_RACE_API_URL` при сборке фронтенда и добавь его origin в
  `CORS_ALLOWED_ORIGINS`. Для Steam-callback фронтенд и API должны быть на одном
  домене или настроен отдельный редирект.
- **Managed-сервисы**: Postgres и Kafka можно заменить на managed (RDS,
  Confluent/Redpanda Cloud), убрав их из compose и задав строки подключения.
- **Мониторинг**: профиль `monitoring` (Prometheus/Grafana/Tempo/OTel) стоит
  запускать только при достаточной памяти и закрывать от внешнего доступа.
