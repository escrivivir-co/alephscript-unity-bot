using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ProserpinaBot.Utils;
using Newtonsoft.Json;

namespace ProserpinaBot.Core
{
    /// <summary>
    /// AlephScript client configuration
    /// </summary>
    [Serializable]
    public class AlephScriptConfig : SocketClientConfig
    {
        [Header("AlephScript Specific")]
        public List<string> subscriptions = new List<string>
        {
            "GET_LIST_OF_THREADS",
            "GET_ENGINE", 
            "SET_DOMAIN_BASE_DATA",
            "SET_MODEL_RPC_DATA",
            "SET_EXECUTION_PROCESS"
        };

        public bool clearStateOnPlayStep = true;
        public List<string> features = new List<string>();

        public AlephScriptConfig()
        {
            url = "http://localhost:3000";
            namespaceString = "/runtime";
            name = "AlephScriptClient";
        }
    }

    /// <summary>
    /// AlephScript client implementation for Unity
    /// Equivalent to AlephScriptClient.ts in TypeScript
    /// Extends SocketClient with AlephScript-specific functionality
    /// </summary>
    public class AlephScriptClient : SocketClient
    {
        [Header("AlephScript Configuration")]
        [SerializeField] protected AlephScriptConfig alephConfig;

        [Header("AlephScript State")]
        [SerializeField] protected List<object> threads = new List<object>();
        [SerializeField] protected Bloque currentBloque;

        // Channel integration (for orchestrator communication)
        protected IChannelSystem channelSystem;
        protected List<IDisposable> channelSubscriptions = new List<IDisposable>();

        // Events specific to AlephScript
        public event Action<SocketEventArgs> OnListOfThreadsRequested;
        public event Action<SocketEventArgs> OnEngineRequested;
        public event Action<SocketEventArgs> OnDomainDataSet;
        public event Action<SocketEventArgs> OnModelRPCDataSet;
        public event Action<object[]> OnHealthCheck;
        public event Action<object[]> OnSystemError;
        public event Action<object[]> OnSystemWarning;

        #region Unity Lifecycle

        protected override void Awake()
        {
            base.Awake();
            
            if (alephConfig == null)
            {
                alephConfig = new AlephScriptConfig();
            }
            
            // Set base config from aleph config
            config = alephConfig;

            // Initialize current block
            currentBloque = new Bloque();
        }

        protected override void Start()
        {
            // Setup AlephScript-specific initialization triggers
            SetupAlephScriptTriggers();
            
            base.Start();
        }

        protected override void OnDestroy()
        {
            CleanupChannelIntegration();
            base.OnDestroy();
        }

        #endregion

        #region Public API

        /// <summary>
        /// Initialize AlephScript client with specific configuration
        /// </summary>
        /// <param name="alephConfig">AlephScript configuration</param>
        public virtual void Initialize(AlephScriptConfig alephConfig)
        {
            this.alephConfig = alephConfig;
            base.Initialize(alephConfig);
        }

        /// <summary>
        /// Initialize system channel integration for health check broadcasting
        /// Equivalent to initializeSysChannelIntegration in TypeScript
        /// </summary>
        /// <param name="channelSystem">Channel system for orchestrator communication</param>
        public virtual void InitializeChannelIntegration(IChannelSystem channelSystem)
        {
            this.channelSystem = channelSystem;

            // Subscribe to UI channel
            var uiSubscription = channelSystem.SubscribeToUI((message) => {
                Logger.Info($"UI input received: {message}");
            });

            // Subscribe to render requests
            var renderSubscription = channelSystem.SubscribeToRenderRequests((message) => {
                Logger.Info($"Render request received: {message}");
                HandleRenderRequest(message);
            });

            // Subscribe to health check messages
            var healthSubscription = channelSystem.SubscribeToHealthChecks((message) => {
                Logger.Info($"Health check received: {message}");
                HandleSystemHealthCheck(message);
            });

            // Subscribe to error messages
            var errorSubscription = channelSystem.SubscribeToErrors((message) => {
                HandleSystemError(message);
            });

            // Subscribe to warning messages
            var warningSubscription = channelSystem.SubscribeToWarnings((message) => {
                HandleSystemWarning(message);
            });

            // Store subscriptions for cleanup
            channelSubscriptions.Add(uiSubscription);
            channelSubscriptions.Add(renderSubscription);
            channelSubscriptions.Add(healthSubscription);
            channelSubscriptions.Add(errorSubscription);
            channelSubscriptions.Add(warningSubscription);

            Logger.Info($"🔌 AlephScript client {config.name} connected to channel system");
        }

