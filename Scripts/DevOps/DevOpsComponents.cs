using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ProserpinaBot.Utils;
using ProserpinaBot.Core;
using ProserpinaBot.MCP;

namespace ProserpinaBot.DevOps
{
    /// <summary>
    /// Health Monitor for tracking MCP servers and system health
    /// </summary>
    public class HealthMonitor : MonoBehaviour
    {
        [Header("Health Monitor Configuration")]
        [SerializeField] protected float checkInterval = 30f;
        [SerializeField] protected bool isMonitoring = false;

        [Header("Health Status")]
        [SerializeField] protected Dictionary<string, bool> serverHealthStatus = new Dictionary<string, bool>();
        [SerializeField] protected Dictionary<string, DateTime> lastHealthCheck = new Dictionary<string, DateTime>();

        // Dependencies
        protected MCPAdapter mcpAdapter;

        // Events
        public event Action<string, bool> OnHealthStatusChanged;
        public event Action<string, TimeSpan> OnHealthCheckCompleted;

        // Monitoring
        protected Coroutine monitoringCoroutine;

        #region Public API

        /// <summary>
        /// Initialize health monitor
        /// </summary>
        /// <param name="mcpAdapter">MCP adapter for server health checks</param>
        /// <param name="checkInterval">Health check interval in seconds</param>
        public virtual void Initialize(MCPAdapter mcpAdapter, float checkInterval = 30f)
        {
            this.mcpAdapter = mcpAdapter;
            this.checkInterval = checkInterval;

            if (mcpAdapter != null)
            {
                // Subscribe to MCP adapter events
                mcpAdapter.OnServerHealthChanged += OnMCPServerHealthChanged;
            }

            Logger.Info("Health Monitor initialized");
        }

        /// <summary>
        /// Start health monitoring
        /// </summary>
        public virtual void StartMonitoring()
        {
            if (isMonitoring) return;

            isMonitoring = true;
            monitoringCoroutine = StartCoroutine(MonitoringLoop());
            Logger.Info("Health monitoring started");
        }

        /// <summary>
        /// Stop health monitoring
        /// </summary>
        public virtual void StopMonitoring()
        {
            if (!isMonitoring) return;

            isMonitoring = false;
            if (monitoringCoroutine != null)
            {
                StopCoroutine(monitoringCoroutine);
                monitoringCoroutine = null;
            }
            Logger.Info("Health monitoring stopped");
        }

        /// <summary>
        /// Perform immediate health check on all servers
        /// </summary>
        public virtual void PerformHealthCheck()
        {
            if (mcpAdapter == null)
            {
                Logger.Warning("Cannot perform health check - MCP Adapter not available");
                return;
            }

            var connectionsSummary = mcpAdapter.GetConnectionsSummary();
            Logger.Info("Performing health check on all servers", connectionsSummary);

            // Get server list from MCP adapter
            // In a real implementation, you would iterate through actual server IDs
            var testServerIds = new[] { "xplus1-mcp-machine", "wiki-mcp-browser", "mcp-service-launcher" };

            foreach (var serverId in testServerIds)
            {
                PerformHealthCheck(serverId);
            }
        }

        /// <summary>
        /// Perform health check on specific server
        /// </summary>
        /// <param name="serverId">Server ID</param>
        public virtual void PerformHealthCheck(string serverId)
        {
            if (mcpAdapter == null)
            {
                Logger.Warning($"Cannot perform health check on {serverId} - MCP Adapter not available");
                return;
            }

            var startTime = DateTime.Now;
            var isHealthy = mcpAdapter.PerformHealthCheck(serverId);
            var duration = DateTime.Now - startTime;

            // Update tracking
            lastHealthCheck[serverId] = DateTime.Now;
            
            if (!serverHealthStatus.ContainsKey(serverId) || serverHealthStatus[serverId] != isHealthy)
            {
                serverHealthStatus[serverId] = isHealthy;
                OnHealthStatusChanged?.Invoke(serverId, isHealthy);
            }

            OnHealthCheckCompleted?.Invoke(serverId, duration);
            Logger.HealthCheck(serverId, isHealthy, $"Check completed in {duration.TotalMilliseconds}ms");
        }

