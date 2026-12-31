-- Tablero de indicadores de Calidad (seguridad y salud en el trabajo), según la plantilla institucional de indicadores 2026.
-- Se instala después de FormatosIndicadores.sql y DireccionProyectos.sql. Se puede ejecutar más de una vez: no cambia fichas, preguntas ni permisos existentes.
SET XACT_ABORT ON;
IF DB_NAME()<>N'SigavSeguridad' THROW 51700,N'Este archivo se instala en la base SigavSeguridad.',1;
IF COL_LENGTH(N'dbo.AfIndicador',N'Area') IS NULL OR OBJECT_ID(N'dbo.AfIndicadorItem',N'U') IS NULL THROW 51700,N'Instala antes FormatosIndicadores.sql.',1;
IF NOT EXISTS(SELECT 1 FROM dbo.NavModulos WHERE Codigo=N'th.direccion.indicadores') THROW 51700,N'Instala antes DireccionProyectos.sql.',1;
GO
INSERT dbo.AfIndicador(Codigo,Nombre,Objetivo,Numerador,Denominador,Unidad,Meta,MenorEsMejor,Dominio,Interpretacion,Fuente,Interesados,Acumula,Semestral,Activo,Orden,Responsable,PorEquipos,Area)
SELECT v.*,N'Coordinador de seguridad y salud en el trabajo',0,N'Calidad' FROM(VALUES
(N'EST',N'Estructura del sistema de gestión',N'Verificar que el sistema de gestión de seguridad y salud en el trabajo tenga la política, los recursos, los procedimientos y los documentos que exige la norma.',N'Suma de los índices de cada componente',N'Componentes evaluados',N'Porcentaje',100,0,N'Estructura',N'De acuerdo a lo establecido por el DUR 1072 de 2015 la estructura del sistema de gestión está en un X%.',N'Lista de verificación del sistema de gestión',N'Dirección de Proyectos, Gerencia y COPASST',N'Ultimo',1,1,1),
(N'PTA',N'Ejecución del plan de trabajo',N'Medir el cumplimiento de las actividades del plan de trabajo anual.',N'Actividades desarrolladas del plan de trabajo',N'Actividades planeadas en el plan de trabajo',N'Porcentaje',95,0,N'Proceso',N'% de actividades cumplidas del plan de trabajo.',N'Plan de trabajo anual / informes de gestión',N'Dirección de Proyectos, Gerencia y COPASST',N'Suma',0,1,2),
(N'CAP',N'Plan de capacitaciones',N'Medir la ejecución del plan de capacitaciones.',N'Capacitaciones ejecutadas',N'Capacitaciones planeadas',N'Porcentaje',90,0,N'Proceso',N'La ejecución del plan de capacitación del periodo X es de X%.',N'Plan de capacitaciones',N'Dirección de Proyectos, Gerencia, Talento Humano y COPASST',N'Suma',0,1,3),
(N'CDS',N'Evaluación de estado de salud de los funcionarios',N'Conocer cuántos de los trabajadores evaluados no tienen recomendaciones médicas.',N'Trabajadores sin recomendaciones médicas',N'Total de trabajadores evaluados',N'Porcentaje',85,0,N'Proceso',N'% de colaboradores en condiciones de salud óptimas.',N'Resultado del diagnóstico de condiciones de salud',N'Dirección de Proyectos, Gerencia y COPASST',N'Suma',0,1,4),
(N'ATM',N'Proporción de accidentes de trabajo mortales',N'Vigilar los accidentes de trabajo mortales frente al total de accidentes.',N'Accidentes de trabajo mortales',N'Total de accidentes de trabajo',N'Porcentaje',0,1,N'Resultado',N'En el año el X% de accidentes fueron mortales.',N'Caracterización de la accidentalidad e investigaciones de accidentes',N'Dirección de Proyectos, Gerencia y COPASST',N'Suma',0,1,5),
(N'PEL',N'Prevalencia de la enfermedad laboral',N'Conocer los casos nuevos y antiguos de enfermedad laboral.',N'Casos nuevos y antiguos de enfermedad laboral',N'Promedio de trabajadores',N'Por 100000',0,1,N'Resultado',N'Por cada 100000 trabajadores existen X casos de enfermedades laborales en el periodo.',N'Furel e investigación de enfermedades laborales',N'Dirección de Proyectos, Gerencia y COPASST',N'Maximo',0,1,6),
(N'IEL',N'Incidencia de la enfermedad laboral',N'Conocer los casos nuevos de enfermedad laboral.',N'Casos nuevos de enfermedad laboral',N'Promedio de trabajadores',N'Por 100000',0.9,1,N'Resultado',N'Por cada 100000 trabajadores existen X casos nuevos de enfermedad laboral en el periodo.',N'Furel e investigación de enfermedades laborales',N'Dirección de Proyectos, Gerencia y COPASST',N'Promedio',0,1,7),
(N'SAT',N'Severidad de los accidentes de trabajo',N'Conocer los días perdidos por accidentes de trabajo.',N'Días de incapacidad por accidente de trabajo más días cargados',N'Trabajadores en el mes',N'Por 100',0.9,1,N'Resultado',N'Por cada cien trabajadores que laboraron en el mes se perdieron X días por accidentes de trabajo.',N'Portal ARL, Furat, Furel',N'Dirección de Proyectos, Gerencia y COPASST',N'Suma',0,1,8),
(N'FAT',N'Índice de frecuencia de accidentalidad',N'Conocer con qué frecuencia se presentan accidentes de trabajo.',N'Accidentes de trabajo en el mes',N'Trabajadores en el mes',N'Por 100',0.9,1,N'Resultado',N'Por cada cien trabajadores que laboraron en el mes se presentaron X accidentes de trabajo.',N'Matriz de caracterización de la accidentalidad',N'Dirección de Proyectos y COPASST',N'Suma',0,1,9),
(N'ACM',N'Ejecución de acciones correctivas, preventivas y de mejora',N'Medir la ejecución de las acciones derivadas de la investigación de incidentes y accidentes de trabajo.',N'Acciones correctivas, preventivas y de mejora ejecutadas',N'Acciones correctivas, preventivas y de mejora planteadas',N'Porcentaje',90,0,N'Proceso',N'% de actividades ejecutadas.',N'Formato de acciones correctivas, preventivas y de mejora; formato de inspecciones de seguridad',N'Dirección de Proyectos, Gerencia y COPASST',N'Suma',0,1,10),
(N'INV',N'Investigación de incidentes, accidentes y enfermedades laborales',N'Comprobar que se investiguen todos los incidentes, accidentes y enfermedades laborales.',N'Incidentes, accidentes y enfermedades laborales investigados',N'Incidentes, accidentes y enfermedades laborales presentados',N'Porcentaje',90,0,N'Proceso',N'% de investigaciones realizadas.',N'Portal ARL, Furat, Furel y formatos de investigación',N'Dirección de Proyectos, Gerencia y COPASST',N'Suma',0,1,11),
(N'INS',N'Inspecciones realizadas',N'Medir el cumplimiento del cronograma de inspecciones.',N'Inspecciones realizadas',N'Inspecciones planeadas',N'Porcentaje',90,0,N'Proceso',N'% de las inspecciones planeadas que se realizaron.',N'Programa y cronograma de inspecciones, inspecciones realizadas',N'Dirección de Proyectos, Gerencia y COPASST',N'Suma',0,1,12),
(N'SIM',N'Simulacros realizados',N'Medir el cumplimiento de los simulacros programados.',N'Simulacros realizados',N'Simulacros programados',N'Porcentaje',90,0,N'Proceso',N'% de simulacros ejecutados.',N'Plan anual de trabajo en SST',N'Dirección de Proyectos, Gerencia y COPASST',N'Suma',0,1,13),
(N'MED',N'Mediciones ambientales dentro de los parámetros establecidos',N'Comprobar que las mediciones ambientales cumplan los parámetros establecidos.',N'Mediciones ambientales dentro de los parámetros',N'Total de mediciones ambientales',N'Porcentaje',90,0,N'Proceso',N'% de mediciones ambientales cuyos resultados se encuentran dentro de los parámetros establecidos.',N'Mediciones ambientales',N'Dirección de Proyectos, Gerencia y COPASST',N'Suma',0,1,14),
(N'CMA',N'Desarrollo del cronograma de mediciones ambientales',N'Medir la ejecución del cronograma de mediciones ambientales.',N'Mediciones realizadas o en desarrollo',N'Mediciones programadas',N'Porcentaje',90,0,N'Proceso',N'% de actividades ejecutadas del cronograma de mediciones.',N'Cronograma de mediciones, informe de mediciones',N'Dirección de Proyectos, Gerencia y COPASST',N'Suma',0,0,15),
(N'PIA',N'Ejecución del plan de intervención de la accidentalidad',N'Medir las actividades derivadas del análisis de accidentalidad.',N'Actividades desarrolladas derivadas del análisis de accidentalidad',N'Actividades propuestas derivadas del análisis de accidentalidad',N'Porcentaje',90,0,N'Proceso',N'% de actividades cumplidas derivadas del análisis de accidentalidad.',N'Análisis de la accidentalidad, investigación de accidentes y reporte de incidentes',N'Dirección de Proyectos, Gerencia y COPASST',N'Suma',0,0,16)
)v(Codigo,Nombre,Objetivo,Numerador,Denominador,Unidad,Meta,MenorEsMejor,Dominio,Interpretacion,Fuente,Interesados,Acumula,Semestral,Activo,Orden) WHERE NOT EXISTS(SELECT 1 FROM dbo.AfIndicador a WHERE a.Codigo=v.Codigo);
GO
-- Lista de verificación de la estructura del sistema de gestión.
INSERT dbo.AfIndicadorItem(IndicadorId,Grupo,Pregunta,Peso,Orden)
SELECT i.Id,v.Grupo,v.Pregunta,v.Peso,v.Orden FROM dbo.AfIndicador i CROSS JOIN(VALUES
(N'Política de SST',N'Cuenta con la política de seguridad y salud en el trabajo',0.2,1),
(N'Política de SST',N'Está la política publicada y comunicada y existe evidencia de ello',0.4,2),
(N'Política de SST',N'Se encuentra en lugares visibles donde todos la puedan ver',0.4,3),
(N'Objetivos y metas',N'Se tienen definidos los objetivos del sistema de gestión SST',0.2,4),
(N'Objetivos y metas',N'Se han dado a conocer los objetivos de SST a toda la organización',0.4,5),
(N'Objetivos y metas',N'Los objetivos SST se encuentran en lugares accesibles y visibles para todos los trabajadores',0.4,6),
(N'Plan de trabajo anual',N'Existe el procedimiento para la definición e implementación del plan de trabajo anual',0.15,7),
(N'Plan de trabajo anual',N'Existe el documento físico o digital del plan de trabajo anual',0.15,8),
(N'Plan de trabajo anual',N'El plan de trabajo anual contempla los objetivos de SST',0.2,9),
(N'Plan de trabajo anual',N'El plan de trabajo anual ha sido socializado con el COPASST',0.3,10),
(N'Plan de trabajo anual',N'El plan de trabajo anual ha sido firmado por la Gerencia',0.2,11),
(N'Responsabilidades',N'Se encuentran definidas las responsabilidades y se evidencia en una matriz de roles o manual de funciones',0.5,12),
(N'Responsabilidades',N'Se han dado a conocer las responsabilidades a las personas implicadas y se ha verificado el correcto entendimiento de dichas responsabilidades',0.5,13),
(N'Asignación de recursos',N'Presupuesto con recursos financieros',0.33,14),
(N'Asignación de recursos',N'Presupuesto con recursos técnicos',0.33,15),
(N'Asignación de recursos',N'Presupuesto con recursos humanos',0.33,16),
(N'Identificación de peligros y riesgos',N'Procedimiento definido y documentado que incluye la metodología para la elaboración de la matriz de identificación de peligros y evaluación de riesgos',0.2,17),
(N'Identificación de peligros y riesgos',N'Instrumento o registro definido para el reporte de condiciones de trabajo peligrosas',0.4,18),
(N'Identificación de peligros y riesgos',N'Elaboración de la matriz de identificación de peligros y evaluación de riesgos que incluye los parámetros mínimos y el plan de acción',0.4,19),
(N'Funcionamiento del COPASST',N'Acta de conformación del COPASST',0.2,20),
(N'Funcionamiento del COPASST',N'Cumplimiento de reuniones del COPASST',0.8,21),
(N'Documentos que soportan el SG-SST',N'Existen todos los documentos requeridos para el soporte del SG-SST',1,22),
(N'Diagnóstico de las condiciones de salud de los trabajadores',N'Existe el procedimiento para efectuar el diagnóstico de las condiciones de salud de los trabajadores',1,23),
(N'Plan de emergencias',N'Todas las sedes tienen plan de emergencia',1,24),
(N'Capacitación en SST',N'Todas las áreas tienen plan de capacitación anual en SST',1,25)
)v(Grupo,Pregunta,Peso,Orden) WHERE i.Codigo=N'EST' AND NOT EXISTS(SELECT 1 FROM dbo.AfIndicadorItem x WHERE x.IndicadorId=i.Id);
GO
-- Navegación. Registran y presentan Calidad y SG-SST; reciben en Dirección de Proyectos. Nadie aprueba su propio tablero.
BEGIN TRAN;
DECLARE @Nuevo bit=0;
IF NOT EXISTS(SELECT 1 FROM dbo.NavModulos WHERE Codigo=N'cal.tablero')
BEGIN
 INSERT dbo.NavModulos(Codigo,Nombre,Descripcion,Icono,PadreId,Orden,Activo,Visible,Implementado,Area,Controlador,Accion)
 SELECT N'cal.tablero',N'Tablero de indicadores',N'Indicadores mensuales de seguridad y salud en el trabajo: resultados, análisis, plan de acción y presentación.',N'chart-no-axes-combined',Id,6,1,1,1,N'Calidad',N'Tablero',N'Index' FROM dbo.NavModulos WHERE Codigo=N'cal';
 SET @Nuevo=1;
