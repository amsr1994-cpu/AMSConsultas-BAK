INSERT INTO AyFaResidenciaGestora.dbo.TiposVacunas 
(
    Nombre,
    FechaCreacion,
    Id_Creador
)
SELECT
    RF.Vacuna,
    GETDATE(),
    1
FROM DatosResidencia_001_01.dbo.Vacunas rf

INSERT INTO AyFaResidenciaGestora.dbo.TiposVacunas  (Nombre, FechaCreacion, Id_Creador)
VALUES ('Incidencia Vacunación', GETDATE(), 1)

SET IDENTITY_INSERT [DatosResidencia_001_01].dbo.Vacunas ON;
INSERT INTO [DatosResidencia_001_01].dbo.Vacunas (IDVacuna, Vacuna)
values (-999, 'Incidencia Vacunación')
SET IDENTITY_INSERT [DatosResidencia_001_01].dbo.Vacunas OFF;
