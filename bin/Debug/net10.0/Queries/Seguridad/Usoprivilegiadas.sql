  -- Uso de cuentas privilegiadas
  SELECT 
    p.name AS [Login],
    p.type_desc AS [Tipo],
    p.is_disabled AS [Deshabilitado],
    p.create_date AS [Fecha Creación]
FROM sys.server_principals p
JOIN sys.server_role_members rm ON p.principal_id = rm.member_principal_id
JOIN sys.server_principals r ON rm.role_principal_id = r.principal_id
WHERE r.name = 'sysadmin';