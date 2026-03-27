USE DatosResidencia_001_01;

WITH UltimaDireccion AS (
    SELECT 
        IDPersonalEF,
        Email,
        ROW_NUMBER() OVER (PARTITION BY IDPersonalEF ORDER BY IDEnlace DESC) AS rn
    FROM DireccionesPersonal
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
FROM Personal p
LEFT JOIN UltimaDireccion ud ON ud.IDPersonalEF = p.IDPersonal AND ud.rn = 1
WHERE p.Baja = 0;