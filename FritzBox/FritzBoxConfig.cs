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
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using MediaPortal.Util;
using MediaPortal.Configuration;
using MediaPortal.GUI.Library;
using MediaPortal.Services;
using FritzManager;

namespace FritzBox
{
    public partial class FritzBoxConfig : Form
    {
        public FritzBoxConfig()
        {
            InitializeComponent();
            LoadSettings();
            FritzBoxClient.LogEvent += new FritzBoxClient.LogEventHandler(OnLogAction);
            FritzBoxClient.ConnectedEvent += new FritzBoxClient.ConnectedEventHandler(OnConnectedAction);

            Fritz.LoggedInEvent += OnLoggedInAction;
        }

        private static Logger Log = LoggerFactory.getLogger("FritzBoxConfig");
        private static Fritz fritz;

        #region Settings

        private void LoadSettings()
        {
            labelVersion.Text = "Version " + Assembly.GetExecutingAssembly().GetName().Version;
            
            Settings.Load();

            checkBoxExtensiveLogging.Checked = Settings.ExtensiveLogging;

            // connection settings
            textBoxAddress.Text = FritzBoxClient.Address;
            numericUpDownPort.Value = FritzBoxClient.Port;

            textBoxUserName.Text = Settings.UserName;
            textBoxPasswd.Text = Settings.Password;

            numericUpDownDialPort.Text = Settings.DialPort;

            ToolTip toolTipNumericUpDownDialPort = new ToolTip();
            toolTipNumericUpDownDialPort.SetToolTip(numericUpDownDialPort, "Be sure to configure the correct dial port in the FRITZ!Box Manager settings to choose the appropriate telephone connected with the FRITZ!Box." + Environment.NewLine + "You may refer to the following list:" + Environment.NewLine + "1 & 2: analog phone outlets on the FRITZ!Box" + Environment.NewLine + "50: ISDN- & cordless phones (group)" + Environment.NewLine + "60: DECT phone");

            // NAS share settings
            checkBoxEnableNASShare.Checked = Settings.NASShareIsEnabled;
            textBoxNASShareName.Text = Settings.NASShareName;
            textBoxVBPath.Text = Settings.VBPath;
            checkBoxEnableNASShare_CheckedChanged(this, null);

            // call notification settings
            checkBoxShowNotificationOnIncomingCall.Checked = Settings.ShowNotificationOnIncomingCall;
            checkBoxShowNotificationOnOutgoingCall.Checked = Settings.ShowNotificationOnOutgoingCall;

            numericUpDownMaxNotifies.Value = Settings.MaximumNotifications;
            checkBoxCloseOnTimout.Checked = Settings.CloseNotificationOnTimeout;
            numericUpDownTimeout.Value = Settings.NotificationTimeout;
            checkBoxCloseOnConnectionClosed.Checked = Settings.CloseNotificationOnConnectionClosed;

            numericUpDownTimeout.Enabled = checkBoxCloseOnTimout.Checked;

            checkBoxFilterMSNs.Checked = Settings.FilterMSNs;
            comboBoxMSNs.Enabled = checkBoxFilterMSNs.Checked;
            buttonMSNsAdd.Enabled = checkBoxFilterMSNs.Checked;
            buttonMSNsRemove.Enabled = checkBoxFilterMSNs.Checked;

            comboBoxMSNs.Items.Clear();
            comboBoxMSNs.Items.AddRange(Settings.MSNList.ToArray());
            if (comboBoxMSNs.Items.Count > 0) comboBoxMSNs.Text = Settings.MSNList[0]; // select the first entry

            checkBoxFilterExtensions.Checked = Settings.FilterExtensions;
            comboBoxExtensions.Enabled = checkBoxFilterExtensions.Checked;
            buttonExtensionsAdd.Enabled = checkBoxFilterExtensions.Checked;
            buttonExtensionsRemove.Enabled = checkBoxFilterExtensions.Checked;

            comboBoxExtensions.Items.Clear();
            comboBoxExtensions.Items.AddRange(Settings.ExtensionList.ToArray());
            if (comboBoxExtensions.Items.Count > 0) comboBoxExtensions.Text = Settings.ExtensionList[0]; // select the first entry

            ToolTip toolTipExtensions = new ToolTip();
            toolTipExtensions.SetToolTip(comboBoxExtensions, "Phone extensions usually begin with 10");

            checkBoxPauseMediaOnIncomingCall.Checked = Settings.PauseMediaOnIncomingCall;
            checkBoxResumeMediaOnIncomingCall.Checked = Settings.ResumeMediaOnIncomingCall;
            checkBoxPauseMediaOnOutgoingCall.Checked = Settings.PauseMediaOnOutgoingCall;
            checkBoxResumeMediaOnOutgoingCall.Checked = Settings.ResumeMediaOnOutgoingCall;

            checkBoxUsePhonebook.Checked = Settings.PhoneBookEnabled;
            checkBoxShowUnknownCaller.Checked = Settings.ShowUnknownCaller;
            checkBoxShowPhoneTypeOnNotification.Checked = Settings.ShowPhoneTypeOnNotification;
            checkBoxShowPhoneNumberOnNotification.Checked = Settings.ShowPhoneNumberOnNotification;

            mpIncomingSoundTextBox.Text = Settings.IncomingSoundPath;

            // phone book settings
            checkBoxSynchronizePhoneBook.Checked = Settings.SynchronizePhoneBook;
            checkBoxManualContactImagePathEntry.Checked = Settings.ManualContactImagePathEntry;
            
            ToolTip toolTipManualContactImagePathEntry = new ToolTip();
            toolTipManualContactImagePathEntry.SetToolTip(checkBoxManualContactImagePathEntry, "Useful on FRITZ!Boxes without contact image option in the phone book e. g. 7170");

            // miscellaneous settings
            updateInterval.Text = Settings.UpdateInterval.ToString();
        }

