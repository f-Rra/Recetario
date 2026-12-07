/*
    Datos de demostración para RecetarioMVC
    --------------------------------------------------------------
    Port de Datos_Prueba.sql (sistema WinForms) al schema nuevo:
      · TiposMovimiento / TiposModificacion son enums, no tablas
      · Usuarios los maneja Identity (el seeder crea admin@recetario.local)
      · El stock inicial de cada ingrediente queda auditado como movimiento

    Requiere que la app haya corrido al menos una vez (crea catálogos y admin).
    Borra y recarga los datos operativos: no ejecutar sobre datos reales.
*/

USE RecetarioMVC;
GO

-- ---------- Limpieza (orden seguro por claves foráneas) ----------
DELETE FROM Modificaciones;
DELETE FROM Comandas;
DELETE FROM MovimientosStock;
DELETE FROM IngredientesReceta;
DELETE FROM Procedimientos;
DELETE FROM Recetas;
DELETE FROM Ingredientes;
DELETE FROM Personas;  -- también borra sus sectores (PersonasSectores, en cascada)
GO

/* ---------- Responsables de cocina ----------
   Una persona puede cubrir varios sectores: en el catering, el cocinero del plato principal
   tiene ayudantes que hacen las guarniciones y los opcionales, y la parrilla la hace el
   ayudante que se libere primero. Los sectores salen de DbSeeder (se buscan por nombre). */
SET IDENTITY_INSERT Personas ON;
INSERT INTO Personas (IdPersona, Nombre, Apellido, Email, Telefono) VALUES
(1, N'Carlos',  N'Gómez',     NULL,                              NULL),
(2, N'María',   N'López',     NULL,                              NULL),
(3, N'Pedro',   N'Fernández', NULL,                              NULL),
(4, N'Laura',   N'Sánchez',   NULL,                              NULL),
(5, N'Jorge',   N'Torres',    NULL,                              NULL),
(6, N'Facundo', N'Herrera',   N'facundo.herrera@recetario.com',  NULL),
(7, N'Ana',     N'Martínez',  N'ana.martinez@recetario.com',     NULL);
SET IDENTITY_INSERT Personas OFF;

INSERT INTO PersonasSectores (IdPersona, IdClasificacion)
SELECT p.IdPersona, c.IdClasificacion
FROM (VALUES
    (1, N'Entrada'),
    (2, N'Plato Principal'), (2, N'Guarnición'), (2, N'Opcional'),
    (3, N'Postre'),
    (4, N'Ensalada'),
    (5, N'Salsa'),
    (6, N'Plato Principal'), (6, N'Parrilla'),
    (7, N'Guarnición'), (7, N'Opcional'), (7, N'Parrilla')
) AS p (IdPersona, Sector)
    INNER JOIN Clasificaciones c ON c.Nombre = p.Sector;
GO

