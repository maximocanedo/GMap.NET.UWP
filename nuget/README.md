# GMap.NET.UWP

Control de mapa [GMap.NET](https://github.com/judero01col/GMap.NET) adaptado a **UWP**: Windows 10 y **Windows 10 Mobile** (ARM).

- Teselas de OpenStreetMap, Esri/ArcGIS y otros proveedores de GMap.NET.
- Caché SQLite: los mapas ya vistos se pueden ver offline, y hay precarga de zonas.
- Marcadores con cualquier elemento XAML, rutas y polígonos.
- Arrastre con inercia, pellizco, doble toque y rueda del mouse; rotación y zoom fraccional.

## Uso

```xml
<Page xmlns:gmap="using:GMap.NET.WindowsPresentation">
    <gmap:GMapControl x:Name="Map" />
</Page>
```

```csharp
using GMap.NET;
using GMap.NET.MapProviders;
using GMap.NET.WindowsPresentation;

GMapProvider.UserAgent = "MiApp/1.0 (contacto@ejemplo.com)"; // obligatorio para OpenStreetMap
Map.MapProvider = GMapProviders.OpenStreetMap;
Map.Position = new PointLatLng(-34.6037, -58.3816);
Map.Zoom = 13;

Map.Markers.Add(new GMapMarker(Map.Position)
{
    Shape = new Windows.UI.Xaml.Shapes.Ellipse { Width = 16, Height = 16, Fill = new SolidColorBrush(Colors.Red) },
    Offset = new Windows.Foundation.Point(-8, -8)
});
```

## Requisitos

- Windows 10 1607 (14393) o posterior; Windows 10 Mobile 1607 o posterior.
- Capacidad `internetClient` en el manifiesto de la app.
- **Windows 10 Mobile:** compilar la app en **Release | ARM**. El caché usa SQLite nativo, que necesita el runtime `Microsoft.VCLibs.140.00`.

## Atribución y condiciones de uso

Cada proveedor de mapas tiene sus propias condiciones. OpenStreetMap exige mostrar "© OpenStreetMap contributors", un User-Agent propio y no descargar zonas en masa. Esri exige su atribución. Google y Bing pueden requerir claves y prohibir el acceso directo a sus teselas. El uso es responsabilidad de cada app.

## Licencia

Igual que GMap.NET; ver LICENSE.txt. Basado en el trabajo de los autores de GMap.NET.
