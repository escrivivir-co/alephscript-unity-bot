using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ProserpinaBot.Utils;
using ProserpinaBot.MCP;
using ProserpinaBot.DevOps;
using Newtonsoft.Json;

namespace ProserpinaBot.Core
{
    /// <summary>
    /// ProserpinaBot configuration
    /// </summary>
    [Serializable]
    public class ProserpinaConfig : AlephScriptConfig
    {
        [Header("ProserpinaBot Specific")]
        public List<string> devOpsFeatures = new List<string>
        {
            "DevOps_Operations",
            "MCP_Server_Control", 
            "Plugin_Management"
        };

        public List<MCPServerConfig> mcpServers = new List<MCPServerConfig>();
        public bool enableHealthMonitoring = true;
        public bool enableResourceManagement = true;
        public bool enablePluginSystem = true;
        public float healthCheckInterval = 30f;

        public ProserpinaConfig()
        {
            name = "ProserpinaBot_DevOps_MCP";
            features.AddRange(devOpsFeatures);
            
            // Add default MCP servers
            mcpServers.Add(new MCPServerConfig
            {
                id = "xplus1-mcp-machine",
                name = "X+1 MCP Machine",
                url = "http://localhost:3001",
                timeout = 5000,
                maxRetries = 2
            });
            
            mcpServers.Add(new MCPServerConfig
            {
                id = "wiki-mcp-browser", 
                name = "Wiki MCP Browser",
                url = "http://localhost:3002",
                timeout = 5000,
                maxRetries = 2
            });
            
            mcpServers.Add(new MCPServerConfig
            {
                id = "mcp-service-launcher",
                name = "MCP Service Launcher", 
                url = "http://localhost:3050",
                timeout = 5000,
                maxRetries = 2
            });
        }
    }

    /// <summary>
    /// Main ProserpinaBot implementation for Unity
    /// Equivalent to DevOpsServer.ts in TypeScript
    /// Provides DevOps automation and MCP integration capabilities
    /// </summary>
    public class ProserpinaBot : AlephScriptClient
    {
        [Header("ProserpinaBot Configuration")]
        [SerializeField] protected ProserpinaConfig proserpinaConfig;

        [Header("ProserpinaBot Components")]
        [SerializeField] protected bool isInitialized = false;

        // Core components
        protected MCPAdapter mcpAdapter;
        protected HealthMonitor healthMonitor;
        protected ResourceManager resourceManager;
        protected DevOpsManager devOpsManager;

        // Dynamic resources and state
        protected Dictionary<string, object> dynamicResources = new Dictionary<string, object>();
        protected Dictionary<string, object> prompts = new Dictionary<string, object>();
        protected Dictionary<string, bool> serverHealthStatus = new Dictionary<string, bool>();

        // Events
        public event Action<string, bool> OnServerHealthChanged;
        public event Action<string, object> OnResourceUpdated;
        public event Action<string> OnPromptAdded;
        public event Action<string, object> OnGameStateChanged;

        // Coroutines
        protected Coroutine healthCheckCoroutine;
        protected Coroutine resourceUpdateCoroutine;

        #region Unity Lifecycle

        protected override void Awake()
        {
            if (proserpinaConfig == null)
            {
                proserpinaConfig = new ProserpinaConfig();
            }

            // Set aleph config from proserpina config
            alephConfig = proserpinaConfig;
            
            base.Awake();
        }

        protected override void Start()
        {
            base.Start();
            
            // Initialize ProserpinaBot after base is ready
            StartCoroutine(InitializeAfterConnection());
        }

        protected override void OnDestroy()
        {
            Cleanup();
            base.OnDestroy();
        }

        #endregion

        #region Public API

        /// <summary>
        /// Initialize ProserpinaBot with configuration
        /// </summary>
        /// <param name="config">ProserpinaBot configuration</param>
        public virtual void Initialize(ProserpinaConfig config)
        {
            this.proserpinaConfig = config;
            base.Initialize(config);
        }

