  -- Tiempo promedio de espera (Wait Time)
  SELECT 
    wait_type AS [Tipo de Espera], 
    wait_time_ms / 1000.0 AS [Tiempo Espera (s)],
    waiting_tasks_count AS [Tareas Esperando]
FROM sys.dm_os_wait_stats
WHERE [wait_time_ms] > 0
AND [wait_type] NOT IN ('SLEEP_TASK', 'BROKER_TASK_STOP', 'DIRTY_PAGE_POLL', 'HADR_FILESTREAM_IOMGR_IOCOMPLETION')
ORDER BY [wait_time_ms] DESC;