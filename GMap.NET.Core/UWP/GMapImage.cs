using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices.WindowsRuntime;
using GMap.NET.MapProviders;
using Windows.Storage.Streams;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Media.Imaging;

namespace GMap.NET.WindowsPresentation
{
    /// <summary>
    ///     Tile image for UWP.
    ///     Tiles are created on the loader threads, and XAML objects (BitmapImage) can only live on the
    ///     UI thread, so the tile keeps just the encoded bytes (Data) and the control decodes them lazily,
    ///     on the UI thread, when the tile is shown.
    /// </summary>
    public class GMapImage : PureImage
    {
        ImageSource _img;

        /// <summary>
        ///     decoded image, cached. UI thread only. Null until the tile is drawn for the first time.
        /// </summary>
        public ImageSource Img
        {
            get
            {
                return _img;
            }
            set
            {
                _img = value;
            }
        }

        /// <summary>
        ///     returns the decoded image, decoding it if needed. UI thread only.
        /// </summary>
        internal ImageSource GetOrCreateImageSource()
        {
            if (_img != null)
            {
                return _img;
            }

            var data = Data;
            if (data == null)
            {
                return null;
            }

            byte[] bytes;
            try
            {
                // ToArray works even if the stream was disposed meanwhile by the tile matrix
                bytes = data.ToArray();
            }
            catch (Exception ex)
            {
                Debug.WriteLine("GMapImage: cannot read data: " + ex.Message);
                return null;
            }

            if (bytes.Length == 0)
            {
                return null;
            }

            // the BitmapImage is returned right away (an Image can show it before it has pixels) and filled
            // asynchronously: the synchronous SetSource with a managed stream deadlocks the UI thread
            var bmp = new BitmapImage();
            _img = bmp;
            DecodeAsync(bmp, bytes);

            return _img;
        }

        static async void DecodeAsync(BitmapImage bmp, byte[] bytes)
        {
            try
            {
                using (var stream = new InMemoryRandomAccessStream())
                {
                    await stream.WriteAsync(bytes.AsBuffer());
                    stream.Seek(0);
                    await bmp.SetSourceAsync(stream);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("GMapImage: decode error: " + ex.Message);
            }
        }

        /// <summary>
        ///     forgets the decoded image (Image elements that use it keep their own reference),
        ///     keeps memory bounded to the tiles that are on screen. UI thread only.
        /// </summary>
        internal void ReleaseImageSource()
        {
            _img = null;
        }

        public override void Dispose()
        {
            // may run on a loader thread: never touch the ImageSource here, just drop the reference
            _img = null;

            var d = Data;
            Data = null;
            if (d != null)
            {
                d.Dispose();
            }
        }
    }

    /// <summary>
    ///     image proxy for UWP: validates the bytes and wraps them in a GMapImage, no UI thread needed
    /// </summary>
    public class GMapImageProxy : PureImageProxy
    {
        public static readonly GMapImageProxy Instance = new GMapImageProxy();

        GMapImageProxy()
        {
        }

        public static void Enable()
        {
            GMapProvider.TileImageProxy = Instance;
        }

        public override PureImage FromStream(Stream stream)
        {
            if (stream == null)
            {
                return null;
            }

            try
            {
                var ms = stream as MemoryStream;
                if (ms == null || !ms.CanSeek)
                {
                    ms = new MemoryStream();
                    stream.CopyTo(ms);
                }

                long start = ms == stream ? ms.Position : 0;
                ms.Position = start;

                var header = new byte[12];
                int read = ms.Read(header, 0, header.Length);
                ms.Position = start;

                if (!LooksLikeImage(header, read))
                {
                    // an html error page, an empty answer... never cache that as a tile
                    Debug.WriteLine("GMapImageProxy: data is not an image, first byte: " +
                                    (read > 0 ? header[0].ToString() : "none"));
                    return null;
                }

                // callers (FromArray, http) usually replace Data with their own stream, same content
                return new GMapImage { Data = ms };
            }
            catch (Exception ex)
            {
                Debug.WriteLine("GMapImageProxy: " + ex.Message);
                return null;
            }
        }

        public override bool Save(Stream stream, PureImage image)
        {
            var data = image?.Data;
            if (data != null)
            {
                try
                {
                    data.WriteTo(stream);
                    return true;
                }
                catch (Exception ex)
                {
                    Debug.WriteLine("GMapImageProxy.Save: " + ex.Message);
                }
            }

            return false;
        }

        /// <summary>
        ///     png, jpeg, gif, bmp, webp, tiff
        /// </summary>
        internal static bool LooksLikeImage(byte[] h, int length)
        {
            if (length >= 8 && h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47)
                return true; // png
            if (length >= 3 && h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF)
                return true; // jpeg
            if (length >= 4 && h[0] == 0x47 && h[1] == 0x49 && h[2] == 0x46 && h[3] == 0x38)
                return true; // gif
            if (length >= 2 && h[0] == 0x42 && h[1] == 0x4D)
                return true; // bmp
            if (length >= 12 && h[0] == 0x52 && h[1] == 0x49 && h[2] == 0x46 && h[3] == 0x46 &&
                h[8] == 0x57 && h[9] == 0x45 && h[10] == 0x42 && h[11] == 0x50)
                return true; // webp
            if (length >= 4 && (h[0] == 0x49 && h[1] == 0x49 && h[2] == 0x2A && h[3] == 0x00 ||
                                h[0] == 0x4D && h[1] == 0x4D && h[2] == 0x00 && h[3] == 0x2A))
                return true; // tiff
            return false;
        }
    }
}
