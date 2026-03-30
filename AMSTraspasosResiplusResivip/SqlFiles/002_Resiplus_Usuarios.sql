-- Origen: {Origen} | Destino: {Destino}
-- Extrae la plantilla activa con su último email registrado

USE [{Origen}];
GO

-- Si vas a insertar en la base de datos de destino, añade aquí:
-- INSERT INTO {Destino}.dbo.Usuarios (Email, Nombre, Apellido1, Apellido2, ...)

WITH UltimaDireccion AS (
    SELECT 
        IDPersonalEF,
        Email,
        ROW_NUMBER() OVER (PARTITION BY IDPersonalEF ORDER BY IDEnlace DESC) AS rn
    FROM {Origen}.dbo.DireccionesPersonal -- Fuente dinámica
)
SELECT 
    ud.Email AS 'Email',
    p.NombreCorto AS 'Nombre', 
    p.Apellido1 AS 'Apellido1', 
    p.Apellido2 AS 'Apellido2', 
    0 AS 'PrimerAcceso', 
    1 AS 'Activo',
    0 AS 'Plantilla',
    0 AS 'VersionMostrada',
    0 AS 'AsignarPermisosInformesAuto',
    0 AS 'AdminGeneral',
    0 AS 'EsDirector'
FROM {Origen}.dbo.Personal p -- Fuente dinámica
LEFT JOIN UltimaDireccion ud ON ud.IDPersonalEF = p.IDPersonal AND ud.rn = 1
WHERE p.Baja = 0;

-- Reportar filas procesadas a la interfaz de Vue
SELECT @@ROWCOUNT AS FilasAfectadas;