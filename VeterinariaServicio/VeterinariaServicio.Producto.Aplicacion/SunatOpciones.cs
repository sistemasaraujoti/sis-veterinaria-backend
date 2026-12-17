namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Sección "Sunat" del appsettings. Por ahora solo apunta al ambiente BETA.</summary>
    public class SunatOpciones
    {
        public string UrlServicio { get; set; } = "https://e-beta.sunat.gob.pe/ol-ti-itcpfegem-beta/billService";

        /// <summary>Se antepone el RUC: en el beta el usuario es [RUC]MODDATOS.</summary>
        public string UsuarioSol { get; set; } = "MODDATOS";
        public string ClaveSol { get; set; } = "moddatos";

        /// <summary>Carpeta del certificado. Se crea uno de PRUEBA (autofirmado) por RUC si no existe.</summary>
        public string CarpetaCertificados { get; set; } = "certificados";
        public string ClaveCertificado { get; set; } = "prueba-beta";
    }
}
