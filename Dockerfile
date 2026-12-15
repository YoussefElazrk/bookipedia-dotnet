# Bookipedia in one container: build the app with the SDK image, then copy only the
# published files into the small runtime image.
#
#   docker build -t bookipedia .
#   docker run --rm -p 8080:8080 bookipedia
#   open http://localhost:8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy the project files first so a code change does not invalidate the restore layer.
COPY Bookipedia.sln ./
COPY src/Bookipedia.Domain/Bookipedia.Domain.csproj src/Bookipedia.Domain/
COPY src/Bookipedia.Infrastructure/Bookipedia.Infrastructure.csproj src/Bookipedia.Infrastructure/
COPY src/Bookipedia.Web/Bookipedia.Web.csproj src/Bookipedia.Web/
COPY tests/Bookipedia.Tests/Bookipedia.Tests.csproj tests/Bookipedia.Tests/
RUN dotnet restore src/Bookipedia.Web/Bookipedia.Web.csproj

COPY . .
RUN dotnet publish src/Bookipedia.Web/Bookipedia.Web.csproj --configuration Release --no-restore --output /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# The database lives in a volume so a new container keeps the orders and the users.
ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    ConnectionStrings__DefaultConnection="Data Source=/app/data/bookipedia.db" \
    DOTNET_RUNNING_IN_CONTAINER=true

COPY --from=build /app/publish .

# The app runs as the image's non-root user, so it needs to own the folders it writes to:
# the SQLite database and the uploaded cover images.
RUN mkdir -p /app/data \
    && chown -R $APP_UID /app/data \
    && chown -R $APP_UID /app/wwwroot

USER $APP_UID
EXPOSE 8080

ENTRYPOINT ["dotnet", "Bookipedia.Web.dll"]
