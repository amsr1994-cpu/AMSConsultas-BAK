-- Latencia de réplica secundaria
SELECT 
    ar.replica_server_name, 
    drs.database_id, 
    drs.log_send_queue_size AS [Log_Pendiente_Enviar_KB], 
    drs.redo_queue_size AS [Log_Pendiente_Aplicar_KB]
FROM sys.dm_hadr_database_replica_states drs
JOIN sys.availability_replicas ar ON drs.replica_id = ar.replica_id;
