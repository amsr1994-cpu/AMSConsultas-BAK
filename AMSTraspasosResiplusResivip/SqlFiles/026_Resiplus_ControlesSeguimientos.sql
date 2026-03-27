-- Created by GitHub Copilot in SSMS - review carefully before executing
INSERT INTO AyFaResidenciaGestora.dbo.HistoriaClinica 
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
    COALESCE(CAST(rf.MotivoConsulta AS NVARCHAR(MAX)), '') + 
    CASE WHEN rf.Exploracion IS NOT NULL 
    THEN ' Exploracion: ' + CAST(rf.Exploracion AS NVARCHAR(MAX)) 
    ELSE '' 
    END +
    CASE WHEN rf.Tratamiento IS NOT NULL 
    THEN ' Tratamiento: ' + CAST(rf.Tratamiento AS NVARCHAR(MAX)) 
    ELSE '' 
    END,
    LEFT(CAST(rf.Descripcion AS NVARCHAR(MAX)), 50)  -- Convierte primero, luego trunca
FROM DatosResidencia_001_01.dbo.ControlesSeguimientos rf
INNER JOIN DatosResidencia_001_01.dbo.Residentes r
    ON rf.IdResidente = r.IdResidente
WHERE r.IdResidenteResiteVIP IS NOT NULL;