# GMap.NET: versión normal vs. versión UWP / Windows 10 Mobile

Esta comparación cruza la lista de `GMap.NET-funcionalidades.md` con lo que tiene este port (`GMap.NET.Core` + carpeta `UWP/`), según el código actual.

**Referencias**
- ✅ Incluida. En las marcadas "probada" se vio funcionar en la app de prueba.
- ⚠️ Está en el código pero tiene límites o no se probó en UWP.
- ❌ No está en la versión UWP.

---

## 1. Proveedores de mapas

| Funcionalidad | UWP | Nota |
|---|---|---|
| OpenStreetMap | ✅ probada | Usa `tile.openstreetmap.org` (sin subdominios a/b/c). OSM exige un `UserAgent` propio. |
| Esri / ArcGIS (calles, topográfico, satélite) | ✅ probada | La capa satélite se pasó a `World_Imagery` porque `ESRI_Imagery_World_2D` fue retirada. |
| Otros ArcGIS (relieve, físico, etc.) | ⚠️ | Compilan pero no están probados. |
| Google (todas las variantes) | ⚠️ | Compila (se arregló la clave TripleDES que hacía fallar al inicio). Sin probar; Google cambia versiones y condiciones de uso. |
| Bing | ⚠️ | Compila; necesita clave de Bing Maps. Sin probar. |
| Yandex, HERE, NearMap | ⚠️ | Compilan, sin probar (HERE y NearMap requieren cuenta o clave). |
| Regionales (Chequia, Lituania, Letonia, España, Suecia, Suiza, Turquía, UMP, WikiMapia) | ⚠️ | Compilan, sin probar. |
| `CustomMapProvider` / WMS | ✅ | Sin cambios. |
| MBTiles (offline) | ⚠️ | Funciona solo con archivos dentro de las carpetas de la app (`LocalFolder`); usa una conexión de solo lectura con lock. |
| Yahoo, CloudMade | ❌ | Archivos vacíos (igual que en la versión normal: los servicios no existen más). |
| Capas superpuestas, idioma, zoom y área por proveedor, ejes invertidos | ✅ | Sin cambios en el núcleo. |
| User-Agent, Referer, autenticación básica, credenciales | ✅ | Por `HttpClient`. |
| Proxy personalizado (`WebProxy`) | ⚠️ | UWP usa el proxy del sistema; se intenta asignar el propio, pero la plataforma puede no aceptarlo. |
| Timeout | ✅ | Toda la petición tiene 3 × `TimeoutMs`. |
| `GMapProviders.List` completa | ⚠️ | En `GMapProvider.cs` hay un bloque comentado (ArcGIS, Chequia, Lituania, etc.), que no aparece en la lista. Se usan con `XxxProvider.Instance`. |

## 2. Proyecciones

| Funcionalidad | UWP | Nota |
|---|---|---|
| Todas las proyecciones (Mercator, Yandex, Plate Carrée, LKS, SWEREF99, SwissTopo, MapyCZ) | ✅ | Mercator probada; el resto sin cambios. |
| Distancia, rumbo, resolución, conversiones, lista de teselas de un área | ✅ | La distancia se usa en la app de prueba. |

## 3. Caché

| Funcionalidad | UWP | Nota |
|---|---|---|
| Caché en memoria | ✅ probada | |
| SQLite (`.gmdb`) | ✅ probada | Usa `sqlite-net-pcl` (corre en W10M ARM). Se agregaron índices y busy timeout. En `LocalFolder\GMap.NET`. |
| MS SQL CE, MS SQL Server, MySQL, PostgreSQL | ❌ | No hay drivers para UWP. MSSQL se vació; CE, MySQL y PostgreSQL solo compilan con otros símbolos. |
| Caché secundario | ⚠️ | La propiedad existe, pero no hay ninguna implementación disponible en UWP para usar. |
| Modos `ServerOnly` / `ServerAndCache` / `CacheOnly` | ✅ | `CacheOnly` está en la app de prueba (menú "Sólo caché"). |
| Escritura en segundo plano | ✅ | Se corrigieron las pausas que no esperaban (`Task.Delay` sin `Wait`). |
| Exportar, importar, optimizar, borrar viejas, adjuntar bases | ✅ | Export/import usan selectores de archivo de UWP (`ShowExportDialogAsync` / `ShowImportDialogAsync`). Exportar ahora copia también los datos. |
| Caché de URLs (rutas, geocodificación) | ⚠️ | Sin cambios; sin probar. |
| Precarga de áreas (`TilePrefetcher`) | ✅ | `ContentDialog` con `StartAsync`, cancelable; se adapta a la pantalla del teléfono. |
| Servidor de teselas HTTP (`EnableTileHost`) | ❌ | Los métodos existen pero no hacen nada (UWP no permite escuchar conexiones así). |

## 4. Servicios

| Funcionalidad | UWP | Nota |
|---|---|---|
| Geocodificación e inversa (OSM Nominatim, Google, Bing) | ⚠️ | El código compila; sin probar. Llamar desde un hilo de fondo (son bloqueantes). |
| Ruteo (OSRM, GraphHopper, Google, Bing) | ⚠️ | Ídem. |
| Indicaciones (`GDirections`), Roads | ⚠️ | Ídem; Google requiere clave. |
| GPX leer, escribir y exportar | ⚠️ | Compila; usa XmlSerializer (cubierto por `rd.xml` para .NET Native). Sin probar. |
| Registro GPS de Windows Mobile (`GetRoutesFromMobileLog`) | ❌ | No existe en el port. Para GPS en UWP se usa `Geolocator` (ver la app de prueba). |
| Proxy SOCKS 4/5 | ❌ | Los archivos del proxy SOCKS están vacíos. |

## 5. Control del mapa (`GMapControl`)

