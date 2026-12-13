#!/bin/sh
set -eu

if [ -z "${AppSettings__Token:-}" ]; then
    key_file=/app/App_Data/jwt-signing-key

    if [ ! -s "$key_file" ]; then
        key_temp=$(mktemp "${key_file}.XXXXXX")
        trap 'rm -f "$key_temp"' EXIT
        head -c 64 /dev/urandom | base64 -w 0 > "$key_temp"
        ln "$key_temp" "$key_file" 2>/dev/null || [ -s "$key_file" ]
        rm -f "$key_temp"
        trap - EXIT
    fi

    AppSettings__Token=$(cat "$key_file")
    export AppSettings__Token
fi

exec dotnet Dashop.Api.dll