        /// <summary>
        /// Initialize ProserpinaBot asynchronously
        /// </summary>
        public virtual IEnumerator InitializeAsync()
        {
            if (isInitialized)
            {
                Logger.Warning("ProserpinaBot already initialized");
                yield break;
            }

            Logger.Info("Starting ProserpinaBot initialization...");

            // Wait for socket connection
            yield return new WaitUntil(() => isConnected);

            // Initialize core components
            yield return InitializeComponents();

            // Setup ProserpinaBot-specific functionality
            yield return SetupProserpinaBot();

            isInitialized = true;
            Logger.Info("✅ ProserpinaBot initialization completed");
        }

        /// <summary>
        /// Get current live game state
        /// </summary>
        /// <returns>Game state data</returns>
        public virtual object GetLiveGameState()
        {
            if (mcpAdapter == null) return null;
            
            return dynamicResources.ContainsKey("live-game-state") 
                ? dynamicResources["live-game-state"] 
                : null;
        }

        /// <summary>
        /// Get runtime statistics
        /// </summary>
        /// <returns>Runtime statistics data</returns>
        public virtual object GetRuntimeStatistics()
        {
            return dynamicResources.ContainsKey("runtime-stats")
                ? dynamicResources["runtime-stats"]
                : null;
        }

        /// <summary>
        /// Get MCP servers health status
        /// </summary>
        /// <returns>Health status of all MCP servers</returns>
        public virtual Dictionary<string, bool> GetMCPServersHealth()
        {
            return new Dictionary<string, bool>(serverHealthStatus);
        }

        /// <summary>
        /// Add a custom prompt
        /// </summary>
        /// <param name="id">Prompt ID</param>
        /// <param name="prompt">Prompt data</param>
        public virtual void AddPrompt(string id, object prompt)
        {
            prompts[id] = prompt;
            OnPromptAdded?.Invoke(id);
            Logger.Info($"Added prompt: {id}");
        }

        /// <summary>
        /// Get a prompt by ID
        /// </summary>
        /// <param name="id">Prompt ID</param>
        /// <returns>Prompt data or null</returns>
        public virtual object GetPrompt(string id)
        {
            return prompts.ContainsKey(id) ? prompts[id] : null;
        }

        /// <summary>
        /// Execute a tool on an MCP server
        /// </summary>
        /// <param name="serverId">MCP server ID</param>
        /// <param name="toolName">Tool name</param>
        /// <param name="parameters">Tool parameters</param>
        /// <returns>Tool execution result</returns>
        public virtual object ExecuteMCPTool(string serverId, string toolName, object parameters)
        {
            if (mcpAdapter == null)
            {
                Logger.Error("MCP Adapter not initialized");
                return null;
            }

            return mcpAdapter.ExecuteTool(serverId, toolName, parameters);
        }

        #endregion

        #region Protected Methods

        /// <summary>
        /// Initialize after socket connection is established
        /// </summary>
        /// <returns>Coroutine</returns>
        protected virtual IEnumerator InitializeAfterConnection()
        {
            // Wait for connection
            yield return new WaitUntil(() => isConnected);
            
            // Start async initialization
            yield return InitializeAsync();
        }

        /// <summary>
        /// Initialize core components
        /// </summary>
        /// <returns>Coroutine</returns>
        protected virtual IEnumerator InitializeComponents()
        {
            Logger.Info("Initializing core components...");

            // Initialize MCP Adapter
            if (proserpinaConfig.mcpServers.Count > 0)
            {
                mcpAdapter = gameObject.AddComponent<MCPAdapter>();
                mcpAdapter.Initialize(proserpinaConfig.mcpServers);
                yield return mcpAdapter.InitializeAsync();
                Logger.Info("✅ MCP Adapter initialized");
            }

            // Initialize Health Monitor
            if (proserpinaConfig.enableHealthMonitoring)
            {
                healthMonitor = gameObject.AddComponent<HealthMonitor>();
                healthMonitor.Initialize(mcpAdapter, proserpinaConfig.healthCheckInterval);
                healthMonitor.OnHealthStatusChanged += OnHealthStatusChanged;
                Logger.Info("✅ Health Monitor initialized");
            }

            // Initialize Resource Manager
            if (proserpinaConfig.enableResourceManagement)
            {
                resourceManager = gameObject.AddComponent<ResourceManager>();
                resourceManager.Initialize(mcpAdapter);
                resourceManager.OnResourceChanged += OnResourceChanged;
                Logger.Info("✅ Resource Manager initialized");
            }

            // Initialize DevOps Manager
            devOpsManager = gameObject.AddComponent<DevOpsManager>();
            devOpsManager.Initialize(this);
            Logger.Info("✅ DevOps Manager initialized");

            yield return null;
        }

