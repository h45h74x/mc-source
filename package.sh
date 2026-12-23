#!/usr/bin/env bash
# Builds the self-contained release packages into dist/. Usage: ./package.sh <version>
set -euo pipefail
cd "$(dirname "$0")"
version=${1:?Usage: ./package.sh <version>}

rm -rf dist
mkdir dist
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT

for rid in win-x64 linux-x64 osx-arm64; do
  name="mc-source-$version-$rid"
  dotnet publish McSource.Core.Cli -c Release -r "$rid" --self-contained \
    -p:PublishSingleFile=true -p:DebugType=none -p:Version="$version" -o "$work/$name"
  cp README.md LICENSE THIRD-PARTY-NOTICES.txt "$work/$name"
  if [[ $rid == win-* ]]; then
    (cd "$work" && zip -qr "$OLDPWD/dist/$name.zip" "$name")
  else
    tar -C "$work" -czf "dist/$name.tar.gz" "$name"
  fi
done
