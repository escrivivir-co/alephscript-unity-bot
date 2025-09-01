using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ProserpinaBot.Utils;
using Newtonsoft.Json;

namespace ProserpinaBot.MCP
{
    /// <summary>
    /// MCP Server configuration
    /// </summary>
    [Serializable]
    public class MCPServerConfig
    {
        public string id;
        public string name;
        public string url;
        public int timeout = 5000;
        public int maxRetries = 2;
        public bool autoReconnect = true;
        public Dictionary<string, object> customSettings;

        public MCPServerConfig()
        {
            customSettings = new Dictionary<string, object>();
        }
    }

    /// <summary>
    /// MCP connection status
    /// </summary>
    public enum MCPConnectionStatus
    {
        Disconnected,
        Connecting,
        Connected,
        Error,
        Timeout
    }

    /// <summary>
    /// MCP server connection wrapper
    /// </summary>
    [Serializable]
    public class MCPServerConnection
    {
        public MCPServerConfig config;
        public MCPConnectionStatus status;
        public DateTime lastConnectionAttempt;
        public DateTime lastSuccessfulConnection;
        public int retryCount;
        public string lastError;
        public bool isHealthy;

        public MCPServerConnection(MCPServerConfig config)
        {
            this.config = config;
            this.status = MCPConnectionStatus.Disconnected;
            this.retryCount = 0;
            this.isHealthy = false;
        }
    }

    /// <summary>
    /// MCP tool execution result
    /// </summary>
    [Serializable]
    public class MCPToolResult
    {
        public bool success;
        public object result;
        public string error;
        public DateTime timestamp;
        public long executionTimeMs;

        public MCPToolResult(bool success, object result = null, string error = "")
        {
            this.success = success;
            this.result = result;
            this.error = error;
            this.timestamp = DateTime.Now;
        }
    }

    /// <summary>
    /// MCP Adapter for connecting to and managing multiple MCP servers
    /// Equivalent to MCPDriverAdapter in TypeScript
    /// </summary>
    public class MCPAdapter : MonoBehaviour
    {
        [Header("MCP Configuration")]
        [SerializeField] protected List<MCPServerConfig> serverConfigs = new List<MCPServerConfig>();
        
        [Header("Connection Status")]
        [SerializeField] protected List<MCPServerConnection> connections = new List<MCPServerConnection>();
        [SerializeField] protected bool isInitialized = false;

        // Connection management
        protected Dictionary<string, MCPServerConnection> serverConnections = new Dictionary<string, MCPServerConnection>();
        protected Dictionary<string, Coroutine> reconnectionCoroutines = new Dictionary<string, Coroutine>();

        // Events
        public event Action<string, MCPConnectionStatus> OnConnectionStatusChanged;
        public event Action<string, bool> OnServerHealthChanged;
        public event Action<string, MCPToolResult> OnToolExecuted;

        // Performance tracking
        protected Dictionary<string, List<long>> executionTimes = new Dictionary<string, List<long>>();

        #region Public API

        /// <summary>
        /// Initialize MCP Adapter with server configurations
        /// </summary>
        /// <param name="configs">List of MCP server configurations</param>
        public virtual void Initialize(List<MCPServerConfig> configs)
        {
            this.serverConfigs = new List<MCPServerConfig>(configs);
            Logger.MCP("MCP Adapter initializing with " + configs.Count + " servers");
        }

        /// <summary>
        /// Initialize MCP Adapter asynchronously
        /// </summary>
        /// <returns>Coroutine</returns>
        public virtual IEnumerator InitializeAsync()
        {
            if (isInitialized)
            {
                Logger.Warning("MCP Adapter already initialized");
                yield break;
            }

            Logger.MCP("Starting MCP Adapter initialization...");

            // Initialize connections
            foreach (var config in serverConfigs)
            {
                var connection = new MCPServerConnection(config);
                connections.Add(connection);
                serverConnections[config.id] = connection;
                executionTimes[config.id] = new List<long>();
            }

            isInitialized = true;
            Logger.MCP("✅ MCP Adapter initialized successfully");
        }

        /// <summary>
        /// Connect to a specific MCP server
        /// </summary>
        /// <param name="config">Server configuration</param>
        /// <returns>Coroutine</returns>
        public virtual IEnumerator ConnectToServer(MCPServerConfig config)
        {
            if (!serverConnections.ContainsKey(config.id))
            {
                Logger.Error($"Server configuration not found: {config.id}");
                yield break;
            }

            var connection = serverConnections[config.id];
            
            Logger.MCP($"Connecting to MCP server: {config.name} ({config.url})");
            
            connection.status = MCPConnectionStatus.Connecting;
            connection.lastConnectionAttempt = DateTime.Now;
            OnConnectionStatusChanged?.Invoke(config.id, connection.status);

            // Simulate connection process (in real implementation, use HTTP client)
            yield return StartCoroutine(SimulateConnection(connection));
        }