END;
IF @Nuevo=1
BEGIN
 INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
 SELECT r.idRol,m.Id,1,1,1,CASE WHEN r.nombre=N'Administrador' THEN 1 ELSE 0 END,0,0,1,1 FROM dbo.Roles r CROSS JOIN dbo.NavModulos m WHERE m.Codigo=N'cal.tablero' AND r.nombre IN(N'Administrador',N'Calidad',N'SG-SST');
 -- SG-SST necesita ver el módulo Calidad en el menú para llegar al tablero.
 UPDATE p SET Consultar=1 FROM dbo.NavPermisos p JOIN dbo.NavModulos m ON m.Id=p.ModuloId JOIN dbo.Roles r ON r.idRol=p.RolId WHERE m.Codigo=N'cal' AND r.nombre=N'SG-SST';
 INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
 SELECT r.idRol,m.Id,1,0,0,0,0,0,0,0 FROM dbo.Roles r CROSS JOIN dbo.NavModulos m WHERE m.Codigo=N'cal' AND r.nombre=N'SG-SST' AND NOT EXISTS(SELECT 1 FROM dbo.NavPermisos x WHERE x.RolId=r.idRol AND x.ModuloId=m.Id);
END;
UPDATE dbo.NavModulos SET Descripcion=N'Reportes mensuales de indicadores enviados por Sistemas y por Calidad.' WHERE Codigo=N'th.direccion.indicadores' AND Descripcion=N'Reportes mensuales de indicadores enviados por Sistemas.';
COMMIT;
GO
