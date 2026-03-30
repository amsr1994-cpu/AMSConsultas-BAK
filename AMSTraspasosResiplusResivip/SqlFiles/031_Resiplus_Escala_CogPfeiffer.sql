-- Origen: {Origen} | Destino: {Destino}
-- Migración de la valoración cognitiva de Pfeiffer a la tabla de Incidencias

INSERT INTO {Destino}.dbo.Incidencias 
(ResidenteId, FechaInsercion, FechaRegistro, IdTipoIncidencia, Descripcion)
SELECT 
    r.IdResidenteResiteVIP AS ResidenteId,
    rf.Fecha,
    rf.Fecha,
    15, -- ID para Psicología/Valoraciones
    'Escala realizada: Escala cognitiva de Pfeiffer.'
    + CASE 
        WHEN rf.Resultado IS NOT NULL 
        THEN ' Resultado: ' + CONVERT(VARCHAR(50), rf.Resultado)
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
FROM {Origen}.dbo.[ValCogPfeiffer] rf
INNER JOIN {Origen}.dbo.Residentes r 
    ON rf.IdResidente = r.IdResidente
WHERE r.IdResidenteResiteVIP IS NOT NULL;

-- Reporte de filas para la interfaz web
SELECT @@ROWCOUNT AS FilasAfectadas;