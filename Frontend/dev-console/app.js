"use strict";

/* ============================================================
   AccWeb dev console
   Статическая страница без сборки: ходит в AuthService,
   DriverService и RaceDirectorService, хранит токены в localStorage.
   ============================================================ */

const LS = {
    authBase: "accweb.dev.authBase",
    driverBase: "accweb.dev.driverBase",
    raceBase: "accweb.dev.raceBase",
    token: "accweb.dev.token",
    refreshToken: "accweb.dev.refreshToken",
    login: "accweb.dev.login",
};

const DEFAULTS = {
    authBase: "http://localhost:5065",
    driverBase: "http://localhost:5097",
    raceBase: "http://localhost:5024",
};

const state = {
    authBase: localStorage.getItem(LS.authBase) || DEFAULTS.authBase,
    driverBase: localStorage.getItem(LS.driverBase) || DEFAULTS.driverBase,
    raceBase: localStorage.getItem(LS.raceBase) || DEFAULTS.raceBase,
    token: localStorage.getItem(LS.token) || "",
    refreshToken: localStorage.getItem(LS.refreshToken) || "",
    login: readStoredJson(LS.login),
};

const $ = (id) => document.getElementById(id);

function readStoredJson(key) {
    try {
        return JSON.parse(localStorage.getItem(key) || "null");
    } catch {
        return null;
    }
}

function tryParseJson(text) {
    if (!text) return null;
    try {
        return JSON.parse(text);
    } catch {
        return null;
    }
}

function prettyBody(text) {
    if (!text) return "(пустое тело)";
    const json = tryParseJson(text);
    if (json === null) return text;
    return JSON.stringify(json, null, 2);
}

function trimBase(url) {
    return url.trim().replace(/\/+$/, "");
}

function maskToken(token) {
    if (!token) return "—";
    return token.length <= 24 ? token : `${token.slice(0, 12)}…${token.slice(-6)}`;
}

function formatDate(date) {
    return new Intl.DateTimeFormat("ru-RU", {
        dateStyle: "short",
        timeStyle: "medium",
    }).format(date);
}

function formatRemaining(ms) {
    if (ms <= 0) return "истёк";
    const totalMinutes = Math.floor(ms / 60000);
    const hours = Math.floor(totalMinutes / 60);
    const minutes = totalMinutes % 60;
    if (hours > 0) return `через ${hours} ч ${minutes} мин`;
    if (totalMinutes > 0) return `через ${minutes} мин`;
    return `через ${Math.max(1, Math.floor(ms / 1000))} с`;
}

function decodeJwt(token) {
    try {
        const part = token.split(".")[1];
        if (!part) return null;
        const base64 = part.replace(/-/g, "+").replace(/_/g, "/");
        const padded = base64 + "=".repeat((4 - (base64.length % 4)) % 4);
        const bytes = Uint8Array.from(atob(padded), (c) => c.charCodeAt(0));
        return JSON.parse(new TextDecoder().decode(bytes));
    } catch {
        return null;
    }
}

function tokenExpiry(token) {
    const payload = decodeJwt(token);
    if (!payload || typeof payload.exp !== "number") return null;
    return new Date(payload.exp * 1000);
}

function persist() {
    localStorage.setItem(LS.authBase, state.authBase);
    localStorage.setItem(LS.driverBase, state.driverBase);
    localStorage.setItem(LS.raceBase, state.raceBase);
    localStorage.setItem(LS.token, state.token);
    localStorage.setItem(LS.refreshToken, state.refreshToken);
    if (state.login) {
        localStorage.setItem(LS.login, JSON.stringify(state.login));
    } else {
        localStorage.removeItem(LS.login);
    }
}

function setAuthMessage(text, kind = "muted") {
    const el = $("auth-message");
    if (!el) return;
    el.textContent = text || "";
    el.dataset.kind = kind;
}

/* ---------- авторизация ---------- */

function renderAuth() {
    const badge = $("auth-badge");
    const payload = decodeJwt(state.token);
    const expiry = tokenExpiry(state.token);
    const expired = expiry !== null && expiry.getTime() <= Date.now();

    badge.className = "badge";
    if (!state.token || !payload) {
        badge.classList.add("badge-muted");
        badge.textContent = "не авторизован";
    } else if (expired) {
        badge.classList.add("badge-err");
        badge.textContent = "токен истёк";
    } else {
        badge.classList.add("badge-ok");
        const id = payload.nameid ?? payload.sub ?? "?";
        const nick = state.login?.nickName;
        badge.textContent = nick ? `${nick} · #${id}` : `user #${id}`;
    }

    const login = state.login;
    $("fact-user").textContent = login
        ? `${login.nickName ?? "—"} (userId ${login.userId ?? "?"})`
        : "—";
    $("fact-role").textContent = login?.role ?? payload?.role ?? "—";

    if (expiry) {
        $("fact-exp").textContent = `${formatDate(expiry)} · ${formatRemaining(
            expiry.getTime() - Date.now()
        )}`;
    } else {
        $("fact-exp").textContent = state.token ? "нет claim exp" : "—";
    }

    $("fact-refresh").textContent = maskToken(state.refreshToken);
}

