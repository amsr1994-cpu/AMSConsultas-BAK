-- Deadlocks por minuto
SELECT 
    cntr_value AS [Total Deadlocks Detectados],
    'Desde el último reinicio del servicio' AS [Periodo]
FROM sys.dm_os_performance_counters
WHERE object_name LIKE '%Locks%'
  AND counter_name = 'Number of Deadlocks/sec'
  AND instance_name = '_Total';
