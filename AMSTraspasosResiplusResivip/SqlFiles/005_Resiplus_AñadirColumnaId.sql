-- Origen: {Origen} | Destino: {Destino}
-- Crea la columna de enlace en el origen y guarda el ID generado en el destino

USE [{Origen}];
GO

-- 1. Verificamos si la columna existe antes de intentar crearla
-- Esto evita que el script falle si lo lanzas por segunda vez
IF NOT EXISTS (
    SELECT * FROM sys.columns 
    WHERE Name = N'IdResidenteResiteVIP' 
    AND Object_ID = OBJECT_ID(N'{Origen}.dbo.Residentes')
)
BEGIN
    ALTER TABLE {Origen}.dbo.Residentes
    ADD IdResidenteResiteVIP INT NULL;
END
GO

-- 2. Buscamos el ID en la base de datos DESTINO usando el NIF/DNI como clave
-- y lo guardamos en la nueva columna de la base de datos ORIGEN
UPDATE r
SET r.IdResidenteResiteVIP = (
    SELECT TOP(1) rs.Id 
    FROM {Destino}.dbo.Residentes rs 
    WHERE rs.Nif = r.DNI
)
FROM {Origen}.dbo.Residentes r;

-- 3. Enviamos el resultado a la web
SELECT @@ROWCOUNT AS FilasAfectadas;