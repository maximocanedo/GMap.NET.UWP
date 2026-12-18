using System;
using System.Collections.Generic;
using System.Globalization;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using GMap.NET.MapProviders;
using GMap.NET.WindowsPresentation;
using Windows.Devices.Geolocation;
using Windows.Foundation;
using Windows.UI;
using Windows.UI.Core;
using Windows.UI.Popups;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Shapes;

namespace GMap.NET.TestApp
{
    public sealed partial class MainPage : Page
    {
        // puntos agregados con un toque largo
        readonly List<GMapMarker> _points = new List<GMapMarker>();

        GMapRoute _route;
        GMapPolygon _polygon;

        // GPS
        Geolocator _geolocator;
        GMapMarker _me;
        bool _centerOnNextFix;

        long _lastTileLoadMs = -1;
        bool _loadingTiles;

        public MainPage()
        {
            App.Trace("MainPage: constructor (crea el GMapControl)");
            InitializeComponent();
            App.Trace("MainPage: InitializeComponent OK");

            // OSM exige un User-Agent que identifique a la app (el de "Firefox" puede ser bloqueado)
            GMapProvider.UserAgent = "GMap.NET.TestApp/1.0 (prueba UWP / Windows 10 Mobile)";

            Map.MapProvider = GMapProviders.OpenStreetMap;
            Map.MinZoom = 2;
            Map.MaxZoom = 19;
            Map.Position = new PointLatLng(-34.6037, -58.3816); // Obelisco, Buenos Aires
            Map.Zoom = 13;
            App.Trace("MainPage: mapa configurado");

            Map.OnPositionChanged += p => UpdateStatus();
            Map.OnMapZoomChanged += UpdateStatus;
            Map.OnMapTypeChanged += p => UpdateStatus();
            Map.OnTileLoadStart += () =>
            {
                _loadingTiles = true;
                UpdateStatus();
            };
            Map.OnTileLoadComplete += ms =>
            {
                App.Trace("Mapa: teselas cargadas en " + ms + " ms");
                _loadingTiles = false;
                _lastTileLoadMs = ms;
                UpdateStatus();
            };

            // en el teléfono: mantener apretado; en la PC: clic derecho
            Map.RightTapped += Map_RightTapped;

            Unloaded += (s, e) => StopGps();
            Loaded += (s, e) =>
            {
                App.Trace("MainPage: Loaded");
                RunDiagnostics();
            };

            UpdateStatus();
        }

        #region -- estado --

        void UpdateStatus()
        {
            var p = Map.Position;
            string tiles = _loadingTiles
                ? "cargando teselas..."
                : _lastTileLoadMs >= 0 ? "teselas en " + _lastTileLoadMs + " ms" : "";

            StatusText.Text = string.Format(CultureInfo.InvariantCulture,
                "{0} · zoom {1:0.##} · {2:0.00000}, {3:0.00000}{4}{5} · {6}",
                Map.MapProvider?.Name,
                Map.Zoom,
                p.Lat,
                p.Lng,
                Map.Bearing != 0 ? " · rumbo " + Map.Bearing + "°" : "",
                GMaps.Instance.Mode == AccessMode.CacheOnly ? " · OFFLINE" : "",
                tiles);
        }

        void Info(string text)
        {
            InfoText.Text = text;
        }

        #endregion

        #region -- zoom --

        void ZoomIn_Click(object sender, RoutedEventArgs e)
        {
            Map.Zoom = Math.Floor(Map.Zoom) + 1;
        }

        void ZoomOut_Click(object sender, RoutedEventArgs e)
        {
            Map.Zoom = Math.Ceiling(Map.Zoom) - 1;
        }

        void ScaleMode_Click(object sender, RoutedEventArgs e)
        {
            if (Map.ScaleMode == ScaleModes.Integer)
            {
                Map.ScaleMode = ScaleModes.Dynamic;
                Map.Zoom = Math.Floor(Map.Zoom) + 0.5;
                ScaleModeButton.Label = "Zoom fraccional: sí";
                Info("Zoom fraccional: el pellizco ya no redondea al nivel entero.");
            }
            else
            {
                Map.ScaleMode = ScaleModes.Integer;
                Map.Zoom = Math.Round(Map.Zoom);
                ScaleModeButton.Label = "Zoom fraccional: no";
            }
        }

