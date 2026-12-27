@echo off
set DOTNET_CLI_TELEMETRY_OPTOUT=1
setlocal
set msbuild="%ProgramFiles%\Microsoft Visual Studio\2022\BuildTools\MSBuild\Current\Bin\amd64\MSBuild.exe"
if not exist %msbuild% set msbuild="%ProgramFiles%\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\amd64\MSBuild.exe"
if not exist %msbuild% set msbuild=dotnet msbuild
set msbuild_flags=/p:AssemblyVersion=0.0.0.0 /p:AssemblyVersionWord=Manual /p:Configuration=Release
set op_scope=build clean test usage python-test python-build
set op=%~1
set taskkill=%SystemRoot%\System32\taskkill.exe
set result_bin=ShitFanControl.exe
set test_param=-Ec -Ec HPCM RPM0^^(2^^) RPM2^^(2^^) -Bios -Bios Backlight=Off Color=0080FF:00FF00:00FF00:FFFFFF Backlight=On -Prog -Task -Usage
pushd %~dps0
for %%p in (%op_scope%) do if "%op%"=="%%p" echo BEGIN %~n0 (%op%) & goto %op%
echo BEGIN %~n0 & goto usage
:build
call :TaskKill %result_bin%
%msbuild% /t:Clean,Build %msbuild_flags%
goto end
:clean
call :TaskKill %result_bin%
%msbuild% /t:Clean
goto end
:test
if exist Bin\%result_bin% ( Bin\%result_bin% %test_param% ) ^
else if exist %result_bin% %result_bin% %test_param%
goto end
:python-test
python -m unittest -v test_shitfan_control.py
goto end
:python-build
python -m PyInstaller --clean --onefile --name ShitFanControl shitfan_control.py
goto end
:usage
echo Usage: %~n0 ^<build^|clean^|test^|python-test^|python-build^|usage^>
goto end
:TaskKill
%taskkill% /f /im "%1"
exit /b
:end
echo END %~n0
popd
