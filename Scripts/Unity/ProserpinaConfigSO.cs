using System;
using System.Collections.Generic;
using UnityEngine;
using ProserpinaBot.Core;
using ProserpinaBot.MCP;

namespace ProserpinaBot.Unity
{
    /// <summary>
    /// ScriptableObject configuration for ProserpinaBot
    /// Allows persistent configuration that can be shared across scenes
    /// </summary>
    [CreateAssetMenu(fileName = "ProserpinaConfig", menuName = "ProserpinaBot/Configuration", order = 1)]
    public class ProserpinaConfigSO : ScriptableObject
    {
        [Header("Basic Configuration")]
        [SerializeField] protected string botName = "ProserpinaBot_Unity";
        [SerializeField] protected string serverUrl = "http://localhost:3000";
        [SerializeField] protected string serverNamespace = "/runtime";
        [SerializeField] protected bool autoConnect = true;

        [Header("Features")]
        [SerializeField] protected List<string> devOpsFeatures = new List<string>
        {
            "DevOps_Operations",
            "MCP_Server_Control", 
            "Plugin_Management"
        };

        [Header("MCP Servers")]
        [SerializeField] protected List<MCPServerConfigSO> mcpServers = new List<MCPServerConfigSO>();

        [Header("Monitoring")]
        [SerializeField] protected bool enableHealthMonitoring = true;
        [SerializeField] protected bool enableResourceManagement = true;
        [SerializeField] protected bool enablePluginSystem = true;
        [SerializeField] protected float healthCheckInterval = 30f;

        [Header("Advanced Settings")]
        [SerializeField] protected bool clearStateOnPlayStep = true;
        [SerializeField] protected int reconnectDelay = 1000;
        [SerializeField] protected int maxReconnectAttempts = 5;
        [SerializeField] protected bool enableLogging = true;

        // Public properties
        public string BotName => botName;
        public string ServerUrl => serverUrl;
        public string ServerNamespace => serverNamespace;
        public bool AutoConnect => autoConnect;
        public List<string> DevOpsFeatures => new List<string>(devOpsFeatures);
        public bool EnableHealthMonitoring => enableHealthMonitoring;
        public bool EnableResourceManagement => enableResourceManagement;
        public bool EnablePluginSystem => enablePluginSystem;
        public float HealthCheckInterval => healthCheckInterval;

        /// <summary>
        /// Convert ScriptableObject configuration to runtime configuration
        /// </summary>
        /// <returns>Runtime ProserpinaConfig</returns>
        public virtual ProserpinaConfig ToRuntimeConfig()
        {
            var config = new ProserpinaConfig
            {
                name = botName,
                url = serverUrl,
                namespaceString = serverNamespace,
                autoConnect = autoConnect,
                clearStateOnPlayStep = clearStateOnPlayStep,
                reconnectDelay = reconnectDelay,
                maxReconnectAttempts = maxReconnectAttempts,
                enableLogging = enableLogging,
                enableHealthMonitoring = enableHealthMonitoring,
                enableResourceManagement = enableResourceManagement,
                enablePluginSystem = enablePluginSystem,
                healthCheckInterval = healthCheckInterval
            };

            // Copy features
            config.features.Clear();
            config.features.AddRange(devOpsFeatures);
            config.devOpsFeatures.Clear();
            config.devOpsFeatures.AddRange(devOpsFeatures);

            // Convert MCP servers
            config.mcpServers.Clear();
            foreach (var mcpServerSO in mcpServers)
            {
                if (mcpServerSO != null)
                {
                    config.mcpServers.Add(mcpServerSO.ToRuntimeConfig());
                }
            }

            return config;
        }

        /// <summary>
        /// Update configuration from runtime config
        /// </summary>
        /// <param name="runtimeConfig">Runtime configuration</param>
        public virtual void FromRuntimeConfig(ProserpinaConfig runtimeConfig)
        {
            botName = runtimeConfig.name;
            serverUrl = runtimeConfig.url;
            serverNamespace = runtimeConfig.namespaceString;
            autoConnect = runtimeConfig.autoConnect;
            clearStateOnPlayStep = runtimeConfig.clearStateOnPlayStep;
            reconnectDelay = runtimeConfig.reconnectDelay;
            maxReconnectAttempts = runtimeConfig.maxReconnectAttempts;
            enableLogging = runtimeConfig.enableLogging;
            enableHealthMonitoring = runtimeConfig.enableHealthMonitoring;
            enableResourceManagement = runtimeConfig.enableResourceManagement;
            enablePluginSystem = runtimeConfig.enablePluginSystem;
            healthCheckInterval = runtimeConfig.healthCheckInterval;

            // Copy features
            devOpsFeatures.Clear();
            devOpsFeatures.AddRange(runtimeConfig.devOpsFeatures);

            // Note: MCP servers would need to be manually updated due to ScriptableObject references
        }

