using System;

namespace GMap.NET.CacheProviders
{
    /// <summary>
    ///     Kept only so existing code that used it still compiles.
    ///     The old implementation created BitmapImages from the loader threads by blocking on the UI
    ///     dispatcher (deadlocks, null images). Everything now goes through GMapImageProxy.
    /// </summary>
    [Obsolete("Use GMap.NET.WindowsPresentation.GMapImageProxy (the map control enables it by itself).")]
    public static class UWPImageProxy
    {
        public static PureImageProxy Instance
        {
            get
            {
                return WindowsPresentation.GMapImageProxy.Instance;
            }
        }
    }
}
