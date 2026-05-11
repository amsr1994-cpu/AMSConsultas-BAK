-- Top consultas por CPU/Duración (Ranking Histórico)
SELECT TOP 20
    qt.query_sql_text,
    q.query_id,
    rs.count_executions AS Ejecuciones_Totales,
    rs.avg_cpu_time / 1000 AS CPU_Promedio_ms,
    rs.avg_logical_io_reads AS Lecturas_Promedio
FROM sys.query_store_query AS q
JOIN sys.query_store_query_text AS qt ON q.query_text_id = qt.query_text_id
JOIN sys.query_store_plan AS p ON q.query_id = p.query_id
JOIN sys.query_store_runtime_stats AS rs ON p.plan_id = rs.plan_id
ORDER BY rs.avg_cpu_time DESC;
