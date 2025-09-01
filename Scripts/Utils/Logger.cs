using System;
using UnityEngine;

namespace ProserpinaBot.Utils
{
    /// <summary>
    /// Logging utility for ProserpinaBot
    /// Provides different log levels similar to the TypeScript Logger
    /// </summary>
    public static class Logger
    {
        public enum LogLevel
        {
            Verbose,
            Info,
            Warning,
            Error
        }

        private static bool _debugMode = true;
        private static LogLevel _minimumLogLevel = LogLevel.Info;

        /// <summary>
        /// Set debug mode for logging
        /// </summary>
        /// <param name="enabled">Enable debug logging</param>
        public static void SetDebugMode(bool enabled)
        {
            _debugMode = enabled;
        }

        /// <summary>
        /// Set minimum log level
        /// </summary>
        /// <param name="level">Minimum level to log</param>
        public static void SetMinimumLogLevel(LogLevel level)
        {
            _minimumLogLevel = level;
        }

        /// <summary>
        /// Log verbose information (equivalent to mcpVerbose)
        /// </summary>
        /// <param name="message">Log message</param>
        /// <param name="data">Optional data object</param>
        public static void Verbose(string message, object data = null)
        {
            if (!ShouldLog(LogLevel.Verbose)) return;
            
            var logMessage = FormatMessage("VERBOSE", message, data);
            Debug.Log($"[PROSERPINA] {logMessage}");
        }

        /// <summary>
        /// Log informational message (equivalent to mcpInfo)
        /// </summary>
        /// <param name="message">Log message</param>
        /// <param name="data">Optional data object</param>
        public static void Info(string message, object data = null)
        {
            if (!ShouldLog(LogLevel.Info)) return;
            
            var logMessage = FormatMessage("INFO", message, data);
            Debug.Log($"[PROSERPINA] 🤖 {logMessage}");
        }

        /// <summary>
        /// Log warning message (equivalent to mcpWarn)
        /// </summary>
        /// <param name="message">Log message</param>
        /// <param name="data">Optional data object</param>
        public static void Warning(string message, object data = null)
        {
            if (!ShouldLog(LogLevel.Warning)) return;
            
            var logMessage = FormatMessage("WARN", message, data);
            Debug.LogWarning($"[PROSERPINA] ⚠️ {logMessage}");
        }

        /// <summary>
        /// Log error message (equivalent to mcpError)
        /// </summary>
        /// <param name="message">Log message</param>
        /// <param name="data">Optional data object</param>
        public static void Error(string message, object data = null)
        {
            if (!ShouldLog(LogLevel.Error)) return;
            
            var logMessage = FormatMessage("ERROR", message, data);
            Debug.LogError($"[PROSERPINA] ❌ {logMessage}");
        }

        /// <summary>
        /// Log socket-related events
        /// </summary>
        /// <param name="eventName">Socket event name</param>
        /// <param name="message">Log message</param>
        /// <param name="data">Optional data object</param>
        public static void Socket(string eventName, string message, object data = null)
        {
            if (!_debugMode) return;
            
            var logMessage = FormatMessage($"SOCKET[{eventName}]", message, data);
            Debug.Log($"[PROSERPINA] 🔌 {logMessage}");
        }

        /// <summary>
        /// Log MCP-related events
        /// </summary>
        /// <param name="message">Log message</param>
        /// <param name="data">Optional data object</param>
        public static void MCP(string message, object data = null)
        {
            Info($"MCP: {message}", data);
        }

        /// <summary>
        /// Log DevOps-related events
        /// </summary>
        /// <param name="message">Log message</param>
        /// <param name="data">Optional data object</param>
        public static void DevOps(string message, object data = null)
        {
            Info($"DevOps: {message}", data);
        }

        /// <summary>
        /// Log health check events
        /// </summary>
        /// <param name="serviceId">Service identifier</param>
        /// <param name="isHealthy">Health status</param>
        /// <param name="message">Additional message</param>
        public static void HealthCheck(string serviceId, bool isHealthy, string message = "")
        {
            var status = isHealthy ? "✅ HEALTHY" : "❌ UNHEALTHY";
            var logMessage = $"Health Check [{serviceId}]: {status}";
            if (!string.IsNullOrEmpty(message))
                logMessage += $" - {message}";
                
            if (isHealthy)
                Info(logMessage);
            else
                Warning(logMessage);
        }

        private static bool ShouldLog(LogLevel level)
        {
            return level >= _minimumLogLevel;
        }

        private static string FormatMessage(string prefix, string message, object data)
        {
            var timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
            var baseMessage = $"[{timestamp}] [{prefix}] {message}";
            
            if (data != null)
            {
                try
                {
                    var dataString = JsonUtility.ToJson(data, true);
                    baseMessage += $" | Data: {dataString}";
                }
                catch
                {
                    baseMessage += $" | Data: {data}";
                }
            }
            
            return baseMessage;
        }
    }
}
