# ProserpinaBot Unity - Usage Examples

## 🎯 Basic Examples

### 1. Simple Connection

```csharp
using UnityEngine;
using ProserpinaBot.Unity;

public class SimpleConnection : MonoBehaviour
{
    [SerializeField] private ProserpinaMonoBehaviour proserpina;

    void Start()
    {
        // Configure
        var config = new ProserpinaConfig
        {
            name = "SimpleBot",
            url = "http://localhost:3000",
            autoConnect = true
        };
        
        proserpina.UpdateConfiguration(config);
        proserpina.Initialize();
    }
}
```

### 2. Event-Driven Integration

```csharp
using UnityEngine;
using ProserpinaBot.Unity;

public class EventDrivenBot : MonoBehaviour
{
    [SerializeField] private ProserpinaMonoBehaviour proserpina;
    [SerializeField] private UnityEngine.UI.Text statusText;

    void Start()
    {
        // Setup event handlers
        proserpina.unityEvents.OnConnected.AddListener(OnBotConnected);
        proserpina.unityEvents.OnDisconnected.AddListener(OnBotDisconnected);
        proserpina.unityEvents.OnServerHealthChanged.AddListener(OnHealthChanged);
        
        proserpina.Initialize();
    }

    private void OnBotConnected()
    {
        statusText.text = "✅ Connected to AlephScript";
        Debug.Log("ProserpinaBot connected successfully!");
    }

    private void OnBotDisconnected()
    {
        statusText.text = "❌ Disconnected";
        Debug.Log("ProserpinaBot disconnected");
    }

    private void OnHealthChanged(string serverId, bool isHealthy)
    {
        Debug.Log($"Server {serverId}: {(isHealthy ? "Healthy" : "Unhealthy")}");
    }
}
```

## 🛠️ DevOps Examples

### 3. System Control Dashboard

```csharp
using UnityEngine;
using UnityEngine.UI;
using ProserpinaBot.Unity;

public class DevOpsDashboard : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Button startSystemBtn;
    [SerializeField] private Button openConsoleBtn;
    [SerializeField] private Button healthCheckBtn;
    [SerializeField] private Text systemStatusText;
    [SerializeField] private Text healthStatusText;

    [Header("ProserpinaBot")]
    [SerializeField] private ProserpinaMonoBehaviour proserpina;

    void Start()
    {
        SetupUI();
        SetupBot();
    }

    private void SetupUI()
    {
        startSystemBtn.onClick.AddListener(StartSystem);
        openConsoleBtn.onClick.AddListener(OpenWebConsole);
        healthCheckBtn.onClick.AddListener(CheckHealth);
    }

    private void SetupBot()
    {
        // Configure for DevOps operations
        var config = new ProserpinaConfig
        {
            name = "DevOpsBot",
            url = "http://localhost:3000",
            enableHealthMonitoring = true,
            enableResourceManagement = true,
            healthCheckInterval = 10f
        };

        proserpina.UpdateConfiguration(config);
        proserpina.Initialize();

        // Setup event handlers
        proserpina.unityEvents.OnGameStateChanged.AddListener(OnSystemStateChanged);
        proserpina.unityEvents.OnServerHealthChanged.AddListener(OnServerHealthChanged);
    }

    private void StartSystem()
    {
        proserpina.StartSystem();
        systemStatusText.text = "🚀 Starting system...";
    }

    private void OpenWebConsole()
    {
        proserpina.OpenWebConsole(8080);
        systemStatusText.text = "🌐 Opening web console...";
    }

    private void CheckHealth()
    {
        var healthSummary = proserpina.GetMCPHealthSummary();
        healthStatusText.text = $"Health: {healthSummary}";
    }

    private void OnSystemStateChanged(string state)
    {
        systemStatusText.text = $"System: {state}";
    }

    private void OnServerHealthChanged(string serverId, bool isHealthy)
    {
        var status = isHealthy ? "✅" : "❌";
        Debug.Log($"{status} {serverId}");
    }
}
```

### 4. Automated Health Monitoring

