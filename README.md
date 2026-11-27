# AA01 -- Seguridad Distribuida

**Estudiante:** Justin Zambrano\
**Proyecto:** Sistema distribuido de autenticación, usuarios y
notificaciones

## 1. Descripción general

Este proyecto implementa un sistema distribuido organizado en tres APIs
independientes. Cada API tiene una responsabilidad específica y utiliza
su propia base de datos SQL Server. Los servicios se comunican mediante
solicitudes HTTP y respuestas JSON.

El propósito es separar la autenticación y la seguridad, la
administración de perfiles y el envío de notificaciones, evitando que un
único servicio concentre todas las responsabilidades.

## 2. Arquitectura

El sistema está compuesto por los siguientes servicios:

### Auth.Api -- Autenticación y seguridad

Es el servicio encargado de administrar las cuentas y controlar el
acceso al sistema. Sus responsabilidades incluyen:

-   Registro de usuarios y validación de datos.
-   Inicio de sesión con correo y contraseña.
-   Administración de contraseñas y roles mediante ASP.NET Core
    Identity.
-   Generación y validación de tokens JWT.
-   Autenticación externa con Google.
-   Control de intentos fallidos y bloqueo temporal de cuentas.
-   Administración de usuarios, roles y estado de las cuentas.
-   Procesos de recuperación y restablecimiento de contraseñas.

### Usuarios.Api -- Gestión de usuarios y perfiles

Administra la información de perfil separada de las credenciales de
autenticación. Sus responsabilidades incluyen:

-   Crear el perfil asociado al usuario registrado.
-   Consultar la información del perfil.
-   Actualizar los datos personales.
-   Proteger los endpoints mediante autenticación y autorización.
-   Comprobar que cada usuario acceda únicamente a la información que
    tiene permitido consultar o modificar.

### Notificaciones.Api -- Envío de notificaciones

Centraliza el envío y registro de notificaciones. Sus responsabilidades
incluyen:

-   Recibir solicitudes de notificación de otros servicios.
-   Enviar correos electrónicos mediante la configuración SMTP.
-   Apoyar los procesos que requieren notificaciones, como el registro y
    la recuperación de contraseña.
-   Registrar el resultado de los envíos y comunicar errores al servicio
    solicitante.

## 3. Bases de datos

El proyecto utiliza tres bases de datos independientes, una para cada
API:

  -----------------------------------------------------------------------
  Base de datos                       Información que administra
  ----------------------------------- -----------------------------------
  Base de Auth.Api                    Cuentas, credenciales, roles y
                                      datos de identidad administrados
                                      por ASP.NET Core Identity.

  Base de Usuarios.Api                Perfiles y datos personales de los
                                      usuarios.

  Base de Notificaciones.Api          Registros y estados de las
                                      notificaciones.
  -----------------------------------------------------------------------

Cada servicio utiliza su propia cadena de conexión. Los scripts SQL para
crear las bases de datos y sus objetos se encuentran en la carpeta
`SQL`.

## 4. Cómo funciona el sistema

Los servicios se comunican mediante HTTP. Auth.Api utiliza clientes HTTP
configurados con `IHttpClientFactory` para solicitar operaciones a
Usuarios.Api y Notificaciones.Api.

La comunicación general es la siguiente:

1.  El cliente envía solicitudes de registro o autenticación a Auth.Api.
2.  Auth.Api valida la información y administra la identidad del
    usuario.
3.  Cuando corresponde, Auth.Api solicita a Usuarios.Api la creación o
    gestión del perfil.
4.  Cuando se necesita enviar un correo, Auth.Api solicita el servicio a
    Notificaciones.Api.
5.  Los servicios protegidos validan el token JWT y los permisos antes
    de responder.

Las bases de datos permanecen separadas: cada API administra sus propios
datos y no consulta directamente las tablas de los otros servicios.

## 5. Procesos principales

### 5.1 Registro

