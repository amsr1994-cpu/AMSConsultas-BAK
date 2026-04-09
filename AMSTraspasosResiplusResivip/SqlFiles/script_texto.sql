string sqlCargaTexto = $@"
    DECLARE @IdResDestino INT;
    DECLARE @NotaTexto NVARCHAR(MAX);
    DECLARE @FechaNota DATETIME;

    DECLARE cur_migracion_texto CURSOR FOR
    SELECT 
        f.[Observaciones],       -- <--- La columna con el texto
        f.[Fecha],               -- <--- La fecha original de la nota
        v.Id                     -- ID del residente en el destino
    FROM [DatosInformes_001_01].dbo.[NotasResidente] f
    INNER JOIN [DatosResidencia_001_01].dbo.Residentes r ON f.[IDResidente] = r.[IDResidente]
    INNER JOIN [{req.DbVipPrincipal}].dbo.Residentes v 
        ON LTRIM(RTRIM(r.DNI)) = LTRIM(RTRIM(v.Nif))
    WHERE f.RPQMigrationStatus = 0;

    OPEN cur_migracion_texto;
    FETCH NEXT FROM cur_migracion_texto INTO @NotaTexto, @FechaNota, @IdResDestino;

    WHILE @@FETCH_STATUS = 0
    BEGIN
        -- Insertamos directamente en la tabla de destino (ej: NotasEvolutivas)
        INSERT INTO [{req.DbVipPrincipal}].dbo.NotasEvolutivas 
            (ResidenteId, Contenido, FechaNota, TipoNota)
        VALUES 
            (@IdResDestino, @NotaTexto, @FechaNota, 'Migración');

        -- Marcamos como migrado en origen
        UPDATE [DatosInformes_001_01].dbo.[NotasResidente] 
        SET RPQMigrationStatus = 1 
        WHERE ...; -- (Usando el ID de la nota)

        FETCH NEXT FROM cur_migracion_texto INTO @NotaTexto, @FechaNota, @IdResDestino;
    END

    CLOSE cur_migracion_texto;
    DEALLOCATE cur_migracion_texto;";