        /// <summary>
        /// Disconnect from a specific MCP server
        /// </summary>
        /// <param name="serverId">Server ID</param>
        public virtual void DisconnectFromServer(string serverId)
        {
            if (!serverConnections.ContainsKey(serverId))
            {
                Logger.Warning($"Server not found for disconnection: {serverId}");
                return;
            }

            var connection = serverConnections[serverId];
            connection.status = MCPConnectionStatus.Disconnected;
            connection.isHealthy = false;
            
            // Stop reconnection if running
            if (reconnectionCoroutines.ContainsKey(serverId))
            {
                StopCoroutine(reconnectionCoroutines[serverId]);
                reconnectionCoroutines.Remove(serverId);
            }

            OnConnectionStatusChanged?.Invoke(serverId, connection.status);
            OnServerHealthChanged?.Invoke(serverId, false);
            
            Logger.MCP($"Disconnected from server: {serverId}");
        }

        /// <summary>
        /// Execute a tool on a specific MCP server
        /// </summary>
        /// <param name="serverId">Server ID</param>
        /// <param name="toolName">Tool name</param>
        /// <param name="parameters">Tool parameters</param>
        /// <returns>Tool execution result</returns>
        public virtual MCPToolResult ExecuteTool(string serverId, string toolName, object parameters)
        {
            if (!serverConnections.ContainsKey(serverId))
            {
                var error = $"Server not found: {serverId}";
                Logger.Error(error);
                return new MCPToolResult(false, null, error);
            }

            var connection = serverConnections[serverId];
            if (!connection.isHealthy)
            {
                var error = $"Server not healthy: {serverId}";
                Logger.Warning(error);
                return new MCPToolResult(false, null, error);
            }

            var startTime = DateTime.Now;
            
            try
            {
                Logger.MCP($"Executing tool {toolName} on server {serverId}");
                
                // Simulate tool execution (in real implementation, make HTTP request)
                var result = SimulateToolExecution(serverId, toolName, parameters);
                
                var executionTime = (long)(DateTime.Now - startTime).TotalMilliseconds;
                TrackExecutionTime(serverId, executionTime);
                
                var toolResult = new MCPToolResult(true, result)
                {
                    executionTimeMs = executionTime
                };

                OnToolExecuted?.Invoke(serverId, toolResult);
                return toolResult;
            }
            catch (Exception ex)
            {
                var executionTime = (long)(DateTime.Now - startTime).TotalMilliseconds;
                var error = $"Tool execution failed: {ex.Message}";
                Logger.Error(error);
                
                var toolResult = new MCPToolResult(false, null, error)
                {
                    executionTimeMs = executionTime
                };

                OnToolExecuted?.Invoke(serverId, toolResult);
                return toolResult;
            }
        }

        /// <summary>
        /// Perform health check on a specific server
        /// </summary>
        /// <param name="serverId">Server ID</param>
        /// <returns>True if server is healthy</returns>
        public virtual bool PerformHealthCheck(string serverId)
        {
            if (!serverConnections.ContainsKey(serverId))
            {
                Logger.Warning($"Server not found for health check: {serverId}");
                return false;
            }

            var connection = serverConnections[serverId];
            
            try
            {
                // Simulate health check (in real implementation, ping the server)
                var isHealthy = SimulateHealthCheck(connection);
                
                if (connection.isHealthy != isHealthy)
                {
                    connection.isHealthy = isHealthy;
                    OnServerHealthChanged?.Invoke(serverId, isHealthy);
                    Logger.HealthCheck(serverId, isHealthy);
                }

                if (isHealthy)
                {
                    connection.lastSuccessfulConnection = DateTime.Now;
                    connection.retryCount = 0;
                    
                    if (connection.status != MCPConnectionStatus.Connected)
                    {
                        connection.status = MCPConnectionStatus.Connected;
                        OnConnectionStatusChanged?.Invoke(serverId, connection.status);
                    }
                }
                else
                {
                    if (connection.status == MCPConnectionStatus.Connected)
                    {
                        connection.status = MCPConnectionStatus.Error;
                        OnConnectionStatusChanged?.Invoke(serverId, connection.status);
                    }
                    
                    // Start reconnection if enabled
                    if (connection.config.autoReconnect && !reconnectionCoroutines.ContainsKey(serverId))
                    {
                        StartReconnection(serverId);
                    }
                }

                return isHealthy;
            }
            catch (Exception ex)
            {
                Logger.Error($"Health check failed for server {serverId}: {ex.Message}");
                connection.isHealthy = false;
                connection.status = MCPConnectionStatus.Error;
                connection.lastError = ex.Message;
                
                OnConnectionStatusChanged?.Invoke(serverId, connection.status);
                OnServerHealthChanged?.Invoke(serverId, false);
                
                return false;
            }
        }

