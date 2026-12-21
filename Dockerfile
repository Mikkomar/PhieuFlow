# syntax=docker/dockerfile:1

# FormBuilder and FormFiller, one target each. Build both with `docker compose build`
# (deploy/compose.yml).

FROM node:22-slim AS css
WORKDIR /repo
COPY package.json package-lock.json ./
RUN npm ci
COPY tailwind.css ./
COPY src ./src
RUN npm run build:css

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /repo
COPY src ./src
# The CSS must exist before publish, which collects static files when it evaluates the project.
COPY --from=css /repo/src/PhieuFlow.FormBuilder/wwwroot/css ./src/PhieuFlow.FormBuilder/wwwroot/css
COPY --from=css /repo/src/PhieuFlow.FormFiller/wwwroot/css ./src/PhieuFlow.FormFiller/wwwroot/css
RUN --mount=type=cache,target=/root/.nuget/packages \
    dotnet publish src/PhieuFlow.FormBuilder -c Release -o /out/formbuilder -p:SkipTailwindBuild=true \
 && dotnet publish src/PhieuFlow.FormFiller -c Release -o /out/formfiller -p:SkipTailwindBuild=true

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
RUN apt-get update \
 && apt-get install -y --no-install-recommends curl \
 && rm -rf /var/lib/apt/lists/* \
 # A named volume takes its owner from this directory, so the app user can write its keys.
 && install -d -o app -g app /home/app/.aspnet /home/app/.aspnet/DataProtection-Keys
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER app

FROM runtime AS formbuilder
COPY --from=build /out/formbuilder ./
ENTRYPOINT ["dotnet", "PhieuFlow.FormBuilder.dll"]

FROM runtime AS formfiller
COPY --from=build /out/formfiller ./
ENTRYPOINT ["dotnet", "PhieuFlow.FormFiller.dll"]
