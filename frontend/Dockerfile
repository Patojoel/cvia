# Le site : les fichiers construits par Vite, servis par Caddy, qui renvoie /api vers l'API.
FROM node:24-slim AS build
WORKDIR /src
COPY package.json package-lock.json ./
RUN npm ci
COPY . .
# Publique et sans secret : l'API est sous la même adresse que le site.
ENV VITE_API_BASE_URL=/api/v1
RUN npm run build

FROM caddy:2
COPY --from=build /src/dist /srv