        /// <summary>
        /// Check if a server is healthy
        /// </summary>
        /// <param name="serverId">Server ID</param>
        /// <returns>True if server is healthy</returns>
        public virtual bool IsServerHealthy(string serverId)
        {
            return serverConnections.ContainsKey(serverId) && serverConnections[serverId].isHealthy;
        }

        /// <summary>
        /// Get connection status for a server
        /// </summary>
        /// <param name="serverId">Server ID</param>
        /// <returns>Connection status</returns>
        public virtual MCPConnectionStatus GetConnectionStatus(string serverId)
        {
            return serverConnections.ContainsKey(serverId) 
                ? serverConnections[serverId].status 
                : MCPConnectionStatus.Disconnected;
        }

        /// <summary>
        /// Get performance statistics for a server
        /// </summary>
        /// <param name="serverId">Server ID</param>
        /// <returns>Performance statistics</returns>
        public virtual object GetServerStatistics(string serverId)
        {
            if (!serverConnections.ContainsKey(serverId) || !executionTimes.ContainsKey(serverId))
                return null;

            var connection = serverConnections[serverId];
            var times = executionTimes[serverId];

            var stats = new
            {
                serverId = serverId,
                serverName = connection.config.name,
                status = connection.status.ToString(),
                isHealthy = connection.isHealthy,
                lastConnection = connection.lastSuccessfulConnection,
                retryCount = connection.retryCount,
                lastError = connection.lastError,
                performance = new
                {
                    totalExecutions = times.Count,
                    averageResponseTime = times.Count > 0 ? times.ToArray().Average() : 0,
                    minResponseTime = times.Count > 0 ? times.Min() : 0,
                    maxResponseTime = times.Count > 0 ? times.Max() : 0
                }
            };

            return stats;
        }

        /// <summary>
        /// Get all server connections summary
        /// </summary>
        /// <returns>Connections summary</returns>
        public virtual object GetConnectionsSummary()
        {
            var summary = new
            {
                totalServers = serverConnections.Count,
                connectedServers = serverConnections.Values.Count(c => c.status == MCPConnectionStatus.Connected),
                healthyServers = serverConnections.Values.Count(c => c.isHealthy),
                servers = serverConnections.Values.Select(c => new
                {
                    id = c.config.id,
                    name = c.config.name,
                    status = c.status.ToString(),
                    isHealthy = c.isHealthy,
                    url = c.config.url
                }).ToList()
            };

            return summary;
        }

        #endregion

        #region Protected Methods

        /// <summary>
        /// Simulate connection to MCP server
        /// </summary>
        /// <param name="connection">Server connection</param>
        /// <returns>Coroutine</returns>
        protected virtual IEnumerator SimulateConnection(MCPServerConnection connection)
        {
            // Simulate connection delay
            yield return new WaitForSeconds(UnityEngine.Random.Range(0.5f, 2f));

            // Simulate success/failure based on server URL (for demo purposes)
            var success = UnityEngine.Random.Range(0f, 1f) > 0.3f; // 70% success rate

            if (success)
            {
                connection.status = MCPConnectionStatus.Connected;
                connection.isHealthy = true;
                connection.lastSuccessfulConnection = DateTime.Now;
                connection.retryCount = 0;
                connection.lastError = "";
                
                Logger.MCP($"✅ Successfully connected to {connection.config.name}");
            }
            else
            {
                connection.status = MCPConnectionStatus.Error;
                connection.isHealthy = false;
                connection.lastError = "Connection failed (simulated)";
                connection.retryCount++;
                
                Logger.Error($"❌ Failed to connect to {connection.config.name}");
                
                // Start reconnection if enabled
                if (connection.config.autoReconnect && connection.retryCount < connection.config.maxRetries)
                {
                    StartReconnection(connection.config.id);
                }
            }

            OnConnectionStatusChanged?.Invoke(connection.config.id, connection.status);
            OnServerHealthChanged?.Invoke(connection.config.id, connection.isHealthy);
        }

