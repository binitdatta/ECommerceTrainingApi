#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_DIR="$(cd "$SCRIPT_DIR/.." && pwd)"
cd "$PROJECT_DIR"

APP_NAME="${APP_NAME:-ecommerce-training-$RANDOM-$RANDOM}"
RESOURCE_GROUP="${RESOURCE_GROUP:-rg-ecommerce-training-dev}"
LOCATION="${LOCATION:-eastus}"
SKU="${SKU:-F1}"

command -v dotnet >/dev/null 2>&1 || { echo "dotnet CLI is required." >&2; exit 1; }
command -v az >/dev/null 2>&1 || { echo "Azure CLI is required." >&2; exit 1; }

dotnet --list-sdks | grep -q '^10\.' || {
  echo ".NET 10 SDK is required. Current SDKs:" >&2
  dotnet --list-sdks >&2
  exit 1
}

az account show >/dev/null 2>&1 || az login

echo "Building the .NET 10 project..."
dotnet restore
dotnet build --configuration Release --no-restore

echo "Creating/updating Azure App Service and deploying the application..."
az webapp up \
  --name "$APP_NAME" \
  --resource-group "$RESOURCE_GROUP" \
  --location "$LOCATION" \
  --sku "$SKU" \
  --os-type Linux

# Enforce basic transport settings. Swagger remains enabled because this is a training lab.
az webapp config set \
  --name "$APP_NAME" \
  --resource-group "$RESOURCE_GROUP" \
  --min-tls-version 1.2 \
  --ftps-state Disabled \
  --always-on false \
  --output none

az webapp log config \
  --name "$APP_NAME" \
  --resource-group "$RESOURCE_GROUP" \
  --docker-container-logging filesystem \
  --level Info \
  --output none

APP_URL="https://${APP_NAME}.azurewebsites.net"

echo
echo "Deployment completed."
echo "Application: $APP_URL"
echo "Swagger UI:  $APP_URL/swagger"
echo "Health:      $APP_URL/health"
echo
echo "Important: the in-memory database is recreated whenever the App Service process restarts."
