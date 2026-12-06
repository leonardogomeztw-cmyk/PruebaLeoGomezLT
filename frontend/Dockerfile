# syntax=docker/dockerfile:1
# Etapa 1: compilar React/Vite
FROM node:22-alpine AS build
WORKDIR /app

# Se copian primero package*.json: la capa de dependencias queda en caché mientras no cambien.
COPY package*.json ./
# 'npm ci' instala EXACTAMENTE lo que dice package-lock.json (build reproducible).
RUN npm ci

COPY . .
# Vite incrusta esta variable en el bundle durante el build (no se puede cambiar en runtime).
ARG VITE_API_BASE_URL=http://localhost:8080
ENV VITE_API_BASE_URL=$VITE_API_BASE_URL
RUN npm run build

# Etapa 2: servir archivos estáticos con Nginx
FROM nginx:1.27-alpine
COPY --from=build /app/dist /usr/share/nginx/html
COPY nginx.conf /etc/nginx/conf.d/default.conf
EXPOSE 80
