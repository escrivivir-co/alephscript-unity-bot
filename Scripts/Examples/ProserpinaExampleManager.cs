using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ProserpinaBot.Unity;
using ProserpinaBot.Utils;

namespace ProserpinaBot.Examples
{
    /// <summary>
    /// Example Unity manager showcasing ProserpinaBot integration
    /// This demonstrates how to use ProserpinaBot in a Unity project
    /// </summary>
    public class ProserpinaExampleManager : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] protected Button connectButton;
        [SerializeField] protected Button disconnectButton;
        [SerializeField] protected Button startSystemButton;
        [SerializeField] protected Button openWebConsoleButton;
        [SerializeField] protected Button healthCheckButton;
        [SerializeField] protected TextMeshProUGUI statusText;
        [SerializeField] protected TextMeshProUGUI healthText;
        [SerializeField] protected TextMeshProUGUI gameStateText;
        [SerializeField] protected TextMeshProUGUI logText;
        [SerializeField] protected ScrollRect logScrollRect;

        [Header("ProserpinaBot")]
        [SerializeField] protected ProserpinaMonoBehaviour proserpinaBot;
        [SerializeField] protected ProserpinaConfigSO configPreset;

        [Header("Example Settings")]
        [SerializeField] protected bool autoStartExample = true;
        [SerializeField] protected float uiUpdateInterval = 2f;
        [SerializeField] protected int maxLogLines = 50;

        // Example state
        protected bool isInitialized = false;
        protected Coroutine uiUpdateCoroutine;
        protected System.Collections.Generic.Queue<string> logQueue = new System.Collections.Generic.Queue<string>();

        #region Unity Lifecycle

        protected virtual void Start()
        {
            InitializeExample();
        }

        protected virtual void OnDestroy()
        {
            CleanupExample();
        }

        #endregion

        #region Example Initialization

        /// <summary>
        /// Initialize the example
        /// </summary>
        protected virtual void InitializeExample()
        {
            Logger.Info("Initializing ProserpinaBot Example");

            // Setup UI
            SetupUI();

            // Setup ProserpinaBot if not already configured
            SetupProserpinaBot();

            // Setup event handlers
            SetupEventHandlers();

            // Start UI updates
            StartUIUpdates();

            isInitialized = true;

            if (autoStartExample)
            {
                StartCoroutine(AutoStartSequence());
            }

            AddLogMessage("ProserpinaBot Example initialized");
        }

        /// <summary>
        /// Setup UI components
        /// </summary>
        protected virtual void SetupUI()
        {
            // Setup buttons
            if (connectButton != null)
                connectButton.onClick.AddListener(OnConnectButtonClicked);

            if (disconnectButton != null)
                disconnectButton.onClick.AddListener(OnDisconnectButtonClicked);

            if (startSystemButton != null)
                startSystemButton.onClick.AddListener(OnStartSystemButtonClicked);

            if (openWebConsoleButton != null)
                openWebConsoleButton.onClick.AddListener(OnOpenWebConsoleButtonClicked);

            if (healthCheckButton != null)
                healthCheckButton.onClick.AddListener(OnHealthCheckButtonClicked);

            // Initialize text displays
            UpdateStatusDisplay("Initializing...");
            UpdateHealthDisplay("Checking...");
            UpdateGameStateDisplay("Loading...");

            Logger.Info("UI components configured");
        }

        /// <summary>
        /// Setup ProserpinaBot component
        /// </summary>
        protected virtual void SetupProserpinaBot()
        {
            // Create ProserpinaBot if not assigned
            if (proserpinaBot == null)
            {
                var botObject = new GameObject("ProserpinaBot");
                botObject.transform.SetParent(transform);
                proserpinaBot = botObject.AddComponent<ProserpinaMonoBehaviour>();
            }

            // Apply preset configuration if available
            if (configPreset != null)
            {
                configPreset.ApplyToMonoBehaviour(proserpinaBot);
                AddLogMessage($"Applied configuration preset: {configPreset.PresetName}");
            }

            Logger.Info("ProserpinaBot component configured");
        }

        /// <summary>
        /// Setup event handlers for ProserpinaBot events
        /// </summary>
        protected virtual void SetupEventHandlers()
        {
            if (proserpinaBot?.unityEvents == null) return;

            // Connection events
            proserpinaBot.unityEvents.OnConnected.AddListener(() => {
                AddLogMessage("✅ ProserpinaBot connected successfully");
                UpdateStatusDisplay("Connected");
            });

            proserpinaBot.unityEvents.OnDisconnected.AddListener(() => {
                AddLogMessage("❌ ProserpinaBot disconnected");
                UpdateStatusDisplay("Disconnected");
            });

            proserpinaBot.unityEvents.OnConnectionError.AddListener((error) => {
                AddLogMessage($"❌ Connection error: {error}");
                UpdateStatusDisplay($"Error: {error}");
            });

            // Bot events
            proserpinaBot.unityEvents.OnBotInitialized.AddListener(() => {
                AddLogMessage("🤖 ProserpinaBot initialized");
                UpdateStatusDisplay("Initialized");
            });

            proserpinaBot.unityEvents.OnBotError.AddListener((error) => {
                AddLogMessage($"🤖 Bot error: {error}");
            });

            // Health events
            proserpinaBot.unityEvents.OnServerHealthChanged.AddListener((serverId, isHealthy) => {
                var status = isHealthy ? "✅" : "❌";
                AddLogMessage($"{status} Server {serverId}: {(isHealthy ? "Healthy" : "Unhealthy")}");
                UpdateHealthDisplay();
            });

            // Resource events
            proserpinaBot.unityEvents.OnResourceUpdated.AddListener((resourceId) => {
                AddLogMessage($"📊 Resource updated: {resourceId}");
                
                if (resourceId == "live-game-state")
                {
                    UpdateGameStateDisplay();
                }
            });

            // Game events
            proserpinaBot.unityEvents.OnGameStateChanged.AddListener((stateData) => {
                AddLogMessage($"🎮 Game state changed: {stateData}");
                UpdateGameStateDisplay();
            });

            Logger.Info("Event handlers configured");
        }

        #endregion

        #region UI Event Handlers

        /// <summary>
        /// Handle connect button click
        /// </summary>
        protected virtual void OnConnectButtonClicked()
        {
            AddLogMessage("🔌 Connecting to AlephScript server...");
            
            if (!proserpinaBot.IsInitialized)
            {
                proserpinaBot.Initialize();
            }
            else
            {
                proserpinaBot.Connect();
            }
        }

        /// <summary>
        /// Handle disconnect button click
        /// </summary>
        protected virtual void OnDisconnectButtonClicked()
        {
            AddLogMessage("🔌 Disconnecting from AlephScript server...");
            proserpinaBot.Disconnect();
        }

        /// <summary>
        /// Handle start system button click
        /// </summary>
        protected virtual void OnStartSystemButtonClicked()
        {
            AddLogMessage("🚀 Starting system...");
            proserpinaBot.StartSystem();
        }

        /// <summary>
        /// Handle open web console button click
        /// </summary>
        protected virtual void OnOpenWebConsoleButtonClicked()
        {
            AddLogMessage("🌐 Opening web console...");
            proserpinaBot.OpenWebConsole(8080);
        }

        /// <summary>
        /// Handle health check button click
        /// </summary>
        protected virtual void OnHealthCheckButtonClicked()
        {
            AddLogMessage("🔍 Performing health check...");
            UpdateHealthDisplay();
            
            // Example of executing MCP tool
            StartCoroutine(PerformExampleHealthCheck());
        }

        #endregion

        #region UI Updates

        /// <summary>
        /// Start UI update coroutines
        /// </summary>
        protected virtual void StartUIUpdates()
        {
            if (uiUpdateCoroutine == null)
            {
                uiUpdateCoroutine = StartCoroutine(UIUpdateLoop());
            }
        }

        /// <summary>
        /// Stop UI updates
        /// </summary>
        protected virtual void StopUIUpdates()
        {
            if (uiUpdateCoroutine != null)
            {
                StopCoroutine(uiUpdateCoroutine);
                uiUpdateCoroutine = null;
            }
        }

        /// <summary>
        /// UI update loop
        /// </summary>
        /// <returns>Coroutine</returns>
        protected virtual IEnumerator UIUpdateLoop()
        {
            while (isInitialized)
            {
                try
                {
                    UpdateStatusDisplay();
                    UpdateHealthDisplay();
                    UpdateGameStateDisplay();
                }
                catch (Exception ex)
                {
                    Logger.Error($"Error in UI update loop: {ex.Message}");
                }

                yield return new WaitForSeconds(uiUpdateInterval);
            }
        }

        /// <summary>
        /// Update status display
        /// </summary>
        /// <param name="customStatus">Custom status message</param>
        protected virtual void UpdateStatusDisplay(string customStatus = null)
        {
            if (statusText == null) return;

            string status;
            if (!string.IsNullOrEmpty(customStatus))
            {
                status = customStatus;
            }
            else if (proserpinaBot != null)
            {
                var botStatus = proserpinaBot.GetBotStatus();
                status = $"Status: {(proserpinaBot.IsConnected ? "Connected" : "Disconnected")}\n";
                status += $"Initialized: {proserpinaBot.IsInitialized}\n";
                status += $"Config: {proserpinaBot.Config?.name ?? "None"}";
            }
            else
            {
                status = "ProserpinaBot not configured";
            }

            statusText.text = status;
        }

        /// <summary>
        /// Update health display
        /// </summary>
        /// <param name="customHealth">Custom health message</param>
        protected virtual void UpdateHealthDisplay(string customHealth = null)
        {
            if (healthText == null) return;

            string health;
            if (!string.IsNullOrEmpty(customHealth))
            {
                health = customHealth;
            }
            else if (proserpinaBot?.IsInitialized == true)
            {
                var healthSummary = proserpinaBot.GetMCPHealthSummary();
                health = $"MCP Servers: {healthSummary}";
            }
            else
            {
                health = "Health check unavailable";
            }

            healthText.text = health;
        }

        /// <summary>
        /// Update game state display
        /// </summary>
        /// <param name="customGameState">Custom game state message</param>
        protected virtual void UpdateGameStateDisplay(string customGameState = null)
        {
            if (gameStateText == null) return;

            string gameState;
            if (!string.IsNullOrEmpty(customGameState))
            {
                gameState = customGameState;
            }
            else if (proserpinaBot?.IsInitialized == true)
            {
                var gameStateJson = proserpinaBot.GetLiveGameStateJson();
                gameState = $"Game State:\n{gameStateJson}";
            }
            else
            {
                gameState = "Game state unavailable";
            }

            gameStateText.text = gameState;
        }

        /// <summary>
        /// Add message to log display
        /// </summary>
        /// <param name="message">Log message</param>
        protected virtual void AddLogMessage(string message)
        {
            var timestamp = DateTime.Now.ToString("HH:mm:ss");
            var logMessage = $"[{timestamp}] {message}";
            
            logQueue.Enqueue(logMessage);
            
            // Limit log lines
            while (logQueue.Count > maxLogLines)
            {
                logQueue.Dequeue();
            }

            // Update log display
            if (logText != null)
            {
                logText.text = string.Join("\n", logQueue.ToArray());
                
                // Scroll to bottom
                if (logScrollRect != null)
                {
                    Canvas.ForceUpdateCanvases();
                    logScrollRect.verticalNormalizedPosition = 0f;
                }
            }
        }

        #endregion

        #region Example Operations

        /// <summary>
        /// Auto-start sequence for demonstration
        /// </summary>
        /// <returns>Coroutine</returns>
        protected virtual IEnumerator AutoStartSequence()
        {
            AddLogMessage("🚀 Starting auto-start sequence...");

            // Wait a moment for UI to initialize
            yield return new WaitForSeconds(1f);

            // Initialize ProserpinaBot
            AddLogMessage("Initializing ProserpinaBot...");
            proserpinaBot.Initialize();

            // Wait for initialization
            yield return new WaitUntil(() => proserpinaBot.IsInitialized);
            AddLogMessage("✅ ProserpinaBot initialized");

            // Wait a moment
            yield return new WaitForSeconds(2f);

            // Connect
            AddLogMessage("Connecting to server...");
            proserpinaBot.Connect();

            // Wait for connection
            var maxWaitTime = 10f;
            var waitTime = 0f;
            while (!proserpinaBot.IsConnected && waitTime < maxWaitTime)
            {
                yield return new WaitForSeconds(0.5f);
                waitTime += 0.5f;
            }

            if (proserpinaBot.IsConnected)
            {
                AddLogMessage("✅ Connected successfully");
                
                // Wait a moment and perform health check
                yield return new WaitForSeconds(2f);
                AddLogMessage("Performing initial health check...");
                UpdateHealthDisplay();
            }
            else
            {
                AddLogMessage("❌ Connection timeout - check server availability");
            }

            AddLogMessage("🚀 Auto-start sequence completed");
        }

        /// <summary>
        /// Perform example health check with MCP tools
        /// </summary>
        /// <returns>Coroutine</returns>
        protected virtual IEnumerator PerformExampleHealthCheck()
        {
            if (!proserpinaBot.IsInitialized)
            {
                AddLogMessage("❌ Cannot perform health check - bot not initialized");
                yield break;
            }

            AddLogMessage("🔍 Executing MCP health check tools...");

            // Example: Try to execute MCP tools
            var servers = new[] { "xplus1-mcp-machine", "wiki-mcp-browser", "mcp-service-launcher" };
            
            foreach (var serverId in servers)
            {
                try
                {
                    AddLogMessage($"Checking server: {serverId}");
                    
                    // Execute a simple tool to test connectivity
                    var result = proserpinaBot.ExecuteMCPTool(serverId, "get_server_status", "{}");
                    
                    if (!string.IsNullOrEmpty(result) && result != "{}")
                    {
                        AddLogMessage($"✅ {serverId}: Responsive");
                    }
                    else
                    {
                        AddLogMessage($"❌ {serverId}: No response");
                    }
                }
                catch (Exception ex)
                {
                    AddLogMessage($"❌ {serverId}: Error - {ex.Message}");
                }

                yield return new WaitForSeconds(0.5f);
            }

            AddLogMessage("🔍 Health check completed");
        }

        #endregion

        #region Cleanup

        /// <summary>
        /// Cleanup example resources
        /// </summary>
        protected virtual void CleanupExample()
        {
            StopUIUpdates();
            isInitialized = false;

            // Cleanup UI event handlers
            if (connectButton != null)
                connectButton.onClick.RemoveAllListeners();
            
            if (disconnectButton != null)
                disconnectButton.onClick.RemoveAllListeners();
                
            if (startSystemButton != null)
                startSystemButton.onClick.RemoveAllListeners();
                
            if (openWebConsoleButton != null)
                openWebConsoleButton.onClick.RemoveAllListeners();
                
            if (healthCheckButton != null)
                healthCheckButton.onClick.RemoveAllListeners();

            Logger.Info("ProserpinaBot Example cleaned up");
        }

        #endregion

        #region Context Menu Methods (for development)

        [ContextMenu("Test Connect")]
        protected void TestConnect()
        {
            if (Application.isPlaying)
            {
                OnConnectButtonClicked();
            }
        }

        [ContextMenu("Test Health Check")]
        protected void TestHealthCheck()
        {
            if (Application.isPlaying)
            {
                OnHealthCheckButtonClicked();
            }
        }

        [ContextMenu("Add Test Log")]
        protected void AddTestLog()
        {
            if (Application.isPlaying)
            {
                AddLogMessage("Test log message from context menu");
            }
        }

        [ContextMenu("Clear Logs")]
        protected void ClearLogs()
        {
            if (Application.isPlaying)
            {
                logQueue.Clear();
                if (logText != null)
                    logText.text = "";
            }
        }

        #endregion
    }
}
