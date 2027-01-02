using System.Data;
using System.Globalization;
using System.Numerics;
using System.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Text;
using System.Xml;
using Microsoft.AspNetCore.DataProtection;
using Sigav.Areas.Nomina.Models;

namespace Sigav.Services.Nomina;

/// <summary>Firma los XML del mes. Las reglas y el registro viven en NominaElectronica.sql; aquí solo se cifran claves y se calcula la firma. No transmite.</summary>
public class FirmaNominaService(NominaSp sql,IDataProtectionProvider proteccion)
{
    private readonly IDataProtector protector=proteccion.CreateProtector("SigavCCV.NominaElectronica.Firma.v1");
    public async Task Configurar(FirmaComprobantes x)
    {
        byte[]? protegido=null;string? titular=null;DateTimeOffset? vence=null;
        if(x.Archivo is {Length:>0} archivo)
        {
            if(archivo.Length>500_000)throw new ReglaNominaException("El certificado no puede superar 500 KB.");
            using var ms=new MemoryStream();await archivo.CopyToAsync(ms);
            try
            {
                using var cert=X509CertificateLoader.LoadPkcs12(ms.ToArray(),x.Clave,X509KeyStorageFlags.EphemeralKeySet|X509KeyStorageFlags.Exportable);
                using var rsa=cert.GetRSAPrivateKey()??throw new ReglaNominaException("El certificado no incluye una clave privada RSA.");
                titular=cert.GetNameInfo(X509NameType.SimpleName,false);if(titular.Length>300)titular=titular[..300];vence=cert.NotAfter;protegido=protector.Protect(cert.Export(X509ContentType.Pkcs12));
            }
            catch(CryptographicException){throw new ReglaNominaException("No se pudo abrir el certificado. Revisa el archivo y su clave.");}
        }
        await sql.Ejecutar("usp_Nm_GuardarFirmaElectronica",NominaSp.P("@EmpresaId",SqlDbType.Int,x.EmpresaId),NominaSp.P("@SoftwareId",SqlDbType.NVarChar,x.SoftwareId?.Trim(),36),NominaSp.P("@Pin",SqlDbType.NVarChar,string.IsNullOrWhiteSpace(x.Pin)?null:protector.Protect(x.Pin.Trim()),-1),NominaSp.P("@Certificado",SqlDbType.VarBinary,protegido,-1),NominaSp.P("@Titular",SqlDbType.NVarChar,titular,300),NominaSp.P("@Vence",SqlDbType.DateTimeOffset,vence));
    }
    public async Task<int> FirmarMes(int empresaId,DateOnly mes)
    {
        var fecha=mes.ToDateTime(TimeOnly.MinValue);
        var datos=(await sql.Ejecutar("usp_Nm_IniciarFirmaElectronica",NominaSp.P("@EmpresaId",SqlDbType.Int,empresaId),NominaSp.P("@Mes",SqlDbType.Date,fecha))).Tables[0].Rows[0];
        string pin;X509Certificate2 cert;
        try{pin=protector.Unprotect((string)datos["Pin"]);cert=X509CertificateLoader.LoadPkcs12(protector.Unprotect((byte[])datos["Certificado"]),null,X509KeyStorageFlags.EphemeralKeySet);}
        catch(CryptographicException){throw new ReglaNominaException("No se pudieron leer el PIN y el certificado. Guárdalos nuevamente en la configuración de comprobantes.");}
        using(cert)
        {
            var filas=(await sql.Ejecutar("usp_Nm_PrepararNominaElectronica",NominaSp.P("@EmpresaId",SqlDbType.Int,empresaId),NominaSp.P("@Mes",SqlDbType.Date,fecha))).Tables[0].Rows.Cast<DataRow>().Where(r=>(string)r["Estado"] is "Pendiente" or "Rechazado"&&r["XmlFirmado"] is not string).ToList();
            foreach(var r in filas)
            {
                var (xml,cune)=XmlNominaDian.Firmar((string)r["Xml"],(string)datos["SoftwareId"],pin,cert,DateTimeOffset.UtcNow);
                await sql.Ejecutar("usp_Nm_GuardarXmlFirmado",NominaSp.P("@Id",SqlDbType.Int,r["Id"]),NominaSp.P("@Version",SqlDbType.Binary,r["Version"],8),NominaSp.P("@Cune",SqlDbType.NVarChar,cune,96),NominaSp.P("@Xml",SqlDbType.NVarChar,xml,-1));
            }
            return filas.Count;
        }
    }
}

