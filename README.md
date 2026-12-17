# sis-veterinaria-backend

Backend del sistema de **ventas, caja e inventario** con **facturación electrónica SUNAT (Perú)**.
Arquitectura de microservicios en **.NET 10** con **PostgreSQL**, expuestos detrás de un **API Gateway (YARP)**.

> Front-end Angular: [sis-veterinaria-front](https://github.com/sistemasaraujoti/sis-veterinaria-front)

## Arquitectura

```
Front (Angular) ──► Gateway (YARP, :6200) ──┬──► Api.Usuario  (:6108)
                                            └──► Api.Producto (:6109)
                                                       │
                                                  PostgreSQL (ventasalmacen)
```

| Proyecto | Responsabilidad |
|---|---|
| `VeterinariaServicio.Gateway` | Punto de entrada único; enruta con YARP hacia cada microservicio. |
| `VeterinariaServicio.Api.Usuario` | Autenticación, usuarios, perfiles y menús. |
| `VeterinariaServicio.Api.Producto` | Productos, ventas, caja, clientes, proveedores, reportes y SUNAT. |
| `*.Dominio` / `*.Aplicacion` / `*.Infraestructura` | Capas por microservicio (dominio, casos de uso, acceso a datos). |
| `VeterinariaServicio.Producto.Pruebas` | Pruebas unitarias (xUnit). |

Cada caso de uso vive en su propia clase de la capa de aplicación (`AbrirCaja`, `AnularVenta`, `BajaSunat`, …).

## Funcionalidades

- Ventas con boletas y facturas, anulación y cambios de prenda.
- Caja: apertura, movimientos por medio de pago, cierre e historial.
- Inventario: entradas, salidas y ajuste de stock; productos, categorías, colores, tallas y materiales.
- Clientes y proveedores.
- Reportes de ventas, caja e inventario, y dashboard.
- Facturación electrónica SUNAT (UBL 2.1): generación de XML, resumen diario y comunicación de baja (ambiente beta).
- Perfiles y permisos por menú.

## Requisitos

- [.NET SDK 10](https://dotnet.microsoft.com/download)
- PostgreSQL 14+
- Docker (opcional, para levantar todo el conjunto)

## Puesta en marcha

### 1. Base de datos

Cree la base `ventasalmacen` en PostgreSQL y ejecute los scripts de [`database/scripts`](database/scripts).
Son **incrementales por módulo**; cada archivo indica en su cabecera lo que `Requiere:`.

### 2. Configuración (los secretos no se versionan)

Las claves se guardan con *user-secrets*, fuera del repositorio:

```bash
cd VeterinariaServicio
dotnet user-secrets set "ConnectionStrings:ConexionDatabase" "<cadena de conexión>" --project VeterinariaServicio.Api.Usuario
dotnet user-secrets set "ConnectionStrings:ConexionDatabase" "<cadena de conexión>" --project VeterinariaServicio.Api.Producto
dotnet user-secrets set "Sunat:ClaveCertificado" "<clave del certificado>" --project VeterinariaServicio.Api.Producto
```

Formato de la cadena: `Server=localhost; Database=ventasalmacen; Port=5432; User Id=postgres; Password=<su clave>;`

El certificado digital (`.pfx`) se coloca en `VeterinariaServicio.Api.Producto/certificados/` y **no se sube al repositorio**.

### 3. Ejecutar

```bash
dotnet run --project VeterinariaServicio.Api.Usuario
dotnet run --project VeterinariaServicio.Api.Producto
```

### Con Docker

```bash
cd VeterinariaServicio
cp .env.example .env        # defina DB_PASSWORD
docker network create microservicenet
docker compose up --build   # gateway en http://localhost:6200
```

Los contenedores esperan un PostgreSQL accesible en la red `microservicenet` con el nombre `postgres-vaxi`.

## Pruebas

```bash
cd VeterinariaServicio
dotnet test VeterinariaServicio.Producto.Pruebas
```

Las pruebas de validación XSD de UBL 2.1 se **omiten** si los esquemas oficiales no están presentes
(no se versionan: son de OASIS/SUNAT). Para ejecutarlas, colóquelos en `Documentos-SUNAT/UBL-2.1-OASIS/xsd/`.

## SUNAT

Documentación oficial usada como referencia:

- [Comprobantes de pago electrónicos (SUNAT)](https://cpe.sunat.gob.pe/)
- [Esquemas UBL 2.1 (OASIS)](https://docs.oasis-open.org/ubl/UBL-2.1.html)

La integración apunta por defecto al **ambiente beta** de SUNAT.

## Datos de ejemplo

Los documentos de identidad que aparecen en scripts y pruebas (`12345678`) son ficticios.

## Licencia

[MIT](LICENSE)