        /// <summary>
        /// Get health status for a specific server
        /// </summary>
        /// <param name="serverId">Server ID</param>
        /// <returns>True if server is healthy</returns>
        public virtual bool GetServerHealth(string serverId)
        {
            return serverHealthStatus.ContainsKey(serverId) && serverHealthStatus[serverId];
        }

        /// <summary>
        /// Get health status for all servers
        /// </summary>
        /// <returns>Dictionary of server health status</returns>
        public virtual Dictionary<string, bool> GetAllServerHealth()
        {
            return new Dictionary<string, bool>(serverHealthStatus);
        }

        /// <summary>
        /// Get health monitoring statistics
        /// </summary>
        /// <returns>Health statistics object</returns>
        public virtual object GetHealthStatistics()
        {
            var totalServers = serverHealthStatus.Count;
            var healthyServers = serverHealthStatus.Values.Count(h => h);
            var unhealthyServers = totalServers - healthyServers;

            var stats = new
            {
                totalServers = totalServers,
                healthyServers = healthyServers,
                unhealthyServers = unhealthyServers,
                healthPercentage = totalServers > 0 ? (healthyServers * 100.0 / totalServers) : 0,
                isMonitoring = isMonitoring,
                checkInterval = checkInterval,
                lastOverallCheck = lastHealthCheck.Values.Any() ? lastHealthCheck.Values.Max() : DateTime.MinValue,
                serverDetails = serverHealthStatus.ToDictionary(
                    kvp => kvp.Key,
                    kvp => new
                    {
                        isHealthy = kvp.Value,
                        lastCheck = lastHealthCheck.ContainsKey(kvp.Key) ? lastHealthCheck[kvp.Key] : DateTime.MinValue
                    }
                )
            };

            return stats;
        }

        #endregion

        #region Protected Methods

        /// <summary>
        /// Main monitoring loop
        /// </summary>
        /// <returns>Coroutine</returns>
        protected virtual IEnumerator MonitoringLoop()
        {
            while (isMonitoring)
            {
                try
                {
                    PerformHealthCheck();
                }
                catch (Exception ex)
                {
                    Logger.Error($"Error during health monitoring: {ex.Message}");
                }

                yield return new WaitForSeconds(checkInterval);
            }
        }

        /// <summary>
        /// Handle MCP server health changes
        /// </summary>
        /// <param name="serverId">Server ID</param>
        /// <param name="isHealthy">Health status</param>
        protected virtual void OnMCPServerHealthChanged(string serverId, bool isHealthy)
        {
            // This will be called by the MCP adapter when health status changes
            if (!serverHealthStatus.ContainsKey(serverId) || serverHealthStatus[serverId] != isHealthy)
            {
                serverHealthStatus[serverId] = isHealthy;
                lastHealthCheck[serverId] = DateTime.Now;
                OnHealthStatusChanged?.Invoke(serverId, isHealthy);
            }
        }

        #endregion

        #region Unity Lifecycle

        protected virtual void Start()
        {
            // Auto-start monitoring if configured
            if (checkInterval > 0)
            {
                StartMonitoring();
            }
        }

        protected virtual void OnDestroy()
        {
            StopMonitoring();
            
            if (mcpAdapter != null)
            {
                mcpAdapter.OnServerHealthChanged -= OnMCPServerHealthChanged;
            }

            Logger.Info("Health Monitor destroyed");
        }

        #endregion
    }

    /// <summary>
    /// Resource Manager for handling dynamic resources and content
    /// </summary>
    public class ResourceManager : MonoBehaviour
    {
        [Header("Resource Configuration")]
        [SerializeField] protected bool autoUpdateResources = true;
        [SerializeField] protected float updateInterval = 10f;

        [Header("Resources")]
        [SerializeField] protected Dictionary<string, object> resources = new Dictionary<string, object>();
        [SerializeField] protected Dictionary<string, DateTime> lastUpdated = new Dictionary<string, DateTime>();

        // Dependencies
        protected MCPAdapter mcpAdapter;

        // Events
        public event Action<string, object> OnResourceChanged;
        public event Action<string> OnResourceAdded;
        public event Action<string> OnResourceRemoved;