function applyLoginResponse(raw) {
    const text = raw.trim();
    if (!text) {
        setAuthMessage("Вставь JSON из вкладки со Steam-логином.", "err");
        return;
    }

    let data;
    if (text.startsWith("{")) {
        data = tryParseJson(text);
        if (!data) {
            setAuthMessage("Это не валидный JSON.", "err");
            return;
        }
    } else {
        data = { token: text };
    }

    const token = data.token ?? data.accessToken;
    if (!token || typeof token !== "string") {
        setAuthMessage("В ответе нет поля token / accessToken.", "err");
        return;
    }

    state.token = token;
    if (data.refreshToken) state.refreshToken = data.refreshToken;
    // Сохраняем только «полезные» поля, чтобы не тащить мусор.
    if (data.userId !== undefined || data.nickName !== undefined) {
        state.login = {
            userId: data.userId,
            nickName: data.nickName,
            role: data.role,
            avatarUrl: data.avatarUrl,
        };
    }

    persist();
    renderAuth();

    const expiry = tokenExpiry(token);
    setAuthMessage(
        expiry
            ? `Токен применён. Истекает ${formatDate(expiry)}.`
            : "Токен применён. Claim exp не найден.",
        "ok"
    );
}

let refreshPromise = null;

function tokenExpiresSoon(token, skewMs = 30000) {
    const expiry = tokenExpiry(token);
    return expiry !== null && expiry.getTime() - Date.now() <= skewMs;
}

/**
 * Обновляет пару токенов. silent=true — без сообщений и без показа ошибок
 * (используется автоматическим обновлением перед запросом).
 */
async function refreshAccessToken({ silent = false } = {}) {
    if (!state.refreshToken) {
        if (!silent) {
            setAuthMessage("Нет refresh-токена. Сначала вставь ответ логина.", "err");
        }
        return false;
    }

    // Несколько параллельных запросов не должны обновлять токен одновременно.
    if (refreshPromise) return refreshPromise;

    refreshPromise = (async () => {
        try {
            const { response, json, text } = await request(
                "auth",
                "POST",
                "/api/auth/refresh",
                { body: { refreshToken: state.refreshToken }, auth: false }
            );

            if (!response.ok || !json?.accessToken) {
                if (!silent) {
                    setAuthMessage(
                        `Не удалось обновить: ${response.status} ${
                            json?.message ?? text ?? ""
                        }`.trim(),
                        "err"
                    );
                }
                return false;
            }

            state.token = json.accessToken;
            if (json.refreshToken) state.refreshToken = json.refreshToken;
            persist();
            renderAuth();
            if (!silent) setAuthMessage("Токен обновлён.", "ok");
            return true;
        } catch {
            if (!silent) {
                setAuthMessage(
                    "AuthService недоступен. Проверь URL в блоке «Подключение».",
                    "err"
                );
            }
            return false;
        } finally {
            refreshPromise = null;
        }
    })();

    return refreshPromise;
}

/** Обновляет access-токен, если до истечения осталось меньше 30 секунд. */
async function ensureFreshToken() {
    if (!state.token || !state.refreshToken) return false;
    if (!tokenExpiresSoon(state.token)) return true;
    return refreshAccessToken({ silent: true });
}

function clearAuth() {
    state.token = "";
    state.refreshToken = "";
    state.login = null;
    persist();
    $("login-json").value = "";
    renderAuth();
    setAuthMessage("Авторизация сброшена.", "muted");
}

/* ---------- HTTP ---------- */

function buildCurl(method, url, headers, body) {
    const parts = [`curl -i -X ${method} '${url}'`];
    for (const [key, value] of Object.entries(headers)) {
        parts.push(`-H '${key}: ${value}'`);
    }
    if (body !== undefined) {
        parts.push(`-d '${JSON.stringify(body)}'`);
    }
    return parts.join(" \\\n  ");
}

