  -- Memory Grants Pending
  SELECT cntr_value AS [Consultas esperando memoria (Grants Pending)]
FROM sys.dm_os_performance_counters
WHERE object_name LIKE '%Memory Manager%'
AND counter_name = 'Memory Grants Pending';