        private void SaveSettings()
        {
            Settings.ExtensiveLogging = checkBoxExtensiveLogging.Checked;

            // connection settings
            FritzBoxClient.Address = textBoxAddress.Text;
            FritzBoxClient.Port = (int)numericUpDownPort.Value;

            Settings.UserName = textBoxUserName.Text;
            Settings.Password = textBoxPasswd.Text;

            Settings.DialPort = numericUpDownDialPort.Text;

            // NAS share settings
            Settings.NASShareIsEnabled = checkBoxEnableNASShare.Checked;
            Settings.NASShareName = textBoxNASShareName.Text;
            Settings.VBPath = textBoxVBPath.Text;

            // call notification settings
            Settings.ShowNotificationOnIncomingCall = checkBoxShowNotificationOnIncomingCall.Checked;
            Settings.ShowNotificationOnOutgoingCall = checkBoxShowNotificationOnOutgoingCall.Checked;

            Settings.MaximumNotifications = (int)numericUpDownMaxNotifies.Value;
            Settings.CloseNotificationOnTimeout = checkBoxCloseOnTimout.Checked;
            Settings.NotificationTimeout = (int)numericUpDownTimeout.Value;
            Settings.CloseNotificationOnConnectionClosed = checkBoxCloseOnConnectionClosed.Checked;

            Settings.FilterMSNs = checkBoxFilterMSNs.Checked;
            
            Settings.MSNList.Clear();

            foreach (string item in comboBoxMSNs.Items)
            {
                Settings.MSNList.Add(item);
            }

            Settings.FilterExtensions = checkBoxFilterExtensions.Checked;

            Settings.ExtensionList.Clear();

            foreach (string item in comboBoxExtensions.Items)
            {
                Settings.ExtensionList.Add(item);
            }

            Settings.PauseMediaOnIncomingCall = checkBoxPauseMediaOnIncomingCall.Checked;
            Settings.ResumeMediaOnIncomingCall = checkBoxResumeMediaOnIncomingCall.Checked;
            Settings.PauseMediaOnOutgoingCall = checkBoxPauseMediaOnOutgoingCall.Checked;
            Settings.ResumeMediaOnOutgoingCall = checkBoxResumeMediaOnOutgoingCall.Checked;
            Settings.IncomingSoundPath = mpIncomingSoundTextBox.Text;

            Settings.PhoneBookEnabled = checkBoxUsePhonebook.Checked;
            Settings.ShowUnknownCaller = checkBoxShowUnknownCaller.Checked;
            Settings.ShowPhoneTypeOnNotification = checkBoxShowPhoneTypeOnNotification.Checked;
            Settings.ShowPhoneNumberOnNotification = checkBoxShowPhoneNumberOnNotification.Checked;

            // phone book settings
            Settings.SynchronizePhoneBook = checkBoxSynchronizePhoneBook.Checked;

            // miscellaneous settings
            Settings.UpdateInterval = Convert.ToInt16(updateInterval.Text);

            Settings.Save();

            MediaPortal.Profile.Settings.SaveCache(); // this avoids that settings are not saved when config dialog is directly opened (e. g. with FritzBoxConfigTester or PluginConfigLoader.exe)
        }

