namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Leyenda 1000 de SUNAT: "SON CIENTO DIECIOCHO CON 00/100 SOLES".</summary>
    public static class MontoEnLetras
    {
        public static string Convertir(decimal total, string codMoneda)
        {
            var entero = (long)Math.Floor(total);
            var centimos = (int)Math.Round((total - entero) * 100, MidpointRounding.AwayFromZero);
            if (centimos == 100)
            {
                entero++;
                centimos = 0;
            }
            var nombre = codMoneda switch { "PEN" => "SOLES", "USD" => "DOLARES AMERICANOS", _ => codMoneda };
            return $"SON {NumeroALetras(entero)} CON {centimos:00}/100 {nombre}";
        }

        private static readonly string[] Unidades =
        {
            "CERO", "UNO", "DOS", "TRES", "CUATRO", "CINCO", "SEIS", "SIETE", "OCHO", "NUEVE", "DIEZ", "ONCE",
            "DOCE", "TRECE", "CATORCE", "QUINCE", "DIECISEIS", "DIECISIETE", "DIECIOCHO", "DIECINUEVE",
            "VEINTE", "VEINTIUNO", "VEINTIDOS", "VEINTITRES", "VEINTICUATRO", "VEINTICINCO", "VEINTISEIS",
            "VEINTISIETE", "VEINTIOCHO", "VEINTINUEVE"
        };
        private static readonly string[] Decenas =
            { "", "", "", "TREINTA", "CUARENTA", "CINCUENTA", "SESENTA", "SETENTA", "OCHENTA", "NOVENTA" };
        private static readonly string[] Centenas =
        {
            "", "CIENTO", "DOSCIENTOS", "TRESCIENTOS", "CUATROCIENTOS", "QUINIENTOS", "SEISCIENTOS",
            "SETECIENTOS", "OCHOCIENTOS", "NOVECIENTOS"
        };

        private static string NumeroALetras(long n)
        {
            if (n == 0) return "CERO";
            if (n < 1000) return Menor1000(n);
            if (n < 1_000_000)
            {
                var miles = n / 1000;
                var resto = n % 1000;
                var prefijo = miles == 1 ? "MIL" : Menor1000(miles, apocope: true) + " MIL";
                return resto == 0 ? prefijo : prefijo + " " + Menor1000(resto);
            }
            var millones = n / 1_000_000;
            var restoM = n % 1_000_000;
            var pref = millones == 1 ? "UN MILLON" : NumeroALetras(millones) + " MILLONES";
            return restoM == 0 ? pref : pref + " " + NumeroALetras(restoM);
        }

        // apocope: "UN" en vez de "UNO" delante de MIL (veintiun mil, treinta y un mil).
        private static string Menor1000(long n, bool apocope = false)
        {
            if (n == 100) return "CIEN";
            var partes = new List<string>();
            if (n >= 100) partes.Add(Centenas[n / 100]);
            var r = n % 100;
            if (r > 0)
            {
                var texto = r < 30 ? Unidades[r]
                    : r % 10 == 0 ? Decenas[r / 10]
                    : Decenas[r / 10] + " Y " + Unidades[r % 10];
                if (apocope && texto.EndsWith("UNO"))
                {
                    texto = texto[..^1];
                }
                partes.Add(texto);
            }
            return string.Join(" ", partes);
        }
    }
}