1.  El cliente envía sus datos a Auth.Api.
2.  Auth.Api valida los campos y comprueba si el correo ya está
    registrado.
3.  ASP.NET Core Identity crea la cuenta y almacena la contraseña
    mediante hash.
4.  Se asigna el rol correspondiente al nuevo usuario.
5.  Auth.Api solicita a Usuarios.Api la creación del perfil.
6.  Si el proceso requiere una notificación, Auth.Api solicita el envío
    a Notificaciones.Api.

### 5.2 Inicio de sesión con JWT

1.  El usuario envía sus credenciales a Auth.Api.
2.  Auth.Api comprueba el correo y la contraseña.
3.  Se verifica el estado de la cuenta y las restricciones de acceso.
4.  Si la autenticación es correcta, Auth.Api genera un token JWT.
5.  El cliente envía el token en las solicitudes a los endpoints
    protegidos.
6.  La API receptora valida la firma, el emisor, la audiencia y la
    vigencia del token, además de comprobar los permisos requeridos.

### 5.3 Inicio de sesión con Google

El proyecto incorpora autenticación externa mediante Google.

1.  El usuario inicia el proceso desde Auth.Api.
2.  Auth.Api redirige el navegador al proveedor Google.
3.  El usuario selecciona su cuenta y autoriza la autenticación.
4.  Google devuelve la respuesta al callback configurado en Auth.Api.
5.  Auth.Api procesa la identidad externa y obtiene o vincula la cuenta
    correspondiente.
6.  La aplicación genera su propio JWT para utilizarlo en sus servicios.

El token de la aplicación es el que se utiliza para acceder a los
endpoints internos.

### 5.4 Consulta y actualización de perfil

1.  El cliente envía una solicitud a Usuarios.Api con su token JWT.
2.  Usuarios.Api valida el token y obtiene la identidad del usuario.
3.  El servicio comprueba que la operación esté permitida.
4.  Si la autorización es correcta, devuelve o actualiza los datos del
    perfil.
5.  Si falta el token o el usuario no tiene permisos, la solicitud se
    rechaza.

### 5.5 Administración de usuarios

Las operaciones administrativas están protegidas mediante autorización
por roles. El administrador puede consultar usuarios y gestionar sus
roles o estado de cuenta, de acuerdo con los endpoints implementados en
Auth.Api.

Los usuarios con rol Cliente no deben poder ejecutar operaciones
reservadas al Administrador.

### 5.6 Recuperación y restablecimiento de contraseña

1.  El usuario solicita recuperar el acceso a su cuenta.
2.  Auth.Api genera un token o código temporal de recuperación.
3.  Auth.Api solicita a Notificaciones.Api el envío del mensaje
    correspondiente.
4.  El usuario utiliza el código o enlace recibido.
5.  Auth.Api valida que el token sea válido y no haya expirado ni sido
    reutilizado.
6.  Si la validación es correcta, se permite establecer una nueva
    contraseña.

## 6. Seguridad aplicada

El proyecto incorpora mecanismos de seguridad como:

-   ASP.NET Core Identity para administrar usuarios, contraseñas y
    roles.
-   Hash de contraseñas; no se almacenan contraseñas en texto plano.
-   JWT para autenticar solicitudes entre el cliente y los servicios.
-   Validación de emisor, audiencia, firma y expiración de los tokens.
-   Autorización basada en roles y protección de endpoints.
-   Bloqueo temporal después de varios intentos fallidos de inicio de
    sesión.
-   Tokens temporales para los procesos de recuperación de contraseña.
-   Separación de las bases de datos y responsabilidades de cada API.
-   Tiempos de espera y manejo de errores en las comunicaciones HTTP.

Las claves JWT, contraseñas SMTP, credenciales de Google y cadenas de
conexión deben configurarse localmente. No deben publicarse valores
secretos en el repositorio.

## 7. Tecnologías utilizadas

