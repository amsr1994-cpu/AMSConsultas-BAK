-- Consultas más frecuentes
SELECT TOP 20
    st.text AS [Consulta],
    qs.execution_count AS [Veces Ejecutada],
    qs.total_elapsed_time / qs.execution_count / 1000 AS [Promedio ms],
    qs.last_execution_time AS [Última vez ejecutada]
FROM sys.dm_exec_query_stats AS qs
CROSS APPLY sys.dm_exec_sql_text(qs.sql_handle) AS st
ORDER BY [Veces Ejecutada] DESC;
