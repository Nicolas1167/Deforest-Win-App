@echo off
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
"%CSC%" /nologo /target:winexe /platform:anycpu /optimize+ /win32icon:planet.ico /r:System.Web.Extensions.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /out:DeforestSaveManager.exe Manager.cs

