-- Page Life Expectancy (PLE)
SELECT cntr_value AS [Page Life Expectancy (segundos)]
FROM sys.dm_os_performance_counters
WHERE object_name LIKE '%Buffer Manager%'
AND counter_name = 'Page life expectancy';
