-- Tiempo total de ejecución por consulta (Tendencias)
SELECT TOP 20
    qt.query_sql_text,
    CAST(rs.avg_duration * rs.count_executions / 1000000.0 AS DECIMAL(10,2)) AS Tiempo_Total_Segundos,
    rs.count_executions AS Ejecuciones
FROM sys.query_store_query_text AS qt
JOIN sys.query_store_query AS q ON qt.query_text_id = q.query_text_id
JOIN sys.query_store_plan AS p ON q.query_id = p.query_id
JOIN sys.query_store_runtime_stats AS rs ON p.plan_id = rs.plan_id
ORDER BY Tiempo_Total_Segundos DESC;