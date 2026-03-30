-- Origen: {Origen} | Destino: {Destino}
-- Migración del histórico de sujeciones aplicadas a residentes

INSERT INTO {Destino}.dbo.Sujeciones 
(
    ResidenteId,
    FechaHoraPuesta,
    FechaHoraRetirada,
    Motivo
)
SELECT
    r.IdResidenteResiteVIP AS ResidenteId,
    rf.DesdeFecha,
    rf.HastaFecha,
    -- Usamos COALESCE para evitar que un NULL borre toda la frase
    COALESCE(ms.MotivoSujeccion, 'Sin motivo') + '. Tipo: ' + COALESCE(ts.TipoSujeccion, 'No especificado')
FROM {Origen}.dbo.ResiHisSujeciones rf
INNER JOIN {Origen}.dbo.Residentes r
    ON rf.IdResidente = r.IdResidente
LEFT JOIN {Origen}.dbo.MotivosSujeccion ms
    ON rf.IDMotivoSujeccion = ms.IDMotivoSujeccion
LEFT JOIN {Origen}.dbo.TiposSujeccion ts
    ON ts.IDTipoSujeccion = rf.IDTipoSujeccion
WHERE r.IdResidenteResiteVIP IS NOT NULL;

-- Reporte de éxito para la web
SELECT @@ROWCOUNT AS FilasAfectadas;