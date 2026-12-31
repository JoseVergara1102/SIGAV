-- Listas y datos para diligenciar los formatos de Sistemas y de Biomédica por selección.
-- Se puede ejecutar más de una vez. No borra registros ni cambia permisos. Requiere FormatosIndicadores.sql.
SET XACT_ABORT ON;
IF DB_NAME()<>N'SigavSeguridad' THROW 51700,N'Este archivo se instala en la base SigavSeguridad.',1;
IF OBJECT_ID(N'dbo.usp_Sigav_Acceso',N'P') IS NULL THROW 51700,N'Instala antes FormatosIndicadores.sql.',1;
GO
IF OBJECT_ID(N'dbo.AfFormatoLista',N'U') IS NULL
CREATE TABLE dbo.AfFormatoLista(Codigo nvarchar(30) NOT NULL PRIMARY KEY,Nombre nvarchar(80) NOT NULL,Orden int NOT NULL);
GO
IF OBJECT_ID(N'dbo.AfFormatoOpcion',N'U') IS NULL
CREATE TABLE dbo.AfFormatoOpcion(Id int IDENTITY PRIMARY KEY,Lista nvarchar(30) NOT NULL CONSTRAINT FK_AfFormatoOpcion_Lista REFERENCES dbo.AfFormatoLista(Codigo),Valor nvarchar(200) NOT NULL,Activa bit NOT NULL CONSTRAINT DF_AfFormatoOpcion_Activa DEFAULT 1,UsuarioId int NULL,Fecha datetimeoffset(0) NOT NULL,Version rowversion,CONSTRAINT UQ_AfFormatoOpcion UNIQUE(Lista,Valor));
GO
-- Área dueña de la lista; vacía si la comparten todas.
IF COL_LENGTH(N'dbo.AfFormatoLista',N'Area') IS NULL ALTER TABLE dbo.AfFormatoLista ADD Area nvarchar(30) NULL;
GO
DECLARE @Nuevas TABLE(Codigo nvarchar(30));
INSERT dbo.AfFormatoLista(Codigo,Nombre,Orden) OUTPUT inserted.Codigo INTO @Nuevas
SELECT v.* FROM(VALUES(N'sistemas',N'Sistemas y aplicaciones',1),(N'ciudades',N'Ciudades',2),(N'estados-equipo',N'Estado del equipo',3),(N'marcas',N'Marcas',4),(N'tipos-ram',N'Tipos de memoria RAM',5),(N'discos',N'Tipos de disco',6),
(N'conexiones',N'Tipos de monitor, mouse y teclado',7),(N'sistemas-operativos',N'Sistemas operativos',8),(N'office',N'Versiones de Office',9),(N'antivirus',N'Antivirus',10),(N'licencias',N'Estado de la licencia',11),
(N'mantenimientos',N'Tipos de mantenimiento',12),(N'fallas',N'Fallas reportadas',13),(N'repuestos',N'Repuestos',14),(N'observaciones',N'Observaciones frecuentes de servicio',15),(N'camaras',N'Lugares y cámaras',16),
(N'pagos',N'Sistemas de pago',17),(N'fletes',N'Fletes por cuenta de',18),(N'asegurado',N'Asegurado por',19),(N'motivos-video',N'Motivos de solicitud de video',20),(N'centros-orden',N'Centros de costo de la orden de compra',21),
(N'servicios-biomedica',N'Tipos de servicio',30),(N'fallas-biomedica',N'Fallas reportadas',31),(N'clasificacion-biomedica',N'Clasificación biomédica',32),(N'adquisiciones',N'Formas de adquisición',33),(N'fuentes-alerta',N'Fuentes de alertas sanitarias',34),(N'tipos-alerta',N'Tipos de alerta sanitaria',35),(N'parametros-desempeno',N'Parámetros de la evaluación de desempeño',36))v(Codigo,Nombre,Orden)
WHERE NOT EXISTS(SELECT 1 FROM dbo.AfFormatoLista l WHERE l.Codigo=v.Codigo);
UPDATE dbo.AfFormatoLista SET Area=N'Biomedica' WHERE Area IS NULL AND Codigo IN(N'servicios-biomedica',N'fallas-biomedica',N'clasificacion-biomedica',N'adquisiciones',N'fuentes-alerta',N'tipos-alerta',N'parametros-desempeno');
UPDATE dbo.AfFormatoLista SET Area=N'Sistemas' WHERE Area IS NULL AND Codigo NOT IN(N'ciudades',N'pagos',N'fletes',N'asegurado',N'centros-orden',N'estados-equipo');
-- Las opciones iniciales solo se cargan al crear la lista: lo que después se renombre o desactive en la pantalla se respeta.
INSERT dbo.AfFormatoOpcion(Lista,Valor,Fecha)
SELECT v.Lista,v.Valor,SYSDATETIMEOFFSET() AT TIME ZONE N'SA Pacific Standard Time' FROM(VALUES
(N'sistemas',N'SISMA SALUD'),(N'sistemas',N'SIGAV'),(N'sistemas',N'CORREO INSTITUCIONAL'),(N'sistemas',N'EQUIPO Y RED'),
(N'ciudades',N'Montería'),(N'ciudades',N'Bogotá'),(N'ciudades',N'Medellín'),(N'ciudades',N'Barranquilla'),(N'ciudades',N'Cartagena'),(N'ciudades',N'Sincelejo'),(N'ciudades',N'Cali'),(N'ciudades',N'Bucaramanga'),
(N'estados-equipo',N'NUEVO'),(N'estados-equipo',N'BUENO'),(N'estados-equipo',N'REGULAR'),(N'estados-equipo',N'MALO'),
(N'tipos-ram',N'DDR2'),(N'tipos-ram',N'DDR3'),(N'tipos-ram',N'DDR4'),(N'tipos-ram',N'DDR5'),
(N'discos',N'HDD'),(N'discos',N'SSD SATA'),(N'discos',N'SSD M.2'),(N'discos',N'SSD NVMe'),
(N'conexiones',N'USB'),(N'conexiones',N'INALÁMBRICO'),(N'conexiones',N'PS/2'),(N'conexiones',N'LCD'),(N'conexiones',N'LED'),(N'conexiones',N'INTEGRADO'),
(N'office',N'OFFICE 2013'),(N'office',N'OFFICE 2016'),(N'office',N'OFFICE 2019'),(N'office',N'OFFICE 2021'),(N'office',N'MICROSOFT 365'),(N'office',N'LIBREOFFICE'),(N'office',N'NO TIENE'),
(N'antivirus',N'WINDOWS DEFENDER'),(N'antivirus',N'NO TIENE'),(N'licencias',N'CON LICENCIA'),(N'licencias',N'NO LICENCIA'),(N'licencias',N'LICENCIA LIBRE'),
(N'mantenimientos',N'PREVENTIVO'),(N'mantenimientos',N'CORRECTIVO'),
(N'fallas',N'MANTENIMIENTO PREVENTIVO'),(N'fallas',N'NO ENCIENDE'),(N'fallas',N'LENTITUD'),(N'fallas',N'NO IMPRIME'),(N'fallas',N'SIN CONEXIÓN A LA RED'),(N'fallas',N'NO DA IMAGEN'),(N'fallas',N'SE APAGA O REINICIA'),
(N'repuestos',N'BATERÍA'),(N'repuestos',N'BOARD'),(N'repuestos',N'TECLADO'),(N'repuestos',N'MOUSE'),(N'repuestos',N'MEMORIA RAM'),(N'repuestos',N'DISCO SSD'),(N'repuestos',N'FUENTE DE PODER'),(N'repuestos',N'CARGADOR'),(N'repuestos',N'CABLE DE PODER'),(N'repuestos',N'PASTA TÉRMICA'),(N'repuestos',N'TÓNER'),(N'repuestos',N'FUSIBLE'),
(N'observaciones',N'SE REALIZA MANTENIMIENTO PREVENTIVO CON LIMPIEZA GENERAL Y VERIFICACIÓN DE FUNCIONAMIENTO.'),(N'observaciones',N'SE REALIZA MANTENIMIENTO CORRECTIVO Y EL EQUIPO QUEDA FUNCIONANDO.'),(N'observaciones',N'EL EQUIPO QUEDA PENDIENTE DE REPUESTO.'),
(N'pagos',N'CONTADO'),(N'pagos',N'CREDITO'),(N'fletes',N'PROVEEDOR'),(N'fletes',N'CLÍNICA'),(N'fletes',N'NO APLICA'),(N'asegurado',N'PROVEEDOR'),(N'asegurado',N'CLÍNICA'),(N'asegurado',N'NO APLICA'),
(N'motivos-video',N'Pérdida de un objeto personal.'),(N'motivos-video',N'Verificación de un incidente de seguridad.'),(N'motivos-video',N'Verificación de ingreso o salida de personas.'),
(N'servicios-biomedica',N'PREVENTIVO'),(N'servicios-biomedica',N'CORRECTIVO'),(N'servicios-biomedica',N'CALIBRACIÓN'),(N'servicios-biomedica',N'INSTALACIÓN'),
(N'fallas-biomedica',N'MANTENIMIENTO PREVENTIVO'),(N'fallas-biomedica',N'NO ENCIENDE'),(N'fallas-biomedica',N'BATERÍA AGOTADA'),(N'fallas-biomedica',N'ACCESORIO DAÑADO'),
(N'clasificacion-biomedica',N'DIAGNÓSTICO'),(N'clasificacion-biomedica',N'TRATAMIENTO Y MANTENIMIENTO DE LA VIDA'),(N'clasificacion-biomedica',N'REHABILITACIÓN'),(N'clasificacion-biomedica',N'PREVENCIÓN'),(N'clasificacion-biomedica',N'ANÁLISIS DE LABORATORIO'),
(N'adquisiciones',N'COMPRA'),(N'adquisiciones',N'DONACIÓN'),(N'adquisiciones',N'COMODATO'),(N'adquisiciones',N'ARRENDAMIENTO'),
(N'fuentes-alerta',N'INVIMA'),(N'tipos-alerta',N'ALERTA SANITARIA'),(N'tipos-alerta',N'INFORME DE SEGURIDAD'),(N'tipos-alerta',N'RETIRO DE PRODUCTO'),
(N'parametros-desempeno',N'DESFIBRILADOR ; 01 ; ANALIZADOR DE DESFIBRILACION ; 5002058 ; BPM ; 40 ; 1 ; 39 ; 41'),
(N'parametros-desempeno',N'DESFIBRILADOR ; 02 ; ANALIZADOR DE DESFIBRILACION ; 5002058 ; BPM ; 80 ; 1 ; 79 ; 81'),
(N'parametros-desempeno',N'DESFIBRILADOR ; 03 ; ANALIZADOR DE DESFIBRILACION ; 5002058 ; BPM ; 120 ; 1 ; 119 ; 121'),
(N'parametros-desempeno',N'DESFIBRILADOR ; 04 ; ANALIZADOR DE DESFIBRILACION ; 5002058 ; BPM ; 160 ; 1 ; 159 ; 161'),
(N'parametros-desempeno',N'DESFIBRILADOR ; 05 ; ANALIZADOR DE DESFIBRILACION ; 5002058 ; BPM ; 180 ; 1 ; 179 ; 181'),
(N'parametros-desempeno',N'DESFIBRILADOR ; 06 ; ANALIZADOR DE DESFIBRILACION ; 5002058 ; J ; 100 ; 0.15 ; 85 ; 115'),
(N'parametros-desempeno',N'DESFIBRILADOR ; 07 ; ANALIZADOR DE DESFIBRILACION ; 5002058 ; J ; 200 ; 0.15 ; 170 ; 230'),
(N'parametros-desempeno',N'DESFIBRILADOR ; 08 ; ANALIZADOR DE DESFIBRILACION ; 5002058 ; TIEMPO DESC ; 200J ; <11 SEG ; N/A ; N/A'),
(N'parametros-desempeno',N'DESFIBRILADOR ; 09 ; ANALIZADOR DE DESFIBRILACION ; 5002058 ; J ; 300 ; 0.15 ; 255 ; 345'),
(N'parametros-desempeno',N'DESFIBRILADOR ; 10 ; ANALIZADOR DE DESFIBRILACION ; 5002058 ; J ; 360 ; 0.15 ; 306 ; 414'),
(N'parametros-desempeno',N'DESFIBRILADOR ; 11 ; ANALIZADOR DE DESFIBRILACION ; 5002058 ; TIEMPO DESC ; 360J ; <14 SEG ; N/A ; N/A'),
(N'parametros-desempeno',N'DESFIBRILADOR ; 12 ; ANALIZADOR DE DESFIBRILACION ; 5002058 ; BPM MARC ; 60 ; 0.015 ; 59.1 ; 60.9'),
(N'parametros-desempeno',N'DESFIBRILADOR ; 13 ; ANALIZADOR DE DESFIBRILACION ; 5002058 ; MA MARC ; 60 ; 0.05 ; 57 ; 63'),
(N'parametros-desempeno',N'DESFIBRILADOR ; 14 ; ANALIZADOR DE DESFIBRILACION ; 5002058 ; BPM MARC ; 100 ; 0.015 ; 98.5 ; 101.5'),
(N'parametros-desempeno',N'DESFIBRILADOR ; 15 ; ANALIZADOR DE DESFIBRILACION ; 5002058 ; MA MARC ; 100 ; 0.05 ; 95 ; 105'),
(N'parametros-desempeno',N'DESFIBRILADOR ; 16 ; ANALIZADOR DE DESFIBRILACION ; 5002058 ; BPM MARC ; 120 ; 0.015 ; 118.2 ; 121.8'),
(N'parametros-desempeno',N'DESFIBRILADOR ; 17 ; ANALIZADOR DE DESFIBRILACION ; 5002058 ; MA MARC ; 200 ; 0.05 ; 190 ; 210'),
(N'parametros-desempeno',N'HOLTER, ELECTROCARDIÓGRAFO Y PRUEBA DE ESFUERZO ; 01 ; SIMULADOR MULTIPARAMETROS ; JH15101000018 ; BPM ; 40 ; 1 ; 39 ; 41'),
(N'parametros-desempeno',N'HOLTER, ELECTROCARDIÓGRAFO Y PRUEBA DE ESFUERZO ; 02 ; SIMULADOR MULTIPARAMETROS ; JH15101000018 ; BPM ; 60 ; 1 ; 59 ; 61'),
(N'parametros-desempeno',N'HOLTER, ELECTROCARDIÓGRAFO Y PRUEBA DE ESFUERZO ; 03 ; SIMULADOR MULTIPARAMETROS ; JH15101000018 ; BPM ; 80 ; 1 ; 79 ; 81'),
(N'parametros-desempeno',N'HOLTER, ELECTROCARDIÓGRAFO Y PRUEBA DE ESFUERZO ; 04 ; SIMULADOR MULTIPARAMETROS ; JH15101000018 ; BPM ; 100 ; 1 ; 99 ; 101'),
(N'parametros-desempeno',N'HOLTER, ELECTROCARDIÓGRAFO Y PRUEBA DE ESFUERZO ; 05 ; SIMULADOR MULTIPARAMETROS ; JH15101000018 ; BPM ; 120 ; 1 ; 119 ; 121'),
(N'parametros-desempeno',N'HOLTER, ELECTROCARDIÓGRAFO Y PRUEBA DE ESFUERZO ; 06 ; SIMULADOR MULTIPARAMETROS ; JH15101000018 ; BPM ; 140 ; 1 ; 139 ; 141'),
(N'parametros-desempeno',N'HOLTER, ELECTROCARDIÓGRAFO Y PRUEBA DE ESFUERZO ; 07 ; SIMULADOR MULTIPARAMETROS ; JH15101000018 ; BPM ; 160 ; 1 ; 159 ; 161'),
(N'parametros-desempeno',N'HOLTER, ELECTROCARDIÓGRAFO Y PRUEBA DE ESFUERZO ; 08 ; SIMULADOR MULTIPARAMETROS ; JH15101000018 ; BPM ; 180 ; 1 ; 179 ; 181'),
(N'parametros-desempeno',N'MAPA ; 01 ; SIMULADOR DE PRESION ; JS1511100003 ; MMHG ; 120/80/93 ; 3 ; 117/77/90 ; 123/83/96'),
(N'parametros-desempeno',N'MAPA ; 02 ; SIMULADOR DE PRESION ; JS1511100003 ; MMHG ; 150/100/116 ; 3 ; 147/97/113 ; 153/103/119'),
(N'parametros-desempeno',N'MAPA ; 03 ; SIMULADOR DE PRESION ; JS1511100003 ; MMHG ; 80/50/60 ; 3 ; 77/47/57 ; 83/53/63'),
(N'parametros-desempeno',N'MARCAPASOS ; 01 ; ANALIZADOR DE DESFIBRILACION ; 5002058 ; BPM VENT ; 200 ; 0.02 ; 196 ; 204'),
(N'parametros-desempeno',N'MARCAPASOS ; 02 ; ANALIZADOR DE DESFIBRILACION ; 5002058 ; BPM VENT ; 30 ; 0.02 ; 29.4 ; 30.6'),
(N'parametros-desempeno',N'MARCAPASOS ; 03 ; ANALIZADOR DE DESFIBRILACION ; 5002058 ; BPM VENT ; 80 ; 0.02 ; 78.4 ; 81.6'),
(N'parametros-desempeno',N'MARCAPASOS ; 04 ; ANALIZADOR DE DESFIBRILACION ; 5002058 ; BPM VENT ; 120 ; 0.02 ; 117.6 ; 122.4'),
(N'parametros-desempeno',N'MARCAPASOS ; 05 ; ANALIZADOR DE DESFIBRILACION ; 5002058 ; MA VENT ; 2 ; 0.1 ; 1.8 ; 2.2'),
(N'parametros-desempeno',N'MARCAPASOS ; 06 ; ANALIZADOR DE DESFIBRILACION ; 5002058 ; MA VENT ; 5 ; 0.1 ; 4.5 ; 5.5'),
(N'parametros-desempeno',N'MARCAPASOS ; 07 ; ANALIZADOR DE DESFIBRILACION ; 5002058 ; MA VENT ; 10 ; 0.1 ; 9 ; 11'),
(N'parametros-desempeno',N'MARCAPASOS ; 08 ; ANALIZADOR DE DESFIBRILACION ; 5002058 ; MA VENT ; 25 ; 0.1 ; 22.5 ; 27.5'),
(N'parametros-desempeno',N'MARCAPASOS ; 09 ; ANALIZADOR DE DESFIBRILACION ; 5002058 ; BPM AURI ; 200 ; 0.02 ; 196 ; 204'),
(N'parametros-desempeno',N'MARCAPASOS ; 10 ; ANALIZADOR DE DESFIBRILACION ; 5002058 ; BPM AURI ; 80 ; 0.02 ; 78.4 ; 81.6'),
(N'parametros-desempeno',N'MARCAPASOS ; 11 ; ANALIZADOR DE DESFIBRILACION ; 5002058 ; BPM AURI ; 120 ; 0.02 ; 117.6 ; 122.4'),
(N'parametros-desempeno',N'MONITOR MULTIPARÁMETROS ; 01 ; SIMULADOR MULTIPARAMETROS ; JH15101000018 ; BPM ; 80 ; 1 ; 79 ; 81'),
(N'parametros-desempeno',N'MONITOR MULTIPARÁMETROS ; 02 ; SIMULADOR MULTIPARAMETROS ; JH15101000018 ; BPM ; 40 ; 1 ; 39 ; 41'),
(N'parametros-desempeno',N'MONITOR MULTIPARÁMETROS ; 03 ; SIMULADOR MULTIPARAMETROS ; JH15101000018 ; BPM ; 120 ; 1 ; 119 ; 121'),
(N'parametros-desempeno',N'MONITOR MULTIPARÁMETROS ; 04 ; SIMULADOR MULTIPARAMETROS ; JH15101000018 ; RPM ; 15 ; 2 ; 13 ; 17'),
(N'parametros-desempeno',N'MONITOR MULTIPARÁMETROS ; 05 ; SIMULADOR MULTIPARAMETROS ; JH15101000018 ; RPM ; 20 ; 2 ; 18 ; 22'),
(N'parametros-desempeno',N'MONITOR MULTIPARÁMETROS ; 06 ; SIMULADOR MULTIPARAMETROS ; JH15101000018 ; RPM ; 30 ; 2 ; 28 ; 32'),
(N'parametros-desempeno',N'MONITOR MULTIPARÁMETROS ; 07 ; SIMULADOR DE PRESION ; JS1511100003 ; MMHG ; 120/80/93 ; 5 ; 115/75/88 ; 125/85/98'),
(N'parametros-desempeno',N'MONITOR MULTIPARÁMETROS ; 08 ; SIMULADOR DE PRESION ; JS1511100003 ; MMHG ; 150/100/116 ; 5 ; 145/95/111 ; 155/105/121'),
(N'parametros-desempeno',N'MONITOR MULTIPARÁMETROS ; 09 ; SIMULADOR DE PRESION ; JS1511100003 ; MMHG ; 60/30/40 ; 5 ; 55/25/35 ; 65/35/45'),
(N'parametros-desempeno',N'MONITOR MULTIPARÁMETROS ; 10 ; SIMULADOR SPO2 ; JV1509100093 ; SPO2 ; 100 ; 2 ; 98 ; 102'),
(N'parametros-desempeno',N'MONITOR MULTIPARÁMETROS ; 11 ; SIMULADOR SPO2 ; JV1509100093 ; SPO2 ; 80 ; 2 ; 78 ; 82'),
(N'parametros-desempeno',N'MONITOR MULTIPARÁMETROS ; 12 ; SIMULADOR SPO2 ; JV1509100093 ; SPO2 ; 70 ; 2 ; 68 ; 72'),
(N'parametros-desempeno',N'OXÍMETRO DE PULSO ; 01 ; SIMULADOR SPO2 ; JV1509100093 ; SPO2 ; 100 ; 0.02 ; 98 ; 102'),
(N'parametros-desempeno',N'OXÍMETRO DE PULSO ; 02 ; SIMULADOR SPO2 ; JV1509100093 ; SPO2 ; 90 ; 0.02 ; 88.2 ; 91.8'),
(N'parametros-desempeno',N'OXÍMETRO DE PULSO ; 03 ; SIMULADOR SPO2 ; JV1509100093 ; SPO2 ; 80 ; 0.02 ; 78.4 ; 81.6'),
(N'parametros-desempeno',N'OXÍMETRO DE PULSO ; 04 ; SIMULADOR SPO2 ; JV1509100093 ; SPO2 ; 70 ; 0.02 ; 68.6 ; 71.4'),
(N'parametros-desempeno',N'OXÍMETRO DE PULSO ; 05 ; SIMULADOR SPO2 ; JV1509100093 ; BPM ; 40 ; 2 ; 38 ; 42'),
(N'parametros-desempeno',N'OXÍMETRO DE PULSO ; 06 ; SIMULADOR SPO2 ; JV1509100093 ; BPM ; 60 ; 2 ; 58 ; 62'),
(N'parametros-desempeno',N'OXÍMETRO DE PULSO ; 07 ; SIMULADOR SPO2 ; JV1509100093 ; BPM ; 80 ; 2 ; 78 ; 82'),
(N'parametros-desempeno',N'OXÍMETRO DE PULSO ; 08 ; SIMULADOR SPO2 ; JV1509100093 ; BPM ; 100 ; 2 ; 98 ; 102'),
(N'parametros-desempeno',N'OXÍMETRO DE PULSO ; 09 ; SIMULADOR SPO2 ; JV1509100093 ; BPM ; 120 ; 2 ; 118 ; 122'),
(N'parametros-desempeno',N'OXÍMETRO DE PULSO ; 10 ; SIMULADOR SPO2 ; JV1509100093 ; BPM ; 140 ; 2 ; 138 ; 142'),
(N'parametros-desempeno',N'VENTILADOR AEOMED ; 01 ; SIMULADOR DE VENTILACION ; 5031212 ; FIO2 ; 100 ; 3 ; 97 ; 103'),
(N'parametros-desempeno',N'VENTILADOR AEOMED ; 02 ; SIMULADOR DE VENTILACION ; 5031212 ; FIO2 ; 70 ; 3 ; 67 ; 73'),
(N'parametros-desempeno',N'VENTILADOR AEOMED ; 03 ; SIMULADOR DE VENTILACION ; 5031212 ; FIO2 ; 40 ; 3 ; 37 ; 43'),
(N'parametros-desempeno',N'VENTILADOR AEOMED ; 04 ; SIMULADOR DE VENTILACION ; 5031212 ; PEEP ; 5 ; (+/-)10% ; 4.5 ; 5.5'),
(N'parametros-desempeno',N'VENTILADOR AEOMED ; 05 ; SIMULADOR DE VENTILACION ; 5031212 ; PEEP ; 10 ; (+/-)10% ; 9 ; 11'),
(N'parametros-desempeno',N'VENTILADOR AEOMED ; 06 ; SIMULADOR DE VENTILACION ; 5031212 ; PEEP ; 8 ; (+/-)10% ; 7.2 ; 8.8'),
(N'parametros-desempeno',N'VENTILADOR AEOMED ; 07 ; SIMULADOR DE VENTILACION ; 5031212 ; RPM ; 10 ; 1 ; 9 ; 11'),
(N'parametros-desempeno',N'VENTILADOR AEOMED ; 08 ; SIMULADOR DE VENTILACION ; 5031212 ; RPM ; 20 ; 1 ; 19 ; 21'),
(N'parametros-desempeno',N'VENTILADOR AEOMED ; 09 ; SIMULADOR DE VENTILACION ; 5031212 ; RPM ; 30 ; 1 ; 29 ; 31'),
(N'parametros-desempeno',N'VENTILADOR AEOMED ; 10 ; SIMULADOR DE VENTILACION ; 5031212 ; TINSP ; 0.5 ; 0.05 ; 0.45 ; 0.55'),
(N'parametros-desempeno',N'VENTILADOR AEOMED ; 11 ; SIMULADOR DE VENTILACION ; 5031212 ; TINSP ; 0.7 ; 0.05 ; 0.65 ; 0.75'),
(N'parametros-desempeno',N'VENTILADOR AEOMED ; 12 ; SIMULADOR DE VENTILACION ; 5031212 ; TINSP ; 1 ; 0.05 ; 0.95 ; 1.05'),
(N'parametros-desempeno',N'VENTILADOR AEOMED ; 13 ; SIMULADOR DE VENTILACION ; 5031212 ; VTI ; 400 ; (+/-)15% ; 340 ; 460'),
(N'parametros-desempeno',N'VENTILADOR AEOMED ; 14 ; SIMULADOR DE VENTILACION ; 5031212 ; VTI ; 500 ; (+/-)15% ; 425 ; 575'),
(N'parametros-desempeno',N'VENTILADOR AEOMED ; 15 ; SIMULADOR DE VENTILACION ; 5031212 ; VTI ; 350 ; (+/-)15% ; 297.5 ; 402.5'),
(N'parametros-desempeno',N'VENTILADOR AEOMED ; 16 ; SIMULADOR DE VENTILACION ; 5031212 ; VTE ; 400 ; (+/-)15% ; 340 ; 460'),
(N'parametros-desempeno',N'VENTILADOR AEOMED ; 17 ; SIMULADOR DE VENTILACION ; 5031212 ; VTE ; 500 ; (+/-)15% ; 425 ; 575'),
(N'parametros-desempeno',N'VENTILADOR AEOMED ; 18 ; SIMULADOR DE VENTILACION ; 5031212 ; VTE ; 350 ; (+/-)15% ; 297.5 ; 402.5'),
(N'parametros-desempeno',N'VENTILADOR AEOMED ; 19 ; SIMULADOR DE VENTILACION ; 5031212 ; PIP ; 15 ; (+/-)4% ; 14.4 ; 15.6'),
(N'parametros-desempeno',N'VENTILADOR AEOMED ; 20 ; SIMULADOR DE VENTILACION ; 5031212 ; PIP ; 20 ; (+/-)4% ; 19.2 ; 20.8'),
(N'parametros-desempeno',N'VENTILADOR AEOMED ; 21 ; SIMULADOR DE VENTILACION ; 5031212 ; PIP ; 30 ; (+/-)4% ; 28.8 ; 31.2'),
(N'parametros-desempeno',N'MÁQUINA DE ANESTESIA MINDRAY ; 01 ; SIMULADOR DE VENTILACION ; 5031212 ; VT ; 500 ; (+/-)10% ; 450 ; 550'),
(N'parametros-desempeno',N'MÁQUINA DE ANESTESIA MINDRAY ; 02 ; SIMULADOR DE VENTILACION ; 5031212 ; VT ; 400 ; (+/-)10% ; 360 ; 440'),
(N'parametros-desempeno',N'MÁQUINA DE ANESTESIA MINDRAY ; 03 ; SIMULADOR DE VENTILACION ; 5031212 ; VT ; 100 ; (+/-)10% ; 90 ; 110'),
(N'parametros-desempeno',N'MÁQUINA DE ANESTESIA MINDRAY ; 04 ; SIMULADOR DE VENTILACION ; 5031212 ; PLIMITE ; 30 ; (+/-)10% ; 27 ; 33'),
(N'parametros-desempeno',N'MÁQUINA DE ANESTESIA MINDRAY ; 05 ; SIMULADOR DE VENTILACION ; 5031212 ; PLIMITE ; 20 ; (+/-)10% ; 18 ; 22'),
(N'parametros-desempeno',N'MÁQUINA DE ANESTESIA MINDRAY ; 06 ; SIMULADOR DE VENTILACION ; 5031212 ; PLIMITE ; 40 ; (+/-)10% ; 36 ; 44'),
(N'parametros-desempeno',N'MÁQUINA DE ANESTESIA MINDRAY ; 07 ; SIMULADOR DE VENTILACION ; 5031212 ; PEEP ; 5 ; (+/-)10% ; 4.5 ; 5.5'),
(N'parametros-desempeno',N'MÁQUINA DE ANESTESIA MINDRAY ; 08 ; SIMULADOR DE VENTILACION ; 5031212 ; PEEP ; 10 ; (+/-)10% ; 9 ; 11'),
(N'parametros-desempeno',N'MÁQUINA DE ANESTESIA MINDRAY ; 09 ; SIMULADOR DE VENTILACION ; 5031212 ; PEEP ; 8 ; (+/-)10% ; 7.2 ; 8.8'),
(N'parametros-desempeno',N'MÁQUINA DE ANESTESIA MINDRAY ; 10 ; SIMULADOR DE VENTILACION ; 5031212 ; RPM ; 10 ; (+/-)5% ; 9.5 ; 10.5'),
(N'parametros-desempeno',N'MÁQUINA DE ANESTESIA MINDRAY ; 11 ; SIMULADOR DE VENTILACION ; 5031212 ; RPM ; 20 ; (+/-)5% ; 19 ; 21'),
(N'parametros-desempeno',N'MÁQUINA DE ANESTESIA MINDRAY ; 12 ; SIMULADOR DE VENTILACION ; 5031212 ; RPM ; 30 ; (+/-)5% ; 28.5 ; 31.5'),
(N'parametros-desempeno',N'MÁQUINA DE ANESTESIA MINDRAY ; 13 ; SIMULADOR DE VENTILACION ; 5031212 ; FIO2 ; 100 ; 0.05 ; 99.95 ; 100.05'),
(N'parametros-desempeno',N'MÁQUINA DE ANESTESIA MINDRAY ; 14 ; SIMULADOR DE VENTILACION ; 5031212 ; PMESETA ; 23.8 ; (+/-)3% ; 23.086 ; 24.514'),
(N'parametros-desempeno',N'MÁQUINA DE ANESTESIA MINDRAY ; 15 ; SIMULADOR DE VENTILACION ; 5031212 ; PMESETA ; 25.8 ; (+/-)3% ; 25.026 ; 26.574'),
(N'parametros-desempeno',N'MÁQUINA DE ANESTESIA MINDRAY ; 16 ; SIMULADOR DE VENTILACION ; 5031212 ; PMESETA ; 29.6 ; (+/-)3% ; 28.712 ; 30.488'),
(N'parametros-desempeno',N'VENTILADOR NEWPORT ; 01 ; SIMULADOR DE VENTILACION ; 5031212 ; FIO2 ; 100 ; 3 ; 97 ; 103'),
(N'parametros-desempeno',N'VENTILADOR NEWPORT ; 02 ; SIMULADOR DE VENTILACION ; 5031212 ; FIO2 ; 70 ; 3 ; 67 ; 73'),
(N'parametros-desempeno',N'VENTILADOR NEWPORT ; 03 ; SIMULADOR DE VENTILACION ; 5031212 ; FIO2 ; 40 ; 3 ; 37 ; 43'),
(N'parametros-desempeno',N'VENTILADOR NEWPORT ; 04 ; SIMULADOR DE VENTILACION ; 5031212 ; PEEP ; 5 ; (+/-)10% ; 4.5 ; 5.5'),
(N'parametros-desempeno',N'VENTILADOR NEWPORT ; 05 ; SIMULADOR DE VENTILACION ; 5031212 ; PEEP ; 10 ; (+/-)10% ; 9 ; 11'),
(N'parametros-desempeno',N'VENTILADOR NEWPORT ; 06 ; SIMULADOR DE VENTILACION ; 5031212 ; PEEP ; 8 ; (+/-)10% ; 7.2 ; 8.8'),
(N'parametros-desempeno',N'VENTILADOR NEWPORT ; 07 ; SIMULADOR DE VENTILACION ; 5031212 ; RPM ; 10 ; 1 ; 9 ; 11'),
(N'parametros-desempeno',N'VENTILADOR NEWPORT ; 08 ; SIMULADOR DE VENTILACION ; 5031212 ; RPM ; 20 ; 1 ; 19 ; 21'),
(N'parametros-desempeno',N'VENTILADOR NEWPORT ; 09 ; SIMULADOR DE VENTILACION ; 5031212 ; RPM ; 30 ; 1 ; 29 ; 31'),
(N'parametros-desempeno',N'VENTILADOR NEWPORT ; 10 ; SIMULADOR DE VENTILACION ; 5031212 ; TINSP ; 0.5 ; 0.05 ; 0.45 ; 0.55'),
(N'parametros-desempeno',N'VENTILADOR NEWPORT ; 11 ; SIMULADOR DE VENTILACION ; 5031212 ; TINSP ; 0.7 ; 0.05 ; 0.65 ; 0.75'),
(N'parametros-desempeno',N'VENTILADOR NEWPORT ; 12 ; SIMULADOR DE VENTILACION ; 5031212 ; TINSP ; 1 ; 0.05 ; 0.95 ; 1.05'),
(N'parametros-desempeno',N'VENTILADOR NEWPORT ; 13 ; SIMULADOR DE VENTILACION ; 5031212 ; VTI ; 400 ; (+/-)10% ; 360 ; 440'),
(N'parametros-desempeno',N'VENTILADOR NEWPORT ; 14 ; SIMULADOR DE VENTILACION ; 5031212 ; VTI ; 500 ; (+/-)10% ; 450 ; 550'),
(N'parametros-desempeno',N'VENTILADOR NEWPORT ; 15 ; SIMULADOR DE VENTILACION ; 5031212 ; VTI ; 350 ; (+/-)10% ; 315 ; 385'),
(N'parametros-desempeno',N'VENTILADOR NEWPORT ; 16 ; SIMULADOR DE VENTILACION ; 5031212 ; VTE ; 400 ; (+/-)10% ; 360 ; 440'),
(N'parametros-desempeno',N'VENTILADOR NEWPORT ; 17 ; SIMULADOR DE VENTILACION ; 5031212 ; VTE ; 500 ; (+/-)10% ; 450 ; 550'),
(N'parametros-desempeno',N'VENTILADOR NEWPORT ; 18 ; SIMULADOR DE VENTILACION ; 5031212 ; VTE ; 350 ; (+/-)10% ; 315 ; 385'))v(Lista,Valor)
WHERE v.Lista IN(SELECT Codigo FROM @Nuevas) AND NOT EXISTS(SELECT 1 FROM dbo.AfFormatoOpcion o WHERE o.Lista=v.Lista AND o.Valor=v.Valor);
GO
-- Órdenes de compra GC-FOR-06: los valores del formato se cargan una sola vez, al crear su lista.
IF NOT EXISTS(SELECT 1 FROM dbo.AfFormatoOpcion WHERE Lista=N'centros-orden')
INSERT dbo.AfFormatoOpcion(Lista,Valor,Fecha) SELECT v.Lista,v.Valor,SYSDATETIMEOFFSET() AT TIME ZONE N'SA Pacific Standard Time' FROM(VALUES
(N'centros-orden',N'UCI'),(N'centros-orden',N'INTER'),(N'centros-orden',N'HOSP'),(N'centros-orden',N'CX'),(N'centros-orden',N'C EXTE'),(N'centros-orden',N'ADMO'),(N'centros-orden',N'FARM'),(N'centros-orden',N'LAB'),(N'centros-orden',N'IMAG'),(N'centros-orden',N'ARCH'),
(N'fletes',N'POR VENDEDOR'),(N'asegurado',N'POR VENDEDOR'))v(Lista,Valor) WHERE NOT EXISTS(SELECT 1 FROM dbo.AfFormatoOpcion o WHERE o.Lista=v.Lista AND o.Valor=v.Valor);
GO
-- Entrada propia en el menú de cada área. Los permisos se copian de Formatos de Sistemas, de Contratos y proveedores y de Planes y órdenes, y luego se administran en Roles y permisos.
DECLARE @N TABLE(Codigo nvarchar(80),Padre nvarchar(80),Origen nvarchar(80),Accion nvarchar(80));
INSERT @N VALUES(N'af.sistemas.compras',N'af.sistemas',N'af.sistemas.formatos',N'ComprasSistemas'),(N'af.mantenimiento.compras',N'af.mantenimiento',N'af.mantenimiento.contratos',N'ComprasMantenimiento'),(N'af.biomedica.compras',N'af.biomedica',N'af.biomedica.contratos',N'ComprasBiomedica'),(N'af.biomedica.formatos',N'af.biomedica',N'af.biomedica.mantenimientos',N'Biomedica');
DECLARE @Creados TABLE(Id int,Codigo nvarchar(80));
INSERT dbo.NavModulos(Codigo,Nombre,Descripcion,Icono,PadreId,Orden,Activo,Visible,Implementado,Area,Controlador,Accion) OUTPUT inserted.Id,inserted.Codigo INTO @Creados
SELECT n.Codigo,CASE WHEN n.Accion=N'Biomedica' THEN N'Formatos de Biomédica' ELSE N'Órdenes de compra' END,CASE WHEN n.Accion=N'Biomedica' THEN N'Formatos GBIO del área: diligenciar, imprimir y conservar.' ELSE N'Órdenes de compra o de servicios GC-FOR-06 del área.' END,N'file-text',p.Id,CASE WHEN n.Accion=N'Biomedica' THEN 72 ELSE 73 END,1,1,1,N'TalentoHumano',N'Formatos',n.Accion FROM @N n JOIN dbo.NavModulos p ON p.Codigo=n.Padre WHERE NOT EXISTS(SELECT 1 FROM dbo.NavModulos m WHERE m.Codigo=n.Codigo);
INSERT dbo.NavPermisos(RolId,ModuloId,Consultar,Crear,Editar,Eliminar,Aprobar,Anular,Exportar,Imprimir)
SELECT p.RolId,c.Id,p.Consultar,p.Crear,p.Editar,p.Eliminar,p.Aprobar,p.Anular,p.Exportar,p.Imprimir FROM @Creados c JOIN @N n ON n.Codigo=c.Codigo JOIN dbo.NavModulos o ON o.Codigo=n.Origen JOIN dbo.NavPermisos p ON p.ModuloId=o.Id;
GO
-- Un formato solo responde por su propio módulo.
CREATE OR ALTER PROCEDURE dbo.usp_Af_FormatoAcceso @UsuarioId int,@Modulo nvarchar(80),@Accion nvarchar(20) AS
BEGIN
 SET NOCOUNT ON;
 IF ISNULL(@Modulo,N'') NOT IN(N'af.sistemas.formatos',N'af.sistemas.compras',N'af.mantenimiento.compras',N'af.biomedica.compras',N'af.biomedica.formatos',N'cal.formatos') THROW 51701,N'Tu perfil no tiene autorización para esta operación.',1;
 EXEC dbo.usp_Sigav_Acceso @UsuarioId,@Modulo,@Accion;
