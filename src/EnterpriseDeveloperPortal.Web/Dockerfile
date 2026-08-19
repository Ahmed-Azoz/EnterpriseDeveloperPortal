# syntax=docker/dockerfile:1
# Multi-stage Dockerfile for EnterpriseDeveloperPortal.Web
# Build context is expected to be the repository root, since the Web project
# references sibling projects (Application, Infrastructure, Domain, SharedKernel).
#
# Example build command (from repo root):
#   docker build -f src/EnterpriseDeveloperPortal.Web/Dockerfile -t enterprisedeveloperportal-web:local .

ARG DOTNET_SDK_IMAGE=mcr.microsoft.com/dotnet/sdk:9.0
ARG DOTNET_RUNTIME_IMAGE=mcr.microsoft.com/dotnet/aspnet:9.0

# ---------- Build stage ----------
FROM ${DOTNET_SDK_IMAGE} AS build
WORKDIR /src

# Copy only the project files first to leverage Docker layer caching for restore.
COPY EnterpriseDeveloperPortal.sln ./
COPY src/EnterpriseDeveloperPortal.Web/EnterpriseDeveloperPortal.Web.csproj src/EnterpriseDeveloperPortal.Web/
COPY src/EnterpriseDeveloperPortal.Application/EnterpriseDeveloperPortal.Application.csproj src/EnterpriseDeveloperPortal.Application/
COPY src/EnterpriseDeveloperPortal.Infrastructure/EnterpriseDeveloperPortal.Infrastructure.csproj src/EnterpriseDeveloperPortal.Infrastructure/
COPY src/EnterpriseDeveloperPortal.Domain/EnterpriseDeveloperPortal.Domain.csproj src/EnterpriseDeveloperPortal.Domain/
COPY src/EnterpriseDeveloperPortal.SharedKernel/EnterpriseDeveloperPortal.SharedKernel.csproj src/EnterpriseDeveloperPortal.SharedKernel/

RUN dotnet restore src/EnterpriseDeveloperPortal.Web/EnterpriseDeveloperPortal.Web.csproj

# Copy the remaining source and publish.
COPY src/EnterpriseDeveloperPortal.Web/ src/EnterpriseDeveloperPortal.Web/
COPY src/EnterpriseDeveloperPortal.Application/ src/EnterpriseDeveloperPortal.Application/
COPY src/EnterpriseDeveloperPortal.Infrastructure/ src/EnterpriseDeveloperPortal.Infrastructure/
COPY src/EnterpriseDeveloperPortal.Domain/ src/EnterpriseDeveloperPortal.Domain/
COPY src/EnterpriseDeveloperPortal.SharedKernel/ src/EnterpriseDeveloperPortal.SharedKernel/

ARG BUILD_CONFIGURATION=Release
RUN dotnet publish src/EnterpriseDeveloperPortal.Web/EnterpriseDeveloperPortal.Web.csproj \
	-c ${BUILD_CONFIGURATION} \
	-o /app/publish \
	--no-restore

# ---------- Runtime stage ----------
FROM ${DOTNET_RUNTIME_IMAGE} AS runtime
WORKDIR /app

# Run as a non-root user for better container security posture.
RUN useradd --uid 1654 --create-home appuser
USER appuser

COPY --from=build --chown=appuser:appuser /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "EnterpriseDeveloperPortal.Web.dll"]
