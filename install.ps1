$ErrorActionPreference = 'Stop'

$ahk = 'C:\Program Files\AutoHotkey\v2\AutoHotkey64.exe'
if (!(Test-Path $ahk)) {
    throw "AutoHotkey v2 not found at $ahk"
}

$installDir = "$env:LOCALAPPDATA\CornerVolumeUI"
$ahkDir = "$HOME\Documents\AutoHotkey"
$controllerDest = "$ahkDir\CornerVolume.ahk"
$watchDest = "$installDir\CornerWatch.ahk"

& $ahk /ErrorStdOut /Validate "$PSScriptRoot\CornerVolume.ahk" 2>&1 | Out-String
if ($LASTEXITCODE) { throw 'CornerVolume.ahk failed validation' }
& $ahk /ErrorStdOut /Validate "$PSScriptRoot\CornerWatch.ahk" 2>&1 | Out-String
if ($LASTEXITCODE) { throw 'CornerWatch.ahk failed validation' }

Push-Location $PSScriptRoot
try {
    dotnet build -c Release -v:q
    if ($LASTEXITCODE) { throw 'dotnet build failed' }
    $buildDir = (Get-ChildItem bin\Release -Recurse -Filter Corner.exe | Select-Object -First 1).DirectoryName
} finally {
    Pop-Location
}

# Stop existing watcher, controller, and renderer before overwriting binaries.
Get-CimInstance Win32_Process | Where-Object {
    ($_.Name -eq 'AutoHotkey64.exe' -and ($_.CommandLine -like '*CornerWatch.ahk*' -or $_.CommandLine -like '*CornerVolume.ahk*')) -or
    $_.Name -eq 'Corner.exe'
} | ForEach-Object {
    Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue
}
Start-Sleep -Milliseconds 500

New-Item -ItemType Directory -Force $installDir, $ahkDir | Out-Null
Copy-Item "$buildDir\*" $installDir -Recurse -Force
Copy-Item "$PSScriptRoot\CornerWatch.ahk" $watchDest -Force
Copy-Item "$PSScriptRoot\CornerVolume.ahk" $controllerDest -Force

$startupLink = Join-Path ([Environment]::GetFolderPath('Startup')) 'CornerVolume.lnk'
$shell = New-Object -ComObject WScript.Shell
$shortcut = $shell.CreateShortcut($startupLink)
$shortcut.TargetPath = $ahk
$shortcut.Arguments = "`"$watchDest`""
$shortcut.WorkingDirectory = $installDir
$shortcut.Save()

# Launch through Explorer so the background scripts do not inherit a caller's Windows Job Object.
Add-Type -TypeDefinition @"
using System;
using System.Reflection;
using System.Runtime.InteropServices;

public static class CornerExplorerLauncher
{
    [ComImport, Guid("9BA05972-F6A8-11CF-A442-00A0C90A8F39")] class ShellWindows {}
    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsDual), Guid("85CB6900-4D95-11CF-960C-0080C7F4EE85")]
    interface IShellWindows {
        int Count { get; }
        [return: MarshalAs(UnmanagedType.IDispatch)] object Item(object index);
        [return: MarshalAs(UnmanagedType.IUnknown)] object _NewEnum();
        void Register([MarshalAs(UnmanagedType.IDispatch)] object pid, int hwnd, int swClass, out int plCookie);
        void RegisterPending(int lThreadId, ref object pvarloc, ref object pvarlocRoot, int swClass, out int plCookie);
        void Revoke(int lCookie);
        void OnNavigate(int lCookie, ref object pvarLoc);
        void OnActivated(int lCookie, bool fActive);
        [return: MarshalAs(UnmanagedType.IDispatch)] object FindWindowSW(ref object pvarLoc, ref object pvarLocRoot, int swClass, out int pHWND, int swfwOptions);
    }
    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("6D5140C1-7436-11CE-8034-00AA006009FA")]
    interface IServiceProvider { void QueryService(ref Guid guidService, ref Guid riid, [MarshalAs(UnmanagedType.IUnknown)] out object ppvObject); }
    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214E2-0000-0000-C000-000000000046")]
    interface IShellBrowser { void _VtblGap1_12(); void QueryActiveShellView([MarshalAs(UnmanagedType.IUnknown)] out object ppshv); }
    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214E3-0000-0000-C000-000000000046")]
    interface IShellView { void _VtblGap1_12(); void GetItemObject(uint uItem, ref Guid riid, [MarshalAs(UnmanagedType.IUnknown)] out object ppv); }

    public static void Launch(string file, string args, string dir) {
        IShellWindows sw = (IShellWindows)new ShellWindows();
        object loc = 0, root = 0; int hwnd;
        object disp = sw.FindWindowSW(ref loc, ref root, 8, out hwnd, 1);
        IServiceProvider sp = (IServiceProvider)disp;
        Guid sid = new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837");
        Guid iidSb = new Guid("000214E2-0000-0000-C000-000000000046");
        Guid iidDisp = new Guid("00020400-0000-0000-C000-000000000046");
        object sbObj, svObj, dispView;
        sp.QueryService(ref sid, ref iidSb, out sbObj);
        ((IShellBrowser)sbObj).QueryActiveShellView(out svObj);
        ((IShellView)svObj).GetItemObject(0, ref iidDisp, out dispView);
        object app = dispView.GetType().InvokeMember("Application", BindingFlags.GetProperty, null, dispView, null);
        app.GetType().InvokeMember("ShellExecute", BindingFlags.InvokeMethod, null, app, new object[] { file, args, dir, "open", 1 });
    }
}
"@

[CornerExplorerLauncher]::Launch($ahk, "`"$watchDest`"", $installDir)
Start-Sleep -Seconds 2
Get-CimInstance Win32_Process | Where-Object {
    ($_.Name -eq 'AutoHotkey64.exe' -and ($_.CommandLine -like '*CornerWatch.ahk*' -or $_.CommandLine -like '*CornerVolume.ahk*')) -or
    $_.Name -eq 'Corner.exe'
} | Select-Object ProcessId, ParentProcessId, Name | Format-Table -AutoSize