        void Rotate_Click(object sender, RoutedEventArgs e)
        {
            Map.Bearing = (Map.Bearing + 30) % 360;
            UpdateStatus();
        }

        #endregion

        #region -- proveedores --

        void Provider_Click(object sender, RoutedEventArgs e)
        {
            var tag = (string)((FrameworkElement)sender).Tag;
            switch (tag)
            {
                case "osm":
                    Map.MapProvider = GMapProviders.OpenStreetMap;
                    AttributionText.Text = "© OpenStreetMap contributors";
                    break;

                case "esri_street":
                    Map.MapProvider = ArcGIS_World_Street_MapProvider.Instance;
                    AttributionText.Text = "Tiles © Esri";
                    break;

                case "esri_topo":
                    Map.MapProvider = ArcGIS_World_Topo_MapProvider.Instance;
                    AttributionText.Text = "Tiles © Esri";
                    break;

                case "esri_imagery":
                    Map.MapProvider = ArcGIS_Imagery_World_2D_MapProvider.Instance;
                    AttributionText.Text = "Tiles © Esri — Source: Esri, Maxar, Earthstar Geographics";
                    break;
            }

            UpdateStatus();
        }

        #endregion

        #region -- marcadores, ruta, polígono --

        void Map_RightTapped(object sender, RightTappedRoutedEventArgs e)
        {
            var pt = e.GetPosition(Map);
            var ll = Map.FromLocalToLatLng((int)pt.X, (int)pt.Y);
            AddPoint(ll);
            e.Handled = true;
        }

        void AddPoint(PointLatLng ll)
        {
            int number = _points.Count + 1;

            var shape = new Grid { Width = 24, Height = 24 };
            shape.Children.Add(new Ellipse
            {
                Fill = new SolidColorBrush(Colors.Crimson),
                Stroke = new SolidColorBrush(Colors.White),
                StrokeThickness = 2
            });
            shape.Children.Add(new TextBlock
            {
                Text = number.ToString(),
                Foreground = new SolidColorBrush(Colors.White),
                FontSize = 11,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            });

            var marker = new GMapMarker(ll)
            {
                Shape = shape,
                Offset = new Point(-12, -12), // centrado en el punto
                ZIndex = 10,
                Tag = number
            };

            // tocar un punto muestra sus coordenadas
            shape.Tapped += (s, e) =>
            {
                Info(string.Format(CultureInfo.InvariantCulture, "Punto {0}: {1:0.000000}, {2:0.000000}",
                    number, marker.Position.Lat, marker.Position.Lng));
                e.Handled = true;
            };

            _points.Add(marker);
            Map.Markers.Add(marker);

            Info(string.Format(CultureInfo.InvariantCulture, "Punto {0} agregado ({1:0.00000}, {2:0.00000}).",
                number, ll.Lat, ll.Lng));

            if (_route != null)
            {
                DrawRoute();
            }
        }

        void Route_Click(object sender, RoutedEventArgs e)
        {
            if (_points.Count < 2)
            {
                Info("Para la ruta hacen falta al menos 2 puntos: mantené apretado el mapa para agregarlos.");
                return;
            }

            DrawRoute();
        }

        void DrawRoute()
        {
            if (_route != null)
            {
                Map.Markers.Remove(_route);
            }

            var points = _points.Select(m => m.Position).ToList();
            _route = new GMapRoute(points) { ZIndex = 1 };
            Map.Markers.Add(_route);

            double km = 0;
            for (int i = 1; i < points.Count; i++)
            {
                km += Map.MapProvider.Projection.GetDistance(points[i - 1], points[i]);
            }

            Info(string.Format(CultureInfo.InvariantCulture, "Ruta de {0} puntos: {1:0.00} km (en línea recta).",
                points.Count, km));
        }

        void Polygon_Click(object sender, RoutedEventArgs e)
        {
            if (_points.Count < 3)
            {
                Info("Para el polígono hacen falta al menos 3 puntos.");
                return;
            }

            if (_polygon != null)
            {
                Map.Markers.Remove(_polygon);
            }

            _polygon = new GMapPolygon(_points.Select(m => m.Position)) { ZIndex = 0 };
            Map.Markers.Add(_polygon);
        }

