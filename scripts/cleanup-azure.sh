#!/usr/bin/env bash
set -euo pipefail

RESOURCE_GROUP="${RESOURCE_GROUP:-rg-ecommerce-training-dev}"

read -r -p "Delete resource group '$RESOURCE_GROUP' and every resource inside it? Type DELETE: " confirmation
if [[ "$confirmation" != "DELETE" ]]; then
  echo "Cleanup cancelled."
  exit 0
fi

az group delete --name "$RESOURCE_GROUP" --yes --no-wait
echo "Resource-group deletion submitted."
