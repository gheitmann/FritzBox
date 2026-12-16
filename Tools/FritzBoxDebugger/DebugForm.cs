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
using System.Windows.Forms;
using FritzBox;

namespace FritzBoxDebugger
{
    public partial class DebugForm : Form
    {
        private const string debugPrefix = "[Debug\t]: ";
        private const string errorPrefix = "[Error\t]: ";
        private const string infoPrefix = "[Info.\t]: ";
        private const string warningPrefix = "[Warning\t]: ";
        private string tempLogMsg = string.Empty;

        public DebugForm()
        {
            InitializeComponent();
        }

        private void startButton_Click(object sender, EventArgs e)
        {
            FritzBoxClient.Address = addressTextBox.Text;
            FritzBoxClient.Port = (int)portNumericUpDown.Value;

            FritzBoxClient.StartClient();
        }

        private void stopButton_Click(object sender, EventArgs e)
        {
            FritzBoxClient.StopClient();
        }

        private void testButton_Click(object sender, EventArgs e)
        {
            FritzBoxClient.Address = addressTextBox.Text;
            FritzBoxClient.Port = (int)portNumericUpDown.Value;

            FritzBoxClient.TestConnection();
        }

        private void DebugForm_Load(object sender, EventArgs e)
        {
            FritzBoxClient.LogEvent += OnLogAction;
            FritzBoxClient.CallEvent += OnCallAction;
        }

        private void DebugForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            FritzBoxClient.LogEvent -= OnLogAction;
            FritzBoxClient.CallEvent -= OnCallAction;

            FritzBoxClient.StopClient();
        }

        private void OnLogAction(FritzBoxClient.LogLevel logLevel, string logMessage)
        {
            tempLogMsg = DateTime.Now.ToLongTimeString() + " ";

            switch (logLevel)
            {
                case FritzBoxClient.LogLevel.Debug:
                    tempLogMsg += debugPrefix;
                    break;
                case FritzBoxClient.LogLevel.Error:
                    tempLogMsg += errorPrefix;
                    break;
                case FritzBoxClient.LogLevel.Warning:
                    tempLogMsg += warningPrefix;
                    break;
                case FritzBoxClient.LogLevel.Info:
                    tempLogMsg += infoPrefix;
                    break;
                case FritzBoxClient.LogLevel.HeavyDebug:
                    tempLogMsg += logMessage;
                    break;
            }

            tempLogMsg += logMessage + Environment.NewLine;

            AppendText();
        }

        private void AppendText()
        {
            if (InvokeRequired)
            {
                Invoke(new InvokeDelegate(AppendText));
                return;
            }

            if (tempLogMsg != string.Empty)
            {
                logTextBox.AppendText(tempLogMsg);
                tempLogMsg = string.Empty;
            }
        }

        private void OnCallAction(CallAction callAction)
        {
            callAction.WriteToLog();
        }

        #region Nested type: InvokeDelegate

        private delegate void InvokeDelegate();

        #endregion
    }
}