        /// <summary>
        /// Simulate tool execution
        /// </summary>
        /// <param name="serverId">Server ID</param>
        /// <param name="toolName">Tool name</param>
        /// <param name="parameters">Tool parameters</param>
        /// <returns>Simulated result</returns>
        protected virtual object SimulateToolExecution(string serverId, string toolName, object parameters)
        {
            // Simulate different responses based on tool name
            switch (toolName)
            {
                case "get_x_status":
                    return new { content = new[] { new { text = "X = 42" } } };
                
                case "get_full_game_state":
                    return new { content = new[] { new { text = JsonConvert.SerializeObject(new { 
                        phase = "active", 
                        players = 2, 
                        gameId = "game_123" 
                    }) } } };
                
                case "get_ui_status":
                    return new { content = new[] { new { text = JsonConvert.SerializeObject(new { 
                        ui = "responsive", 
                        theme = "dark" 
                    }) } } };
                
                case "get_interaction_state":
                    return new { content = new[] { new { text = JsonConvert.SerializeObject(new { 
                        lastInteraction = DateTime.Now, 
                        activeUsers = 1 
                    }) } } };
                
                case "get_console_output":
                    return new { content = new[] { new { text = "Console output: System running normally" } } };
                
                case "get_current_conversation":
                    return new { content = new[] { new { text = JsonConvert.SerializeObject(new { 
                        conversation = "active", 
                        participants = new[] { "user1", "bot1" } 
                    }) } } };
                
                default:
                    return new { content = new[] { new { text = $"Tool {toolName} executed successfully with parameters: {JsonConvert.SerializeObject(parameters)}" } } };
            }
        }

        /// <summary>
        /// Simulate health check
        /// </summary>
        /// <param name="connection">Server connection</param>
        /// <returns>True if healthy</returns>
        protected virtual bool SimulateHealthCheck(MCPServerConnection connection)
        {
            // Simulate health check with random success (90% success rate for connected servers)
            if (connection.status == MCPConnectionStatus.Connected)
            {
                return UnityEngine.Random.Range(0f, 1f) > 0.1f;
            }
            
            // Simulate reconnection success (30% chance)
            return UnityEngine.Random.Range(0f, 1f) > 0.7f;
        }

        /// <summary>
        /// Start reconnection process for a server
        /// </summary>
        /// <param name="serverId">Server ID</param>
        protected virtual void StartReconnection(string serverId)
        {
            if (reconnectionCoroutines.ContainsKey(serverId))
                return; // Already reconnecting

            var connection = serverConnections[serverId];
            Logger.MCP($"Starting reconnection for server: {serverId}");
            
            reconnectionCoroutines[serverId] = StartCoroutine(ReconnectionProcess(serverId));
        }

        /// <summary>
        /// Reconnection process coroutine
        /// </summary>
        /// <param name="serverId">Server ID</param>
        /// <returns>Coroutine</returns>
        protected virtual IEnumerator ReconnectionProcess(string serverId)
        {
            var connection = serverConnections[serverId];
            
            while (connection.retryCount < connection.config.maxRetries && !connection.isHealthy)
            {
                yield return new WaitForSeconds(5f); // Wait 5 seconds between retries
                
                Logger.MCP($"Reconnection attempt {connection.retryCount + 1} for server: {serverId}");
                
                yield return StartCoroutine(SimulateConnection(connection));
                
                if (!connection.isHealthy)
                {
                    connection.retryCount++;
                }
            }

            if (!connection.isHealthy)
            {
                Logger.Error($"Failed to reconnect to server {serverId} after {connection.config.maxRetries} attempts");
                connection.status = MCPConnectionStatus.Error;
                OnConnectionStatusChanged?.Invoke(serverId, connection.status);
            }

            reconnectionCoroutines.Remove(serverId);
        }

        /// <summary>
        /// Track execution time for performance monitoring
        /// </summary>
        /// <param name="serverId">Server ID</param>
        /// <param name="executionTime">Execution time in milliseconds</param>
        protected virtual void TrackExecutionTime(string serverId, long executionTime)
        {
            if (!executionTimes.ContainsKey(serverId))
                executionTimes[serverId] = new List<long>();

            var times = executionTimes[serverId];
            times.Add(executionTime);
            
            // Keep only last 100 measurements
            if (times.Count > 100)
            {
                times.RemoveAt(0);
            }
        }

        #endregion

        #region Unity Lifecycle

        protected virtual void OnDestroy()
        {
            // Stop all reconnection coroutines
            foreach (var coroutine in reconnectionCoroutines.Values)
            {
                if (coroutine != null)
                    StopCoroutine(coroutine);
            }
            
            reconnectionCoroutines.Clear();
            
            // Disconnect from all servers
            foreach (var serverId in serverConnections.Keys.ToList())
            {
                DisconnectFromServer(serverId);
            }
            
            Logger.MCP("MCP Adapter destroyed and cleaned up");
        }

        #endregion
    }
}
