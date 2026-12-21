# См. статью по ссылке https://aka.ms/customizecontainer, чтобы узнать как настроить контейнер отладки и как Visual Studio использует этот Dockerfile для создания образов для ускорения отладки.

# Этот этап используется при запуске из VS в быстром режиме (по умолчанию для конфигурации отладки)
FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080


# Этот этап используется для сборки проекта службы
FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["Directory.Packages.props","."]
COPY ["Directory.Build.props","."]
COPY ["Directory.Build.targets","."]
COPY ["TgBotFrame.Transmitter/TgBotFrame.Transmitter.csproj","TgBotFrame.Transmitter/"]
COPY ["TgBotFrame.Transmitter.Shared/TgBotFrame.Transmitter.Shared.csproj","TgBotFrame.Transmitter.Shared/"]
RUN dotnet restore "./TgBotFrame.Transmitter/TgBotFrame.Transmitter.csproj" -p:TargetFrameworks=net10.0
COPY . .
WORKDIR "/src/TgBotFrame.Transmitter"
RUN rm -f /src/global.json
RUN dotnet build "./TgBotFrame.Transmitter.csproj" -f net10.0 -c $BUILD_CONFIGURATION -o /app/build -p:TargetFrameworks=net10.0

# Этот этап используется для публикации проекта службы, который будет скопирован на последний этап
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./TgBotFrame.Transmitter.csproj" -f net10.0 -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false -p:TargetFrameworks=net10.0

# Этот этап используется в рабочей среде или при запуске из VS в обычном режиме (по умолчанию, когда конфигурация отладки не используется)
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "TgBotFrame.Transmitter.dll"]