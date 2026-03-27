-- Consultas Tiempo promedio de ejecución
SELECT TOP 20
    SUBSTRING(st.text, (qs.statement_start_offset/2) + 1,
    ((CASE statement_end_offset
        WHEN -1 THEN DATALENGTH(st.text)
        ELSE qs.statement_end_offset END
            - qs.statement_start_offset)/2) + 1) AS [Consulta],
    qs.execution_count AS [Ejecuciones],
    (qs.total_elapsed_time / 1000.0) / qs.execution_count AS [Promedio ms],
    qp.query_plan AS [Plan_Visual]
FROM sys.dm_exec_query_stats AS qs
CROSS APPLY sys.dm_exec_sql_text(qs.sql_handle) AS st
CROSS APPLY sys.dm_exec_query_plan(qs.plan_handle) AS qp -- Columna corregida
ORDER BY [Promedio ms] DESC;
