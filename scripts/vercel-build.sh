#!/usr/bin/env bash
# Builds ProfAlan on Vercel. The build image has Node but no .NET SDK, so the SDK is installed first.
# SUPABASE_URL and SUPABASE_ANON_KEY come from the Vercel project's environment variables;
# the publish step writes them into wwwroot/appsettings.json, which is never committed.
set -euo pipefail

export DOTNET_ROOT="$HOME/.dotnet"
export PATH="$DOTNET_ROOT:$PATH"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_NOLOGO=1
# The build image has no ICU libraries; the compiler does not need culture data.
export DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1

if ! dotnet --list-sdks 2>/dev/null | grep -q '^10\.'; then
    curl -sSL https://dot.net/v1/dotnet-install.sh -o /tmp/dotnet-install.sh
    bash /tmp/dotnet-install.sh --channel 10.0 --install-dir "$DOTNET_ROOT"
fi

if [ -z "${SUPABASE_URL:-}" ] || [ -z "${SUPABASE_ANON_KEY:-}" ]; then
    echo "Warning: SUPABASE_URL or SUPABASE_ANON_KEY is not set, so this deployment will run in demo mode."
fi

# The SDK lists the app's config files when the project loads, so appsettings.json must exist before
# publishing starts; on a fresh checkout the build's own config step would run too late.
node scripts/write-config.mjs

dotnet publish ProfAlan.csproj -c Release -o publish
