using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using GMap.NET.Internals;
using GMap.NET.MapProviders;
using Windows.Foundation;
using Windows.Storage;
using Windows.Storage.Pickers;
using Windows.UI;
using Windows.UI.Core;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Shapes;

namespace GMap.NET.WindowsPresentation
{
    public enum HelperLineOptions
    {
        DontShow = 0,
        ShowAlways = 1,
        ShowOnModifierKey = 2
    }

    public enum ScaleModes
    {
        /// <summary>
        ///     only integer zoom levels, fractional values are floored
        /// </summary>
        Integer,

        /// <summary>
        ///     fractional zoom: tiles of the lower level scaled up
        /// </summary>
        ScaleUp,

        /// <summary>
        ///     fractional zoom: tiles of the upper level scaled down
        /// </summary>
        ScaleDown,

        /// <summary>
        ///     fractional zoom: up or down depending on the fraction
        /// </summary>
        Dynamic
    }

    public delegate void SelectionChange(RectLatLng selection, bool zoomToFit);

    /// <summary>
    ///     GMap.NET map control for UWP (Windows 10 / Windows 10 Mobile).
    ///     Built only from code, no Generic.xaml needed:
    ///     <code>
    ///         root Grid (background, pinch preview transform)
    ///           ├ tile layer Canvas   (translate RenderOffset → fractional scale → bearing)
    ///           └ overlay Canvas      (markers, routes, polygons; not scaled nor rotated)
    ///     </code>
    ///     All public members must be used from the UI thread, except GMapMarker.Position,
    ///     which can be set from any thread.
    /// </summary>
    public class GMapControl : UserControl, Interface, IDisposable
    {
        #region -- dependency properties --

        public static readonly DependencyProperty MapProviderProperty = DependencyProperty.Register(
            "MapProvider",
            typeof(GMapProvider),
            typeof(GMapControl),
            new PropertyMetadata(EmptyProvider.Instance, OnMapProviderPropertyChanged));

        public static readonly DependencyProperty PositionProperty = DependencyProperty.Register(
            "Position",
            typeof(PointLatLng),
            typeof(GMapControl),
            new PropertyMetadata(default(PointLatLng), OnPositionPropertyChanged));

        /// <summary>
        ///     same as Position, kept for compatibility
        /// </summary>
        public static readonly DependencyProperty CenterPositionProperty = DependencyProperty.Register(
            "CenterPosition",
            typeof(PointLatLng),
            typeof(GMapControl),
            new PropertyMetadata(default(PointLatLng), OnCenterPositionPropertyChanged));

        /// <summary>
        ///     Position as a Point (X = Lat, Y = Lng), handy for bindings
        /// </summary>
        public static readonly DependencyProperty MapPointProperty = DependencyProperty.Register(
            "MapPoint",
            typeof(Point),
            typeof(GMapControl),
            new PropertyMetadata(default(Point), OnMapPointPropertyChanged));

        public static readonly DependencyProperty ZoomProperty = DependencyProperty.Register(
            "Zoom",
            typeof(double),
            typeof(GMapControl),
            new PropertyMetadata(2.0, OnZoomPropertyChanged));

        public static readonly DependencyProperty MultiTouchEnabledProperty = DependencyProperty.Register(
            "MultiTouchEnabled",
            typeof(bool),
            typeof(GMapControl),
            new PropertyMetadata(true, OnInputPropertyChanged));

        public GMapProvider MapProvider
        {
            get
            {
                return (GMapProvider)GetValue(MapProviderProperty);
            }
            set
            {
                SetValue(MapProviderProperty, value);
            }
        }

        /// <summary>
        ///     center of the map
        /// </summary>
        public PointLatLng Position
        {
            get
            {
                return (PointLatLng)GetValue(PositionProperty);
            }
            set
            {
                SetValue(PositionProperty, value);
            }
        }

        public PointLatLng CenterPosition
        {
            get
            {
                return (PointLatLng)GetValue(CenterPositionProperty);
            }
            set
            {
                SetValue(CenterPositionProperty, value);
            }
        }

        public Point MapPoint
        {
            get
            {
                return (Point)GetValue(MapPointProperty);
            }
            set
            {
                SetValue(MapPointProperty, value);
            }
        }

        /// <summary>
        ///     zoom level; fractional values are used only when ScaleMode is not Integer
        /// </summary>
        public double Zoom
        {
            get
            {
                return (double)GetValue(ZoomProperty);
            }
            set
            {
                SetValue(ZoomProperty, value);
            }
        }

        /// <summary>
        ///     pinch to zoom (default: true)
        /// </summary>
        public bool MultiTouchEnabled
        {
            get
            {
                return (bool)GetValue(MultiTouchEnabledProperty);
            }
            set
            {
                SetValue(MultiTouchEnabledProperty, value);
            }
        }

        static void OnMapProviderPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((GMapControl)d).ApplyProvider(e.NewValue as GMapProvider);
        }