        /// <summary>
        /// Add default MCP servers if none are configured
        /// </summary>
        [ContextMenu("Add Default MCP Servers")]
        public virtual void AddDefaultMCPServers()
        {
            if (mcpServers.Count > 0)
            {
                Debug.Log("MCP servers already configured");
                return;
            }

            // Create default server configurations
            var defaultServers = new[]
            {
                new { id = "xplus1-mcp-machine", name = "X+1 MCP Machine", url = "http://localhost:3001" },
                new { id = "wiki-mcp-browser", name = "Wiki MCP Browser", url = "http://localhost:3002" },
                new { id = "mcp-service-launcher", name = "MCP Service Launcher", url = "http://localhost:3050" }
            };

            foreach (var serverInfo in defaultServers)
            {
                var serverConfig = CreateInstance<MCPServerConfigSO>();
                serverConfig.name = serverInfo.name;
                // Note: In a real implementation, you'd properly create and save these as assets
                // For this example, we'll create them in memory
                
                mcpServers.Add(serverConfig);
            }

            Debug.Log($"Added {defaultServers.Length} default MCP servers");
        }

        /// <summary>
        /// Validate configuration
        /// </summary>
        /// <returns>True if configuration is valid</returns>
        public virtual bool ValidateConfiguration()
        {
            var errors = new List<string>();

            if (string.IsNullOrEmpty(botName))
                errors.Add("Bot name is required");

            if (string.IsNullOrEmpty(serverUrl))
                errors.Add("Server URL is required");

            if (healthCheckInterval <= 0)
                errors.Add("Health check interval must be positive");

            if (errors.Count > 0)
            {
                Debug.LogError($"Configuration validation failed:\n{string.Join("\n", errors)}");
                return false;
            }

            return true;
        }

        /// <summary>
        /// Reset to default values
        /// </summary>
        [ContextMenu("Reset to Defaults")]
        public virtual void ResetToDefaults()
        {
            botName = "ProserpinaBot_Unity";
            serverUrl = "http://localhost:3000";
            serverNamespace = "/runtime";
            autoConnect = true;
            
            devOpsFeatures.Clear();
            devOpsFeatures.AddRange(new[] { "DevOps_Operations", "MCP_Server_Control", "Plugin_Management" });
            
            mcpServers.Clear();
            
            enableHealthMonitoring = true;
            enableResourceManagement = true;
            enablePluginSystem = true;
            healthCheckInterval = 30f;
            
            clearStateOnPlayStep = true;
            reconnectDelay = 1000;
            maxReconnectAttempts = 5;
            enableLogging = true;

            Debug.Log("Configuration reset to defaults");
        }
    }

    /// <summary>
    /// ScriptableObject for MCP Server configuration
    /// </summary>
    [CreateAssetMenu(fileName = "MCPServerConfig", menuName = "ProserpinaBot/MCP Server Config", order = 2)]
    public class MCPServerConfigSO : ScriptableObject
    {
        [Header("Server Information")]
        [SerializeField] protected string serverId = "server-id";
        [SerializeField] protected string serverName = "MCP Server";
        [SerializeField] protected string serverUrl = "http://localhost:3000";

        [Header("Connection Settings")]
        [SerializeField] protected int timeout = 5000;
        [SerializeField] protected int maxRetries = 2;
        [SerializeField] protected bool autoReconnect = true;

        [Header("Custom Settings")]
        [SerializeField] protected List<CustomSetting> customSettings = new List<CustomSetting>();

        // Public properties
        public string ServerId => serverId;
        public string ServerName => serverName;
        public string ServerUrl => serverUrl;
        public int Timeout => timeout;
        public int MaxRetries => maxRetries;
        public bool AutoReconnect => autoReconnect;

        /// <summary>
        /// Convert to runtime MCP server configuration
        /// </summary>
        /// <returns>Runtime MCPServerConfig</returns>
        public virtual MCPServerConfig ToRuntimeConfig()
        {
            var config = new MCPServerConfig
            {
                id = serverId,
                name = serverName,
                url = serverUrl,
                timeout = timeout,
                maxRetries = maxRetries,
                autoReconnect = autoReconnect
            };

            // Convert custom settings
            foreach (var setting in customSettings)
            {
                config.customSettings[setting.key] = setting.value;
            }

            return config;
        }

