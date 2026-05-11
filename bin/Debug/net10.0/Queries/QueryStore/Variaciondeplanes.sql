-- Variación de planes
SELECT 
    query_id, 
    count(plan_id) AS Numero_de_Planes
FROM sys.query_store_plan
GROUP BY query_id
HAVING count(plan_id) > 1
ORDER BY Numero_de_Planes DESC;
