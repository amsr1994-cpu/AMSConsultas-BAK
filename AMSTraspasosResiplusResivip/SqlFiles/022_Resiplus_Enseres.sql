INSERT INTO AyFaResidenciaGestora.dbo.EnseresResidente 
(
    ResidenteId,
    Categoria,
    Descripcion
)
SELECT
    r.IdResidenteResiteVIP AS ResidenteId,
    96,
    rf.Enser
FROM DatosResidencia_001_01.dbo.EnseresResidentes rf
INNER JOIN DatosResidencia_001_01.dbo.Residentes r
    ON rf.IdResidente = r.IdResidente
WHERE r.IdResidenteResiteVIP IS NOT NULL;

INSERT INTO AyFaResidenciaGestora.dbo.MovimientosEnseresResidente 
(
    EnserId,
    Cantidad,
    FechaMovimiento,
    MotivoEntradaSalida
)
SELECT
    rf.id,
    1,
    GETDATE(),
    'Importación'
FROM AyFaResidenciaGestora.dbo.EnseresResidente  rf
