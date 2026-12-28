-- Ajuste masivo al salario mínimo de una vigencia. Crea salarios fechados; el salario contractual anterior se conserva.
CREATE OR ALTER FUNCTION dbo.fn_Nm_RevisionSalarioMinimo(@EmpresaId int,@Anio int) RETURNS TABLE
AS RETURN
 SELECT c.Id,c.Numero,e.Identificacion,e.Apellidos+N' '+e.Nombres Colaborador,t.Nombre TipoContrato,c.TipoSalario,c.HorasMes,c.Inicio,c.Fin,f.Desde,v.Salario SalarioVigente,p.SalarioMinimo,
 CASE WHEN c.TipoSalario=N'Integral' THEN CASE WHEN v.Salario<13*p.SalarioMinimo THEN N'Revisar salario integral' ELSE N'Conservado' END
  WHEN v.Salario>=p.SalarioMinimo THEN CASE WHEN v.Salario=p.SalarioMinimo THEN N'En el mínimo' ELSE N'Conservado' END
  WHEN c.Fin<f.Desde THEN N'Contrato vencido'
  WHEN c.HorasMes<>210 THEN N'Revisar jornada'
  WHEN EXISTS(SELECT 1 FROM dbo.NmLiquidacionEmpleado x JOIN dbo.NmLiquidacion l ON l.Id=x.LiquidacionId JOIN dbo.NmPeriodo q ON q.Id=l.PeriodoId WHERE x.ContratoId=c.Id AND q.Fin>=f.Desde) THEN N'Con nómina calculada'
  ELSE N'Por ajustar' END Estado
 FROM dbo.NmContrato c JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId JOIN dbo.NmCatalogo t ON t.Id=c.TipoContratoId JOIN dbo.NmParametroAnual p ON p.Anio=@Anio
 CROSS APPLY(SELECT CASE WHEN c.Inicio>DATEFROMPARTS(@Anio,1,1) THEN c.Inicio ELSE DATEFROMPARTS(@Anio,1,1) END Desde)f
 OUTER APPLY(SELECT TOP(1) s.Salario FROM dbo.NmSalarioVigencia s WHERE s.ContratoId=c.Id AND s.Desde<=f.Desde ORDER BY s.Desde DESC)s
 CROSS APPLY(SELECT COALESCE(s.Salario,c.Salario) Salario)v
 WHERE c.EmpresaId=@EmpresaId AND c.Activo=1 AND c.Inicio<=DATEFROMPARTS(@Anio,12,31);
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ConsultarSalarioMinimo @UsuarioId int,@EmpresaId int,@Anio int=NULL
AS
BEGIN
 SET NOCOUNT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.contratos';
 -- Los salarios fechados se usan desde 2027: antes rige el salario del contrato.
 IF @Anio IS NULL SELECT @Anio=MAX(Anio) FROM dbo.NmParametroAnual WHERE Anio>=2027;
 SELECT Id,Nombre FROM dbo.vw_Nm_Empresa WHERE Activa=1 ORDER BY Nombre;
 SELECT Anio FROM dbo.NmParametroAnual WHERE Anio>=2027 ORDER BY Anio DESC;
 SELECT p.Anio,p.SalarioMinimo,p.AuxilioTransporte,p.Fuente,a.SalarioMinimo Anterior FROM dbo.NmParametroAnual p LEFT JOIN dbo.NmParametroAnual a ON a.Anio=p.Anio-1 WHERE p.Anio=@Anio AND p.Anio>=2027;
 SELECT * FROM dbo.fn_Nm_RevisionSalarioMinimo(@EmpresaId,@Anio) WHERE @Anio>=2027 ORDER BY Colaborador,Numero;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_AplicarSalarioMinimo @UsuarioId int,@EmpresaId int,@Anio int,@Minimo decimal(18,4),@Contratos nvarchar(max)
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.contratos',N'Editar';
 IF @Anio IS NULL OR @Anio<2027 THROW 51003,N'El ajuste masivo se aplica a vigencias desde 2027.',1;
 IF ISJSON(@Contratos)<>1 OR NOT EXISTS(SELECT 1 FROM OPENJSON(@Contratos)) THROW 51003,N'Selecciona al menos un contrato para ajustar.',1;
 BEGIN TRY
 BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 DECLARE @Fuente nvarchar(1000);
 SELECT @Fuente=LEFT(CONCAT(N'Ajuste masivo al salario mínimo de ',@Anio,N'. ',Fuente),1000) FROM dbo.NmParametroAnual WITH(HOLDLOCK) WHERE Anio=@Anio AND SalarioMinimo=@Minimo;
 IF @Fuente IS NULL THROW 51005,N'El salario mínimo de la vigencia cambió. Recarga la pantalla y revisa los valores.',1;
 DECLARE @Elegidos TABLE(Id int PRIMARY KEY);INSERT @Elegidos SELECT DISTINCT ISNULL(TRY_CONVERT(int,value),0) FROM OPENJSON(@Contratos);
 DECLARE @Cambios TABLE(ContratoId int PRIMARY KEY,Desde date,Antes decimal(18,4));
 INSERT @Cambios SELECT r.Id,r.Desde,r.SalarioVigente FROM dbo.fn_Nm_RevisionSalarioMinimo(@EmpresaId,@Anio) r JOIN @Elegidos x ON x.Id=r.Id WHERE r.Estado=N'Por ajustar';
 IF (SELECT COUNT(*) FROM @Cambios)<>(SELECT COUNT(*) FROM @Elegidos) THROW 51005,N'Un contrato seleccionado ya no está por ajustar. Recarga la pantalla; no se modificó ningún salario.',1;
 UPDATE s SET Salario=@Minimo,Fuente=@Fuente FROM dbo.NmSalarioVigencia s JOIN @Cambios c ON c.ContratoId=s.ContratoId AND c.Desde=s.Desde;
 INSERT dbo.NmSalarioVigencia(ContratoId,Desde,Salario,Fuente) SELECT c.ContratoId,c.Desde,@Minimo,@Fuente FROM @Cambios c WHERE NOT EXISTS(SELECT 1 FROM dbo.NmSalarioVigencia s WHERE s.ContratoId=c.ContratoId AND s.Desde=c.Desde);
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Despues,Motivo)
 SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmContrato',c.ContratoId,N'AjustarSalarioMinimo',(SELECT c.Antes Salario FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),(SELECT @Minimo Salario,c.Desde FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),LEFT(@Fuente,500) FROM @Cambios c;
 COMMIT;
 SELECT COUNT(*) Ajustados FROM @Cambios;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
IF DATABASE_PRINCIPAL_ID(N'NmEjecutorProcesos') IS NULL CREATE ROLE NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_ConsultarSalarioMinimo TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_AplicarSalarioMinimo TO NmEjecutorProcesos;