-- ---------- Ingredientes ----------
SET IDENTITY_INSERT Ingredientes ON;
INSERT INTO Ingredientes (IdIngrediente, Codigo, Descripcion, IdUnidad, StockActual, StockMinimo) VALUES
( 1, 'ING001', N'Lechuga',            1,    2.5000,   2.0000),
( 2, 'ING002', N'Crutones',           1,    0.5000,   1.0000),
( 3, 'ING003', N'Supremas de pollo',  1,   15.0000,  10.0000),
( 4, 'ING004', N'Queso parmesano',    1,    0.3000,   0.5000),
( 5, 'ING005', N'Leche',              4, 1500.0000, 500.0000),
( 6, 'ING006', N'Ajo',                5,    8.0000,   5.0000),
( 7, 'ING007', N'Aceite de girasol',  4,  800.0000, 500.0000),
( 8, 'ING008', N'Sal fina',           2,  500.0000, 100.0000),
( 9, 'ING009', N'Pimienta negra',     2,   80.0000, 100.0000),
(10, 'ING010', N'Papas',              1,    8.0000,   5.0000),
(11, 'ING011', N'Puerros',            1,    1.5000,   2.0000),
(12, 'ING012', N'Cebolla',            1,    3.0000,   1.0000),
(13, 'ING013', N'Caldo de verduras',  2,  200.0000, 100.0000),
(14, 'ING014', N'Aceite de oliva',    4,  500.0000, 200.0000),
(15, 'ING015', N'Harina 0000',        1,    5.0000,   2.0000),
(16, 'ING016', N'Manteca',            1,    0.8000,   1.0000),
(17, 'ING017', N'Leche en polvo',     1,    3.0000,   2.0000),
(18, 'ING018', N'Nuez moscada',       2,   50.0000,  20.0000),
(19, 'ING019', N'Morrón',             1,    1.5000,   1.0000),
(20, 'ING020', N'Apio',               1,    2.0000,   1.0000),
(21, 'ING021', N'Arroz largo fino',   1,    4.0000,   2.0000),
(22, 'ING022', N'Manzanas',           1,    8.0000,   5.0000),
(23, 'ING023', N'Azúcar',             1,    3.0000,   1.0000),
(24, 'ING024', N'Huevos',             5,   30.0000,  12.0000),
(25, 'ING025', N'Atún en lata',       2,  300.0000, 200.0000),
(26, 'ING026', N'Zanahorias',         1,    3.0000,   1.0000),
(27, 'ING027', N'Perejil',            2,   40.0000,  50.0000),
(28, 'ING028', N'Zapallitos',         1,    3.0000,   1.0000),
(29, 'ING029', N'Berenjenas',         1,    3.0000,   1.0000),
(30, 'ING030', N'Bife de chorizo',    1,   10.0000,   5.0000),
(31, 'ING031', N'Chorizos',           1,    5.0000,   2.0000),
(32, 'ING032', N'Sal gruesa',         2,  500.0000, 100.0000);
SET IDENTITY_INSERT Ingredientes OFF;
GO

-- ---------- Recetas ----------
SET IDENTITY_INSERT Recetas ON;
-- Los sectores se buscan por nombre: los ids los asigna DbSeeder
DECLARE @Entrada INT = (SELECT IdClasificacion FROM Clasificaciones WHERE Nombre = N'Entrada');
DECLARE @Principal INT = (SELECT IdClasificacion FROM Clasificaciones WHERE Nombre = N'Plato Principal');
DECLARE @Postre INT = (SELECT IdClasificacion FROM Clasificaciones WHERE Nombre = N'Postre');
DECLARE @Decoracion INT = (SELECT IdClasificacion FROM Clasificaciones WHERE Nombre = N'Decoración');
DECLARE @Ensalada INT = (SELECT IdClasificacion FROM Clasificaciones WHERE Nombre = N'Ensalada');
DECLARE @Salsa INT = (SELECT IdClasificacion FROM Clasificaciones WHERE Nombre = N'Salsa');
DECLARE @Guarnicion INT = (SELECT IdClasificacion FROM Clasificaciones WHERE Nombre = N'Guarnición');
DECLARE @Opcional INT = (SELECT IdClasificacion FROM Clasificaciones WHERE Nombre = N'Opcional');
DECLARE @Parrilla INT = (SELECT IdClasificacion FROM Clasificaciones WHERE Nombre = N'Parrilla');

/* PorcentajeEleccion: qué parte de los que ingresan suele elegirla. Sirve para sugerir los
   comensales de cada receta en el menú del día; las que no lo tienen se hacen para todos. */
