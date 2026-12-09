================================================================================
  RUTAFÁCIL DISTRIBUCIÓN - Prototipo de gestión de entregas
================================================================================

  Curso:        SC-250 Paradigmas de Programación - III Cuatrimestre 2026
  Profesor:     Bernardo Kinderson Rojas
  Grupo:        1
  Integrantes:  Thomas Araya Murillo
                Luis Alejandro Aguilar Ruiz
                Esteban Llaguno Thomas
                José Rodríguez Ruiz
  Fecha:        Diciembre de 2026


--------------------------------------------------------------------------------
 1. OBJETIVO DEL PROYECTO
--------------------------------------------------------------------------------
Desarrollar un prototipo funcional que permita registrar, organizar y consultar
las entregas de la empresa RutaFácil Distribución de manera centralizada, para
reemplazar el control por mensajes y anotaciones y facilitar el seguimiento
diario: qué entregas están pendientes, cuáles son prioritarias y cuál es el
avance del día.


--------------------------------------------------------------------------------
 2. TECNOLOGÍAS USADAS
--------------------------------------------------------------------------------
  - Lenguaje:        C# sobre .NET 8
  - Aplicación web:  ASP.NET Core MVC (controladores y vistas Razor)
  - Base de datos:   SQL Server (por defecto, LocalDB) + Entity Framework Core
                     8.0.34 (proveedor SQL Server)
  - Pruebas:         xUnit 2.6.2 (Microsoft.NET.Test.Sdk 17.8.0)
  - Herramientas:    Visual Studio 2022 y SQL Server Management Studio (SSMS)
  - Interfaz:        HTML, CSS y JavaScript propios (sin Bootstrap ni jQuery)

  Recursos de terceros (reconocidos):
  - ASP.NET Core, Entity Framework Core y xUnit (paquetes NuGet).
  - Fuentes de Google Fonts: Bricolage Grotesque, Instrument Sans y JetBrains
    Mono (licencia SIL OFL). Se descargan de internet; sin conexión el sistema
    usa fuentes del sistema y funciona igual.
  - Iconos SVG simples, de estilo similar a la colección Lucide (licencia ISC).


--------------------------------------------------------------------------------
 3. ESTRUCTURA DE LA SOLUCIÓN
--------------------------------------------------------------------------------
  RutaFacil.sln
  |
  |-- RutaFacil.Entities   Clases del dominio: Entrega, Cliente,
  |                        HistorialEstado y las enumeraciones EstadoEntrega
  |                        y PrioridadEntrega.
  |-- RutaFacil.Data       Acceso a datos: DbContext (EF Core), repositorio e
  |                        inicializador de la base (creación y datos de ejemplo).
  |-- RutaFacil.Business   Lógica de negocio: EntregaService (reglas,
  |                        validaciones, búsqueda, paginación e historial).
  |-- RutaFacil.Web        Interfaz web MVC: controladores, vistas, estilos.
  |                        ES EL PROYECTO QUE SE EJECUTA.
  |-- RutaFacil.Tests      Pruebas automatizadas (xUnit) de la lógica de negocio.
  |-- Database/            Script SQL opcional para ver el modelo en SSMS.

  Referencias: Web -> Business -> Data -> Entities (Tests usa Business y Data).


--------------------------------------------------------------------------------
 4. REQUISITOS PREVIOS (QUÉ INSTALAR EN LA MÁQUINA)
--------------------------------------------------------------------------------
  1. Windows 10 u 11 (LocalDB solo existe en Windows; ver la nota al final de
     esta sección para otros sistemas).

  2. Visual Studio 2022 (versión 17.8 o superior) con:
       - Carga de trabajo "ASP.NET y desarrollo web".
       - Componente "SQL Server Express LocalDB" (Visual Studio Installer ->
         Modificar -> pestaña "Componentes individuales"), si se va a usar
         LocalDB.

  3. .NET 8 SDK. Viene incluido con Visual Studio 2022 17.8+. Para comprobarlo,
     abrir una terminal y ejecutar:
         dotnet --list-sdks
     Debe aparecer una versión 8.0.x.

  4. Un servidor SQL Server. Cualquiera de estas opciones sirve:
       a) LocalDB (opción por defecto del proyecto; no requiere instalar nada
          más si se marcó el componente del punto 2).
       b) SQL Server Express o Developer instalado en la máquina.

  5. SQL Server Management Studio (SSMS): OPCIONAL. Sirve para ver las tablas.

  6. Conexión a internet la primera vez: Visual Studio descarga los paquetes
     NuGet (restauración automática al abrir o compilar la solución).

  Nota: en macOS o Linux no existe LocalDB. Use SQL Server en Docker (o un
  servidor remoto), cambie la cadena de conexión (sección 6) y ejecute con
  "dotnet run".


