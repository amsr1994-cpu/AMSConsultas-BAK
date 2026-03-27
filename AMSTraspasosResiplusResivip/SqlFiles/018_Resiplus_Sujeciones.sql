INSERT INTO AyFaResidenciaGestora.dbo.Sujeciones 
(
    ResidenteId,
    FechaHoraPuesta,
    FechaHoraRetirada,
    Motivo
)
SELECT
    r.IdResidenteResiteVIP AS ResidenteId,
    DesdeFecha,
    HastaFecha,
    ms.MotivoSujeccion + '. Tipo: ' + ts.TipoSujeccion
FROM DatosResidencia_001_01.dbo.ResiHisSujeciones rf
INNER JOIN DatosResidencia_001_01.dbo.Residentes r
    ON rf.IdResidente = r.IdResidente
LEFT JOIN DatosResidencia_001_01.dbo.MotivosSujeccion ms
    ON rf.IDMotivoSujeccion = ms.IDMotivoSujeccion
LEFT JOIN DatosResidencia_001_01.dbo.TiposSujeccion ts
    ON ts.IDTipoSujeccion= rf.IDTipoSujeccion
WHERE r.IdResidenteResiteVIP IS NOT NULL;