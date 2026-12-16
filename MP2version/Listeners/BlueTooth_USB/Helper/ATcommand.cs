using System.IO;
using MediaPortal.Core;
using MediaPortal.Core.Threading;

using MediaPortal.Core.PluginManager;

using CallMonitor;
using System;
using MediaPortal.Core.Logging;





using System;
using System.Collections.Generic;
using System.ComponentModel;
//using System.Data;
//using System.Drawing;
using System.Text;
//using System.Windows.Forms;
using System.IO.Ports;


namespace CallMonitor.Listeners
{
  public static class ATcommand
  {
    public const string GetManufacturer = "at+cgmi";
    public const string GetModel = "at+cgmm";

    public const string Disconnect = "at+chup";
    public const string AnswerCall = "ATA";

    public const string SendAttention = "AT";
  }
}