```csharp
using System.Collections;
using UnityEngine;
using ProserpinaBot.Unity;

public class HealthMonitor : MonoBehaviour
{
    [SerializeField] private ProserpinaMonoBehaviour proserpina;
    [SerializeField] private float monitoringInterval = 30f;
    [SerializeField] private UnityEngine.UI.Image healthIndicator;
    
    private Coroutine monitoringCoroutine;

    void Start()
    {
        SetupBot();
        StartMonitoring();
    }

    private void SetupBot()
    {
        proserpina.Initialize();
        proserpina.unityEvents.OnBotInitialized.AddListener(OnBotReady);
    }

    private void OnBotReady()
    {
        Debug.Log("Health monitoring bot ready");
    }

    private void StartMonitoring()
    {
        if (monitoringCoroutine != null)
            StopCoroutine(monitoringCoroutine);
            
        monitoringCoroutine = StartCoroutine(MonitoringLoop());
    }

    private IEnumerator MonitoringLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(monitoringInterval);
            
            if (proserpina.IsInitialized)
            {
                PerformHealthCheck();
            }
        }
    }

    private void PerformHealthCheck()
    {
        var healthSummary = proserpina.GetMCPHealthSummary();
        Debug.Log($"Health Check: {healthSummary}");
        
        // Update visual indicator
        var isHealthy = healthSummary.Contains("healthy");
        healthIndicator.color = isHealthy ? Color.green : Color.red;
    }

    void OnDestroy()
    {
        if (monitoringCoroutine != null)
            StopCoroutine(monitoringCoroutine);
    }
}
```

## 🌐 MCP Integration Examples

### 5. MCP Tool Execution

```csharp
using System.Collections;
using UnityEngine;
using ProserpinaBot.Unity;

public class MCPToolExecutor : MonoBehaviour
{
    [SerializeField] private ProserpinaMonoBehaviour proserpina;
    [SerializeField] private UnityEngine.UI.Text outputText;

    void Start()
    {
        proserpina.Initialize();
        proserpina.unityEvents.OnBotInitialized.AddListener(OnBotReady);
    }

    private void OnBotReady()
    {
        StartCoroutine(ExecuteMCPTools());
    }

    private IEnumerator ExecuteMCPTools()
    {
        yield return new WaitForSeconds(2f); // Wait for connection

        // Execute various MCP tools
        ExecuteToolWithOutput("xplus1-mcp-machine", "get_x_status");
        yield return new WaitForSeconds(1f);

        ExecuteToolWithOutput("xplus1-mcp-machine", "get_full_game_state");
        yield return new WaitForSeconds(1f);

        ExecuteToolWithOutput("wiki-mcp-browser", "get_server_status");
    }

    private void ExecuteToolWithOutput(string serverId, string toolName)
    {
        try
        {
            var result = proserpina.ExecuteMCPTool(serverId, toolName, "{}");
            outputText.text += $"\n{toolName}: {result}";
            Debug.Log($"MCP Tool {toolName} result: {result}");
        }
        catch (System.Exception ex)
        {
            outputText.text += $"\n{toolName}: Error - {ex.Message}";
            Debug.LogError($"MCP Tool {toolName} failed: {ex.Message}");
        }
    }
}
```

### 6. Dynamic Resource Management

```csharp
using System.Collections;
using UnityEngine;
using ProserpinaBot.Unity;

public class ResourceManager : MonoBehaviour
{
    [SerializeField] private ProserpinaMonoBehaviour proserpina;
    [SerializeField] private UnityEngine.UI.Text gameStateText;
    [SerializeField] private UnityEngine.UI.Text runtimeStatsText;

    void Start()
    {
        proserpina.Initialize();
        proserpina.unityEvents.OnResourceUpdated.AddListener(OnResourceUpdated);
        
        StartCoroutine(UpdateResourcesLoop());
    }

    private IEnumerator UpdateResourcesLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(5f);
            
            if (proserpina.IsInitialized)
            {
                UpdateGameStateDisplay();
                UpdateRuntimeStatsDisplay();
            }
        }
    }

    private void UpdateGameStateDisplay()
    {
        var gameStateJson = proserpina.GetLiveGameStateJson();
        gameStateText.text = $"Game State:\n{gameStateJson}";
    }

    private void UpdateRuntimeStatsDisplay()
    {
        var runtimeStatsJson = proserpina.GetRuntimeStatisticsJson();
        runtimeStatsText.text = $"Runtime Stats:\n{runtimeStatsJson}";
    }

    private void OnResourceUpdated(string resourceId)
    {
        Debug.Log($"Resource updated: {resourceId}");
        
        // Handle specific resource updates
        switch (resourceId)
        {
            case "live-game-state":
                UpdateGameStateDisplay();
                break;
            case "runtime-stats":
                UpdateRuntimeStatsDisplay();
                break;
        }
    }
}
```