        void FitMarkers_Click(object sender, RoutedEventArgs e)
        {
            if (!Map.ZoomAndCenterMarkers())
            {
                Info("No hay puntos para encuadrar.");
            }
        }

        void Clear_Click(object sender, RoutedEventArgs e)
        {
            foreach (var m in _points)
            {
                Map.Markers.Remove(m);
            }

            _points.Clear();

            if (_route != null)
            {
                Map.Markers.Remove(_route);
                _route = null;
            }

            if (_polygon != null)
            {
                Map.Markers.Remove(_polygon);
                _polygon = null;
            }

            Info("Puntos borrados.");
        }

        #endregion

        #region -- GPS --

        async void MyLocation_Click(object sender, RoutedEventArgs e)
        {
            if (_geolocator != null)
            {
                // ya está siguiendo: otro toque vuelve a centrar
                if (_me != null)
                {
                    Map.Position = _me.Position;
                }

                return;
            }

            var access = await Geolocator.RequestAccessAsync();
            if (access != GeolocationAccessStatus.Allowed)
            {
                Info("Sin permiso de ubicación (Configuración > Privacidad > Ubicación).");
                return;
            }

            Info("Buscando la ubicación...");

            _centerOnNextFix = true;
            _geolocator = new Geolocator { DesiredAccuracy = PositionAccuracy.High, MovementThreshold = 5 };

            // este evento llega en un hilo de fondo: se mueve el marcador desde ahí a propósito,
            // para probar que GMapMarker.Position se puede cambiar desde cualquier hilo
            _geolocator.PositionChanged += Geolocator_PositionChanged;
        }

        void Geolocator_PositionChanged(Geolocator sender, PositionChangedEventArgs args)
        {
            var pos = args.Position.Coordinate.Point.Position;
            var ll = new PointLatLng(pos.Latitude, pos.Longitude);
            double accuracy = args.Position.Coordinate.Accuracy;

            if (_me != null)
            {
                _me.Position = ll; // hilo de fondo
            }

            var ignored = Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
            {
                if (_me == null)
                {
                    _me = new GMapMarker(ll)
                    {
                        Shape = new Ellipse
                        {
                            Width = 18,
                            Height = 18,
                            Fill = new SolidColorBrush(Color.FromArgb(255, 0x1E, 0x88, 0xE5)),
                            Stroke = new SolidColorBrush(Colors.White),
                            StrokeThickness = 3
                        },
                        Offset = new Point(-9, -9),
                        ZIndex = 100
                    };
                    Map.Markers.Add(_me);
                }

                if (_centerOnNextFix)
                {
                    _centerOnNextFix = false;
                    Map.Position = ll;
                    if (Map.Zoom < 16)
                    {
                        Map.Zoom = 16;
                    }
                }

                Info(string.Format(CultureInfo.InvariantCulture, "GPS: {0:0.00000}, {1:0.00000} (±{2:0} m)",
                    ll.Lat, ll.Lng, accuracy));
            });
        }

        void StopGps()
        {
            if (_geolocator != null)
            {
                _geolocator.PositionChanged -= Geolocator_PositionChanged;
                _geolocator = null;
            }
        }

        #endregion

        #region -- diagnóstico --

        void Diagnostics_Click(object sender, RoutedEventArgs e)
        {
            RunDiagnostics();
        }