INSERT INTO Recetas (IdReceta, Codigo, Nombre, IdClasificacion, PorcionesBase, Activo, PorcentajeEleccion) VALUES
(1, 'REC001', N'Ensalada César',           @Ensalada,   10, 1, NULL),
-- Las cantidades de la sopa son de olla, no de plato: van para 10 porciones
(2, 'REC002', N'Sopa de papas y puerros',  @Entrada,    10, 1, NULL),
(3, 'REC003', N'Salsa blanca',             @Salsa,      10, 1, NULL),
(4, 'REC004', N'Pollo al horno con arroz', @Principal,  10, 1, NULL),
(5, 'REC005', N'Tarta de manzana',         @Postre,    100, 1, NULL),
-- La mayonesa es una decoración: las cantidades del script viejo son para
-- 100 porciones, no para 1 (con base 1 pedía 750 kg de zanahorias)
(6, 'REC006', N'Mayonesa de zanahorias',   @Decoracion,100, 1, NULL),
-- Las guarniciones llevan cinco vegetales "a ojo": acá quedan en 250 g por comensal en total
-- (el cocinero usa entre 200 y 250) y las pide cerca del 30 % de los que ingresan
(7, 'REC007', N'Vegetales asados',         @Guarnicion, 10, 1, 30),
(8, 'REC008', N'Puré de papas',            @Guarnicion, 10, 1, 40),
(9, 'REC009', N'Papas rústicas al horno',  @Opcional,   10, 1, 30),
-- Parrilla: porción fija por comensal (250 g de bife y 100 g de chorizo); la elige el 40 %
(10, 'REC010', N'Parrilla mixta',          @Parrilla,   10, 1, 40);
SET IDENTITY_INSERT Recetas OFF;
GO

-- ---------- Ingredientes de cada receta ----------
INSERT INTO IngredientesReceta (IdReceta, IdIngrediente, CantNeta, Rendimiento, CantBruta, IdUnidad) VALUES
(1,  1,   0.3200,  85.00,   0.3765, 1),
(1,  2,   0.0400, 100.00,   0.0400, 1),
(1,  3,   0.2000,  90.00,   0.2222, 1),
(1,  4,   0.0400, 100.00,   0.0400, 1),
(1,  5,  40.0000, 100.00,  40.0000, 4),
(1,  6,   0.1600,  90.00,   0.1778, 5),
(1,  7,  40.0000, 100.00,  40.0000, 4),
(1,  8,   0.8000, 100.00,   0.8000, 2),
(1,  9,   0.4000, 100.00,   0.4000, 2),
(2, 10,   0.5000,  80.00,   0.6250, 1),
(2, 11,   0.3000,  85.00,   0.3529, 1),
(2, 12,   0.0500,  85.00,   0.0588, 1),
(2, 13,   5.0000, 100.00,   5.0000, 2),
(2, 14,   5.0000, 100.00,   5.0000, 4),
(2,  8,  10.0000, 100.00,  10.0000, 2),
(2,  9,   2.0000, 100.00,   2.0000, 2),
(3, 17,   1.0000, 100.00,   1.0000, 1),
(3, 16,   0.1000, 100.00,   0.1000, 1),
(3, 15,   0.1000, 100.00,   0.1000, 1),
(3,  8,  50.0000, 100.00,  50.0000, 2),
(3,  9,  10.0000, 100.00,  10.0000, 2),
(3, 18,  10.0000, 100.00,  10.0000, 2),
(4,  3,   2.0000,  90.00,   2.2222, 1),
(4, 12,   0.5000,  85.00,   0.5882, 1),
(4, 19,   0.2000,  80.00,   0.2500, 1),
(4, 11,   0.1000,  85.00,   0.1176, 1),
(4, 20,   0.1000,  85.00,   0.1176, 1),
(4,  8,  20.0000, 100.00,  20.0000, 2),
(4,  9,   2.0000, 100.00,   2.0000, 2),
(4, 14,  10.0000, 100.00,  10.0000, 4),
(4, 21,   1.0000, 100.00,   1.0000, 1),
(4, 13,  10.0000, 100.00,  10.0000, 2),
(4, 27,  20.0000,  85.00,  23.5294, 2),
(4,  4,   0.1000, 100.00,   0.1000, 1),
(5, 15,   1.0000, 100.00,   1.0000, 1),
(5, 16,   0.1000, 100.00,   0.1000, 1),
(5, 24,  10.0000, 100.00,  10.0000, 5),
(5, 22,   5.0000,  80.00,   6.2500, 1),
(5, 23,   1.0000, 100.00,   1.0000, 1),
(6, 26,   0.5000,  80.00,   0.6250, 1),
(6,  5, 500.0000, 100.00, 500.0000, 4),
(6,  7, 100.0000, 100.00, 100.0000, 4),
(6,  8,  20.0000, 100.00,  20.0000, 2),
(6,  9,  10.0000, 100.00,  10.0000, 2),
-- Vegetales asados: 2,5 kg netos para 10 comensales (250 g cada uno)
(7, 28,   0.5000,  90.00,   0.5556, 1),
(7, 29,   0.5000,  90.00,   0.5556, 1),
(7, 19,   0.5000,  80.00,   0.6250, 1),
(7, 26,   0.5000,  80.00,   0.6250, 1),
(7, 12,   0.5000,  85.00,   0.5882, 1),
(7, 14, 100.0000, 100.00, 100.0000, 4),
(7,  8,  10.0000, 100.00,  10.0000, 2),
-- Puré de papas
(8, 10,   2.5000,  80.00,   3.1250, 1),
(8, 16,   0.2000, 100.00,   0.2000, 1),
(8,  5, 300.0000, 100.00, 300.0000, 4),
(8,  8,  15.0000, 100.00,  15.0000, 2),
(8, 18,   2.0000, 100.00,   2.0000, 2),
-- Papas rústicas al horno
(9, 10,   2.5000,  80.00,   3.1250, 1),
(9, 14,  80.0000, 100.00,  80.0000, 4),
(9,  8,  15.0000, 100.00,  15.0000, 2),
(9,  9,   5.0000, 100.00,   5.0000, 2),
-- Parrilla mixta: 250 g de bife y 100 g de chorizo por comensal
(10, 30,  2.5000,  90.00,   2.7778, 1),
(10, 31,  1.0000, 100.00,   1.0000, 1),
(10, 32, 40.0000, 100.00,  40.0000, 2);
GO

