# AccWeb — dev console

Статическая тестовая страница (HTML/CSS/JS, без сборки и зависимостей) для проверки
API AccWeb: авторизация, профиль, рейтинг, команды, приглашения и заявки на гонки.

## Сервисы

| Сервис | Порт по умолчанию | Назначение |
| --- | --- | --- |
| AuthService | `5065` | Steam-логин, refresh токенов |
| DriverService | `5097` | пилоты, рейтинг, команды, заявки |
| RaceDirectorService | `5024` | гонки |

Порты задаются в `Properties/launchSettings.json` каждого сервиса. В консоли URL
можно поменять в блоке «Подключение» — значения хранятся в `localStorage`.

## Запуск инфраструктуры

```bash
# PostgreSQL + Kafka через Docker
docker compose up -d

# или только Kafka, если PostgreSQL установлен локально
docker compose up -d kafka
```

Для локального PostgreSQL должны существовать базы `accweb_auth`, `accweb_drivers`
и `accweb_races`, а в `.env` — строки подключения:

```dotenv
AUTH_CONNECTION_STRING=Host=localhost;Port=5432;Database=accweb_auth;Username=...;Password=...
DRIVERS_CONNECTION_STRING=Host=localhost;Port=5432;Database=accweb_drivers;Username=...;Password=...
RACES_CONNECTION_STRING=Host=localhost;Port=5432;Database=accweb_races;Username=...;Password=...
```

Создать недостающую базу:

```bash
psql -h localhost -U <user> -d postgres -c 'CREATE DATABASE accweb_races;'
```

Применить миграции:

```bash
cd Backend/DriverService && dotnet ef database update
cd Backend/RaceDirectorService && dotnet ef database update
```

## Запуск сервисов

```bash
cd Backend/AuthService && dotnet run
cd Backend/DriverService && dotnet run
cd Backend/RaceDirectorService && dotnet run
```

Консоль:

```bash
python3 -m http.server 5500 --directory Frontend/dev-console
```

Открой <http://localhost:5500>. С `file://` браузеры могут капризничать с
`localStorage` и `fetch`, поэтому http-сервер надёжнее.

## Вход через Steam

1. Нажми «Войти через Steam» и пройди вход.
2. AuthService вернёт тебя на эту страницу с одноразовым кодом во фрагменте
   (`#code=...`), консоль обменяет его на токены и применит автоматически.
3. Если нужно вставить токены вручную (например, из другого браузера), заполни
   поля «Access-токен», «Refresh-токен», `userId`, роль и ник и нажми
   «Применить токен». В поле access-токена можно вставить и целый JSON-ответ
   логина — он будет разобран.

Access-токен живёт 2 минуты. Консоль сама обновляет его через
`POST /api/auth/refresh`:

- за 30 секунд до истечения — перед следующим защищённым запросом;
- раз в 30 секунд, пока страница открыта;
- один повтор запроса, если сервер всё-таки ответил `401`.

## Порядок тестирования гонки

1. **Создать гонку** в блоке «Гонки»: заполни название, трассу, дату и время
   старта, количество кругов и описание, затем нажми **POST /api/races**.
   `POST /api/races` требует авторизацию. Создатель (или `Admin`) может менять и
   удалять гонку.
2. Нажать «Выбрать» у гонки — `raceId` подставится в блоки заявок и регистрации.
3. Команда подтягивается автоматически при открытии страницы (`GET /api/teams/my`).
   Если этого не произошло — нажать **«Подтянуть мою команду»** в блоке регистрации
   или открыть команду в блоке «Выбранная команда».
4. В списке гонок нажать **«Заявить команду»** — страница выберет гонку, подтянет
   команду и покажет чек-лист активных пилотов. Либо открыть команду вручную и
   выбрать гонку кнопкой «Выбрать».
5. Отметить пилотов, при необходимости указать машину (1/2/авто), название и
   номер, затем нажать **«Зарегистрироваться на гонку»**. Если чек-лист пуст,
   кнопка сама попробует загрузить пилотов и покажет причину под списком.
6. Для второй машины повторить: выбрать тех же пилотов нельзя — отметь другой
   состав и оставь слот «авто» или укажи `2`. Один пилот не может быть в двух
   машинах одной гонки.
7. Чтобы изменить заявку, нажми **«Открыть»** в списке заявок: поля и галочки
   заполнятся, затем нажми **«Сохранить заявку»**. «Новая заявка» сбрасывает
   форму.

