# ---------- build ----------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["src/SpringCo.Api/SpringCo.Api.csproj", "src/SpringCo.Api/"]
COPY ["src/SpringCo.Application/SpringCo.Application.csproj", "src/SpringCo.Application/"]
COPY ["src/SpringCo.Infrastructure/SpringCo.Infrastructure.csproj", "src/SpringCo.Infrastructure/"]
COPY ["src/SpringCo.Domain/SpringCo.Domain.csproj", "src/SpringCo.Domain/"]
RUN dotnet restore "src/SpringCo.Api/SpringCo.Api.csproj"
COPY . .
RUN dotnet publish "src/SpringCo.Api/SpringCo.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# ---------- runtime ----------
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
# Run as a non-root user
RUN adduser --disabled-password --gecos "" appuser && chown -R appuser /app
USER appuser
COPY --from=build /app/publish .
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
HEALTHCHECK --interval=30s --timeout=5s --retries=3 \
  CMD wget -qO- http://localhost:8080/health/live || exit 1
ENTRYPOINT ["dotnet", "SpringCo.Api.dll"]
