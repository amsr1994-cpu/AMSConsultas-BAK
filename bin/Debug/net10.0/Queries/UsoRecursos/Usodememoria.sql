-- Uso de memoria (Asignada vs Disponible)
SELECT
    total_physical_memory_kb / 1024 AS [Total_RAM_MB],
    available_physical_memory_kb / 1024 AS [RAM_Libre_MB],
    system_memory_state_desc AS [Estado_Memoria]
FROM sys.dm_os_sys_memory;
