FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build-env
WORKDIR /App

# Copy everything
COPY . ./
# Restore as distinct layers
RUN dotnet restore KvarteretBackend.csproj
# Build and publish a release
RUN dotnet publish KvarteretBackend.csproj -c Release -o out --no-restore

# Build runtime image
FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS production
WORKDIR /App

ARG APP_BUILD_DATE=unknown
ENV Version__BuildDate=$APP_BUILD_DATE
ENV ASPNETCORE_HTTP_PORTS=80

COPY --from=build-env /App/out .
ENTRYPOINT ["dotnet", "KvarteretBackend.dll"]
EXPOSE 80
