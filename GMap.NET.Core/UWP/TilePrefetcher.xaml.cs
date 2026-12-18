using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GMap.NET.Internals;
using GMap.NET.MapProviders;
using Windows.UI.Core;
using Windows.UI.Popups;
using Windows.UI.Xaml.Controls;

namespace GMap.NET.WindowsPresentation
{
    /// <summary>
    ///     downloads all the tiles of an area into the cache, for offline use
    ///     <code>
    ///         var dlg = new TilePrefetcher();
    ///         int ok = await dlg.StartAsync(map.ViewArea, (int)map.Zoom + 1, map.MapProvider, 100);
    ///     </code>
    /// </summary>
    public sealed partial class TilePrefetcher : ContentDialog
    {
        List<GPoint> _list = new List<GPoint>();
        int _zoom;
        GMapProvider _provider;
        int _sleep;
        int _all;
        RectLatLng _area;
        GSize _maxOfTiles;

        CancellationTokenSource _cts;
        readonly ManualResetEvent _cacheDone = new ManualResetEvent(true);
        bool _closingByCode;

        public bool ShowCompleteMessage = false;

        public TilePrefetcher()
        {
            InitializeComponent();

            // closed with the back button / outside tap: stop the download too
            Closed += (s, e) =>
            {
                if (!_closingByCode)
                {
                    Stop();
                }
            };
        }

        void OnTileCacheComplete()
        {
            _cacheDone.Set();
            SetLabel2("all tiles saved");
        }

        void OnTileCacheStart()
        {
            _cacheDone.Reset();
            SetLabel2("saving tiles...");
        }

        void OnTileCacheProgress(int left)
        {
            SetLabel2(left + " tiles to save...");
        }

        void SetLabel2(string text)
        {
            var ignored = Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () => Label2.Text = text);
        }

        /// <summary>
        ///     kept for compatibility, use StartAsync
        /// </summary>
        public async void Start(RectLatLng area, int zoom, GMapProvider provider, int sleep)
        {
            await StartAsync(area, zoom, provider, sleep);
        }

        /// <summary>
        ///     shows the dialog and downloads; returns how many tiles were cached
        /// </summary>
        public async Task<int> StartAsync(RectLatLng area, int zoom, GMapProvider provider, int sleep)
        {
            if (_cts != null)
            {
                return 0; // already running
            }

            _area = area;
            _zoom = zoom;
            _provider = provider;
            _sleep = sleep;
            _closingByCode = false;

            Label1.Text = "...";
            ProgressBar1.Value = 0;

            GMaps.Instance.OnTileCacheComplete += OnTileCacheComplete;
            GMaps.Instance.OnTileCacheStart += OnTileCacheStart;
            GMaps.Instance.OnTileCacheProgress += OnTileCacheProgress;

            GMaps.Instance.UseMemoryCache = false;
            GMaps.Instance.CacheOnIdleRead = false;
            GMaps.Instance.BoostCacheEngine = true;

            _cts = new CancellationTokenSource();
            var token = _cts.Token;

            var dialog = ShowAsync();

            int result = 0;
            try
            {
                result = await Task.Run(() => Work(token));
            }
            finally
            {
                GMaps.Instance.OnTileCacheComplete -= OnTileCacheComplete;
                GMaps.Instance.OnTileCacheStart -= OnTileCacheStart;
                GMaps.Instance.OnTileCacheProgress -= OnTileCacheProgress;

                GMaps.Instance.UseMemoryCache = true;
                GMaps.Instance.CacheOnIdleRead = true;
                GMaps.Instance.BoostCacheEngine = false;

                _list.Clear();
                _cts = null;
            }

            bool cancelled = token.IsCancellationRequested;

            _closingByCode = true;
            Hide();
            await dialog;

            if (ShowCompleteMessage)
            {
                string msg = (cancelled ? "Prefetch Canceled! => " : "Prefetch Complete! => ") + result + " of " + _all;
                await new MessageDialog(msg).ShowAsync();
            }

            return result;
        }

        public void Stop()
        {
            var cts = _cts;
            if (cts != null)
            {
                cts.Cancel();
                GMaps.Instance.CancelTileCaching();
            }
        }

        bool CacheTiles(int zoom, GPoint p)
        {
            foreach (var type in _provider.Overlays)
            {
                Exception ex;

                // tile number inversion (BottomLeft -> TopLeft), same as the Core
                var pos = type.InvertedAxisY ? new GPoint(p.X, _maxOfTiles.Height - p.Y) : p;
                var img = GMaps.Instance.GetImageFrom(type, pos, zoom, out ex);

                if (img != null)
                {
                    img.Dispose();
                }
                else
                {
                    return false;
                }
            }

            return true;
        }

        int Work(CancellationToken token)
        {
            _list = _provider.Projection.GetAreaTileList(_area, _zoom, 0);
            _maxOfTiles = _provider.Projection.GetTileMatrixMaxXY(_zoom);
            _all = _list.Count;

            int countOk = 0;
            int retry = 0;

            Stuff.Shuffle(_list);

            for (int i = 0; i < _all; i++)
            {
                if (token.IsCancellationRequested)
                {
                    break;
                }

                var p = _list[i];
                if (CacheTiles(_zoom, p))
                {
                    countOk++;
                    retry = 0;
                }
                else
                {
                    if (++retry <= 1)
                    {
                        i--;
                        token.WaitHandle.WaitOne(1111);
                        continue;
                    }

                    retry = 0;
                }

                ReportProgress((i + 1) * 100 / _all, i + 1);

                if (_sleep > 0)
                {
                    token.WaitHandle.WaitOne(_sleep);
                }
            }

            if (!token.IsCancellationRequested)
            {
                // wait until the cache engine has written everything
                WaitHandle.WaitAny(new[] { _cacheDone, token.WaitHandle });
            }

            return countOk;
        }

        void ReportProgress(int percent, int done)
        {
            var ignored = Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
            {
                Label1.Text = "Fetching tile at zoom (" + _zoom + "): " + done + " of " + _all + ", complete: " +
                              percent + "%";
                ProgressBar1.Value = percent;
            });
        }

        void ContentDialog_PrimaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
        {
            Stop();
        }
    }
}
