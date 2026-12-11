# Context là thư mục sh.fe vì bản build cần cả lib-components, projects/shared và scripts
ARG APP_ENV=production

FROM node:22-alpine AS build

WORKDIR /app

COPY package*.json ./
RUN npm ci

ARG APP_ENV
COPY . .
RUN npm run build:kho -- --configuration $APP_ENV

FROM nginx:stable-alpine

RUN rm -rf /usr/share/nginx/html/*

COPY --from=build /app/dist/kho/browser /usr/share/nginx/html
COPY projects/kho/nginx.conf /etc/nginx/conf.d/default.conf

EXPOSE 80

CMD ["nginx", "-g", "daemon off;"]
