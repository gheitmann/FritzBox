using System;
using System.Collections.Generic;

using MediaPortal.Core;
using MediaPortal.Core.Messaging;
using MediaPortal.Core.Logging;
using MediaPortal.Core.PluginManager;

namespace CallMonitor
{
  public class CallMonitor : IPlugin, IAutoStart, ICallMonitor
  {
    ILogger Logger;
    //IDatabase _callDatabase;
    List<ListenerBuilder> _listeners;


    /// <summary>
    /// Initializes a new instance of the <see cref="CallMonitor"/> class.
    /// </summary>
    public CallMonitor()
    {
      Logger = ServiceScope.Get<ILogger>();
    }

    #region IPlugin Members

    public void Initialise()
    {
      // Setup internal message queue for receiving Messages from the various Streams
      IMessageQueue queueCallMonitor = ServiceScope.Get<IMessageBroker>().GetOrCreate("callmonitor");
      queueCallMonitor.OnMessageReceive += new MessageReceivedHandler(callmonitor_OnMessageReceive);

      // Get all Importer plugins
      try
      {
        _listeners = ServiceScope.Get<IPluginManager>().GetAllPluginItems<ListenerBuilder>("/CallMonitor/Listeners");
      }
      catch (Exception ex)
      {
        Logger.Error("FritzBox: CallMonitor: {0}", ex, "FEHLER");
      }
    }

    public void Dispose()
    {

    }
    #endregion

    #region IImporterManager Members

    /// <summary>
    /// Registers the specified listener.
    /// </summary>
    /// <param name="listener">The listener.</param>
    public void Register(IListener listener)
    {
      // Use plugin space
      //if (!_listeners.Contains(listener))
      //{
      //  _listeners.Add(listener);
      //}
    }

    /// <summary>
    /// Unregisters the listener
    /// </summary>
    /// <param name="listener">The listener.</param>
    public void UnRegister(IListener listener)
    {
      //if (_listeners.Contains(listener))
      //{
      //  _listeners.Remove(listener);
      //}
    }

    /// <summary>
    /// Gets the registered listeners.
    /// </summary>
    /// <value>The registered listeners.</value>
    public List<IListener> Listeners
    {
      get
      {
        List<IListener> listeners = new List<IListener>();
        foreach (ListenerBuilder listenerBuilder in _listeners)
        {
          listeners.Add(listenerBuilder.Listener);
        }
        return listeners;
      }
    }

    /// <summary>
    /// Gets the listener for the specific name
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns></returns>
    public IListener GetListenerByName(string name)
    {
      foreach (ListenerBuilder listenerBuilder in _listeners)
      {
        if (String.Compare(listenerBuilder.Name, name, true) == 0)
          return listenerBuilder.Listener;
      }
      return null;
    }
    #endregion


    /// <summary>
    /// Initializes this instance.
    /// </summary>
    private void Initialize() { }

    /// <summary>
    /// Startups this instance.
    /// </summary>
    public void Startup()
    {
      ServiceScope.Add<ICallMonitor>(this);

      try
      {
        foreach (IListener listener in Listeners)
        {
          listener.Start();
        }
      }
      catch (Exception ex)
      {
        Logger.Error("FritzBox: CallMonitor: {0}", ex, "FEHLER");
      }

      Initialize();
    }




    private void callmonitor_OnMessageReceive(QueueMessage message)
    {
      CallAction callAction = message.MessageData["action"] as CallAction;
      if (callAction == null) return;

      callAction.WriteToLog();
      ShowNotify(callAction);
    }