--------------------------------------------------------------------------------
 5. INSTRUCCIONES DE EJECUCIÓN
--------------------------------------------------------------------------------
  1. Descomprima el .zip del proyecto en una carpeta, preferiblemente con una
     ruta corta y sin permisos especiales (por ejemplo C:\Proyectos\RutaFacil).

  2. Abra el archivo RutaFacil.sln con Visual Studio 2022. Espere a que termine
     la restauración de paquetes (barra inferior).

  3. Revise la cadena de conexión (sección 6). Si usa LocalDB no tiene que
     cambiar nada.

  4. En el Explorador de soluciones, clic derecho sobre "RutaFacil.Web" ->
     "Establecer como proyecto de inicio".

  5. En la barra superior elija el perfil "https" (o "http") y presione F5
     (con depuración) o Ctrl+F5 (sin depuración).

  6. Se abre el navegador en https://localhost:7179 (perfil https) o
     http://localhost:5185 (perfil http). Los puertos están en
     RutaFacil.Web\Properties\launchSettings.json y se pueden cambiar ahí.

  En el primer arranque la aplicación:
     - Crea la base de datos RutaFacilDB si no existe.
     - Crea las tablas Clientes, Entregas e HistorialEstados.
     - Carga entregas de ejemplo (de hoy, futuras, atrasadas, completadas y una
       anulada) solo si la base está vacía.
  No hay que crear nada a mano en SQL Server.

  Alternativa sin Visual Studio (desde una terminal, en la carpeta de la
  solución):
         dotnet run --project RutaFacil.Web
  La consola muestra la dirección en la que quedó escuchando.

  Si el navegador advierte sobre el certificado HTTPS de desarrollo, ejecute una
  vez:
         dotnet dev-certs https --trust


--------------------------------------------------------------------------------
 6. CONFIGURAR LA BASE DE DATOS (CAMBIAR LA INSTANCIA DE SQL SERVER)
--------------------------------------------------------------------------------
Archivo:    RutaFacil.Web\appsettings.json
Clave:      ConnectionStrings -> RutaFacilDb

Valor por defecto (LocalDB):
  "RutaFacilDb": "Server=(localdb)\\MSSQLLocalDB;Database=RutaFacilDB;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"

Solo se cambia la parte "Server=...". Ejemplos (en el JSON la barra invertida
se escribe doble: \\):

  SQL Server Express:
    Server=.\\SQLEXPRESS;Database=RutaFacilDB;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true

  Instancia por defecto de SQL Server (Developer o Standard):
    Server=localhost;Database=RutaFacilDB;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true

  Instancia con nombre de equipo (otra máquina o instancia nombrada):
    Server=NOMBRE-PC\\SQLEXPRESS;Database=RutaFacilDB;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true

  Con usuario y contraseña de SQL Server (en lugar de Trusted_Connection):
    Server=localhost;Database=RutaFacilDB;User Id=sa;Password=SU_CLAVE;TrustServerCertificate=True;MultipleActiveResultSets=true

¿Cómo saber el nombre de mi instancia?
  - Al abrir SSMS, el campo "Nombre del servidor" de la ventana de conexión.
  - Para LocalDB: en una terminal, "sqllocaldb info" (lista las instancias).
  - En Windows, "Servicios": "SQL Server (MSSQLSERVER)" es la instancia por
    defecto (Server=localhost); "SQL Server (SQLEXPRESS)" es Express.

Consideraciones:
  - Conserve siempre TrustServerCertificate=True; sin esto, algunos equipos
    rechazan la conexión por el certificado.
  - Si el archivo RutaFacil.Web\appsettings.Development.json define también una
    cadena "RutaFacilDb", esa tiene prioridad en modo desarrollo.
  - También se puede cambiar sin editar archivos con la variable de entorno
    ConnectionStrings__RutaFacilDb (doble guion bajo).
  - Si cambia de instancia, la aplicación crea una base nueva en la instancia
    nueva (con datos de ejemplo); la anterior no se copia ni se borra.
  - Una base creada con una versión anterior del proyecto se actualiza sola al
    arrancar (agrega la tabla de historial); no se pierden datos.
  - Para empezar de cero: en SSMS, clic derecho sobre RutaFacilDB -> Eliminar
    (marque "Cerrar conexiones existentes") y vuelva a ejecutar la aplicación.
  - Opcional: Database\01_CrearBaseDeDatos.sql crea el mismo esquema desde SSMS.
    No es necesario ejecutarlo para que el sistema funcione.


--------------------------------------------------------------------------------
 7. USO RÁPIDO DEL SISTEMA
