-- Waits por tipo
SELECT 
    wait_type, 
    waiting_tasks_count, 
    wait_time_ms, 
    max_wait_time_ms
FROM sys.dm_os_wait_stats
WHERE wait_type IN ('CXPACKET', 'PAGEIOLATCH_EX', 'PAGEIOLATCH_SH', 'SOS_SCHEDULER_YIELD')
ORDER BY wait_time_ms DESC;
