using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using GMap.NET.Internals;
using GMap.NET.Projections;

namespace GMap.NET.MapProviders
{
    /// <summary>
    ///     providers that are already build in
    /// </summary>
    public class GMapProviders
    {
        static GMapProviders()
        {
            List = new List<GMapProvider>();

            var type = typeof(GMapProviders);

            foreach (var p in type.GetFields())
            {
                var v = p.GetValue(null) as GMapProvider; // static classes cannot be instanced, so use null...
                if (v != null)
                {
                    List.Add(v);
                }
            }

            Hash = new Dictionary<Guid, GMapProvider>();

            foreach (var p in List)
            {
                Hash.Add(p.Id, p);
            }

            DbHash = new Dictionary<int, GMapProvider>();

            foreach (var p in List)
            {
                DbHash.Add(p.DbId, p);
            }
        }

        GMapProviders()
        {
        }

        public static readonly EmptyProvider EmptyProvider = EmptyProvider.Instance;

        public static readonly OpenCycleMapProvider OpenCycleMap = OpenCycleMapProvider.Instance;
        public static readonly OpenCycleLandscapeMapProvider OpenCycleLandscapeMap = OpenCycleLandscapeMapProvider.Instance;
        public static readonly OpenCycleTransportMapProvider OpenCycleTransportMap = OpenCycleTransportMapProvider.Instance;

        public static readonly OpenStreetMapProvider OpenStreetMap = OpenStreetMapProvider.Instance;
        public static readonly OpenStreetMapGraphHopperProvider OpenStreetMapGraphHopper = OpenStreetMapGraphHopperProvider.Instance;
        public static readonly OpenStreet4UMapProvider OpenStreet4UMap = OpenStreet4UMapProvider.Instance;
        public static readonly OpenStreetMapQuestProvider OpenStreetMapQuest = OpenStreetMapQuestProvider.Instance;
        public static readonly OpenStreetMapQuestSatelliteProvider OpenStreetMapQuestSatellite = OpenStreetMapQuestSatelliteProvider.Instance;
        public static readonly OpenStreetMapQuestHybridProvider OpenStreetMapQuestHybrid = OpenStreetMapQuestHybridProvider.Instance;
        public static readonly OpenSeaMapHybridProvider OpenSeaMapHybrid = OpenSeaMapHybridProvider.Instance;

    #if OpenStreetOsm
        public static readonly OpenStreetOsmProvider OpenStreetOsm = OpenStreetOsmProvider.Instance;
    #endif

    #if OpenStreetMapSurfer
        public static readonly OpenStreetMapSurferProvider OpenStreetMapSurfer = OpenStreetMapSurferProvider.Instance;
        public static readonly OpenStreetMapSurferTerrainProvider OpenStreetMapSurferTerrain = OpenStreetMapSurferTerrainProvider.Instance;
    #endif

        public static readonly WikiMapiaMapProvider WikiMapiaMap = WikiMapiaMapProvider.Instance;

