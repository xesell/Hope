# syntax=docker/dockerfile:1
# Build context: repository root

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

ENV DOTNET_CLI_TELEMETRY_OPTOUT=1 \
    DOTNET_NOLOGO=1

COPY global.json ./
COPY Hope.sln ./
COPY src/ ./src/

ARG PROJECT_PATH
ARG ASSEMBLY_NAME

RUN dotnet publish "${PROJECT_PATH}" \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false

RUN printf '#!/bin/sh\nexec dotnet %s.dll "$@"\n' "${ASSEMBLY_NAME}" > /app/publish/entrypoint.sh \
    && chmod +x /app/publish/entrypoint.sh

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

USER root
RUN mkdir -p /data/photos && chown -R app:app /data/photos
COPY --from=build /app/publish .
RUN chown -R app:app /app
USER app

ENTRYPOINT ["/app/entrypoint.sh"]
