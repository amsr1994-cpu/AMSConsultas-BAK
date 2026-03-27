-- Cambios de roles y permisos
SELECT 
    StartTime,
    DatabaseName AS [Base de Datos], -- Cambiado de DBName a DatabaseName
    ObjectName,
    LoginName,
    EventClass,
    CASE EventClass 
        WHEN 108 THEN 'Add login to role'
        WHEN 110 THEN 'Add user to role'
        WHEN 152 THEN 'Change login password'
    END AS [Tipo de Cambio]
FROM sys.fn_trace_gettable((SELECT LEFT(path, LEN(path)-CHARINDEX('\', REVERSE(path))) + '\log.trc' 
                            FROM sys.traces WHERE is_default = 1), DEFAULT)
WHERE EventClass IN (108, 110, 152);
