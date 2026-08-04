#!/bin/bash
set -e

# Post-merge setup for EnterpriseDeveloperPortal (.NET 9)
# Restores NuGet packages and builds the entire solution.
# Idempotent and non-interactive (stdin is closed during execution).

echo "[post-merge] Restoring packages..."
dotnet restore EnterpriseDeveloperPortal.sln --verbosity quiet

echo "[post-merge] Building solution..."
dotnet build EnterpriseDeveloperPortal.sln \
  --no-restore \
  --configuration Debug \
  -p:TreatWarningsAsErrors=false \
  --verbosity quiet

echo "[post-merge] Done."
