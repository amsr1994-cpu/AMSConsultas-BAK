-- CPU por consulta
SELECT TOP 20
    st.text AS [Consulta],
    qs.total_worker_time / qs.execution_count AS [CPU Promedio (ms)],
    qs.execution_count AS [Ejecuciones],
    qs.max_worker_time AS [Máximo CPU (ms)],
    qs.total_worker_time / 1000 AS [CPU Total acumulado (s)]
FROM sys.dm_exec_query_stats AS qs
CROSS APPLY sys.dm_exec_sql_text(qs.sql_handle) AS st
ORDER BY [CPU Promedio (ms)] DESC;
