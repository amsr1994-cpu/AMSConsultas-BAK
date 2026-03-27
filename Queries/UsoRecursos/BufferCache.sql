-- Buffer Cache Hit Ratio
SELECT (a.cntr_value * 1.0 / b.cntr_value) * 100.0 AS [Buffer Cache Hit Ratio %]
FROM sys.dm_os_performance_counters  a
JOIN  sys.dm_os_performance_counters  b 
  ON  a.object_name = b.object_name
WHERE a.counter_name = 'Buffer cache hit ratio'
  AND b.counter_name = 'Buffer cache hit ratio base'
  AND a.object_name LIKE '%Buffer Manager%';
