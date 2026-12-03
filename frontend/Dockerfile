# Сборка SPA и раздача статики через nginx.
# Контекст сборки — каталог frontend:
#   docker build -f frontend/Dockerfile frontend

FROM node:22-alpine AS build
WORKDIR /app

# Сначала только манифесты — слой npm ci кэшируется, пока не меняются зависимости.
COPY package.json package-lock.json ./
RUN npm ci

COPY . .
RUN npm run build

FROM nginx:1.27-alpine
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist /usr/share/nginx/html

EXPOSE 80
