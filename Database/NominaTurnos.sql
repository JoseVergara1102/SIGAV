-- Horas del cuadro de turnos hacia Nómina y decisión sobre las horas extras.
SET XACT_ABORT ON;
IF DB_NAME()<>N'SigavSeguridad' COLLATE Latin1_General_CI_AS
 THROW 51000,N'Este proceso pertenece exclusivamente a la base de trabajo de Nómina.',1;
GO
-- Qué se hace con las horas extras de cada persona en un periodo: pagarlas en la nómina o dejarlas como tiempo compensatorio.
IF OBJECT_ID(N'dbo.NmDecisionHoras',N'U') IS NULL
CREATE TABLE dbo.NmDecisionHoras(Id int IDENTITY PRIMARY KEY,PeriodoId int NOT NULL REFERENCES dbo.NmPeriodo(Id) ON DELETE CASCADE,EmpleadoId int NOT NULL REFERENCES dbo.NmEmpleado(Id) ON DELETE CASCADE,Decision nvarchar(20) NOT NULL,
 ExtraDia decimal(9,2) NOT NULL,ExtraNoche decimal(9,2) NOT NULL,FestivaDia decimal(9,2) NOT NULL,FestivaNoche decimal(9,2) NOT NULL,UsuarioId int NOT NULL,Fecha datetimeoffset NOT NULL,
 CONSTRAINT CK_NmDecisionHoras_Decision CHECK(Decision IN(N'Pago',N'Compensatorio')),CONSTRAINT UX_NmDecisionHoras UNIQUE(PeriodoId,EmpleadoId));
GO
-- Una decisión tomada queda bloqueada. Al revertirla se conserva como «Revertida» y la persona vuelve a estar por decidir.
IF COL_LENGTH(N'dbo.NmDecisionHoras',N'Version') IS NULL ALTER TABLE dbo.NmDecisionHoras ADD Version rowversion NOT NULL;
IF NOT EXISTS(SELECT 1 FROM sys.check_constraints WHERE name=N'CK_NmDecisionHoras_Decision' AND definition LIKE N'%Revertida%')
BEGIN
 ALTER TABLE dbo.NmDecisionHoras DROP CONSTRAINT CK_NmDecisionHoras_Decision;
 ALTER TABLE dbo.NmDecisionHoras ADD CONSTRAINT CK_NmDecisionHoras_Decision CHECK(Decision IN(N'Pago',N'Compensatorio',N'Revertida'));
