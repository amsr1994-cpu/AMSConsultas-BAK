-- Origen: {Origen} | Destino: {Destino}
-- Migración de registros de tensión arterial combinando Sistólica/Diastólica

INSERT INTO {Destino}.dbo.Constantes 
(
    ResidenteId,
    FechaInsercion,
    FechaRegistro,
    Tension
)
SELECT
    r.IdResidenteResiteVIP AS ResidenteId,
    rf.FechaHora,
    rf.FechaHora,
    -- Concatenamos los valores para el formato estándar SYS/DIA
    CAST(CAST(rf.Sistolica AS INT) AS VARCHAR(10)) + '/' + CAST(CAST(rf.Diastolica AS INT) AS VARCHAR(10))
FROM {Origen}.dbo.ResiTension rf
INNER JOIN {Origen}.dbo.Residentes r
    ON rf.IdResidente = r.IdResidente
WHERE r.IdResidenteResiteVIP IS NOT NULL;

-- Reporte de filas para la interfaz web
SELECT @@ROWCOUNT AS FilasAfectadas;