async function request(service, method, path, options = {}) {
    const { body, auth = true, retried = false } = options;

    // Перед защищённым запросом обновляем токен, если он вот-вот истечёт.
    if (auth && !retried) await ensureFreshToken();

    const base =
        service === "auth"
            ? state.authBase
            : service === "race"
              ? state.raceBase
              : state.driverBase;
    const url = `${trimBase(base)}${path}`;

    const headers = { Accept: "application/json" };
    if (body !== undefined) headers["Content-Type"] = "application/json";
    if (auth && state.token) headers.Authorization = `Bearer ${state.token}`;

    const started = performance.now();
    let response;
    try {
        response = await fetch(url, {
            method,
            headers,
            body: body === undefined ? undefined : JSON.stringify(body),
        });
    } catch (error) {
        addLogEntry({
            method,
            url,
            status: 0,
            ms: performance.now() - started,
            text: `Сетевая ошибка: ${error.message}\n\nПроверь, что сервис запущен и URL верный.`,
            curl: buildCurl(method, url, headers, body),
        });
        throw error;
    }

    const text = await response.text();
    addLogEntry({
        method,
        url,
        status: response.status,
        ms: performance.now() - started,
        text,
        curl: buildCurl(method, url, headers, body),
    });

    // 401 — токен всё-таки истёк. Один раз обновляем и повторяем запрос.
    if (auth && !retried && response.status === 401 && state.refreshToken) {
        const refreshed = await refreshAccessToken({ silent: true });
        if (refreshed) {
            return request(service, method, path, { ...options, retried: true });
        }
    }

    return { response, text, json: tryParseJson(text) };
}

function addLogEntry({ method, url, status, ms, text, curl }) {
    const log = $("log");
    log.querySelector(".log-empty")?.remove();

    const entry = document.createElement("article");
    entry.className = "entry";

    const head = document.createElement("div");
    head.className = "entry-head";

    const methodEl = document.createElement("span");
    methodEl.className = "method";
    methodEl.textContent = method;

    const urlEl = document.createElement("span");
    urlEl.textContent = url.replace(/^https?:\/\/[^/]+/, "");

    const msEl = document.createElement("span");
    msEl.className = "ms";
    msEl.textContent = `${Math.round(ms)} ms`;

    const statusEl = document.createElement("span");
    statusEl.className = "status";
    if (status === 0) {
        statusEl.classList.add("status-net");
        statusEl.textContent = "network";
    } else {
        statusEl.classList.add(`status-${Math.floor(status / 100)}xx`);
        statusEl.textContent = String(status);
    }

    head.append(methodEl, urlEl, statusEl, msEl);

    const pre = document.createElement("pre");
    pre.textContent = prettyBody(text);

    const actions = document.createElement("div");
    actions.className = "entry-actions";
    const copyBtn = document.createElement("button");
    copyBtn.className = "btn btn-ghost";
    copyBtn.type = "button";
    copyBtn.textContent = "Копировать cURL";
    copyBtn.addEventListener("click", () => copyText(curl, copyBtn));
    actions.append(copyBtn);

    entry.append(head, pre, actions);
    log.prepend(entry);
}

async function copyText(text, button) {
    try {
        await navigator.clipboard.writeText(text);
    } catch {
        const area = document.createElement("textarea");
        area.value = text;
        area.style.position = "fixed";
        area.style.opacity = "0";
        document.body.append(area);
        area.select();
        document.execCommand("copy");
        area.remove();
    }
    const previous = button.textContent;
    button.textContent = "Скопировано";
    setTimeout(() => {
        button.textContent = previous;
    }, 1200);
}

/* ---------- профиль ---------- */

function initials(name) {
    if (!name) return "?";
 ;   return name
        .split(/\s+/)
        .filter(Boolean)
        .slice(0, 2)
        .map((part) => part[0].toUpperCase())
        .join("");
}

function renderProfile(dto) {
    const card = $("profile-card");
    card.hidden = false;

    const title = dto.fullName || dto.nickName || `Driver #${dto.id}`;
    $("profile-name").textContent = title;

    const meta = [
        `#${dto.id}`,
        dto.nickName,
        dto.rank,
        `rating ${dto.rating}`,
        dto.country,
        `${dto.racesCount} стартов`,
    ].filter(Boolean);
    $("profile-meta").textContent = meta.join(" · ");

    const avatar = $("profile-avatar");
    avatar.replaceChildren();
    if (dto.avatarUrl) {
        const img = document.createElement("img");
        img.src = dto.avatarUrl;
        img.alt = title;
        img.referrerPolicy = "no-referrer";
        avatar.append(img);
    } else {
        avatar.textContent = initials(title);
    }

    if (dto.fullName) $("update-fullname").value = dto.fullName;
    if (dto.country) $("update-country").value = dto.country;
}

