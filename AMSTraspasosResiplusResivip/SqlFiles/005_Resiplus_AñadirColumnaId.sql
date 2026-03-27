USE [DatosResidencia_001_01]

ALTER TABLE Residentes
ADD IdResidenteResiteVIP INT NULL;

UPDATE r
SET r.IdResidenteResiteVIP = (
    SELECT TOP(1) rs.Id 
    FROM AyFaResidenciaGestora.dbo.Residentes rs 
    WHERE rs.Nif = r.DNI
)
FROM [DatosResidencia_001_01].dbo.Residentes r