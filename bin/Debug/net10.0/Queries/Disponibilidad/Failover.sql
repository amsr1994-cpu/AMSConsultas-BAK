-- Failover
SELECT 
    object_name AS [Evento], 
    CAST(event_data AS XML).value('(/event/data[@name="previous_state"]/text)[1]', 'varchar(20)') AS [Estado Anterior],
    CAST(event_data AS XML).value('(/event/data[@name="current_state"]/text)[1]', 'varchar(20)') AS [Estado Actual],
    timestamp_utc AS [Fecha del Evento] -- Cambiado a timestamp_utc para evitar el error 207
FROM sys.fn_xe_file_target_read_file('AlwaysOn_health*.xel', null, null, null)
WHERE object_name = 'availability_replica_state_change'
ORDER BY timestamp_utc DESC;