        /// <summary>
        ///     descarga una tesela de OSM por dos caminos y muestra qué pasó:
        ///     1) HttpClient directo (red / servidor), 2) GMaps.GetImageFrom (caché + proveedor + proxy de imagen)
        /// </summary>
        async void RunDiagnostics()
        {
            Info("Diagnóstico: probando la descarga de una tesela...");

            var provider = GMapProviders.OpenStreetMap;
            const int zoom = 13;
            var tile = provider.Projection.FromPixelToTileXY(provider.Projection.FromLatLngToPixel(Map.Position, zoom));
            string url = "https://tile.openstreetmap.org/" + zoom + "/" + tile.X + "/" + tile.Y + ".png";

            var sb = new StringBuilder();

            // 1) HttpClient directo
            try
            {
                using (var client = new HttpClient { Timeout = TimeSpan.FromSeconds(20) })
                {
                    client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", GMapProvider.UserAgent);
                    var sw = Stopwatch.StartNew();
                    var response = await client.GetAsync(url);
                    var bytes = await response.Content.ReadAsByteArrayAsync();
                    sb.AppendFormat("1) HTTP directo: {0} {1}, {2} bytes, {3}, {4} ms",
                        (int)response.StatusCode, response.ReasonPhrase, bytes.Length,
                        response.Content.Headers.ContentType, sw.ElapsedMilliseconds);
                }
            }
            catch (Exception ex)
            {
                sb.Append("1) HTTP directo: " + ex.GetType().Name + ": " + ex.Message +
                          (ex.InnerException != null ? " / " + ex.InnerException.Message : ""));
            }

            sb.AppendLine();

            // 2) camino de la librería (en un hilo de fondo, como los cargadores del mapa)
            string libResult = await Task.Run(() =>
            {
                try
                {
                    var sw = Stopwatch.StartNew();
                    Exception error;
                    var img = GMaps.Instance.GetImageFrom(provider, tile, zoom, out error);
                    if (img != null)
                    {
                        return string.Format("2) GMap: OK, {0} ({1} bytes), {2} ms",
                            img.GetType().Name, img.Data != null ? img.Data.Length : 0, sw.ElapsedMilliseconds);
                    }

                    return "2) GMap: sin imagen, " + sw.ElapsedMilliseconds + " ms" +
                           (error != null ? " — " + error.GetType().Name + ": " + error.Message : "");
                }
                catch (Exception ex)
                {
                    return "2) GMap: " + ex.GetType().Name + ": " + ex.Message;
                }
            });

            sb.Append(libResult);
            sb.AppendLine();
            sb.Append("Caché: " + Map.CacheLocation);

            Info(sb.ToString());
            Debug.WriteLine("DIAGNÓSTICO\n" + sb);
            App.Trace("Diagnóstico: " + sb.ToString().Replace(Environment.NewLine, " | "));
        }

        #endregion

        #region -- caché / offline --

        void Grid_Click(object sender, RoutedEventArgs e)
        {
            Map.ShowTileGridLines = !Map.ShowTileGridLines;
            GridButton.Label = "Grilla de teselas: " + (Map.ShowTileGridLines ? "sí" : "no");
        }

        void Offline_Click(object sender, RoutedEventArgs e)
        {
            bool offline = GMaps.Instance.Mode != AccessMode.CacheOnly;
            GMaps.Instance.Mode = offline ? AccessMode.CacheOnly : AccessMode.ServerAndCache;
            OfflineButton.Label = "Sólo caché (offline): " + (offline ? "sí" : "no");

            Info(offline
                ? "Modo offline: sólo se ven las teselas que ya están en el caché."
                : "Modo normal: servidor + caché.");

            Map.ReloadMap();
            UpdateStatus();
        }

        void Reload_Click(object sender, RoutedEventArgs e)
        {
            Map.ReloadMap();
        }

        async void Prefetch_Click(object sender, RoutedEventArgs e)
        {
            var area = Map.ViewArea;
            int zoom = (int)Math.Floor(Map.Zoom) + 1;

            if (area.IsEmpty || zoom > Map.MaxZoom)
            {
                Info("No hay zona para descargar.");
                return;
            }

            // los servidores públicos (sobre todo OSM) prohíben la descarga masiva: límite chico
            int count = Map.MapProvider.Projection.GetAreaTileList(area, zoom, 0).Count;
            if (count > 150)
            {
                await new MessageDialog(count + " teselas es demasiado para una prueba. Acercá el mapa.").ShowAsync();
                return;
            }

            var prefetcher = new TilePrefetcher { ShowCompleteMessage = true };
            int ok = await prefetcher.StartAsync(area, zoom, Map.MapProvider, 100);

            Info(ok + " de " + count + " teselas guardadas en el caché (zoom " + zoom + ").");
        }

        #endregion
    }
}
