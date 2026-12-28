using System;
using System.Threading;
using System.Windows;
using System.Windows.Threading;

namespace SpegniTra
{
    public static class Program
    {
        private const string MutexName = @"Local\SpegniTra.SingleInstance.Mutex";
        private const string ActivateEventName = @"Local\SpegniTra.ActivateEvent";

        [STAThread]
        public static void Main()
        {
            NativeMethods.SetAppUserModelId("SpegniTra.Desktop.App");

            bool createdNew;
            using (Mutex mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    // SpegniTra e gia aperto (magari nella tray): risveglia l'istanza esistente.
                    try
                    {
                        using (EventWaitHandle existing = EventWaitHandle.OpenExisting(ActivateEventName))
                        {
                            existing.Set();
                        }
                    }
                    catch
                    {
                        // Nessun azione ulteriore necessaria.
                    }
                    return;
                }

                using (EventWaitHandle activateEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ActivateEventName))
                {
                    Application app = new Application();
                    app.ShutdownMode = ShutdownMode.OnMainWindowClose;

                    app.DispatcherUnhandledException += delegate(object sender, DispatcherUnhandledExceptionEventArgs e)
                    {
                        try
                        {
                            ModernConfirmDialog.ShowInfo(
                                app.MainWindow,
                                "Errore imprevisto",
                                "Si è verificato un errore in SpegniTra:\n" + e.Exception.Message,
                                Theme.DangerColor,
                                Theme.IconAlert);
                        }
                        catch
                        {
                            MessageBox.Show("Errore in SpegniTra: " + e.Exception.Message, "SpegniTra", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                        e.Handled = true;
                    };

                    AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
                    {
                        Exception ex = e.ExceptionObject as Exception;
                        if (ex != null)
                        {
                            try
                            {
                                MessageBox.Show("Errore critico in SpegniTra:\n" + ex.Message, "SpegniTra", MessageBoxButton.OK, MessageBoxImage.Error);
                            }
                            catch { }
                        }
                    };

                    AppSettings settings = SettingsStore.Load();
                    MainWindow mainWindow = new MainWindow(settings);
                    app.MainWindow = mainWindow;

                    RegisteredWaitHandle waitHandle = ThreadPool.RegisterWaitForSingleObject(
                        activateEvent,
                        delegate(object state, bool timedOut)
                        {
                            try
                            {
                                mainWindow.Dispatcher.BeginInvoke(
                                    DispatcherPriority.Normal,
                                    new Action(delegate { mainWindow.RestoreFromTray(); }));
                            }
                            catch
                            {
                                // Finestra gia chiusa.
                            }
                        },
                        null,
                        -1,
                        false);

                    try
                    {
                        app.Run(mainWindow);
                    }
                    finally
                    {
                        waitHandle.Unregister(null);
                    }
                }
            }
        }
    }
}
