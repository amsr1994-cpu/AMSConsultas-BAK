-- Throughput de IO(MB/s)
SELECT 
    SUM(num_of_bytes_read + num_of_bytes_written) / 1024 / 1024 AS [Total MB procesados],
    SUM(io_stall) / 1000 AS [Total Esperas (s)]
FROM sys.dm_io_virtual_file_stats(NULL, NULL);
