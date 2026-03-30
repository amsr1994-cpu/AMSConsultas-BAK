-- Origen: {Origen} | Destino: {Destino}
-- Migración de la escala GDS a la tabla consolidada de Incidencias

INSERT INTO {Destino}.dbo.Incidencias 
(ResidenteId, FechaInsercion, FechaRegistro, IdTipoIncidencia, Descripcion)
SELECT 
    r.IdResidenteResiteVIP AS ResidenteId,
    rf.Fecha,
    rf.Fecha,
    15, -- ID para Psicología
    'Escala realizada: Escala de deteriodo global (GDS).'
    + CASE 
        WHEN rf.MMSE IS NOT NULL 
        THEN ' Resultado: ' + CONVERT(VARCHAR(50), rf.MMSE)
        ELSE ''
      END
    + CASE 
        WHEN rf.Observaciones IS NOT NULL 
             AND LTRIM(RTRIM(CONVERT(VARCHAR(MAX), rf.Observaciones))) <> '' 
        THEN ' Observaciones: ' + CONVERT(VARCHAR(MAX), rf.Observaciones)
        ELSE '' 
      END
    + CASE 
        WHEN rf.Valoracion IS NOT NULL 
             AND LTRIM(RTRIM(CONVERT(VARCHAR(MAX), rf.Valoracion))) <> '' 
        THEN ' Valoración: ' + CONVERT(VARCHAR(MAX), rf.Valoracion)
        ELSE '' 
      END
FROM {Origen}.dbo.[ValCogGds] rf
INNER JOIN {Origen}.dbo.Residentes r 
    ON rf.IdResidente = r.IdResidente
WHERE r.IdResidenteResiteVIP IS NOT NULL;

-- Reporte de filas para la interfaz web
SELECT @@ROWCOUNT AS FilasAfectadas;