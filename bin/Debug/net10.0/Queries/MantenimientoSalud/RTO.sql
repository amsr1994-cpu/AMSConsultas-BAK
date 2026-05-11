-- Tiempo de restauración estimado (RTO)
SELECT 
    database_id, 
    DB_NAME(database_id) AS [Base de Datos],
    command AS [Acción],
    percent_complete AS [% Completado],
    estimated_completion_time / 1000 AS [Segundos Restantes Estimados]
FROM sys.dm_exec_requests
WHERE command IN ('RESTORE DATABASE', 'RECOVERY');
