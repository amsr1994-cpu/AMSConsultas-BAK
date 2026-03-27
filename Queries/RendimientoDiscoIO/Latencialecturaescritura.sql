-- Latencia de lectura/escritura (ms)
SELECT 
    DB_NAME(vfs.database_id) AS [Base de Datos],
    vfs.file_id,
    io_stall_read_ms / num_of_reads AS [Latencia Lectura (ms)],
    io_stall_write_ms / num_of_writes AS [Latencia Escritura (ms)],
    vfs.sample_ms / 1000 / 60 AS [Minutos desde el reinicio]
FROM sys.dm_io_virtual_file_stats(NULL, NULL) AS vfs
WHERE num_of_reads > 0 AND num_of_writes > 0
ORDER BY [Latencia Lectura (ms)] DESC;