        #endregion

        #region Windows Forms events

        private void okButton_Click(object sender, EventArgs e)
        {
            SaveSettings();
            Close();
        }

        private void cancelButton_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void checkBoxCloseOnTimout_CheckedChanged(object sender, EventArgs e)
        {
            numericUpDownTimeout.Enabled = checkBoxCloseOnTimout.Checked;
        }

        private void checkBoxFilterMSNs_CheckedChanged(object sender, EventArgs e)
        {
            comboBoxMSNs.Enabled = checkBoxFilterMSNs.Checked;
            buttonMSNsAdd.Enabled = checkBoxFilterMSNs.Checked;
            buttonMSNsRemove.Enabled = checkBoxFilterMSNs.Checked;
        }
        
        private void checkBoxFilterExtensions_CheckedChanged(object sender, EventArgs e)
        {
            comboBoxExtensions.Enabled = checkBoxFilterExtensions.Checked;
            buttonExtensionsAdd.Enabled = checkBoxFilterExtensions.Checked;
            buttonExtensionsRemove.Enabled = checkBoxFilterExtensions.Checked;
        }

        private void checkBoxStopMedia_CheckedChanged(object sender, EventArgs e)
        {
            if (!checkBoxPauseMediaOnIncomingCall.Checked)
            {
                checkBoxResumeMediaOnIncomingCall.Checked = false;
                checkBoxResumeMediaOnIncomingCall.Enabled = false;
            }
            else checkBoxResumeMediaOnIncomingCall.Enabled = true;
        }
        
        private void checkBoxPauseMediaOnOutgoingCall_CheckedChanged(object sender, EventArgs e)
        {
            if (!checkBoxPauseMediaOnOutgoingCall.Checked)
            {
                checkBoxResumeMediaOnOutgoingCall.Checked = false;
                checkBoxResumeMediaOnOutgoingCall.Enabled = false;
            }
            else checkBoxResumeMediaOnOutgoingCall.Enabled = true;
        }

        private void checkBoxUsePhonebook_CheckedChanged(object sender, EventArgs e)
        {
            if (!checkBoxUsePhonebook.Checked)
            {
                checkBoxShowUnknownCaller.Enabled = false;
                checkBoxShowUnknownCaller.Checked = true;

                checkBoxShowPhoneNumberOnNotification.Enabled = false;
                checkBoxShowPhoneNumberOnNotification.Checked = true;

                checkBoxShowPhoneTypeOnNotification.Enabled = false;
                checkBoxShowPhoneTypeOnNotification.Checked = false;
            }
            else
            {
                checkBoxShowUnknownCaller.Enabled = true;
                checkBoxShowPhoneTypeOnNotification.Checked = true;

                checkBoxShowPhoneTypeOnNotification.Enabled = true;
                checkBoxShowPhoneTypeOnNotification.Checked = true;

                checkBoxShowPhoneNumberOnNotification.Enabled = true;
                checkBoxShowPhoneNumberOnNotification.Checked = true;
            }
        }

        private void buttonMSNsAdd_Click(object sender, EventArgs e)
        {
            if (isMSNValid(comboBoxMSNs.Text) && !comboBoxMSNs.Items.Contains(comboBoxMSNs.Text)) comboBoxMSNs.Items.Add(comboBoxMSNs.Text);
        }

        private void buttonMSNsRemove_Click(object sender, EventArgs e)
        {
            if (comboBoxMSNs.SelectedIndex != -1)
            {
                comboBoxMSNs.Text = comboBoxMSNs.SelectedItem.ToString();

                comboBoxMSNs.Items.RemoveAt(comboBoxMSNs.SelectedIndex);

                comboBoxMSNs.Text = String.Empty;
            }
        }

