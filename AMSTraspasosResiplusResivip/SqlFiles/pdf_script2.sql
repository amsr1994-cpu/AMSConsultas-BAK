// 2. SCRIPT MAESTRO: Procesamiento de IMÁGENES mediante Cursor
string sqlCargaImagenes = $@"
    DECLARE @Procesados INT = 0;
    DECLARE @IdDocGenerado INT;
    DECLARE @Binario VARBINARY(MAX);
    DECLARE @IdResDestino INT;
    DECLARE @IdFotoOriginal INT;
    DECLARE @NombreFichero VARCHAR(255);

    DECLARE cur_migracion_img CURSOR FOR
    SELECT TOP 10 
        f.[FotoEnser],           -- Columna binaria de la foto
        v.Id,                    -- ID del residente en el destino
        f.[IDFotoEnser],         -- ID original para el UPDATE
        'Foto_Enser_' + CAST(f.[IDFotoEnser] AS VARCHAR) -- Nombre generado
    FROM [DatosInformes_001_01].dbo.[FotosEnseres] f
    -- Vinculación con residente mediante la columna específica de fotos
    INNER JOIN [DatosResidencia_001_01].dbo.Residentes r ON f.[IDIndiceFotoEnser] = r.[IDResidente]
    INNER JOIN [{req.DbVipPrincipal}].dbo.Residentes v 
        ON LTRIM(RTRIM(r.DNI)) = LTRIM(RTRIM(v.Nif))
    WHERE f.RPQMigrationStatus = 0;

    OPEN cur_migracion_img;
    FETCH NEXT FROM cur_migracion_img INTO @Binario, @IdResDestino, @IdFotoOriginal, @NombreFichero;

    WHILE @@FETCH_STATUS = 0
    BEGIN
        -- A. Insertamos la imagen en la tabla de Documentos de destino
        -- Cambiamos Extension a '.jpg', TipoDocumento a 1 y Formato a 'Imagen'
        INSERT INTO [{req.DbVipDocumentos}].dbo.Documentos 
            (Nombre, Documento, Extension, TipoDocumento, Formato)
    VALUES 
            (@NombreFichero, @Binario, '.jpg', 1, 'Imagen');

        SET @IdDocGenerado = SCOPE_IDENTITY(); 

        -- B. Creamos la relación entre la imagen y el residente
        INSERT INTO [{req.DbVipDocumentos}].dbo.RelacionDocumento 
            (Identificativo, DocumentosId, FechaInserción, ClaveInt, Departamento)
        VALUES 
            (@IdResDestino, @IdDocGenerado, GETDATE(), 0, 0);

        -- C. Marcamos como procesado en la tabla de ORIGEN de fotos
        UPDATE [DatosInformes_001_01].dbo.[FotosEnseres] 
        SET RPQMigrationStatus = 1 
        WHERE IDFotoEnser = @IdFotoOriginal;

        SET @Procesados = @Procesados + 1;
        FETCH NEXT FROM cur_migracion_img INTO @Binario, @IdResDestino, @IdFotoOriginal, @NombreFichero;
    END

    CLOSE cur_migracion_img;
    DEALLOCATE cur_migracion_img;
                
    SELECT @Procesados;";