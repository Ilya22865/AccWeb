# ApexGrid — фронтенд

SPA на React 19, TypeScript, Vite и Tailwind CSS 4. Тёмная гоночная тема,
лаймовый акцент, адаптивная вёрстка.

## Запуск

```bash
npm install
npm run dev     # http://localhost:5173
```

Vite проксирует API на локальные сервисы:

| Префикс | Сервис | Адрес |
| --- | --- | --- |
| `/api/auth` | AuthService | `http://localhost:5065` |
| `/api/drivers`, `/api/teams`, `/api/notifications` | DriverService | `http://localhost:5097` |
| `/api/races` | RaceDirectorService | `http://localhost:5024` |

Чтобы ходить в API напрямую, задайте `VITE_AUTH_API_URL`,
`VITE_DRIVER_API_URL` и `VITE_RACE_API_URL` (см. `.env.example`). В этом
случае backend должен разрешать origin фронтенда в `CORS_ALLOWED_ORIGINS`.

## Steam-вход

1. Кнопка «Войти через Steam» открывает `/api/auth/steam/login`.
2. AuthService возвращает браузер на `FRONTEND_CALLBACK_URL`
   (`http://localhost:5173/auth/callback`) с одноразовым кодом в `#code=`.
3. Страница `/auth/callback` обменивает код на токены через
   `POST /api/auth/steam/exchange`.

Access-токен живёт 2 минуты, поэтому клиент автоматически обновляет пару
токенов при `401` и ротирует refresh-токен.

## Структура

```text
src/
  components/   UI, layout и предметные компоненты
  context/      AuthContext, ThemeContext
  hooks/        useApi, useDebounce
  lib/          api, session, types, format, utils
  pages/        страницы и маршруты
```

## Проверки

```bash
npm run lint
npm run build
```