        // Update tracking
        protected Coroutine updateCoroutine;

        #region Public API

        /// <summary>
        /// Initialize resource manager
        /// </summary>
        /// <param name="mcpAdapter">MCP adapter for dynamic resource queries</param>
        public virtual void Initialize(MCPAdapter mcpAdapter)
        {
            this.mcpAdapter = mcpAdapter;
            Logger.Info("Resource Manager initialized");
        }

        /// <summary>
        /// Start automatic resource updates
        /// </summary>
        public virtual void StartAutoUpdate()
        {
            if (!autoUpdateResources || updateCoroutine != null) return;

            updateCoroutine = StartCoroutine(AutoUpdateLoop());
            Logger.Info("Resource auto-update started");
        }

        /// <summary>
        /// Stop automatic resource updates
        /// </summary>
        public virtual void StopAutoUpdate()
        {
            if (updateCoroutine != null)
            {
                StopCoroutine(updateCoroutine);
                updateCoroutine = null;
            }
            Logger.Info("Resource auto-update stopped");
        }

        /// <summary>
        /// Add or update a resource
        /// </summary>
        /// <param name="resourceId">Resource ID</param>
        /// <param name="resourceData">Resource data</param>
        public virtual void SetResource(string resourceId, object resourceData)
        {
            var isNew = !resources.ContainsKey(resourceId);
            resources[resourceId] = resourceData;
            lastUpdated[resourceId] = DateTime.Now;

            if (isNew)
            {
                OnResourceAdded?.Invoke(resourceId);
                Logger.Info($"Resource added: {resourceId}");
            }
            else
            {
                OnResourceChanged?.Invoke(resourceId, resourceData);
                Logger.Verbose($"Resource updated: {resourceId}");
            }
        }

        /// <summary>
        /// Get a resource by ID
        /// </summary>
        /// <param name="resourceId">Resource ID</param>
        /// <returns>Resource data or null</returns>
        public virtual object GetResource(string resourceId)
        {
            return resources.ContainsKey(resourceId) ? resources[resourceId] : null;
        }

        /// <summary>
        /// Remove a resource
        /// </summary>
        /// <param name="resourceId">Resource ID</param>
        /// <returns>True if resource was removed</returns>
        public virtual bool RemoveResource(string resourceId)
        {
            var removed = resources.Remove(resourceId);
            if (removed)
            {
                lastUpdated.Remove(resourceId);
                OnResourceRemoved?.Invoke(resourceId);
                Logger.Info($"Resource removed: {resourceId}");
            }
            return removed;
        }

        /// <summary>
        /// Get all resource IDs
        /// </summary>
        /// <returns>List of resource IDs</returns>
        public virtual List<string> GetResourceIds()
        {
            return new List<string>(resources.Keys);
        }

        /// <summary>
        /// Get resource metadata
        /// </summary>
        /// <param name="resourceId">Resource ID</param>
        /// <returns>Resource metadata</returns>
        public virtual object GetResourceMetadata(string resourceId)
        {
            if (!resources.ContainsKey(resourceId)) return null;

            return new
            {
                id = resourceId,
                lastUpdated = lastUpdated.ContainsKey(resourceId) ? lastUpdated[resourceId] : DateTime.MinValue,
                size = EstimateResourceSize(resources[resourceId]),
                type = resources[resourceId]?.GetType().Name
            };
        }

        /// <summary>
        /// Update dynamic resources from MCP servers
        /// </summary>
        public virtual void UpdateDynamicResources()
        {
            if (mcpAdapter == null)
            {
                Logger.Warning("Cannot update dynamic resources - MCP Adapter not available");
                return;
            }

            try
            {
                // Update live game state
                UpdateLiveGameState();

                // Update runtime statistics
                UpdateRuntimeStatistics();

                // Update MCP servers health
                UpdateMCPServersHealth();

                // Update agents status
                UpdateAgentsStatus();
            }
            catch (Exception ex)
            {
                Logger.Error($"Error updating dynamic resources: {ex.Message}");
            }
        }

        #endregion

        #region Protected Methods

