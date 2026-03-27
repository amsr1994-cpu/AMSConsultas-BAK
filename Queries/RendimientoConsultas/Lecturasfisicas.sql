-- Lecutras físicas
SELECT TOP 20
    st.text AS [Consulta],
    qs.total_physical_reads / qs.execution_count AS [Promedio Lecturas Físicas],
    qs.execution_count AS [Ejecuciones],
    qs.total_physical_reads AS [Total Lecturas Físicas]
FROM sys.dm_exec_query_stats AS qs
CROSS APPLY sys.dm_exec_sql_text(qs.sql_handle) AS st
ORDER BY [Promedio Lecturas Físicas] DESC;
