#!/usr/bin/env bash
set +x
set -euo pipefail

cd -- "$(dirname -- "${BASH_SOURCE[0]}")/../.."

run_id=$(openssl rand -hex 16)
container_name="speakflow-test-sql-$run_id"
container_id=
sql_password="Sf7!$(openssl rand -hex 24)"
database=Speakflow_Issue7_Test_CI

if [[ ${GITHUB_ACTIONS:-} == true ]]; then
    printf '::add-mask::%s\n' "$sql_password"
fi

docker_cli() {
    # Git Bash would otherwise translate the SQL client path inside the container.
    MSYS_NO_PATHCONV=1 docker "$@"
}

cleanup() {
    local status=$1 owned remaining
    trap - EXIT
    if ! owned=$(docker_cli ps --all --no-trunc --filter "name=^/$container_name$" \
        --filter "label=speakflow.test-run=$run_id" --format '{{.ID}}'); then
        echo "Could not verify ownership of the test SQL Server container." >&2
        exit 1
    fi
    if [[ -z $owned && -z $container_id ]]; then
        exit "$status"
    fi
    if [[ ! $owned =~ ^[0-9a-f]{64}$ || ( -n $container_id && $owned != "$container_id" ) ]]; then
        echo "Test SQL Server container identity did not match; cleanup withheld." >&2
        exit 1
    fi
    if ! docker_cli rm --force --volumes "$owned" >/dev/null ||
        ! remaining=$(docker_cli ps --all --no-trunc --filter "id=$owned" --format '{{.ID}}') ||
        [[ -n $remaining ]]; then
        echo "Could not verify test SQL Server container removal." >&2
        exit 1
    fi
    echo "Removed test SQL Server container $container_name."
    exit "$status"
}
trap 'cleanup "$?"' EXIT
trap 'exit 130' INT
trap 'exit 143' TERM

container_id=$(MSSQL_SA_PASSWORD="$sql_password" docker_cli create \
    --name "$container_name" --label "speakflow.test-run=$run_id" \
    --env ACCEPT_EULA=Y --env MSSQL_PID=Developer --env MSSQL_SA_PASSWORD \
    --publish 127.0.0.1::1433 mcr.microsoft.com/mssql/server:2022-latest)
[[ $container_id =~ ^[0-9a-f]{64}$ ]]
docker_cli start "$container_id" >/dev/null

binding=$(docker_cli port "$container_id" 1433/tcp)
if [[ ! $binding =~ ^127\.0\.0\.1:([0-9]+)$ ]]; then
    echo "Expected the test SQL Server to publish one loopback port." >&2
    exit 1
fi
port=${BASH_REMATCH[1]}
sqlcmd_path=$(docker_cli exec "$container_id" /bin/sh -c '
    for path in /opt/mssql-tools18/bin/sqlcmd /opt/mssql-tools/bin/sqlcmd; do
        if [ -x "$path" ]; then
            printf "%s\n" "$path"
            exit 0
        fi
    done
    exit 1
')

sqlcmd() {
    SQLCMDPASSWORD="$sql_password" MSYS_NO_PATHCONV=1 timeout 12s docker exec \
        --env SQLCMDPASSWORD "$container_id" "$sqlcmd_path" \
        -S localhost -U sa -C -l 2 -t 8 -b -Q "$1"
}

deadline=$((SECONDS + 90))
until sqlcmd 'SET NOCOUNT ON; SELECT 1;' >/dev/null 2>&1; do
    if (( SECONDS >= deadline )); then
        echo "Test SQL Server readiness timed out." >&2
        exit 1
    fi
    sleep 2
done
sqlcmd "CREATE DATABASE [$database];"

echo "Test SQL Server is ready on loopback port $port."
SPEAKFLOW_TEST_SQL_CONNECTION="Server=127.0.0.1,$port;Database=$database;User ID=sa;Password=$sql_password;Encrypt=True;TrustServerCertificate=True;Connect Timeout=10" \
    dotnet test backend/Speakflow.sln --configuration Release --no-build
