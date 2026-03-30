-- PASO 1: Crear/actualizar la función en la base de datos de DESTINO
-- Usamos {Destino} para asegurarnos de que la función se cree donde vamos a insertar
USE [{Destino}];
GO

CREATE OR ALTER FUNCTION dbo.fn_SepararNombreApellidos
(
    @NombreCompleto NVARCHAR(255)
)
RETURNS TABLE
AS
RETURN
(
    SELECT
        -- Primera palabra → Nombre
        LTRIM(RTRIM(LEFT(@NombreCompleto, CHARINDEX(' ', @NombreCompleto + ' ') - 1)))
            AS Nombre,

        -- Segunda palabra → Apellido1
        LTRIM(RTRIM(
            CASE
                WHEN CHARINDEX(' ', @NombreCompleto + ' ', CHARINDEX(' ', @NombreCompleto + ' ') + 1) > 0
                THEN SUBSTRING(
                        @NombreCompleto,
                        CHARINDEX(' ', @NombreCompleto + ' ') + 1,
                        CHARINDEX(' ', @NombreCompleto + ' ', CHARINDEX(' ', @NombreCompleto + ' ') + 1)
                        - CHARINDEX(' ', @NombreCompleto + ' ') - 1
                     )
                ELSE SUBSTRING(@NombreCompleto, CHARINDEX(' ', @NombreCompleto + ' ') + 1, LEN(@NombreCompleto))
            END
        )) AS Apellido1,

        -- Resto → Apellido2
        LTRIM(RTRIM(
            CASE
                WHEN CHARINDEX(' ', @NombreCompleto + ' ', CHARINDEX(' ', @NombreCompleto + ' ') + 1) < LEN(@NombreCompleto)
                THEN SUBSTRING(
                        @NombreCompleto,
                        CHARINDEX(' ', @NombreCompleto + ' ', CHARINDEX(' ', @NombreCompleto + ' ') + 1) + 1,
                        LEN(@NombreCompleto)
                     )
                ELSE ''
            END
        )) AS Apellido2
);
GO

-- PASO 2: Insertar con los tres campos separados
-- Origen: {Origen} | Destino: {Destino}

INSERT INTO {Destino}.dbo.Familiares
(
    ResidenteId,
    Nombre,
    Apellido1,
    Apellido2,
    Observaciones,
    Parentesco
)
SELECT
    r.IdResidenteResiteVIP AS ResidenteId,
    sn.Nombre,
    sn.Apellido1,
    sn.Apellido2,
    f.Observaciones,
    CASE f.IDParentesco
        WHEN 1  THEN 6
        WHEN 2  THEN 5
        WHEN 3  THEN 2
        WHEN 4  THEN 17
        WHEN 5  THEN 10
        WHEN 6  THEN 15
        WHEN 7  THEN 17
        WHEN 8  THEN 8
        WHEN 9  THEN 9
        WHEN 10 THEN 11
        WHEN 11 THEN 1
        WHEN 12 THEN 14
        WHEN 13 THEN 12
        WHEN 14 THEN 4
        WHEN 15 THEN 7
        WHEN 16 THEN 2
        WHEN 22 THEN 3
        WHEN 23 THEN 7
        WHEN 24 THEN 12
        WHEN 27 THEN 13
        WHEN 28 THEN 16
        else -1
    END AS Parentesco
FROM {Origen}.dbo.Familiares f
INNER JOIN {Origen}.dbo.Residentes r
    ON f.IdResidente = r.IdResidente
CROSS APPLY {Destino}.dbo.fn_SepararNombreApellidos(f.Nombre) sn
WHERE r.IdResidenteResiteVIP IS NOT NULL;