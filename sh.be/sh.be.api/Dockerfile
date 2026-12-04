# Build từ thư mục sh.be (context chứa mọi project): docker build -f sh.be.api/Dockerfile -t sh.be.api .
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
# Không cài gói font của hệ điều hành: thiếu Times New Roman thì phải báo lỗi font, không được lặng lẽ dựng chữ ký bằng font thay thế
ENV TZ=Asia/Ho_Chi_Minh
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
# Chép riêng csproj trước để lớp restore được dùng lại khi chỉ đổi mã nguồn
COPY ["sh.be.api/sh.be.api.csproj", "sh.be.api/"]
COPY ["sh.be.applications/sh.be.applications.csproj", "sh.be.applications/"]
COPY ["sh.be.domain/sh.be.domain.csproj", "sh.be.domain/"]
COPY ["sh.be.infrastructure.data/sh.be.infrastructure.data.csproj", "sh.be.infrastructure.data/"]
COPY ["sh.be.infrastructure.external/sh.be.infrastructure.external.csproj", "sh.be.infrastructure.external/"]
COPY ["sh.be.shared/sh.be.shared.csproj", "sh.be.shared/"]
RUN dotnet restore "sh.be.api/sh.be.api.csproj"
COPY . .
# Font Times New Roman không nằm trong git: thiếu thư mục Fonts thì image vẫn build được, chỉ không ký được mẫu cần font đó
RUN mkdir -p /fonts && find sh.be.api -maxdepth 2 -path '*/Fonts/*' -iname '*.ttf' -exec cp {} /fonts/ \;

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "sh.be.api/sh.be.api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /fonts/ /usr/share/fonts/truetype/times/
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "sh.be.api.dll"]
