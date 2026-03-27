-- Tamaño de archivos de datos y logs
SELECT 
    name AS [Nombre Archivo],
    CAST(size * 8.0 / 1024 AS DECIMAL(10,2)) AS [Tamaño Total (MB)],
    CAST(FILEPROPERTY(name, 'SpaceUsed') * 8.0 / 1024 AS DECIMAL(10,2)) AS [Espacio Usado (MB)],
    CAST((size - FILEPROPERTY(name, 'SpaceUsed')) * 8.0 / 1024 AS DECIMAL(10,2)) AS [Espacio Libre (MB)]
FROM sys.database_files;
