# Builds the front end and the API, and packs them together into one small image.

FROM node:24-alpine AS web
WORKDIR /web
# The packages are installed before the code is copied, so a code change doesn't install them again.
COPY web/package.json web/package-lock.json ./
RUN npm ci
COPY web/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS api
WORKDIR /source
COPY global.json Directory.Build.props ./
COPY src/Api/ServiceDesk.Api.csproj src/Api/
RUN dotnet restore src/Api
COPY src/Api/ src/Api/
RUN dotnet publish src/Api --no-restore --output /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=api /app ./
COPY --from=web /web/dist ./wwwroot
# Not the administrator, so a break-in through the app gets as little as possible.
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "ServiceDesk.Api.dll"]
