FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /source
COPY src/Intercon.Domain/Intercon.Domain.csproj src/Intercon.Domain/
COPY src/Intercon.Application/Intercon.Application.csproj src/Intercon.Application/
COPY src/Intercon.Infrastructure/Intercon.Infrastructure.csproj src/Intercon.Infrastructure/
COPY src/Intercon.Presentation/Intercon.Presentation.csproj src/Intercon.Presentation/
RUN dotnet restore src/Intercon.Presentation -m:1
COPY src/ src/
RUN dotnet publish src/Intercon.Presentation -c Release -o /out -m:1 --no-restore
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /out .
ARG GIT_COMMIT=unknown
ARG BUILT_AT=
ENV GIT_COMMIT=$GIT_COMMIT BUILT_AT=$BUILT_AT
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Intercon.Presentation.dll"]