        /// <summary>
        /// Setup ProserpinaBot-specific functionality
        /// </summary>
        /// <returns>Coroutine</returns>
        protected virtual IEnumerator SetupProserpinaBot()
        {
            Logger.Info("Setting up ProserpinaBot functionality...");

            // Setup ProserpinaBot triggers
            SetupProserpinaTrigggers();

            // Initialize default content
            InitializeDefaultContent();

            // Setup dynamic resources
            SetupDynamicResources();

            // Start periodic tasks
            StartPeriodicTasks();

            // Connect to MCP servers
            if (mcpAdapter != null)
            {
                yield return ConnectToMCPServers();
            }

            Logger.Info("✅ ProserpinaBot setup completed");
            yield return null;
        }

        /// <summary>
        /// Setup ProserpinaBot-specific triggers
        /// </summary>
        protected virtual void SetupProserpinaTrigggers()
        {
            AddInitTrigger(() => {
                Logger.Info("Executing ProserpinaBot initialization trigger");

                // Register with AlephScript server
                var ROOM_NAME = config.name + "_ROOM";
                var REGISTER_PAYLOAD = new UserDetails(config.name, HashGenerator.GetHash("ProserpinaBot"));

                SimulateEmit("CLIENT_REGISTER", REGISTER_PAYLOAD);
                SimulateEmit("CLIENT_SUSCRIBE", new { room = ROOM_NAME });
                
                Room("MAKE_MASTER", new { 
                    features = proserpinaConfig.devOpsFeatures.ToArray()
                }, ROOM_NAME);

                // Subscribe to all events for monitoring
                OnAny((eventName, args) => {
                    Logger.Socket(eventName, $"ProserpinaBot event received", args);
                });

                Logger.Info($"ProserpinaBot initialized and connected to AlephScript server - Room: {ROOM_NAME}");
            });
        }

        /// <summary>
        /// Initialize default content (prompts and resources)
        /// </summary>
        protected virtual void InitializeDefaultContent()
        {
            // Add start-system prompt
            AddPrompt("start-system", new {
                id = "start-system",
                name = "Arrancar el sistema",
                description = "Prompt para arrancar el sistema usando npm start",
                content = @"🚀 **Sistema de Arranque**

Por favor, utiliza las herramientas base de Unity para ejecutar comandos del sistema.

**Pasos recomendados:**
1. Usa los métodos de ProserpinaBot para control de sistema
2. Verifica el estado de conexión de servidores MCP
3. Monitorea los logs de Unity Console
4. Comprueba que todos los servicios estén funcionando

**Información del contexto:**
- Proyecto: ProserpinaBot Unity
- Sistema: DevOps MCP Integration
- Puerto esperado: Verificar logs de arranque

¿Necesitas ayuda con algún componente específico del sistema?",
                metadata = new {
                    category = "devops",
                    priority = "high"
                },
                createdAt = DateTime.Now,
                updatedAt = DateTime.Now
            });

            // Add open-web-console prompt  
            AddPrompt("open-web-console", new {
                id = "open-web-console",
                name = "Abrir consola web",
                description = "Prompt para verificar conexión web",
                content = @"🌐 **Consola Web**

Verifica la conectividad con los servidores web del sistema.

**URLs objetivo:**
- X+1 MCP Machine: http://localhost:3001
- Wiki MCP Browser: http://localhost:3002  
- MCP Service Launcher: http://localhost:3050

**Pasos recomendados:**
1. Usa ProserpinaBot.GetMCPServersHealth() para verificar estado
2. Revisa logs de Unity Console para errores de conexión
3. Comprueba que los puertos estén disponibles

¿Los servidores MCP están respondiendo correctamente?",
                metadata = new {
                    category = "devops", 
                    priority = "medium"
                },
                createdAt = DateTime.Now,
                updatedAt = DateTime.Now
            });

            Logger.Info("✅ Default content initialized");
        }

