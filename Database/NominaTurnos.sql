-- Horas del cuadro de turnos hacia Nómina. Solo procedimientos: no crea ni cambia tablas.
SET XACT_ABORT ON;
IF DB_NAME()<>N'sigavnomina' COLLATE Latin1_General_CI_AS OR CONVERT(nvarchar(128),SERVERPROPERTY('ServerName')) LIKE N'%SRVCCVC%'
 THROW 51000,N'Este proceso pertenece exclusivamente a la base de trabajo de Nómina.',1;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ConsultarHorasTurnos @UsuarioId int,@Desde date,@Hasta date,@ConSalario bit=0
AS
BEGIN
 SET NOCOUNT ON;
 -- Consulta de Talento Humano: rige el permiso de su propio módulo. El salario exige además el permiso de salarios.
 IF EXISTS(SELECT 1 FROM(VALUES(N'th.turnos'),(N'th.salarios'))x(Codigo) WHERE (x.Codigo=N'th.turnos' OR @ConSalario=1) AND NOT EXISTS(SELECT 1 FROM SigavSeguridad.dbo.Usuarios u JOIN SigavSeguridad.dbo.Roles r ON r.idRol=u.idRol AND r.estado=1 JOIN SigavSeguridad.dbo.NavPermisos p ON p.RolId=r.idRol AND p.Consultar=1 JOIN SigavSeguridad.dbo.NavModulos m ON m.Id=p.ModuloId AND m.Activo=1 WHERE u.idCliente=@UsuarioId AND u.estado=1 AND m.Codigo COLLATE DATABASE_DEFAULT=x.Codigo COLLATE DATABASE_DEFAULT)) THROW 51001,N'Tu perfil no tiene autorización para consultar estas horas.',1;
 SELECT c.Id ContratoId,c.EmpleadoId,CASE WHEN @ConSalario=1 THEN COALESCE(s.Salario,c.Salario) ELSE CONVERT(decimal(18,4),0) END Salario,c.HorasMes,c.TipoSalario
 FROM dbo.NmContrato c OUTER APPLY(SELECT TOP(1) Salario FROM dbo.NmSalarioVigencia s WHERE s.ContratoId=c.Id AND s.Desde<=@Desde ORDER BY s.Desde DESC)s
 WHERE c.Activo=1 AND c.Inicio<=@Hasta AND (c.Fin IS NULL OR c.Fin>=@Desde);
 SELECT DISTINCT c.Codigo,r.Desde,ISNULL(r.Hasta,CONVERT(date,'99991231')) Hasta,r.Factor/r.Divisor Factor FROM dbo.NmReglaCalculo r JOIN dbo.NmConcepto c ON c.Id=r.ConceptoId AND c.Activo=1
 WHERE r.Metodo=N'Horas' AND r.Activa=1 AND r.Desde<=@Hasta AND (r.Hasta IS NULL OR r.Hasta>=@Desde) AND c.Codigo IN(N'DV05',N'DV06',N'DV07',N'DV08',N'DV09',N'DV10',N'DV11');
 SELECT Id,Codigo,Nombre,Estado FROM dbo.NmPeriodo WHERE Inicio=@Desde AND Fin=@Hasta ORDER BY Id;
 SELECT c.EmpleadoId,k.Codigo,n.PeriodoId,SUM(n.Cantidad) Cantidad FROM dbo.NmNovedad n JOIN dbo.NmPeriodo p ON p.Id=n.PeriodoId AND p.Inicio=@Desde AND p.Fin=@Hasta JOIN dbo.NmContrato c ON c.Id=n.ContratoId JOIN dbo.NmConcepto k ON k.Id=n.ConceptoId
 WHERE n.Referencia LIKE N'TURNOS-%' GROUP BY c.EmpleadoId,k.Codigo,n.PeriodoId;
