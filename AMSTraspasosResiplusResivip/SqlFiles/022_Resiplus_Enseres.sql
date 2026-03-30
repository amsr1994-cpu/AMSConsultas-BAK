-- Origen: {Origen} | Destino: {Destino}
-- Migración de pertenencias y generación automática del movimiento de entrada

-- 1. Insertamos los enseres en la base de datos de destino
INSERT INTO {Destino}.dbo.EnseresResidente 
(
    ResidenteId,
    Categoria,
    Descripcion
)
SELECT
    r.IdResidenteResiteVIP AS ResidenteId,
    96, -- Categoría asignada para la importación
    rf.Enser
FROM {Origen}.dbo.EnseresResidentes rf
INNER JOIN {Origen}.dbo.Residentes r
    ON rf.IdResidente = r.IdResidente
WHERE r.IdResidenteResiteVIP IS NOT NULL;

-- 2. Creamos el movimiento de entrada para los enseres recién creados
-- NOTA: Este paso asume que la tabla de destino está vacía o se filtra por proceso
INSERT INTO {Destino}.dbo.MovimientosEnseresResidente 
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
FROM {Destino}.dbo.EnseresResidente rf;

-- Reporte de filas (mostrará las filas del segundo INSERT)
SELECT @@ROWCOUNT AS FilasAfectadas;