-- Frecuencia de backups
SELECT 
    sd.name AS [Base de Datos],
    MAX(bs.backup_finish_date) AS [Último Backup],
    DATEDIFF(day, MAX(bs.backup_finish_date), GETDATE()) AS [Días desde el último]
FROM master.sys.databases sd
LEFT JOIN msdb.dbo.backupset bs ON sd.name = bs.database_name
GROUP BY sd.name;
