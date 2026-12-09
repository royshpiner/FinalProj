#!/bin/sh
set -eu

if [ -z "${AppSettings__Token:-}" ]; then
    key_file=/app/App_Data/jwt-signing-key

    if [ ! -s "$key_file" ]; then
        (umask 077; head -c 64 /dev/urandom | base64 -w 0 > "${key_file}.tmp")
        mv "${key_file}.tmp" "$key_file"
    fi

    AppSettings__Token=$(cat "$key_file")
    export AppSettings__Token
fi

env \
    "DemoUsers__Passwords__admin@example.test=${DASHOP_ADMIN_PASSWORD}" \
    "DemoUsers__Passwords__viewer@example.test=${DASHOP_VIEWER_PASSWORD}" \
    dotnet Dashop.Api.dll --SeedDemoUsers=true

exec dotnet Dashop.Api.dll