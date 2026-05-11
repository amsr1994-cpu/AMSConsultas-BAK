-- Lecturas lógicas
SELECT TOP 20
    st.text AS [Consulta],
    qs.total_logical_reads / qs.execution_count AS [Promedio Lecturas Lógicas],
    qs.max_logical_reads AS [Máximo Lecturas Lógicas],
    qs.execution_count AS [Ejecuciones]
FROM sys.dm_exec_query_stats AS qs
CROSS APPLY sys.dm_exec_sql_text(qs.sql_handle) AS st
ORDER BY [Promedio Lecturas Lógicas] DESC;
