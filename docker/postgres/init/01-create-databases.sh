#!/bin/bash
# Создаёт базы из POSTGRES_MULTIPLE_DATABASES (через запятую).
# Запускается один раз при первой инициализации тома postgres_data.
set -euo pipefail

if [ -z "${POSTGRES_MULTIPLE_DATABASES:-}" ]; then
  echo "[initdb] POSTGRES_MULTIPLE_DATABASES не задан — пропускаю."
  exit 0
fi

for db in $(echo "${POSTGRES_MULTIPLE_DATABASES}" | tr ',' ' '); do
  echo "[initdb] Проверяю базу '${db}'..."
  if [ "$(psql -tAc "SELECT 1 FROM pg_database WHERE datname='${db}'" --username "${POSTGRES_USER}" --dbname "${POSTGRES_DB}")" = "1" ]; then
    echo "[initdb] База '${db}' уже существует."
  else
    psql -v ON_ERROR_STOP=1 --username "${POSTGRES_USER}" --dbname "${POSTGRES_DB}" \
      -c "CREATE DATABASE \"${db}\" OWNER \"${POSTGRES_USER}\";"
    echo "[initdb] База '${db}' создана."
  fi
done
