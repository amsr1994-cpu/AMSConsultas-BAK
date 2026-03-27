INSERT INTO AyFaResidenciaGestora.dbo.Antecedentes 
(
    ResidenteId,
    Fecha,
    TipoPatologias,
    Observaciones
)
SELECT
    r.IdResidenteResiteVIP AS ResidenteId,
    rf.Fecha,
    14,
    CAST(af.Antecedente AS NVARCHAR(MAX))
        + CASE 
            WHEN rf.Observaciones IS NULL OR LTRIM(RTRIM(CAST(rf.Observaciones AS NVARCHAR(MAX)))) = ''
            THEN ''
            ELSE ' ,Observaciones: ' + CAST(rf.Observaciones AS NVARCHAR(MAX))
          END
FROM DatosResidencia_001_01.dbo.ResiAntecedentes rf
INNER JOIN DatosResidencia_001_01.dbo.Residentes r
    ON rf.IdResidente = r.IdResidente
LEFT JOIN DatosResidencia_001_01.dbo.Antecedentes af
    ON af.IDAntecedente = rf.IDAntecedente
WHERE r.IdResidenteResiteVIP IS NOT NULL;