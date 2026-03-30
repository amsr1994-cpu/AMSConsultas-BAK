-- Origen: {Origen} | Destino: {Destino}
-- Migración del histórico de vacunas administradas a cada residente

INSERT INTO {Destino}.dbo.Vacunas 
(
    ResidenteId,
    TipoVacuna,
    FechaVacuna,
    Observaciones,
    Activo
)
SELECT
    r.IdResidenteResiteVIP AS ResidenteId,
    v.Vacuna, -- Nombre de la vacuna traído de la tabla maestra
    rf.FechaHora,
    rf.Observaciones,
    1 -- Estado activo por defecto
FROM {Origen}.dbo.ResiVacunas rf
INNER JOIN {Origen}.dbo.Residentes r -- Corregido: antes nombre fijo
    ON rf.IdResidente = r.IdResidente
LEFT JOIN {Origen}.dbo.Vacunas v -- Corregido: antes nombre fijo
    ON rf.IDVacuna = v.IDVacuna
WHERE r.IdResidenteResiteVIP IS NOT NULL;

-- Reporte de filas para la interfaz web
SELECT @@ROWCOUNT AS FilasAfectadas;