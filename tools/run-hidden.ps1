# Runs a program on a separate, never-shown Windows desktop, so that a test run of the game shows nothing on the
# screen (no window, no focus taken), in the current directory; it is killed after TimeoutSec. The game also runs
# silent: --TF_NOAUDIO=1 opens no audio output at all (music, sound effects, mods' music), whatever its settings say.
# The run settings the caller was given (PROBE=..., TF_SHOT=...: tools/launch-names.txt) go to the program as its
# arguments --NAME=value (tools/launch-args.ps1): the game reads no environment variable.
# Usage: powershell -NoProfile -ExecutionPolicy Bypass -File tools/run-hidden.ps1 EXE [TimeoutSec] [args...]
# A plain script (no [Parameter]): the program's arguments are $args as given, --debug too (an advanced script would take it as -Debug)
param([string]$Exe, [int]$TimeoutSec = 120)
$Rest = $args

Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class HiddenDesktop {
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct STARTUPINFO { public int cb; public string lpReserved, lpDesktop, lpTitle; public int dwX, dwY, dwXSize, dwYSize,
        dwXCountChars, dwYCountChars, dwFillAttribute, dwFlags; public short wShowWindow, cbReserved2; public IntPtr lpReserved2,
        hStdInput, hStdOutput, hStdError; }
    [StructLayout(LayoutKind.Sequential)]
    struct PROCESS_INFORMATION { public IntPtr hProcess, hThread; public int dwProcessId, dwThreadId; }
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern IntPtr CreateDesktop(string name, IntPtr device, IntPtr devmode, int flags, uint access, IntPtr sa);
    [DllImport("user32.dll")] static extern bool CloseDesktop(IntPtr h);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool CreateProcess(string app, string cmd, IntPtr pa, IntPtr ta, bool inherit, uint flags, IntPtr env,
        string dir, ref STARTUPINFO si, out PROCESS_INFORMATION pi);
    [DllImport("kernel32.dll")] static extern uint WaitForSingleObject(IntPtr h, uint ms);
    [DllImport("kernel32.dll")] static extern bool TerminateProcess(IntPtr h, uint code);
    [DllImport("kernel32.dll")] static extern bool GetExitCodeProcess(IntPtr h, out uint code);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);

    public static int Run(string cmdLine, string dir, int timeoutMs) {
        IntPtr desk = CreateDesktop("TriforgeHidden", IntPtr.Zero, IntPtr.Zero, 0, 0x10000000u /* GENERIC_ALL */, IntPtr.Zero);
        if (desk == IntPtr.Zero) throw new Exception("CreateDesktop failed: " + Marshal.GetLastWin32Error());
        try {
            var si = new STARTUPINFO(); si.cb = Marshal.SizeOf(si); si.lpDesktop = "TriforgeHidden";
            PROCESS_INFORMATION pi;
            if (!CreateProcess(null, cmdLine, IntPtr.Zero, IntPtr.Zero, false, 0, IntPtr.Zero, dir, ref si, out pi))
                throw new Exception("CreateProcess failed: " + Marshal.GetLastWin32Error());
            uint code = 124;
            if (WaitForSingleObject(pi.hProcess, (uint)timeoutMs) != 0) TerminateProcess(pi.hProcess, 124);
            else GetExitCodeProcess(pi.hProcess, out code);
            CloseHandle(pi.hThread); CloseHandle(pi.hProcess);
            return (int)code;
        } finally { CloseDesktop(desk); }
    }
}
"@

. (Join-Path $PSScriptRoot 'launch-args.ps1')   # $LaunchArgs: the caller's run settings as --NAME=value
$all = @('--TF_NOAUDIO=1') + $LaunchArgs + @($Rest)
# the game plays a profile: the test copy itself (its saves, Mods and settings.json) unless one is given
# (--no-profile: none, to see the game started on its own)
if (@($Rest) -contains '--no-profile') { $all = @($all | Where-Object { $_ -ne '--no-profile' }) }
elseif ((Split-Path $Exe -Leaf) -eq 'Triforge.exe' -and -not (@($Rest) | Where-Object { $_ -in '--profile', '--debug-profile', '--mods', '--pack' })) {
    $all += @('--profile', (Get-Location).Path)
}
$path = (Resolve-Path $Exe).Path
$cmd = '"' + $path + '"' + ($(foreach ($a in $all) { ' "' + ($a -replace '"', '\"') + '"' }) -join '')
exit [HiddenDesktop]::Run($cmd, (Get-Location).Path, $TimeoutSec * 1000)
