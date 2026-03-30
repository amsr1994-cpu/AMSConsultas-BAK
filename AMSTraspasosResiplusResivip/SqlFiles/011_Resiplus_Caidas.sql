-- Origen: {Origen} | Destino: {Destino}
-- Migración del registro histórico de caídas de residentes

INSERT INTO {Destino}.dbo.Caidas 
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
    GETDATE(), -- Marcamos el momento exacto del traspaso
    rf.FechaHora,
    LEFT(CAST(af.LugarCaida AS NVARCHAR(MAX)), 50),   
    LEFT(CAST(rf.Causas AS NVARCHAR(MAX)), 50),      
    LEFT(CAST(rf.Consecuencias AS NVARCHAR(MAX)), 75),
    LEFT(CAST(rf.Observaciones AS NVARCHAR(MAX)), 1000)
FROM {Origen}.dbo.ResiCaidas rf
INNER JOIN {Origen}.dbo.Residentes r
    ON rf.IdResidente = r.IdResidente
LEFT JOIN {Origen}.dbo.LugaresCaidas af
    ON af.IDLugarCaida = rf.IDLugarCaida
WHERE r.IdResidenteResiteVIP IS NOT NULL;

-- Indispensable para que la web marque el número de filas procesadas
SELECT @@ROWCOUNT AS FilasAfectadas;