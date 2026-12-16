
using System;
using System.Collections.Generic;

namespace CallMonitor
{
  public interface ICallMonitor
  {
    /// <summary>
    /// Registers a new listener with the listener manager
    /// </summary>
    /// <param name="listener">The Listener.</param>
    [Obsolete("Listeners should be registered via the Plugin space /CallMonitor/Listeners")]
    void Register(IListener listener);

    /// <summary>
    /// Unregisters an listener with the listener manager
    /// </summary>
    /// <param name="listener">The Listener.</param>
    [Obsolete("Listeners should be registered via the Plugin space /CallMonitor/Listeners")]
    void UnRegister(IListener listener);

    /// <summary>
    /// Gets a list of all registered listeners.
    /// </summary>
    /// <value>The registered listeners.</value>
    List<IListener> Listeners { get;}

    /// <summary>
    /// Gets the listener for the specific name
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns></returns>
    IListener GetListenerByName(string name);
  }
}
