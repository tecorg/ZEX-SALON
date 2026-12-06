$ErrorActionPreference = "Stop"

$appDir = "D:\DEVELOPER\VPNET\SALON\ZexAndroidApp"
$buildDir = "$appDir\build"
$sdk = "C:\Users\TECORG\AppData\Local\Android\Sdk"
$buildTools = "$sdk\build-tools\35.0.0"
$androidJar = "$sdk\platforms\android-35\android.jar"
$jbr = "C:\Program Files\Android\Android Studio\jbr\bin"
$javac = "$jbr\javac.exe"
$keytool = "$jbr\keytool.exe"
$aapt2 = "$buildTools\aapt2.exe"
$d8 = "$buildTools\d8.bat"
$zipalign = "$buildTools\zipalign.exe"
$apksigner = "$buildTools\apksigner.bat"

Write-Output "--- 1. Cleaning build directory ---"
Remove-Item -Recurse -Force "$buildDir\*" -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force -Path "$buildDir\compiled_res" | Out-Null
New-Item -ItemType Directory -Force -Path "$buildDir\gen" | Out-Null
New-Item -ItemType Directory -Force -Path "$buildDir\obj" | Out-Null

Write-Output "--- 2. Compiling resources with aapt2 ---"
& $aapt2 compile "$appDir\res\values\strings.xml" -o "$buildDir\compiled_res\"
& $aapt2 compile "$appDir\res\drawable\ic_launcher.png" -o "$buildDir\compiled_res\"

$flatFiles = @(Get-ChildItem "$buildDir\compiled_res\*.flat" | ForEach-Object { $_.FullName })

Write-Output "--- 3. Linking resources and generating R.java & base APK ---"
& $aapt2 link -I $androidJar `
    --manifest "$appDir\AndroidManifest.xml" `
    --java "$buildDir\gen" `
    -A "$appDir\assets" `
    -o "$buildDir\unaligned.apk" `
    $flatFiles `
    --auto-add-overlay

Write-Output "--- 4. Compiling Java sources ---"
$javaFiles = @(Get-ChildItem -Recurse "$appDir\src\*.java" | ForEach-Object { $_.FullName }) + @(Get-ChildItem -Recurse "$buildDir\gen\*.java" | ForEach-Object { $_.FullName })
& $javac -source 8 -target 8 -bootclasspath $androidJar -cp $androidJar -d "$buildDir\obj" $javaFiles

Write-Output "--- 5. Converting classes to DEX with D8 ---"
$classFiles = @(Get-ChildItem -Recurse "$buildDir\obj\*.class" | ForEach-Object { $_.FullName })
$env:JAVA_HOME = "C:\Program Files\Android\Android Studio\jbr"
& $d8 --output "$buildDir" --lib $androidJar $classFiles

Write-Output "--- 6. Adding classes.dex to APK ---"
Set-Location $buildDir
& "$jbr\jar.exe" -uf "$buildDir\unaligned.apk" classes.dex

Write-Output "--- 7. ZipAligning APK ---"
& $zipalign -f -p 4 "$buildDir\unaligned.apk" "$buildDir\aligned.apk"

Write-Output "--- 8. Creating/Checking debug keystore ---"
$keystore = "$appDir\debug.keystore"
if (-not (Test-Path $keystore)) {
    & $keytool -genkey -v -keystore $keystore -storepass android -alias androiddebugkey -keypass android -keyalg RSA -keysize 2048 -validity 10000 -dname "CN=ZEX, OU=Salon, O=ZEX, L=Cairo, S=Cairo, C=EG"
}

Write-Output "--- 9. Signing APK with apksigner ---"
$finalApk = "D:\DEVELOPER\VPNET\SALON\ZEX_SALON_OPERATOR.apk"
& $apksigner sign --ks $keystore --ks-pass pass:android --ks-key-alias androiddebugkey --key-pass pass:android --out $finalApk "$buildDir\aligned.apk"

Write-Output "--- 10. Verifying APK signature ---"
& $apksigner verify -v $finalApk

Write-Output "BUILD SUCCESSFUL! APK created at: $finalApk"
Get-Item $finalApk | Select-Object Name, Length, LastWriteTime
