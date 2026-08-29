$expires = [DateTimeOffset]::UtcNow.AddHours(1).ToUnixTimeSeconds()

$videoId = "563a03da-c083-44f8-9230-6774777a5567"
$secret = "my-long-secret"

$baseUrl = "http://localhost:8080/videos/segments/$videoId/hls/master.m3u8"

# This must match the NGINX secure_link_md5 exactly
$value = "$expires$videoId $secret"

# Generate MD5
$md5 = [System.Security.Cryptography.MD5]::Create()

$hash = $md5.ComputeHash(
    [System.Text.Encoding]::UTF8.GetBytes($value)
)

# Convert to URL-safe Base64
$token = [Convert]::ToBase64String($hash).
Replace("+", "-").
Replace("/", "_").
TrimEnd("=")

# Build final signed URL
$url = "$baseUrl`?expires=$expires&token=$token"

Write-Host ""
Write-Host "Signed URL:"
Write-Host $url
Write-Host ""
Write-Host "Expires:"
Write-Host ([DateTimeOffset]::FromUnixTimeSeconds($expires).ToLocalTime())