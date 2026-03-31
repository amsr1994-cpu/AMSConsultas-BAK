/* Script de Prueba Universal */
-- Este script no depende de tus tablas, solo usa las tablas del sistema
SELECT 
    name AS NombreTabla, 
    create_date AS FechaCreacion,
    'Desde {Origen}' AS Procedencia
FROM [{Origen}].sys.tables
UNION ALL
SELECT 
    name AS NombreTabla, 
    create_date AS FechaCreacion,
    'Hacia {Destino}' AS Procedencia
FROM [{Destino}].sys.tables