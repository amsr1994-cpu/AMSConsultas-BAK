-- Enlace entre personal y usuario
USE AyFaResidenciaAlma;

UPDATE p
SET UsuarioId = u.Id
FROM Personal p
INNER JOIN Usuarios u ON p.Email = u.Email;