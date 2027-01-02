-- S: en ese año se muestra el botón para subir los contratos al mínimo.
IF COL_LENGTH(N'dbo.NmParametroAnual',N'PermiteAjusteMinimo') IS NULL ALTER TABLE dbo.NmParametroAnual ADD PermiteAjusteMinimo nvarchar(1) NOT NULL CONSTRAINT DF_NmParametroAnual_PermiteAjuste DEFAULT N'S' CONSTRAINT CK_NmParametroAnual_PermiteAjuste CHECK(PermiteAjusteMinimo IN(N'S',N'N'));
GO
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
 SELECT p.Anio,p.SalarioMinimo,p.AuxilioTransporte,p.Fuente,p.Version,p.PermiteAjusteMinimo,a.SalarioMinimo Anterior FROM dbo.NmParametroAnual p LEFT JOIN dbo.NmParametroAnual a ON a.Anio=p.Anio-1 WHERE p.Anio=@Anio AND p.Anio>=2027;
 SELECT * FROM dbo.fn_Nm_RevisionSalarioMinimo(@EmpresaId,@Anio) WHERE @Anio>=2027 ORDER BY Colaborador,Numero;
END;
GO
-- Registra el mínimo y el subsidio de transporte de un año. Un año nuevo toma los porcentajes del anterior y deja la UVT pendiente.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_GuardarSalarioMinimo @UsuarioId int,@Anio int,@Minimo decimal(18,4),@Auxilio decimal(18,4),@Fuente nvarchar(500),@Version binary(8)=NULL
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.parametros';
 DECLARE @Id int=0,@Actual binary(8),@Datos nvarchar(max),@Previo decimal(18,4),@Texto nvarchar(400);
 SET @Minimo=ROUND(@Minimo,0);SET @Auxilio=ROUND(@Auxilio,0);SET @Fuente=NULLIF(LTRIM(RTRIM(@Fuente)),N'');
 IF @Anio IS NULL OR @Anio<2027 OR @Anio>YEAR(GETDATE())+1 THROW 51003,N'Registra una vigencia desde 2027 y hasta el próximo año.',1;
 IF ISNULL(@Minimo,0)<=0 OR @Auxilio IS NULL OR @Auxilio<0 OR @Fuente IS NULL THROW 51003,N'Completa el salario mínimo, el subsidio de transporte y el decreto o soporte.',1;
 SELECT TOP(1) @Previo=SalarioMinimo FROM dbo.NmParametroAnual WHERE Anio<@Anio ORDER BY Anio DESC;
 IF @Previo IS NULL THROW 51003,N'Registra primero los parámetros del año anterior.',1;
 IF @Minimo<@Previo BEGIN SET @Texto=CONCAT(N'El salario mínimo no puede ser menor que el del año anterior: $ ',FORMAT(@Previo,N'N0',N'es-CO'),N'.');THROW 51003,@Texto,1;END;
 SELECT @Id=Id,@Actual=Version FROM dbo.NmParametroAnual WHERE Anio=@Anio;
 IF @Id<>0
 BEGIN
  IF @Version IS NULL OR @Version<>@Actual THROW 51005,N'Esa vigencia ya está registrada o cambió. Selecciónala en el filtro, pulsa Consultar y vuelve a intentarlo.',1;
  IF EXISTS(SELECT 1 FROM dbo.NmLiquidacion l JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE YEAR(p.Inicio)=@Anio) AND EXISTS(SELECT 1 FROM dbo.NmParametroAnual WHERE Id=@Id AND (SalarioMinimo<>@Minimo OR AuxilioTransporte<>@Auxilio)) THROW 51007,N'Ya hay nómina calculada en esa vigencia. Sus valores no se pueden cambiar desde aquí.',1;
  SELECT @Datos=(SELECT Anio,SalarioMinimo,AuxilioTransporte,Uvt,SaludEmpleado,SaludEmpleador,PensionEmpleado,PensionEmpleador,DescuentaAmbosPeriodos,PermiteAjusteMinimo,Fuente FROM dbo.NmParametroAnual WHERE Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
 END
 ELSE
 BEGIN
  SET @Version=NULL;
  SELECT @Datos=(SELECT TOP(1) @Anio Anio,SalarioMinimo,AuxilioTransporte,SaludEmpleado,SaludEmpleador,PensionEmpleado,PensionEmpleador,DescuentaAmbosPeriodos,N'S' PermiteAjusteMinimo,Fuente FROM dbo.NmParametroAnual WHERE Anio<@Anio ORDER BY Anio DESC FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
 END;
 SET @Datos=JSON_MODIFY(JSON_MODIFY(JSON_MODIFY(@Datos,'$.SalarioMinimo',@Minimo),'$.AuxilioTransporte',@Auxilio),'$.Fuente',@Fuente);
 DECLARE @Nuevo bit=CASE WHEN @Id=0 THEN 1 ELSE 0 END;
 EXEC dbo.usp_Nm_GuardarRegistro @UsuarioId,N'NmParametroAnual',@Datos,@Id OUTPUT,@Version,1;
 SELECT @Nuevo Nuevo,CONVERT(bit,CASE WHEN Uvt IS NULL THEN 1 ELSE 0 END) UvtPendiente FROM dbo.NmParametroAnual WHERE Id=@Id;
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
 IF EXISTS(SELECT 1 FROM dbo.NmParametroAnual WHERE Anio=@Anio AND PermiteAjusteMinimo=N'N') THROW 51003,N'El ajuste al salario mínimo está desactivado para este año en Parámetros anuales.',1;
 IF @Fuente IS NULL THROW 51005,N'El salario mínimo de la vigencia cambió. Recarga la pantalla y revisa los valores.',1;
 DECLARE @Elegidos TABLE(Id int PRIMARY KEY);INSERT @Elegidos SELECT DISTINCT ISNULL(TRY_CONVERT(int,value),0) FROM OPENJSON(@Contratos);
 DECLARE @Cambios TABLE(ContratoId int PRIMARY KEY,Desde date,Antes decimal(18,4));
 INSERT @Cambios SELECT r.Id,r.Desde,r.SalarioVigente FROM dbo.fn_Nm_RevisionSalarioMinimo(@EmpresaId,@Anio) r JOIN @Elegidos x ON x.Id=r.Id WHERE r.Estado=N'Por ajustar';
 IF (SELECT COUNT(*) FROM @Cambios)<>(SELECT COUNT(*) FROM @Elegidos) THROW 51005,N'Un contrato seleccionado ya no está por ajustar. Recarga la pantalla; no se modificó ningún salario.',1;
 UPDATE s SET Salario=@Minimo,Fuente=@Fuente FROM dbo.NmSalarioVigencia s JOIN @Cambios c ON c.ContratoId=s.ContratoId AND c.Desde=s.Desde;
 INSERT dbo.NmSalarioVigencia(ContratoId,Desde,Salario,Fuente) SELECT c.ContratoId,c.Desde,@Minimo,@Fuente FROM @Cambios c WHERE NOT EXISTS(SELECT 1 FROM dbo.NmSalarioVigencia s WHERE s.ContratoId=c.ContratoId AND s.Desde=c.Desde);
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Despues,Motivo)
 SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmContrato',c.ContratoId,N'AjustarSalarioMinimo',(SELECT c.Antes Salario FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),(SELECT @Minimo Salario,c.Desde FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),LEFT(@Fuente,500) FROM @Cambios c;
 -- Talento Humano recibe los que ya rigen; los de un año futuro entran al llegar su fecha.
 DECLARE @Rigen nvarchar(max)=(SELECT N'['+STRING_AGG(CONVERT(nvarchar(max),ContratoId),N',')+N']' FROM @Cambios WHERE Desde<=CONVERT(date,GETDATE())),@Talento int=0;
 IF @Rigen IS NOT NULL EXEC dbo.usp_Nm_ActualizarSalarioTalento @UsuarioId,NULL,@Talento OUTPUT,@Rigen;
 COMMIT;
 SELECT COUNT(*) Ajustados,@Talento Talento FROM @Cambios;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
-- Aumento individual: muestra el salario original, los fechados y la fecha propuesta para el siguiente.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ConsultarSalarios @UsuarioId int,@ContratoId int
AS
BEGIN
 SET NOCOUNT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.contratos';
 IF NOT EXISTS(SELECT 1 FROM dbo.NmContrato WHERE Id=@ContratoId) THROW 51004,N'Contrato no encontrado.',1;
 DECLARE @Hoy date=CONVERT(date,GETDATE());
 -- Propone el inicio del periodo actual o, si ya tiene nómina calculada, el del siguiente.
 SELECT c.Id,c.Numero,c.Inicio,c.Fin,c.Activo,c.Periodicidad,c.TipoSalario,e.Nombres+N' '+e.Apellidos Colaborador,e.Identificacion,COALESCE(s.Salario,c.Salario) Salario,
  CASE WHEN c.Periodicidad=N'Semanal' THEN b.Base WHEN DAY(b.Base)=1 THEN b.Base WHEN c.Periodicidad=N'Quincenal' AND DAY(b.Base)<=16 THEN DATEFROMPARTS(YEAR(b.Base),MONTH(b.Base),16) ELSE DATEADD(day,1,EOMONTH(b.Base)) END Propuesta
 FROM dbo.NmContrato c JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId
 OUTER APPLY(SELECT TOP(1) Salario FROM dbo.NmSalarioVigencia WHERE ContratoId=c.Id AND Desde<=@Hoy ORDER BY Desde DESC)s
 OUTER APPLY(SELECT DATEADD(day,1,MAX(p.Fin)) Libre FROM dbo.NmLiquidacionEmpleado x JOIN dbo.NmLiquidacion l ON l.Id=x.LiquidacionId JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE x.ContratoId=c.Id)u
 CROSS APPLY(SELECT MAX(x.F) Base FROM(VALUES(CONVERT(date,'20270101')),(DATEADD(day,1,c.Inicio)),(u.Libre),(CASE WHEN c.Periodicidad=N'Semanal' THEN @Hoy WHEN c.Periodicidad=N'Quincenal' AND DAY(@Hoy)>=16 THEN DATEFROMPARTS(YEAR(@Hoy),MONTH(@Hoy),16) ELSE DATEFROMPARTS(YEAR(@Hoy),MONTH(@Hoy),1) END))x(F))b
 WHERE c.Id=@ContratoId;
 SELECT h.Desde,h.Salario,h.Fuente,CONVERT(bit,CASE WHEN h.Desde=MAX(CASE WHEN h.Desde<=@Hoy THEN h.Desde END) OVER() THEN 1 ELSE 0 END) Vigente
 FROM(SELECT Desde,Salario,Fuente FROM dbo.NmSalarioVigencia WHERE ContratoId=@ContratoId UNION ALL SELECT Inicio,Salario,N'Salario original del contrato' FROM dbo.NmContrato c WHERE c.Id=@ContratoId AND NOT EXISTS(SELECT 1 FROM dbo.NmSalarioVigencia s WHERE s.ContratoId=c.Id AND s.Desde=c.Inicio))h ORDER BY h.Desde DESC;
END;
GO
-- Lleva a Talento Humano el salario fechado que ya rige. Sin contratos indicados revisa todos: así entran los registrados con anticipación, sin pisar cambios posteriores hechos allí.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ActualizarSalarioTalento @UsuarioId int,@ContratoId int=NULL,@Actualizados int=NULL OUTPUT,@Contratos nvarchar(max)=NULL
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 DECLARE @Hoy date=CONVERT(date,GETDATE()),@Ahora datetimeoffset=SYSDATETIMEOFFSET();
 DECLARE @Cambios TABLE(EmpleadoId int PRIMARY KEY,Anterior decimal(18,2),Nuevo decimal(18,2),Desde date,Motivo nvarchar(500),Autor int);
 DECLARE @Elegidos TABLE(Id int PRIMARY KEY);INSERT @Elegidos SELECT @ContratoId WHERE @ContratoId IS NOT NULL UNION SELECT CONVERT(int,value) FROM OPENJSON(ISNULL(@Contratos,N'[]'));
 DECLARE @Todos bit=CASE WHEN EXISTS(SELECT 1 FROM @Elegidos) THEN 0 ELSE 1 END;
 BEGIN TRAN;
 INSERT @Cambios SELECT c.EmpleadoId,t.SalarioBase,s.Salario,s.Desde,LEFT(s.Fuente,500),COALESCE(z.UsuarioId,@UsuarioId)
 FROM dbo.NmContrato c CROSS APPLY(SELECT TOP(1) Salario,Desde,Fuente FROM dbo.NmSalarioVigencia WHERE ContratoId=c.Id AND Desde<=@Hoy ORDER BY Desde DESC)s
 LEFT JOIN dbo.ThSalario t WITH(UPDLOCK,HOLDLOCK) ON t.EmpleadoId=c.EmpleadoId
 OUTER APPLY(SELECT TOP(1) UsuarioId FROM dbo.NmTrazaProceso WHERE Entidad=N'NmContrato' AND RegistroId=c.Id AND Operacion IN(N'RegistrarAumento',N'AjustarSalarioMinimo') AND TRY_CONVERT(date,JSON_VALUE(Despues,'$.Desde'))=s.Desde ORDER BY Id DESC)z
 WHERE c.Activo=1 AND (@Todos=1 OR EXISTS(SELECT 1 FROM @Elegidos x WHERE x.Id=c.Id))
  AND NOT EXISTS(SELECT 1 FROM dbo.NmContrato o WHERE o.EmpleadoId=c.EmpleadoId AND o.Activo=1 AND (o.Inicio>c.Inicio OR o.Inicio=c.Inicio AND o.Id>c.Id))
  AND (t.SalarioBase IS NULL OR t.VigenteDesde IS NULL OR t.VigenteDesde<s.Desde OR @Todos=0 AND (t.SalarioBase<>s.Salario OR t.VigenteDesde<>s.Desde));
 SET @Actualizados=@@ROWCOUNT;
 UPDATE t SET SalarioBase=x.Nuevo,VigenteDesde=x.Desde,Origen=N'Nómina SIGAV',ContratoNominaId=NULL,ActualizadoPorId=x.Autor,Actualizado=@Ahora FROM dbo.ThSalario t JOIN @Cambios x ON x.EmpleadoId=t.EmpleadoId;
 INSERT dbo.ThSalario(EmpleadoId,SalarioBase,VigenteDesde,Origen,ActualizadoPorId,Actualizado) SELECT x.EmpleadoId,x.Nuevo,x.Desde,N'Nómina SIGAV',x.Autor,@Ahora FROM @Cambios x WHERE NOT EXISTS(SELECT 1 FROM dbo.ThSalario t WHERE t.EmpleadoId=x.EmpleadoId);
 INSERT dbo.ThCambioSalario(EmpleadoId,Anterior,Nuevo,VigenteDesde,Origen,Motivo,UsuarioId,Fecha) SELECT EmpleadoId,Anterior,Nuevo,Desde,N'Nómina SIGAV',Motivo,Autor,@Ahora FROM @Cambios;
 COMMIT;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_RegistrarAumento @UsuarioId int,@ContratoId int,@Desde date,@Salario decimal(18,4),@Motivo nvarchar(500)=NULL,@Reemplazar bit=0
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.contratos',N'Editar';
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 DECLARE @Empresa int,@Inicio date,@Fin date,@Periodicidad nvarchar(50),@Tipo nvarchar(50),@Horas decimal(18,4),@Anterior decimal(18,4),@Mismo decimal(18,4),@Minimo decimal(18,4),@Texto nvarchar(400),@Fuente nvarchar(1000);
 SET @Salario=ROUND(@Salario,0);SET @Motivo=NULLIF(LTRIM(RTRIM(@Motivo)),N'');
 SELECT @Empresa=EmpresaId,@Inicio=Inicio,@Fin=Fin,@Periodicidad=Periodicidad,@Tipo=TipoSalario,@Horas=HorasMes,@Anterior=Salario FROM dbo.NmContrato WITH(UPDLOCK,HOLDLOCK) WHERE Id=@ContratoId AND Activo=1;
 IF @Empresa IS NULL THROW 51003,N'Selecciona un contrato activo.',1;
 IF @Desde IS NULL OR @Salario IS NULL OR @Salario<=0 THROW 51003,N'Registra el nuevo salario y la fecha desde la que rige.',1;
 IF @Desde<'20270101' THROW 51003,N'Los aumentos con fecha se registran desde el 01/01/2027.',1;
 IF @Desde<=@Inicio THROW 51003,N'El aumento debe ser posterior al ingreso del contrato.',1;
 IF @Desde>@Fin THROW 51003,N'El aumento queda después de la terminación del contrato. Si se prorrogó, actualiza primero la fecha de terminación.',1;
 IF @Desde>DATEADD(year,1,CONVERT(date,GETDATE())) THROW 51003,N'El aumento no puede registrarse con más de un año de anticipación.',1;
 -- Un cambio de salario dentro de un periodo impediría calcular la nómina de toda la empresa.
 IF @Periodicidad=N'Quincenal' AND DAY(@Desde) NOT IN(1,16) THROW 51003,N'El aumento debe empezar con la quincena: el día 1 o el 16.',1;
 IF @Periodicidad=N'Mensual' AND DAY(@Desde)<>1 THROW 51003,N'El aumento debe empezar el día 1 del mes.',1;
 IF EXISTS(SELECT 1 FROM dbo.NmPeriodo WHERE EmpresaId=@Empresa AND Periodicidad=@Periodicidad AND Inicio<@Desde AND Fin>=@Desde) THROW 51003,N'La fecha cae dentro de un periodo de nómina ya creado. Usa la fecha de inicio de un periodo.',1;
 IF EXISTS(SELECT 1 FROM dbo.NmLiquidacionEmpleado x JOIN dbo.NmLiquidacion l ON l.Id=x.LiquidacionId JOIN dbo.NmPeriodo p ON p.Id=l.PeriodoId WHERE x.ContratoId=@ContratoId AND p.Fin>=@Desde) THROW 51007,N'El contrato ya tiene nómina calculada en esa fecha o después. Usa una fecha posterior.',1;
 SELECT TOP(1) @Anterior=Salario FROM dbo.NmSalarioVigencia WHERE ContratoId=@ContratoId AND Desde<@Desde ORDER BY Desde DESC;
 IF @Salario<=@Anterior BEGIN SET @Texto=CONCAT(N'El nuevo salario debe ser mayor que el que rige antes de esa fecha: $ ',FORMAT(@Anterior,N'N0',N'es-CO'),N'.');THROW 51003,@Texto,1;END;
 IF EXISTS(SELECT 1 FROM dbo.NmSalarioVigencia WHERE ContratoId=@ContratoId AND Desde>@Desde AND Salario<@Salario) THROW 51003,N'Hay un salario posterior menor que este. Revisa el historial antes de registrar el aumento.',1;
 SELECT @Minimo=SalarioMinimo FROM dbo.NmParametroAnual WHERE Anio=YEAR(@Desde);
 IF @Tipo=N'Integral' AND @Salario<13*@Minimo THROW 51003,N'El salario integral no puede ser inferior a 13 salarios mínimos.',1;
 IF @Tipo=N'Ordinario' AND @Horas=210 AND @Salario<@Minimo THROW 51003,N'El salario no puede quedar por debajo del mínimo de ese año.',1;
 SELECT @Mismo=Salario FROM dbo.NmSalarioVigencia WHERE ContratoId=@ContratoId AND Desde=@Desde;
 IF @Mismo=@Salario THROW 51003,N'Ese salario ya está registrado desde esa fecha.',1;
 IF @Mismo IS NOT NULL AND ISNULL(@Reemplazar,0)=0 BEGIN SET @Texto=CONCAT(N'Ya hay un salario de $ ',FORMAT(@Mismo,N'N0',N'es-CO'),N' desde esa fecha. Marca «Reemplazar» si quieres cambiarlo.');THROW 51003,@Texto,1;END;
 SET @Fuente=CONCAT(N'Aumento de salario',N'. '+@Motivo);
 IF @Mismo IS NULL INSERT dbo.NmSalarioVigencia(ContratoId,Desde,Salario,Fuente) VALUES(@ContratoId,@Desde,@Salario,@Fuente);
 ELSE UPDATE dbo.NmSalarioVigencia SET Salario=@Salario,Fuente=@Fuente WHERE ContratoId=@ContratoId AND Desde=@Desde;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Despues,Motivo)
 SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmContrato',@ContratoId,N'RegistrarAumento',(SELECT ISNULL(@Mismo,@Anterior) Salario,CASE WHEN @Mismo IS NULL THEN NULL ELSE @Desde END Desde FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),(SELECT @Salario Salario,@Desde Desde FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),LEFT(@Fuente,500);
 -- Talento Humano muestra el salario que rige hoy: un aumento futuro entra cuando llega su fecha.
 DECLARE @Talento int=0;IF @Desde<=CONVERT(date,GETDATE()) EXEC dbo.usp_Nm_ActualizarSalarioTalento @UsuarioId,@ContratoId,@Talento OUTPUT;
 COMMIT;SELECT @Salario Salario,@Desde Desde,CASE WHEN @Desde>CONVERT(date,GETDATE()) THEN N'Programado' WHEN @Talento>0 THEN N'Actualizado' ELSE N'Sin cambio' END Talento;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
IF DATABASE_PRINCIPAL_ID(N'NmEjecutorProcesos') IS NULL CREATE ROLE NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_ConsultarSalarios TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_RegistrarAumento TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_ActualizarSalarioTalento TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_ConsultarSalarioMinimo TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_AplicarSalarioMinimo TO NmEjecutorProcesos;
GRANT EXECUTE ON dbo.usp_Nm_GuardarSalarioMinimo TO NmEjecutorProcesos;
