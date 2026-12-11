/*
    Asigna el rubro (de qué proveedor llega) a los ingredientes que todavía no lo tienen
    --------------------------------------------------------------
    Es una primera aproximación para no cargarlos uno por uno; después se corrige a mano
    desde Ingredientes. Solo toca los que tienen Rubro en NULL: lo que ya se cargó no se pisa,
    y se puede correr más de una vez.

    Reglas, en este orden:
      · Nombre de carne, pollo, pescado o embutido ............... Carnes (3)
      · Lácteos y huevos de la cámara ............................ sin rubro: no se sabe quién los trae
      · Depósito Bodega (secos) .................................. Secos (2)
      · Depósito Cámara (frutas, verduras y lo demás refrigerado)  Verdulería (1)
      · Congelados (4) no se asigna: nada del nombre lo distingue.

    Cómo se usa: con @Aplicar = 0 solo muestra qué le tocaría a cada ingrediente. Si está
    bien, se cambia a 1 y se vuelve a correr.
*/

USE RecetarioMVC;
GO

DECLARE @Aplicar bit = 0;

-- Una sola definición de la regla, para que la vista previa y el cambio no puedan diferir
SELECT i.IdIngrediente,
       i.Descripcion,
       i.Deposito,
       CASE
           WHEN i.Descripcion COLLATE Latin1_General_CI_AI LIKE '%carne%'
             OR i.Descripcion COLLATE Latin1_General_CI_AI LIKE '%pollo%'
             OR i.Descripcion COLLATE Latin1_General_CI_AI LIKE '%suprema%'
             OR i.Descripcion COLLATE Latin1_General_CI_AI LIKE '%pechuga%'
             OR i.Descripcion COLLATE Latin1_General_CI_AI LIKE '%bife%'
             OR i.Descripcion COLLATE Latin1_General_CI_AI LIKE '%chorizo%'
             OR i.Descripcion COLLATE Latin1_General_CI_AI LIKE '%cerdo%'
             OR i.Descripcion COLLATE Latin1_General_CI_AI LIKE '%bondiola%'
             OR i.Descripcion COLLATE Latin1_General_CI_AI LIKE '%cordero%'
             OR i.Descripcion COLLATE Latin1_General_CI_AI LIKE '%pescado%'
             OR i.Descripcion COLLATE Latin1_General_CI_AI LIKE '%merluza%'
             OR i.Descripcion COLLATE Latin1_General_CI_AI LIKE '%jamon%'
             OR i.Descripcion COLLATE Latin1_General_CI_AI LIKE '%milanesa%'
             OR i.Descripcion COLLATE Latin1_General_CI_AI LIKE '%salchicha%'
                THEN 3
           WHEN i.Deposito = 2 AND (
                   i.Descripcion COLLATE Latin1_General_CI_AI LIKE '%leche%'
                OR i.Descripcion COLLATE Latin1_General_CI_AI LIKE '%manteca%'
                OR i.Descripcion COLLATE Latin1_General_CI_AI LIKE '%queso%'
                OR i.Descripcion COLLATE Latin1_General_CI_AI LIKE '%crema%'
                OR i.Descripcion COLLATE Latin1_General_CI_AI LIKE '%yogur%'
                OR i.Descripcion COLLATE Latin1_General_CI_AI LIKE '%ricota%'
                OR i.Descripcion COLLATE Latin1_General_CI_AI LIKE '%huevo%')
                THEN NULL
           WHEN i.Deposito = 1 THEN 2
           ELSE 1
       END AS RubroPropuesto
INTO #Propuesta
FROM Ingredientes i
WHERE i.Rubro IS NULL;

IF @Aplicar = 1
BEGIN
    UPDATE i
    SET Rubro = p.RubroPropuesto
    FROM Ingredientes i
    JOIN #Propuesta p ON p.IdIngrediente = i.IdIngrediente
    WHERE p.RubroPropuesto IS NOT NULL;

    PRINT 'Rubros asignados.';
END
ELSE
    PRINT 'Vista previa: no se cambió nada. Poné @Aplicar = 1 para aplicar.';

-- Cómo quedó (o cómo quedaría)
SELECT p.Descripcion,
       CASE p.Deposito WHEN 1 THEN 'Bodega' ELSE 'Cámara' END AS Deposito,
       CASE p.RubroPropuesto WHEN 1 THEN 'Verdulería' WHEN 2 THEN 'Secos' WHEN 3 THEN 'Carnes'
            ELSE '(sin rubro)' END AS Rubro
FROM #Propuesta p
ORDER BY p.RubroPropuesto, p.Descripcion;

DROP TABLE #Propuesta;
GO
