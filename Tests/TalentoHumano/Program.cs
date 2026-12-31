using Microsoft.Extensions.Hosting;
if(args.Contains("--formatos")){var root=args.FirstOrDefault(a=>!a.StartsWith("--"))??".";FormatosTh.Validar(root);await FormatosWeb.Validar(root);return;}
if(args.Contains("--hojas")){await FormatosHojas.Validar(args.FirstOrDefault(a=>!a.StartsWith("--"))??".",args.Contains("--servir"),int.TryParse(args.FirstOrDefault(a=>a.StartsWith("--parte="))?[8..],out var parte)?parte:0);return;}
if(args.Contains("--documentacion")){await DocumentacionManualTh.Validar();return;}
if(args.Contains("--integral-catalogo")){IntegralCatalogoTh.Validar();return;}
await using var prueba=await EscenarioTh.Crear(args);
await using var permiso=await ParametroEliminacion.Permitir(prueba.Conexion);prueba.Permiso=permiso;
if(args.Contains("--turnos")){await prueba.Turnos();if(args.Contains("--servir"))await prueba.App.WaitForShutdownAsync();return;}
if(args.Contains("--lectura-turnos")){await prueba.LecturaTurnos();return;}
if(args.Contains("--salarios")){await prueba.Salarios();return;}
if(args.Contains("--nomina")){await prueba.Nomina();return;}
if(args.Contains("--agilidad")){await prueba.Agilidad();return;}
if(args.Contains("--documentacion-web")){await prueba.DocumentacionWeb();return;}
if(args.Contains("--integral")){await prueba.Integral();if(args.Contains("--servir"))await prueba.App.WaitForShutdownAsync();return;}
if(args.Contains("--servir")){Console.WriteLine("Pruebas visuales TH: http://127.0.0.1:5196");await prueba.App.WaitForShutdownAsync();return;}
if(args.Contains("--administracion")){await prueba.Administracion();Console.WriteLine("RESULTADO: administración de Talento Humano aprobada.");return;}
await prueba.Basicos();await prueba.GestionLaboral();await prueba.Firmas();await prueba.ColaboradoresMasivos();await prueba.Excel();await prueba.Desarrollo();
Console.WriteLine("RESULTADO: Talento Humano, privacidad, Excel, alertas y cabeceras aprobados.");
