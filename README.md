# Knova Hub

<img width="598" height="152" alt="imagen" src="https://github.com/user-attachments/assets/17f81667-2ae0-4af8-8791-abe1333b9de9" />

## ¿Qué es y para qué sirve?

**Knova Hub** es un Sistema Inteligente de Gestión del Conocimiento Empresarial. 

Sirve como una plataforma centralizada diseñada para capturar, organizar y recomendar el conocimiento interno de una organización mediante el uso de inteligencia artificial. Su objetivo principal es evitar que la información valiosa se pierda en hilos de correos o archivos aislados, transformando los datos de la empresa en un activo accesible y útil para cualquier miembro del equipo en el momento en que lo necesite.

## Funciones Principales

* **Captura centralizada:** Permite integrar documentos, wikis internas, minutas y otros recursos en un solo lugar.
* **Organización automática:** Utiliza procesamiento de lenguaje natural para etiquetar, categorizar y estructurar la información sin esfuerzo manual.
* **Recomendaciones proactivas:** La IA sugiere artículos o soluciones basándose en el contexto del proyecto actual del usuario.
* **Búsqueda semántica:** Permite a los usuarios hacer preguntas en lenguaje natural para encontrar respuestas precisas dentro de los documentos de la empresa, en lugar de depender de palabras clave exactas.

## Arquitectura y Estructura del Proyecto

El proyecto sigue una arquitectura Cliente-Servidor. El backend está construido en **C# (.NET)** implementando una rigurosa **Arquitectura de N-Capas (N-Tier Architecture)** para garantizar un alto grado de escalabilidad, mantenibilidad y el cumplimiento del principio de separación de responsabilidades. El cliente web está desarrollado de manera ágil utilizando **JavaScript Vanilla**.

A continuación, se detalla la estructura principal del repositorio:

```text
📁 KnovaHub/
├── 📁 Client-Js                     # Frontend
├── 📁 KnovaHub.API                  # Backend: Capa de Presentación (API)
├── 📁 KnovaHub.ApplicationLayer     # Backend: Capa de Aplicación
├── 📁 KnovaHub.DomainLayer          # Backend: Capa de Dominio (Núcleo)
└── 📁 KnovaHub.InfrastructureLayer  # Backend: Capa de Infraestructura
```


## Configuración local: clave JWT

La clave para firmar los tokens **no está en el repositorio**. Cada desarrollador debe configurarla en su máquina con User Secrets.

1. Genera una clave (mínimo 32 caracteres). En PowerShell:

   ```powershell
   $b = New-Object byte[] 48; [System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($b); [Convert]::ToBase64String($b)
   ```

2. Guárdala:
   - **Visual Studio:** clic derecho en `KnovaHub.API` > *Administrar secretos de usuario* y agrega `"Jwt:Key": "tu-clave"`.
   - **Terminal**, desde la carpeta `KnovaHub.API`:

     ```
     dotnet user-secrets set "Jwt:Key" "tu-clave"
     ```

3. Ejecuta la API en modo desarrollo. Si la clave falta, la API no inicia y muestra un mensaje indicándolo.

En producción, la clave se pasa con la variable de entorno `Jwt__Key`.


## Configuración local: servicio de correo (Gmail SMTP)
Las credenciales de Google se encuentran en el Gist compartido por WhatsApp.

1. En Visual Studio, haz clic derecho en `KnovaHub.API` > **Manage User Secrets**.
2. Agrega la sección `EmailSettings` compartida, sin eliminar las configuraciones existentes.
3. Desde la raíz de la solución, restaura los paquetes NuGet:

   ```powershell
   dotnet restore
   ```

   Si las dependencias no están registradas, instala los siguientes paquetes:

   ```powershell
   dotnet add .\KnovaHub.InfrastructureLayer package MailKit --version 5.0.0
   dotnet add .\KnovaHub.InfrastructureLayer package System.Threading.RateLimiting --version 8.0.0
   ```

4. Reinicia la API.

**Importante:** No publicar las credenciales en el repositorio.

---
### Configuración de Google OAuth (Superadmin)

Para habilitar el acceso del Administrador de Plataforma:

1. Consultar el Gist compartido en el grupo de WhatsApp, donde se encuentra la configuración necesaria de User Secrets, incluyendo el servicio de correo electrónico y el Client ID de Google, además de la información de acceso a la cuenta del Superadmin.

2. Abrir una terminal en la raíz del proyecto: `knova_hub\Knova Hub\Knova_Hub` (carpeta donde se encuentran `KnovaHub.API`, `KnovaHub.DomainLayer`, `KnovaHub.ApplicationLayer`, `KnovaHub.InfrastructureLayer`, etc.).

3. Actualizar la base de datos:

```powershell
dotnet ef database update --project .\KnovaHub.InfrastructureLayer --startup-project .\KnovaHub.API
```

4. Ejecutar la API y abrir `Client-Js` mediante Live Server en el puerto `5500`.

5. Seleccionar la opción de iniciar sesión con Google y utilizar la cuenta autorizada.

**Cuenta del Superadmin:** `knovahub2@gmail.com`.

El usuario se crea automáticamente mediante la migración correspondiente, por lo que no es necesario registrarlo manualmente en la base de datos.


## Configuración local: clave de la IA (Claude)

La IA usa la API de Claude. La clave **no está en el repositorio**: pídesela a Johan por mensaje directo (es personal, no la compartas) y guárdala en User Secrets.

1. Clic derecho en `KnovaHub.API` > *Administrar secretos de usuario* y agrega, sin borrar lo que ya hay:

   ```json
   "Anthropic": { "ApiKey": "tu-clave" }
   ```

   O desde la terminal, en la carpeta `KnovaHub.API`:

   
2. El modelo, el tiempo de espera, los tamaños máximos y los límites diarios de consultas están en `appsettings.json`, sección `Anthropic`. Un límite en 0 significa sin límite.
3. Sin clave la API arranca igual, pero las consultas a la IA responden 503. Las pruebas automáticas no la necesitan: usan un cliente simulado.

En producción, la clave se pasa con la variable de entorno `Anthropic__ApiKey`.
