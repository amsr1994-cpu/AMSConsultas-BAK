-- Consultas con más consumo de recursos
SELECT TOP 20
    st.text AS [Consulta],
    (qs.total_worker_time + qs.total_logical_reads + qs.total_logical_writes) AS [Puntaje de Recurso],
    qs.execution_count AS [Ejecuciones],
    qs.total_worker_time / 1000 AS [CPU (ms)],
    qs.total_logical_reads AS [Lecturas Lógicas]
FROM sys.dm_exec_query_stats AS qs
CROSS APPLY sys.dm_exec_sql_text(qs.sql_handle) AS st
ORDER BY [Puntaje de Recurso] DESC;