        /// <summary>
        /// Setup dynamic resources for live data
        /// </summary>
        protected virtual void SetupDynamicResources()
        {
            // Initialize live game state resource
            dynamicResources["live-game-state"] = new {
                timestamp = DateTime.Now,
                available = false,
                gameState = new {
                    x = "Unknown",
                    fullState = "Unknown", 
                    uiStatus = "Unknown",
                    interaction = "Unknown"
                },
                lastUpdate = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            };

            // Initialize runtime statistics resource
            dynamicResources["runtime-stats"] = new {
                timestamp = DateTime.Now,
                serverAvailable = true,
                gameMetrics = new {
                    consoleOutput = "Not available",
                    conversationThread = "Not available"
                },
                performance = new {
                    responseTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    serverStatus = "active"
                }
            };

            Logger.Info("✅ Dynamic resources initialized");
        }

        /// <summary>
        /// Start periodic tasks for monitoring and updates
        /// </summary>
        protected virtual void StartPeriodicTasks()
        {
            // Start health check coroutine
            if (proserpinaConfig.enableHealthMonitoring && healthCheckCoroutine == null)
            {
                healthCheckCoroutine = StartCoroutine(PeriodicHealthCheck());
            }

            // Start resource update coroutine
            if (proserpinaConfig.enableResourceManagement && resourceUpdateCoroutine == null)
            {
                resourceUpdateCoroutine = StartCoroutine(PeriodicResourceUpdate());
            }

            Logger.Info("✅ Periodic tasks started");
        }

        /// <summary>
        /// Connect to all configured MCP servers
        /// </summary>
        /// <returns>Coroutine</returns>
        protected virtual IEnumerator ConnectToMCPServers()
        {
            if (mcpAdapter == null)
            {
                Logger.Warning("MCP Adapter not available for server connections");
                yield break;
            }

            Logger.Info("Connecting to MCP servers...");

            foreach (var serverConfig in proserpinaConfig.mcpServers)
            {
                yield return mcpAdapter.ConnectToServer(serverConfig);
                
                // Update health status
                var isHealthy = mcpAdapter.IsServerHealthy(serverConfig.id);
                serverHealthStatus[serverConfig.id] = isHealthy;
                OnServerHealthChanged?.Invoke(serverConfig.id, isHealthy);

                Logger.Info($"MCP Server {serverConfig.name}: {(isHealthy ? "✅ Connected" : "❌ Failed")}");
                
                yield return new WaitForSeconds(0.5f); // Small delay between connections
            }

            Logger.Info("✅ MCP server connections completed");
        }

        /// <summary>
        /// Periodic health check coroutine
        /// </summary>
        /// <returns>Coroutine</returns>
        protected virtual IEnumerator PeriodicHealthCheck()
        {
            while (isInitialized && gameObject != null)
            {
                if (healthMonitor != null)
                {
                    healthMonitor.PerformHealthCheck();
                }

                yield return new WaitForSeconds(proserpinaConfig.healthCheckInterval);
            }
        }

        /// <summary>
        /// Periodic resource update coroutine
        /// </summary>
        /// <returns>Coroutine</returns>
        protected virtual IEnumerator PeriodicResourceUpdate()
        {
            while (isInitialized && gameObject != null)
            {
                UpdateDynamicResources();
                yield return new WaitForSeconds(10f); // Update every 10 seconds
            }
        }

        /// <summary>
        /// Update dynamic resources with live data
        /// </summary>
        protected virtual void UpdateDynamicResources()
        {
            try
            {
                // Update live game state
                if (mcpAdapter != null && mcpAdapter.IsServerHealthy("xplus1-mcp-machine"))
                {
                    var gameState = QueryLiveGameState();
                    if (gameState != null)
                    {
                        dynamicResources["live-game-state"] = gameState;
                        OnResourceUpdated?.Invoke("live-game-state", gameState);
                    }
                }

                // Update runtime statistics  
                var runtimeStats = QueryRuntimeStatistics();
                if (runtimeStats != null)
                {
                    dynamicResources["runtime-stats"] = runtimeStats;
                    OnResourceUpdated?.Invoke("runtime-stats", runtimeStats);
                }
            }
            catch (Exception ex)
            {
                Logger.Error($"Error updating dynamic resources: {ex.Message}");
            }
        }

