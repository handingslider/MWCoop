@echo off
setlocal
cd /d "%~dp0.."
if not defined MWC_JEU if exist "D:\SteamLibrary\steamapps\common\My Summer Car\mysummercar_Data\Managed\UnityEngine.dll" set "MWC_JEU=D:\SteamLibrary\steamapps\common\My Summer Car"
if not defined MWC_JEU set "MWC_JEU=C:\Program Files (x86)\Steam\steamapps\common\My Winter Car"
set "MANAGED=%MWC_JEU%\mywintercar_Data\Managed"
set "GAME_FLAGS="
if not exist "%MANAGED%\UnityEngine.dll" (
    set "MANAGED=%MWC_JEU%\mysummercar_Data\Managed"
    set "GAME_FLAGS=-define:MSC_BUILD"
)
if not exist "%MANAGED%\UnityEngine.dll" goto :pasdejeu
rem Les deux jeux partagent les references. Une release choisit explicitement son flux.
if /i "%MWC_RELEASE_GAME%"=="msc" set "GAME_FLAGS=-define:MSC_BUILD"
if /i "%MWC_RELEASE_GAME%"=="mwc" set "GAME_FLAGS="
set "CSC="
for /f "tokens=1,2 delims=[]" %%a in ('dotnet --list-sdks') do for /f %%v in ("%%a") do if exist "%%b\%%v\Roslyn\bincore\csc.dll" set "CSC=%%b\%%v\Roslyn\bincore\csc.dll"
if not defined CSC (
    echo Install .NET SDK 8 or later.
    exit /b 1
)
dotnet "%CSC%" %GAME_FLAGS% -nologo -noconfig -nostdlib -target:library -optimize -langversion:7.3 ^
   -nowarn:1701,1702 -out:"%~1\MWCoop.dll" ^
   -r:"%MANAGED%\mscorlib.dll" -r:"%MANAGED%\System.dll" -r:"%MANAGED%\System.Core.dll" ^
   -r:"%MANAGED%\UnityEngine.dll" -r:"%MANAGED%\PlayMaker.dll" -r:"%MANAGED%\Assembly-CSharp.dll" -r:"%MANAGED%\Assembly-CSharp-firstpass.dll" ^
   @resources.rsp -recurse:src\MWCoop\*.cs || exit /b 1
echo OK %~1\MWCoop.dll
exit /b 0

:pasdejeu
echo Jeu introuvable : "%MWC_JEU%" (variable MWC_JEU)
exit /b 1