        /// <summary>
        /// Auto-update loop for resources
        /// </summary>
        /// <returns>Coroutine</returns>
        protected virtual IEnumerator AutoUpdateLoop()
        {
            while (autoUpdateResources)
            {
                UpdateDynamicResources();
                yield return new WaitForSeconds(updateInterval);
            }
        }

        /// <summary>
        /// Update live game state resource
        /// </summary>
        protected virtual void UpdateLiveGameState()
        {
            try
            {
                if (!mcpAdapter.IsServerHealthy("xplus1-mcp-machine")) return;

                var xStatus = mcpAdapter.ExecuteTool("xplus1-mcp-machine", "get_x_status", new {});
                var fullGameState = mcpAdapter.ExecuteTool("xplus1-mcp-machine", "get_full_game_state", new {});
                var uiStatus = mcpAdapter.ExecuteTool("xplus1-mcp-machine", "get_ui_status", new {});
                var interactionState = mcpAdapter.ExecuteTool("xplus1-mcp-machine", "get_interaction_state", new {});

                var gameState = new
                {
                    timestamp = DateTime.Now,
                    serverId = "xplus1-mcp-machine",
                    gameState = new
                    {
                        x = xStatus?.result ?? "Unknown",
                        fullState = fullGameState?.result ?? "Unknown",
                        uiStatus = uiStatus?.result ?? "Unknown",
                        interaction = interactionState?.result ?? "Unknown"
                    },
                    available = true,
                    lastUpdate = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
                };

                SetResource("live-game-state", gameState);
            }
            catch (Exception ex)
            {
                Logger.Error($"Failed to update live game state: {ex.Message}");
            }
        }

        /// <summary>
        /// Update runtime statistics resource
        /// </summary>
        protected virtual void UpdateRuntimeStatistics()
        {
            try
            {
                var consoleOutput = mcpAdapter?.ExecuteTool("xplus1-mcp-machine", "get_console_output", new {});
                var conversationThread = mcpAdapter?.ExecuteTool("xplus1-mcp-machine", "get_current_conversation", new {});

                var statistics = new
                {
                    timestamp = DateTime.Now,
                    serverAvailable = mcpAdapter?.IsServerHealthy("xplus1-mcp-machine") ?? false,
                    gameMetrics = new
                    {
                        consoleOutput = consoleOutput?.result ?? "Not available",
                        conversationThread = conversationThread?.result ?? "Not available"
                    },
                    performance = new
                    {
                        responseTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                        serverStatus = "active"
                    }
                };

                SetResource("runtime-stats", statistics);
            }
            catch (Exception ex)
            {
                Logger.Error($"Failed to update runtime statistics: {ex.Message}");
            }
        }

        /// <summary>
        /// Update MCP servers health resource
        /// </summary>
        protected virtual void UpdateMCPServersHealth()
        {
            try
            {
                var health = mcpAdapter?.GetConnectionsSummary();
                if (health != null)
                {
                    SetResource("mcp-servers-health", health);
                }
            }
            catch (Exception ex)
            {
                Logger.Error($"Failed to update MCP servers health: {ex.Message}");
            }
        }

        /// <summary>
        /// Update agents status resource
        /// </summary>
        protected virtual void UpdateAgentsStatus()
        {
            try
            {
                if (!mcpAdapter.IsServerHealthy("xplus1-mcp-machine")) return;

                var availableAgents = mcpAdapter.ExecuteTool("xplus1-mcp-machine", "get_available_postulations", new {});
                var conversation = mcpAdapter.ExecuteTool("xplus1-mcp-machine", "get_current_conversation", new {});
                var interactionState = mcpAdapter.ExecuteTool("xplus1-mcp-machine", "get_interaction_state", new {});

                var agentsStatus = new
                {
                    timestamp = DateTime.Now,
                    agents = new
                    {
                        available = availableAgents?.result ?? "Not available",
                        conversation = conversation?.result ?? "Not available",
                        interaction = interactionState?.result ?? "Not available"
                    },
                    status = "active",
                    lastUpdate = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
                };

                SetResource("agents-status", agentsStatus);
            }
            catch (Exception ex)
            {
                Logger.Error($"Failed to update agents status: {ex.Message}");
            }
        }