async function getMe() {
    try {
        const { response, json } = await request("driver", "GET", "/api/drivers/me");
        if (response.ok && json) renderProfile(json);
    } catch {
        /* уже залогировано в ленте */
    }
}

async function getDriverById() {
    const id = Number($("driver-id").value);
    if (!Number.isInteger(id) || id <= 0) {
        $("driver-id").focus();
        return;
    }
    try {
        const { response, json } = await request("driver", "GET", `/api/drivers/${id}`);
        if (response.ok && json) renderProfile(json);
    } catch {
        /* уже залогировано */
    }
}

async function updateMe(event) {
    event.preventDefault();
    const fullName = $("update-fullname").value.trim();
    const country = $("update-country").value.trim();

    if (!/^[A-Za-zА-Яа-я]+\s[A-Za-zА-Яа-я]+$/.test(fullName)) {
        setAuthMessage("FullName должен быть в формате «Имя Фамилия».", "err");
        return;
    }

    try {
        const { response, json } = await request("driver", "PUT", "/api/drivers/updateMe", {
            body: { fullName, country: country || null },
        });
        if (response.ok && json) {
            renderProfile(json);
            setAuthMessage("Профиль обновлён.", "ok");
        } else if (json?.title || json?.errors) {
            setAuthMessage("Проверь поля: сервер вернул ошибку валидации.", "err");
        }
    } catch {
        /* уже залогировано */
    }
}

/* ---------- общие помощники для списков ---------- */

let toastTimer = null;
function flash(text, kind = "ok") {
    const el = $("toast");
    el.textContent = text;
    el.dataset.kind = kind;
    el.classList.add("show");
    clearTimeout(toastTimer);
    toastTimer = setTimeout(() => el.classList.remove("show"), 2800);
}

/** Запрос к сервису (по умолчанию DriverService), который никогда не бросает. */
async function call(method, path, body, service = "driver") {
    try {
        const { response, json } = await request(
            service,
            method,
            path,
            body === undefined ? {} : { body }
        );
        return { ok: response.ok, status: response.status, json };
    } catch {
        return { ok: false, status: 0, json: null };
    }
}

function failMessage(r) {
    if (r.status === 0) return "Сервис недоступен.";
    if (r.status === 401) return "Нужна авторизация (401).";
    if (r.status === 403) return "Недостаточно прав (403).";
    return r.json?.message ?? r.json?.title ?? `Ошибка ${r.status}.`;
}

/** Вызов + toast: на успех пишет okText, на ошибку — причину. */
async function act(method, path, body, okText, service = "driver") {
    const r = await call(method, path, body, service);
    if (r.ok) flash(okText, "ok");
    else flash(failMessage(r), "err");
    return r;
}

function intOf(id, { required = true } = {}) {
    const value = $(id).value.trim();
    if (!value && !required) return undefined;
    const n = Number(value);
    if (!Number.isInteger(n) || n <= 0) {
        $(id).focus();
        flash("Заполни числовое поле (целое > 0).", "err");
        return null;
    }
    return n;
}

function clampInt(raw, fallback, min, max) {
    const n = Number(raw);
    if (!Number.isInteger(n)) return fallback;
    return Math.min(max, Math.max(min, n));
}

function jsonOf(id) {
    const parsed = tryParseJson($(id).value.trim());
    if (parsed === null || typeof parsed !== "object") {
        $(id).focus();
        flash("В поле должен быть валидный JSON-объект.", "err");
        return null;
    }
    return parsed;
}

function itemsOf(json) {
    if (Array.isArray(json)) return json;
    return json?.items ?? json?.data ?? json?.results ?? [];
}

const NAME_KEYS = ["name", "title", "fullName", "nickName"];

function describe(obj) {
    if (obj === null || typeof obj !== "object") {
        return { title: String(obj), meta: "" };
    }
    const nameKey = NAME_KEYS.find((k) => typeof obj[k] === "string" && obj[k]);
    const title = nameKey ? obj[nameKey] : obj.id !== undefined ? `#${obj.id}` : "запись";
    const meta = Object.entries(obj)
        .filter(([k, v]) => k !== nameKey && v !== null && typeof v !== "object")
        .slice(0, 8)
        .map(([k, v]) => `${k}: ${v}`)
        .join(" · ");
    return { title, meta };
}