END;
GO
-- @Filas: [{"EmpleadoId":1,"Codigo":"DV05","Cantidad":12}]. Reemplaza lo enviado antes por el cuadro para esas personas; las novedades manuales no se tocan.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_AplicarHorasTurnos @UsuarioId int,@PeriodoId int,@Filas nvarchar(max)
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.novedades',N'Crear';
 IF ISJSON(@Filas)<>1 THROW 51003,N'Las horas enviadas no son válidas.',1;
 BEGIN TRY
 BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 DECLARE @Empresa int,@Grupo int,@Periodicidad nvarchar(20),@Inicio date,@Fin date,@Estado nvarchar(20),@Texto nvarchar(2000);
 SELECT @Empresa=EmpresaId,@Grupo=GrupoId,@Periodicidad=Periodicidad,@Inicio=Inicio,@Fin=Fin,@Estado=Estado FROM dbo.NmPeriodo WITH(UPDLOCK,HOLDLOCK) WHERE Id=@PeriodoId;
 IF @Inicio IS NULL THROW 51004,N'Periodo de nómina no encontrado.',1;
 IF @Estado<>N'Abierto' THROW 51009,N'El periodo de nómina debe estar abierto para recibir las horas.',1;
 CREATE TABLE #F(EmpleadoId int NOT NULL,Codigo nvarchar(20) COLLATE DATABASE_DEFAULT NOT NULL,Cantidad decimal(18,4) NOT NULL,PRIMARY KEY(EmpleadoId,Codigo));
 INSERT #F SELECT EmpleadoId,Codigo,Cantidad FROM OPENJSON(@Filas) WITH(EmpleadoId int,Codigo nvarchar(20),Cantidad decimal(18,4));
 IF NOT EXISTS(SELECT 1 FROM #F) THROW 51003,N'Selecciona al menos un colaborador.',1;
 IF EXISTS(SELECT 1 FROM #F WHERE Cantidad<0 OR Cantidad>744 OR Codigo NOT IN(N'DV05',N'DV06',N'DV07',N'DV08',N'DV09',N'DV10',N'DV11')) THROW 51003,N'Las horas enviadas no son válidas.',1;
 SELECT x.EmpleadoId,c.Id ContratoId,c.HorasMes,COALESCE(s.Salario,c.Salario) Salario,CASE WHEN c.Inicio>@Inicio THEN c.Inicio ELSE @Inicio END Fecha INTO #C
 FROM(SELECT DISTINCT EmpleadoId FROM #F)x JOIN dbo.NmContrato c ON c.EmpleadoId=x.EmpleadoId AND c.Activo=1 AND c.TipoSalario=N'Ordinario' AND c.EmpresaId=@Empresa AND ISNULL(c.GrupoId,0)=ISNULL(@Grupo,0) AND c.Periodicidad=@Periodicidad AND c.Inicio<=@Fin AND (c.Fin IS NULL OR c.Fin>=@Inicio)
 JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId AND e.Activo=1 OUTER APPLY(SELECT TOP(1) Salario FROM dbo.NmSalarioVigencia s WHERE s.ContratoId=c.Id AND s.Desde<=@Inicio ORDER BY s.Desde DESC)s;
 SELECT @Texto=STRING_AGG(e.Nombres+N' '+e.Apellidos,N', ') FROM(SELECT TOP(8) x.EmpleadoId FROM(SELECT DISTINCT EmpleadoId FROM #F)x WHERE (SELECT COUNT(*) FROM #C c WHERE c.EmpleadoId=x.EmpleadoId)<>1)q JOIN dbo.NmEmpleado e ON e.Id=q.EmpleadoId;
 IF @Texto IS NOT NULL BEGIN SET @Texto=LEFT(N'No tienen un único contrato ordinario activo en este periodo: '+@Texto+N'.',2000);THROW 51009,@Texto,1;END;
 SELECT @Texto=STRING_AGG(e.Nombres+N' '+e.Apellidos,N', ') FROM(SELECT DISTINCT TOP(8) c.EmpleadoId FROM #C c JOIN #F f ON f.EmpleadoId=c.EmpleadoId AND f.Cantidad>0 JOIN dbo.NmConcepto k ON k.Codigo=f.Codigo JOIN dbo.NmNovedad n ON n.PeriodoId=@PeriodoId AND n.ContratoId=c.ContratoId AND n.ConceptoId=k.Id AND n.Referencia NOT LIKE N'TURNOS-%')q JOIN dbo.NmEmpleado e ON e.Id=q.EmpleadoId;
 IF @Texto IS NOT NULL BEGIN SET @Texto=LEFT(N'Ya tienen horas del mismo concepto registradas a mano y se pagarían dos veces: '+@Texto+N'. Retira esas novedades o deja a esas personas sin seleccionar.',2000);THROW 51006,@Texto,1;END;
 SELECT c.EmpleadoId,c.ContratoId,k.Id ConceptoId,k.Codigo,c.Fecha,f.Cantidad,r.Factor,ROUND(c.Salario/c.HorasMes*f.Cantidad*r.Factor/r.Divisor,2) Valor INTO #N
 FROM #F f JOIN #C c ON c.EmpleadoId=f.EmpleadoId JOIN dbo.NmConcepto k ON k.Codigo=f.Codigo AND k.Activo=1
 OUTER APPLY(SELECT TOP(1) Factor,Divisor FROM dbo.NmReglaCalculo r WHERE r.EmpresaId=@Empresa AND r.ConceptoId=k.Id AND r.Metodo=N'Horas' AND r.Activa=1 AND r.Desde<=@Inicio AND (r.Hasta IS NULL OR r.Hasta>=@Fin) ORDER BY r.Desde DESC)r WHERE f.Cantidad>0;
 IF EXISTS(SELECT 1 FROM #N WHERE Factor IS NULL) OR (SELECT COUNT(*) FROM #N)<>(SELECT COUNT(*) FROM #F WHERE Cantidad>0) THROW 51021,N'Falta la regla de cálculo por horas para este periodo. Complétala en Nómina, Condiciones de cotización.',1;
 DECLARE @Antes nvarchar(max)=(SELECT n.* FROM dbo.NmNovedad n JOIN #C c ON c.ContratoId=n.ContratoId WHERE n.PeriodoId=@PeriodoId AND n.Referencia LIKE N'TURNOS-%' FOR JSON PATH);
 DELETE n FROM dbo.NmNovedad n JOIN #C c ON c.ContratoId=n.ContratoId WHERE n.PeriodoId=@PeriodoId AND n.Referencia LIKE N'TURNOS-%';
 INSERT dbo.NmNovedad(PeriodoId,ContratoId,ConceptoId,Fecha,Cantidad,Valor,Referencia,Observaciones) SELECT @PeriodoId,ContratoId,ConceptoId,Fecha,Cantidad,Valor,N'TURNOS-'+CONVERT(nvarchar(8),@Inicio,112),N'Horas del cuadro de turnos de Talento Humano.' FROM #N WHERE Valor>0;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Despues,Motivo) VALUES(SYSDATETIMEOFFSET(),@UsuarioId,N'NmPeriodo',@PeriodoId,N'HorasTurnos',@Antes,@Filas,N'Horas del cuadro de turnos.');
 COMMIT;SELECT (SELECT COUNT(*) FROM #C) Colaboradores,(SELECT COUNT(*) FROM #N) Novedades;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