    void ShowNotify(CallAction action)
    {
      //// MediaPortal.Utilities.Screens.InfoScreen info = new MediaPortal.Utilities.Screens.InfoScreen(action.type.ToString(), "INCOMING CALL");
      //MediaPortal.Utilities.Screens.InfoScreen info = new MediaPortal.Utilities.Screens.InfoScreen();

      //////info.Text = action.type.ToString();
      //////info.window.Text = "INCOMING CALL";
      ////info.Text = action.caller.ID;
      ////info.Icon. = @"G:\chefkoch.png";

      //info.Show();
    }




  }
}








    //public void Startup()
    //{
    //  try
    //  {
    //    IPluginManager pluginManager = ServiceScope.Get<IPluginManager>();



    //    foreach (IListener plugin in pluginManager.GetAllPluginItems<IListener>("/CallMonitor/Listeners"))
    //    {
    //      //plugin.Startup();
    //    }

    //    ServiceScope.Add<ICallMonitor>(this);

    //    List<string> strL = new List<string>();
    //    strL.Add("/AutoStart");
    //    strL.Add("/Media/Providers");
    //    strL.Add("/CallMonitor/Listeners");


    //    foreach (string str in strL)
    //    {
    //      string count = ServiceScope.Get<IPluginManager>().GetAllPluginItems<IPlugin>(str).Count.ToString();
    //      ServiceScope.Get<ILogger>().Info("FritzBox: CallMonitor:  {0} count: {1}", str, count);
    //    }


    //    foreach (IListener listener in ServiceScope.Get<IPluginManager>().GetAllPluginItems<IListener>("/"))
    //    {
    //      ServiceScope.Get<ILogger>().Info("FritzBox: CallMonitor:  register {0}", listener.ToString());
    //      ServiceScope.Get<ICallMonitor>().Register(listener);
    //    }


    //    foreach (IPlugin listener in ServiceScope.Get<IPluginManager>().GetAllPluginItems<IPlugin>("/AutoStart"))
    //    {
    //      ServiceScope.Get<ILogger>().Info("FritzBox: CallMonitor:  register {0}", listener.ToString());
    //    }
    //    ServiceScope.Get<ILogger>().Info("FritzBox: IPluginInfo: AutoStart DONE ");
    //    foreach (IPlugin listener in ServiceScope.Get<IPluginManager>().GetAllPluginItems<IPlugin>("/Media/Providers"))
    //    {
    //      ServiceScope.Get<ILogger>().Info("FritzBox: CallMonitor:  register {0}", listener.ToString());
    //    }
    //    ServiceScope.Get<ILogger>().Info("FritzBox: IPluginInfo: Media/Providers DONE ");
    //    foreach (IPlugin listener in ServiceScope.Get<IPluginManager>().GetAllPluginItems<IPlugin>("/Media/Providers"))
    //    {
    //      ServiceScope.Get<ILogger>().Info("FritzBox: CallMonitor:  register {0}", listener.ToString());
    //    }
    //    ServiceScope.Get<ILogger>().Info("FritzBox: IPluginInfo: Media/Providers DONE ");
    //    foreach (IPlugin listener in ServiceScope.Get<IPluginManager>().GetAllPluginItems<IPlugin>("//"))
    //    {
    //      ServiceScope.Get<ILogger>().Info("FritzBox: CallMonitor:  register {0}", listener.ToString());
    //    }
    //    ServiceScope.Get<ILogger>().Info("FritzBox: IPluginInfo: Listeners DONE ");
        
        

    //    ServiceScope.Get<ILogger>().Info("FritzBox: CallMonitor:  foreach (IListener listener in ServiceScope.Get<IPluginManager>().GetAllPluginItems<IListener>()");





    //    foreach (IListener listener in ServiceScope.Get<IPluginManager>().GetAllPluginItems<IListener>("/Media/Providers"))
    //    {
    //      ServiceScope.Get<ILogger>().Info("FritzBox: CallMonitor:  register {0}", listener.Title);
    //      ServiceScope.Get<ICallMonitor>().Register(listener);
    //    }
    //    //ServiceScope.Get<ILogger>().Info("FritzBox: CallMonitor: Startup() finished {0} einträge", _listeners.Count.ToString());
    //  }
    //  catch (Exception ex)
    //  {
    //    ServiceScope.Get<ILogger>().Error("FritzBox: CallMonitor: {0}", ex, "kneuk");
    //  }
    //}