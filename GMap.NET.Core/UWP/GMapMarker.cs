using System;
using System.ComponentModel;
using Windows.Foundation;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Media;

namespace GMap.NET.WindowsPresentation
{
    /// <summary>
    ///     GMap.NET marker for UWP.
    ///     Add it to GMapControl.Markers; Shape is any UIElement (Image, Ellipse, a UserControl...)
    ///     and is placed with its top-left corner on Position, use Offset to center it.
    /// </summary>
    public class GMapMarker : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged(string name)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        protected void OnPropertyChanged(PropertyChangedEventArgs name)
        {
            PropertyChanged?.Invoke(this, name);
        }

        UIElement _shape;

        static readonly PropertyChangedEventArgs ShapePropertyChangedEventArgs =
            new PropertyChangedEventArgs(nameof(Shape));

        /// <summary>
        ///     visual of the marker (UI thread)
        /// </summary>
        public UIElement Shape
        {
            get
            {
                return _shape;
            }
            set
            {
                if (_shape != value)
                {
                    _shape = value;
                    OnPropertyChanged(ShapePropertyChangedEventArgs);

                    UpdateLocalPosition();
                }
            }
        }

        PointLatLng _position;

        /// <summary>
        ///     coordinate of the marker; can be set from any thread (e.g. a GPS callback)
        /// </summary>
        public PointLatLng Position
        {
            get
            {
                return _position;
            }
            set
            {
                if (_position != value)
                {
                    _position = value;
                    UpdateLocalPosition();
                }
            }
        }

        GMapControl _map;

        /// <summary>
        ///     the map this marker belongs to (set when it is added to GMapControl.Markers)
        /// </summary>
        public GMapControl Map
        {
            get
            {
                if (_map == null && Shape != null)
                {
                    DependencyObject visual = Shape;
                    while (visual != null && !(visual is GMapControl))
                    {
                        visual = VisualTreeHelper.GetParent(visual);
                    }

                    _map = visual as GMapControl;
                }

                return _map;
            }
            internal set
            {
                _map = value;
            }
        }

        /// <summary>
        ///     custom object
        /// </summary>
        public object Tag;

        Point _offset;

        /// <summary>
        ///     offset of the shape, in pixels (e.g. -width/2, -height to anchor a pin by its tip)
        /// </summary>
        public Point Offset
        {
            get
            {
                return _offset;
            }
            set
            {
                if (_offset != value)
                {
                    _offset = value;
                    UpdateLocalPosition();
                }
            }
        }

        int _localPositionX;

        static readonly PropertyChangedEventArgs LocalPositionXPropertyChangedEventArgs =
            new PropertyChangedEventArgs(nameof(LocalPositionX));

        /// <summary>
        ///     X of the shape inside the map overlay
        /// </summary>
        public int LocalPositionX
        {
            get
            {
                return _localPositionX;
            }
            internal set
            {
                if (_localPositionX != value)
                {
                    _localPositionX = value;
                    OnPropertyChanged(LocalPositionXPropertyChangedEventArgs);
                }
            }
        }

        int _localPositionY;

        static readonly PropertyChangedEventArgs LocalPositionYPropertyChangedEventArgs =
            new PropertyChangedEventArgs(nameof(LocalPositionY));

        /// <summary>
        ///     Y of the shape inside the map overlay
        /// </summary>
        public int LocalPositionY
        {
            get
            {
                return _localPositionY;
            }
            internal set
            {
                if (_localPositionY != value)
                {
                    _localPositionY = value;
                    OnPropertyChanged(LocalPositionYPropertyChangedEventArgs);
                }
            }
        }

        int _zIndex;

        static readonly PropertyChangedEventArgs ZIndexPropertyChangedEventArgs =
            new PropertyChangedEventArgs(nameof(ZIndex));

        /// <summary>
        ///     drawing order
        /// </summary>
        public int ZIndex
        {
            get
            {
                return _zIndex;
            }
            set
            {
                if (_zIndex != value)
                {
                    _zIndex = value;
                    OnPropertyChanged(ZIndexPropertyChangedEventArgs);
                }
            }
        }

        public GMapMarker(PointLatLng pos)
        {
            Position = pos;
        }

        internal GMapMarker()
        {
        }

        /// <summary>
        ///     disposes the shape if it is IDisposable and removes it
        /// </summary>
        public virtual void Clear()
        {
            var s = Shape as IDisposable;
            if (s != null)
            {
                s.Dispose();
            }

            Shape = null;
        }

        void UpdateLocalPosition()
        {
            var map = _map;
            if (map != null)
            {
                map.UpdateMarkerLocalPosition(this);
            }
        }

        /// <summary>
        ///     forces the update of the position on the map
        /// </summary>
        internal void ForceUpdateLocalPosition(GMapControl m)
        {
            if (m != null)
            {
                _map = m;
            }

            UpdateLocalPosition();
        }
    }
}
