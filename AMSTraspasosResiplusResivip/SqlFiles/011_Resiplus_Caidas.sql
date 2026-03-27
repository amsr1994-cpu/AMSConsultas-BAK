-- Created by GitHub Copilot in SSMS - review carefully before executing

INSERT INTO AyFaResidenciaGestora.dbo.Caidas 
(
    ResidenteId,
    FechaInsercion,
    FechaCaida,
    Lugar,
    Causa,
    ConsecuenciasAparentes,
    Observaciones
)
SELECT
    r.IdResidenteResiteVIP AS ResidenteId,
    GETDATE(),
    rf.FechaHora,
    LEFT(CAST(af.LugarCaida AS NVARCHAR(MAX)), 50),  
    LEFT(CAST(rf.Causas AS NVARCHAR(MAX)), 50),      
    LEFT(CAST(rf.Consecuencias AS NVARCHAR(MAX)), 75),
    LEFT(CAST(rf.Observaciones AS NVARCHAR(MAX)), 1000)
FROM DatosResidencia_001_01.dbo.ResiCaidas rf
INNER JOIN DatosResidencia_001_01.dbo.Residentes r
    ON rf.IdResidente = r.IdResidente
LEFT JOIN DatosResidencia_001_01.dbo.LugaresCaidas af
    ON af.IDLugarCaida = rf.IDLugarCaida
WHERE r.IdResidenteResiteVIP IS NOT NULL;