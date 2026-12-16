using System;
using MediaPortal.GUI.Library;

namespace FritzManager
{
    public class MPLogger : Logger
    {
        private string className;
        private string pluginName = "FRITZ!Box Manager";

        public MPLogger(string className)
        {
            this.className = className;
        }

        public void Debug(string message, params object[] args)
        {
            Log.Debug(pluginName + ": " + className + ": " + message, args);
        }

        public void Info(string message, params object[] args)
        {
            Log.Info(pluginName + ": " + className + ": " + message, args);
        }

        public void Warn(string message, params object[] args)
        {
            Log.Warn(pluginName + ": " + className + ": " + message, args);
        }

        public void Error(string message, params object[] args)
        {
            Log.Error(pluginName + ": " + className + ": " + message, args);
        }
    }

    ///// <summary>
    ///// Description of LoggerFactory.
    ///// </summary>
    public class LoggerFactory
    {
        public static Logger getLogger(string className)
        {
            return new MPLogger(className);
        }
    }
}