        public static readonly BingMapProvider BingMap = BingMapProvider.Instance;
        public static readonly BingSatelliteMapProvider BingSatelliteMap = BingSatelliteMapProvider.Instance;
        public static readonly BingHybridMapProvider BingHybridMap = BingHybridMapProvider.Instance;
        public static readonly BingOSMapProvider BingOSMap = BingOSMapProvider.Instance;
        /*
        public static readonly YahooMapProvider YahooMap = YahooMapProvider.Instance;
        public static readonly YahooSatelliteMapProvider YahooSatelliteMap = YahooSatelliteMapProvider.Instance;
        public static readonly YahooHybridMapProvider YahooHybridMap = YahooHybridMapProvider.Instance;
        //*/
        public static readonly GoogleMapProvider GoogleMap = GoogleMapProvider.Instance;
        public static readonly GoogleSatelliteMapProvider GoogleSatelliteMap = GoogleSatelliteMapProvider.Instance;
        public static readonly GoogleHybridMapProvider GoogleHybridMap = GoogleHybridMapProvider.Instance;
        public static readonly GoogleTerrainMapProvider GoogleTerrainMap = GoogleTerrainMapProvider.Instance;
        /*
       public static readonly GoogleChinaMapProvider GoogleChinaMap = GoogleChinaMapProvider.Instance;
       public static readonly GoogleChinaSatelliteMapProvider GoogleChinaSatelliteMap = GoogleChinaSatelliteMapProvider.Instance;
       public static readonly GoogleChinaHybridMapProvider GoogleChinaHybridMap = GoogleChinaHybridMapProvider.Instance;
       public static readonly GoogleChinaTerrainMapProvider GoogleChinaTerrainMap = GoogleChinaTerrainMapProvider.Instance;

       public static readonly GoogleKoreaMapProvider GoogleKoreaMap = GoogleKoreaMapProvider.Instance;
       public static readonly GoogleKoreaSatelliteMapProvider GoogleKoreaSatelliteMap = GoogleKoreaSatelliteMapProvider.Instance;
       public static readonly GoogleKoreaHybridMapProvider GoogleKoreaHybridMap = GoogleKoreaHybridMapProvider.Instance;


       public static readonly NearMapProvider NearMap = NearMapProvider.Instance;
       public static readonly NearSatelliteMapProvider NearSatelliteMap = NearSatelliteMapProvider.Instance;
       public static readonly NearHybridMapProvider NearHybridMap = NearHybridMapProvider.Instance;

       public static readonly HereMapProvider HereMap = HereMapProvider.Instance;
       public static readonly HereSatelliteMapProvider HereSatelliteMap = HereSatelliteMapProvider.Instance;
       public static readonly HereHybridMapProvider HereHybridMap = HereHybridMapProvider.Instance;
       public static readonly HereTerrainMapProvider HereTerrainMap = HereTerrainMapProvider.Instance;

       public static readonly YandexMapProvider YandexMap = YandexMapProvider.Instance;
       public static readonly YandexSatelliteMapProvider YandexSatelliteMap = YandexSatelliteMapProvider.Instance;
       public static readonly YandexHybridMapProvider YandexHybridMap = YandexHybridMapProvider.Instance;

       public static readonly LithuaniaMapProvider LithuaniaMap = LithuaniaMapProvider.Instance;
       public static readonly LithuaniaReliefMapProvider LithuaniaReliefMap = LithuaniaReliefMapProvider.Instance;
       public static readonly Lithuania3dMapProvider Lithuania3dMap = Lithuania3dMapProvider.Instance;
       public static readonly LithuaniaOrtoFotoMapProvider LithuaniaOrtoFotoMap = LithuaniaOrtoFotoMapProvider.Instance;
       public static readonly LithuaniaOrtoFotoOldMapProvider LithuaniaOrtoFotoOldMap = LithuaniaOrtoFotoOldMapProvider.Instance;
       public static readonly LithuaniaHybridMapProvider LithuaniaHybridMap = LithuaniaHybridMapProvider.Instance;
       public static readonly LithuaniaHybridOldMapProvider LithuaniaHybridOldMap = LithuaniaHybridOldMapProvider.Instance;
       public static readonly LithuaniaTOP50 LithuaniaTOP50Map = LithuaniaTOP50.Instance;

       public static readonly LatviaMapProvider LatviaMap = LatviaMapProvider.Instance;

       public static readonly MapBenderWMSProvider MapBenderWMSdemoMap = MapBenderWMSProvider.Instance;

       public static readonly TurkeyMapProvider TurkeyMap = TurkeyMapProvider.Instance;


       public static readonly SpainMapProvider SpainMap = SpainMapProvider.Instance;

       public static readonly CzechMapProviderOld CzechOldMap = CzechMapProviderOld.Instance;
       public static readonly CzechSatelliteMapProviderOld CzechSatelliteOldMap = CzechSatelliteMapProviderOld.Instance;
       public static readonly CzechHybridMapProviderOld CzechHybridOldMap = CzechHybridMapProviderOld.Instance;
       public static readonly CzechTuristMapProviderOld CzechTuristOldMap = CzechTuristMapProviderOld.Instance;
       public static readonly CzechHistoryMapProviderOld CzechHistoryOldMap = CzechHistoryMapProviderOld.Instance;

       public static readonly CzechMapProvider CzechMap = CzechMapProvider.Instance;
       public static readonly CzechSatelliteMapProvider CzechSatelliteMap = CzechSatelliteMapProvider.Instance;
       public static readonly CzechHybridMapProvider CzechHybridMap = CzechHybridMapProvider.Instance;
       public static readonly CzechTuristMapProvider CzechTuristMap = CzechTuristMapProvider.Instance;

       public static readonly CzechTuristWinterMapProvider CzechTuristWinterMap = CzechTuristWinterMapProvider.Instance;
       public static readonly CzechHistoryMapProvider CzechHistoryMap = CzechHistoryMapProvider.Instance;
       public static readonly CzechGeographicMapProvider CzechGeographicMap = CzechGeographicMapProvider.Instance;

       public static readonly ArcGIS_Imagery_World_2D_MapProvider ArcGIS_Imagery_World_2D_Map = ArcGIS_Imagery_World_2D_MapProvider.Instance;
       public static readonly ArcGIS_ShadedRelief_World_2D_MapProvider ArcGIS_ShadedRelief_World_2D_Map = ArcGIS_ShadedRelief_World_2D_MapProvider.Instance;
       public static readonly ArcGIS_StreetMap_World_2D_MapProvider ArcGIS_StreetMap_World_2D_Map = ArcGIS_StreetMap_World_2D_MapProvider.Instance;
       public static readonly ArcGIS_Topo_US_2D_MapProvider ArcGIS_Topo_US_2D_Map = ArcGIS_Topo_US_2D_MapProvider.Instance;
       public static readonly ArcGIS_World_Physical_MapProvider ArcGIS_World_Physical_Map = ArcGIS_World_Physical_MapProvider.Instance;
       public static readonly ArcGIS_World_Shaded_Relief_MapProvider ArcGIS_World_Shaded_Relief_Map = ArcGIS_World_Shaded_Relief_MapProvider.Instance;
       public static readonly ArcGIS_World_Street_MapProvider ArcGIS_World_Street_Map = ArcGIS_World_Street_MapProvider.Instance;
       public static readonly ArcGIS_World_Terrain_Base_MapProvider ArcGIS_World_Terrain_Base_Map = ArcGIS_World_Terrain_Base_MapProvider.Instance;
       public static readonly ArcGIS_World_Topo_MapProvider ArcGIS_World_Topo_Map = ArcGIS_World_Topo_MapProvider.Instance;
       public static readonly ArcGIS_DarbAE_Q2_2011_NAVTQ_Eng_V5_MapProvider ArcGIS_DarbAE_Q2_2011_NAVTQ_Eng_V5_Map = ArcGIS_DarbAE_Q2_2011_NAVTQ_Eng_V5_MapProvider.Instance;

       public static readonly SwissTopoProvider SwissMap = SwissTopoProvider.Instance;

       public static readonly SwedenMapProvider SwedenMap = SwedenMapProvider.Instance;
       public static readonly SwedenMapProviderAlt SwedenMapAlternative = SwedenMapProviderAlt.Instance;

       public static readonly UMPMapProvider UMPMap = UMPMapProvider.Instance;
        //*/
        public static readonly CustomMapProvider CustomMap = CustomMapProvider.Instance;

#if SQLite && !MONO
        public static readonly MBTilesMapProvider MBTilesMap = MBTilesMapProvider.Instance;
#endif

