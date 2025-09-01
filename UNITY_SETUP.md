# Unity Installation and Setup Guide

## 📦 Installation

### Method 1: Unity Package Manager (Recommended)

1. Open Unity Package Manager (`Window > Package Manager`)
2. Click the `+` button in the top-left corner
3. Select `Add package from disk...`
4. Navigate to the `aleph-unity-bot` folder and select `package.json`
5. Unity will import the package automatically

### Method 2: Manual Installation

1. Copy the entire `aleph-unity-bot` folder to your Unity project's `Packages` folder
2. Unity will automatically detect and import the package

## 🚀 Quick Start

### 1. Basic Setup

```csharp
// Create a GameObject and add ProserpinaMonoBehaviour
var proserpinaObject = new GameObject("ProserpinaBot");
var proserpina = proserpinaObject.AddComponent<ProserpinaMonoBehaviour>();

// Initialize
proserpina.Initialize();
```

### 2. Using ScriptableObject Configuration

1. Right-click in Project window
2. Go to `Create > ProserpinaBot > Configuration`
3. Configure the settings in the inspector
4. Assign to ProserpinaMonoBehaviour component

### 3. Prefab Setup

1. Create an empty GameObject
2. Add `ProserpinaMonoBehaviour` component
3. Configure the settings in the inspector
4. Save as prefab for reuse

## 🔧 Configuration

### Basic Configuration

```csharp
var config = new ProserpinaConfig
{
    name = "MyBot",
    url = "http://localhost:3000",
    namespaceString = "/runtime",
    autoConnect = true
};

proserpina.UpdateConfiguration(config);
```

### MCP Servers Configuration

```csharp
config.mcpServers.Add(new MCPServerConfig
{
    id = "my-mcp-server",
    name = "My MCP Server",
    url = "http://localhost:3001",
    timeout = 5000,
    maxRetries = 3
});
```

## 🎮 Unity Integration

### Events

```csharp
// Subscribe to Unity Events in inspector or code
proserpina.unityEvents.OnConnected.AddListener(() => {
    Debug.Log("ProserpinaBot connected!");
});

proserpina.unityEvents.OnServerHealthChanged.AddListener((serverId, isHealthy) => {
    Debug.Log($"Server {serverId} is {(isHealthy ? "healthy" : "unhealthy")}");
});
```

### UI Integration

```csharp
// Connect UI buttons to ProserpinaBot functions
connectButton.onClick.AddListener(() => proserpina.Connect());
disconnectButton.onClick.AddListener(() => proserpina.Disconnect());
startSystemButton.onClick.AddListener(() => proserpina.StartSystem());
```

### Runtime Operations

```csharp
// Check status
if (proserpina.IsConnected)
{
    // Execute MCP tool
    var result = proserpina.ExecuteMCPTool("xplus1-mcp-machine", "get_x_status", "{}");
    
    // Get game state
    var gameState = proserpina.GetLiveGameStateJson();
    
    // Get health summary
    var health = proserpina.GetMCPHealthSummary();
}
```

## 📱 Platform Considerations

### Windows
- Full support for all features
- Socket.IO requires additional implementation

### macOS
- Full support for all features
- Same Socket.IO requirements as Windows

### Linux
- Full support for all features
- Tested on Ubuntu 20.04+

### WebGL
- Limited support (no Socket.IO)
- HTTP-only MCP connections
- Some features may be restricted

### Mobile (iOS/Android)
- Core functionality supported
- Network permissions required
- Performance optimizations recommended

## 🔍 Debugging

### Enable Debug Logging

```csharp
// In ProserpinaMonoBehaviour inspector
enableDebugLogs = true;
minimumLogLevel = Logger.LogLevel.Verbose;
```

### Console Commands

```csharp
// Use context menu items in inspector for quick testing
[ContextMenu("Test Connection")]
void TestConnection() => proserpina.Connect();
```

### Performance Monitoring

```csharp
// Access performance statistics
var stats = proserpina.Bot?.GetRuntimeStatistics();
Debug.Log(JsonUtility.ToJson(stats, true));
```

## ⚠️ Troubleshooting

### Common Issues

1. **"ProserpinaBot not initialized"**
   - Ensure `Initialize()` is called before other operations
   - Check that the component is properly configured

2. **"MCP Adapter not available"**
   - Verify MCP server configurations
   - Check network connectivity
   - Ensure servers are running

3. **"Cannot connect to AlephScript server"**
   - Verify server URL and port
   - Check firewall settings
   - Ensure AlephScript server is running

4. **Unity console errors**
   - Check dependencies are installed
   - Verify Unity version compatibility
   - Review error logs for specific issues

### Performance Issues

1. **High memory usage**
   - Reduce health check frequency
   - Limit resource update intervals
   - Enable resource cleanup

2. **Connection timeouts**
   - Increase timeout values
   - Check network stability
   - Reduce concurrent connections

### Debug Tools

```csharp
// Get detailed bot status
var status = proserpina.GetBotStatus();
Debug.Log(status);

// Monitor health in real-time
proserpina.unityEvents.OnServerHealthChanged.AddListener((server, health) => {
    Debug.Log($"Health Update: {server} = {health}");
});
```

## 📚 Additional Resources

- [API Documentation](./API_DOCUMENTATION.md)
- [Configuration Reference](./CONFIGURATION_REFERENCE.md)
- [Performance Guide](./PERFORMANCE_GUIDE.md)
- [Examples](./Scripts/Examples/)

## 🆘 Support

For issues and questions:
1. Check the [Troubleshooting](#troubleshooting) section
2. Review the [Examples](./Scripts/Examples/) for reference implementations
3. Open an issue on the GitHub repository
4. Consult the API documentation