END;
GO
-- Todo lo que se elige al diligenciar: listas, personas, equipos y proveedores. Exige poder crear o editar formatos.
CREATE OR ALTER PROCEDURE dbo.usp_Af_FormatoDatos @UsuarioId int,@Accion nvarchar(20)=N'Crear',@Modulo nvarchar(80)=N'af.sistemas.formatos' AS
BEGIN
 SET NOCOUNT ON;
 BEGIN TRY
  IF @Accion NOT IN(N'Crear',N'Editar') SET @Accion=N'Crear';
  EXEC dbo.usp_Af_FormatoAcceso @UsuarioId,@Modulo,@Accion;
  DECLARE @Esp nvarchar(30)=CASE WHEN @Modulo LIKE N'af.mantenimiento.%' THEN N'Mantenimiento' WHEN @Modulo LIKE N'af.biomedica.%' THEN N'Biomedica' WHEN @Modulo LIKE N'cal.%' THEN N'' ELSE N'Sistemas' END;
  SELECT Lista,Valor,MAX(Texto) Texto,MAX(Editable) Editable FROM(
   SELECT N'tipo-id' Lista,codigo Valor,codigo+N' · '+nombre Texto,0 Editable FROM dbo.TiposIdentificacion WHERE estado=1
   UNION ALL SELECT N'cargos',Nombre,Nombre,0 FROM dbo.ThCargo WHERE Activo=1
   UNION ALL SELECT N'areas',UPPER(Nombre),UPPER(Nombre),0 FROM dbo.AfUbicacion WHERE Activa=1 AND (@Esp=N'' OR Especialidad=@Esp)
   UNION ALL SELECT N'areas',UPPER(Nombre),UPPER(Nombre),0 FROM dbo.Dependencias WHERE Activa=1
   UNION ALL SELECT N'camaras',UPPER(Nombre),UPPER(Nombre),0 FROM dbo.AfUbicacion WHERE Activa=1 AND Especialidad=@Esp
   UNION ALL SELECT N'marcas',UPPER(LTRIM(RTRIM(Marca))),UPPER(LTRIM(RTRIM(Marca))),0 FROM dbo.AfEquipo WHERE Activo=1 AND Especialidad=@Esp AND LTRIM(RTRIM(Marca))<>N''
   UNION ALL SELECT N'sistemas-operativos',UPPER(LTRIM(RTRIM(SistemaOperativo))),UPPER(LTRIM(RTRIM(SistemaOperativo))),0 FROM dbo.AfEquipo WHERE Activo=1 AND Especialidad=@Esp AND LTRIM(RTRIM(SistemaOperativo))<>N''
   UNION ALL SELECT N'procesadores',UPPER(LTRIM(RTRIM(Procesador))),UPPER(LTRIM(RTRIM(Procesador))),0 FROM dbo.AfEquipo WHERE Activo=1 AND Especialidad=@Esp AND LTRIM(RTRIM(Procesador))<>N''
   UNION ALL SELECT N'modelos',UPPER(LTRIM(RTRIM(Modelo))),UPPER(LTRIM(RTRIM(Modelo))),0 FROM dbo.AfEquipo WHERE Activo=1 AND Especialidad=@Esp AND LTRIM(RTRIM(Modelo))<>N''
   UNION ALL SELECT o.Lista,o.Valor,o.Valor,1 FROM dbo.AfFormatoOpcion o JOIN dbo.AfFormatoLista l ON l.Codigo=o.Lista WHERE o.Activa=1 AND (l.Area IS NULL OR l.Area=@Esp))x
  GROUP BY Lista,Valor ORDER BY Lista,Valor;
  SELECT e.Id,LTRIM(RTRIM(e.Nombres+N' '+e.Apellidos)) Nombre,t.codigo TipoId,e.NumeroIdentificacion Numero,c.Nombre Cargo,UPPER(d.Nombre) Area,e.Telefono,e.Email,e.Direccion,CAST(CASE WHEN e.UsuarioId=@UsuarioId THEN 1 ELSE 0 END AS bit) Yo
  FROM dbo.ThEmpleado e JOIN dbo.TiposIdentificacion t ON t.idTipoIdentificacion=e.TipoIdentificacionId LEFT JOIN dbo.ThCargo c ON c.Id=e.CargoId LEFT JOIN dbo.Dependencias d ON d.Id=e.DependenciaId WHERE e.Activo=1 ORDER BY 2;
  SELECT e.Id,e.Codigo,e.Nombre,c.Nombre Tipo,UPPER(e.Marca) Marca,e.Modelo,e.Serie,e.Ip,e.Mac,e.SistemaOperativo,e.Procesador,NULLIF(e.RamGb,0) Ram,NULLIF(e.AlmacenamientoGb,0) Disco,e.TipoAlmacenamiento TipoDisco,UPPER(u.Nombre) Area,
   COALESCE(LTRIM(RTRIM(r.Nombres+N' '+r.Apellidos)),e.ResponsableGenerico) Responsable,rc.Nombre ResponsableCargo,e.MonitorMarca,e.MonitorSerie,e.FechaCompra,e.VidaUtilMeses,UPPER(e.Condicion) Condicion,e.LicenciaWindows,e.AntivirusInstalado,
   e.RegistroSanitario,e.FuenteEnergia,e.Potencia,CONVERT(char(10),e.FechaCompra,23) FechaCompraIso,CONVERT(char(10),e.GarantiaHasta,23) GarantiaIso,CONVERT(char(10),e.PuestaServicio,23) PuestaServicioIso,FORMAT(NULLIF(e.Costo,0),N'0.##',N'en-US') Costo,NULLIF(e.VidaUtilMeses,0)/12 VidaUtilAnios,p.Nombre Proveedor
  FROM dbo.AfEquipo e JOIN dbo.AfCategoria c ON c.Id=e.CategoriaId JOIN dbo.AfUbicacion u ON u.Id=e.UbicacionId LEFT JOIN dbo.ThEmpleado r ON r.Id=e.ResponsableId LEFT JOIN dbo.ThCargo rc ON rc.Id=r.CargoId LEFT JOIN dbo.AfProveedor p ON p.Id=e.ProveedorId
  WHERE e.Activo=1 AND e.Estado<>N'Baja' AND e.Especialidad=@Esp ORDER BY e.Codigo;
  -- En algunos proveedores el contacto registrado es solo un teléfono: no es el nombre de una persona.
  SELECT Id,Nombre,Nit,CASE WHEN Contacto LIKE N'%[^0-9 +()-]%' THEN Contacto END AS Contacto,Telefono FROM dbo.AfProveedor WHERE Activo=1 AND (@Esp=N'' OR Especialidad=@Esp) ORDER BY Nombre;
 END TRY
 BEGIN CATCH
  DECLARE @EN int=ERROR_NUMBER(),@EL int=ERROR_LINE(),@EM nvarchar(2000)=ERROR_MESSAGE(),@EP nvarchar(128)=ERROR_PROCEDURE();
  EXEC dbo.usp_Sigav_ProcesoError @UsuarioId,@EP,N'formatos:datos',@EN,@EL,@EM;THROW;
 END CATCH;
