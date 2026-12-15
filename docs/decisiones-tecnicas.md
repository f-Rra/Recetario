# Decisiones técnicas

## Stock a prueba de entregas simultáneas

Dos personas moviendo el stock a la vez no pueden dejarlo mal. Al entregar, el stock se valida adentro de la transacción y lleva un token de concurrencia: si alguien lo cambia entre la lectura y el guardado, EF lo detecta y la operación se reintenta con el valor nuevo. Los tests lo simulan con un segundo contexto que cambia el stock justo antes del guardado.

## El stock baja al entregar, y por lo entregado

Antes el stock bajaba al generar la comanda. En la cocina real la mercadería sale de la bodega después, y no siempre es lo calculado, así que la comanda queda **pendiente** hasta que se entrega. Recién ahí se descuenta el stock, y por lo que se entregó de verdad (`CantidadEntregada`), no por lo pedido. Una entrega en cero no deja movimiento, y si no alcanza el stock de algún ingrediente no cambia nada y se informan los faltantes. Generar una comanda no se bloquea por falta de stock: la comandera solo avisa.

La primera versión tenía además un paso de confirmación a la mañana, con los comensales que habían ingresado. Se sacó porque en la operación real no se usa: la comanda se arma el día anterior y no se espera nada más. Por eso lleva la fecha en que se cocina (por defecto, el próximo día hábil) y, si se armó mal, se anula y se vuelve a hacer. El estado es un token de concurrencia para que no se pueda borrar una comanda mientras otra persona la entrega.

Las comandas anteriores a las entregas se migraron como entregadas, con lo pedido como entregado, porque para el sistema ya habían descontado.

## Un perfil para la bodega

El rol **Bodeguero** solo puede abrir sus pantallas, pensadas para el celular: entregar las comandas pendientes y recibir la mercadería, con un tilde y una cantidad por ingrediente, y marcar los sobrantes. Un test recorre todos los controladores y falla si alguna pantalla de la cocina queda abierta al bodeguero, porque un permiso que falta no rompe nada: simplemente deja pasar.

## El stock entra cuando se controla, no cuando se espera

Lo que se espera recibir llega al bodeguero en un papel, y lo que baja del camión no siempre coincide. Por eso cargar un ingreso no toca el stock: entra recién cuando la bodega lo controla, por lo recibido, y lo esperado se conserva al lado para ver las diferencias. Hay que informar todos los renglones (cero es que no vino), y un ingreso controlado no se puede borrar porque su mercadería ya está en el stock. La marca de control es un token de concurrencia: si dos personas confirman el mismo ingreso, la segunda no lo carga otra vez.

## Envases cerrados

Un ingrediente puede tener el tamaño de su envase (`TamanoEnvase`). Los envases cerrados no se abren: si se piden 1,5 kg de un pan rallado de 5 kg, se propone entregar el envase entero, y eso es lo que baja del stock. El pedido queda guardado aparte, así que la diferencia se ve. Los PDF siguen mostrando lo pedido.

## Sobrantes anotados, no stock por ubicación

La idea inicial era llevar stock por ubicación (bodega, cámara, pastelería, estantería), con traslados. Se descartó: lo abierto no entra al inventario y no vuelve a la bodega, así que mantener ese stock obligaba a anotar cada uso en plena cocina, y a las semanas los números no iban a ser ciertos. En su lugar, lo entregado de más queda anotado como sobrante: no suma ni resta stock, solo avisa que está antes de abrir otro envase, y se cierra con un toque cuando se usa o se tira.

## El menú semanal repite la planilla, y la comanda sale de ahí

Se guarda como la planilla: cada receta en su día y su fila, y una celda puede tener varios platos. No guarda cantidades por plato: salen del historial al armar la comanda. «Armar comanda» no genera nada por su cuenta: lleva las recetas a la comandera, con la fecha elegida, para revisarlas (quién las hace, sustituciones) antes de generar. Como los menús se alternan en el mes, una semana se copia a otra vacía. Las fechas viajan en las direcciones como año-mes-día, porque `07/12` se lee distinto según quién lo interprete.

