-- Consultas con más recompilaciones
SELECT TOP 20
    st.text AS [Consulta],
    qs.plan_generation_num AS [Nº de Recompilaciones],
    qs.execution_count AS [Ejecuciones],
    qs.last_execution_time AS [Última Ejecución]
FROM sys.dm_exec_query_stats AS qs
CROSS APPLY sys.dm_exec_sql_text(qs.sql_handle) AS st
WHERE qs.plan_generation_num > 1
ORDER BY qs.plan_generation_num DESC;