END;
GO
-- Quien genera el formato firma con su nombre de usuario y su rol en el sistema.
CREATE OR ALTER PROCEDURE dbo.usp_Af_FormatoFirmante @UsuarioId int,@Modulo nvarchar(80)=N'af.sistemas.formatos' AS
BEGIN
 SET NOCOUNT ON;
 BEGIN TRY
  EXEC dbo.usp_Af_FormatoAcceso @UsuarioId,@Modulo,N'Consultar';
  SELECT COALESCE(NULLIF(LTRIM(RTRIM(u.nombre)),N''),u.usuario) Nombre,UPPER(r.nombre) Rol,(SELECT TOP(1) e.Telefono FROM dbo.ThEmpleado e WHERE e.UsuarioId=u.idCliente AND e.Activo=1 ORDER BY e.Id DESC) Telefono,(SELECT TOP(1) e.NumeroIdentificacion FROM dbo.ThEmpleado e WHERE e.UsuarioId=u.idCliente AND e.Activo=1 ORDER BY e.Id DESC) Documento
  FROM dbo.Usuarios u JOIN dbo.Roles r ON r.idRol=u.idRol WHERE u.idCliente=@UsuarioId AND u.estado=1;
 END TRY
 BEGIN CATCH
  DECLARE @EN int=ERROR_NUMBER(),@EL int=ERROR_LINE(),@EM nvarchar(2000)=ERROR_MESSAGE(),@EP nvarchar(128)=ERROR_PROCEDURE();
  EXEC dbo.usp_Sigav_ProcesoError @UsuarioId,@EP,N'formatos:firmante',@EN,@EL,@EM;THROW;
 END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Af_FormatoOpciones @UsuarioId int,@Lista nvarchar(30)=NULL,@Modulo nvarchar(80)=N'af.sistemas.formatos' AS