/** rows: [{ title, meta, actions: [{ label, run, danger }] }] */
function renderItems(container, rows, emptyText = "Пусто.") {
    container.hidden = false;
    container.replaceChildren();
    if (!rows.length) {
        const p = document.createElement("p");
        p.className = "empty";
        p.textContent = emptyText;
        container.append(p);
        return;
    }
    for (const row of rows) {
        const item = document.createElement("div");
        item.className = "item";

        const text = document.createElement("div");
        text.className = "item-text";
        const title = document.createElement("div");
        title.className = "item-title";
        title.textContent = row.title;
        const meta = document.createElement("div");
        meta.className = "item-meta";
        meta.textContent = row.meta || "";
        text.append(title);
        if (row.meta) text.append(meta);

        const actions = document.createElement("div");
        actions.className = "item-actions";
        for (const a of row.actions ?? []) {
            const btn = document.createElement("button");
            btn.type = "button";
            btn.className = `btn btn-sm${a.danger ? " btn-danger" : ""}`;
            btn.textContent = a.label;
            btn.addEventListener("click", a.run);
            actions.append(btn);
        }
        item.append(text, actions);
        container.append(item);
    }
}

function totalPagesOf(json, size) {
    if (typeof json?.totalPages === "number") return json.totalPages;
    const total = json?.totalCount ?? json?.total;
    return typeof total === "number" ? Math.max(1, Math.ceil(total / size)) : null;
}

function updatePager(prefix, page, size, json, count) {
    const pages = totalPagesOf(json, size);
    $(`${prefix}-info`).textContent = pages ? `стр. ${page} из ${pages}` : `стр. ${page}`;
    $(`${prefix}-prev`).disabled = page <= 1;
    $(`${prefix}-next`).disabled = pages ? page >= pages : count < size;
}

function bindPager(prefix, load) {
    $(`${prefix}-prev`).addEventListener("click", () => {
        load(clampInt($(`${prefix}-page`).value, 1, 1, 1e6) - 1);
    });
    $(`${prefix}-next`).addEventListener("click", () => {
        load(clampInt($(`${prefix}-page`).value, 1, 1, 1e6) + 1);
    });
}

function confirmAction(text) {
    return window.confirm(text);
}

/* ---------- драйверы: рейтинг ---------- */

async function getDriverRating() {
    const id = intOf("driver-id");
    if (id === null) return;
    const r = await call("GET", `/api/drivers/${id}/driverRating`);
    if (!r.ok) return flash(failMessage(r), "err");
    const d = describe(r.json);
    renderItems($("rating-view"), [{ title: `Рейтинг пилота #${id}`, meta: d.meta || JSON.stringify(r.json) }]);
}

async function getRatingHistory(pageOverride) {
    const id = intOf("driver-id");
    if (id === null) return;
    const size = clampInt($("rh-size").value, 20, 1, 100);
    const page = typeof pageOverride === "number" ? pageOverride : clampInt($("rh-page").value, 1, 1, 1e6);
    $("rh-page").value = page;
    const r = await call("GET", `/api/drivers/${id}/ratingHistory?page=${page}&pageSize=${size}`);
    if (!r.ok) return flash(failMessage(r), "err");
    const rows = itemsOf(r.json).map((x) => describe(x));
    renderItems($("rating-view"), rows, "История рейтинга пуста.");
}

/* ---------- гонки (RaceDirectorService) ---------- */

function fillRace(race) {
    $("race-id").value = race.id ?? "";
    $("race-json").value = JSON.stringify(
        {
            name: race.name,
            track: race.track,
            startsAt: race.startsAt,
            laps: race.laps,
            description: race.description,
            status: race.status,
        },
        null,
        2
    );
}

function raceRow(race) {
    return {
        ...describe(race),
        actions: [
            { label: "Выбрать", run: () => selectRace(race.id) },
            {
                label: "Изменить",
                run: () => {
                    fillRace(race);
                    $("race-id").scrollIntoView({ behavior: "smooth", block: "center" });
                },
            },
            { label: "Удалить", danger: true, run: () => deleteRace(race.id) },
        ],
    };
}

/** Выбирает гонку для блока заявок и подставляет raceId в тело POST. */
function selectRace(id) {
    $("race-id").value = id;
    $("entries-race").value = id;

    const current = tryParseJson($("entry-json").value) || {};
    current.raceId = id;
    $("entry-json").value = JSON.stringify(current, null, 2);

    $("entries-race").scrollIntoView({ behavior: "smooth", block: "center" });
    flash(`Гонка #${id} выбрана. Теперь создай заявку команды.`, "ok");
}

async function loadRaces(pageOverride) {
    const size = clampInt($("races-size").value, 20, 1, 100);
    const page =
        typeof pageOverride === "number"
            ? pageOverride
            : clampInt($("races-page").value, 1, 1, 1e6);
    $("races-page").value = page;
    const r = await call("GET", `/api/races?page=${page}&pageSize=${size}`, undefined, "race");
    if (!r.ok) return flash(failMessage(r), "err");
    const races = itemsOf(r.json);
    renderItems($("races-items"), races.map(raceRow), "Гонок пока нет. Создай первую ниже.");
    updatePager("races", page, size, r.json, races.length);
}

