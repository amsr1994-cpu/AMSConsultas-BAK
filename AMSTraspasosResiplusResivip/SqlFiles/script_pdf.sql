// 2. SCRIPT MAESTRO ConsultasSqlController: Procesamiento de PDFs mediante Cursor
// Hemos optimizado el Cursor para que traiga el IDDocumento y así marcarlo como migrado fácilmente
string sqlCargaPDF = $@"
DECLARE @Procesados INT = 0;
DECLARE @IdDocGenerado INT;
DECLARE @Binario VARBINARY(MAX);
DECLARE @IdResDestino INT;
DECLARE @IdDocOriginal INT;
DECLARE @NombreFichero VARCHAR(255);

DECLARE cur_migracion_pdf CURSOR FOR
SELECT TOP 10
    f.[Documento],           -- Columna binaria (0x2550...)
    v.Id,                    -- ID del residente en el destino
    f.[IDDocumento],         -- ID original para el UPDATE posterior
    'Doc_PDF_' + CAST(f.[IDDocumento] AS VARCHAR) -- Nombre generado
FROM [DatosInformes_001_01].dbo.[documentos] f
INNER JOIN [DatosResidencia_001_01].dbo.Residentes r ON f.[IDIndiceDocumento] = r.[IDResidente]
INNER JOIN [{req.DbVipPrincipal}].dbo.Residentes v 
    ON LTRIM(RTRIM(r.DNI)) = LTRIM(RTRIM(v.Nif))
WHERE f.RPQMigrationStatus = 0;

OPEN cur_migracion_pdf;
FETCH NEXT FROM cur_migracion_pdf INTO @Binario, @IdResDestino, @IdDocOriginal, @NombreFichero;

WHILE @@FETCH_STATUS = 0
BEGIN
    -- A. Insertamos el archivo en la tabla de Documentos de destino
    INSERT INTO [{req.DbVipDocumentos}].dbo.Documentos 
        (Nombre, Documento, Extension, TipoDocumento, Formato)
    VALUES 
        (@NombreFichero, @Binario, '.pdf', 2, 'PDF');

    SET @IdDocGenerado = SCOPE_IDENTITY(); 

    -- B. Creamos la relación entre el archivo y el residente
    INSERT INTO [{req.DbVipDocumentos}].dbo.RelacionDocumento 
        (Identificativo, DocumentosId, FechaInserción, ClaveInt, Departamento)
    VALUES 
        (@IdResDestino, @IdDocGenerado, GETDATE(), 0, 0);

    -- C. Marcamos como procesado en la tabla de origen usando el ID exacto
    UPDATE [DatosInformes_001_01].dbo.[documentos] 
    SET RPQMigrationStatus = 1 
    WHERE IDDocumento = @IdDocOriginal;

    SET @Procesados = @Procesados + 1;
    FETCH NEXT FROM cur_migracion_pdf INTO @Binario, @IdResDestino, @IdDocOriginal, @NombreFichero;
END

CLOSE cur_migracion_pdf;
DEALLOCATE cur_migracion_pdf;

-- Devolvemos el total para el reporte
SELECT @Procesados;";