        /// <summary>
        /// Execute the main AlephScript run sequence (equivalent to run() in TypeScript)
        /// </summary>
        public virtual void Run()
        {
            Logger.Info("Socket.Connected - Starting AlephScript run sequence");

            // Make master with basic features
            Room("MAKE_MASTER", new { features = new string[0] });
            
            // Make master with specific features for IDE-app
            Room("MAKE_MASTER", new { features = alephConfig.features.ToArray() }, "IDE-app");

            // Unsubscribe from all current subscriptions
            foreach (var subscription in alephConfig.subscriptions)
            {
                Off(subscription);
            }

            // Setup AlephScript-specific event handlers
            SetupAlephScriptEventHandlers();
        }

        #endregion

        #region Protected Methods

        /// <summary>
        /// Setup AlephScript-specific initialization triggers
        /// </summary>
        protected virtual void SetupAlephScriptTriggers()
        {
            AddInitTrigger(() => {
                Logger.Info("Executing AlephScript initialization trigger");
                Run();
            });
        }

        /// <summary>
        /// Setup AlephScript-specific event handlers
        /// </summary>
        protected virtual void SetupAlephScriptEventHandlers()
        {
            // Handle GET_LIST_OF_THREADS
            On("GET_LIST_OF_THREADS", (args) => {
                var eventArgs = new SocketEventArgs("GET_LIST_OF_THREADS", args);
                Logger.Info($"Received GET_LIST_OF_THREADS from: {GetRequesterName(args)}");
                
                OnListOfThreadsRequested?.Invoke(eventArgs);
                SendFrameworkState(args);
            });

            // Handle SET_DOMAIN_BASE_DATA
            On("SET_DOMAIN_BASE_DATA", (args) => {
                var eventArgs = new SocketEventArgs("SET_DOMAIN_BASE_DATA", args);
                Logger.Info("Received SET_DOMAIN_BASE_DATA");
                
                ProcessDomainBaseData(args);
                OnDomainDataSet?.Invoke(eventArgs);
                SendFrameworkState(args);
            });

            // Handle SET_MODEL_RPC_DATA
            On("SET_MODEL_RPC_DATA", (args) => {
                var eventArgs = new SocketEventArgs("SET_MODEL_RPC_DATA", args);
                Logger.Info("Received SET_MODEL_RPC_DATA");
                
                ProcessModelRPCData(args);
                OnModelRPCDataSet?.Invoke(eventArgs);
                SendFrameworkState(args);
            });

            // Handle GET_ENGINE
            On("GET_ENGINE", (args) => {
                var eventArgs = new SocketEventArgs("GET_ENGINE", args);
                Logger.Info("Received GET_ENGINE");
                
                ProcessEngineCommand(args);
                OnEngineRequested?.Invoke(eventArgs);
                SendFrameworkState(args);
            });

            // Health check events (from sys channel integration)
            On("SYS_HEALTH_CHECK", (args) => {
                OnHealthCheck?.Invoke(args);
            });

            On("SYS_ERROR", (args) => {
                OnSystemError?.Invoke(args);
            });

            On("SYS_WARNING", (args) => {
                OnSystemWarning?.Invoke(args);
            });
        }