async function getRace() {
    const id = intOf("race-id");
    if (id === null) return;
    const r = await call("GET", `/api/races/${id}`, undefined, "race");
    if (!r.ok) return flash(failMessage(r), "err");
    fillRace(r.json);
    selectRace(r.json.id);
}

async function createRace() {
    const body = jsonOf("create-race-json");
    if (!body) return;
    const r = await act("POST", "/api/races", body, "Гонка создана.", "race");
    if (r.ok && r.json?.id) {
        fillRace(r.json);
        selectRace(r.json.id);
        loadRaces();
    }
}

async function updateRace() {
    const id = intOf("race-id");
    const body = jsonOf("race-json");
    if (id === null || !body) return;
    const r = await act("PUT", `/api/races/${id}`, body, "Гонка обновлена.", "race");
    if (r.ok) {
        fillRace(r.json);
        loadRaces();
    }
}

async function deleteRace(idOverride) {
    const raceId = typeof idOverride === "number" ? idOverride : intOf("race-id");
    if (raceId === null) return;
    if (!confirmAction(`Удалить гонку #${raceId}? Заявки команд останутся в DriverService.`))
        return;
    const r = await act("DELETE", `/api/races/${raceId}`, undefined, "Гонка удалена.", "race");
    if (r.ok) {
        if (Number($("race-id").value) === raceId) {
            $("race-id").value = "";
            $("race-json").value = "";
            $("entries-race").value = "";
        }
        loadRaces();
    }
}

/* ---------- команды: список и создание ---------- */

function selectTeam(id, load = true) {
    $("team-id").value = id;
    $("team-id").scrollIntoView({ behavior: "smooth", block: "center" });
    if (load) getTeam();
}

function teamRow(team) {
    const d = describe(team);
    return {
        ...d,
        actions: [{ label: "Открыть", run: () => selectTeam(team.id) }],
    };
}

async function loadTeams(pageOverride) {
    const size = clampInt($("teams-size").value, 20, 1, 100);
    const page = typeof pageOverride === "number" ? pageOverride : clampInt($("teams-page").value, 1, 1, 1e6);
    $("teams-page").value = page;
    const r = await call("GET", `/api/teams?page=${page}&pageSize=${size}`);
    if (!r.ok) return flash(failMessage(r), "err");
    const teams = itemsOf(r.json);
    renderItems($("teams-items"), teams.map(teamRow), "Команд пока нет.");
    updatePager("teams", page, size, r.json, teams.length);
}

async function getMyTeam() {
    const r = await call("GET", "/api/teams/my");
    if (!r.ok) return flash(failMessage(r), "err");
    if (r.json?.id) selectTeam(r.json.id);
}

async function createTeam() {
    const body = jsonOf("create-team-json");
    if (!body) return;
    const r = await act("POST", "/api/teams", body, "Команда создана.");
    if (r.ok && r.json?.id) {
        selectTeam(r.json.id);
        loadTeams();
    }
}

/* ---------- приглашения ---------- */

async function loadInvitations() {
    const r = await call("GET", "/api/teams/invitations");
    if (!r.ok) return flash(failMessage(r), "err");
    const rows = itemsOf(r.json).map((inv) => {
        const id = inv.id ?? inv.invitationId;
        const d = describe(inv);
        return {
            ...d,
            actions: [
                { label: "Принять", run: () => answerInvitation(id, "Accepted") },
                { label: "Отклонить", danger: true, run: () => answerInvitation(id, "Rejected") },
            ],
        };
    });
    renderItems($("inv-items"), rows, "Приглашений нет.");
}

async function answerInvitation(id, status) {
    const r = await act(
        "PATCH",
        `/api/teams/invitations/${id}`,
        { status },
        status === "Accepted" ? "Приглашение принято." : "Приглашение отклонено."
    );
    if (r.ok) loadInvitations();
}

/* ---------- выбранная команда ---------- */

async function getTeam() {
    const id = intOf("team-id");
    if (id === null) return;
    const r = await call("GET", `/api/teams/${id}`);
    if (!r.ok) return flash(failMessage(r), "err");
    renderItems($("team-view"), [describe(r.json)]);
    loadMembers(1);
}

