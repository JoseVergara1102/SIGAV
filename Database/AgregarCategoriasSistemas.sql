SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @Categorias TABLE(Nombre nvarchar(100));
INSERT @Categorias VALUES(N'UPS'),(N'Wacom / tabletas gráficas');
UPDATE a SET Activa=1 FROM dbo.AfCategoria a JOIN @Categorias c ON a.Nombre=c.Nombre WHERE a.Especialidad=N'Sistemas' AND a.Activa=0;
INSERT dbo.AfCategoria(Especialidad,Nombre,Activa)
SELECT N'Sistemas',c.Nombre,1 FROM @Categorias c
WHERE NOT EXISTS(SELECT 1 FROM dbo.AfCategoria a WHERE a.Especialidad=N'Sistemas' AND a.Nombre=c.Nombre);
COMMIT;
SELECT Nombre,Activa FROM dbo.AfCategoria WHERE Especialidad=N'Sistemas' AND Nombre IN(N'UPS',N'Wacom / tabletas gráficas') ORDER BY Nombre;