--------------------------------------------------------------------------------
  Menú lateral:
    Resumen del día    (/)                       Avance de la ruta de hoy, cifras
                                                 y entregas de prioridad alta.
    Todas las entregas (/Entregas)               Listado con pestañas por estado
                                                 (Todas, Pendientes, Completadas,
                                                 Anuladas), filtro por prioridad,
                                                 búsqueda y paginación.
    Nueva entrega      (/Entregas/Crear)         Formulario de registro.
    Detalle            (/Entregas/Detalle/{id})  Datos, acciones e historial.
    Editar             (/Entregas/Editar/{id})   Corregir datos y prioridad.

  Funciones principales:
    - Registrar una entrega (cliente, teléfono, qué se entrega, dirección, fecha
      estimada y prioridad Alta/Media/Baja). Queda en estado Pendiente.
    - Buscar por código (ENT-0007), cliente, teléfono o texto del pedido; no
      distingue tildes ni mayúsculas.
    - Actualizar el estado: "Iniciar ruta" (En proceso) y "Marcar entregada"
      (Completada). El estado solo avanza.
    - Editar los datos y cambiar la prioridad mientras la entrega esté
      Pendiente o En proceso.
    - Anular una entrega registrada por error (se pide el motivo; no se borra).
    - Ver el historial de cada entrega (registro, cambios de estado, ediciones
      y anulaciones).


--------------------------------------------------------------------------------
 8. EJECUTAR LAS PRUEBAS AUTOMATIZADAS
--------------------------------------------------------------------------------
  Visual Studio: menú "Ver" -> "Explorador de pruebas" -> "Ejecutar todas las
  pruebas". También desde una terminal, en la carpeta de la solución:
         dotnet test
  El proyecto RutaFacil.Tests tiene 34 pruebas (18 de funcionamiento esperado y
  16 de situaciones excepcionales). No necesitan SQL Server: usan un repositorio
  en memoria. Todas deben aparecer en verde.


--------------------------------------------------------------------------------
 9. PROBLEMAS FRECUENTES
--------------------------------------------------------------------------------
  - Error "A network-related or instance-specific error..." al iniciar:
    el nombre del servidor en appsettings.json no coincide con su instancia o
    el servicio de SQL Server está detenido. Revise la sección 6 y los
    Servicios de Windows.
  - "LocalDB is not installed" o no encuentra (localdb)\MSSQLLocalDB: instale el
    componente "SQL Server Express LocalDB" desde Visual Studio Installer, o
    cambie la cadena de conexión a otra instancia.
  - "Login failed for user": la cuenta de Windows no tiene permisos en esa
    instancia; use usuario y contraseña de SQL Server o dé permisos en SSMS.
  - "Cannot be started" o se abre un proyecto que no es web: no está
    RutaFacil.Web como proyecto de inicio (paso 4 de la sección 5).
  - Puerto en uso: cambie los puertos en
    RutaFacil.Web\Properties\launchSettings.json.
  - No restaura paquetes (NuGet): falta internet o un proxy bloquea
    nuget.org; conéctese y compile de nuevo.


================================================================================
  INFORME BREVE DE DECISIONES
================================================================================

--------------------------------------------------------------------------------
 A. PROBLEMA
--------------------------------------------------------------------------------
RutaFácil Distribución gestiona sus entregas por mensajes y anotaciones. Esto
provoca pérdida o duplicación de información, dificultad para identificar las
entregas pendientes, falta de control de prioridades y poca visibilidad del
avance diario. Las personas afectadas son quienes coordinan y supervisan la
distribución. El objetivo de la solución es centralizar el registro y el
seguimiento de las entregas en una sola herramienta.

--------------------------------------------------------------------------------
 B. SOLUCIÓN PROPUESTA
--------------------------------------------------------------------------------
Una aplicación web (ASP.NET Core MVC) conectada a SQL Server. El flujo mínimo
cubre los tres pasos del enunciado:
  ENTRADA:   el usuario registra una entrega (o elige un filtro/búsqueda).
  PROCESO:   la lógica de negocio valida los datos, aplica las reglas de estado
             y prioridad, ordena y registra el historial.
  RESULTADO: listas ordenadas por prioridad, detalle con historial y resumen del
             avance del día.

--------------------------------------------------------------------------------
 C. ALCANCE
--------------------------------------------------------------------------------
Incluido (implementado):
  - Registrar, consultar y actualizar el estado de las entregas (esencial).
  - Ver pendientes y completadas; asignar prioridad y listar por prioridad.
  - Ampliaciones: búsqueda por código o cliente con vista de detalle, edición de
    datos y prioridad, anulación con motivo, paginación, historial de cambios y
    resumen del día.
  - Validaciones: datos incompletos o con formato incorrecto, fecha anterior a
    hoy, entrega inexistente, cambio de estado no permitido y consultas sin
    resultados.

