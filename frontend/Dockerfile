# Build lépés: a React appot statikus fájlokká fordítjuk
FROM node:22-alpine AS build
WORKDIR /app
COPY package*.json ./
RUN npm ci
COPY . .
RUN npm run build

# A kész fájlokat az nginx szolgálja ki (a reverse proxy ezt hívja)
FROM nginx:alpine
COPY --from=build /app/dist /usr/share/nginx/html
COPY nginx-spa.conf /etc/nginx/conf.d/default.conf
EXPOSE 80
