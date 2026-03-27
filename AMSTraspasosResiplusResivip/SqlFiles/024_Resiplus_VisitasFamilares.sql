INSERT INTO AyFaResidenciaGestora.dbo.Visitas 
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
    NEWID(),
    1
FROM DatosResidencia_001_01.dbo.VisitasFamiliares rf
INNER JOIN DatosResidencia_001_01.dbo.Residentes r
    ON rf.IdResidente = r.IdResidente
WHERE r.IdResidenteResiteVIP IS NOT NULL;
