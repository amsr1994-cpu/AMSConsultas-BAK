-- Destino: {Destino}
-- Vincula la tabla de Personal con la de Usuarios mediante el Email

USE [{Destino}];
GO

UPDATE p
SET UsuarioId = u.Id
FROM {Destino}.dbo.Personal p
INNER JOIN {Destino}.dbo.Usuarios u ON p.Email = u.Email;

-- Indispensable para ver cuántos vínculos se han creado en la web
SELECT @@ROWCOUNT AS FilasAfectadas;