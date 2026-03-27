-- Fragmentación de índices
SELECT 
    OBJECT_NAME(object_id) AS [Tabla], 
    avg_fragmentation_in_percent AS [% Fragmentación]
FROM sys.dm_db_index_physical_stats(DB_ID(), NULL, NULL, NULL, 'DETAILED')
WHERE avg_fragmentation_in_percent > 10
ORDER BY avg_fragmentation_in_percent DESC;