## 🎮 Game Integration Examples

### 7. Game State Synchronization

```csharp
using UnityEngine;
using ProserpinaBot.Unity;

public class GameStateSync : MonoBehaviour
{
    [SerializeField] private ProserpinaMonoBehaviour proserpina;
    [SerializeField] private GameObject player;
    [SerializeField] private UnityEngine.UI.Slider healthSlider;

    private bool isGameConnected = false;

    void Start()
    {
        proserpina.Initialize();
        proserpina.unityEvents.OnGameStateChanged.AddListener(OnGameStateChanged);
    }

    void Update()
    {
        if (isGameConnected && proserpina.IsInitialized)
        {
            // Sync game state periodically
            SyncGameState();
        }
    }

    private void SyncGameState()
    {
        // Get current game state from ProserpinaBot
        var gameStateJson = proserpina.GetLiveGameStateJson();
        
        // Parse and apply to Unity game objects
        try
        {
            var gameState = JsonUtility.FromJson<GameStateData>(gameStateJson);
            
            if (gameState != null)
            {
                // Update player position, health, etc.
                UpdatePlayerFromGameState(gameState);
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"Failed to sync game state: {ex.Message}");
        }
    }

    private void UpdatePlayerFromGameState(GameStateData gameState)
    {
        // Example: Update player health
        if (healthSlider != null && gameState.playerHealth >= 0)
        {
            healthSlider.value = gameState.playerHealth / 100f;
        }

        // Example: Update player position
        if (player != null && gameState.playerPosition != Vector3.zero)
        {
            player.transform.position = gameState.playerPosition;
        }
    }

    private void OnGameStateChanged(string stateData)
    {
        Debug.Log($"Game state changed: {stateData}");
        isGameConnected = true;
    }

    [System.Serializable]
    public class GameStateData
    {
        public float playerHealth;
        public Vector3 playerPosition;
        public string gamePhase;
    }
}
```

### 8. Custom Prompt System

```csharp
using UnityEngine;
using ProserpinaBot.Unity;

public class CustomPromptManager : MonoBehaviour
{
    [SerializeField] private ProserpinaMonoBehaviour proserpina;
    [SerializeField] private UnityEngine.UI.InputField promptInput;
    [SerializeField] private UnityEngine.UI.Button addPromptBtn;

    void Start()
    {
        proserpina.Initialize();
        addPromptBtn.onClick.AddListener(AddCustomPrompt);
        
        // Add some default prompts
        AddDefaultPrompts();
    }

    private void AddDefaultPrompts()
    {
        proserpina.AddCustomPrompt(
            "unity-status",
            "Unity Game Status",
            "Report the current status of the Unity game including FPS, memory usage, and active GameObjects.",
            "unity"
        );

        proserpina.AddCustomPrompt(
            "player-stats",
            "Player Statistics",
            "Display player statistics including score, level, health, and achievements.",
            "gameplay"
        );
    }

    private void AddCustomPrompt()
    {
        var promptText = promptInput.text;
        if (!string.IsNullOrEmpty(promptText))
        {
            var promptId = $"custom-{System.DateTime.Now.Ticks}";
            
            proserpina.AddCustomPrompt(
                promptId,
                "Custom Prompt",
                promptText,
                "user-generated"
            );

            promptInput.text = "";
            Debug.Log($"Added custom prompt: {promptId}");
        }
    }
}
```

## 🔧 Advanced Configuration Examples

### 9. ScriptableObject Configuration