### Navegación

| Funcionalidad | UWP | Nota |
|---|---|---|
| Arrastrar el mapa | ✅ probada | Con dedo o botón izquierdo, **con inercia**. No hay `DragButton` configurable. |
| Zoom con la rueda (centrado en el mouse / vista) | ✅ probada | Respeta `MouseWheelZoomType`. No hay rueda invertida. |
| Pellizco para hacer zoom | ✅ | `MultiTouchEnabled` (activado por defecto). Muestra una vista previa y aplica el zoom al soltar. |
| Doble toque para acercar | ✅ | Nuevo (`DoubleTapZoomEnabled`). |
| Teclado | ❌ | |
| Zoom mínimo y máximo | ✅ | |
| Zoom fraccional (`ScaleMode`) | ✅ | |
| Rotación (`Bearing`) | ✅ | |
| Selección rectangular (Alt + arrastre) | ❌ | Existe la propiedad `SelectedArea` y el evento, pero no hay interacción ni dibujo. |
| `SetZoomToFitRect`, `ZoomAndCenterMarkers`, `GetRectOfAllMarkers` | ✅ | Incluye los puntos de rutas y polígonos. |
| `ZoomAt(zoom, punto)` | ✅ | Nuevo: zoom manteniendo un punto fijo. |
| `SetPositionByKeywords` | ❌ | Se puede geocodificar a mano con el proveedor y asignar `Position`. |
| `ReloadMap`, varios mapas, `Dispose` | ✅ | |

### Superposiciones

| Funcionalidad | UWP | Nota |
|---|---|---|
| Marcadores con cualquier elemento XAML | ✅ probada | Igual que WPF: `Shape`, `Offset` y `ZIndex`. `Position` se puede cambiar **desde cualquier hilo** (probado con el GPS). |
| Iconos predefinidos (`GMarkerGoogle`, etc.) | ❌ | Son solo de WinForms; en UWP se arma el icono con XAML. |
| Tooltips | ⚠️ | No integrados; sirve `ToolTipService.SetToolTip(shape, ...)` de XAML. |
| Overlays / capas (`GMapOverlay`) | ❌ | Como en WPF: una sola colección `Markers`. Se puede ocultar un elemento con su `Visibility`. |
| Rutas (`GMapRoute`) | ✅ probada | Sin propiedad `Distance` en el control; se calcula con `Projection.GetDistance` o con `MapRoute` del núcleo. |
| Polígonos (`GMapPolygon`) | ✅ probada | Arreglado: desaparecían al quedar fuera de pantalla su primer vértice. No tiene `IsInside`. |
| Eventos de clic, entrar y salir de marcadores, rutas y polígonos | ⚠️ | No hay eventos del mapa; se usan los del elemento (`Tapped`, `PointerEntered`...). Rutas y polígonos tienen `IsHitTestVisible = false`. |

### Dibujo y aspecto

| Funcionalidad | UWP | Nota |
|---|---|---|
| Niveles inferiores mientras carga (`FillEmptyTiles`) | ✅ | También al acercar: muestra la tesela anterior escalada. |
| Grilla de teselas (`ShowTileGridLines`) | ✅ probada | |
| Fondo donde no hay teselas | ⚠️ | `EmptyMapBackground` (un color); no hay texto de tesela vacía. |
| Cruz central (`ShowCenter`), líneas guía | ❌ | La app de prueba dibuja su propia cruz. |
| Escala en pantalla | ❌ | |
| Copyright del proveedor dibujado en el mapa | ❌ | Lo agrega la app (OSM y Esri lo exigen). |
| `LevelsKeepInMemory` | ✅ | Por defecto 3 (menos memoria en el teléfono). |
| Virtual size | ❌ | |
| Exportar la vista a imagen | ❌ | Se puede hacer con `RenderTargetBitmap` de UWP. |

### Diálogos, eventos y utilidades

| Funcionalidad | UWP | Nota |
|---|---|---|
| Exportar e importar caché | ✅ | Versiones `async` con `FileSavePicker` / `FileOpenPicker`. |
| Prefetcher | ✅ | |
| `FromLocalToLatLng` / `FromLatLngToLocal` | ✅ probada | Tienen en cuenta zoom fraccional y rotación. |
| `OnPositionChanged`, `OnMapZoomChanged`, `OnMapDrag`, `OnMapTypeChanged`, `OnTileLoadStart`, `OnTileLoadComplete`, `OnEmptyTileError` | ✅ | Llegan siempre en el hilo de UI. |
| `OnSelectionChange` | ⚠️ | Solo se dispara al asignar `SelectedArea` por código. |
| `OnMarkerClick` / `Enter` / `Leave`, `OnRouteClick`, `OnPolygonClick` | ❌ | Ver "Eventos de clic" más arriba. |

---

## Específico de UWP / W10M

- **Sin plantilla XAML**: el control se arma por código, sin `Generic.xaml`.
- **Hilos**: descarga y caché en hilos dedicados; la decodificación de imágenes es asincrónica en el hilo de UI.
- **.NET Native**: incluye `rd.xml`, que conserva la reflexión necesaria en las compilaciones Release.
- **Windows 10 Mobile**: hay que compilar en **Release ARM**. Las VS/SDK nuevos no traen las VCLibs ARM32, así que Debug ARM no corre en el teléfono.
- **Mínimo**: Windows 10 1607 (14393).

## Pendientes posibles (por orden de utilidad)

1. Dibujar el copyright del proveedor y una escala.
2. Eventos de clic en marcadores, rutas y polígonos a nivel del mapa, y `IsInside` para polígonos.
3. `SetPositionByKeywords` asincrónico.
4. Grupos de marcadores (overlays) que se puedan mostrar u ocultar.
5. Exportar la vista a imagen.
6. Selección rectangular.
