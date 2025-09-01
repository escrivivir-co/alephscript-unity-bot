using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Newtonsoft.Json;
using ProserpinaBot.Utils;
using System.Threading.Tasks;

namespace ProserpinaBot.Core
{
    /// <summary>
    /// Socket client configuration
    /// </summary>
    [Serializable]
    public class SocketClientConfig
    {
        public string name = "AlephClient";
        public string url = "http://localhost:3000";
        public string namespaceString = "/";
        public bool autoConnect = true;
        public int reconnectDelay = 1000;
        public int maxReconnectAttempts = 5;
        public bool enableLogging = true;
    }

    /// <summary>
    /// Base Socket.IO client implementation for Unity
    /// Equivalent to SocketClient.ts in TypeScript
    /// </summary>
    public class SocketClient : MonoBehaviour
    {
        [Header("Socket Configuration")]
        [SerializeField] protected SocketClientConfig config;

        [Header("Connection Status")]
        [SerializeField] protected bool isConnected = false;
        [SerializeField] protected bool isConnecting = false;
        [SerializeField] protected int reconnectAttempts = 0;

        // Events
        public event Action OnConnected;
        public event Action OnDisconnected;
        public event Action<string, object[]> OnAnyEvent;
        public event Action<string> OnError;

        // Socket.IO client reference (this would be the actual Socket.IO client in a real implementation)
        protected ISocketIOClient socketClient;

        // Triggers system (equivalent to initTriggers and initTriggersDefinition)
        protected List<Action> initTriggers = new List<Action>();
        protected List<Action> initTriggersDefinition = new List<Action>();

        // Configuration flag
        protected bool configurationSet = false;

        // Coroutine reference for trigger processing
        protected Coroutine triggerProcessorCoroutine;

        // Room management
        protected HashSet<string> subscribedRooms = new HashSet<string>();

        #region Unity Lifecycle

        protected virtual void Awake()
        {
            if (config == null)
            {
                config = new SocketClientConfig();
            }
        }

        protected virtual void Start()
        {
            if (config.autoConnect)
            {
                Connect();
            }
        }

        protected virtual void OnDestroy()
        {
            Disconnect();
        }

        #endregion

        #region Public API

        /// <summary>
        /// Initialize the socket client with configuration
        /// </summary>
        /// <param name="config">Socket configuration</param>
        public virtual void Initialize(SocketClientConfig config)
        {
            this.config = config;
            Logger.Info($"SocketClient initialized with config: {config.name}");
        }

        /// <summary>
        /// Connect to the socket server
        /// </summary>
        public virtual void Connect()
        {
            if (isConnected || isConnecting) return;

            Logger.Info($"Connecting to {config.url}{config.namespaceString}...");
            isConnecting = true;

            // In a real implementation, you would initialize the actual Socket.IO client here
            // For this example, we'll simulate the connection
            StartCoroutine(SimulateConnection());
        }

        /// <summary>
        /// Disconnect from the socket server
        /// </summary>
        public virtual void Disconnect()
        {
            if (!isConnected) return;

            Logger.Info("Disconnecting from socket server...");

            // Stop trigger processor
            if (triggerProcessorCoroutine != null)
            {
                StopCoroutine(triggerProcessorCoroutine);
                triggerProcessorCoroutine = null;
            }

            // In a real implementation, disconnect the Socket.IO client
            // socketClient?.Disconnect();

            isConnected = false;
            isConnecting = false;
            configurationSet = false;

            OnDisconnected?.Invoke();
            Logger.Info("Disconnected from socket server");
        }

        /// <summary>
        /// Send a room message (equivalent to room() method in TypeScript)
        /// </summary>
        /// <param name="eventName">Event name</param>
        /// <param name="data">Data to send</param>
        /// <param name="room">Room name</param>
        public virtual void Room(string eventName, object data = null, string room = "ENGINE_THREADS")
        {
            var roomMessage = new RoomMessage(eventName, data ?? new object(), room);
            
            if (config.enableLogging)
            {
                Logger.Socket("ROOM_MESSAGE", $"Sending {eventName} to room {room}", data);
            }

            // In a real implementation, emit to Socket.IO client
            // socketClient?.Emit("ROOM_MESSAGE", roomMessage);
            
            // Simulate sending for this example
            SimulateEmit("ROOM_MESSAGE", roomMessage);
        }

