using System;
using System.Collections.Generic;
using System.Text;
using MediaPortal.Core.Logging;

namespace CallMonitor
{
  public class CallAction
  {
    public enum CallType
    {
      Incoming,
      Outgoing,
      ConnectionStarted,
      ConnectionClosed,
    }

    public CallType type;
    public DateTime time = DateTime.MinValue;
    public Caller caller = new Caller();
    public string msn = string.Empty;

    public void WriteToLog()
    {
      ILogger log = MediaPortal.Core.ServiceScope.Get<ILogger>();

      log.Info("CallAction Info:");
      log.Info("   CallType: {0}", this.type.ToString());
      log.Info("   Date: {0}", this.time.ToShortDateString());
      log.Info("   Time: {0}", this.time.ToShortTimeString());
      log.Info("   Caller: {0}", this.caller.ID);
      log.Info("   MSN: {0}", this.msn);
    }
  }
}