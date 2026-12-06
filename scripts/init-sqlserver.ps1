param(
  [string]$Container = "asisya-sqlserver",
  [string]$Password = 'Leonardo$1052Gomez!'
)
$ErrorActionPreference = "Stop"
Write-Host "Esperando SQL Server..."
$ready = $false
for ($i=0; $i -lt 30; $i++) {
  docker exec $Container /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P $Password -C -Q "SELECT 1" 2>$null | Out-Null
  if ($LASTEXITCODE -eq 0) { $ready = $true; break }
  Start-Sleep -Seconds 5
}
if (-not $ready) { throw "SQL Server no respondió. Revisa docker compose logs db y confirma la contraseña." }
docker cp "database/001_init.sql" "${Container}:/tmp/001_init.sql"
docker exec $Container /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P $Password -C -b -i /tmp/001_init.sql
if ($LASTEXITCODE -ne 0) { throw "Falló la inicialización SQL." }
Write-Host "Base AsisyaDb, tabla, inserts y stored procedures creados."