        /// <summary>
        ///     get all instances of the supported providers
        /// </summary>
        public static List<GMapProvider> List
        {
            get;
        }

        //public static OpenStreetMapGraphHopperProvider OpenStreetMapGraphHopperProvider => openStreetMapGraphHopperProvider;

        static Dictionary<Guid, GMapProvider> Hash;

        public static GMapProvider TryGetProvider(Guid id)
        {
            GMapProvider ret;

            if (Hash.TryGetValue(id, out ret))
            {
                return ret;
            }

            return null;
        }

        static Dictionary<int, GMapProvider> DbHash;

        public static GMapProvider TryGetProvider(int dbId)
        {
            GMapProvider ret;

            if (DbHash.TryGetValue(dbId, out ret))
            {
                return ret;
            }

            return null;
        }

        public static GMapProvider TryGetProvider(string providerName)
        {
            if (List.Exists(x => x.Name == providerName))
            {
                return List.Find(x => x.Name == providerName);
            }
            else
            {
                return null;
            }
        }
    }

    /// <summary>
    ///     base class for each map provider
    /// </summary>
    public abstract class GMapProvider
    {
        /// <summary>
        ///     unique provider id
        /// </summary>
        public abstract Guid Id
        {
            get;
        }

        /// <summary>
        ///     provider name
        /// </summary>
        public abstract string Name
        {
            get;
        }