JSON-полей в интерфейсе больше нет: все тела запросов собираются из обычных
полей и кнопок. Ответы по-прежнему видны в панели «Ответы» вместе с готовым
cURL.

## Страна пилота

Страна выбирается списком в блоке «Профиль гонщика» (ISO 3166-1 alpha-2).
Рядом с именем пилота показывается флаг страны: в профиле, в списке участников
команды и в чек-листе экипажа. Флаги подгружаются с flagcdn.com, при отсутствии
сети показывается emoji-флаг или код страны.

## Эндпоинты

### RaceDirectorService

| Метод | Маршрут | Авторизация |
| --- | --- | --- |
| GET | `/api/races?page=1&pageSize=20&includeCancelled=false` | нет |
| GET | `/api/races/{raceId}` | нет |
| POST | `/api/races` | да |
| PUT | `/api/races/{raceId}` | да (создатель или Admin) |
| DELETE | `/api/races/{raceId}` | да (создатель или Admin) |
| POST | `/api/races/{raceId}/registration/close` | да (создатель или Admin) |
| POST | `/api/races/{raceId}/registration/open` | да (создатель или Admin) |
| POST | `/api/races/{raceId}/start` | да (создатель или Admin) |
| POST | `/api/races/{raceId}/cancel` | да (создатель или Admin) |
| POST | `/api/races/{raceId}/finish` | да (создатель или Admin) |
| GET | `/api/races/{raceId}/results` | нет |

### DriverService: команды

| Метод | Маршрут |
| --- | --- |
| GET | `/api/teams?page=1&pageSize=20` |
| GET | `/api/teams/my` |
| GET | `/api/teams/{teamId}` |
| POST | `/api/teams` |
| PATCH | `/api/teams/{teamId}` |
| DELETE | `/api/teams/{teamId}` |
| GET | `/api/teams/{teamId}/members?page=1&pageSize=10` |
| DELETE | `/api/teams/{teamId}/members/{driverId}` |
| PATCH | `/api/teams/{teamId}/owner` |
| PATCH | `/api/teams/{teamId}/leave` |
| POST | `/api/teams/{teamId}/invitations` |
| GET | `/api/teams/{teamId}/invitations` |
| DELETE | `/api/teams/{teamId}/invitations/{invitationId}` |
| GET | `/api/teams/invitations` |
| PATCH | `/api/teams/invitations/{invitationId}` |

### DriverService: заявки на гонку

| Метод | Маршрут |
| --- | --- |
| GET | `/api/teams/{teamId}/entries?raceId=1` |
| GET | `/api/teams/{teamId}/entries/{entryId}` |
| POST | `/api/teams/{teamId}/entries` |
| PUT | `/api/teams/{teamId}/entries/{entryId}` |
| DELETE | `/api/teams/{teamId}/entries/{entryId}` |

Создавать, менять и удалять заявки может только владелец команды. В машине
1–5 пилотов; на одну гонку команда может выставить максимум 2 машины.

### DriverService: пилоты и рейтинг

| Метод | Маршрут |
| --- | --- |
| GET | `/api/drivers/me` |
| GET | `/api/drivers/{id}` |
| PUT | `/api/drivers/updateMe` |
| GET | `/api/drivers/{id}/driverRating` |
| GET | `/api/drivers/{id}/ratingHistory?page=1&pageSize=20` |

### DriverService: уведомления

| Метод | Маршрут |
| --- | --- |
| GET | `/api/notifications?page=1&pageSize=20&unreadOnly=false` |
| GET | `/api/notifications/unread-count` |
| POST | `/api/notifications/{id}/read` |
| POST | `/api/notifications/read-all` |

## Ограничения текущей итерации

- `RaceId` в заявке проверяется через RaceDirectorService, но при его
  недоступности создание/изменение заявки вернёт ошибку 503.
- Один пилот может состоять только в одной активной команде.
- Выход/исключение пилота убирает его из заявок на будущие гонки; если гонка
  уже идёт, выйти из команды нельзя.
- Владелец видит отправленные приглашения и может их отменить.
- Результаты гонки не сверяются с заявками: `authUserId`/`teamId` можно указать
  любые существующие.
- Это dev-консоль: токены хранятся в `localStorage`, CORS у сервисов открыт на
  любой origin. Для продакшена нужен отдельный фронтенд и более строгая схема
  (HttpOnly-cookie, ограниченный CORS, rate limiting).
