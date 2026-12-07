# Decisiones técnicas

## Stock a prueba de comandas simultáneas

Dos personas generando una comanda a la vez no pueden dejar el stock mal. El stock se valida adentro de la transacción y lleva un token de concurrencia: si alguien lo cambia entre la lectura y el guardado, EF lo detecta y la operación se reintenta con el valor nuevo. Los tests lo simulan con un segundo contexto que cambia el stock justo antes del guardado.

## Un solo reloj con la hora de Argentina

Un servidor en la nube corre en UTC, tres horas adelantado. Toda la aplicación pregunta la hora a un `TimeProvider` en lugar de usar `DateTime.Now`, y los tests lo reemplazan por un reloj falso para simular, por ejemplo, las 23:30 de Argentina cuando en UTC ya es el día siguiente.

## La lógica en servicios

La lógica de negocio vive en `Services/`, con interfaces e inyección de dependencias; los controladores son delgados. Los servicios críticos (comandas y stock) están cubiertos por tests. Son **223** en total, corren en cada push y, entre otras cosas, verifican paridad con el sistema original, los permisos de cada pantalla y que los PDF se dibujen.

## Sectores y comensales como en una cocina de catering

El modelo sigue cómo se trabaja de verdad. Una persona puede cubrir varios sectores (el cocinero del plato principal tiene ayudantes que hacen las guarniciones y los opcionales), así que la relación es de muchos a muchos, con la tabla `PersonasSectores`. La migración copia lo que ya había antes de borrar la columna vieja, y se probó hacia arriba y hacia abajo con datos.

Al armar la comanda se puede cambiar quién hace cada receta (por defecto, el primero que cubre su sector) y para cuántos comensales. No todos eligen todo, así que cada receta tiene su estimado; si no se carga, se sugiere la parte que suele elegirla (`PorcentajeEleccion`) de los que ingresaron hoy, redondeada para arriba. Ese estimado define las cantidades, el stock que se descuenta, la revisión de faltantes y las porciones guardadas en la comanda.

## Sin claves en el repositorio

La clave del administrador inicial sale de `DefaultAdmin:Password` (user-secrets o variable de entorno) y, si falta, la aplicación no arranca.

## Una base de demostración reproducible

Docker Compose levanta la aplicación con su propia base de SQL Server, y un script de datos de ejemplo (`scripts/Datos_Demo_MVC.sql`) la llena con 32 ingredientes, 10 recetas con su procedimiento y 7 responsables repartidos en los sectores.

## La migración desde WinForms

El proyecto nació como TPI académico en WinForms (.NET Framework, 3 capas, ADO.NET y stored procedures). La migración a ASP.NET Core MVC se hizo en fases (esqueleto, CRUDs, núcleo, cocina, soporte y cierre). La bitácora de esa migración, una guía por commit, quedó en el historial del repositorio.

Además de trasladar la funcionalidad, se corrigieron limitaciones del diseño original, como la trazabilidad completa del stock mediante movimientos auditados. Más adelante se quitaron el costeo, los proveedores y los precios: el sistema se centra en las recetas, el stock y sus movimientos.

`scripts/` conserva la base de datos y la lógica del sistema original. Se mantiene como documentación: fue la referencia contra la que se verificó cada servicio reescrito en C# (por ejemplo, el consumo de stock replica `trg_ConsumirStockComanda`).

## Estructura del proyecto

```
app/Recetario/
├─ Recetario-MVC/          la aplicación: controladores, servicios, datos, vistas
└─ Recetario-MVC.Tests/    los tests de xUnit
docs/                      capturas y documentación
scripts/                   la base y la lógica del sistema original, y los datos de demostración
docker-compose.yml         la aplicación y su base, con un comando
```
