# Modelo de datos

Diagrama entidad-relación de Recetario, armado a partir del modelo de EF Core (el último snapshot de las migraciones). Muestra las diecisiete tablas del negocio y las tres de ASP.NET Core Identity que la aplicación usa para los usuarios y sus roles.

```mermaid
erDiagram
    ASPNETROLES ||--o{ ASPNETUSERROLES : "se asigna en"
    ASPNETUSERS ||--o{ ASPNETUSERROLES : "tiene"
    PERSONA ||--o{ COMANDA : "es responsable de"
    RECETA ||--o{ COMANDA : "se cocina en"
    ASPNETUSERS ||--o{ COMANDA : "genera"
    UNIDAD ||--o{ INGREDIENTE : "mide"
    COMANDA ||--o{ INGREDIENTE_COMANDA : "se cocinó con"
    INGREDIENTE ||--o{ INGREDIENTE_COMANDA : "se usó en"
    UNIDAD ||--o{ INGREDIENTE_COMANDA : "mide"
    INGREDIENTE ||--o{ INGREDIENTE_RECETA : "se usa en"
    RECETA ||--o{ INGREDIENTE_RECETA : "lleva"
    UNIDAD ||--o{ INGREDIENTE_RECETA : "mide"
    COMANDA ||--o{ MODIFICACION : "se modifica con"
    INGREDIENTE |o--o{ MODIFICACION : "se sustituye en"
    INGREDIENTE |o--o{ MODIFICACION : "reemplaza en"
    UNIDAD ||--o{ MODIFICACION : "mide"
    COMANDA ||--o{ PASO_COMANDA : "se hizo en pasos"
    INGREDIENTE ||--o{ MOVIMIENTO_STOCK : "mueve"
    UNIDAD ||--o{ MOVIMIENTO_STOCK : "mide"
    ASPNETUSERS ||--o{ MOVIMIENTO_STOCK : "registra"
    CLASIFICACION ||--o{ PERSONA_SECTOR : "tiene responsables"
    PERSONA ||--o{ PERSONA_SECTOR : "cubre"
    RECETA ||--o{ PROCEDIMIENTO : "se hace en pasos"
    CLASIFICACION ||--o{ RECETA : "agrupa"
    RECETA ||--o{ MENU_ITEM : "figura en el menú"
    RECETA ||--o{ MENU_CAMBIO : "se reemplaza o reemplaza"
    COMANDA ||--o{ SOBRANTE : "deja"
    INGREDIENTE ||--o{ SOBRANTE : "queda en la cocina"
    UNIDAD ||--o{ SOBRANTE : "mide"
    ASPNETUSERS ||--o{ SOBRANTE : "anota"
    ASPNETUSERS |o--o{ SOBRANTE : "cierra"
    ASPNETUSERS ||--o{ INGRESO : "carga"
    ASPNETUSERS |o--o{ INGRESO : "controla"
    INGRESO ||--o{ INGRESO_DETALLE : "espera"
    INGREDIENTE ||--o{ INGRESO_DETALLE : "se recibe en"
    UNIDAD ||--o{ INGRESO_DETALLE : "mide"

    ASPNETROLES {
        nvarchar(450) Id PK
        nvarchar(max) ConcurrencyStamp
        nvarchar(256) Name "Admin, Cocina, Bodeguero"
        nvarchar(256) NormalizedName UK
    }
    ASPNETUSERROLES {
        nvarchar(450) UserId PK, FK
        nvarchar(450) RoleId PK, FK
    }
    ASPNETUSERS {
        nvarchar(450) Id PK
        nvarchar(256) UserName
        nvarchar(256) Email
        nvarchar(max) PasswordHash "PBKDF2"
        nvarchar(max) Nombre
        nvarchar(max) Apellido
        datetimeoffset LockoutEnd "bloquea al usuario"
    }
    CLASIFICACION {
        int IdClasificacion PK
        nvarchar(100) Nombre UK
    }
    COMANDA {
        int IdComanda PK
        date Fecha "el día en que se cocina"
        int IdPersona FK
        int IdReceta FK
        int Porciones
        nvarchar(450) UsuarioId FK
        int Estado "2 Pendiente, 3 Entregada, con token de concurrencia"
        int PorcionesSobrantes "nulo hasta que se anota al terminar el servicio"
    }
    INGREDIENTE {
        int IdIngrediente PK
        nvarchar(20) Codigo UK
        int Deposito "1 Bodega, 2 Cámara, por defecto 1"
        nvarchar(100) Descripcion
        int IdUnidad FK
        decimal StockActual "precisión (10,4), con token de concurrencia"
        decimal StockMinimo "precisión (10,4)"
        decimal TamanoEnvase "nulo, precisión (10,4): tamaño del envase cerrado"
        int Rubro "nulo, 1 Verdulería, 2 Secos, 3 Carnes, 4 Congelados"
    }
    INGREDIENTE_COMANDA {
        int IdIngredienteComanda PK
        decimal Cantidad "precisión (10,4), ya escalada y con las modificaciones aplicadas"
        decimal CantidadEntregada "nulo hasta la entrega, precisión (10,4): lo que salió de la bodega"
        int IdComanda FK
        int IdIngrediente FK
        int IdUnidad FK
    }
    INGREDIENTE_RECETA {
        int IdReceta PK, FK
        int IdIngrediente PK, FK
        decimal CantBruta "precisión (10,4)"
        decimal CantNeta "precisión (10,4)"
        int IdUnidad FK
        decimal Rendimiento "precisión (5,2), porcentaje, de 1 a 100"
    }
    INGRESO {
        int IdIngreso PK
        date Fecha "el día en que se espera"
        int Rubro "1 Verdulería, 2 Secos, 3 Carnes, 4 Congelados"
        nvarchar(450) UsuarioId FK "quién lo cargó"
        nvarchar(450) ControladoPorId FK "nulo hasta el control"
        datetime2 FechaControl "nulo hasta el control, con token de concurrencia"
    }
    INGRESO_DETALLE {
        int IdIngresoDetalle PK
        int IdIngreso FK
        int IdIngrediente FK
        int IdUnidad FK
        decimal CantidadEsperada "precisión (10,4)"
        decimal CantidadRecibida "nulo hasta el control, precisión (10,4)"
    }
    MENU_ITEM {
        int IdMenuItem PK
        date Fecha "de lunes a viernes"
        int Fila "1 Entrada, 2 Vegetariano, 3 Plato principal, 4 Guarnición, 5 Opción, 6 Salsa"
        int IdReceta FK
    }
    MENU_CAMBIO {
        int IdMenuCambio PK
        date Fecha "el día del menú que cambia"
        int Fila "1 a 6, la misma del plato reemplazado"
        int IdRecetaAnterior FK
        int IdRecetaNueva FK
        string Motivo "nulo, hasta 200 caracteres"
        datetime Registrado
        string UsuarioId FK
    }
    MODIFICACION {
        int IdModificacion PK
        decimal Cantidad "precisión (10,4)"
        int IdComanda FK
        int IdIngredienteOriginal FK "nulo en una adición"
        int IdIngredienteReemplazo FK "nulo en una eliminación"
        int IdUnidad FK
        int Tipo "1 Sustitución, 2 Adición, 3 Eliminación"
    }
    MOVIMIENTO_STOCK {
        int IdMovimiento PK
        decimal Cantidad "precisión (10,4)"
        datetime2 Fecha
        int IdIngrediente FK
        int IdUnidad FK
        nvarchar(255) Observaciones "nulo"
        int Tipo "1 Entrada, 2 Salida, 3 Ajuste"
        nvarchar(450) UsuarioId FK
    }
    PASO_COMANDA {
        int IdPasoComanda PK
        nvarchar(max) Descripcion "copiada de la receta al generar la comanda"
        int IdComanda FK
        int NroPaso
    }
    PERSONA {
        int IdPersona PK
        nvarchar(100) Apellido
        nvarchar(150) Email "nulo"
        nvarchar(100) Nombre
        nvarchar(20) Telefono "nulo"
    }
    PERSONA_SECTOR {
        int IdPersona PK, FK
        int IdClasificacion PK, FK "el sector (PersonasSectores)"
    }
    PROCEDIMIENTO {
        int IdProcedimiento PK
        nvarchar(max) Descripcion
        int IdReceta FK
        int NroPaso
    }
    RECETA {
        int IdReceta PK
        bit Activo
        nvarchar(20) Codigo UK
        int IdClasificacion FK
        nvarchar(100) Nombre
        int PorcionesBase
        int PorcentajeEleccion "nulo, de 1 a 100: qué parte de los comensales la suele elegir"
    }
    SOBRANTE {
        int IdSobrante PK
        int IdIngrediente FK
        int IdUnidad FK
        int IdComanda FK "la entrega que lo dejó"
        decimal Cantidad "precisión (10,4)"
        int Lugar "1 Pastelería, 2 Estantería de cocina"
        datetime2 Fecha
        nvarchar(450) UsuarioId FK
        datetime2 FechaCierre "nulo mientras está en la cocina, con token de concurrencia"
        int Cierre "nulo, 1 Usado, 2 Descartado"
        nvarchar(450) CerradoPorId FK "nulo hasta el cierre"
    }
    UNIDAD {
        int IdUnidad PK
        nvarchar(10) Abreviatura UK
        nvarchar(50) Nombre UK
    }
```