        /// <summary>
        ///     provider projection
        /// </summary>
        public abstract PureProjection Projection
        {
            get;
        }

        /// <summary>
        ///     provider overlays
        /// </summary>
        public abstract GMapProvider[] Overlays
        {
            get;
        }

        /// <summary>
        ///     gets tile image using implemented provider
        /// </summary>
        /// <param name="pos"></param>
        /// <param name="zoom"></param>
        /// <returns></returns>
        public abstract PureImage GetTileImage(GPoint pos, int zoom);

        static readonly List<GMapProvider> MapProviders = new List<GMapProvider>();

        protected GMapProvider()
        {
            using (var hashProvider = SHA1.Create())
            {
                DbId = Math.Abs(BitConverter.ToInt32(hashProvider.ComputeHash(Id.ToByteArray()), 0));
            }

            if (MapProviders.Exists(p => p.Id == Id || p.DbId == DbId))
            {
                throw new Exception("such provider id already exists, try regenerate your provider guid...");
            }

            MapProviders.Add(this);
        }

        static GMapProvider()
        {
            WebProxy = EmptyWebProxy.Instance;
        }

        /// <summary>
        ///     was provider initialized
        /// </summary>
        public bool IsInitialized
        {
            get;
            internal set;
        }

        /// <summary>
        ///     called before first use
        /// </summary>
        public virtual void OnInitialized()
        {
            // nice place to detect current provider version
        }

        /// <summary>
        ///     id for database, a hash of provider guid
        /// </summary>
        public readonly int DbId;

        /// <summary>
        ///     area of map
        /// </summary>
        public RectLatLng? Area;

        /// <summary>
        ///     minimum level of zoom
        /// </summary>
        public int MinZoom;

        /// <summary>
        ///     maximum level of zoom
        /// </summary>
        public int? MaxZoom = 17;

        /// <summary>
        ///     proxy for net access
        /// </summary>
        public static IWebProxy WebProxy;

        /// <summary>
        ///     Connect trough a SOCKS 4/5 proxy server
        /// </summary>
        public static bool IsSocksProxy = false;

        /// <summary>
        ///     NetworkCredential for tile http access
        /// </summary>
        public static ICredentials Credential;

        /// <summary>
        ///     Gets or sets the value of the User-agent HTTP header.
        ///     It's pseudo-randomized to avoid blockages...
        /// </summary>
        public static string UserAgent = string.Format(
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64; rv:{0}.0) Gecko/20100101 Firefox/{0}.0",
            Stuff.Random.Next((DateTime.Today.Year - 2012) * 10 - 10, (DateTime.Today.Year - 2012) * 10));

        /// <summary>
        ///     timeout for provider connections
        /// </summary>
        public static int TimeoutMs = 5 * 1000;

        /// <summary>
        ///     Time to live of cache, in hours. Default: 240 (10 days).
        /// </summary>
        public static int TTLCache = 240;

        /// <summary>
        ///     Gets or sets the value of the Referer HTTP header.
        /// </summary>
        public string RefererUrl = string.Empty;

        public string Copyright = string.Empty;

        /// <summary>
        ///     true if tile origin at BottomLeft, WMS-C
        /// </summary>
        public bool InvertedAxisY = false;

        public static string LanguageStr
        {
            get;
            private set;
        } = "en";

        static LanguageType _language = LanguageType.English;

        /// <summary>
        ///     map language
        /// </summary>
        public static LanguageType Language
        {
            get
            {
                return _language;
            }
            set
            {
                _language = value;
                LanguageStr = Stuff.EnumToString(Language);
            }
        }

        /// <summary>
        ///     to bypass the cache, set to true
        /// </summary>
        public bool BypassCache = false;

        /// <summary>
        ///     internal proxy for image management
        /// </summary>
        public static PureImageProxy TileImageProxy = DefaultImageProxy.Instance;

        static readonly string requestAccept = "*/*";
        static readonly string responseContentType = "image";

