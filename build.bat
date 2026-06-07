@echo off
echo [*] Building EniGravity (C# Edition)...

set "CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"

if not exist "%CSC%" (
    echo [!] Could not find the C# compiler at %CSC%
    echo Please make sure .NET Framework is installed.
    exit /b 1
)

echo [*] Compiling C# source...
"%CSC%" /out:enigravity.exe src\Program.cs

if %ERRORLEVEL% equ 0 (
    echo.
    echo [+] Build complete! EniGravity.exe successfully created.
    echo [*] You can now run: enigravity.exe new work
) else (
    echo.
    echo [!] Build failed.
)