        static void OnPositionPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((GMapControl)d).ApplyPosition((PointLatLng)e.NewValue);
        }

        static void OnCenterPositionPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var map = (GMapControl)d;
            var p = (PointLatLng)e.NewValue;
            if (map.Position != p)
            {
                map.Position = p;
            }
        }

        static void OnMapPointPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var map = (GMapControl)d;
            var p = (Point)e.NewValue;
            var ll = new PointLatLng(p.X, p.Y);
            if (map.Position != ll)
            {
                map.Position = ll;
            }
        }

        static void OnZoomPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((GMapControl)d).ApplyZoom((double)e.NewValue);
        }

        static void OnInputPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((GMapControl)d).UpdateManipulationMode();
        }

        #endregion

        #region -- fields --

        readonly Core _core = new Core();

        readonly Grid _root = new Grid();
        readonly Canvas _tileLayer = new Canvas();
        readonly Canvas _overlayLayer = new Canvas();

        readonly TranslateTransform _tileTranslate = new TranslateTransform();
        readonly ScaleTransform _tileScale = new ScaleTransform();
        readonly RotateTransform _tileRotate = new RotateTransform();
        readonly TranslateTransform _overlayTranslate = new TranslateTransform();
        readonly CompositeTransform _gestureTransform = new CompositeTransform();
        readonly RectangleGeometry _clip = new RectangleGeometry();

        readonly Dictionary<GPoint, TileVisual> _tileVisuals = new Dictionary<GPoint, TileVisual>(new GPointComparer());
        readonly List<TileFrameItem> _frame = new List<TileFrameItem>();
        readonly HashSet<GPoint> _aliveTiles = new HashSet<GPoint>(new GPointComparer());
        readonly List<GPoint> _deadTiles = new List<GPoint>();

        readonly HashSet<GMapMarker> _attachedMarkers = new HashSet<GMapMarker>();
        readonly Dictionary<GMapMarker, UIElement> _markerElements = new Dictionary<GMapMarker, UIElement>();

        // routes/polygons: where the path's (0,0) is, relative to the first point (see RegenerateShape)
        readonly Dictionary<GMapMarker, Point> _shapeOrigins = new Dictionary<GMapMarker, Point>();

        BackgroundWorker _invalidator;

        // fractional zoom scale
        double _scaleX = 1;
        double _scaleY = 1;

        int _redrawPending;
        bool _disposed;
        bool _zoomPendingAfterDrag;

        // gesture state
        Point _manipulationOrigin;
        Point _pinchCenter;
        double _pinchScale = 1;

        ScaleModes _scaleMode = ScaleModes.Integer;
        bool _showTileGridLines;
        RectLatLng _selectedArea;

        #endregion

        public GMapControl()
        {
            GMapImageProxy.Enable();

            var tileTransform = new TransformGroup();
            tileTransform.Children.Add(_tileTranslate);
            tileTransform.Children.Add(_tileScale);
            tileTransform.Children.Add(_tileRotate);

            _tileLayer.RenderTransform = tileTransform;
            _tileLayer.IsHitTestVisible = false;

            _overlayLayer.RenderTransform = _overlayTranslate;

            // a background is needed for hit testing (manipulations)
            _root.Background = new SolidColorBrush(Color.FromArgb(255, 0xE5, 0xE3, 0xDF));
            _root.RenderTransform = _gestureTransform;
            _root.Children.Add(_tileLayer);
            _root.Children.Add(_overlayLayer);

            HorizontalContentAlignment = HorizontalAlignment.Stretch;
            VerticalContentAlignment = VerticalAlignment.Stretch;
            Content = _root;
            Clip = _clip;
            UseLayoutRounding = true;

            Markers = new ObservableCollection<GMapMarker>();
            Markers.CollectionChanged += OnMarkersCollectionChanged;

            if (Windows.ApplicationModel.DesignMode.DesignModeEnabled)
            {
                return;
            }

            _core.SystemType = "WindowsUniversal";
            _core.RenderMode = RenderMode.WPF;
            _core.MinZoom = 1;
            _core.MaxZoom = 19;
            _core.Zoom = 2;
            _core.LevelsKeepInMemory = 3;
            _core.MouseWheelZoomType = MouseWheelZoomType.MousePositionWithoutCenter;

            _core.OnCurrentPositionChanged += CoreOnCurrentPositionChanged;
            _core.OnMapZoomChanged += CoreOnMapZoomChanged;
            _core.OnMapDrag += CoreOnMapDrag;
            _core.OnMapTypeChanged += CoreOnMapTypeChanged;
            _core.OnTileLoadStart += CoreOnTileLoadStart;
            _core.OnTileLoadComplete += CoreOnTileLoadComplete;
            _core.OnEmptyTileError += CoreOnEmptyTileError;

            Loaded += OnLoaded;
            SizeChanged += OnSizeChanged;

            ManipulationStarting += OnManipulationStarting;
            ManipulationStarted += OnManipulationStarted;
            ManipulationDelta += OnManipulationDelta;
            ManipulationCompleted += OnManipulationCompleted;
            PointerWheelChanged += OnPointerWheelChanged;
            DoubleTapped += OnDoubleTapped;

            UpdateManipulationMode();

            GMaps.Instance.SQLitePing();
        }

        #region -- properties --

        /// <summary>
        ///     markers, routes and polygons shown on the map
        /// </summary>
        public ObservableCollection<GMapMarker> Markers { get; private set; }

        public GMaps Manager
        {
            get
            {
                return GMaps.Instance;
            }
        }

        /// <summary>
        ///     color shown where there are no tiles
        /// </summary>
        public Brush EmptyMapBackground
        {
            get
            {
                return _root.Background;
            }
            set
            {
                _root.Background = value ?? new SolidColorBrush(Colors.Transparent);
            }
        }

        public int MaxZoom
        {
            get
            {
                return _core.MaxZoom;
            }
            set
            {
                _core.MaxZoom = value;
                if (Zoom > value)
                {
                    Zoom = value;
                }
            }
        }

        public int MinZoom
        {
            get
            {
                return _core.MinZoom;
            }
            set
            {
                _core.MinZoom = value;
                if (Zoom < value)
                {
                    Zoom = value;
                }
            }
        }

        public ScaleModes ScaleMode
        {
            get
            {
                return _scaleMode;
            }
            set
            {
                _scaleMode = value;
                ApplyZoom(Zoom);
            }
        }

        public MouseWheelZoomType MouseWheelZoomType
        {
            get
            {
                return _core.MouseWheelZoomType;
            }
            set
            {
                _core.MouseWheelZoomType = value;
            }
        }

        public bool MouseWheelZoomEnabled
        {
            get
            {
                return _core.MouseWheelZoomEnabled;
            }
            set
            {
                _core.MouseWheelZoomEnabled = value;
            }
        }

        /// <summary>
        ///     double tap zooms in one level
        /// </summary>
        public bool DoubleTapZoomEnabled { get; set; } = true;

        public bool CanDragMap
        {
            get
            {
                return _core.CanDragMap;
            }
            set
            {
                _core.CanDragMap = value;
                UpdateManipulationMode();
            }
        }

        /// <summary>
        ///     draws tile borders and numbers, for debugging
        /// </summary>
        public bool ShowTileGridLines
        {
            get
            {
                return _showTileGridLines;
            }
            set
            {
                _showTileGridLines = value;
                InvalidateVisual();
            }
        }

        /// <summary>
        ///     shows tiles of lower zoom levels (scaled) while the real ones are loading
        /// </summary>
        public bool FillEmptyTiles
        {
            get
            {
                return _core.FillEmptyTiles;
            }
            set
            {
                _core.FillEmptyTiles = value;
                InvalidateVisual();
            }
        }

        public int RetryLoadTile
        {
            get
            {
                return _core.RetryLoadTile;
            }
            set
            {
                _core.RetryLoadTile = value;
            }
        }

        /// <summary>
        ///     zoom levels kept in memory around the current one (lower = less RAM, important on phones)
        /// </summary>
        public int LevelsKeepInMemory
        {
            get
            {
                return _core.LevelsKeepInMemory;
            }
            set
            {
                _core.LevelsKeepInMemory = value;
            }
        }

        public RectLatLng SelectedArea
        {
            get
            {
                return _selectedArea;
            }
            set
            {
                _selectedArea = value;
                OnSelectionChange?.Invoke(value, false);
            }
        }

        public RectLatLng? BoundsOfMap = null;

        /// <summary>
        ///     map rotation in degrees
        /// </summary>
        public float Bearing
        {
            get
            {
                return _core.Bearing;
            }
            set
            {
                if (_core.Bearing == value)
                {
                    return;
                }

                bool wasRotated = _core.IsRotated;
                _core.Bearing = value;
                _core.IsRotated = value % 360 != 0;

                if (wasRotated != _core.IsRotated)
                {
                    // a rotated map needs more tiles around (the diagonal)
                    _core.OnMapSizeChanged(_core.Width, _core.Height);
                }

                if (_core.IsStarted)
                {
                    ForceUpdateOverlays();
                    InvalidateVisual();
                }
            }
        }

        public bool IsRotated
        {
            get
            {
                return _core.IsRotated;
            }
        }

        public bool IsDragging { get; private set; }

        public RectLatLng ViewArea
        {
            get
            {
                if (!_core.IsStarted || _core.Provider.Projection == null)
                {
                    return RectLatLng.Empty;
                }

                if (!IsRotated && _scaleX == 1 && _scaleY == 1)
                {
                    return _core.ViewArea;
                }

                // bounding box of the 4 corners
                int w = _core.Width, h = _core.Height;
                var corners = new[]
                {
                    FromLocalToLatLng(0, 0), FromLocalToLatLng(w, 0), FromLocalToLatLng(0, h),
                    FromLocalToLatLng(w, h)
                };

                double minLat = double.MaxValue, maxLat = double.MinValue;
                double minLng = double.MaxValue, maxLng = double.MinValue;
                foreach (var c in corners)
                {
                    minLat = Math.Min(minLat, c.Lat);
                    maxLat = Math.Max(maxLat, c.Lat);
                    minLng = Math.Min(minLng, c.Lng);
                    maxLng = Math.Max(maxLng, c.Lng);
                }

                return RectLatLng.FromLTRB(minLng, maxLat, maxLng, minLat);
            }
        }

        public RenderMode RenderMode
        {
            get
            {
                return RenderMode.WPF;
            }
        }

        public GPoint PositionPixel
        {
            get
            {
                return _core.PositionPixel;
            }
        }

        /// <summary>
        ///     folder of the tile cache (default: the app LocalFolder\GMap.NET)
        /// </summary>
        public string CacheLocation
        {
            get
            {
                return CacheLocator.Location;
            }
            set
            {
                CacheLocator.Location = value;
            }
        }

        #endregion

        #region -- events --

        public event SelectionChange OnSelectionChange;
        public event PositionChanged OnPositionChanged;
        public event TileLoadComplete OnTileLoadComplete;
        public event TileLoadStart OnTileLoadStart;
        public event MapDrag OnMapDrag;
        public event MapZoomChanged OnMapZoomChanged;
        public event MapTypeChanged OnMapTypeChanged;
        public event EmptyTileError OnEmptyTileError;

        void CoreOnCurrentPositionChanged(PointLatLng point)
        {
            // keeps the dependency property in sync while dragging
            if (Position != point)
            {
                Position = point;
            }

            OnPositionChanged?.Invoke(point);
        }

        void CoreOnMapZoomChanged()
        {
            ForceUpdateOverlays();
            InvalidateVisual();
            OnMapZoomChanged?.Invoke();
        }

        void CoreOnMapDrag()
        {
            OnMapDrag?.Invoke();
        }

        void CoreOnMapTypeChanged(GMapProvider type)
        {
            OnMapTypeChanged?.Invoke(type);
        }

        void CoreOnTileLoadStart()
        {
            RunOnUiThread(() => OnTileLoadStart?.Invoke());
        }

        void CoreOnTileLoadComplete(long elapsedMilliseconds)
        {
            // raised on a loader thread
            InvalidateVisual();
            RunOnUiThread(() => OnTileLoadComplete?.Invoke(elapsedMilliseconds));
        }

        void CoreOnEmptyTileError(int zoom, GPoint pos)
        {
            RunOnUiThread(() => OnEmptyTileError?.Invoke(zoom, pos));
        }

        void RunOnUiThread(Action action)
        {
            if (_disposed)
            {
                return;
            }

            if (Dispatcher.HasThreadAccess)
            {
                action();
            }
            else
            {
                var ignored = Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
                {
                    if (!_disposed)
                    {
                        action();
                    }
                });
            }
        }

        #endregion

        #region -- lifecycle --

        void OnLoaded(object sender, RoutedEventArgs e)
        {
            if (_disposed || _core.IsStarted)
            {
                return;
            }

            UpdateClip();

            if (ActualWidth > 0 && ActualHeight > 0)
            {
                _core.OnMapSizeChanged((int)ActualWidth, (int)ActualHeight);
            }

            _invalidator = _core.OnMapOpen();
            _invalidator.ProgressChanged += InvalidatorEngage;

            // again now that the core is started: computes the tiles around and starts loading them
            _core.OnMapSizeChanged(_core.Width, _core.Height);

            ForceUpdateOverlays();
            InvalidateVisual();
        }

        void OnSizeChanged(object sender, SizeChangedEventArgs e)
        {
            UpdateClip();

            _core.OnMapSizeChanged((int)e.NewSize.Width, (int)e.NewSize.Height);

            if (_core.IsStarted)
            {
                ForceUpdateOverlays();
                InvalidateVisual();
            }
        }

        void UpdateClip()
        {
            _clip.Rect = new Rect(0, 0, Math.Max(0, ActualWidth), Math.Max(0, ActualHeight));
        }

        void InvalidatorEngage(object sender, ProgressChangedEventArgs e)
        {
            InvalidateVisual();
        }

        /// <summary>
        ///     stops the map: loader threads, invalidator and tile memory. Call it when the page is
        ///     left for good (the control can't be restarted after this).
        /// </summary>
        public virtual void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;

            Loaded -= OnLoaded;
            SizeChanged -= OnSizeChanged;

            _core.OnCurrentPositionChanged -= CoreOnCurrentPositionChanged;
            _core.OnMapZoomChanged -= CoreOnMapZoomChanged;
            _core.OnMapDrag -= CoreOnMapDrag;
            _core.OnMapTypeChanged -= CoreOnMapTypeChanged;
            _core.OnTileLoadStart -= CoreOnTileLoadStart;
            _core.OnTileLoadComplete -= CoreOnTileLoadComplete;
            _core.OnEmptyTileError -= CoreOnEmptyTileError;

            if (_invalidator != null)
            {
                _invalidator.ProgressChanged -= InvalidatorEngage;
                _invalidator = null;
            }

            if (_core.IsStarted)
            {
                _core.OnMapClose();
            }

            foreach (var v in _tileVisuals.Values)
            {
                v.Release();
            }

            _tileVisuals.Clear();
            _tileLayer.Children.Clear();

            foreach (var m in new List<GMapMarker>(_attachedMarkers))
            {
                DetachMarker(m);
            }
        }

        #endregion

        #region -- coordinates --

        // core coordinates: what the Core works with (no fractional scale, no rotation)
        // screen coordinates: control pixels

        double CenterX
        {
            get
            {
                // the Core centers the map at Width / 2 with integer math
                return _core.Width / 2;
            }
        }

        double CenterY
        {
            get
            {
                return _core.Height / 2;
            }
        }

        Point CoreToScreen(double x, double y)
        {
            double cx = CenterX, cy = CenterY;

            x = cx + (x - cx) * _scaleX;
            y = cy + (y - cy) * _scaleY;

            if (_core.IsRotated)
            {
                // same as RotateTransform.Angle = -Bearing (positive angle = clockwise on screen)
                double a = -_core.Bearing * Math.PI / 180.0;
                double cos = Math.Cos(a), sin = Math.Sin(a);
                double dx = x - cx, dy = y - cy;
                x = cx + dx * cos - dy * sin;
                y = cy + dx * sin + dy * cos;
            }

            return new Point(x, y);
        }

        Point ScreenToCore(double x, double y)
        {
            double cx = CenterX, cy = CenterY;

            if (_core.IsRotated)
            {
                double a = _core.Bearing * Math.PI / 180.0;
                double cos = Math.Cos(a), sin = Math.Sin(a);
                double dx = x - cx, dy = y - cy;
                x = cx + dx * cos - dy * sin;
                y = cy + dx * sin + dy * cos;
            }

            x = cx + (x - cx) / _scaleX;
            y = cy + (y - cy) / _scaleY;

            return new Point(x, y);
        }

        static GPoint ToGPoint(Point p)
        {
            return new GPoint((long)Math.Round(p.X), (long)Math.Round(p.Y));
        }

        /// <summary>
        ///     lat/lng of a point of the control
        /// </summary>
        public PointLatLng FromLocalToLatLng(int x, int y)
        {
            var c = ScreenToCore(x, y);
            return _core.FromLocalToLatLng((long)Math.Round(c.X), (long)Math.Round(c.Y));
        }

        /// <summary>
        ///     point of the control of a lat/lng
        /// </summary>
        public GPoint FromLatLngToLocal(PointLatLng point)
        {
            var c = _core.FromLatLngToLocal(point);
            return ToGPoint(CoreToScreen(c.X, c.Y));
        }

        /// <summary>
        ///     position inside the overlay canvas (which is translated by the drag offset)
        /// </summary>
        internal Point GetOverlayPoint(PointLatLng point)
        {
            var c = _core.FromLatLngToLocal(point);
            c.OffsetNegative(_core.RenderOffset);
            return CoreToScreen(c.X, c.Y);
        }

        #endregion

        #region -- zoom & position --

        void ApplyZoom(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                Zoom = MinZoom;
                return;
            }

            double clamped = Math.Max(MinZoom, Math.Min(MaxZoom, value));
            if (clamped != value)
            {
                // runs this method again with the valid value
                Zoom = clamped;
                return;
            }

            if (_core.IsDragging)
            {
                // the Core ignores zoom changes while dragging
                _zoomPendingAfterDrag = true;
                return;
            }

            double remainder = value % 1;
            double scale = 1;
            int zoom;

            if (_scaleMode != ScaleModes.Integer && remainder != 0)
            {
                bool scaleDown = _scaleMode == ScaleModes.ScaleDown ||
                                 _scaleMode == ScaleModes.Dynamic && remainder > 0.25;
                if (scaleDown)
                {
                    remainder -= 1;
                    zoom = (int)Math.Ceiling(value);
                }
                else
                {
                    zoom = (int)Math.Floor(value);
                }

                scale = Math.Pow(2, remainder);
            }
            else
            {
                zoom = (int)Math.Floor(value);
            }

            bool scaleChanged = scale != _scaleX;

            _scaleX = _scaleY = scale;
            _core.ScaleX = _core.ScaleY = 1 / scale;

            if (_core.Zoom != zoom)
            {
                // when started this recenters, updates bounds and raises OnMapZoomChanged
                _core.Zoom = zoom;
            }
            else if (scaleChanged && _core.IsStarted)
            {
                // scaled down → more tiles needed around
                _core.OnMapSizeChanged(_core.Width, _core.Height);
            }

            if (_core.IsStarted)
            {
                ForceUpdateOverlays();
                InvalidateVisual();
            }
        }

        void ApplyPosition(PointLatLng p)
        {
            if (CenterPosition != p)
            {
                CenterPosition = p;
            }

            if (MapPoint.X != p.Lat || MapPoint.Y != p.Lng)
            {
                MapPoint = new Point(p.Lat, p.Lng);
            }

            if (_core.Position == p)
            {
                return;
            }

            _core.Position = p;

            if (_core.IsStarted && !_core.IsDragging)
            {
                ForceUpdateOverlays();
                InvalidateVisual();
            }
        }

        void ApplyProvider(GMapProvider provider)
        {
            if (provider == null)
            {
                provider = EmptyProvider.Instance;
            }

            var viewArea = _core.IsStarted ? ViewArea : RectLatLng.Empty;

            _core.Provider = provider;

            if (!_core.IsStarted)
            {
                return;
            }

            if (_core.ZoomToArea && viewArea != RectLatLng.Empty && viewArea != ViewArea)
            {
                int bestZoom = _core.GetMaxZoomToFitRect(viewArea);
                if (bestZoom > 0 && (int)Zoom != bestZoom)
                {
                    Zoom = bestZoom;
                }
            }

            ForceUpdateOverlays();
            InvalidateVisual();
        }

        /// <summary>
        ///     zooms keeping the given point of the control on the same place (wheel, pinch, double tap)
        /// </summary>
        public void ZoomAt(double zoom, Point screenPoint)
        {
            zoom = Math.Max(MinZoom, Math.Min(MaxZoom, zoom));
            if (zoom == Zoom)
            {
                return;
            }

            var type = MouseWheelZoomType;
            if (type == MouseWheelZoomType.ViewCenter || !_core.IsStarted || _core.Width <= 0)
            {
                Zoom = zoom;
                return;
            }

            var anchor = FromLocalToLatLng((int)screenPoint.X, (int)screenPoint.Y);

            Zoom = zoom;

            if (type == MouseWheelZoomType.MousePositionAndCenter)
            {
                Position = anchor;
                return;
            }

            // move the map so the anchor goes back under the finger/mouse
            var q = FromLatLngToLocal(anchor);
            int x = (int)Math.Round(CenterX + (q.X - screenPoint.X));
            int y = (int)Math.Round(CenterY + (q.Y - screenPoint.Y));
            Position = FromLocalToLatLng(x, y);
        }

        public bool SetZoomToFitRect(RectLatLng rect)
        {
            int maxZoom = _core.GetMaxZoomToFitRect(rect);
            if (maxZoom > 0)
            {
                Position = new PointLatLng(rect.Lat - rect.HeightLat / 2, rect.Lng + rect.WidthLng / 2);

                if (maxZoom > MaxZoom)
                {
                    maxZoom = MaxZoom;
                }

                if ((int)Zoom != maxZoom)
                {
                    Zoom = maxZoom;
                }

                return true;
            }

            return false;
        }

        /// <summary>
        ///     rectangle with all the markers (and the points of routes/polygons), null if there are none
        /// </summary>
        public RectLatLng? GetRectOfAllMarkers()
        {
            double left = double.MaxValue, top = double.MinValue;
            double right = double.MinValue, bottom = double.MaxValue;
            bool any = false;

            foreach (var m in Markers)
            {
                if (m == null)
                {
                    continue;
                }

                var shape = m as IShapable;
                var points = shape != null && shape.Points != null && shape.Points.Count > 0
                    ? shape.Points
                    : new List<PointLatLng> { m.Position };

                foreach (var p in points)
                {
                    any = true;
                    left = Math.Min(left, p.Lng);
                    right = Math.Max(right, p.Lng);
                    top = Math.Max(top, p.Lat);
                    bottom = Math.Min(bottom, p.Lat);
                }
            }

            if (!any)
            {
                return null;
            }

            return RectLatLng.FromLTRB(left, top, right, bottom);
        }

        public bool ZoomAndCenterMarkers()
        {
            var rect = GetRectOfAllMarkers();
            return rect.HasValue && SetZoomToFitRect(rect.Value);
        }

        public void ReloadMap()
        {
            if (_core.IsStarted)
            {
                _core.ReloadMap();
                InvalidateVisual();
            }
        }

        #endregion

        #region -- input --

        void UpdateManipulationMode()
        {
            var mode = ManipulationModes.None;

            if (CanDragMap)
            {
                mode |= ManipulationModes.TranslateX | ManipulationModes.TranslateY |
                        ManipulationModes.TranslateInertia;
            }

            if (MultiTouchEnabled)
            {
                mode |= ManipulationModes.Scale;
            }

            ManipulationMode = mode;
        }

        void OnManipulationStarting(object sender, ManipulationStartingRoutedEventArgs e)
        {
            // positions relative to the control, which is never transformed
            e.Container = this;
        }

        void OnManipulationStarted(object sender, ManipulationStartedRoutedEventArgs e)
        {
            if (_disposed || !_core.IsStarted)
            {
                return;
            }

            _manipulationOrigin = e.Position;
            _pinchCenter = e.Position;
            _pinchScale = 1;

            if (CanDragMap)
            {
                var p = ToGPoint(ScreenToCore(e.Position.X, e.Position.Y));
                _core.MouseDown = p;
                _core.BeginDrag(p);
                IsDragging = true;
            }

            e.Handled = true;
        }

        void OnManipulationDelta(object sender, ManipulationDeltaRoutedEventArgs e)
        {
            if (_disposed || !_core.IsStarted)
            {
                return;
            }

            if (IsDragging)
            {
                var screen = new Point(_manipulationOrigin.X + e.Cumulative.Translation.X,
                    _manipulationOrigin.Y + e.Cumulative.Translation.Y);

                _core.MouseCurrent = ToGPoint(ScreenToCore(screen.X, screen.Y));
                _core.Drag(_core.MouseCurrent);

                // only the translations change while dragging, markers follow their canvas
                UpdateTransforms();
                InvalidateVisual();
            }

            if (MultiTouchEnabled && !e.IsInertial)
            {
                double scale = e.Cumulative.Scale;
                if (Math.Abs(scale - 1) > 0.01)
                {
                    // preview: scales what is on screen, the real zoom is applied when the gesture ends
                    _pinchScale = scale;
                    _pinchCenter = e.Position;
                    _gestureTransform.CenterX = e.Position.X;
                    _gestureTransform.CenterY = e.Position.Y;
                    _gestureTransform.ScaleX = scale;
                    _gestureTransform.ScaleY = scale;
                }
            }

            e.Handled = true;
        }

        void OnManipulationCompleted(object sender, ManipulationCompletedRoutedEventArgs e)
        {
            if (_disposed)
            {
                return;
            }

            if (IsDragging)
            {
                IsDragging = false;
                _core.EndDrag();
            }

            _gestureTransform.ScaleX = 1;
            _gestureTransform.ScaleY = 1;

            if (_pinchScale != 1 && _pinchScale > 0)
            {
                double target = Zoom + Math.Log(_pinchScale, 2);
                _pinchScale = 1;

                if (_scaleMode == ScaleModes.Integer)
                {
                    target = Math.Round(target);
                }

                ZoomAt(target, _pinchCenter);
            }
            else if (_zoomPendingAfterDrag)
            {
                _zoomPendingAfterDrag = false;
                ApplyZoom(Zoom);
            }

            ForceUpdateOverlays();
            InvalidateVisual();

            e.Handled = true;
        }

        void OnPointerWheelChanged(object sender, PointerRoutedEventArgs e)
        {
            var point = e.GetCurrentPoint(this);
            if (point.Properties.IsHorizontalMouseWheel)
            {
                return;
            }

            int delta = point.Properties.MouseWheelDelta;
            if (!MouseWheelZoomEnabled || IsDragging || delta == 0 || !_core.IsStarted)
            {
                return;
            }

            double zoom = delta > 0 ? Math.Floor(Zoom) + 1 : Math.Ceiling(Zoom) - 1;

            ZoomAt(zoom, point.Position);

            e.Handled = true;
        }

        void OnDoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
        {
            if (!DoubleTapZoomEnabled || !_core.IsStarted)
            {
                return;
            }

            ZoomAt(Math.Floor(Zoom) + 1, e.GetPosition(this));
            e.Handled = true;
        }

        #endregion

        #region -- rendering --

        /// <summary>
        ///     asks for a redraw on the UI thread; can be called from any thread, calls are coalesced
        /// </summary>
        public void InvalidateVisual()
        {
            if (_disposed)
            {
                return;
            }

            if (Interlocked.Exchange(ref _redrawPending, 1) == 1)
            {
                return;
            }

            var ignored = Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
            {
                Interlocked.Exchange(ref _redrawPending, 0);
                try
                {
                    Redraw();
                }
                catch (Exception ex)
                {
                    // never take the app down because of a frame
                    Debug.WriteLine("GMapControl.Redraw: " + ex);
                }
            });
        }

        public void InvalidateVisual(bool forced)
        {
            InvalidateVisual();
        }

        void UpdateTransforms()
        {
            var ro = _core.RenderOffset;
            double cx = CenterX, cy = CenterY;

            _tileTranslate.X = ro.X;
            _tileTranslate.Y = ro.Y;

            _tileScale.CenterX = cx;
            _tileScale.CenterY = cy;
            _tileScale.ScaleX = _scaleX;
            _tileScale.ScaleY = _scaleY;

            _tileRotate.CenterX = cx;
            _tileRotate.CenterY = cy;
            _tileRotate.Angle = _core.IsRotated ? -_core.Bearing : 0;

            // the overlay is not scaled/rotated (marker icons keep their size), it only moves with the map
            var a = CoreToScreen(ro.X, ro.Y);
            var b = CoreToScreen(0, 0);
            _overlayTranslate.X = a.X - b.X;
            _overlayTranslate.Y = a.Y - b.Y;
        }

        void Redraw()
        {
            if (_disposed || !_core.IsStarted)
            {
                return;
            }

            UpdateTransforms();

            int zoom = _core.Zoom;
            double tileWidth = _core.TileRect.Width;
            double tileHeight = _core.TileRect.Height;
            var compensation = _core.CompensationOffset;

            // 1) snapshot of the tiles that must be on screen
            var drawListLock = _core.TileDrawingListLock;
            var matrix = _core.Matrix;
            if (drawListLock == null || matrix == null)
            {
                return;
            }

            List<DrawTile> drawList;
            drawListLock.AcquireReaderLock();
            try
            {
                drawList = new List<DrawTile>(_core.TileDrawingList);
            }
            finally
            {
                drawListLock.ReleaseReaderLock();
            }

            // 2) find their images (or a lower zoom level as placeholder) in the tile matrix
            _frame.Clear();
            bool fillEmpty = _core.FillEmptyTiles;
            int maxParentLevels = Math.Max(1, _core.LevelsKeepInMemory);

            matrix.EnterReadLock();
            try
            {
                foreach (var dt in drawList)
                {
                    var item = new TileFrameItem
                    {
                        Pos = dt.PosXY,
                        X = dt.PosPixel.X - compensation.X,
                        Y = dt.PosPixel.Y - compensation.Y,
                        Layers = new List<TileLayer>(1)
                    };

                    var tile = matrix.GetTileWithNoLock(zoom, dt.PosXY);
                    if (tile.NotEmpty)
                    {
                        foreach (var img in tile.Overlays)
                        {
                            var gi = img as GMapImage;
                            if (gi != null)
                            {
                                // IsParent: the loader used a lower zoom tile because this one is missing
                                item.Layers.Add(gi.IsParent
                                    ? new TileLayer(gi, gi.Ix, gi.Xoff, gi.Yoff)
                                    : new TileLayer(gi, 1, 0, 0));
                            }
                        }
                    }
                    else if (fillEmpty)
                    {
                        for (int level = 1; level <= maxParentLevels && zoom - level >= 0; level++)
                        {
                            long ix = 1L << level;
                            var parentPos = new GPoint(dt.PosXY.X / ix, dt.PosXY.Y / ix);
                            var parent = matrix.GetTileWithNoLock(zoom - level, parentPos);
                            if (parent.NotEmpty)
                            {
                                foreach (var img in parent.Overlays)
                                {
                                    var gi = img as GMapImage;
                                    if (gi != null && !gi.IsParent)
                                    {
                                        item.Layers.Add(new TileLayer(gi, ix,
                                            dt.PosXY.X - parentPos.X * ix,
                                            dt.PosXY.Y - parentPos.Y * ix));
                                    }
                                }

                                if (item.Layers.Count > 0)
                                {
                                    break;
                                }
                            }
                        }
                    }

                    _frame.Add(item);
                }
            }
            finally
            {
                matrix.LeaveReadLock();
            }

            // 3) create/update/remove the XAML elements (decoding happens here, outside the lock)
            _aliveTiles.Clear();

            foreach (var item in _frame)
            {
                if (item.Layers.Count == 0 && !_showTileGridLines)
                {
                    continue;
                }

                TileVisual visual;
                if (!_tileVisuals.TryGetValue(item.Pos, out visual))
                {
                    visual = new TileVisual();
                    _tileVisuals.Add(item.Pos, visual);
                    _tileLayer.Children.Add(visual.Host);
                }

                visual.Update(item, tileWidth, tileHeight, _showTileGridLines, zoom);
                _aliveTiles.Add(item.Pos);
            }

            _deadTiles.Clear();
            foreach (var key in _tileVisuals.Keys)
            {
                if (!_aliveTiles.Contains(key))
                {
                    _deadTiles.Add(key);
                }
            }

            foreach (var key in _deadTiles)
            {
                var visual = _tileVisuals[key];
                visual.Release();
                _tileLayer.Children.Remove(visual.Host);
                _tileVisuals.Remove(key);
            }

            _frame.Clear();
        }

        struct TileLayer
        {
            public readonly GMapImage Image;
            public readonly long Ix;
            public readonly long Xoff;
            public readonly long Yoff;

            public TileLayer(GMapImage image, long ix, long xoff, long yoff)
            {
                Image = image;
                Ix = ix;
                Xoff = xoff;
                Yoff = yoff;
            }
        }

        struct TileFrameItem
        {
            public GPoint Pos;
            public double X;
            public double Y;
            public List<TileLayer> Layers;
        }

        /// <summary>
        ///     one tile on screen: a clipped canvas with one Image per overlay
        /// </summary>
        sealed class TileVisual
        {
            public readonly Canvas Host = new Canvas();

            readonly RectangleGeometry _clip = new RectangleGeometry();
            readonly List<Image> _images = new List<Image>();
            readonly List<GMapImage> _shown = new List<GMapImage>();
            Border _gridLines;
            double _width = -1, _height = -1;

            public TileVisual()
            {
                Host.IsHitTestVisible = false;
                Host.Clip = _clip;
            }

            public void Update(TileFrameItem item, double width, double height, bool gridLines, int zoom)
            {
                Canvas.SetLeft(Host, item.X);
                Canvas.SetTop(Host, item.Y);

                if (width != _width || height != _height)
                {
                    _width = width;
                    _height = height;
                    Host.Width = width;
                    Host.Height = height;
                    _clip.Rect = new Rect(0, 0, width, height);
                }

                int n = item.Layers.Count;
                for (int i = 0; i < n; i++)
                {
                    var layer = item.Layers[i];

                    Image image;
                    if (i < _images.Count)
                    {
                        image = _images[i];
                    }
                    else
                    {
                        image = new Image { Stretch = Stretch.Fill, IsHitTestVisible = false };
                        _images.Add(image);
                        _shown.Add(null);
                        Host.Children.Insert(i, image);
                    }

                    if (!ReferenceEquals(_shown[i], layer.Image))
                    {
                        var source = layer.Image.GetOrCreateImageSource();
                        image.Source = source;

                        // if decoding failed, try again on the next redraw
                        _shown[i] = source != null ? layer.Image : null;
                    }

                    // a placeholder from a lower zoom is drawn bigger and shifted, the clip cuts the part we need
                    image.Width = width * layer.Ix;
                    image.Height = height * layer.Ix;
                    Canvas.SetLeft(image, -width * layer.Xoff);
                    Canvas.SetTop(image, -height * layer.Yoff);
                    image.Visibility = Visibility.Visible;
                }

                for (int i = n; i < _images.Count; i++)
                {
                    _images[i].Source = null;
                    _images[i].Visibility = Visibility.Collapsed;
                    _shown[i] = null;
                }

                if (gridLines)
                {
                    if (_gridLines == null)
                    {
                        _gridLines = new Border
                        {
                            BorderBrush = new SolidColorBrush(Colors.Red),
                            BorderThickness = new Thickness(1),
                            IsHitTestVisible = false,
                            Child = new TextBlock
                            {
                                Foreground = new SolidColorBrush(Colors.Red),
                                FontSize = 12,
                                Margin = new Thickness(4)
                            }
                        };
                        Host.Children.Add(_gridLines);
                    }

                    _gridLines.Width = width;
                    _gridLines.Height = height;
                    ((TextBlock)_gridLines.Child).Text = zoom + " / " + item.Pos.X + ", " + item.Pos.Y;
                }
                else if (_gridLines != null)
                {
                    Host.Children.Remove(_gridLines);
                    _gridLines = null;
                }
            }

            public void Release()
            {
                for (int i = 0; i < _images.Count; i++)
                {
                    _images[i].Source = null;

                    // drop the decoded bitmap cache; it is decoded again if the tile comes back
                    if (_shown[i] != null)
                    {
                        _shown[i].ReleaseImageSource();
                        _shown[i] = null;
                    }
                }
            }
        }

        #endregion

        #region -- markers --

        void OnMarkersCollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.Action == NotifyCollectionChangedAction.Reset)
            {
                foreach (var m in new List<GMapMarker>(_attachedMarkers))
                {
                    DetachMarker(m);
                }

                foreach (var m in Markers)
                {
                    AttachMarker(m);
                }

                return;
            }

            if (e.OldItems != null)
            {
                foreach (GMapMarker m in e.OldItems)
                {
                    DetachMarker(m);
                }
            }

            if (e.NewItems != null)
            {
                foreach (GMapMarker m in e.NewItems)
                {
                    AttachMarker(m);
                }
            }
        }

        void AttachMarker(GMapMarker marker)
        {
            if (marker == null || !_attachedMarkers.Add(marker))
            {
                return;
            }

            marker.Map = this;
            marker.PropertyChanged += OnMarkerPropertyChanged;

            SetMarkerElement(marker, marker.Shape);

            if (_core.IsStarted)
            {
                var shape = marker as IShapable;
                if (shape != null)
                {
                    RegenerateShape(shape);
                }

                UpdateMarkerLocalPosition(marker);
            }
        }

        void DetachMarker(GMapMarker marker)
        {
            if (marker == null || !_attachedMarkers.Remove(marker))
            {
                return;
            }

            marker.PropertyChanged -= OnMarkerPropertyChanged;
            SetMarkerElement(marker, null);
            _shapeOrigins.Remove(marker);

            if (marker.Map == this)
            {
                marker.Map = null;
            }
        }

        void SetMarkerElement(GMapMarker marker, UIElement element)
        {
            UIElement old;
            if (_markerElements.TryGetValue(marker, out old))
            {
                if (ReferenceEquals(old, element))
                {
                    ApplyMarkerLayout(marker);
                    return;
                }

                _overlayLayer.Children.Remove(old);
                _markerElements.Remove(marker);
            }

            if (element == null)
            {
                return;
            }

            // an element can only have one parent
            var parent = VisualTreeHelper.GetParent(element) as Panel;
            if (parent != null)
            {
                parent.Children.Remove(element);
            }

            _overlayLayer.Children.Add(element);
            _markerElements[marker] = element;
            ApplyMarkerLayout(marker);
        }

        void ApplyMarkerLayout(GMapMarker marker)
        {
            UIElement element;
            if (_markerElements.TryGetValue(marker, out element))
            {
                Point origin;
                _shapeOrigins.TryGetValue(marker, out origin);

                Canvas.SetLeft(element, marker.LocalPositionX + origin.X);
                Canvas.SetTop(element, marker.LocalPositionY + origin.Y);
                Canvas.SetZIndex(element, marker.ZIndex);
            }
        }

        void OnMarkerPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            var marker = sender as GMapMarker;
            if (marker == null)
            {
                return;
            }

            RunOnUiThread(() =>
            {
                if (!_attachedMarkers.Contains(marker))
                {
                    return;
                }

                switch (e.PropertyName)
                {
                    case "Shape":
                        SetMarkerElement(marker, marker.Shape);
                        break;

                    case "LocalPositionX":
                    case "LocalPositionY":
                    case "ZIndex":
                        ApplyMarkerLayout(marker);
                        break;
                }
            });
        }

        /// <summary>
        ///     recomputes where a marker goes; safe from any thread
        /// </summary>
        internal void UpdateMarkerLocalPosition(GMapMarker marker)
        {
            if (_disposed)
            {
                return;
            }

            if (!Dispatcher.HasThreadAccess)
            {
                RunOnUiThread(() => UpdateMarkerLocalPosition(marker));
                return;
            }

            if (!_core.IsStarted)
            {
                return;
            }

            var p = GetOverlayPoint(marker.Position);
            marker.LocalPositionX = (int)Math.Round(p.X + marker.Offset.X);
            marker.LocalPositionY = (int)Math.Round(p.Y + marker.Offset.Y);

            ApplyMarkerLayout(marker);
        }

        /// <summary>
        ///     rebuilds the path of a route/polygon for the current zoom
        /// </summary>
        public virtual void RegenerateShape(IShapable s)
        {
            var marker = s as GMapMarker;
            if (marker == null)
            {
                return;
            }

            if (s.Points != null && s.Points.Count > 1)
            {
                marker.Position = s.Points[0];

                var offset = GetOverlayPoint(s.Points[0]);
                var localPath = new List<Point>(s.Points.Count);

                // XAML culls an element when its bounds leave the screen, and a Path's bounds start at its
                // (0,0): with vertices at negative coordinates the polygon vanished as soon as its first
                // point went off screen. So the geometry is moved to positive coordinates and the element
                // is placed at the top-left corner of the shape instead of at the first point.
                const double pad = 16; // room for the stroke
                double minX = 0, minY = 0;
                var relative = new List<Point>(s.Points.Count);

                foreach (var i in s.Points)
                {
                    var p = GetOverlayPoint(i);
                    var r = new Point(p.X - offset.X, p.Y - offset.Y);
                    relative.Add(r);
                    minX = Math.Min(minX, r.X);
                    minY = Math.Min(minY, r.Y);
                }

                foreach (var r in relative)
                {
                    localPath.Add(new Point(r.X - minX + pad, r.Y - minY + pad));
                }

                _shapeOrigins[marker] = new Point(minX - pad, minY - pad);

                var shape = s.CreatePath(localPath, true);

                var path = marker.Shape as Windows.UI.Xaml.Shapes.Path;
                if (path != null && shape != null)
                {
                    // a Geometry can't belong to two paths
                    var geometry = shape.Data;
                    shape.Data = null;
                    path.Data = geometry;
                }
                else
                {
                    marker.Shape = shape;
                }

                ApplyMarkerLayout(marker);
            }
            else
            {
                _shapeOrigins.Remove(marker);
                marker.Shape = null;
            }
        }

        void ForceUpdateOverlays()
        {
            if (_disposed || !_core.IsStarted)
            {
                return;
            }

            UpdateTransforms();

            foreach (var m in Markers)
            {
                if (m == null)
                {
                    continue;
                }

                var shape = m as IShapable;
                if (shape != null)
                {
                    RegenerateShape(shape);
                }

                UpdateMarkerLocalPosition(m);
            }
        }

        #endregion

        #region -- cache import / export --

        public bool ShowExportDialog()
        {
            var ignored = ShowExportDialogAsync();
            return true;
        }

        public bool ShowImportDialog()
        {
            var ignored = ShowImportDialogAsync();
            return true;
        }

        /// <summary>
        ///     exports the tile cache to a .gmdb file chosen by the user
        /// </summary>
        public async Task<bool> ShowExportDialogAsync()
        {
            try
            {
                var picker = new FileSavePicker
                {
                    SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
                    SuggestedFileName = "GMap.NET cache"
                };
                picker.FileTypeChoices.Add("GMap.NET DB", new List<string> { ".gmdb" });

                var file = await picker.PickSaveFileAsync();
                if (file == null)
                {
                    return false;
                }

                // sqlite can only write inside the app folders: export there, then copy
                string tempPath = System.IO.Path.Combine(ApplicationData.Current.TemporaryFolder.Path, "export.gmdb");
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }

                bool ok = await Task.Run(() => GMaps.Instance.ExportToGMDB(tempPath));
                if (!ok)
                {
                    return false;
                }

                var temp = await StorageFile.GetFileFromPathAsync(tempPath);
                await temp.CopyAndReplaceAsync(file);
                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine("ShowExportDialogAsync: " + ex);
                return false;
            }
        }

        /// <summary>
        ///     imports a .gmdb file chosen by the user into the tile cache
        /// </summary>
        public async Task<bool> ShowImportDialogAsync()
        {
            try
            {
                var picker = new FileOpenPicker { SuggestedStartLocation = PickerLocationId.DocumentsLibrary };
                picker.FileTypeFilter.Add(".gmdb");

                var file = await picker.PickSingleFileAsync();
                if (file == null)
                {
                    return false;
                }

                var copy = await file.CopyAsync(ApplicationData.Current.TemporaryFolder, "import.gmdb",
                    NameCollisionOption.ReplaceExisting);

                bool ok = await Task.Run(() => GMaps.Instance.ImportFromGMDB(copy.Path));
                if (ok)
                {
                    ReloadMap();
                }

                return ok;
            }
            catch (Exception ex)
            {
                Debug.WriteLine("ShowImportDialogAsync: " + ex);
                return false;
            }
        }

        #endregion
    }
}
