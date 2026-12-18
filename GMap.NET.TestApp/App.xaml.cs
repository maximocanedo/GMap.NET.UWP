using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Windows.ApplicationModel;
using Windows.ApplicationModel.Activation;
using Windows.Storage;
using Windows.UI;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Navigation;

namespace GMap.NET.TestApp
{
    sealed partial class App : Application
    {
        /// <summary>
        ///     el último error queda en LocalState\crash.txt
        ///     (Device Portal > File explorer > LocalAppData > GMap.NET.TestApp_... > LocalState)
        /// </summary>
        static string CrashFile
        {
            get
            {
                return Path.Combine(ApplicationData.Current.LocalFolder.Path, "crash.txt");
            }
        }

        /// <summary>
        ///     registro de arranque: LocalState\startup.txt. Si el archivo no existe o está vacío después de
        ///     abrir la app, se cerró antes de ejecutar código .NET (runtime / dependencias del paquete).
        /// </summary>
        public static void Trace(string step)
        {
            try
            {
                File.AppendAllText(Path.Combine(ApplicationData.Current.LocalFolder.Path, "startup.txt"),
                    DateTime.Now.ToString("HH:mm:ss.fff") + "  " + step + Environment.NewLine);
            }
            catch
            {
                // nada
            }
        }

        public App()
        {
            try
            {
                File.Delete(Path.Combine(ApplicationData.Current.LocalFolder.Path, "startup.txt"));
            }
            catch
            {
                // nada
            }

            Trace("App: constructor");
            InitializeComponent();
            Trace("App: InitializeComponent OK");
            Suspending += OnSuspending;

            UnhandledException += (s, e) =>
            {
                SaveCrash("UnhandledException", e.Exception);
                ShowError("Error no controlado", e.Exception);
                e.Handled = true; // que no se cierre: el error queda en pantalla
            };

            TaskScheduler.UnobservedTaskException += (s, e) =>
            {
                SaveCrash("UnobservedTaskException", e.Exception);
                e.SetObserved();
            };
        }

        static void SaveCrash(string where, Exception ex)
        {
            Trace("ERROR en " + where + ": " + ex.GetType().Name + ": " + ex.Message);
            string text = DateTime.Now + " - " + where + Environment.NewLine + ex;
            Debug.WriteLine(text);
            try
            {
                File.WriteAllText(CrashFile, text);
            }
            catch
            {
                // nada que hacer
            }
        }

        /// <summary>
        ///     página de error armada por código, sin depender de nada de la app ni de la librería
        /// </summary>
        static void ShowError(string title, Exception ex)
        {
            try
            {
                var text = new TextBlock
                {
                    Text = title + Environment.NewLine + Environment.NewLine + ex,
                    TextWrapping = TextWrapping.Wrap,
                    IsTextSelectionEnabled = true,
                    FontSize = 12,
                    Foreground = new SolidColorBrush(Colors.White),
                    Margin = new Thickness(12)
                };

                Window.Current.Content = new ScrollViewer
                {
                    Content = text,
                    Background = new SolidColorBrush(Color.FromArgb(255, 0x80, 0x10, 0x10))
                };
                Window.Current.Activate();
            }
            catch (Exception ex2)
            {
                Debug.WriteLine("ShowError: " + ex2);
            }
        }

        protected override void OnLaunched(LaunchActivatedEventArgs e)
        {
            Trace("App: OnLaunched");
            try
            {
                var rootFrame = Window.Current.Content as Frame;

                if (rootFrame == null)
                {
                    rootFrame = new Frame();
                    rootFrame.NavigationFailed += OnNavigationFailed;
                    Window.Current.Content = rootFrame;
                }

                if (e.PrelaunchActivated == false)
                {
                    if (rootFrame.Content == null)
                    {
                        rootFrame.Navigate(typeof(MainPage), e.Arguments);
                    }

                    Window.Current.Activate();
                    Trace("App: ventana activada");
                }
            }
            catch (Exception ex)
            {
                SaveCrash("OnLaunched", ex);
                ShowError("Error al abrir la página principal", ex);
            }
        }

        void OnNavigationFailed(object sender, NavigationFailedEventArgs e)
        {
            e.Handled = true;
            SaveCrash("NavigationFailed " + e.SourcePageType?.FullName, e.Exception);
            ShowError("No se pudo cargar " + e.SourcePageType?.FullName, e.Exception);
        }

        void OnSuspending(object sender, SuspendingEventArgs e)
        {
            var deferral = e.SuspendingOperation.GetDeferral();
            deferral.Complete();
        }
    }
}