        private void buttonExtensionsAdd_Click(object sender, EventArgs e)
        {
            if (!comboBoxExtensions.Items.Contains(comboBoxExtensions.Text)) comboBoxExtensions.Items.Add(comboBoxExtensions.Text);
        }

        private void buttonExtensionsRemove_Click(object sender, EventArgs e)
        {
            if (comboBoxExtensions.SelectedIndex != -1)
            {
                comboBoxExtensions.Text = comboBoxExtensions.SelectedItem.ToString();

                comboBoxExtensions.Items.RemoveAt(comboBoxExtensions.SelectedIndex);

                comboBoxExtensions.Text = String.Empty;
            }
        }

        private void checkBoxCloseOnConnectionClosed_CheckedChanged(object sender, EventArgs e)
        {
            numericUpDownMaxNotifies.Enabled = !checkBoxCloseOnConnectionClosed.Checked;
        }

        private void buttonConnectionTest_Click(object sender, EventArgs e)
        {
            FritzBoxClient.StopClient();
            
            // clear text box
            labelHelp.ResetText();
            labelHelp.Refresh();

            // set current settings
            FritzBoxClient.Address = textBoxAddress.Text;
            FritzBoxClient.Port = (int)numericUpDownPort.Value;

            // run tests
            if (fritz == null) fritz = new Fritz(Settings.Password, Config.GetFolder(Config.Dir.Config), FritzBoxClient.Address, Settings.DialPort);

            if (FritzBoxClient.TestConnection()) FritzBoxClient.StartClient();
        }

        private void FritzBoxConfig_FormClosing(object sender, FormClosingEventArgs e)
        {
            FritzBoxClient.StopClient();
        }

        #endregion

        private bool isMSNValid(string mSN)
        {
            string msg = String.Empty;

            if (mSN.Length == 0) msg += "No MSN specified. Some numbers/characters are needed.\n";
            if (mSN.Contains(";")) msg += "A ';' ist not allowed.\n";

            if (msg == String.Empty) return true;
            else
            {
                MessageBox.Show(msg);
                return false;
            }
        }

        private void OnLogAction(FritzBoxClient.LogLevel logLevel, string logMessage)
        {
            if (labelHelp.InvokeRequired)
            {
                SetTextCallback d = OnLogAction;
                Invoke(d, new object[] { logLevel, logMessage });
            }
            else labelHelp.Text += logMessage + Environment.NewLine;
        }

        private void OnConnectedAction()
        {
            // log in to FRITZ!Box
            OnLogAction(FritzBoxClient.LogLevel.Info, "Logging in to FRITZ!Box (see Configuration log for details!)");
        }

        private void OnLoggedInAction()
        {
            OnLogAction(FritzBoxClient.LogLevel.Info, "Successfully logged in. Logging off...");
            fritz.LogOff();
        }

        private void buttonEditPhoneBook_Click(object sender, EventArgs e)
        {
            EditPhoneBook editPhoneBook = new EditPhoneBook();
            editPhoneBook.ShowDialog();            
        }

        private void checkBoxManualContactImagePathEntry_CheckedChanged(object sender, EventArgs e)
        {
            Settings.ManualContactImagePathEntry = checkBoxManualContactImagePathEntry.Checked;
        }
        
        private void checkBoxSynchronizePhoneBook_CheckedChanged(object sender, EventArgs e)
        {
            checkBoxManualContactImagePathEntry.Enabled = checkBoxSynchronizePhoneBook.Checked;
            checkBoxManualContactImagePathEntry.Checked = !checkBoxSynchronizePhoneBook.Checked;

            Settings.SynchronizePhoneBook = checkBoxSynchronizePhoneBook.Checked;
        }

        private void checkBoxEnableNASShare_CheckedChanged(object sender, EventArgs e)
        {
            textBoxNASShareName.Enabled = checkBoxEnableNASShare.Checked;
            textBoxVBPath.Enabled = checkBoxEnableNASShare.Checked;
        }

        #region Nested type: SetTextCallback

        private delegate void SetTextCallback(FritzBoxClient.LogLevel logLevel, string logMessage);

        #endregion Nested type: SetTextCallback
    }
}