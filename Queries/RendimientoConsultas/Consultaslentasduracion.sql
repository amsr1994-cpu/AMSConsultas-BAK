-- Consultas más lentas por duración
SELECT TOP 20
    st.text AS [Consulta],
    qs.total_elapsed_time / 1000000 AS [Duración Total (s)],
    qs.total_elapsed_time / qs.execution_count / 1000 AS [Duración Promedio (ms)],
    qs.execution_count AS [Ejecuciones]
FROM sys.dm_exec_query_stats AS qs
CROSS APPLY sys.dm_exec_sql_text(qs.sql_handle) AS st
ORDER BY [Duración Total (s)] DESC;