END;
GO
-- El día libre con que se compensan las horas extras se registra como ausencia y no cambia el pago.
IF NOT EXISTS(SELECT 1 FROM dbo.ThMotivoAusencia WHERE Codigo=N'COMPENSATORIO' OR Nombre=N'Tiempo compensatorio') INSERT dbo.ThMotivoAusencia(Codigo,Nombre,Activo) VALUES(N'COMPENSATORIO',N'Tiempo compensatorio',1);
INSERT dbo.NmMotivoAusencia(MotivoId,Tipo) SELECT m.Id,N'NoAfecta' FROM dbo.ThMotivoAusencia m WHERE m.Codigo=N'COMPENSATORIO' AND NOT EXISTS(SELECT 1 FROM dbo.NmMotivoAusencia n WHERE n.MotivoId=m.Id);
GO
CREATE OR ALTER PROCEDURE dbo.usp_Nm_ConsultarHorasTurnos @UsuarioId int,@Desde date,@Hasta date,@ConSalario bit=0
AS
BEGIN
 SET NOCOUNT ON;
 -- Rige el permiso de turnos y, para el salario, el de salarios. En Nómina basta el de Pago de horas extras.
 IF EXISTS(SELECT 1 FROM(VALUES(N'th.turnos'),(N'th.salarios'))x(Codigo) WHERE (x.Codigo=N'th.turnos' OR @ConSalario=1) AND NOT EXISTS(SELECT 1 FROM dbo.Usuarios u JOIN dbo.Roles r ON r.idRol=u.idRol AND r.estado=1 JOIN dbo.NavPermisos p ON p.RolId=r.idRol AND p.Consultar=1 JOIN dbo.NavModulos m ON m.Id=p.ModuloId AND m.Activo=1 WHERE u.idCliente=@UsuarioId AND u.estado=1 AND m.Codigo COLLATE DATABASE_DEFAULT IN(x.Codigo COLLATE DATABASE_DEFAULT,N'nom.horas-extras'))) THROW 51001,N'Tu perfil no tiene autorización para consultar estas horas.',1;
 SELECT c.Id ContratoId,c.EmpleadoId,CASE WHEN @ConSalario=1 THEN COALESCE(s.Salario,c.Salario) ELSE CONVERT(decimal(18,4),0) END Salario,c.HorasMes,c.TipoSalario,c.EmpresaId,ISNULL(c.GrupoId,0) GrupoId,c.Periodicidad
 FROM dbo.NmContrato c OUTER APPLY(SELECT TOP(1) Salario FROM dbo.NmSalarioVigencia s WHERE s.ContratoId=c.Id AND s.Desde<=@Desde ORDER BY s.Desde DESC)s
 WHERE (c.Activo=1 OR c.RetiroId IS NOT NULL) AND c.Inicio<=@Hasta AND (c.Fin IS NULL OR c.Fin>=@Desde);
 SELECT DISTINCT c.Codigo,r.Desde,ISNULL(r.Hasta,CONVERT(date,'99991231')) Hasta,r.Factor/r.Divisor Factor FROM dbo.NmReglaCalculo r JOIN dbo.NmConcepto c ON c.Id=r.ConceptoId AND c.Activo=1
 WHERE r.Metodo=N'Horas' AND r.Activa=1 AND r.Desde<=@Hasta AND (r.Hasta IS NULL OR r.Hasta>=@Desde) AND c.Codigo IN(N'DV05',N'DV06',N'DV07',N'DV08',N'DV09',N'DV10',N'DV11');
 SELECT Id,Codigo,Nombre,Estado FROM dbo.NmPeriodo WHERE Inicio=@Desde AND Fin=@Hasta ORDER BY Id;
 SELECT c.EmpleadoId,k.Codigo,n.PeriodoId,SUM(n.Cantidad) Cantidad FROM dbo.NmNovedad n JOIN dbo.NmPeriodo p ON p.Id=n.PeriodoId AND p.Inicio=@Desde AND p.Fin=@Hasta JOIN dbo.NmContrato c ON c.Id=n.ContratoId JOIN dbo.NmConcepto k ON k.Id=n.ConceptoId
 WHERE n.Referencia LIKE N'TURNOS-%' GROUP BY c.EmpleadoId,k.Codigo,n.PeriodoId;
 SELECT d.Id,d.Version,d.EmpleadoId,d.PeriodoId,d.Decision,d.ExtraDia,d.ExtraNoche,d.FestivaDia,d.FestivaNoche FROM dbo.NmDecisionHoras d JOIN dbo.NmPeriodo p ON p.Id=d.PeriodoId AND p.Inicio=@Desde AND p.Fin=@Hasta;
