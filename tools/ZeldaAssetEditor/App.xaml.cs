using System;
using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace ZeldaAssetEditor;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        // Diagnostic self-test, only when launched with --diag
        if (Array.IndexOf(e.Args, "--diag") >= 0)
        {
            try { DiagTest.Run(); } catch (Exception ex)
            {
                File.AppendAllText(
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "diag.log"),
                    $"\nDIAG CRASH: {ex}\n");
            }
        }

        DispatcherUnhandledException += App_DispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
        base.OnStartup(e);
    }

    private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "editor_crash.log");
        File.AppendAllText(logPath, $"[{DateTime.Now}] UI Exception: {e.Exception}\n\n");
        MessageBox.Show($"Error: {e.Exception.Message}\n\nDetails logged to editor_crash.log",
            "Zelda Asset Editor - Error", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }

    private void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "editor_crash.log");
        File.AppendAllText(logPath, $"[{DateTime.Now}] Fatal: {e.ExceptionObject}\n\n");
    }
}
