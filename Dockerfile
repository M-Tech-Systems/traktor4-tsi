# traktor4-tsi CLI container.
#
# Scoped to the CLI only (see GitHub issue #2) -- the GUI is a desktop app
# that needs a real display; containerizing that well would mean X11/noVNC
# forwarding, a lot of complexity for software whose actual users want a
# normal install. This image covers roundtrip-check / inspect /
# make-test-mapping / generate-full-mapping: all pure file-in, file-out
# operations, which is exactly what a container is good at.
#
# Usage (see README.md "Running via Docker"):
#   docker build -t traktor4-tsi .
#   docker run --rm -v "$PWD:/data" traktor4-tsi roundtrip-check /data/Settings.tsi
#   docker run --rm -v "$PWD:/data" traktor4-tsi generate-full-mapping \
#     /data/Settings.tsi /app/data/traktor_commands_catalog_v4.5.1.json /data/master-mapping.tsi

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/Traktor4Tsi.Core/Traktor4Tsi.Core.csproj src/Traktor4Tsi.Core/
COPY src/Traktor4Tsi.Cli/Traktor4Tsi.Cli.csproj src/Traktor4Tsi.Cli/
RUN dotnet restore src/Traktor4Tsi.Cli/Traktor4Tsi.Cli.csproj

COPY src/Traktor4Tsi.Core/ src/Traktor4Tsi.Core/
COPY src/Traktor4Tsi.Cli/ src/Traktor4Tsi.Cli/

RUN dotnet publish src/Traktor4Tsi.Cli/Traktor4Tsi.Cli.csproj \
    -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS final
WORKDIR /app
COPY --from=build /app ./
COPY data/ ./data/

ENTRYPOINT ["dotnet", "/app/Traktor4Tsi.Cli.dll"]
CMD []
