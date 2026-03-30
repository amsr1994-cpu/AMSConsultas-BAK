-- Origen: {Origen} | Destino: {Destino}
-- Migración de la historia clínica médica, consolidando motivo, exploración y tratamiento

INSERT INTO {Destino}.dbo.HistoriaClinica 
(
    ResidenteId,
    FechaInsercion,
    FechaRegistro,
    Descripcion,
    Tipo
)
SELECT
    r.IdResidenteResiteVIP AS ResidenteId,
    GETDATE(),
    rf.Fecha,
    -- Concatenación inteligente para mantener toda la información médica en un solo campo
    COALESCE(CAST(rf.MotivoConsulta AS NVARCHAR(MAX)), '') + 
    CASE WHEN rf.Exploracion IS NOT NULL 
        THEN ' Exploracion: ' + CAST(rf.Exploracion AS NVARCHAR(MAX)) 
        ELSE '' 
    END +
    CASE WHEN rf.Tratamiento IS NOT NULL 
        THEN ' Tratamiento: ' + CAST(rf.Tratamiento AS NVARCHAR(MAX)) 
        ELSE '' 
    END,
    LEFT(CAST(rf.Descripcion AS NVARCHAR(MAX)), 50) -- Truncado de seguridad para el campo Tipo
FROM {Origen}.dbo.ControlesSeguimientos rf
INNER JOIN {Origen}.dbo.Residentes r
    ON rf.IdResidente = r.IdResidente
WHERE r.IdResidenteResiteVIP IS NOT NULL;

-- Reporte de filas para la interfaz web
SELECT @@ROWCOUNT AS FilasAfectadas;