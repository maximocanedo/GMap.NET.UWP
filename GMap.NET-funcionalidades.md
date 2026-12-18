# GMap.NET: funcionalidades

GMap.NET es una librería .NET libre y de código abierto para mostrar mapas de teselas, con caché local, marcadores, rutas y polígonos, y servicios de geocodificación y ruteo. Se divide en un **núcleo** (`GMap.NET.Core`), que es independiente de la interfaz, y en **controles** para WinForms (`GMap.NET.WindowsForms`) y WPF (`GMap.NET.WindowsPresentation`).

Esta lista describe la versión "normal" (rama 2.x para .NET Framework / .NET).

---

## 1. Proveedores de mapas (teselas)

| Familia | Proveedores |
|---|---|
| **OpenStreetMap** | OpenStreetMap, OpenCycleMap, OpenCycle Landscape, OpenCycle Transport, OpenSeaMap (capa náutica), OSM Surfer / Surfer Terrain, MapQuest (calles, satélite, híbrido), OpenStreet4UMap, OSM GraphHopper |
| **Google** | Mapa, Satélite, Híbrido, Relieve; variantes China y Corea |
| **Bing** | Mapa, Satélite, Híbrido, Ordnance Survey (Reino Unido) |
| **ArcGIS / Esri** | World Street, World Topo, World Imagery, Shaded Relief, Physical, Terrain Base, StreetMap 2D, Topo US, Imagery 2D, DarbAE |
| **Yandex** | Mapa, Satélite, Híbrido |
| **HERE (Nokia)** | Mapa, Satélite, Híbrido, Relieve |
| **NearMap** | Mapa, Satélite, Híbrido |
| **Regionales** | República Checa (mapy.cz: varias capas, actuales y antiguas), Lituania (maps.lt: mapa, ortofoto, relieve, 3D, TOP50), Letonia, España, Suecia, Suiza (SwissTopo), Turquía, UMP (Polonia), WikiMapia |
| **Genéricos** | `CustomMapProvider` (cualquier URL con `{x}/{y}/{z}`), WMS (MapBender), **MBTiles** (archivos offline) |
| **Retirados** | Yahoo, CloudMade (sus servicios ya no existen) |

Otras características de los proveedores:
- **Capas superpuestas**: un proveedor puede componerse de varias capas, por ejemplo satélite + rótulos.
- **Idioma** de los rótulos (`GMapProvider.Language`).
- **Zoom mínimo/máximo y área** de cada proveedor.
- **Ejes invertidos** (origen abajo a la izquierda, WMS-C).
- **User-Agent, Referer, autenticación básica, credenciales y proxy** configurables.
- **Timeout** de conexión y **TTL** del caché.
- Lista de todos los proveedores (`GMapProviders.List`) y búsqueda por Guid, id o nombre.

## 2. Proyecciones

Mercator (Web Mercator), Mercator de Yandex (elipsoidal), Plate Carrée (y variantes DarbAE y Pergo), LKS-94 (Lituania, y su versión de relieve), LKS-92 (Letonia), SWEREF99 TM (Suecia), SwissTopo (CH1903), MapyCZ.

Cálculos incluidos: distancia entre puntos (km), rumbo, resolución en metros por píxel, conversiones entre lat/lng, píxeles y número de tesela, y lista de teselas de un área.

## 3. Caché

- **Caché en memoria** de teselas, con tamaño configurable.
- **Caché persistente**:
  - **SQLite** (archivo `.gmdb`, el predeterminado),
  - MS SQL Server Compact,
  - MS SQL Server,
  - MySQL,
  - PostgreSQL.
- **Caché primario y secundario** (por ejemplo, local más un servidor compartido).
- **Modos de acceso**: `ServerOnly`, `ServerAndCache` y `CacheOnly` (offline).
- **Escritura en segundo plano** con cola, opción de no escribir mientras se lee (`CacheOnIdleRead`) y de escribir sin pausas (`BoostCacheEngine`).
- **Exportar e importar** `.gmdb`, **optimizar** (vacuum), **borrar teselas viejas** (`DeleteOlderThan`) y adjuntar varias bases a la vez.
- **Caché de URLs** para respuestas de geocodificación, rutas, direcciones y lugares.
- **Precarga de áreas** (`TilePrefetcher`): descarga todas las teselas de una zona y un zoom para uso offline.
- **Servidor de teselas HTTP** (`EnableTileHost`): sirve el caché a otras aplicaciones.

