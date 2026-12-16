
using MediaPortal.Core.PluginManager;

namespace CallMonitor
{
  /// <summary>
  /// interface for a listener
  /// </summary>
  public interface IListener : IPluginItemBuilder
  {
    ///// <summary>
    ///// Gets the listener name.
    ///// </summary>
    ///// <value>The listener name.</value>
    //string Name { get;}

    void Start();
    void Stop();
    bool IsActive();
  }
}