        /// <summary>
        /// Estimate resource size for metadata
        /// </summary>
        /// <param name="resource">Resource object</param>
        /// <returns>Estimated size</returns>
        protected virtual long EstimateResourceSize(object resource)
        {
            try
            {
                if (resource == null) return 0;
                
                // Simple estimation based on JSON serialization
                var json = JsonConvert.SerializeObject(resource);
                return System.Text.Encoding.UTF8.GetByteCount(json);
            }
            catch
            {
                return 0;
            }
        }

        #endregion

        #region Unity Lifecycle

        protected virtual void Start()
        {
            if (autoUpdateResources)
            {
                StartAutoUpdate();
            }
        }

        protected virtual void OnDestroy()
        {
            StopAutoUpdate();
            Logger.Info("Resource Manager destroyed");
        }

        #endregion
    }

    /// <summary>
    /// DevOps Manager for coordinating DevOps operations
    /// </summary>
    public class DevOpsManager : MonoBehaviour
    {
        [Header("DevOps Configuration")]
        [SerializeField] protected bool enableSystemCommands = true;
        [SerializeField] protected bool enableServiceManagement = true;

        // Dependencies
        protected ProserpinaBot proserpinaBot;

        #region Public API

        /// <summary>
        /// Initialize DevOps manager
        /// </summary>
        /// <param name="proserpinaBot">ProserpinaBot instance</param>
        public virtual void Initialize(ProserpinaBot proserpinaBot)
        {
            this.proserpinaBot = proserpinaBot;
            Logger.DevOps("DevOps Manager initialized");
        }

        /// <summary>
        /// Execute system start command
        /// </summary>
        public virtual void StartSystem()
        {
            if (!enableSystemCommands)
            {
                Logger.Warning("System commands are disabled");
                return;
            }

            Logger.DevOps("Executing system start command");
            
            // In a real implementation, this would execute actual system commands
            // For Unity, we simulate the command
            SimulateSystemCommand("npm start");
        }

        /// <summary>
        /// Open web console (simulate web browser opening)
        /// </summary>
        /// <param name="port">Port to open (default 8080)</param>
        public virtual void OpenWebConsole(int port = 8080)
        {
            var url = $"http://localhost:{port}";
            Logger.DevOps($"Opening web console: {url}");
            
            // In Unity, you could use Application.OpenURL(url) for external browser
            // Application.OpenURL(url);
            
            Logger.Info($"Web console opened: {url}");
        }

        /// <summary>
        /// Get system status
        /// </summary>
        /// <returns>System status object</returns>
        public virtual object GetSystemStatus()
        {
            var status = new
            {
                proserpinaBot = new
                {
                    isInitialized = proserpinaBot != null,
                    isConnected = proserpinaBot?.isConnected ?? false
                },
                mcpServers = proserpinaBot?.GetMCPServersHealth() ?? new Dictionary<string, bool>(),
                timestamp = DateTime.Now,
                systemCommands = enableSystemCommands,
                serviceManagement = enableServiceManagement
            };

            return status;
        }

        #endregion

        #region Protected Methods

        /// <summary>
        /// Simulate system command execution
        /// </summary>
        /// <param name="command">Command to simulate</param>
        protected virtual void SimulateSystemCommand(string command)
        {
            Logger.DevOps($"Simulating system command: {command}");
            
            // In a real implementation, you would use System.Diagnostics.Process
            // to execute actual system commands. For Unity simulation:
            
            StartCoroutine(SimulateCommandExecution(command));
        }

        /// <summary>
        /// Simulate command execution process
        /// </summary>
        /// <param name="command">Command to simulate</param>
        /// <returns>Coroutine</returns>
        protected virtual IEnumerator SimulateCommandExecution(string command)
        {
            Logger.DevOps($"Starting command execution: {command}");
            
            // Simulate command execution time
            yield return new WaitForSeconds(2f);
            
            // Simulate success/failure
            var success = UnityEngine.Random.Range(0f, 1f) > 0.2f; // 80% success rate
            
            if (success)
            {
                Logger.DevOps($"✅ Command completed successfully: {command}");
            }
            else
            {
                Logger.Error($"❌ Command failed: {command}");
            }
        }

        #endregion
    }
}