-- ---------- Procedimientos ----------
INSERT INTO Procedimientos (IdReceta, NroPaso, Descripcion) VALUES
(1, 1, N'Lavar y secar las hojas de lechuga.'),
(1, 2, N'Cortar el pan en cubos y tostar.'),
(1, 3, N'Rallar el queso parmesano.'),
(1, 4, N'Salpimentar, cocinar y porcionar las supremas.'),
(1, 5, N'Salpimentar y asar los ajos envueltos en papel aluminio.'),
(1, 6, N'Mixear los ajos asados con la leche y el aceite.'),
(1, 7, N'Rectificar con sal y pimienta.'),
(2, 1, N'Lavar las papas y los puerros.'),
(2, 2, N'Cortar ambos vegetales en trozos medianos.'),
(2, 3, N'Saltear los puerros y la cebolla en aceite de oliva.'),
(2, 4, N'Agregar las papas y el caldo.'),
(2, 5, N'Hervir durante 1 hora y mixear.'),
(2, 6, N'Rectificar con sal y pimienta.'),
(3, 1, N'Derretir la manteca e incorporar la harina.'),
(3, 2, N'Agregar la leche de a poco sin dejar de revolver.'),
(3, 3, N'Cocinar a fuego bajo hasta obtener la consistencia deseada.'),
(3, 4, N'Salpimentar y agregar nuez moscada.'),
(4, 1, N'Limpiar el pollo, salpimentar y agregar aceite de oliva.'),
(4, 2, N'Hornear a 180 °C durante 40 minutos.'),
(4, 3, N'Lavar y cortar los vegetales en cubos.'),
(4, 4, N'Sofreír los vegetales en aceite de oliva.'),
(4, 5, N'Agregar y nacarar el arroz con los vegetales.'),
(4, 6, N'Agregar el caldo y salpimentar.'),
(5, 1, N'Mezclar harina, manteca y huevos hasta obtener una masa homogénea.'),
(5, 2, N'Estirar la masa, forrar el molde y refrigerar.'),
(5, 3, N'Pelar y cortar las manzanas en cubos.'),
(5, 4, N'Colocar las manzanas sobre la masa y espolvorear con azúcar.'),
(5, 5, N'Hornear a 180 °C durante 35 minutos hasta dorar.'),
(6, 1, N'Asar las zanahorias en papel aluminio.'),
(6, 2, N'Mixear las zanahorias con la leche y el aceite.'),
(6, 3, N'Rectificar con sal y pimienta.'),
(7, 1, N'Lavar los vegetales y cortarlos en trozos parejos.'),
(7, 2, N'Condimentar con aceite de oliva y sal.'),
(7, 3, N'Asar en horno fuerte hasta que estén tiernos y dorados.'),
(8, 1, N'Pelar las papas y hervirlas hasta que estén tiernas.'),
(8, 2, N'Pisar con la manteca y la leche caliente.'),
(8, 3, N'Salpimentar y agregar nuez moscada.'),
(9, 1, N'Lavar las papas y cortarlas en gajos con cáscara.'),
(9, 2, N'Condimentar con aceite, sal y pimienta.'),
(9, 3, N'Hornear a 200 °C durante 40 minutos, dándolas vuelta a la mitad.'),
(10, 1, N'Salar las carnes con sal gruesa una hora antes.'),
(10, 2, N'Encender la parrilla y esperar las brasas parejas.'),
(10, 3, N'Cocinar los chorizos a fuego medio y los bifes a fuego fuerte.'),
(10, 4, N'Descansar la carne unos minutos antes de porcionar.');
GO