        /// <summary>
        /// Send a room payload directly (equivalent to roomP() method in TypeScript)
        /// </summary>
        /// <param name="payload">Payload to send</param>
        public virtual void RoomP(object payload)
        {
            if (config.enableLogging)
            {
                Logger.Socket("ROOM_MESSAGE", "Sending direct payload", payload);
            }

            // In a real implementation, emit to Socket.IO client
            // socketClient?.Emit("ROOM_MESSAGE", payload);
            
            // Simulate sending for this example
            SimulateEmit("ROOM_MESSAGE", payload);
        }

        /// <summary>
        /// Add an initialization trigger (equivalent to initTriggersDefinition.push in TypeScript)
        /// </summary>
        /// <param name="trigger">Trigger action to add</param>
        public virtual void AddInitTrigger(Action trigger)
        {
            initTriggersDefinition.Add(trigger);
            Logger.Verbose($"Added init trigger. Total triggers: {initTriggersDefinition.Count}");
        }

        /// <summary>
        /// Subscribe to a specific event
        /// </summary>
        /// <param name="eventName">Event name to subscribe to</param>
        /// <param name="callback">Callback for the event</param>
        public virtual void On(string eventName, Action<object[]> callback)
        {
            // In a real implementation, subscribe to Socket.IO client events
            // socketClient?.On(eventName, callback);
            
            Logger.Socket(eventName, "Subscribed to event");
        }

        /// <summary>
        /// Unsubscribe from a specific event
        /// </summary>
        /// <param name="eventName">Event name to unsubscribe from</param>
        public virtual void Off(string eventName)
        {
            // In a real implementation, unsubscribe from Socket.IO client events
            // socketClient?.Off(eventName);
            
            Logger.Socket(eventName, "Unsubscribed from event");
        }

        /// <summary>
        /// Subscribe to all events (equivalent to onAny in Socket.IO)
        /// </summary>
        /// <param name="callback">Callback for any event</param>
        public virtual void OnAny(Action<string, object[]> callback)
        {
            OnAnyEvent += callback;
            Logger.Socket("OnAny", "Subscribed to all events");
        }

        #endregion

        #region Protected Methods

        /// <summary>
        /// Handle successful connection (equivalent to "connect" event in TypeScript)
        /// </summary>
        protected virtual void HandleConnect()
        {
            Logger.Info($"{config.namespaceString}.onConnect: Connected with triggers: {initTriggersDefinition.Count}");

            isConnected = true;
            isConnecting = false;
            reconnectAttempts = 0;

            // Setup configuration (equivalent to TypeScript implementation)
            if (!configurationSet)
            {
                configurationSet = true;
                initTriggers = new List<Action>(initTriggersDefinition);
                
                // Start trigger processor
                triggerProcessorCoroutine = StartCoroutine(ProcessTriggers());

                // Setup default event handlers
                SetupDefaultEventHandlers();

                // Auto-register client (equivalent to CLIENT_REGISTER in TypeScript)
                AutoRegisterClient();
            }

            OnConnected?.Invoke();
        }

        /// <summary>
        /// Handle disconnection (equivalent to "disconnect" event in TypeScript)
        /// </summary>
        protected virtual void HandleDisconnect()
        {
            Logger.Info("OnDisconnect");
            
            isConnected = false;
            isConnecting = false;

            if (triggerProcessorCoroutine != null)
            {
                StopCoroutine(triggerProcessorCoroutine);
                triggerProcessorCoroutine = null;
            }

            OnDisconnected?.Invoke();
        }

        /// <summary>
        /// Handle connection errors
        /// </summary>
        /// <param name="error">Error message</param>
        protected virtual void HandleConnectionError(string error)
        {
            Logger.Error($"Connection error: {error}");
            isConnecting = false;
            OnError?.Invoke(error);
        }

        /// <summary>
        /// Handle any received event (equivalent to onAny in TypeScript)
        /// </summary>
        /// <param name="eventName">Event name</param>
        /// <param name="args">Event arguments</param>
        protected virtual void HandleAnyEvent(string eventName, object[] args)
        {
            if (!IsLoggableEvent(eventName)) return;

            if (config.enableLogging)
            {
                Logger.Socket(eventName, $"Event received with {args.Length} arguments", args);
            }

            OnAnyEvent?.Invoke(eventName, args);
        }