Las ensaladas y los postres que salen todos los días no se cargan en el menú: la receta lleva una marca, la pantalla la muestra en cada día y «Armar comanda» la suma sola. Así no hay que repetirlas semana tras semana. Por ahora el cálculo de faltantes no las cuenta.

## Los faltantes se calculan día por día, con lo que ya está armado

Para saber si el menú de la semana alcanza no sirve comparar el total con el stock: un ingreso que llega el miércoles no ayuda a un plato del martes. Se recorre la semana en orden, sumando a la mañana de cada día lo que se espera recibir y restando lo que piden los platos; el primer día con saldo negativo es el «desde». Para no contar dos veces, una comanda ya armada reemplaza al plato del menú: la pendiente cuenta (su stock todavía no bajó) y la entregada no (ya bajó). Si no hay un ingreso cargado, se muestra cuándo suele llegar el proveedor del ingrediente (su rubro: verdulería lunes y miércoles, secos martes y jueves; carnes y congelados no tienen día fijo, así que ahí no se promete fecha). Las porciones de cada plato son las de su comanda si ya está armada, y si no, las de la última vez en un día parecido; los platos que no tienen ninguna se listan aparte en lugar de inventarles un número.

## El inventario muestra las diferencias antes de ajustar

Contar y ajustar en un mismo paso hace que un error de tipeo termine en el stock. Primero se listan las diferencias (se pueden bajar a Excel, que es como trabaja el administrativo) y recién al confirmarlas se guardan los ajustes. Si el stock cambió mientras se revisaba, se muestran las diferencias actualizadas en lugar de ajustar.

## Los decimales van con coma

Con la cultura es-AR el punto es separador de miles, y .NET lo acepta en cualquier lugar: "1.5" se leía como 15, y en una entrega eso descuenta diez veces más. Un binder propio rechaza el punto salvo cuando agrupa de a tres, en el servidor, para que rija en todos los formularios.

## Un solo reloj con la hora de Argentina

Un servidor en la nube corre en UTC, tres horas adelantado. Toda la aplicación pregunta la hora a un `TimeProvider` en lugar de usar `DateTime.Now`, y los tests lo reemplazan por un reloj falso para simular, por ejemplo, las 23:30 de Argentina cuando en UTC ya es el día siguiente.

## La lógica en servicios

La lógica de negocio vive en `Services/`, con interfaces e inyección de dependencias; los controladores son delgados. Los servicios críticos (comandas y stock) están cubiertos por tests. Son **369** en total, corren en cada push y, entre otras cosas, verifican paridad con el sistema original, el recorrido de las entregas y de los ingresos, los permisos de cada pantalla y que los PDF se dibujen.

## Sectores y porciones como en una cocina de catering

El modelo sigue cómo se trabaja de verdad. Una persona puede cubrir varios sectores (el cocinero del plato principal tiene ayudantes que hacen las guarniciones y los opcionales), así que la relación es de muchos a muchos, con la tabla `PersonasSectores`. La migración copia lo que ya había antes de borrar la columna vieja, y se probó hacia arriba y hacia abajo con datos.

Al armar la comanda se puede cambiar quién hace cada receta (por defecto, el primero que cubre su sector) y cuántas porciones son.

## Las porciones salen del historial, no de una cuenta

La primera idea fue la habitual: una proyección de comensales y, por receta, qué porcentaje la elige. Se descartó al ver cómo trabaja la cocina: quienes cocinan saben cuántas porciones salen de cada plato según el día, casi sin error, y lo que molestaba del sistema actual era justamente que calculaba cantidades a partir de la proyección. Ahora la comanda propone lo que se hizo la última vez en un día parecido (lunes y miércoles son los de más gente, martes y jueves los de home office, y el viernes va aparte por los invitados), con lo que sobró aquella vez para decidir si ajustar.

Si una receta nunca se hizo en un día parecido, el casillero queda vacío y no se puede generar hasta completarlo: completar con el número de otro tipo de día haría pasar 600 porciones por 450 sin que se note. Ese otro número se muestra como referencia.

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
