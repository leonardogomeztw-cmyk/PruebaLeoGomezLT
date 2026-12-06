param(
  [Parameter(Mandatory=$true)][string]$DockerHubUser,
  [string]$Tag = "latest",
  [string]$ApiBaseUrl = "http://localhost:8080"
)
$ErrorActionPreference = "Stop"
docker login -u $DockerHubUser
if ($LASTEXITCODE -ne 0) { throw "Docker login falló" }
docker build -t "$DockerHubUser/asisya-api:$Tag" ./backend
if ($LASTEXITCODE -ne 0) { throw "Build API falló" }
docker build --build-arg "VITE_API_BASE_URL=$ApiBaseUrl" -t "$DockerHubUser/asisya-web:$Tag" ./frontend
if ($LASTEXITCODE -ne 0) { throw "Build frontend falló" }
docker push "$DockerHubUser/asisya-api:$Tag"
if ($LASTEXITCODE -ne 0) { throw "Push API falló" }
docker push "$DockerHubUser/asisya-web:$Tag"
if ($LASTEXITCODE -ne 0) { throw "Push frontend falló" }
Write-Host "Imágenes publicadas: $DockerHubUser/asisya-api:$Tag y $DockerHubUser/asisya-web:$Tag"
