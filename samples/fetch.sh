#!/usr/bin/env bash
# Downloads the real Minecraft files listed in sources.tsv into this folder and verifies them.
set -euo pipefail
cd "$(dirname "$0")"

while IFS=$'\t' read -r file license url sha256; do
  [[ $file == \#* ]] && continue
  if ! sha256sum --status -c <<< "$sha256  $file" 2> /dev/null; then
    echo "$file"
    mkdir -p "$(dirname "$file")"
    curl -fsSL --retry 3 -o "$file" "$url"
    sha256sum --quiet -c <<< "$sha256  $file"
  fi
done < sources.tsv
