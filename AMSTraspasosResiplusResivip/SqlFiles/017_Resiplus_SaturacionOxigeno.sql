-- Origen: {Origen} | Destino: {Destino}
-- Migración de niveles de Saturación de Oxígeno (SpO2) a la tabla de Constantes

INSERT INTO {Destino}.dbo.Constantes 
(
    ResidenteId,
    FechaInsercion,
    FechaRegistro,
    SaturacionDeOxigeno
)
SELECT
    r.IdResidenteResiteVIP AS ResidenteId,
    rf.FechaHora,
    rf.FechaHora,
    rf.Sato2
FROM {Origen}.dbo.ResiSATO2 rf
INNER JOIN {Origen}.dbo.Residentes r
    ON rf.IdResidente = r.IdResidente
WHERE r.IdResidenteResiteVIP IS NOT NULL;

-- Reporte de filas para la interfaz web
SELECT @@ROWCOUNT AS FilasAfectadas;