## 4. Servicios (además de las teselas)

- **Geocodificación**: dirección → coordenadas, y **geocodificación inversa**: coordenadas → dirección (`Placemark`). Proveedores: Google, OpenStreetMap (Nominatim), Bing.
- **Ruteo** entre dos puntos o direcciones: Google, OSRM (OpenStreetMap), GraphHopper, Bing. Opciones: evitar autopistas, a pie.
- **Indicaciones paso a paso** (`GDirections`): Google.
- **Roads** (ajustar puntos a la calle): Google.
- **GPX**: leer, escribir y exportar tracks.
- **Registro GPS** (`GpsLog`) y lectura de rutas desde la base de GPS de Windows Mobile.
- **Proxy**: HTTP, SOCKS 4/5 y credenciales.

## 5. Controles (WinForms y WPF)

### Navegación
- Arrastrar el mapa con el mouse (botón configurable, `DragButton`).
- **Zoom con la rueda**, centrado en el mouse, con o sin recentrar, o en el centro de la vista (`MouseWheelZoomType`); rueda invertida opcional.
- **Táctil**: arrastre y pellizco (WPF, `MultiTouchEnabled`).
- **Teclado**: flechas y +/− (WinForms).
- Zoom mínimo y máximo, **zoom fraccional** con escalado (WPF, `ScaleMode`).
- **Rotación** del mapa (`Bearing`).
- **Selección rectangular** (Alt + arrastre) con zoom a la selección y evento `OnSelectionChange`.
- `SetZoomToFitRect`, `ZoomAndCenterMarkers`, `ZoomAndCenterRoutes` / `Polygons` (WinForms), y `SetPositionByKeywords` (centra el mapa geocodificando un texto).
- `ReloadMap`, varios mapas a la vez.

### Superposiciones
- **Overlays / capas** (`GMapOverlay`, WinForms): grupos de marcadores, rutas y polígonos que se muestran u ocultan juntos.
- **Marcadores**:
  - WinForms: iconos predefinidos (`GMarkerGoogle` con varios colores, cruz, flecha) o un bitmap propio, con **tooltips** (siempre, al pasar el mouse o nunca), modo de dibujo y offset.
  - WPF: cualquier `UIElement` como forma, con offset y ZIndex.
- **Rutas** (`GMapRoute`): con distancia, estilo de línea y eventos de clic.
- **Polígonos** (`GMapPolygon`): con relleno, borde y `IsInside(punto)`.
- **Eventos de marcadores, rutas y polígonos**: clic, doble clic, entrar y salir (WinForms).
- Marcadores arrastrables (en el demo).

### Dibujo y aspecto
- Mostrar teselas de un nivel inferior mientras carga (`FillEmptyTiles`).
- Texto y color para las teselas vacías (`EmptyTileText` / `EmptyTileColor`), color del fondo y de la grilla.
- **Grilla de teselas** con números (`ShowTileGridLines`), para depurar.
- **Cruz central** (`ShowCenter`) y **líneas guía** (`HelperLineOption`).
- **Escala** en pantalla (`MapScaleInfoEnabled`, WinForms).
- **Texto de copyright** del proveedor, dibujado en el mapa.
- Modo "virtual size" y control de cuántos niveles se guardan en memoria (`LevelsKeepInMemory`).
- **Exportar la vista a imagen** (`ToImage` / `ToImageSource`).

### Diálogos y utilidades
- Diálogos para **exportar e importar** el caché (`ShowExportDialog` / `ShowImportDialog`).
- **Prefetcher** con barra de progreso.
- Conversión de coordenadas: `FromLocalToLatLng` y `FromLatLngToLocal`.

### Eventos del mapa
`OnPositionChanged`, `OnMapZoomChanged`, `OnMapDrag`, `OnMapTypeChanged`, `OnTileLoadStart`, `OnTileLoadComplete`, `OnEmptyTileError`, `OnSelectionChange`, `OnMarkerClick` / `Enter` / `Leave`, `OnRouteClick`, `OnPolygonClick` (y equivalentes).
