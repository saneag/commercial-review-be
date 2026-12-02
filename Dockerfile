FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /source
COPY src/Intercon.Domain/Intercon.Domain.csproj src/Intercon.Domain/
COPY src/Intercon.Application/Intercon.Application.csproj src/Intercon.Application/
COPY src/Intercon.Infrastructure/Intercon.Infrastructure.csproj src/Intercon.Infrastructure/
COPY src/Intercon.Presentation/Intercon.Presentation.csproj src/Intercon.Presentation/
RUN dotnet restore src/Intercon.Presentation -m:1
COPY src/ src/
RUN dotnet publish src/Intercon.Presentation -c Release -o /out -m:1 --no-restore
FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /out .
RUN mkdir -p /app/uploads /app/data-protection-keys \
    && chown -R $APP_UID:$APP_UID /app/uploads /app/data-protection-keys
ARG GIT_COMMIT=unknown
ARG BUILT_AT=
ENV GIT_COMMIT=$GIT_COMMIT BUILT_AT=$BUILT_AT
ENV ASPNETCORE_URLS=http://+:8080
ENV DataProtection__KeysPath=/app/data-protection-keys
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "Intercon.Presentation.dll"]
