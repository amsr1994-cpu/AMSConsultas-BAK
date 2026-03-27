-- Número de conexiones activas
SELECT 
    db_name(database_id) AS [Base de Datos], 
    COUNT(session_id) AS [Conexiones Activas]
FROM sys.dm_exec_sessions
WHERE is_user_process = 1
GROUP BY database_id;