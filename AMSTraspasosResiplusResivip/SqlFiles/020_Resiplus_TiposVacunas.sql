-- Origen: {Origen} | Destino: {Destino}
-- Migración de tipos de vacunas y creación de registro comodín en Origen

-- 1. Trasvasamos los tipos de vacunas al Destino
INSERT INTO {Destino}.dbo.TiposVacunas (Nombre, FechaCreacion, Id_Creador)
SELECT
    rf.Vacuna,
    GETDATE(),
    1
FROM {Origen}.dbo.Vacunas rf;

-- 2. Insertamos la fila de "Incidencia" en el Destino
INSERT INTO {Destino}.dbo.TiposVacunas (Nombre, FechaCreacion, Id_Creador)
VALUES ('Incidencia Vacunación', GETDATE(), 1);

-- 3. IMPORTANTE: Insertamos el registro -999 en el ORIGEN para mapeos futuros
-- Usamos IDENTITY_INSERT para poder forzar el ID -999
SET IDENTITY_INSERT [{Origen}].dbo.Vacunas ON;

INSERT INTO [{Origen}].dbo.Vacunas (IDVacuna, Vacuna)
VALUES (-999, 'Incidencia Vacunación');

SET IDENTITY_INSERT [{Origen}].dbo.Vacunas OFF;

-- Reporte de filas para la interfaz web
SELECT @@ROWCOUNT AS FilasAfectadas;