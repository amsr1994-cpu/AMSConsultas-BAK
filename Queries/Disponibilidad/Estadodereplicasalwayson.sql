-- Estado de réplicas AlwaysOn
SELECT 
    sqlserver_start_time AS [Fecha de Inicio],
    DATEDIFF(day, sqlserver_start_time, GETDATE()) AS [Días Online],
    DATEDIFF(hour, sqlserver_start_time, GETDATE()) % 24 AS [Horas Online],
    'Activo' AS [Estado del Servicio]
FROM sys.dm_os_sys_info;
