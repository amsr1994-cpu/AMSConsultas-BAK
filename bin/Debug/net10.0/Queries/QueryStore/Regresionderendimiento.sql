-- Regresión de rendimiento
SELECT 
    q.query_id,
    qt.query_sql_text,
    CAST(rs1.avg_duration AS DECIMAL(10,2)) AS Duracion_Antigua_ms,
    CAST(rs2.avg_duration AS DECIMAL(10,2)) AS Duracion_Nueva_ms,
    CAST((rs2.avg_duration - rs1.avg_duration) AS DECIMAL(10,2)) AS Empeoramiento_ms
FROM sys.query_store_query AS q
JOIN sys.query_store_query_text AS qt ON q.query_text_id = qt.query_text_id
JOIN sys.query_store_plan AS p ON q.query_id = p.query_id
JOIN sys.query_store_runtime_stats AS rs1 ON p.plan_id = rs1.plan_id
JOIN sys.query_store_runtime_stats AS rs2 ON p.plan_id = rs2.plan_id
WHERE rs1.runtime_stats_interval_id < rs2.runtime_stats_interval_id
AND rs2.avg_duration > rs1.avg_duration * 1.5 -- Solo si ha empeorado más de un 50%
ORDER BY Empeoramiento_ms DESC;
