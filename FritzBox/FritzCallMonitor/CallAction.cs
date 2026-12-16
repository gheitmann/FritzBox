#region Copyright (C) 2005-2009 Team MediaPortal

// Copyright (C) 2005-2009 Team MediaPortal
// http://www.team-mediaportal.com
// 
// This Program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation; either version 2, or (at your option)
// any later version.
// 
// This Program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
// GNU General Public License for more details.
// 
// You should have received a copy of the GNU General Public License
// along with GNU Make; see the file COPYING.  If not, write to
// the Free Software Foundation, 675 Mass Ave, Cambridge, MA 02139, USA.
// http://www.gnu.org/copyleft/gpl.html

#endregion

using System;
using MediaPortal.ServiceImplementations;

namespace FritzBox
{
    public class CallAction
    {
        #region CallType enum

        public enum CallType
        {
            Incoming,
            Outgoing,
            ConnectionStarted,
            ConnectionClosed
        }

        #endregion

        public CallAction()
        {
            Time = DateTime.MinValue;
            Caller = new Caller();
            MSN = string.Empty;
            Extension = string.Empty;
        }

        public CallType Type { get; set; }
        public DateTime Time { get; set; }
        public Caller Caller { get; set; }
        public string MSN { get; set; }
        public string Extension { get; set; }
        public string ConnectionID { get; set; }

        public void WriteToLog()
        {
            Log.Info("Call action:");
            Log.Info("   Call type: {0}", Type.ToString());
            Log.Info("   Date: {0}", Time.ToShortDateString());
            Log.Info("   Time: {0}", Time.ToLongTimeString());
            if (Settings.ExtensiveLogging && (Type == CallType.Incoming || Type == CallType.Outgoing)) Log.Info("   Caller: {0}", Caller.PhoneNumber);
            if (Settings.ExtensiveLogging && (Type == CallType.Incoming || Type == CallType.Outgoing)) Log.Info("   MSN: {0}", MSN);
            if (Type == CallType.Outgoing || Type == CallType.ConnectionStarted) Log.Info("   Extension: {0}", Extension.ToString());
            if (Settings.ExtensiveLogging) Log.Info("   Connection ID: {0}", ConnectionID);
        }
    }
}
