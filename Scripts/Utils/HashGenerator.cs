using System;
using UnityEngine;

namespace ProserpinaBot.Utils
{
    /// <summary>
    /// Hash generator utility class
    /// Equivalent to getHash function in TypeScript
    /// </summary>
    public static class HashGenerator
    {
        /// <summary>
        /// Generate a hash based on key, similar to TypeScript implementation
        /// </summary>
        /// <param name="key">Base key for hash generation</param>
        /// <returns>Generated hash string</returns>
        public static string GetHash(string key)
        {
            string GetLastTwoChars(string s) => s.Length >= 2 ? s.Substring(s.Length - 2) : s;

            var a = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString();
            var b = UnityEngine.Random.Range(0f, 1f).ToString();

            return $"{key}>{GetLastTwoChars(a)}{GetLastTwoChars(b)}";
        }

        /// <summary>
        /// Generate a session ID
        /// </summary>
        /// <param name="userId">User identifier</param>
        /// <returns>Session ID</returns>
        public static string GenerateSessionId(string userId)
        {
            return GetHash($"session_{userId}");
        }

        /// <summary>
        /// Generate a unique identifier for bot instances
        /// </summary>
        /// <param name="botName">Bot name</param>
        /// <returns>Unique bot identifier</returns>
        public static string GenerateBotId(string botName)
        {
            return GetHash($"bot_{botName}");
        }
    }
}
