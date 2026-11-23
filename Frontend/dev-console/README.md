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

Callback AuthService возвращает JSON, а не редиректит на фронтенд, поэтому токен
переносится вручную:

1. Нажми «Открыть Steam» и пройди вход.
2. В новой вкладке появится JSON вида
   `{"token":"eyJ...","refreshToken":"...","userId":1,"nickName":"...","avatarUrl":"...","role":"User"}`.
3. Скопируй его целиком, вставь в поле «Ответ логина» и нажми «Применить ответ»
   (или `Ctrl+Enter`).

Access-токен живёт 2 минуты. Консоль сама обновляет его через
`POST /api/auth/refresh`:

- за 30 секунд до истечения — перед следующим защищённым запросом;
- раз в 30 секунд, пока страница открыта;
- один повтор запроса, если сервер всё-таки ответил `401`.

## Порядок тестирования гонки

1. **Создать гонку** в блоке «Гонки»:
   ```json
   { "name": "Spa 6h", "track": "Spa", "startsAt": "2026-11-20T18:00:00Z", "laps": 0 }
   ```
   `POST /api/races` требует авторизацию. Создатель (или `Admin`) может менять и
   удалять гонку.
2. Нажать «Выбрать» у гонки — `raceId` подставится в блок заявок.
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

Ручной режим с JSON спрятан в `details` «Ручной режим»:

- JSON заполняется автоматически и обновляется при выборе гонки;
- кнопка «Собрать из формы» пересобирает тело из полей регистрации;
- под полем показывается, валиден ли JSON, ещё до отправки;
- пустое поле и синтаксическая ошибка объясняются отдельными сообщениями.

## Эндпоинты

### RaceDirectorService

| Метод | Маршрут | Авторизация |
| --- | --- | --- |
| GET | `/api/races?page=1&pageSize=20&includeCancelled=false` | нет |
| GET | `/api/races/{raceId}` | нет |
| POST | `/api/races` | да |
| PUT | `/api/races/{raceId}` | да (создатель или Admin) |
| DELETE | `/api/races/{raceId}` | да (создатель или Admin) |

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

## Ограничения текущей итерации

- `RaceId` в заявке не проверяется по RaceDirectorService: если гонку удалить,
  заявки останутся.
- Нет правила «один пилот — одна команда».
- Выход/исключение пилота не убирает его из уже созданных заявок.
- Владелец не может отменить отправленное приглашение и не видит их список.
- Этап 4 (уведомления, нормальный callback авторизации) не реализован.
