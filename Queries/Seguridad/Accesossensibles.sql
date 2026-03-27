-- Accesos a objetos sensibles
SELECT 
    des.session_id AS [ID Sesión],
    des.login_name AS [Usuario],
    dest.text AS [Consulta/Objeto Tocado],
    des.program_name AS [Aplicación],
    der.start_time AS [Hora Inicio]
FROM sys.dm_exec_sessions AS des
INNER JOIN sys.dm_exec_requests AS der ON des.session_id = der.session_id
CROSS APPLY sys.dm_exec_sql_text(der.sql_handle) AS dest
WHERE des.is_user_process = 1 -- Solo usuarios reales, no procesos internos
  AND dest.text NOT LIKE '%sys.%'; -- Ignoramos consultas a tablas del sistema
