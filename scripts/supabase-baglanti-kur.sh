#!/bin/bash
# Supabase bağlantısını bu bilgisayarda (Mac) kurar.
# Kullanım: bash scripts/supabase-baglanti-kur.sh <project-ref> <pooler-host>
# Örnek:    bash scripts/supabase-baglanti-kur.sh kgulmminubehcetvahvh aws-1-eu-central-1.pooler.supabase.com
#
# 1) studio_backend rolü için rastgele bir parola üretir (ekrana yazılmaz).
# 2) Bağlantı dizesini yalnızca bu bilgisayardaki dotnet user-secrets'e kaydeder (repoya girmez).
# 3) Parolayı atayan SQL komutunu panoya kopyalar: Supabase > SQL Editor'a yapıştırıp Run'a basın.
set -euo pipefail
cd "$(dirname "$0")/.."
REF="${1:?project-ref gerekli (Supabase > Project Settings > General)}"
HOST="${2:?pooler host gerekli (Supabase > Connect > Session pooler)}"
DOTNET="$(command -v dotnet || echo "$HOME/.dotnet/dotnet")"
CA="$PWD/database/supabase-ca-2021.crt"
PASS="$(openssl rand -base64 48 | tr -dc 'A-Za-z0-9' | cut -c1-32)"

"$DOTNET" user-secrets set "ConnectionStrings:StudioDatabase" \
  "Host=$HOST;Port=5432;Database=postgres;Username=studio_backend.$REF;Password=$PASS;SSL Mode=VerifyFull;Root Certificate=$CA;Timeout=15" >/dev/null
printf "ALTER ROLE studio_backend PASSWORD '%s';" "$PASS" | pbcopy
unset PASS

echo "Bağlantı dizesi user-secrets'e kaydedildi."
echo "Parola komutu panoya kopyalandı: Supabase > SQL Editor > yapıştır (Cmd+V) > Run."
echo "Sonra API'yi başlatın: dotnet run --launch-profile postgres"
