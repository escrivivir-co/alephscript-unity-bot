# ProserpinaBot Unity Implementation

VIBECODING ALERT

🎮 ProserpinaBot para Diseñadores Unity
---------------------------------------

**¡Tu nuevo compañero de desarrollo inteligente!** 🤖

ProserpinaBot te conecta directamente con **AlephScript** desde Unity, dándote poderes que antes solo tenían los programadores hardcore.

### ✨ Lo que puedes hacer:

-   **📊 Monitorear tu juego en tiempo real** - Ve estadísticas, rendimiento y estado mientras juegas
-   **🔧 Gestión automática de recursos** - El bot optimiza y gestiona assets dinámicamente
-   **💬 Comunicación Socket.IO** - Conecta tu Unity con servidores externos sin código complejo
-   **📈 Health Monitoring** - Detecta problemas antes que rompan tu proyecto
-   **🎯 Sistema de triggers** - Automatiza acciones cuando pasen eventos específicos

### 🚀 Super fácil de usar:

1.  Arrastra `ProserpinaMonoBehaviour` a cualquier GameObject
2.  Configura la URL del servidor
3.  ¡Listo! Tu Unity ya tiene superpoderes

**Perfecto para**: Prototipado rápido, debugging avanzado, integración con herramientas externas, y monitoreo de proyectos complejos.

*¡No más esperar a programadores para conectar Unity con el mundo exterior!*

## 🤖 Descripción
Implementación en C# para Unity del ProserpinaBot, basado en el comportamiento original del `state-machine-mcp-driver`.

## 🎯 Funcionalidades

### Core Features
- **Socket.IO Client** - Conectividad con servidor AlephScript
- **Room Management** - Gestión de salas de comunicación
- **Trigger System** - Sistema de triggers automáticos
- **Health Monitoring** - Monitoreo de estado del sistema
- **Event Handling** - Manejo completo de eventos
- **MCP Integration** - Integración con servidores MCP

### DevOps Features
- **Server Status** - Monitoreo de estado de servidores
- **Resource Management** - Gestión de recursos dinámicos
- **Plugin System** - Sistema de plugins modular
- **Live Game State** - Estado del juego en tiempo real
- **Runtime Statistics** - Estadísticas del runtime

## 🏗️ Arquitectura

```
ProserpinaBot/
├── Core/
│   ├── SocketClient.cs          # Cliente Socket.IO base
│   ├── AlephScriptClient.cs     # Cliente AlephScript extendido
│   └── ProserpinaBot.cs         # Bot principal
├── DevOps/
│   ├── DevOpsServer.cs          # Servidor DevOps
│   ├── HealthMonitor.cs         # Monitor de salud
│   └── ResourceManager.cs       # Gestor de recursos
├── MCP/
│   ├── MCPAdapter.cs            # Adaptador MCP
│   └── MCPServerConnection.cs   # Conexión MCP
├── Utils/
│   ├── Logger.cs                # Sistema de logging
│   └── HashGenerator.cs         # Generador de hashes
└── Unity/
    ├── ProserpinaMonoBehaviour.cs # Component Unity
    └── UnitySocketManager.cs      # Gestor Unity Socket
```

## 🚀 Uso

### Configuración Básica
```csharp
// Crear ProserpinaBot
var proserpina = new ProserpinaBot("ProserpinaBot_Unity");

// Configurar conexión
proserpina.Configure(new ProserpinaConfig
{
    ServerUrl = "http://localhost:3000",
    Namespace = "/runtime",
    AutoConnect = true,
    Features = new[] { "DevOps_Operations", "MCP_Server_Control" }
});

// Inicializar
await proserpina.InitializeAsync();
```

### Como Component Unity
```csharp
// Agregar ProserpinaMonoBehaviour a un GameObject
var proserpina = gameObject.AddComponent<ProserpinaMonoBehaviour>();
proserpina.Initialize();
```

## 🔧 Dependencias

### Unity Packages Requeridos
- **Unity Socket.IO Client** (desde Package Manager)
- **Newtonsoft.Json** (para serialización)
- **Unity WebRequest** (para HTTP requests)

### NuGet Packages
- `SocketIOClient` (para .NET Socket.IO)
- `Newtonsoft.Json` (JSON handling)

## 📁 Estructura de Files

Cada archivo mantiene la funcionalidad exacta del original TypeScript pero adaptada a C# y Unity.

## 🎮 Integración Unity

El bot se integra perfectamente con Unity a través de:
- **MonoBehaviour Component** - Para uso en GameObjects
- **ScriptableObject Config** - Para configuraciones persistentes  
- **Unity Events** - Para comunicación con otros sistemas
- **Coroutines** - Para operaciones asíncronas

## 🔍 Logging y Debug

Sistema de logging integrado compatible con Unity Console y archivos de log externos.

## ⚡ Performance

Optimizado para Unity con:
- **Async/Await patterns**
- **Unity JobSystem integration**
- **Memory pool para eventos**
- **Lazy loading de resources**
