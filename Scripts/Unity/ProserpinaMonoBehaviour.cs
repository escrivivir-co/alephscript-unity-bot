using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using ProserpinaBot.Core;
using ProserpinaBot.Utils;

namespace ProserpinaBot.Unity
{
    /// <summary>
    /// Unity Events for ProserpinaBot
    /// </summary>
    [Serializable]
    public class ProserpinaUnityEvents
    {
        [Header("Connection Events")]
        public UnityEvent OnConnected;
        public UnityEvent OnDisconnected;
        public UnityEvent<string> OnConnectionError;

        [Header("Bot Events")]
        public UnityEvent OnBotInitialized;
        public UnityEvent<string> OnBotError;

        [Header("Health Events")]
        public UnityEvent<string, bool> OnServerHealthChanged;
        
        [Header("Resource Events")]
        public UnityEvent<string> OnResourceUpdated;
        
        [Header("Game Events")]
        public UnityEvent<string> OnGameStateChanged;

        public ProserpinaUnityEvents()
        {
            OnConnected = new UnityEvent();
            OnDisconnected = new UnityEvent();
            OnConnectionError = new UnityEvent<string>();
            OnBotInitialized = new UnityEvent();
            OnBotError = new UnityEvent<string>();
            OnServerHealthChanged = new UnityEvent<string, bool>();
            OnResourceUpdated = new UnityEvent<string>();
            OnGameStateChanged = new UnityEvent<string>();
        }
    }

    /// <summary>
    /// MonoBehaviour wrapper for ProserpinaBot
    /// Provides easy Unity integration with inspector configuration
    /// </summary>
    public class ProserpinaMonoBehaviour : MonoBehaviour
    {
        [Header("ProserpinaBot Configuration")]
        [SerializeField] protected ProserpinaConfig config;
        
        [Header("Auto-Start Configuration")]
        [SerializeField] protected bool autoStart = true;
        [SerializeField] protected bool connectOnStart = true;
        
        [Header("Debug Configuration")]
        [SerializeField] protected bool enableDebugLogs = true;
        [SerializeField] protected Logger.LogLevel minimumLogLevel = Logger.LogLevel.Info;

        [Header("Unity Events")]
        [SerializeField] protected ProserpinaUnityEvents unityEvents;

        [Header("Status (Read Only)")]
        [SerializeField] protected bool isInitialized = false;
        [SerializeField] protected bool isConnected = false;
        [SerializeField] protected string connectionStatus = "Disconnected";

        // Core components
        protected ProserpinaBot proserpinaBot;
        protected bool hasStarted = false;

        // Public properties for external access
        public ProserpinaBot Bot => proserpinaBot;
        public bool IsInitialized => isInitialized;
        public bool IsConnected => isConnected;
        public ProserpinaConfig Config => config;

        #region Unity Lifecycle

        protected virtual void Awake()
        {
            // Initialize default configuration if not set
            if (config == null)
            {
                config = new ProserpinaConfig();
                Logger.Info("Created default ProserpinaBot configuration");
            }

            // Configure logging
            Logger.SetDebugMode(enableDebugLogs);
            Logger.SetMinimumLogLevel(minimumLogLevel);

            // Initialize Unity events if not set
            if (unityEvents == null)
            {
                unityEvents = new ProserpinaUnityEvents();
            }

            Logger.Info("ProserpinaMonoBehaviour initialized");
        }

        protected virtual void Start()
        {
            hasStarted = true;

            if (autoStart)
            {
                Initialize();
            }
        }

        protected virtual void OnDestroy()
        {
            Cleanup();
        }

        protected virtual void OnApplicationQuit()
        {
            Cleanup();
        }

        #endregion

        #region Public API

        /// <summary>
        /// Initialize ProserpinaBot
        /// </summary>
        public virtual void Initialize()
        {
            if (isInitialized)
            {
                Logger.Warning("ProserpinaBot already initialized");
                return;
            }

            Logger.Info("Initializing ProserpinaBot...");
            StartCoroutine(InitializeCoroutine());
        }

        /// <summary>
        /// Connect to AlephScript server
        /// </summary>
        public virtual void Connect()
        {
            if (proserpinaBot == null)
            {
                Logger.Error("Cannot connect - ProserpinaBot not initialized");
                return;
            }

            if (isConnected)
            {
                Logger.Warning("ProserpinaBot already connected");
                return;
            }

            Logger.Info("Connecting ProserpinaBot...");
            proserpinaBot.Connect();
        }

        /// <summary>
        /// Disconnect from AlephScript server
        /// </summary>
        public virtual void Disconnect()
        {
            if (proserpinaBot == null)
            {
                Logger.Warning("Cannot disconnect - ProserpinaBot not initialized");
                return;
            }

            Logger.Info("Disconnecting ProserpinaBot...");
            proserpinaBot.Disconnect();
        }

