-- Origen: {Origen} | Destino: {Destino}
-- Migración de datos personales, contacto y seguridad social del personal

USE [{Origen}];
GO

-- Si vas a insertar en el destino, recuerda añadir el INSERT INTO {Destino}.dbo.TablaDestino
WITH UltimaDireccion AS (
    SELECT 
        IDPersonalEF,
        Domicilio,
        CodigoPostal,
        Poblacion,
        Provincia,
        Email,
        Telefono,
        Telefono2,
        ROW_NUMBER() OVER (PARTITION BY IDPersonalEF ORDER BY IDEnlace DESC) AS rn
    FROM {Origen}.dbo.DireccionesPersonal -- Origen dinámico
)
SELECT 
    p.DNI AS 'Nif',
    p.NombreCorto AS 'Nombre',
    p.Apellido1 AS 'Apellido1',
    p.Apellido2 AS 'Apellido2',
    p.FechaNacimiento AS 'FechaNacimiento',
    CASE 
        WHEN p.Sexo = 'Mujer' THEN 'M' 
        WHEN p.Sexo = 'Hombre' THEN 'H'
    END AS 'Genero',
    ud.Domicilio AS 'Direccion',
    ud.CodigoPostal AS 'CodigoPostal',
    ud.Poblacion AS 'Poblacion',
    ud.Provincia AS 'Provincia',
    ud.Email AS 'Email',
    ud.Telefono AS 'Telefono',
    ud.Telefono2 AS 'TelefonoMovil',
    p.FechaIngreso AS 'FechaAlta',
    p.FechaBaja AS 'FechaBaja',
    p.NumeroSeguridadSocial AS 'NumseguridadSocial',
    1 AS 'NifEspañol', -- Corregido el carácter especial
    p.Baja AS 'BorradoLogico',
    NEWID() AS 'GUID_Registro'
FROM {Origen}.dbo.Personal p -- Origen dinámico
LEFT JOIN UltimaDireccion ud ON ud.IDPersonalEF = p.IDPersonal AND ud.rn = 1;

-- Reportar el número de empleados procesados a la web
SELECT @@ROWCOUNT AS FilasAfectadas;