        /// <summary>
        /// Process domain base data (equivalent to SET_DOMAIN_BASE_DATA handler in TypeScript)
        /// </summary>
        /// <param name="args">Event arguments</param>
        protected virtual void ProcessDomainBaseData(object[] args)
        {
            if (args.Length == 0) return;

            try
            {
                var rData = JsonConvert.DeserializeObject<Dictionary<string, object>>(args[0].ToString());
                var action = rData.ContainsKey("action") ? rData["action"].ToString() : "";
                var engine = rData.ContainsKey("engine") ? rData["engine"] : null;

                Logger.Info($"Processing domain base data - Action: {action}");

                if (action == "SET_DATA" && engine != null)
                {
                    // Process the domain data update
                    // In the TypeScript version, this updates the mundo.modelo properties
                    var engineIndex = Convert.ToInt32(engine);
                    if (engineIndex >= 0 && engineIndex < threads.Count)
                    {
                        // Update thread data (simplified implementation)
                        Logger.Info($"Updated domain data for engine {engineIndex}");
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Error($"Error processing domain base data: {ex.Message}");
            }
        }

        /// <summary>
        /// Process model RPC data (equivalent to SET_MODEL_RPC_DATA handler in TypeScript)
        /// </summary>
        /// <param name="args">Event arguments</param>
        protected virtual void ProcessModelRPCData(object[] args)
        {
            if (args.Length == 0) return;

            try
            {
                var rData = JsonConvert.DeserializeObject<Dictionary<string, object>>(args[0].ToString());
                var action = rData.ContainsKey("action") ? rData["action"].ToString() : "";
                var engine = rData.ContainsKey("engine") ? rData["engine"] : null;

                Logger.Info($"Processing model RPC data - Action: {action}");

                if (action == "SET_DATA" && engine != null)
                {
                    // Process the RPC data update
                    var engineIndex = Convert.ToInt32(engine);
                    if (engineIndex >= 0 && engineIndex < threads.Count)
                    {
                        Logger.Info($"Updated RPC data for engine {engineIndex}");
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Error($"Error processing model RPC data: {ex.Message}");
            }
        }

        /// <summary>
        /// Process engine commands (equivalent to GET_ENGINE handler in TypeScript)
        /// </summary>
        /// <param name="args">Event arguments</param>
        protected virtual void ProcessEngineCommand(object[] args)
        {
            if (args.Length == 0) return;

            try
            {
                var rData = JsonConvert.DeserializeObject<Dictionary<string, object>>(args[0].ToString());
                var actionData = rData.ContainsKey("data") ? rData["data"] as Dictionary<string, object> : null;
                
                if (actionData == null) return;

                var action = actionData.ContainsKey("action") ? actionData["action"].ToString() : "";
                var engine = actionData.ContainsKey("engine") ? actionData["engine"] : null;

                Logger.Info($"Processing engine command - Action: {action}");

                // Clear state if configured to do so (equivalent to BORRAR_ESTADO_A_CADA_PLAY_STEP)
                if (alephConfig.clearStateOnPlayStep)
                {
                    ClearBloqueState();
                }

                // Process the action based on RunState
                if (Enum.TryParse<RunState>(action, out var runState))
                {
                    ProcessRunStateAction(runState, engine);
                }
                else
                {
                    Logger.Warning($"Unknown action: {action}");
                }
            }
            catch (Exception ex)
            {
                Logger.Error($"Error processing engine command: {ex.Message}");
            }
        }

        /// <summary>
        /// Process run state actions (equivalent to switch statement in TypeScript GET_ENGINE handler)
        /// </summary>
        /// <param name="runState">Run state to process</param>
        /// <param name="engine">Engine reference</param>
        protected virtual void ProcessRunStateAction(RunState runState, object engine)
        {
            var engineIndex = engine != null ? Convert.ToInt32(engine) : -1;
            
            Logger.Info($"Processing run state: {runState} for engine: {engineIndex}");

            switch (runState)
            {
                case RunState.PLAY:
                case RunState.PLAY_STEP:
                    Logger.Info($"Starting/Resuming engine {engineIndex}");
                    MenuAnswer(engine, runState);
                    break;

                case RunState.STOP:
                    Logger.Info($"Stopping engine {engineIndex}");
                    break;

                case RunState.PAUSE:
                    Logger.Info($"Pausing engine {engineIndex}");
                    break;

                default:
                    Logger.Warning($"Unknown run state: {runState}");
                    break;
            }
        }

        /// <summary>
        /// Handle render requests from channel system
        /// </summary>
        /// <param name="message">Render request message</param>
        protected virtual void HandleRenderRequest(object message)
        {
            Logger.Info($"AlephScriptClient render request received: {message}");
            // Implement render request handling logic here
        }

        /// <summary>
        /// Handle health check messages and broadcast to /runtime
        /// Equivalent to handleSysHealthCheck in TypeScript
        /// </summary>
        /// <param name="message">Health check message</param>
        protected virtual void HandleSystemHealthCheck(object message)
        {
            try
            {
                var healthData = JsonConvert.DeserializeObject<HealthCheckData>(message.ToString());
                
                // Broadcast health check to /runtime namespace
                var broadcastData = new
                {
                    serviceId = healthData.serviceId,
                    health = healthData.health,
                    message = healthData.message,
                    timestamp = healthData.timestamp,
                    source = healthData.source
                };

                SimulateEmit("SYS_HEALTH_CHECK", broadcastData);

                Logger.HealthCheck(healthData.serviceId, healthData.health, 
                    $"Broadcasting to /runtime - {healthData.message}");
            }
            catch (Exception ex)
            {
                Logger.Error($"Error handling system health check: {ex.Message}");
            }
        }

        /// <summary>
        /// Handle system error messages and broadcast to /runtime
        /// Equivalent to handleSysError in TypeScript
        /// </summary>
        /// <param name="message">Error message</param>
        protected virtual void HandleSystemError(object message)
        {
            try
            {
                // Broadcast error to /runtime namespace
                SimulateEmit("SYS_ERROR", message);
                Logger.Error($"Broadcasting system error to /runtime: {message}");
            }
            catch (Exception ex)
            {
                Logger.Error($"Error handling system error: {ex.Message}");
            }
        }

        /// <summary>
        /// Handle system warning messages and broadcast to /runtime
        /// Equivalent to handleSysWarning in TypeScript
        /// </summary>
        /// <param name="message">Warning message</param>
        protected virtual void HandleSystemWarning(object message)
        {
            try
            {
                // Broadcast warning to /runtime namespace
                SimulateEmit("SYS_WARNING", message);
                Logger.Warning($"Broadcasting system warning to /runtime: {message}");
            }
            catch (Exception ex)
            {
                Logger.Error($"Error handling system warning: {ex.Message}");
            }
        }

        /// <summary>
        /// Menu answer implementation (equivalent to menuAnswer in TypeScript)
        /// </summary>
        /// <param name="engine">Engine reference</param>
        /// <param name="action">Action to perform</param>
        protected virtual void MenuAnswer(object engine, object action)
        {
            Logger.Info($"MenuAnswer called with engine: {engine}, action: {action}");
            // Implement menu answer logic here
        }

        /// <summary>
        /// Send framework state (equivalent to sendFrameworkState in TypeScript)
        /// </summary>
        /// <param name="args">Original arguments to respond to</param>
        protected virtual void SendFrameworkState(object[] args)
        {
            Logger.Info($"Sending framework state for args: {args?.Length ?? 0}");
            // Implement framework state sending logic here
        }

        /// <summary>
        /// Clear the current block state (equivalent to clearing Bloque.estado in TypeScript)
        /// </summary>
        protected virtual void ClearBloqueState()
        {
            if (currentBloque?.estado != null)
            {
                currentBloque.estado.Clear();
                Logger.Verbose("Cleared block state");
            }
        }

        /// <summary>
        /// Get requester name from event arguments
        /// </summary>
        /// <param name="args">Event arguments</param>
        /// <returns>Requester name or "unknown"</returns>
        protected virtual string GetRequesterName(object[] args)
        {
            if (args.Length == 0) return "unknown";
            
            try
            {
                var data = JsonConvert.DeserializeObject<Dictionary<string, object>>(args[0].ToString());
                return data.ContainsKey("requesterName") ? data["requesterName"].ToString() : "unknown";
            }
            catch
            {
                return "unknown";
            }
        }

        /// <summary>
        /// Cleanup channel integration subscriptions
        /// </summary>
        protected virtual void CleanupChannelIntegration()
        {
            foreach (var subscription in channelSubscriptions)
            {
                try
                {
                    subscription?.Dispose();
                }
                catch (Exception ex)
                {
                    Logger.Error($"Error disposing channel subscription: {ex.Message}");
                }
            }
            
            channelSubscriptions.Clear();

            if (channelSystem != null)
            {
                Logger.Info($"🔌 AlephScript client {config.name} disconnected from channel system");
            }
        }

        #endregion

        #region Override Methods

        /// <summary>
        /// Override disconnect to cleanup channel integration
        /// </summary>
        public override void Disconnect()
        {
            CleanupChannelIntegration();
            base.Disconnect();
        }

        #endregion
    }

    /// <summary>
    /// Interface for channel system integration
    /// This would be implemented by the orchestrator channel system
    /// </summary>
    public interface IChannelSystem
    {
        IDisposable SubscribeToUI(Action<object> callback);
        IDisposable SubscribeToRenderRequests(Action<object> callback);
        IDisposable SubscribeToHealthChecks(Action<object> callback);
        IDisposable SubscribeToErrors(Action<object> callback);
        IDisposable SubscribeToWarnings(Action<object> callback);
    }
}