        /// <summary>
        /// Query live game state from MCP servers
        /// </summary>
        /// <returns>Live game state data</returns>
        protected virtual object QueryLiveGameState()
        {
            if (mcpAdapter == null) return null;

            try
            {
                var gameState = new {
                    timestamp = DateTime.Now,
                    serverId = "xplus1-mcp-machine",
                    gameState = new {
                        x = ExecuteMCPTool("xplus1-mcp-machine", "get_x_status", new {}) ?? "Unknown",
                        fullState = ExecuteMCPTool("xplus1-mcp-machine", "get_full_game_state", new {}) ?? "Unknown",
                        uiStatus = ExecuteMCPTool("xplus1-mcp-machine", "get_ui_status", new {}) ?? "Unknown",
                        interaction = ExecuteMCPTool("xplus1-mcp-machine", "get_interaction_state", new {}) ?? "Unknown"
                    },
                    available = true,
                    lastUpdate = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
                };

                return gameState;
            }
            catch (Exception ex)
            {
                Logger.Error($"Failed to query live game state: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Query runtime statistics
        /// </summary>
        /// <returns>Runtime statistics data</returns>
        protected virtual object QueryRuntimeStatistics()
        {
            if (mcpAdapter == null) return null;

            try
            {
                var statistics = new {
                    timestamp = DateTime.Now,
                    serverAvailable = true,
                    gameMetrics = new {
                        consoleOutput = ExecuteMCPTool("xplus1-mcp-machine", "get_console_output", new {}) ?? "Not available",
                        conversationThread = ExecuteMCPTool("xplus1-mcp-machine", "get_current_conversation", new {}) ?? "Not available"
                    },
                    performance = new {
                        responseTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                        serverStatus = "active"
                    }
                };

                return statistics;
            }
            catch (Exception ex)
            {
                Logger.Error($"Failed to query runtime statistics: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Handle health status changes
        /// </summary>
        /// <param name="serviceId">Service ID</param>
        /// <param name="isHealthy">Health status</param>
        protected virtual void OnHealthStatusChanged(string serviceId, bool isHealthy)
        {
            serverHealthStatus[serviceId] = isHealthy;
            OnServerHealthChanged?.Invoke(serviceId, isHealthy);
            
            Logger.HealthCheck(serviceId, isHealthy, $"Health status changed to {(isHealthy ? "healthy" : "unhealthy")}");
        }

        /// <summary>
        /// Handle resource changes
        /// </summary>
        /// <param name="resourceId">Resource ID</param>
        /// <param name="resourceData">Resource data</param>
        protected virtual void OnResourceChanged(string resourceId, object resourceData)
        {
            dynamicResources[resourceId] = resourceData;
            OnResourceUpdated?.Invoke(resourceId, resourceData);
            
            Logger.Info($"Resource updated: {resourceId}");
        }

        /// <summary>
        /// Cleanup resources and stop coroutines
        /// </summary>
        protected virtual void Cleanup()
        {
            // Stop coroutines
            if (healthCheckCoroutine != null)
            {
                StopCoroutine(healthCheckCoroutine);
                healthCheckCoroutine = null;
            }

            if (resourceUpdateCoroutine != null)
            {
                StopCoroutine(resourceUpdateCoroutine);
                resourceUpdateCoroutine = null;
            }

            // Cleanup components
            if (healthMonitor != null)
            {
                healthMonitor.OnHealthStatusChanged -= OnHealthStatusChanged;
            }

            if (resourceManager != null)
            {
                resourceManager.OnResourceChanged -= OnResourceChanged;
            }

            isInitialized = false;
            Logger.Info("ProserpinaBot cleanup completed");
        }

        #endregion
    }
}