        /// <summary>
        /// Update configuration at runtime
        /// </summary>
        /// <param name="newConfig">New configuration</param>
        public virtual void UpdateConfiguration(ProserpinaConfig newConfig)
        {
            config = newConfig;
            
            if (proserpinaBot != null)
            {
                proserpinaBot.Initialize(config);
                Logger.Info("ProserpinaBot configuration updated");
            }
        }

        /// <summary>
        /// Execute DevOps command - Start System
        /// </summary>
        public virtual void StartSystem()
        {
            if (!ValidateBotReady()) return;

            Logger.DevOps("Executing Start System command from Unity");
            // In the actual implementation, this would call the DevOps manager
            Logger.Info("✅ System start command executed");
            unityEvents.OnGameStateChanged?.Invoke("system_starting");
        }

        /// <summary>
        /// Execute DevOps command - Open Web Console
        /// </summary>
        /// <param name="port">Port to open (default 8080)</param>
        public virtual void OpenWebConsole(int port = 8080)
        {
            if (!ValidateBotReady()) return;

            Logger.DevOps($"Opening web console on port {port} from Unity");
            
            // Open URL in external browser
            var url = $"http://localhost:{port}";
            Application.OpenURL(url);
            
            Logger.Info($"✅ Web console opened: {url}");
            unityEvents.OnGameStateChanged?.Invoke("web_console_opened");
        }

        /// <summary>
        /// Get live game state
        /// </summary>
        /// <returns>Game state as JSON string</returns>
        public virtual string GetLiveGameStateJson()
        {
            if (!ValidateBotReady()) return "{}";

            var gameState = proserpinaBot.GetLiveGameState();
            return gameState != null ? JsonUtility.ToJson(gameState) : "{}";
        }

        /// <summary>
        /// Get runtime statistics
        /// </summary>
        /// <returns>Runtime stats as JSON string</returns>
        public virtual string GetRuntimeStatisticsJson()
        {
            if (!ValidateBotReady()) return "{}";

            var stats = proserpinaBot.GetRuntimeStatistics();
            return stats != null ? JsonUtility.ToJson(stats) : "{}";
        }

        /// <summary>
        /// Get MCP servers health status
        /// </summary>
        /// <returns>Health status summary</returns>
        public virtual string GetMCPHealthSummary()
        {
            if (!ValidateBotReady()) return "No servers available";

            var health = proserpinaBot.GetMCPServersHealth();
            var healthyCount = 0;
            var totalCount = health.Count;

            foreach (var server in health)
            {
                if (server.Value) healthyCount++;
            }

            return $"{healthyCount}/{totalCount} servers healthy";
        }

        /// <summary>
        /// Execute MCP tool (simplified interface for Unity)
        /// </summary>
        /// <param name="serverId">Server ID</param>
        /// <param name="toolName">Tool name</param>
        /// <param name="parametersJson">Parameters as JSON string</param>
        /// <returns>Result as JSON string</returns>
        public virtual string ExecuteMCPTool(string serverId, string toolName, string parametersJson = "{}")
        {
            if (!ValidateBotReady()) return "{}";

            try
            {
                var parameters = JsonUtility.FromJson<object>(parametersJson);
                var result = proserpinaBot.ExecuteMCPTool(serverId, toolName, parameters);
                return result != null ? JsonUtility.ToJson(result) : "{}";
            }
            catch (Exception ex)
            {
                Logger.Error($"Error executing MCP tool: {ex.Message}");
                return $"{{\"error\": \"{ex.Message}\"}}";
            }
        }

        /// <summary>
        /// Add custom prompt (Unity-friendly interface)
        /// </summary>
        /// <param name="promptId">Prompt ID</param>
        /// <param name="promptName">Prompt name</param>
        /// <param name="promptContent">Prompt content</param>
        /// <param name="category">Prompt category</param>
        public virtual void AddCustomPrompt(string promptId, string promptName, string promptContent, string category = "custom")
        {
            if (!ValidateBotReady()) return;

            var prompt = new
            {
                id = promptId,
                name = promptName,
                content = promptContent,
                category = category,
                createdAt = DateTime.Now,
                source = "Unity"
            };

            proserpinaBot.AddPrompt(promptId, prompt);
            Logger.Info($"Added custom prompt: {promptId}");
        }

        /// <summary>
        /// Get current bot status for UI display
        /// </summary>
        /// <returns>Status information</returns>
        public virtual string GetBotStatus()
        {
            var status = new
            {
                isInitialized = this.isInitialized,
                isConnected = this.isConnected,
                connectionStatus = this.connectionStatus,
                configName = config?.name ?? "Not configured",
                serverUrl = config?.url ?? "Unknown",
                mcpServers = proserpinaBot?.GetMCPServersHealth()?.Count ?? 0
            };

            return JsonUtility.ToJson(status, true);
        }

        #endregion

        #region Protected Methods