END;
GO
-- @Filas: [{"EmpleadoId":1,"Codigo":"DV05","Cantidad":12}]. Reemplaza lo enviado antes por el cuadro para esas personas; las novedades manuales no se tocan.
-- Las horas extras solo entran si en Pago de horas extras se decidió pagarlas; los recargos entran siempre.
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
 DECLARE @SinDecidir int=(SELECT COUNT(DISTINCT f.EmpleadoId) FROM #F f WHERE f.Codigo IN(N'DV08',N'DV09',N'DV10',N'DV11') AND f.Cantidad>0 AND NOT EXISTS(SELECT 1 FROM dbo.NmDecisionHoras d WHERE d.PeriodoId=@PeriodoId AND d.EmpleadoId=f.EmpleadoId AND d.Decision<>N'Revertida'));
 UPDATE f SET Cantidad=0 FROM #F f WHERE f.Codigo IN(N'DV08',N'DV09',N'DV10',N'DV11') AND NOT EXISTS(SELECT 1 FROM dbo.NmDecisionHoras d WHERE d.PeriodoId=@PeriodoId AND d.EmpleadoId=f.EmpleadoId AND d.Decision=N'Pago');
 SELECT x.EmpleadoId,c.Id ContratoId,c.HorasMes,COALESCE(s.Salario,c.Salario) Salario,CASE WHEN c.Inicio>@Inicio THEN c.Inicio ELSE @Inicio END Fecha INTO #C
 FROM(SELECT DISTINCT EmpleadoId FROM #F)x JOIN dbo.NmContrato c ON c.EmpleadoId=x.EmpleadoId AND (c.Activo=1 OR c.RetiroId IS NOT NULL) AND c.TipoSalario=N'Ordinario' AND c.EmpresaId=@Empresa AND ISNULL(c.GrupoId,0)=ISNULL(@Grupo,0) AND c.Periodicidad=@Periodicidad AND c.Inicio<=@Fin AND (c.Fin IS NULL OR c.Fin>=@Inicio)
 JOIN dbo.NmEmpleado e ON e.Id=c.EmpleadoId AND (e.Activo=1 OR c.RetiroId IS NOT NULL) OUTER APPLY(SELECT TOP(1) Salario FROM dbo.NmSalarioVigencia s WHERE s.ContratoId=c.Id AND s.Desde<=@Inicio ORDER BY s.Desde DESC)s;
 SELECT @Texto=STRING_AGG(e.Nombres+N' '+e.Apellidos,N', ') FROM(SELECT TOP(8) x.EmpleadoId FROM(SELECT DISTINCT EmpleadoId FROM #F)x WHERE (SELECT COUNT(*) FROM #C c WHERE c.EmpleadoId=x.EmpleadoId)<>1)q JOIN dbo.NmEmpleado e ON e.Id=q.EmpleadoId;
 IF @Texto IS NOT NULL BEGIN SET @Texto=LEFT(N'No tienen un único contrato ordinario activo en este periodo: '+@Texto+N'.',2000);THROW 51009,@Texto,1;END;
 SELECT @Texto=STRING_AGG(e.Nombres+N' '+e.Apellidos,N', ') FROM(SELECT DISTINCT TOP(8) c.EmpleadoId FROM #C c JOIN #F f ON f.EmpleadoId=c.EmpleadoId AND f.Cantidad>0 JOIN dbo.NmConcepto k ON k.Codigo=f.Codigo JOIN dbo.NmNovedad n ON n.PeriodoId=@PeriodoId AND n.ContratoId=c.ContratoId AND n.ConceptoId=k.Id AND n.Referencia NOT LIKE N'TURNOS-%')q JOIN dbo.NmEmpleado e ON e.Id=q.EmpleadoId;
 IF @Texto IS NOT NULL BEGIN SET @Texto=LEFT(N'Ya tienen horas del mismo concepto registradas a mano y se pagarían dos veces: '+@Texto+N'. Retira esas novedades o deja a esas personas sin seleccionar.',2000);THROW 51006,@Texto,1;END;
 SELECT c.EmpleadoId,c.ContratoId,k.Id ConceptoId,k.Codigo,c.Fecha,f.Cantidad,r.Factor,ROUND(c.Salario*f.Cantidad*r.Factor/(c.HorasMes*r.Divisor),0) Valor INTO #N
 FROM #F f JOIN #C c ON c.EmpleadoId=f.EmpleadoId JOIN dbo.NmConcepto k ON k.Codigo=f.Codigo AND k.Activo=1
 OUTER APPLY(SELECT TOP(1) Factor,Divisor FROM dbo.NmReglaCalculo r WHERE r.EmpresaId=@Empresa AND r.ConceptoId=k.Id AND r.Metodo=N'Horas' AND r.Activa=1 AND r.Desde<=@Inicio AND (r.Hasta IS NULL OR r.Hasta>=@Fin) ORDER BY r.Desde DESC)r WHERE f.Cantidad>0;
 IF EXISTS(SELECT 1 FROM #N WHERE Factor IS NULL) OR (SELECT COUNT(*) FROM #N)<>(SELECT COUNT(*) FROM #F WHERE Cantidad>0) THROW 51021,N'Falta la regla de cálculo por horas para este periodo. Complétala en Nómina, Condiciones de cotización.',1;
 DECLARE @Antes nvarchar(max)=(SELECT n.* FROM dbo.NmNovedad n JOIN #C c ON c.ContratoId=n.ContratoId WHERE n.PeriodoId=@PeriodoId AND n.Referencia LIKE N'TURNOS-%' FOR JSON PATH);
 DELETE n FROM dbo.NmNovedad n JOIN #C c ON c.ContratoId=n.ContratoId WHERE n.PeriodoId=@PeriodoId AND n.Referencia LIKE N'TURNOS-%';
 INSERT dbo.NmNovedad(PeriodoId,ContratoId,ConceptoId,Fecha,Cantidad,Valor,Referencia,Observaciones) SELECT @PeriodoId,ContratoId,ConceptoId,Fecha,Cantidad,Valor,N'TURNOS-'+CONVERT(nvarchar(8),@Inicio,112),N'Horas del cuadro de turnos de Talento Humano.' FROM #N WHERE Valor>0;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Despues,Motivo) VALUES(SYSDATETIMEOFFSET(),@UsuarioId,N'NmPeriodo',@PeriodoId,N'HorasTurnos',@Antes,@Filas,N'Horas del cuadro de turnos.');
 COMMIT;SELECT (SELECT COUNT(*) FROM #C) Colaboradores,(SELECT COUNT(*) FROM #N) Novedades,@SinDecidir SinDecidir;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
-- @Filas trae todas las horas del cuadro de cada persona, igual que usp_Nm_AplicarHorasTurnos. Con la captura abierta el cambio entra de inmediato.
CREATE OR ALTER PROCEDURE dbo.usp_Nm_DecidirHorasExtras @UsuarioId int,@PeriodoId int,@Decision nvarchar(20),@Filas nvarchar(max)
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;EXEC dbo.usp_Nm_ExigirAcceso @UsuarioId,N'nom.horas-extras',N'Editar';
 IF @Decision IS NULL OR @Decision NOT IN(N'Pago',N'Compensatorio',N'Revertida') THROW 51003,N'Indica si las horas se pagan o quedan como compensatorio.',1;
 IF ISJSON(@Filas)<>1 THROW 51003,N'Las horas enviadas no son válidas.',1;
 BEGIN TRY BEGIN TRAN;EXEC dbo.usp_Nm_Bloqueo;
 DECLARE @Estado nvarchar(20)=(SELECT Estado FROM dbo.NmPeriodo WITH(UPDLOCK,HOLDLOCK) WHERE Id=@PeriodoId);
 IF @Estado IS NULL THROW 51004,N'Periodo de nómina no encontrado.',1;
 IF EXISTS(SELECT 1 FROM dbo.NmPago g JOIN dbo.NmLiquidacion l ON l.Id=g.OrigenId AND g.Origen=N'Liquidacion' WHERE l.PeriodoId=@PeriodoId AND g.Estado<>N'Anulado') THROW 51007,N'Esta nómina ya tiene pagos preparados o realizados. Anúlalos antes de cambiar las horas extras.',1;
 DECLARE @H TABLE(EmpleadoId int PRIMARY KEY,D decimal(9,2),N decimal(9,2),F decimal(9,2),G decimal(9,2));
 INSERT @H SELECT EmpleadoId,SUM(CASE Codigo WHEN N'DV08' THEN Cantidad ELSE 0 END),SUM(CASE Codigo WHEN N'DV09' THEN Cantidad ELSE 0 END),SUM(CASE Codigo WHEN N'DV10' THEN Cantidad ELSE 0 END),SUM(CASE Codigo WHEN N'DV11' THEN Cantidad ELSE 0 END) FROM OPENJSON(@Filas) WITH(EmpleadoId int,Codigo nvarchar(20),Cantidad decimal(9,2)) GROUP BY EmpleadoId;
 IF NOT EXISTS(SELECT 1 FROM @H) OR EXISTS(SELECT 1 FROM @H WHERE (@Decision<>N'Revertida' AND D+N+F+G<=0) OR D<0 OR N<0 OR F<0 OR G<0) THROW 51003,N'Selecciona colaboradores que tengan horas extras.',1;
 IF @Decision<>N'Revertida' AND EXISTS(SELECT 1 FROM dbo.NmDecisionHoras d WITH(UPDLOCK,HOLDLOCK) JOIN @H h ON h.EmpleadoId=d.EmpleadoId WHERE d.PeriodoId=@PeriodoId AND d.Decision<>N'Revertida') THROW 51007,N'La decisión sobre estas horas extras ya está tomada. Reviértela antes de cambiarla.',1;
 IF @Decision=N'Revertida' AND EXISTS(SELECT 1 FROM @H h WHERE NOT EXISTS(SELECT 1 FROM dbo.NmDecisionHoras d WHERE d.PeriodoId=@PeriodoId AND d.EmpleadoId=h.EmpleadoId AND d.Decision<>N'Revertida')) THROW 51007,N'No hay una decisión vigente para revertir.',1;
 DECLARE @Antes nvarchar(max)=(SELECT d.EmpleadoId,d.Decision,d.ExtraDia,d.ExtraNoche,d.FestivaDia,d.FestivaNoche FROM dbo.NmDecisionHoras d JOIN @H h ON h.EmpleadoId=d.EmpleadoId WHERE d.PeriodoId=@PeriodoId FOR JSON PATH);
 DELETE d FROM dbo.NmDecisionHoras d JOIN @H h ON h.EmpleadoId=d.EmpleadoId WHERE d.PeriodoId=@PeriodoId;
 INSERT dbo.NmDecisionHoras(PeriodoId,EmpleadoId,Decision,ExtraDia,ExtraNoche,FestivaDia,FestivaNoche,UsuarioId,Fecha) SELECT @PeriodoId,EmpleadoId,@Decision,D,N,F,G,@UsuarioId,SYSDATETIMEOFFSET() FROM @H;
 INSERT dbo.NmTrazaProceso(Fecha,UsuarioId,Entidad,RegistroId,Operacion,Antes,Despues,Motivo) SELECT SYSDATETIMEOFFSET(),@UsuarioId,N'NmPeriodo',@PeriodoId,N'HorasExtras',@Antes,(SELECT EmpleadoId,@Decision Decision,D ExtraDia,N ExtraNoche,F FestivaDia,G FestivaNoche FROM @H FOR JSON PATH),CASE WHEN @Decision=N'Revertida' THEN N'Decisión revertida sobre horas extras.' ELSE N'Decisión sobre horas extras.' END;
 IF @Estado=N'Abierto' EXEC dbo.usp_Nm_AplicarHorasTurnos @UsuarioId,@PeriodoId,@Filas;
 COMMIT;SELECT @Estado Estado,(SELECT COUNT(*) FROM @H) Personas;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO
GRANT EXECUTE ON dbo.usp_Nm_DecidirHorasExtras TO NmEjecutorProcesos;
GO
INSERT dbo.NavModulos(Codigo,Nombre,Descripcion,PadreId,Icono,Orden,Implementado,Activo,Visible,Area,Controlador,Accion)
SELECT N'nom.horas-extras',N'Pago de horas extras',N'Horas extras por colaborador: pagarlas en la nómina o dejarlas como compensatorio.',p.Id,N'clock',105,1,1,1,N'Nomina',N'HorasExtras',N'Index' FROM dbo.NavModulos p WHERE p.Codigo=N'nom' AND NOT EXISTS(SELECT 1 FROM dbo.NavModulos m WHERE m.Codigo=N'nom.horas-extras');
INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
SELECT r.idRol,m.Id,1,1,1,0,1,0,1,1 FROM dbo.Roles r JOIN dbo.NavModulos m ON m.Codigo=N'nom.horas-extras' WHERE r.nombre=N'Administrador' AND NOT EXISTS(SELECT 1 FROM dbo.NavPermisos p WHERE p.RolId=r.idRol AND p.ModuloId=m.Id);
GO