        protected virtual bool CheckTileImageHttpResponse(HttpResponseMessage response)
        {
            // some tile servers answer with application/octet-stream,
            // the image proxy validates the real content anyway
            var mediaType = response.Content?.Headers?.ContentType?.MediaType;
            return mediaType == null ||
                   mediaType.Contains(responseContentType) ||
                   mediaType.Contains("octet-stream");
        }

        string _authorization = string.Empty;

        /// <summary>
        ///     http://blog.kowalczyk.info/article/at3/Forcing-basic-http-authentication-for-HttpWebReq.html
        /// </summary>
        /// <param name="userName"></param>
        /// <param name="userPassword"></param>
        public void ForceBasicHttpAuthentication(string userName, string userPassword)
        {
            _authorization = "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes(userName + ":" + userPassword));
        }

        /// <summary>
        ///     last chance to add custom headers to a request before it is sent
        /// </summary>
        protected virtual void InitializeRequest(HttpRequestMessage request) { }

        #region -- http client (UWP) --

        static readonly object HttpClientLock = new object();
        static HttpClient _httpClient;
        static IWebProxy _httpClientProxy;
        static ICredentials _httpClientCredential;
        static int _httpClientTimeoutMs;

        /// <summary>
        ///     one shared HttpClient, recreated only when proxy, credentials or timeout change
        /// </summary>
        static HttpClient GetHttpClient()
        {
            lock (HttpClientLock)
            {
                if (_httpClient == null ||
                    !ReferenceEquals(_httpClientProxy, WebProxy) ||
                    !ReferenceEquals(_httpClientCredential, Credential) ||
                    _httpClientTimeoutMs != TimeoutMs)
                {
                    var handler = new HttpClientHandler();

                    try
                    {
                        if (handler.SupportsAutomaticDecompression)
                        {
                            handler.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine("HttpClientHandler, AutomaticDecompression: " + ex.Message);
                    }

                    // EmptyWebProxy (the default) means "no custom proxy": leave the system one
                    if (WebProxy != null && !(WebProxy is EmptyWebProxy))
                    {
                        try
                        {
                            // UWP uses the system proxy, a custom one may not be supported
                            handler.Proxy = WebProxy;
                            handler.UseProxy = true;
                        }
                        catch (Exception ex)
                        {
                            Debug.WriteLine("HttpClientHandler, Proxy not supported: " + ex.Message);
                        }
                    }

                    if (Credential != null)
                    {
                        try
                        {
                            handler.Credentials = Credential;
                        }
                        catch (Exception ex)
                        {
                            Debug.WriteLine("HttpClientHandler, Credentials: " + ex.Message);
                        }
                    }

                    // TimeoutMs was the connect timeout of HttpWebRequest, the whole request gets more time
                    int timeout = TimeoutMs > 0 ? TimeoutMs * 3 : 30 * 1000;

                    // the previous client is not disposed: requests may still be running on it
                    _httpClient = new HttpClient(handler) { Timeout = TimeSpan.FromMilliseconds(timeout) };
                    _httpClientProxy = WebProxy;
                    _httpClientCredential = Credential;
                    _httpClientTimeoutMs = TimeoutMs;
                }

                return _httpClient;
            }
        }

        sealed class HttpResult
        {
            public HttpStatusCode StatusCode;
            public string ReasonPhrase;
            public bool IsSuccess;
            public bool ContentOk;
            public byte[] Data;
        }

        HttpRequestMessage CreateRequest(string url)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, url);

            if (!string.IsNullOrEmpty(UserAgent))
            {
                request.Headers.TryAddWithoutValidation("User-Agent", UserAgent);
            }

            request.Headers.TryAddWithoutValidation("Accept", requestAccept);

            if (!string.IsNullOrEmpty(RefererUrl))
            {
                request.Headers.TryAddWithoutValidation("Referer", RefererUrl);
            }

            if (!string.IsNullOrEmpty(_authorization))
            {
                request.Headers.TryAddWithoutValidation("Authorization", _authorization);
            }

            InitializeRequest(request);

