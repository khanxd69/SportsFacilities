
# syntax=docker/dockerfile:1

###############################################################################
# Stage 1: Frontend assets (Sass + esbuild)
# Builds ClientApp/ into wwwroot/dist. wwwroot/dist is git-ignored, so it must
# be regenerated inside the image before the .NET publish step below.
###############################################################################
FROM node:20-alpine AS nodebuild

WORKDIR /src

COPY src/SportsFacilities.Web/package.json src/SportsFacilities.Web/package-lock.json ./
RUN npm ci

COPY src/SportsFacilities.Web/ClientApp ./ClientApp
COPY src/SportsFacilities.Web/wwwroot ./wwwroot

# Build CSS with Sass and JavaScript with esbuild.
RUN npm run build

###############################################################################
# Stage 2: .NET SDK - publish the application
###############################################################################
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

# Copy the compiled frontend assets produced by the nodebuild stage.
COPY --from=nodebuild /src/wwwroot/dist ./src/SportsFacilities.Web/wwwroot/dist

# Copy the solution and .NET source.
COPY SportsFacilities.slnx .
COPY src/ ./src/

# The project is located at /src/src/SportsFacilities.Web
WORKDIR /src/src/SportsFacilities.Web

RUN dotnet restore
RUN dotnet publish -c Release -o /app/publish --no-restore

###############################################################################
# Stage 3: Runtime image
###############################################################################
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Production

COPY --from=build /app/publish .

# Railway provides the PORT environment variable at runtime.
# Fall back to 8080 when PORT is not provided (useful for local Docker testing).
CMD ["sh", "-c", "dotnet SportsFacilities.Web.dll --urls http://+:${PORT:-8080}"]

