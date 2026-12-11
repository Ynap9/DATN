# Build từ thư mục kho.be (context chứa mọi project): docker build -f kho.be.api/Dockerfile -t kho.be.api .
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
ENV TZ=Asia/Ho_Chi_Minh
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
# Chép riêng csproj trước để lớp restore được dùng lại khi chỉ đổi mã nguồn
COPY ["kho.be.api/kho.be.api.csproj", "kho.be.api/"]
COPY ["kho.be.applications/kho.be.applications.csproj", "kho.be.applications/"]
COPY ["kho.be.domain/kho.be.domain.csproj", "kho.be.domain/"]
COPY ["kho.be.infrastructure.data/kho.be.infrastructure.data.csproj", "kho.be.infrastructure.data/"]
COPY ["kho.be.infrastructure.external/kho.be.infrastructure.external.csproj", "kho.be.infrastructure.external/"]
COPY ["kho.be.shared/kho.be.shared.csproj", "kho.be.shared/"]
RUN dotnet restore "kho.be.api/kho.be.api.csproj"
COPY . .

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "kho.be.api/kho.be.api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "kho.be.api.dll"]
