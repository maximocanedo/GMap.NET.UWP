# GMap.NET.Core para UWP / Windows 10 Mobile — cambios

Los archivos originales están en `_backup_original_uwp.zip`.

## Por qué no andaba

1. **No se dibujaba ninguna tesela.** `GMapControl` heredaba de `ItemsControl` sin plantilla (no hay `Generic.xaml`), así que `MapCanvas` siempre era `null` y `DrawTiles()` salía en la primera línea.
2. **Bloqueos e imágenes nulas.** `GMapImageProxy` y `UWPImageProxy` creaban el `BitmapImage` desde los hilos de carga con `Dispatcher.RunAsync(...).Wait()`. Con una lambda `async`, `Wait()` vuelve en el primer `await`, así que la imagen salía `null`, y desde el hilo de UI eso se cuelga.
3. **Redibujado sin fin.** `InvalidateVisual()` volvía a activar `Core.Refresh`, lo que hacía que el invalidador redibujara sin parar (~9 veces por segundo), con el gasto de batería que eso trae en un teléfono.
4. El mapa solo se arrastraba con el **botón derecho**: en el teléfono no se movía y no había pellizco para hacer zoom.
5. `DrawTiles` descargaba cada tesela por su cuenta, por fuera del `Core`, y nunca borraba las viejas.
6. `Task.Delay(n);` sin `await` en varios lugares (reintentos, cola de caché, precarga): no esperaba nada.
7. En el caché se guardaba `TryGetBuffer().Array`, es decir el buffer entero con ceros al final, no los bytes de la imagen.
8. Después de 5 minutos sin actividad, los hilos de carga terminaban pero seguían contados en `_gThreadPool`, y el mapa dejaba de cargar.
9. La base SQLite no tenía índices (cada búsqueda recorría la tabla entera), `ATTACH` con varias sentencias solo corría la primera y exportar no copiaba los datos de las teselas.
10. `System.Data.SQLite` y `Microsoft.Data.Sqlite 2.x` no tienen ensamblados para UWP (se resolvían vacíos), y faltaban las directivas de .NET Native (las compilaciones Release del teléfono pierden la reflexión).

## Qué se hizo

- **`UWP/GMapControl.cs`**, reescrito. Es un `UserControl` armado por código, así que no necesita plantilla. Las teselas salen de la matriz del `Core` y no se descargan de nuevo. Mientras carga el nivel nuevo muestra el nivel anterior escalado. Usa manipulaciones táctiles: arrastre con inercia, pellizco, doble toque y rueda del mouse. También soporta rotación (`Bearing`), zoom fraccional (`ScaleMode`) y marcadores en una capa aparte que no se escala ni se rota.
- **`UWP/GMapImage.cs`**: la tesela guarda solo los bytes y se decodifica en el hilo de UI cuando se muestra. Antes de guardarla se verifica que sea una imagen (PNG, JPEG, etc.), así no se guardan páginas de error HTML en el caché.
- **`GMapProvider`**: usa `HttpClient` compartido con timeout en lugar de `WebRequest`.
- OSM usa `tile.openstreetmap.org`, porque los subdominios a/b/c están obsoletos.
- Se corrigieron el caché SQLite, los hilos de carga y los `Task.Delay`, y se agregó `rd.xml`.
- **`TilePrefetcher`**: ahora usa `Task`/`CancellationToken`, entra en la pantalla del teléfono y se cancela con el botón Atrás.

## Uso

```xml
<Page xmlns:gmap="using:GMap.NET.WindowsPresentation" ...>
    <gmap:GMapControl x:Name="Map" />
</Page>
```

```csharp
GMap.NET.MapProviders.GMapProvider.UserAgent = "MiApp/1.0 (mi@correo)"; // exigido por OSM
Map.MapProvider = GMap.NET.MapProviders.GMapProviders.OpenStreetMap;
Map.Position = new GMap.NET.PointLatLng(-34.6037, -58.3816);
Map.Zoom = 13;

var pin = new GMapMarker(Map.Position)
{
    Shape = new Windows.UI.Xaml.Shapes.Ellipse { Width = 16, Height = 16, Fill = new SolidColorBrush(Colors.Red) },
    Offset = new Windows.Foundation.Point(-8, -8)
};
Map.Markers.Add(pin);
// pin.Position = ...  se puede cambiar desde cualquier hilo (por ejemplo, el GPS)
```

Al salir de la página para siempre llamá `Map.Dispose()`.

## Notas

- **Mínimo W10M:** `TargetPlatformMinVersion` debe quedar en 10.0.15063 o menos. El último W10M (1709 / 15254) expone el contrato de la 15063.
- **OSM:** su política de uso pide un User-Agent propio. El que viene por defecto imita a Firefox y puede ser bloqueado.
- Google y Bing dependen de claves o versiones que cambian, y no se probaron.
- MBTiles y la importación de caché solo pueden abrir archivos dentro de las carpetas de la app (`LocalFolder` / `TemporaryFolder`).
- `GMap.NET.Core (2).csproj` está en la misma carpeta y comparte `obj/` con el proyecto principal: no lo cargues en la misma solución.
