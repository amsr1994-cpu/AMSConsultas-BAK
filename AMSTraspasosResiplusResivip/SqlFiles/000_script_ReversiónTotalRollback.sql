-- =============================================
-- SCRIPT DE REVERSIÓN: Limpieza de Migración
-- Fecha: 08/04/2026
-- =============================================

BEGIN TRANSACTION; -- Usamos una transacción por seguridad

BEGIN TRY
    -- 1. LIMPIEZA EN DESTINO (AyFaResidenciaJontoyaDOC)
    -- Primero borramos las relaciones (por las claves foráneas)
    DELETE FROM [AyFaResidenciaJontoyaDOC].dbo.RelacionDocumento
    WHERE DocumentosId IN (
        SELECT Id FROM [AyFaResidenciaJontoyaDOC].dbo.Documentos 
        WHERE Nombre LIKE 'Doc_PDF_%' OR Nombre LIKE 'Foto_Enser_%'
    );

    -- Luego borramos los archivos físicos (binarios)
    DELETE FROM [AyFaResidenciaJontoyaDOC].dbo.Documentos
    WHERE Nombre LIKE 'Doc_PDF_%' OR Nombre LIKE 'Foto_Enser_%';

    -- 2. RESETEO EN ORIGEN (DatosInformes_001_01)
    -- Volvemos a poner los semáforos en 0 para poder reintentar
    UPDATE [DatosInformes_001_01].dbo.documentos 
    SET RPQMigrationStatus = 0 
    WHERE RPQMigrationStatus = 1;

    UPDATE [DatosInformes_001_01].dbo.FotosEnseres 
    SET RPQMigrationStatus = 0 
    WHERE RPQMigrationStatus = 1;

    PRINT '>>> ROLLBACK COMPLETADO: Datos eliminados en destino y reseteados en origen.';
    COMMIT; -- Si todo ha ido bien, confirmamos los cambios
END TRY
BEGIN CATCH
    ROLLBACK; -- Si hay un error (ej. clave foránea bloqueada), deshacemos todo
    PRINT '>>> ERROR EN EL ROLLBACK: ' + ERROR_MESSAGE();
END CATCH