/// <summary>Convierte el XML pendiente en el documento que recibe la DIAN: CUNE, código QR y firma XAdES-EPES.</summary>
public static class XmlNominaDian
{
    private const string Dian="dian:gov:co:facturaelectronica:NominaIndividual",Ds="http://www.w3.org/2000/09/xmldsig#",Xades="http://uri.etsi.org/01903/v1.3.2#",Ext="urn:oasis:names:specification:ubl:schema:xsd:CommonExtensionComponents-2",Sha256="http://www.w3.org/2001/04/xmlenc#sha256";
    private const string Raiz="<NominaIndividual xmlns=\""+Dian+"\" xmlns:ds=\""+Ds+"\" xmlns:ext=\""+Ext+"\" xmlns:xades=\""+Xades+"\" xmlns:xades141=\"http://uri.etsi.org/01903/v1.4.1#\" xmlns:xs=\"http://www.w3.org/2001/XMLSchema-instance\" xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" SchemaLocation=\"\" xsi:schemaLocation=\""+Dian+" NominaIndividualElectronicaXSD.xsd\"><ext:UBLExtensions><ext:UBLExtension><ext:ExtensionContent><CustomTagGeneral/></ext:ExtensionContent></ext:UBLExtension><ext:UBLExtension><ext:ExtensionContent></ext:ExtensionContent></ext:UBLExtension></ext:UBLExtensions>";
    public static string Sha384(string texto)=>Convert.ToHexStringLower(SHA384.HashData(Encoding.UTF8.GetBytes(texto)));
    public static (string Xml,string Cune) Firmar(string pendiente,string softwareId,string pin,X509Certificate2 cert,DateTimeOffset ahora)
    {
        if(!pendiente.StartsWith("<NominaIndividual>",StringComparison.Ordinal))throw new ReglaNominaException("El XML pendiente no tiene el formato esperado. Vuelve a generarlo.");
        var doc=new XmlDocument{PreserveWhitespace=true,XmlResolver=null};doc.LoadXml(Raiz+pendiente["<NominaIndividual>".Length..]);
        var ns=new XmlNamespaceManager(doc.NameTable);ns.AddNamespace("n",Dian);ns.AddNamespace("ext",Ext);ns.AddNamespace("ds",Ds);ns.AddNamespace("xades",Xades);
        XmlElement El(string ruta)=>(XmlElement)(doc.SelectSingleNode("/n:NominaIndividual/"+ruta,ns)??throw new ReglaNominaException("El XML pendiente está incompleto. Vuelve a generarlo."));
        var info=El("n:InformacionGeneral");var proveedor=El("n:ProveedorXML");var numero=El("n:NumeroSecuenciaXML").GetAttribute("Numero");var ambiente=info.GetAttribute("Ambiente");
        var cune=Sha384(numero+info.GetAttribute("FechaGen")+info.GetAttribute("HoraGen")+El("n:DevengadosTotal").InnerText+El("n:DeduccionesTotal").InnerText+El("n:ComprobanteTotal").InnerText+El("n:Empleador").GetAttribute("NIT")+El("n:Trabajador").GetAttribute("NumeroDocumento")+info.GetAttribute("TipoXML")+pin+ambiente);
        proveedor.SetAttribute("SoftwareID",softwareId);proveedor.SetAttribute("SoftwareSC",Sha384(softwareId+pin+numero));info.SetAttribute("CUNE",cune);
        El("n:CodigoQR").InnerText=$"https://catalogo-vpfe{(ambiente=="2"?"-hab":"")}.dian.gov.co/document/searchqr?documentkey={cune}";
        // La primera huella cubre el documento completo sin la firma.
        var huella=Huella(doc.DocumentElement!);
        var id="xmldsig-"+Guid.NewGuid();
        var serie=new BigInteger(cert.SerialNumberBytes.Span,true,true).ToString(CultureInfo.InvariantCulture);
        string Digest(string valor)=>$"<ds:DigestMethod Algorithm=\"{Sha256}\"/><ds:DigestValue>{valor}</ds:DigestValue>";
        var firma=$"<ds:Signature xmlns:ds=\"{Ds}\" Id=\"{id}\"><ds:SignedInfo><ds:CanonicalizationMethod Algorithm=\"http://www.w3.org/TR/2001/REC-xml-c14n-20010315\"/><ds:SignatureMethod Algorithm=\"http://www.w3.org/2001/04/xmldsig-more#rsa-sha256\"/>"
            +$"<ds:Reference Id=\"{id}-ref0\" URI=\"\"><ds:Transforms><ds:Transform Algorithm=\"http://www.w3.org/2000/09/xmldsig#enveloped-signature\"/></ds:Transforms>{Digest(huella)}</ds:Reference>"
            +$"<ds:Reference URI=\"#{id}-keyinfo\">{Digest("")}</ds:Reference><ds:Reference Type=\"http://uri.etsi.org/01903#SignedProperties\" URI=\"#{id}-signedprops\">{Digest("")}</ds:Reference></ds:SignedInfo>"
            +$"<ds:SignatureValue Id=\"{id}-sigvalue\"></ds:SignatureValue><ds:KeyInfo Id=\"{id}-keyinfo\"><ds:X509Data><ds:X509Certificate>{Convert.ToBase64String(cert.RawData)}</ds:X509Certificate></ds:X509Data></ds:KeyInfo>"
            +$"<ds:Object><xades:QualifyingProperties xmlns:xades=\"{Xades}\" xmlns:xades141=\"http://uri.etsi.org/01903/v1.4.1#\" Target=\"#{id}\"><xades:SignedProperties Id=\"{id}-signedprops\"><xades:SignedSignatureProperties>"
            +$"<xades:SigningTime>{ahora.ToOffset(TimeSpan.FromHours(-5)).ToString("yyyy-MM-dd'T'HH:mm:ss.fffzzz",CultureInfo.InvariantCulture)}</xades:SigningTime>"
            +$"<xades:SigningCertificate><xades:Cert><xades:CertDigest>{Digest(Convert.ToBase64String(SHA256.HashData(cert.RawData)))}</xades:CertDigest><xades:IssuerSerial><ds:X509IssuerName>{SecurityElement.Escape(cert.Issuer)}</ds:X509IssuerName><ds:X509SerialNumber>{serie}</ds:X509SerialNumber></xades:IssuerSerial></xades:Cert></xades:SigningCertificate>"
            +"<xades:SignaturePolicyIdentifier><xades:SignaturePolicyId><xades:SigPolicyId><xades:Identifier>https://facturaelectronica.dian.gov.co/politicadefirma/v2/politicadefirmav2.pdf</xades:Identifier><xades:Description>Política de firma para facturas electrónicas de la República de Colombia.</xades:Description></xades:SigPolicyId>"
            +$"<xades:SigPolicyHash>{Digest("dMoMvtcG5aIzgYo0tIsSQeVJBDnUnfSOfBpxXrmor0Y=")}</xades:SigPolicyHash></xades:SignaturePolicyId></xades:SignaturePolicyIdentifier><xades:SignerRole><xades:ClaimedRoles><xades:ClaimedRole>supplier</xades:ClaimedRole></xades:ClaimedRoles></xades:SignerRole></xades:SignedSignatureProperties></xades:SignedProperties></xades:QualifyingProperties></ds:Object></ds:Signature>";
        El("ext:UBLExtensions/ext:UBLExtension[2]/ext:ExtensionContent").InnerXml=firma;
        // InnerXml quita estas declaraciones por repetidas; se dejan como en los documentos que la DIAN ya recibe.
        El("ext:UBLExtensions/ext:UBLExtension[2]/ext:ExtensionContent/ds:Signature").SetAttribute("xmlns:ds",Ds);var calificadas=El("ext:UBLExtensions/ext:UBLExtension[2]/ext:ExtensionContent/ds:Signature/ds:Object/xades:QualifyingProperties");calificadas.SetAttribute("xmlns:xades",Xades);calificadas.SetAttribute("xmlns:xades141","http://uri.etsi.org/01903/v1.4.1#");
        const string S="ext:UBLExtensions/ext:UBLExtension[2]/ext:ExtensionContent/ds:Signature/";
        El(S+"ds:SignedInfo/ds:Reference[2]/ds:DigestValue").InnerText=Huella(El(S+"ds:KeyInfo"));
        El(S+"ds:SignedInfo/ds:Reference[3]/ds:DigestValue").InnerText=Huella(El(S+"ds:Object/xades:QualifyingProperties/xades:SignedProperties"));
        using var rsa=cert.GetRSAPrivateKey()??throw new ReglaNominaException("El certificado no incluye una clave privada RSA.");
        El(S+"ds:SignatureValue").InnerText=Convert.ToBase64String(rsa.SignData(Canonico(El(S+"ds:SignedInfo")),HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1));
        return (doc.OuterXml,cune);
    }
    public static string Huella(XmlElement e)=>Convert.ToBase64String(SHA256.HashData(Canonico(e)));
    /// <summary>C14N inclusivo del elemento en su lugar: hereda los espacios de nombres de sus ancestros.</summary>
    public static byte[] Canonico(XmlElement e)
    {
        var solo=new XmlDocument{PreserveWhitespace=true,XmlResolver=null};var copia=(XmlElement)solo.ImportNode(e,true);solo.AppendChild(copia);
        for(var p=e.ParentNode as XmlElement;p!=null;p=p.ParentNode as XmlElement)foreach(XmlAttribute a in p.Attributes)if((a.Name=="xmlns"||a.Prefix=="xmlns")&&!copia.HasAttribute(a.Name))copia.SetAttribute(a.Name,a.Value);
        var c14n=new XmlDsigC14NTransform();c14n.LoadInput(solo);using var salida=new MemoryStream();((Stream)c14n.GetOutput(typeof(Stream))).CopyTo(salida);return salida.ToArray();
    }
}