        /// <summary>
        /// Update from runtime configuration
        /// </summary>
        /// <param name="runtimeConfig">Runtime configuration</param>
        public virtual void FromRuntimeConfig(MCPServerConfig runtimeConfig)
        {
            serverId = runtimeConfig.id;
            serverName = runtimeConfig.name;
            serverUrl = runtimeConfig.url;
            timeout = runtimeConfig.timeout;
            maxRetries = runtimeConfig.maxRetries;
            autoReconnect = runtimeConfig.autoReconnect;

            // Convert custom settings
            customSettings.Clear();
            if (runtimeConfig.customSettings != null)
            {
                foreach (var kvp in runtimeConfig.customSettings)
                {
                    customSettings.Add(new CustomSetting
                    {
                        key = kvp.Key,
                        value = kvp.Value?.ToString() ?? ""
                    });
                }
            }
        }

        /// <summary>
        /// Validate server configuration
        /// </summary>
        /// <returns>True if valid</returns>
        public virtual bool ValidateConfiguration()
        {
            if (string.IsNullOrEmpty(serverId) || string.IsNullOrEmpty(serverName) || string.IsNullOrEmpty(serverUrl))
            {
                Debug.LogError($"MCP Server configuration incomplete: {name}");
                return false;
            }

            if (timeout <= 0 || maxRetries < 0)
            {
                Debug.LogError($"Invalid timeout or retry settings: {name}");
                return false;
            }

            return true;
        }
    }

    /// <summary>
    /// Custom setting for MCP servers
    /// </summary>
    [Serializable]
    public class CustomSetting
    {
        public string key;
        public string value;
    }

    /// <summary>
    /// ProserpinaBot preset configurations
    /// </summary>
    [CreateAssetMenu(fileName = "ProserpinaPreset", menuName = "ProserpinaBot/Preset Configuration", order = 3)]
    public class ProserpinaPresetSO : ScriptableObject
    {
        [Header("Preset Information")]
        [SerializeField] protected string presetName = "Default Preset";
        [SerializeField] protected string description = "Default ProserpinaBot configuration";
        [SerializeField] protected string version = "1.0.0";

        [Header("Configuration")]
        [SerializeField] protected ProserpinaConfigSO configuration;

        [Header("Additional Settings")]
        [SerializeField] protected bool includeExamplePrompts = true;
        [SerializeField] protected bool includeTestData = false;

        // Public properties
        public string PresetName => presetName;
        public string Description => description;
        public string Version => version;
        public ProserpinaConfigSO Configuration => configuration;
        public bool IncludeExamplePrompts => includeExamplePrompts;
        public bool IncludeTestData => includeTestData;

        /// <summary>
        /// Apply this preset to a ProserpinaMonoBehaviour
        /// </summary>
        /// <param name="proserpinaMono">ProserpinaMonoBehaviour to configure</param>
        public virtual void ApplyToMonoBehaviour(ProserpinaMonoBehaviour proserpinaMono)
        {
            if (configuration != null && proserpinaMono != null)
            {
                var runtimeConfig = configuration.ToRuntimeConfig();
                proserpinaMono.UpdateConfiguration(runtimeConfig);
                
                Debug.Log($"Applied preset '{presetName}' to ProserpinaMonoBehaviour");
            }
            else
            {
                Debug.LogError("Cannot apply preset - missing configuration or target");
            }
        }

        /// <summary>
        /// Create runtime configuration from this preset
        /// </summary>
        /// <returns>Runtime configuration</returns>
        public virtual ProserpinaConfig CreateRuntimeConfig()
        {
            if (configuration == null)
            {
                Debug.LogError($"Preset '{presetName}' has no configuration");
                return new ProserpinaConfig();
            }

            var config = configuration.ToRuntimeConfig();
            
            // Apply preset-specific modifications
            if (includeExamplePrompts)
            {
                // Add example prompts flag or modify configuration
                config.features.Add("Example_Prompts");
            }

            if (includeTestData)
            {
                // Add test data flag
                config.features.Add("Test_Data");
            }

            return config;
        }

        /// <summary>
        /// Validate preset
        /// </summary>
        /// <returns>True if preset is valid</returns>
        public virtual bool ValidatePreset()
        {
            if (configuration == null)
            {
                Debug.LogError($"Preset '{presetName}' has no configuration");
                return false;
            }

            if (!configuration.ValidateConfiguration())
            {
                Debug.LogError($"Preset '{presetName}' has invalid configuration");
                return false;
            }

            return true;
        }
    }
}