Fuera del alcance:
  - Geolocalización y optimización automática de rutas.
  - Notificaciones por correo o mensajes de texto.
  - Gestión de múltiples sucursales, aplicación móvil y control de inventario.
  - Autenticación, roles de usuario y asignación de responsables a las entregas.

--------------------------------------------------------------------------------
 D. PARADIGMA Y LENGUAJE ELEGIDOS
--------------------------------------------------------------------------------
  Paradigma: programación orientada a objetos (POO).
  Lenguaje:  C# (.NET 8).

--------------------------------------------------------------------------------
 E. RAZONES DE LA SELECCIÓN
--------------------------------------------------------------------------------
  - El problema se describe naturalmente con objetos (Entrega, Cliente, Estado,
    Prioridad, Historial), cada uno con sus datos y su comportamiento.
  - Encapsulamiento: los datos viajan dentro de objetos y las reglas viven en un
    solo lugar (EntregaService), por lo que la interfaz no puede saltárselas.
  - Abstracción y modularidad: el sistema se separa en capas (entidades, datos,
    negocio, interfaz) que se comunican por interfaces (IEntregaRepository,
    IEntregaService). Esto permitió agregar búsqueda, edición, anulación e
    historial sin reescribir lo que ya funcionaba y probar la lógica sin base
    de datos.
  - C# es un lenguaje orientado a objetos de uso empresarial, con excelente
    integración con SQL Server (Entity Framework Core) y con las herramientas de
    Visual Studio.

  Alternativa desde otro paradigma (solo conceptual): con el paradigma
  procedimental (por ejemplo en Python o C), los datos se guardarían en listas o
  estructuras y se manipularían con funciones independientes, como
  registrar_entrega(), listar_entregas(), actualizar_estado() y
  consultar_pendientes(). Es más corto para un script pequeño, pero los datos y
  las reglas quedan separados, las validaciones tienden a repetirse y el
  crecimiento (edición, historial, búsqueda) se vuelve más difícil de mantener.

--------------------------------------------------------------------------------
 F. PRUEBAS
--------------------------------------------------------------------------------
  Automatizadas (xUnit, 34 pruebas sobre EntregaService):
    Funcionamiento esperado: registro válido con estado Pendiente, reutilización
      del cliente, cambios de estado, orden por prioridad, filtros, búsqueda por
      código y por cliente (sin tildes), paginación, edición con historial,
      anulación con motivo y resumen del día.
    Situaciones excepcionales: fecha anterior a hoy, dirección vacía, teléfono
      inválido, entrega inexistente, cambio de estado no permitido (de
      Completada a Pendiente), edición de una entrega completada, edición sin
      cambios, anulación sin motivo o repetida y página fuera de rango.

  Manuales (en el navegador, con los datos de ejemplo):
    Caso esperado:      registrar una entrega válida; aparece como Pendiente con
                        su código y un aviso de éxito.
    Caso excepcional:   registrar con campos vacíos, teléfono corto o fecha
                        anterior a hoy; no se guarda y se muestra el mensaje de
                        error junto al campo.
    Otros casos:        filtro por prioridad, filtro sin resultados, paso de
                        Pendiente a En proceso y a Completada, e intento de
                        cambiar una entrega ya completada.
  Los resultados y las capturas están en el documento de la segunda entrega.

--------------------------------------------------------------------------------
 G. LIMITACIONES Y MEJORAS FUTURAS
--------------------------------------------------------------------------------
  - No hay autenticación ni roles: cualquier persona con acceso al sitio puede
    registrar, editar, anular y cambiar el estado de las entregas.
  - No se asignan responsables (repartidores) a las entregas.
  - La búsqueda, los filtros y la paginación se hacen en memoria; para miles de
    entregas deberían hacerse en la base de datos.
  - La base se crea con EnsureCreated y un pequeño script de actualización; en un
    sistema real se usarían migraciones de Entity Framework Core.
  - Mejoras: validar también en el navegador antes de enviar el formulario,
    pruebas de interfaz y de integración con la base de datos, y repositorio en
    GitHub.

--------------------------------------------------------------------------------
 H. CONCLUSIONES
--------------------------------------------------------------------------------
  - El prototipo cumple el objetivo: centraliza el registro y el seguimiento de
    las entregas, muestra qué está pendiente y su prioridad, y permite consultar
    el avance del día.
  - La orientación a objetos con separación en capas fue una buena decisión:
    las reglas quedaron en un único lugar, se pudieron probar sin base de datos
    y el sistema creció (búsqueda, edición, anulación, historial) sin romper
    lo anterior.
  - Se priorizó lo esencial (registrar, consultar y actualizar) y luego se
    sumaron las funciones complementarias, manteniendo un alcance realista para
    un prototipo.
  - Las validaciones en dos niveles (formulario y lógica de negocio) evitan
    datos incorrectos y entregan mensajes claros al usuario.
================================================================================
