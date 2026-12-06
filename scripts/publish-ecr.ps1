param(
  [Parameter(Mandatory=$true)][string]$AwsAccountId,
  [Parameter(Mandatory=$true)][string]$AwsRegion,
  [string]$Tag = "latest",
  [string]$ApiBaseUrl = "http://localhost:8080"
)
$ErrorActionPreference = "Stop"
$registry = "$AwsAccountId.dkr.ecr.$AwsRegion.amazonaws.com"
aws sts get-caller-identity | Out-Null
if ($LASTEXITCODE -ne 0) { throw "No hay sesión AWS válida. Ejecuta aws configure o aws sso login." }
aws ecr get-login-password --region $AwsRegion | docker login --username AWS --password-stdin $registry
if ($LASTEXITCODE -ne 0) { throw "Login ECR falló" }
foreach ($repo in @("asisya-api", "asisya-web")) {
  aws ecr describe-repositories --repository-names $repo --region $AwsRegion 2>$null | Out-Null
  if ($LASTEXITCODE -ne 0) { aws ecr create-repository --repository-name $repo --image-scanning-configuration scanOnPush=true --region $AwsRegion | Out-Null }
}
docker build -t "asisya-api:$Tag" ./backend
if ($LASTEXITCODE -ne 0) { throw "Build API falló" }
docker build --build-arg "VITE_API_BASE_URL=$ApiBaseUrl" -t "asisya-web:$Tag" ./frontend
if ($LASTEXITCODE -ne 0) { throw "Build frontend falló" }
foreach ($repo in @("asisya-api", "asisya-web")) {
  docker tag "$repo`:$Tag" "$registry/$repo`:$Tag"
  docker push "$registry/$repo`:$Tag"
  if ($LASTEXITCODE -ne 0) { throw "Push $repo falló" }
}
Write-Host "Imágenes publicadas en $registry"
