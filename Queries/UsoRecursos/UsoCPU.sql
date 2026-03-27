-- Uso de CPU del servidor
SELECT TOP 1 
    record_id,
    [SQLServer_CPU_Usage] = SQLProcessUtilization,
    [System_Idle_Process] = SystemIdle,
    [Other_Process_CPU_Usage] = 100 - SystemIdle - SQLProcessUtilization,
    EventTime = DATEADD(ms, -1 * ((SELECT ms_ticks FROM sys.dm_os_sys_info) - timestamp), GETDATE())
FROM (
    SELECT record.value('(./Record/@id)[1]', 'int') AS record_id,
        record.value('(./Record/SchedulerMonitorEvent/SystemHealth/SystemIdle)[1]', 'int') AS SystemIdle,
        record.value('(./Record/SchedulerMonitorEvent/SystemHealth/ProcessUtilization)[1]', 'int') AS SQLProcessUtilization,
        timestamp
    FROM (
        SELECT timestamp, CONVERT(xml, record) AS record 
        FROM sys.dm_os_ring_buffers 
        WHERE ring_buffer_type = N'RING_BUFFER_SCHEDULER_MONITOR'
        AND record LIKE '%<SystemHealth>%') AS x
) AS y
ORDER BY record_id DESC;
