-- Longest blocking session
SELECT 
    session_id, 
    blocking_session_id, 
    wait_time / 1000 AS [Segundos Bloqueado], 
    last_wait_type, 
    wait_resource
FROM sys.dm_exec_requests
WHERE blocking_session_id <> 0;