        /// <summary>
        /// Setup default event handlers (equivalent to Socket.IO event handlers in TypeScript)
        /// </summary>
        protected virtual void SetupDefaultEventHandlers()
        {
            // Handle room joined/left events
            On("room_joined", (args) => {
                Logger.Socket("room_joined", "Joined room", args);
            });

            On("room_left", (args) => {
                Logger.Socket("room_left", "Left room", args);
            });

            // Handle reconnection events
            On("reconnect", (args) => {
                var attemptNumber = args.Length > 0 ? args[0] : "unknown";
                Logger.Info($"Reconnected on attempt: {attemptNumber}");
            });

            On("reconnect_attempt", (args) => {
                var attemptNumber = args.Length > 0 ? args[0] : "unknown";
                Logger.Info($"Reconnection attempt: {attemptNumber}");
            });

            On("reconnect_error", (args) => {
                var error = args.Length > 0 ? args[0] : "Unknown error";
                Logger.Error($"Reconnection error: {error}");
            });

            On("ping", (args) => {
                Logger.Verbose("Ping sent to server");
            });

            On("pong", (args) => {
                var latency = args.Length > 0 ? args[0] : "unknown";
                Logger.Verbose($"Pong received, latency: {latency}");
            });
        }

        /// <summary>
        /// Auto-register client with server (equivalent to CLIENT_REGISTER and CLIENT_SUSCRIBE in TypeScript)
        /// </summary>
        protected virtual void AutoRegisterClient()
        {
            var userDetails = new UserDetails(config.name);
            
            // Register client
            SimulateEmit("CLIENT_REGISTER", userDetails);
            
            // Subscribe to default room
            var subscribeData = new { room = "ENGINE_THREADS" };
            SimulateEmit("CLIENT_SUSCRIBE", subscribeData);
            
            Logger.Info($"Auto-registered client: {config.name}");
        }

        /// <summary>
        /// Process initialization triggers (equivalent to setInterval in TypeScript)
        /// </summary>
        /// <returns>Coroutine</returns>
        protected virtual IEnumerator ProcessTriggers()
        {
            while (isConnected)
            {
                while (initTriggers.Count > 0 && isConnected)
                {
                    var trigger = initTriggers[0];
                    initTriggers.RemoveAt(0);
                    
                    try
                    {
                        trigger?.Invoke();
                    }
                    catch (Exception ex)
                    {
                        Logger.Error($"Error executing trigger: {ex.Message}");
                    }
                }
                
                yield return new WaitForSeconds(1f); // Equivalent to 1000ms interval
            }
        }

        /// <summary>
        /// Check if an event should be logged (equivalent to isLogable in TypeScript)
        /// </summary>
        /// <param name="eventName">Event name</param>
        /// <returns>True if event should be logged</returns>
        protected virtual bool IsLoggableEvent(string eventName)
        {
            var nonLoggableEvents = new HashSet<string>
            {
                "ping", "pong", "heartbeat"
            };
            
            return !nonLoggableEvents.Contains(eventName);
        }

        /// <summary>
        /// Simulate connection (for demonstration purposes)
        /// In a real implementation, this would use actual Socket.IO client
        /// </summary>
        /// <returns>Coroutine</returns>
        protected virtual IEnumerator SimulateConnection()
        {
            yield return new WaitForSeconds(1f); // Simulate connection delay
            
            // Simulate successful connection
            HandleConnect();
        }

        /// <summary>
        /// Simulate emit (for demonstration purposes)
        /// In a real implementation, this would use actual Socket.IO client
        /// </summary>
        /// <param name="eventName">Event name</param>
        /// <param name="data">Data to emit</param>
        protected virtual void SimulateEmit(string eventName, object data)
        {
            if (config.enableLogging)
            {
                Logger.Socket(eventName, "Emitting event", data);
            }
            
            // In a real implementation: socketClient?.Emit(eventName, data);
        }

        #endregion

        #region Logging

        /// <summary>
        /// Log message with client name prefix (equivalent to log() method in TypeScript)
        /// </summary>
        /// <param name="message">Message to log</param>
        /// <param name="data">Optional data</param>
        protected virtual void Log(string message, object data = null)
        {
            var fullMessage = $"{config.name}:> {message}";
            
            if (data != null)
                Logger.Info(fullMessage, data);
            else
                Logger.Info(fullMessage);
        }

        #endregion
    }

    /// <summary>
    /// Interface for Socket.IO client implementation
    /// This would be implemented by the actual Socket.IO Unity package
    /// </summary>
    public interface ISocketIOClient
    {
        void Connect();
        void Disconnect();
        void Emit(string eventName, object data);
        void On(string eventName, Action<object[]> callback);
        void Off(string eventName);
        bool IsConnected { get; }
    }
}
