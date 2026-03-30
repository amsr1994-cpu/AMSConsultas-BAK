-- Origen: {Origen} | Destino: {Destino}
-- Migración del historial de patologías y antecedentes médicos

INSERT INTO {Destino}.dbo.Antecedentes 
(
    ResidenteId,
    Fecha,
    TipoPatologias,
    Observaciones
)
SELECT
    r.IdResidenteResiteVIP AS ResidenteId,
    rf.Fecha,
    14, -- ID para antecedentes en la base de destino
    CAST(af.Antecedente AS NVARCHAR(MAX))
        + CASE 
            WHEN rf.Observaciones IS NULL OR LTRIM(RTRIM(CAST(rf.Observaciones AS NVARCHAR(MAX)))) = ''
            THEN ''
            ELSE ' ,Observaciones: ' + CAST(rf.Observaciones AS NVARCHAR(MAX))
          END
FROM {Origen}.dbo.ResiAntecedentes rf
INNER JOIN {Origen}.dbo.Residentes r
    ON rf.IdResidente = r.IdResidente
LEFT JOIN {Origen}.dbo.Antecedentes af
    ON af.IDAntecedente = rf.IDAntecedente
WHERE r.IdResidenteResiteVIP IS NOT NULL;

-- Indispensable para que la web marque el número de filas procesadas
SELECT @@ROWCOUNT AS FilasAfectadas;