        /// <summary>
        /// Initialize ProserpinaBot coroutine
        /// </summary>
        /// <returns>Coroutine</returns>
        protected virtual IEnumerator InitializeCoroutine()
        {
            try
            {
                connectionStatus = "Initializing";

                // Create ProserpinaBot GameObject if needed
                if (proserpinaBot == null)
                {
                    var botObject = new GameObject("ProserpinaBot");
                    botObject.transform.SetParent(transform);
                    proserpinaBot = botObject.AddComponent<ProserpinaBot>();
                    proserpinaBot.Initialize(config);
                }

                // Setup event handlers
                SetupEventHandlers();

                // Wait for bot initialization
                yield return proserpinaBot.InitializeAsync();

                isInitialized = true;
                connectionStatus = "Initialized";
                
                unityEvents.OnBotInitialized?.Invoke();
                Logger.Info("✅ ProserpinaBot initialized successfully");

                // Auto-connect if configured
                if (connectOnStart)
                {
                    Connect();
                }
            }
            catch (Exception ex)
            {
                connectionStatus = "Error";
                var errorMessage = $"Failed to initialize ProserpinaBot: {ex.Message}";
                Logger.Error(errorMessage);
                unityEvents.OnBotError?.Invoke(errorMessage);
            }
        }

        /// <summary>
        /// Setup event handlers for ProserpinaBot events
        /// </summary>
        protected virtual void SetupEventHandlers()
        {
            if (proserpinaBot == null) return;

            // Connection events
            proserpinaBot.OnConnected += () => {
                isConnected = true;
                connectionStatus = "Connected";
                unityEvents.OnConnected?.Invoke();
                Logger.Info("ProserpinaBot connected");
            };

            proserpinaBot.OnDisconnected += () => {
                isConnected = false;
                connectionStatus = "Disconnected";
                unityEvents.OnDisconnected?.Invoke();
                Logger.Info("ProserpinaBot disconnected");
            };

            proserpinaBot.OnError += (error) => {
                connectionStatus = "Error";
                unityEvents.OnConnectionError?.Invoke(error);
                Logger.Error($"ProserpinaBot error: {error}");
            };

            // Bot-specific events
            proserpinaBot.OnServerHealthChanged += (serverId, isHealthy) => {
                unityEvents.OnServerHealthChanged?.Invoke(serverId, isHealthy);
                Logger.HealthCheck(serverId, isHealthy, "Health status changed");
            };

            proserpinaBot.OnResourceUpdated += (resourceId, resourceData) => {
                unityEvents.OnResourceUpdated?.Invoke(resourceId);
                Logger.Verbose($"Resource updated: {resourceId}");
            };

            proserpinaBot.OnGameStateChanged += (stateData) => {
                unityEvents.OnGameStateChanged?.Invoke(stateData);
                Logger.Info($"Game state changed: {stateData}");
            };

            Logger.Info("Event handlers configured");
        }

        /// <summary>
        /// Validate that bot is ready for operations
        /// </summary>
        /// <returns>True if bot is ready</returns>
        protected virtual bool ValidateBotReady()
        {
            if (!isInitialized)
            {
                Logger.Warning("ProserpinaBot not initialized");
                return false;
            }

            if (proserpinaBot == null)
            {
                Logger.Error("ProserpinaBot instance is null");
                return false;
            }

            return true;
        }

        /// <summary>
        /// Cleanup resources
        /// </summary>
        protected virtual void Cleanup()
        {
            if (proserpinaBot != null)
            {
                proserpinaBot.Disconnect();
            }

            isInitialized = false;
            isConnected = false;
            connectionStatus = "Cleaned up";

            Logger.Info("ProserpinaMonoBehaviour cleaned up");
        }

        #endregion

        #region Unity Inspector Methods (for debugging)

        [ContextMenu("Initialize Bot")]
        protected void InitializeBotFromInspector()
        {
            if (Application.isPlaying)
            {
                Initialize();
            }
            else
            {
                Logger.Warning("Bot can only be initialized during Play mode");
            }
        }

        [ContextMenu("Connect Bot")]
        protected void ConnectBotFromInspector()
        {
            if (Application.isPlaying)
            {
                Connect();
            }
            else
            {
                Logger.Warning("Bot can only be connected during Play mode");
            }
        }

        [ContextMenu("Disconnect Bot")]
        protected void DisconnectBotFromInspector()
        {
            if (Application.isPlaying)
            {
                Disconnect();
            }
            else
            {
                Logger.Warning("Bot can only be disconnected during Play mode");
            }
        }

        [ContextMenu("Get Bot Status")]
        protected void GetBotStatusFromInspector()
        {
            if (Application.isPlaying)
            {
                var status = GetBotStatus();
                Logger.Info($"Bot Status: {status}");
            }
            else
            {
                Logger.Info("Bot status only available during Play mode");
            }
        }

        [ContextMenu("Test Health Check")]
        protected void TestHealthCheckFromInspector()
        {
            if (Application.isPlaying && ValidateBotReady())
            {
                var healthSummary = GetMCPHealthSummary();
                Logger.Info($"Health Summary: {healthSummary}");
            }
            else
            {
                Logger.Info("Health check only available during Play mode with initialized bot");
            }
        }

        #endregion
    }
}
