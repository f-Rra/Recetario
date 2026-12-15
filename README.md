# Recetario

[![CI](https://github.com/f-Rra/Recetario/actions/workflows/ci.yml/badge.svg)](https://github.com/f-Rra/Recetario/actions/workflows/ci.yml)
![.NET 9](https://img.shields.io/badge/.NET-9.0-blue)
![ASP.NET Core MVC](https://img.shields.io/badge/ASP.NET%20Core-MVC-512BD4)
![SQL Server](https://img.shields.io/badge/SQL%20Server-EF%20Core-CC2927)
![Docker](https://img.shields.io/badge/Docker-Compose-2496ED)

Sistema de recetas, stock y comandas para cocina. Nació como trabajo práctico en WinForms y se migró a ASP.NET Core MVC.

## Funcionalidades

- **Recetas** con sus ingredientes (cantidad neta, rendimiento y bruta) y el procedimiento paso a paso.
- **Menú del día**: el inicio del administrador muestra lo que se cocina hoy, con las porciones de cada plato y si la bodega ya lo entregó. En ensaladas y pastelería separa las recetas fijas, que salen todos los días, de las elaboradas.
- **Comandas con su recorrido**: se elige la receta y las porciones, se pueden sustituir, sumar o sacar ingredientes, y la comanda sale en PDF, una hoja por receta. Se arma el día anterior, queda pendiente de entrega (y se puede anular) y pasa a entregada cuando la bodega entrega la mercadería.
- **Menú semanal**: la planilla de la cocina pasa al sistema, de lunes a viernes, en tres pestañas (menú, ensaladas y postres) y se imprime en una hoja por cada una. Las recetas que salen todos los días aparecen solas. Se copia de una semana a otra, y la comanda de cualquier día se arma desde ahí.
- **Faltantes y cambios**: con el stock y lo que se espera recibir, el menú marca en rojo el plato que se queda sin mercadería, desde qué día y cuándo suele llegar el proveedor de ese ingrediente. Si hay que cambiar un plato, el reemplazo queda registrado y se arma la lista de cambios de la semana para avisarle a planificación. Al terminar el servicio, el encargado anota cuántas porciones sobraron de cada plato.
- **Sectores y responsables**: la cocina se organiza por sectores (entrada, plato principal, guarnición, parrilla…) y una persona puede cubrir varios. Al armar la comanda se puede cambiar quién hace cada receta.
- **Porciones según la última vez**: la cocina sabe cuánto sale de cada plato según el día, así que la comanda llega con lo que se hizo la última vez en un día parecido (y lo que sobró), y se corrige solo lo que haga falta.
- **Entrega desde la bodega**: el stock baja recién al entregar, y por lo que se entregó de verdad, que puede diferir de lo pedido. El bodeguero lo registra desde una pantalla pensada para el celular.
- **Hoja de bodega en PDF**: lo pendiente sumado por sector y por depósito, con una columna para anotar lo entregado, por si el celular no está a mano.
- **Envases cerrados**: un ingrediente puede tener su tamaño de envase (un pan rallado de 5 kg); si se piden 1,5 kg, se propone entregar el envase entero.
- **Sobrantes en la cocina**: lo que se entrega de más queda anotado en pastelería o en la estantería, se avisa en la próxima entrega y se marca cuando se usa o se tira.
- **Ingreso de mercadería**: se carga lo que se espera recibir de cada proveedor y el bodeguero lo controla desde el celular. Al stock entra lo que llegó de verdad, y las diferencias quedan señaladas.
- **Stock auditado**: cada entrada, salida o ajuste queda como un movimiento con usuario y fecha, y la pantalla de resumen avisa qué ingredientes están por agotarse.
- **Inventario con diferencias**: al contar se muestra primero cuánto falta o sobra de cada ingrediente, se puede bajar a Excel y recién al confirmar se ajusta el stock.
- **Ingredientes** con su depósito, su stock y su mínimo, y las recetas donde se usan.
- **Tres perfiles**: administrador, cocina y bodeguero, con permisos distintos. El bodeguero solo ve sus pantallas de entrega, recepción y sobrantes.

## Capturas

Una copia local con datos de demostración.

| | | |
|---|---|---|
| <img src="docs/capturas/00-menu-del-dia.png" width="260"> | <img src="docs/capturas/04-menu-semanal.png" width="260"> | <img src="docs/capturas/07-comandera.png" width="260"> |
| Menú del día, con lo que ya entregó la bodega | Menú semanal, con lo que no alcanza en rojo | Comandera: llega con las porciones de la última vez |
| <img src="docs/capturas/03-receta.png" width="260"> | <img src="docs/capturas/02-ingredientes.png" width="260"> | <img src="docs/capturas/05-stock.png" width="260"> |
| Receta con su procedimiento paso a paso | Ingredientes con su stock | Stock por depósito e inventario |
| <img src="docs/capturas/01-dashboard.png" width="260"> | <img src="docs/capturas/06-historial-comandas.png" width="260"> |  |
| Resumen con métricas y actividad de stock | Historial de comandas |  |

## Stack

.NET 9 · ASP.NET Core MVC · EF Core 9 (code-first, Fluent API) · SQL Server · ASP.NET Core Identity · Bootstrap 5 · QuestPDF · ClosedXML · xUnit · Docker Compose · GitHub Actions.

## Modelo de datos

```mermaid
erDiagram
    CLASIFICACION ||--o{ RECETA : agrupa
    RECETA ||--o{ INGREDIENTE_RECETA : lleva
    INGREDIENTE ||--o{ INGREDIENTE_RECETA : "se usa en"
    RECETA ||--o{ PROCEDIMIENTO : "se hace en pasos"
    UNIDAD ||--o{ INGREDIENTE : "se mide en"
    INGREDIENTE ||--o{ MOVIMIENTO_STOCK : mueve
    COMANDA ||--o{ INGREDIENTE_COMANDA : "se cocina con"
    RECETA ||--o{ COMANDA : "se cocina en"
    PERSONA ||--o{ COMANDA : "es responsable de"
    PERSONA }o--o{ CLASIFICACION : "cubre sectores"
    COMANDA ||--o{ MODIFICACION : "se modifica con"
    INGRESO ||--o{ INGRESO_DETALLE : espera
    INGREDIENTE ||--o{ INGRESO_DETALLE : "se recibe en"
    COMANDA ||--o{ SOBRANTE : deja
    RECETA ||--o{ MENU_ITEM : "figura en el menú"
    RECETA ||--o{ MENU_CAMBIO : "se reemplaza o reemplaza"
    INGREDIENTE ||--o{ SOBRANTE : "queda en la cocina"

    RECETA {
        string Codigo
        string Nombre
        int PorcionesBase
        bool Fija "sale todos los días"
    }
    INGREDIENTE {
        string Descripcion
        decimal StockActual "con token de concurrencia"
        decimal StockMinimo
        decimal TamanoEnvase "nulo: envase cerrado en que se entrega"
        enum Rubro "nulo: Verduleria, Secos, Carnes, Congelados"
        enum Deposito "Bodega, Camara"
    }
    INGREDIENTE_RECETA {
        decimal CantNeta
        decimal Rendimiento
        decimal CantBruta
    }
    COMANDA {
        date Fecha
        int Porciones
        enum Estado "Pendiente, Entregada"
        int PorcionesSobrantes "nulo hasta que se anota"
    }
    INGREDIENTE_COMANDA {
        decimal Cantidad "lo pedido"
        decimal CantidadEntregada "nulo hasta la entrega"
    }
    MODIFICACION {
        enum Tipo "Sustitucion, Adicion, Eliminacion"
        decimal Cantidad
    }
    INGRESO {
        date Fecha
        enum Rubro "Verduleria, Secos, Carnes, Congelados"
        datetime FechaControl "nulo hasta que se controla"
    }
    INGRESO_DETALLE {
        decimal CantidadEsperada
        decimal CantidadRecibida "nulo hasta el control"
    }
    MENU_ITEM {
        date Fecha "lunes a viernes"
        enum Fila "Entrada, Vegetariano, PlatoPrincipal, Guarnicion, Opcion, Salsa, Parrilla, Ensalada, Postre"
    }
    MENU_CAMBIO {
        date Fecha "el día del menú que cambia"
        enum Fila "la misma del plato reemplazado"
        string Motivo "nulo, hasta 200 caracteres"
    }
    SOBRANTE {
        decimal Cantidad "lo entregado de más"
        enum Lugar "Pasteleria, EstanteriaCocina"
        datetime FechaCierre "nulo mientras está en la cocina"
    }
    MOVIMIENTO_STOCK {
        enum Tipo "Entrada, Salida, Ajuste"
        decimal Cantidad
        datetime Fecha
    }
```

Cada ingrediente de una receta lleva su cantidad neta, su rendimiento y su cantidad bruta. Los usuarios del sistema son las tablas de ASP.NET Core Identity. El esquema completo, con todas las columnas y restricciones, está en [`docs/DER.md`](docs/DER.md).

## Arquitectura

```mermaid
flowchart LR
    Usuario["Administrador, cocina o bodeguero<br/>(navegador)"] -->|cookie de Identity| MVC
    subgraph App["Aplicación ASP.NET Core"]
        MVC["Controladores MVC"] --> Serv
        Serv["Servicios<br/>comandas · entregas · ingresos · stock · recetas"] --> PDF["PDF (QuestPDF)"]
    end
    Serv --> DB[("SQL Server")]
```

## Decisiones técnicas

- **Stock a prueba de entregas simultáneas.** El stock baja al entregar, dentro de una transacción y con un token de concurrencia: si dos entregas lo tocan a la vez, EF lo detecta y reintenta con el valor nuevo.
- **El stock baja por lo entregado, no por lo calculado.** La bodega entrega envases cerrados o menos de lo pedido; lo que se descuenta es lo que salió de verdad, y la diferencia queda a la vista.
- **Un solo reloj con la hora de Argentina.** La aplicación pregunta la hora a un `TimeProvider` y no a `DateTime.Now`, porque un servidor en la nube corre en UTC, tres horas adelantado.
- **La lógica en servicios y los controladores delgados**, con interfaces e inyección de dependencias.
- **Sin claves en el repositorio.** La del administrador sale de user-secrets o de una variable de entorno; si falta, la aplicación no arranca.
- **Migrada con la referencia delante.** Los scripts SQL del sistema original se conservan y los servicios se verificaron contra ellos.

El porqué de cada una está en [`docs/decisiones-tecnicas.md`](docs/decisiones-tecnicas.md).

## Tests y CI

380 tests de xUnit sobre comandas, menú semanal, menú del día, entregas, sobrantes, ingresos, envases, inventario, stock (incluida la concurrencia), resumen, el manejo de la hora, los permisos de cada pantalla y la generación de los PDF. Corren en cada push con GitHub Actions.

## Autor

- Estudiante de la Tecnicatura Universitaria en Programación - UTN FRGP
- Email: [facundo.rra@gmail.com](mailto:facundo.rra@gmail.com)
