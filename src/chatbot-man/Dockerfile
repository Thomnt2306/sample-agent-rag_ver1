FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy solution and project files for restore
COPY AXChatbot.sln ./
COPY AXChatbot.Domain/AXChatbot.Domain.csproj ./AXChatbot.Domain/
COPY AXChatbot.Application/AXChatbot.Application.csproj ./AXChatbot.Application/
COPY AXChatbot.Infrastructure/AXChatbot.Infrastructure.csproj ./AXChatbot.Infrastructure/
COPY AXChatbot.Web/AXChatbot.Web.csproj ./AXChatbot.Web/

RUN dotnet restore AXChatbot.Web/AXChatbot.Web.csproj

# Copy everything else and build
COPY . .
RUN dotnet publish AXChatbot.Web/AXChatbot.Web.csproj -c Release -o /app/publish


# ── Runtime stage ─────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:9.0-alpine AS runtime
WORKDIR /app

COPY --from=build /app/publish .

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

ENTRYPOINT ["dotnet", "AXChatbot.Web.dll"]