## Restricciones

| Qué | Dónde | Para qué |
|---|---|---|
| Únicos | `CLASIFICACION.Nombre`, `INGREDIENTE.Codigo`, `PASO_COMANDA.IdComanda, NroPaso`, `PROCEDIMIENTO.IdReceta, NroPaso`, `INGRESO_DETALLE.IdIngreso, IdIngrediente`, `MENU_ITEM.Fecha, IdReceta`, `RECETA.Codigo`, `UNIDAD.Abreviatura`, `UNIDAD.Nombre` | Un código, un nombre o una abreviatura no se repiten; una receta no tiene dos veces el mismo paso |
| `CHECK` en las cantidades y las porciones | `COMANDA`, `INGREDIENTE_RECETA`, `MODIFICACION`, `MOVIMIENTO_STOCK`, `PROCEDIMIENTO`, `RECETA` | Siempre mayores que cero. La única excepción es el movimiento de ajuste, que admite cero ("conté y no queda nada") |
| `CHECK (StockMinimo >= 0)` | `INGREDIENTE` | El stock mínimo no puede ser negativo |
| `CHECK (TamanoEnvase IS NULL OR TamanoEnvase > 0)` | `INGREDIENTE` | Un envase tiene tamaño, o no hay envase |
| `CHECK (Rubro IS NULL OR Rubro IN (1, 2, 3, 4))` | `INGREDIENTE` | Un rubro conocido, o no se sabe |
| `CHECK (CantidadEntregada IS NULL OR CantidadEntregada >= 0)` | `INGREDIENTE_COMANDA` | Se puede entregar cero, pero no una cantidad negativa |
| `CHECK (Estado IN (2, 3))` e índice `(Estado, Fecha)` | `COMANDA` | Solo los dos estados; el índice sirve a la lista de pendientes de la bodega |
| `CHECK (PorcionesSobrantes IS NULL OR (PorcionesSobrantes >= 0 AND PorcionesSobrantes <= Porciones))` | `COMANDA` | No puede sobrar más de lo que se cocinó |
| `CHECK (CantidadEsperada > 0)` y `CHECK (CantidadRecibida >= 0)` | `INGRESO_DETALLE` | Se espera algo; puede no llegar nada |
| `CHECK (Fila IN (1, 2, 3, 4, 5, 6))` | `MENU_ITEM`, `MENU_CAMBIO` | Solo las seis filas de la planilla |
| `CHECK (Rubro IN (1, 2, 3, 4))` | `INGRESO` | Solo los cuatro rubros |
| Token de concurrencia en `FechaControl` | `INGRESO` | Un ingreso no se controla dos veces ni se borra mientras se controla |
| `CHECK (Cantidad > 0)`, `CHECK (Lugar IN (1, 2))` y `CHECK (Cierre IN (1, 2))` | `SOBRANTE` | Solo se anota lo que sobró, en uno de los dos lugares |
| `CHECK (Rendimiento > 0 AND Rendimiento <= 100)` | `INGREDIENTE_RECETA` | El rendimiento es un porcentaje |
| `CHECK (PorcentajeEleccion IS NULL OR PorcentajeEleccion BETWEEN 1 AND 100)` | `RECETA` | Es un porcentaje, o no se sabe |
| Token de concurrencia en `StockActual` | `INGREDIENTE` | Si dos entregas o ingresos tocan el stock a la vez, EF lo detecta y reintenta |
| Token de concurrencia en `Estado` | `COMANDA` | No se puede anular una comanda que se está entregando |
| Claves foráneas con `ON DELETE RESTRICT` | Todas, salvo las de abajo | La base no deja borrar algo que tiene historial |
| `ON DELETE CASCADE` | `INGREDIENTE_COMANDA` → `COMANDA`, `INGREDIENTE_RECETA` → `RECETA`, `INGRESO_DETALLE` → `INGRESO`, `MODIFICACION` → `COMANDA`, `PASO_COMANDA` → `COMANDA`, `PROCEDIMIENTO` → `RECETA`, `PERSONA_SECTOR` → `PERSONA` | Lo que cuelga de una receta, una comanda o una persona se va con ella |

Las cantidades llevan cuatro decimales (`decimal(10,4)`), y el rendimiento, dos (`decimal(5,2)`).

Las otras cuatro tablas de Identity (`AspNetRoleClaims`, `AspNetUserClaims`, `AspNetUserLogins` y `AspNetUserTokens`) y las columnas estándar de `AspNetUsers` que no se usan acá se omitieron para que el diagrama se lea.