BEGIN
 SET NOCOUNT ON;
 EXEC dbo.usp_Af_FormatoAcceso @UsuarioId,@Modulo,N'Consultar';
 SELECT l.Codigo,l.Nombre,(SELECT COUNT(*) FROM dbo.AfFormatoOpcion o WHERE o.Lista=l.Codigo AND o.Activa=1) Activas FROM dbo.AfFormatoLista l WHERE l.Area IS NULL OR l.Area=CASE WHEN @Modulo LIKE N'af.biomedica.%' THEN N'Biomedica' WHEN @Modulo LIKE N'af.sistemas.%' THEN N'Sistemas' ELSE N'' END ORDER BY l.Orden;
 SELECT Id,Valor,Activa,Version FROM dbo.AfFormatoOpcion WHERE Lista=@Lista ORDER BY Activa DESC,Valor;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_Af_FormatoOpcionGuardar @UsuarioId int,@Id int,@Lista nvarchar(30),@Valor nvarchar(200),@Activa bit=1,@Version binary(8)=NULL,@Ip nvarchar(64)=NULL,@Modulo nvarchar(80)=N'af.sistemas.formatos' AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 DECLARE @Ref nvarchar(200)=CONCAT(N'formatos:',@Lista,N':',@Id),@Op nvarchar(30)=N'Modified',@Ahora datetimeoffset(0)=SYSDATETIMEOFFSET() AT TIME ZONE N'SA Pacific Standard Time';
 BEGIN TRY
  EXEC dbo.usp_Af_FormatoAcceso @UsuarioId,@Modulo,N'Editar';
  IF @Modulo LIKE N'%.compras' AND ISNULL(@Lista,N'') NOT IN(N'ciudades',N'pagos',N'fletes',N'asegurado',N'centros-orden') THROW 51703,N'Selecciona una lista válida.',1;
  SET @Valor=LTRIM(RTRIM(REPLACE(REPLACE(REPLACE(@Valor,NCHAR(13),N' '),NCHAR(10),N' '),N'|',N'/')));
  IF ISNULL(@Valor,N'')=N'' THROW 51703,N'Escribe la opción.',1;
  IF NOT EXISTS(SELECT 1 FROM dbo.AfFormatoLista WHERE Codigo=@Lista AND (Area IS NULL OR Area=CASE WHEN @Modulo LIKE N'af.biomedica.%' THEN N'Biomedica' WHEN @Modulo LIKE N'af.sistemas.%' THEN N'Sistemas' ELSE N'' END)) THROW 51703,N'Selecciona una lista válida.',1;
  BEGIN TRAN;
  IF @Id=0
  BEGIN
   -- Si ya existía y estaba desactivada, se vuelve a activar en lugar de duplicarla.
   SELECT @Id=Id FROM dbo.AfFormatoOpcion WITH(UPDLOCK,HOLDLOCK) WHERE Lista=@Lista AND Valor=@Valor;
   IF @Id=0 BEGIN INSERT dbo.AfFormatoOpcion(Lista,Valor,Activa,UsuarioId,Fecha) VALUES(@Lista,@Valor,1,@UsuarioId,@Ahora);SELECT @Id=CONVERT(int,SCOPE_IDENTITY()),@Op=N'Added';END
   ELSE UPDATE dbo.AfFormatoOpcion SET Activa=1,UsuarioId=@UsuarioId,Fecha=@Ahora WHERE Id=@Id;
  END
  ELSE
  BEGIN
   DECLARE @Actual binary(8);SELECT @Actual=Version FROM dbo.AfFormatoOpcion WITH(UPDLOCK,HOLDLOCK) WHERE Id=@Id AND Lista=@Lista;
   IF @Actual IS NULL THROW 51703,N'Opción no encontrada.',1;
   IF @Version IS NULL OR @Version<>@Actual THROW 51704,N'La opción cambió en otra sesión. Recarga la página.',1;
   IF EXISTS(SELECT 1 FROM dbo.AfFormatoOpcion WHERE Lista=@Lista AND Valor=@Valor AND Id<>@Id) THROW 51703,N'Esa opción ya está en la lista.',1;
   UPDATE dbo.AfFormatoOpcion SET Valor=@Valor,Activa=@Activa,UsuarioId=@UsuarioId,Fecha=@Ahora WHERE Id=@Id;
  END;
  DECLARE @R nvarchar(100)=CONCAT(N'lista:',@Lista,N':',@Id),@J nvarchar(max)=(SELECT Valor,Activa FROM dbo.AfFormatoOpcion WHERE Id=@Id FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
  EXEC dbo.usp_Sigav_Auditar @UsuarioId,N'AfFormatoOpcion',@Op,@R,@J,@Ip;
  COMMIT;SELECT Id,Valor FROM dbo.AfFormatoOpcion WHERE Id=@Id;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK;
  DECLARE @EN int=ERROR_NUMBER(),@EL int=ERROR_LINE(),@EM nvarchar(2000)=ERROR_MESSAGE(),@EP nvarchar(128)=ERROR_PROCEDURE();
  EXEC dbo.usp_Sigav_ProcesoError @UsuarioId,@EP,@Ref,@EN,@EL,@EM;THROW;
 END CATCH;
END;
GO
