# Build from the root of the repository, because the server compiles the Core folders of the gallery:
#   docker build -f Server/Dockerfile -t arena-server .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY CoreTests/Core CoreTests/Core
COPY Project/Assets/NetworkingNotes Project/Assets/NetworkingNotes
COPY Server Server
RUN dotnet publish Server/Arena.Server -c Release -o /app

FROM mcr.microsoft.com/dotnet/runtime:10.0
WORKDIR /app
COPY --from=build /app .
# A user of the image without rights over the system
USER $APP_UID
EXPOSE 7777
ENTRYPOINT ["dotnet", "Arena.Server.dll"]