async function loadMembers(pageOverride) {
    const teamId = intOf("team-id");
    if (teamId === null) return;
    const size = clampInt($("members-size").value, 10, 1, 100);
    const page = typeof pageOverride === "number" ? pageOverride : clampInt($("members-page").value, 1, 1, 1e6);
    $("members-page").value = page;
    const r = await call("GET", `/api/teams/${teamId}/members?page=${page}&pageSize=${size}`);
    if (!r.ok) return flash(failMessage(r), "err");
    const members = itemsOf(r.json);
    const rows = members.map((m) => {
        const driverId = m.driverId ?? m.id;
        return {
            ...describe(m),
            actions: [
                { label: "Владелец", run: () => transferOwner(driverId) },
                { label: "Исключить", danger: true, run: () => removeMember(driverId) },
            ],
        };
    });
    renderItems($("members-items"), rows, "Участников нет.");
    updatePager("members", page, size, r.json, members.length);
}

async function removeMember(driverId) {
    const teamId = intOf("team-id");
    if (teamId === null || !confirmAction(`Исключить пилота #${driverId} из команды?`)) return;
    const r = await act("DELETE", `/api/teams/${teamId}/members/${driverId}`, undefined, "Участник исключён.");
    if (r.ok) loadMembers();
}

async function transferOwner(driverId) {
    const teamId = intOf("team-id");
    if (teamId === null || !confirmAction(`Передать владение пилоту #${driverId}?`)) return;
    const r = await act("PATCH", `/api/teams/${teamId}/owner`, { newOwnerDriverId: driverId }, "Владелец изменён.");
    if (r.ok) getTeam();
}

async function sendInvitation() {
    const teamId = intOf("team-id");
    const driverId = intOf("invite-driver-id");
    if (teamId === null || driverId === null) return;
    await act("POST", `/api/teams/${teamId}/invitations`, { invitedDriverId: driverId }, "Приглашение отправлено.");
}

function transferOwnerFromInput() {
    const driverId = intOf("owner-driver-id");
    if (driverId !== null) transferOwner(driverId);
}

async function updateTeam() {
    const teamId = intOf("team-id");
    const body = jsonOf("update-team-json");
    if (teamId === null || !body) return;
    const r = await act("PATCH", `/api/teams/${teamId}`, body, "Команда обновлена.");
    if (r.ok) getTeam();
}

async function leaveTeam() {
    const teamId = intOf("team-id");
    if (teamId === null || !confirmAction(`Выйти из команды #${teamId}?`)) return;
    await act("PATCH", `/api/teams/${teamId}/leave`, undefined, "Ты вышел из команды.");
}

async function deleteTeam() {
    const teamId = intOf("team-id");
    if (teamId === null || !confirmAction(`Удалить команду #${teamId}? Это необратимо.`)) return;
    const r = await act("DELETE", `/api/teams/${teamId}`, undefined, "Команда удалена.");
    if (r.ok) {
        $("team-view").hidden = true;
        $("members-items").replaceChildren();
        $("entries-items").replaceChildren();
        loadTeams();
    }
}

/* ---------- заявки (entries) ---------- */

function entryUrl(teamId, entryId) {
    return `/api/teams/${teamId}/entries${entryId ? `/${entryId}` : ""}`;
}

function fillEntry(entry) {
    $("entry-id").value = entry.id ?? "";
    // GET отдаёт drivers: [{ driverId, ... }], а PUT ждёт driverIds: [..].
    $("entry-json").value = JSON.stringify(
        {
            raceId: entry.raceId,
            slot: entry.slot,
            name: entry.name,
            carNumber: entry.carNumber,
            driverIds: (entry.drivers ?? []).map((d) => d.driverId),
        },
        null,
        2
    );
}

async function loadEntries() {
    const teamId = intOf("team-id");
    const raceId = intOf("entries-race", { required: false });
    if (teamId === null || raceId === null) return;
    const query = raceId ? `?raceId=${raceId}` : "";
    const r = await call("GET", `${entryUrl(teamId)}${query}`);
    if (!r.ok) return flash(failMessage(r), "err");
    const rows = itemsOf(r.json).map((entry) => ({
        ...describe(entry),
        actions: [
            { label: "Открыть", run: () => fillEntry(entry) },
            { label: "Удалить", danger: true, run: () => deleteEntry(entry.id) },
        ],
    }));
    renderItems($("entries-items"), rows, "Заявок нет.");
}

async function getEntry() {
    const teamId = intOf("team-id");
    const entryId = intOf("entry-id");
    if (teamId === null || entryId === null) return;
    const r = await call("GET", entryUrl(teamId, entryId));
    if (!r.ok) return flash(failMessage(r), "err");
    fillEntry(r.json);
}

