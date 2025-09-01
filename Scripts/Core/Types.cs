using System;
using System.Collections.Generic;

namespace ProserpinaBot.Core
{
    /// <summary>
    /// User details interface for AlephScript connections
    /// Equivalent to IUserDetails in TypeScript
    /// </summary>
    [Serializable]
    public class UserDetails
    {
        public string id;
        public string name;
        public string usuario;
        public string sesion;
        public List<string> sesiones;

        public UserDetails()
        {
            sesiones = new List<string>();
        }

        public UserDetails(string usuario, string sesion = "")
        {
            this.usuario = usuario;
            this.sesion = string.IsNullOrEmpty(sesion) ? HashGenerator.GetHash(usuario) : sesion;
            this.sesiones = new List<string>();
        }
    }

    /// <summary>
    /// Run state enumeration for game control
    /// Equivalent to RunStateEnum in TypeScript
    /// </summary>
    [Serializable]
    public enum RunState
    {
        PLAY,
        PLAY_STEP,
        PAUSE,
        STOP
    }

    /// <summary>
    /// Block structure for state management
    /// Equivalent to Bloque interface in TypeScript
    /// </summary>
    [Serializable]
    public class Bloque
    {
        public string id;
        public Dictionary<string, object> estado;
        public DateTime fecha;

        public Bloque()
        {
            id = "genesis";
            estado = new Dictionary<string, object>();
            fecha = DateTime.Now;
        }
    }

    /// <summary>
    /// World/Game model structure
    /// Equivalent to IMundo interface in TypeScript
    /// </summary>
    [Serializable]
    public class Mundo
    {
        public string nombre;
        public Modelo modelo;
        public RunState runState;
        public Dictionary<string, object> extraData;

        public Mundo()
        {
            modelo = new Modelo();
            extraData = new Dictionary<string, object>();
            runState = RunState.STOP;
        }
    }

    /// <summary>
    /// Model structure within Mundo
    /// </summary>
    [Serializable]
    public class Modelo
    {
        public string nombre;
        public Dominio dominio;
        public Dictionary<string, object> dia;
        public Dictionary<string, object> extraData;

        public Modelo()
        {
            dominio = new Dominio();
            dia = new Dictionary<string, object>();
            extraData = new Dictionary<string, object>();
        }
    }

    /// <summary>
    /// Domain structure within Modelo
    /// </summary>
    [Serializable]
    public class Dominio
    {
        public Dictionary<string, object> baseData;

        public Dominio()
        {
            baseData = new Dictionary<string, object>();
        }
    }

    /// <summary>
    /// Room message structure for Socket.IO communication
    /// </summary>
    [Serializable]
    public class RoomMessage
    {
        public string eventName;
        public string room;
        public object data;

        public RoomMessage(string eventName, object data, string room = "ENGINE_THREADS")
        {
            this.eventName = eventName;
            this.data = data;
            this.room = room;
        }
    }

    /// <summary>
    /// Socket event arguments structure
    /// </summary>
    [Serializable]
    public class SocketEventArgs
    {
        public string eventName;
        public object[] args;
        public DateTime timestamp;

        public SocketEventArgs(string eventName, object[] args)
        {
            this.eventName = eventName;
            this.args = args;
            this.timestamp = DateTime.Now;
        }
    }

    /// <summary>
    /// Health check data structure
    /// </summary>
    [Serializable]
    public class HealthCheckData
    {
        public string serviceId;
        public bool health;
        public string message;
        public DateTime timestamp;
        public string source;

        public HealthCheckData(string serviceId, bool health, string message, string source = "ProserpinaBot")
        {
            this.serviceId = serviceId;
            this.health = health;
            this.message = message;
            this.source = source;
            this.timestamp = DateTime.Now;
        }
    }
}