            return request;
        }

        /// <summary>
        ///     blocking GET, meant for the tile loader threads (never call it on the UI thread)
        /// </summary>
        HttpResult HttpGet(string url, bool checkImage)
        {
            var client = GetHttpClient();

            // Task.Run: no SynchronizationContext inside, so blocking on it can't deadlock
            return Task.Run(async () =>
            {
                using (var request = CreateRequest(url))
                using (var response = await client.SendAsync(request).ConfigureAwait(false))
                {
                    var result = new HttpResult
                    {
                        StatusCode = response.StatusCode,
                        ReasonPhrase = response.ReasonPhrase,
                        IsSuccess = response.IsSuccessStatusCode
                    };

                    result.ContentOk = !checkImage || CheckTileImageHttpResponse(response);

                    if (response.Content != null && (result.ContentOk || !checkImage))
                    {
                        result.Data = await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
                    }

                    return result;
                }
            }).GetAwaiter().GetResult();
        }

        #endregion

        protected PureImage GetTileImageUsingHttp(string url)
        {
            PureImage ret = null;

            var result = HttpGet(url, true);

            if (!result.IsSuccess)
            {
                // same text as HttpWebRequest, Core looks for "(404) Not Found" to skip missing zoom levels
                throw new HttpRequestException(string.Format("The remote server returned an error: ({0}) {1}. {2}",
                    (int)result.StatusCode,
                    result.ReasonPhrase,
                    url));
            }

            if (!result.ContentOk)
            {
                Debug.WriteLine("CheckTileImageHttpResponse[false]: " + url);
                return null;
            }

            if (result.Data != null && result.Data.Length > 0)
            {
                Debug.WriteLine("Response[" + result.Data.Length + " bytes]: " + url);

                var data = new MemoryStream(result.Data, 0, result.Data.Length, false, true);

                ret = TileImageProxy.FromStream(data);

                if (ret != null)
                {
                    data.Position = 0;
                    ret.Data = data;
                }
                else
                {
                    Debug.WriteLine("GetTileImageUsingHttp: response is not an image: " + url);
                    data.Dispose();
                }
            }

            return ret;
        }

        protected string GetContentUsingHttp(string url)
        {
            try
            {
                var result = HttpGet(url, false);

                // like before, the body is returned even on http errors (error messages of the apis)
                if (result.Data != null)
                {
                    return Encoding.UTF8.GetString(result.Data, 0, result.Data.Length);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("GetContentUsingHttp: " + ex.Message + " - " + url);
            }

            return string.Empty;
        }

        /// <summary>
        ///     use at your own risk, storing tiles in files is slow and hard on the file system
        /// </summary>
        /// <param name="fileName"></param>
        /// <returns></returns>
        protected virtual PureImage GetTileImageFromFile(string fileName)
        {
            return GetTileImageFromArray(File.ReadAllBytes(fileName));
        }

        protected virtual PureImage GetTileImageFromArray(byte[] data)
        {
            return TileImageProxy.FromArray(data);
        }

        protected static int GetServerNum(GPoint pos, int max)
        {
            return (int)(pos.X + 2 * pos.Y) % max;
        }

        public override int GetHashCode()
        {
            return DbId;
        }

        public override bool Equals(object obj)
        {
            if (obj is GMapProvider)
            {
                return Id.Equals((obj as GMapProvider).Id);
            }

            return false;
        }

        public override string ToString()
        {
            return Name;
        }
    }

    /// <summary>
    ///     represents empty provider
    /// </summary>
    public class EmptyProvider : GMapProvider
    {
        public static readonly EmptyProvider Instance;

        EmptyProvider()
        {
            MaxZoom = null;
        }

        static EmptyProvider()
        {
            Instance = new EmptyProvider();
        }

        #region GMapProvider Members

        public override Guid Id
        {
            get
            {
                return Guid.Empty;
            }
        }

        public override string Name
        {
            get;
        } = "None";

        readonly MercatorProjection _projection = MercatorProjection.Instance;

        public override PureProjection Projection
        {
            get
            {
                return _projection;
            }
        }

        public override GMapProvider[] Overlays
        {
            get
            {
                return null;
            }
        }

        public override PureImage GetTileImage(GPoint pos, int zoom)
        {
            return null;
        }

        #endregion
    }

    public sealed class EmptyWebProxy : IWebProxy
    {
        public static readonly EmptyWebProxy Instance = new EmptyWebProxy();

        public ICredentials Credentials
        {
            get;
            set;
        }

        public Uri GetProxy(Uri uri)
        {
            return uri;
        }

        public bool IsBypassed(Uri uri)
        {
            return true;
        }
    }
}