-   C#.
-   .NET 10 y ASP.NET Core Web API.
-   SQL Server.
-   Entity Framework Core.
-   ASP.NET Core Identity.
-   JSON Web Token (JWT).
-   Autenticación externa con Google.
-   `IHttpClientFactory` para la comunicación HTTP.
-   SMTP para el envío de correos.
-   Postman para las pruebas de endpoints.
-   Visual Studio.

## 8. Estructura del repositorio

``` text
Trabajo_Seguridad_Autonomo_Justin_Zambrano/
│
├── APIs/
│   ├── Auth.Api/
│   ├── Usuarios.Api/
│   ├── Notificaciones.Api/
│   └── SeguridadDistribuida.sln
│
├── SQL/
│   ├── Script de la base de datos de Auth.Api
│   ├── Script de la base de datos de Usuarios.Api
│   └── Script de la base de datos de Notificaciones.Api
│
├── Postman/
│   └── AA01 - SeguridadDistribuida.json
│
└── README.md
```

Los nombres de los archivos SQL pueden variar según los nombres
utilizados al exportarlos.

## 9. Requisitos y configuración

Para ejecutar el proyecto se necesita:

-   Visual Studio con soporte para .NET 10.
-   .NET SDK 10.
-   SQL Server.
-   Postman.

Antes de ejecutar las APIs:

1.  Crear las tres bases de datos utilizando los scripts incluidos en
    `SQL`.
2.  Configurar la cadena de conexión correspondiente en cada API.
3.  Configurar los parámetros JWT en Auth.Api y en los servicios que
    validan los tokens.
4.  Configurar las direcciones de los servicios en las secciones de
    configuración correspondientes.
5.  Configurar las credenciales de Google para la autenticación externa.
6.  Configurar los datos SMTP necesarios para el envío de correos.
7.  Verificar que las direcciones y puertos de ejecución coincidan con
    los configurados en cada proyecto.

No se incluyen contraseñas, claves privadas ni secretos reales en este
README.

## 10. Ejecución

Abrir `APIs/SeguridadDistribuida.sln` en Visual Studio.

Iniciar los tres proyectos:

-   Auth.Api
-   Usuarios.Api
-   Notificaciones.Api

Los servicios deben permanecer ejecutándose mientras se realizan las
pruebas de comunicación. Las direcciones y puertos se consultan en el
archivo `Properties/launchSettings.json` de cada API.

También es posible iniciar cada proyecto desde una terminal ubicada en
su carpeta, utilizando:

``` powershell
dotnet run
```

## 11. Pruebas con Postman

La carpeta `Postman` contiene la colección exportada para probar los
endpoints del sistema.

La colección permite realizar solicitudes de registro, inicio de sesión,
consulta y actualización de perfil, operaciones administrativas,
recuperación de contraseña y notificaciones, según las solicitudes
incluidas.

Para probar los endpoints protegidos:

1.  Iniciar las APIs necesarias.
2.  Ejecutar primero el inicio de sesión.
3.  Copiar el JWT devuelto.
4.  Seleccionar el tipo de autorización Bearer Token en la solicitud
    protegida.
5.  Enviar la solicitud y revisar el código HTTP y el cuerpo de la
    respuesta.

La colección permite repetir las pruebas sin tener que crear manualmente
cada solicitud.

## 12. Conclusión

El proyecto aplica una arquitectura distribuida mediante tres servicios
independientes que colaboran para administrar la autenticación, los
perfiles y las notificaciones.

La separación de responsabilidades y bases de datos permite organizar
mejor el sistema. La comunicación HTTP conecta los microservicios,
mientras que ASP.NET Core Identity, JWT y la autorización por roles
permiten controlar el acceso a las funcionalidades.

El resultado es una solución distribuida que integra procesos de
registro, autenticación, gestión de usuarios y notificaciones en una
arquitectura basada en APIs.
