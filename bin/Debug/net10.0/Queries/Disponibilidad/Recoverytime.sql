-- Tiempo de Recuperación (Recovery Time)
EXEC xp_readerrorlog 0, 1, N'Recovery is complete', N'';
-- O esta otra variante para ver el tiempo por base de datos:
EXEC xp_readerrorlog 0, 1, N'Recovery of database', N'';