/* ---------- Depósitos ----------
   Bodega guarda lo seco y cámara lo refrigerado: lácteos, carnes, huevos y
   todas las frutas y verduras (incluidas papas, cebolla y ajo). El default de
   la columna deja todo en bodega, así que solo se reasigna la cámara. */
UPDATE Ingredientes SET Deposito = 2
WHERE Codigo IN ('ING001',  -- Lechuga
                 'ING003',  -- Supremas de pollo
                 'ING004',  -- Queso parmesano
                 'ING005',  -- Leche
                 'ING006',  -- Ajo
                 'ING010',  -- Papas
                 'ING011',  -- Puerros
                 'ING012',  -- Cebolla
                 'ING016',  -- Manteca
                 'ING019',  -- Morrón
                 'ING020',  -- Apio
                 'ING022',  -- Manzanas
                 'ING024',  -- Huevos
                 'ING026',  -- Zanahorias
                 'ING027',  -- Perejil
                 'ING028',  -- Zapallitos
                 'ING029',  -- Berenjenas
                 'ING030',  -- Bife de chorizo
                 'ING031'); -- Chorizos
GO

/* ---------- Stock dimensionado para probar ----------
   Los valores de arriba vienen del sistema viejo y alcanzan para pocas
   porciones. Para poder generar varias comandas grandes sin quedarse sin
   stock, se recalculan:
     · mínimo = lo que consume UNA comanda de 200 comensales con todas las recetas
     · actual = seis veces eso
   Así el semáforo sigue avisando: al bajar del mínimo, no alcanza para otra. */
WITH Necesidad AS (
    SELECT ir.IdIngrediente,
           SUM(ir.CantBruta / r.PorcionesBase * 200) AS Para200
    FROM IngredientesReceta ir
        INNER JOIN Recetas r ON r.IdReceta = ir.IdReceta
    GROUP BY ir.IdIngrediente
)
UPDATE i
SET i.StockActual = CEILING(n.Para200 * 6),
    i.StockMinimo = CEILING(n.Para200)
FROM Ingredientes i
    INNER JOIN Necesidad n ON n.IdIngrediente = i.IdIngrediente;
GO

-- ---------- Stock inicial auditado ----------
DECLARE @Admin NVARCHAR(450) = (SELECT TOP 1 Id FROM AspNetUsers WHERE Email = 'admin@recetario.local');

INSERT INTO MovimientosStock (IdIngrediente, Tipo, Cantidad, IdUnidad, Fecha, UsuarioId, Observaciones)
SELECT IdIngrediente, 1, StockActual, IdUnidad,
       -- Hora de Argentina y no GETDATE(): un servidor en la nube (Azure SQL, un contenedor) corre en
       -- UTC, y la aplicación guarda y muestra siempre la hora de Argentina
       CAST(SYSDATETIMEOFFSET() AT TIME ZONE 'Argentina Standard Time' AS datetime2),
       @Admin, N'Stock inicial'
FROM Ingredientes
WHERE StockActual > 0 AND @Admin IS NOT NULL;
GO

PRINT 'Datos de demostración cargados.';
GO
