-- Consultas Planes de ejecución reutilizados
SELECT TOP 20
    st.text AS [Consulta],
    cp.usecounts AS [Veces Reutilizado],
    cp.cacheobjtype AS [Tipo Objeto Cache],
    cp.size_in_bytes / 1024 AS [Tamaño en KB]
FROM sys.dm_exec_cached_plans AS cp
CROSS APPLY sys.dm_exec_sql_text(cp.plan_handle) AS st
WHERE cp.cacheobjtype = 'Compiled Plan'
ORDER BY cp.usecounts DESC;
