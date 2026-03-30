-- Origen: {Origen} | Destino: {Destino}
-- Migración de la Escala de Hamilton a la tabla global de Incidencias (Psicología)

INSERT INTO {Destino}.dbo.Incidencias 
(ResidenteId, FechaInsercion, FechaRegistro, IdTipoIncidencia, Descripcion)
SELECT 
    r.IdResidenteResiteVIP AS ResidenteId,
    rf.Fecha,
    rf.Fecha,
    15, -- ID asignado a Psicología/Escalas Psicológicas
    'Escala realizada: Escala de ansiedad de Hamilton.'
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
FROM {Origen}.dbo.[ValAnsHamilton] rf
INNER JOIN {Origen}.dbo.Residentes r 
    ON rf.IdResidente = r.IdResidente
WHERE r.IdResidenteResiteVIP IS NOT NULL;

-- Reporte de filas para la interfaz web
SELECT @@ROWCOUNT AS FilasAfectadas;