```csharp
// Create a custom configuration preset
[CreateAssetMenu(fileName = "MyBotPreset", menuName = "ProserpinaBot/My Custom Preset")]
public class MyCustomPreset : ProserpinaPresetSO
{
    [Header("Custom Settings")]
    [SerializeField] private bool enableCustomFeatures = true;
    [SerializeField] private string customApiKey = "";

    public override ProserpinaConfig CreateRuntimeConfig()
    {
        var config = base.CreateRuntimeConfig();
        
        // Add custom modifications
        if (enableCustomFeatures)
        {
            config.features.Add("Custom_Features");
        }

        if (!string.IsNullOrEmpty(customApiKey))
        {
            config.mcpServers.ForEach(server => 
                server.customSettings["apiKey"] = customApiKey
            );
        }

        return config;
    }
}
```

### 10. Runtime Configuration Updates

```csharp
using UnityEngine;
using ProserpinaBot.Unity;

public class RuntimeConfigManager : MonoBehaviour
{
    [SerializeField] private ProserpinaMonoBehaviour proserpina;
    [SerializeField] private UnityEngine.UI.InputField serverUrlInput;
    [SerializeField] private UnityEngine.UI.Toggle autoConnectToggle;
    [SerializeField] private UnityEngine.UI.Button updateConfigBtn;

    void Start()
    {
        updateConfigBtn.onClick.AddListener(UpdateConfiguration);
        LoadCurrentConfig();
    }

    private void LoadCurrentConfig()
    {
        var config = proserpina.Config;
        if (config != null)
        {
            serverUrlInput.text = config.url;
            autoConnectToggle.isOn = config.autoConnect;
        }
    }

    private void UpdateConfiguration()
    {
        var currentConfig = proserpina.Config ?? new ProserpinaConfig();
        
        // Update configuration from UI
        currentConfig.url = serverUrlInput.text;
        currentConfig.autoConnect = autoConnectToggle.isOn;
        
        // Apply new configuration
        proserpina.UpdateConfiguration(currentConfig);
        
        Debug.Log("Configuration updated");
    }
}
```

## 📊 Performance Monitoring Examples

### 11. Performance Dashboard

```csharp
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using ProserpinaBot.Unity;

public class PerformanceDashboard : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Text fpsText;
    [SerializeField] private Text memoryText;
    [SerializeField] private Text connectionText;
    [SerializeField] private Text mcpStatsText;

    [Header("ProserpinaBot")]
    [SerializeField] private ProserpinaMonoBehaviour proserpina;

    private float deltaTime = 0f;

    void Start()
    {
        proserpina.Initialize();
        StartCoroutine(UpdatePerformanceStats());
    }

    void Update()
    {
        deltaTime += (Time.unscaledDeltaTime - deltaTime) * 0.1f;
    }

    private IEnumerator UpdatePerformanceStats()
    {
        while (true)
        {
            UpdateFPS();
            UpdateMemoryUsage();
            UpdateConnectionStats();
            UpdateMCPStats();
            
            yield return new WaitForSeconds(1f);
        }
    }

    private void UpdateFPS()
    {
        float fps = 1.0f / deltaTime;
        fpsText.text = $"FPS: {Mathf.Ceil(fps)}";
    }

    private void UpdateMemoryUsage()
    {
        float memory = System.GC.GetTotalMemory(false) / (1024f * 1024f);
        memoryText.text = $"Memory: {memory:F1} MB";
    }

    private void UpdateConnectionStats()
    {
        if (proserpina.IsInitialized)
        {
            var status = proserpina.IsConnected ? "Connected" : "Disconnected";
            connectionText.text = $"Status: {status}";
        }
        else
        {
            connectionText.text = "Status: Not Initialized";
        }
    }

    private void UpdateMCPStats()
    {
        if (proserpina.IsInitialized)
        {
            var healthSummary = proserpina.GetMCPHealthSummary();
            mcpStatsText.text = $"MCP: {healthSummary}";
        }
        else
        {
            mcpStatsText.text = "MCP: Not Available";
        }
    }
}
```

These examples demonstrate the versatility and power of ProserpinaBot Unity integration, showing how it can be used for DevOps automation, game state management, health monitoring, and much more.