async function createEntry() {
    const teamId = intOf("team-id");
    const body = jsonOf("entry-json");
    if (teamId === null || !body) return;
    const r = await act("POST", entryUrl(teamId), body, "Заявка создана.");
    if (r.ok) loadEntries();
}

async function updateEntry() {
    const teamId = intOf("team-id");
    const entryId = intOf("entry-id");
    const body = jsonOf("entry-json");
    if (teamId === null || entryId === null || !body) return;
    const r = await act("PUT", entryUrl(teamId, entryId), body, "Заявка обновлена.");
    if (r.ok) loadEntries();
}

async function deleteEntry(idOverride) {
    const teamId = intOf("team-id");
    const entryId = typeof idOverride === "number" ? idOverride : intOf("entry-id");
    if (teamId === null || entryId === null || !confirmAction(`Удалить заявку #${entryId}?`)) return;
    const r = await act("DELETE", entryUrl(teamId, entryId), undefined, "Заявка удалена.");
    if (r.ok) loadEntries();
}

function bindTeamsEvents() {
    $("get-rating").addEventListener("click", getDriverRating);
    $("get-rating-history").addEventListener("click", () => getRatingHistory());

    $("races-load").addEventListener("click", () => loadRaces());
    bindPager("races", loadRaces);
    $("race-create").addEventListener("click", createRace);
    $("race-get").addEventListener("click", getRace);
    $("race-update").addEventListener("click", updateRace);
    $("race-delete").addEventListener("click", () => deleteRace());

    $("teams-load").addEventListener("click", () => loadTeams());
    $("teams-my").addEventListener("click", getMyTeam);
    bindPager("teams", loadTeams);
    $("team-create").addEventListener("click", createTeam);

    $("inv-load").addEventListener("click", loadInvitations);

    $("team-get").addEventListener("click", getTeam);
    $("team-leave").addEventListener("click", leaveTeam);
    $("team-delete").addEventListener("click", deleteTeam);
    $("members-load").addEventListener("click", () => loadMembers());
    bindPager("members", loadMembers);
    $("team-invite").addEventListener("click", sendInvitation);
    $("team-owner").addEventListener("click", transferOwnerFromInput);
    $("team-update").addEventListener("click", updateTeam);

    $("entries-load").addEventListener("click", loadEntries);
    $("entry-get").addEventListener("click", getEntry);
    $("entry-create").addEventListener("click", createEntry);
    $("entry-update").addEventListener("click", updateEntry);
    $("entry-delete").addEventListener("click", () => deleteEntry());
}

/* ---------- инициализация ---------- */

function bindEvents() {
    $("save-config").addEventListener("click", () => {
        state.authBase = trimBase($("auth-base").value) || DEFAULTS.authBase;
        state.driverBase = trimBase($("driver-base").value) || DEFAULTS.driverBase;
        state.raceBase = trimBase($("race-base").value) || DEFAULTS.raceBase;
        $("auth-base").value = state.authBase;
        $("driver-base").value = state.driverBase;
        $("race-base").value = state.raceBase;
        persist();

        const button = $("save-config");
        const previous = button.textContent;
        button.textContent = "Сохранено";
        setTimeout(() => {
            button.textContent = previous;
        }, 1200);
    });

    $("steam-login").addEventListener("click", () => {
        window.open(
            `${trimBase(state.authBase)}/api/auth/steam/login`,
            "_blank",
            "noopener"
        );
    });

    $("apply-login").addEventListener("click", () => {
        applyLoginResponse($("login-json").value);
    });

    $("login-json").addEventListener("keydown", (event) => {
        if ((event.ctrlKey || event.metaKey) && event.key === "Enter") {
            applyLoginResponse($("login-json").value);
        }
    });

    $("refresh-token").addEventListener("click", () => refreshAccessToken());
    $("clear-auth").addEventListener("click", clearAuth);

    $("get-me").addEventListener("click", getMe);
    $("get-by-id").addEventListener("click", getDriverById);
    $("update-form").addEventListener("submit", updateMe);

    bindTeamsEvents();

    $("clear-log").addEventListener("click", () => {
        $("log").replaceChildren();
        const empty = document.createElement("p");
        empty.className = "log-empty";
        empty.textContent = "Здесь появятся запросы и ответы.";
        $("log").append(empty);
    });
}

function init() {
    $("auth-base").value = state.authBase;
    $("driver-base").value = state.driverBase;
    $("race-base").value = state.raceBase;
    bindEvents();
    renderAuth();
    setInterval(renderAuth, 30000);
    // Токен живёт 2 минуты: заранее обновляем его, пока страница открыта.
    setInterval(ensureFreshToken, 30000);
}

init();
