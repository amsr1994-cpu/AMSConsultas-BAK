-- Fragmentación de índices
SELECT 
    OBJECT_NAME(object_id) AS [Tabla],
    index_id,
    avg_fragmentation_in_percent AS [% Fragmentación]
FROM sys.dm_db_index_physical_stats(DB_ID(), NULL, NULL, NULL, 'LIMITED')
WHERE avg_fragmentation_in_percent > 10 -- Mostramos solo lo que empieza a estar mal
ORDER BY avg_fragmentation_in_percent DESC;