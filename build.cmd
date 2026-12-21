@echo off
rem Compile MWCoop : build\version.dll (chargeur x64), build\MWCoop.dll (mod, .NET 3.5 / Mono d'Unity 5)
rem et build\MWCoop.exe (lanceur). Le mod se compile contre les DLL du jeu : MWC_JEU = dossier du jeu.
setlocal
cd /d "%~dp0"
if not exist build mkdir build

call "C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\VC\Auxiliary\Build\vcvars64.bat" >nul || exit /b 1

set "DXC=%WindowsSdkDir%bin\%WindowsSDKVersion%x64\dxc.exe"
if not exist "%DXC%" (
    echo Missing shader compiler "%DXC%". Install Windows SDK 26100.
    exit /b 1
)

rem Version du lanceur (launcher\version.txt, flux lanceur- depuis 1.15.0 ; dist\make-release.ps1 -Jeu lanceur l'ecrit) dans les
rem informations de version de MWCoop.exe et de version.dll (chargeur, livre dans l'exe). Le mod a la sienne (Version.cs).
set /p MWV=<launcher\version.txt
set "MWV=%MWV: =%"
for /f "tokens=1-3 delims=.-" %%a in ("%MWV%") do set "MWVN=%%a,%%b,%%c,0"
> build\mwversion.h echo #define MWV_NUM %MWVN%
>> build\mwversion.h echo #define MWV_STR "%MWV%"
rc /nologo /i build /fo build\loader.res loader\loader.rc || exit /b 1
ml64 /nologo /c /Fobuild\exports.obj loader\exports.asm || exit /b 1
cl /nologo /O2 /MT /W3 /utf-8 /D_CRT_SECURE_NO_WARNINGS /DUNICODE /D_UNICODE /Fobuild\ loader\proxy.cpp build\exports.obj build\loader.res ^
   /LD /Febuild\version.dll /link /DEF:loader\version.def user32.lib kernel32.lib advapi32.lib shell32.lib shlwapi.lib ole32.lib || exit /b 1
echo OK build\version.dll
rem Ray tracing : MWCoopRT.dll (plugin natif d'Unity, mywintercar_Data\Plugins), DXR par Direct3D 12
"%DXC%" -nologo -T cs_6_5 -E Main -Fh build\rt_shadow.h -Vn g_rtShadow rt\shadow.hlsl || exit /b 1
"%DXC%" -nologo -T cs_6_5 -E Main -Fh build\rt_lamps.h -Vn g_rtLamps rt\lamps.hlsl || exit /b 1
cl /nologo /O2 /MT /W3 /EHsc /utf-8 /D_CRT_SECURE_NO_WARNINGS /I build /Fobuild\ rt\mwcrt.cpp rt\mwcvideo.cpp rt\mwcstream.cpp /LD /Febuild\MWCoopRT.dll /link d3d11.lib d3d12.lib dxgi.lib d3dcompiler.lib mfplat.lib mfreadwrite.lib mfuuid.lib windowscodecs.lib ole32.lib oleaut32.lib propsys.lib delayimp.lib /DELAYLOAD:mfplat.dll /DELAYLOAD:mfreadwrite.dll || exit /b 1
echo OK build\MWCoopRT.dll

call run\compile-mod.cmd build || exit /b 1
rem (run\build-mod.cmd : sans le lanceur, MWC_SANSLANCEUR=1 -- ressources dans resources.rsp)
if defined MWC_SANSLANCEUR exit /b 0

rem Lanceur (MWCoop.exe, x64) : fenetre PNG (fonds et icone : launcher\make-art.ps1), mises a jour depuis GitHub
rc /nologo /i build /fo build\launcher.res launcher\launcher.rc || exit /b 1
cl /nologo /O2 /MT /W3 /EHsc /bigobj /utf-8 /DUNICODE /D_UNICODE /D_CRT_SECURE_NO_WARNINGS /Fobuild\ launcher\launcher.cpp build\launcher.res ^
   /Febuild\MWCoop.exe /link /SUBSYSTEM:WINDOWS user32.lib gdi32.lib gdiplus.lib winhttp.lib comdlg32.lib shell32.lib ole32.lib advapi32.lib shlwapi.lib ws2_32.lib winmm.lib oleaut32.lib uuid.lib delayimp.lib /DELAYLOAD:winhttp.dll /DELAYLOAD:winmm.dll launcher\webview2\WebView2LoaderStatic.lib || exit /b 1
rem (launcher\webview2 : SDK WebView2 1.0.2903.40, chargeur lie dans l'exe -- Signaler un bug dans le lanceur, signalement.inc ; aucune DLL a cote)
echo OK build\MWCoop.exe

rem Editeur de carte (editor\, .NET Framework 4.8 + WebView2) : build\editeur\ ; paquet a part (dist\make-release.ps1)
dotnet build "%~dp0editor\EditeurCarte.csproj" -c Release -nologo -v q || exit /b 1
echo OK build\editeur\EditeurCarte.exe
exit /b 0
