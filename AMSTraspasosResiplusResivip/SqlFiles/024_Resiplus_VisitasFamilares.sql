-- Origen: {Origen} | Destino: {Destino}
-- Migración del histórico de visitas de familiares a residentes

INSERT INTO {Destino}.dbo.Visitas 
(
    ResidenteId,
    FechaDesde,
    FechaHasta,
    NVisitantes,
    Visitantes,
    Observaciones,
    FechaCreacion,
    GUID_Registro,
    Id_Creador
)
SELECT
    r.IdResidenteResiteVIP AS ResidenteId,
    rf.FechaHoraEntrada,
    rf.FechaHoraSalida,
    rf.NumeroPersonas,
    rf.Familiar,
    rf.Observaciones,
    GETDATE(),
    NEWID(), -- Generamos un GUID único para el registro de destino
    1 -- ID del creador por defecto (Admin/Sistema)
FROM {Origen}.dbo.VisitasFamiliares rf
INNER JOIN {Origen}.dbo.Residentes r
    ON rf.IdResidente = r.IdResidente
WHERE r.IdResidenteResiteVIP IS NOT NULL;

-- Reporte de filas para la interfaz web
SELECT @@ROWCOUNT AS FilasAfectadas;