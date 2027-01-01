@rem Builds ZenithMode.exe with the C# compiler that comes with Windows.
@set N=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319
@cd /d "%~dp0"
@"%N%\csc.exe" /nologo /target:winexe /optimize+ /out:ZenithMode.exe /win32manifest:app.manifest /lib:"%N%\WPF" /r:PresentationFramework.dll /r:PresentationCore.dll /r:WindowsBase.dll /r:"%N%\System.Xaml.dll" /r:System.Drawing.dll /r:System.Windows.Forms.dll ZenithMode.cs
