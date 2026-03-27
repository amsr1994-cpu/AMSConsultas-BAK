-- IO Stall (Tiempo de espera)
SELECT 
    DB_NAME(database_id) AS [Base de Datos],
    CAST(io_stall / 1000.0 AS DECIMAL(10,2)) AS [Espera Total (segundos)],
    CAST(num_of_bytes_read / 1024.0 / 1024.0 AS DECIMAL(10,2)) AS [Leído (MB)]
FROM sys.dm_io_virtual_file_stats(NULL, NULL)
ORDER BY io_stall DESC;
