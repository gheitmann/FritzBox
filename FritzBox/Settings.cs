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
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using MediaPortal.Configuration;
using MediaPortal.ServiceImplementations;
using System.IO;
using FritzManager;
using Microsoft.Win32;

namespace FritzBox
{
    internal static class Settings
    {
        static Logger Log = LoggerFactory.getLogger("Settings");

        #region Variables and constants

        private const string PLUGIN_NAME = "FRITZ!Box Manager";
        
        private static List<String> _mSNList;

        private static List<String> _extensionList;

        private const string encryptionPassphrase = "j/§=sFf)39=Jd&wVZj37";

        #endregion Variables and constants

        #region Properties

        public static bool ExtensiveLogging { get; set; }

        /// <summary>
        /// show notification on incoming call
        /// </summary>
        public static bool ShowNotificationOnIncomingCall { get; set; }

        /// <summary>
        /// show notification on incoming call
        /// </summary>
        public static bool ShowNotificationOnOutgoingCall { get; set; }

        /// <summary>
        /// stop media on incoming call when an event happend
        /// </summary>
        public static bool PauseMediaOnIncomingCall { get; set; }

        /// <summary>
        /// resume media on incoming call when notification is closed
        /// </summary>
        public static bool ResumeMediaOnIncomingCall { get; set; }

        /// <summary>
        /// stop media on outgoing call when an event happend
        /// </summary>
        public static bool PauseMediaOnOutgoingCall { get; set; }

        /// <summary>
        /// resume media on outgoing call when notification is closed
        /// </summary>
        /// 
        public static bool ResumeMediaOnOutgoingCall { get; set; }
        
        public static int MaximumNotifications { get; set; }

        /// <summary>
        /// autoclose the dialog after the timeout expired
        /// </summary>
        public static int NotificationTimeout { get; set; }

        public static bool CloseNotificationOnTimeout { get; set; }

        public static bool CloseNotificationOnConnectionClosed { get; set; }

        public static bool ShowPhoneNumberOnNotification { get; set; }

        public static bool ShowUnknownCaller { get; set; }

        public static bool ShowPhoneTypeOnNotification { get; set; }

        public static bool FilterMSNs { get; set; }

        public static bool FilterExtensions { get; set; }

        public static string IncomingSoundPath { get; set; }

        public static List<String> MSNList
        {
            get
            {
                if (_mSNList == null) _mSNList = new List<String>();

                return _mSNList;
            }
            set { _mSNList = value; }
        }

        public static List<String> ExtensionList
        {
            get
            {
                if (_extensionList == null) _extensionList = new List<String>();

                return _extensionList;
            }
            set { _extensionList = value; }
        }

        public static bool NASShareIsEnabled { get; set; }
        public static string VBPath { get; set; }
        public static string NASShareName { get; set; }
        public static string UserName { get; set; }
        public static string Password { get; set; }
        public static string DialPort { get; set; }
        public static GUIMode CurrentMode { get; set; }
        public static CallListFilter CurrentFilter { get; set; }

        public static int UpdateInterval { get; set; }
        public static bool PhoneBookEnabled { get; set; }

        public static string MediaPortalSkin { get; private set; }

        public static string CountryCode { get; private set; }

        public static string AreaCode { get; private set; }

        public static string PhoneBookFilePath { get; private set; }

        public static bool SynchronizePhoneBook { get; set; }

        public static bool ManualContactImagePathEntry { get; set; }

        public static string SkinMediaFolderPath { get; private set; }

        public static string ContactImagesFolderPath { get; private set; }

        public static int FritzBoxFirmwareMainVersion { get; set; }

        public static int FritzBoxFirmwareSubVersion { get; set; }

        public static string FritzBoxName { get; set; }

        #endregion Properties

        #region Contructor

        static Settings()
        {
            PauseMediaOnIncomingCall = true;
            ResumeMediaOnIncomingCall = true;
            PauseMediaOnOutgoingCall = true;
            ResumeMediaOnOutgoingCall = true;
            MaximumNotifications = 20;
            NotificationTimeout = 10;
        }

        #endregion

        public static void Load()
        {
            Log.Info("Loading settings");

            using (MediaPortal.Profile.Settings xmlreader = new MediaPortal.Profile.Settings(Config.GetFile(Config.Dir.Config, "MediaPortal.xml")))
            {
                // connection settings
                FritzBoxClient.Address = xmlreader.GetValueAsString(PLUGIN_NAME, "FRITZ!Box address", "fritz.box");
                FritzBoxClient.Port = xmlreader.GetValueAsInt(PLUGIN_NAME, "FRITZ!Box port", 1012);

                UserName = xmlreader.GetValueAsString(PLUGIN_NAME, "User name", "ftpuser");
                Password = StringEncryption.DecryptString(xmlreader.GetValue(PLUGIN_NAME, "FRITZ!Box password"), encryptionPassphrase);

                DialPort = xmlreader.GetValueAsString(PLUGIN_NAME, "Phone dial port", "50");

                NASShareIsEnabled = xmlreader.GetValueAsBool(PLUGIN_NAME, "NAS share is enabled", true);
                NASShareName = xmlreader.GetValueAsString(PLUGIN_NAME, "NAS share name", "FRITZ.NAS");
                VBPath = xmlreader.GetValueAsString(PLUGIN_NAME, "Voice box path", FritzBoxClient.Address + "\\" + NASShareName + @"\FRITZ\voicebox");

                // phone book settings
                PhoneBookFilePath = Config.GetFolder(Config.Dir.Config) + "\\FRITZ!Box Manager Phone Book.xml";

                // call notification settings
                ShowNotificationOnIncomingCall = xmlreader.GetValueAsBool(PLUGIN_NAME, "Show notification on incoming call", true);
                ShowNotificationOnOutgoingCall = xmlreader.GetValueAsBool(PLUGIN_NAME, "Show notification on outgoing call", true);

                MaximumNotifications = xmlreader.GetValueAsInt(PLUGIN_NAME, "Maximum notifications", 20);
                CloseNotificationOnTimeout = xmlreader.GetValueAsBool(PLUGIN_NAME, "Close notification on timeout", false);
                NotificationTimeout = xmlreader.GetValueAsInt(PLUGIN_NAME, "Notification timeout", 10);
                CloseNotificationOnConnectionClosed = xmlreader.GetValueAsBool(PLUGIN_NAME, "Close notification on connection closed", true);
                
                FilterMSNs = xmlreader.GetValueAsBool(PLUGIN_NAME, "Filter MSNs", false);

                string strMSNs = xmlreader.GetValueAsString(PLUGIN_NAME, "MSNs", String.Empty);                
                char[] charSeparators = new[] { ';' };
                MSNList.Clear(); // necessary to avoid multiple entries when FRITZ!Box Manager configuration window is closed and re-opened without closing the MediaPortal Configuration window

                foreach (string mSN in strMSNs.Split(charSeparators, StringSplitOptions.RemoveEmptyEntries))
                {
                    if (!MSNList.Contains(mSN)) MSNList.Add(mSN);
                }

                FilterExtensions = xmlreader.GetValueAsBool(PLUGIN_NAME, "Filter call extensions", false);

                string strExtensions = xmlreader.GetValueAsString(PLUGIN_NAME, "Call extensions", String.Empty);
                ExtensionList.Clear(); // necessary to avoid multiple entries when FRITZ!Box Manager configuration window is closed and re-opened without closing the MediaPortal Configuration window

                foreach (string extension in strExtensions.Split(charSeparators, StringSplitOptions.RemoveEmptyEntries))
                {
                    if (!ExtensionList.Contains(extension)) ExtensionList.Add(extension);
                }

                PauseMediaOnIncomingCall = xmlreader.GetValueAsBool(PLUGIN_NAME, "Pause media on incoming call", true);
                ResumeMediaOnIncomingCall = xmlreader.GetValueAsBool(PLUGIN_NAME, "Resume media on incoming call", true);
                PauseMediaOnOutgoingCall = xmlreader.GetValueAsBool(PLUGIN_NAME, "Pause media on outgoing call", false);
                ResumeMediaOnOutgoingCall = xmlreader.GetValueAsBool(PLUGIN_NAME, "Resume media on outgoing call", false);

                IncomingSoundPath = xmlreader.GetValueAsString(PLUGIN_NAME, "Incoming call sound path", String.Empty);

                PhoneBookEnabled = xmlreader.GetValueAsBool(PLUGIN_NAME, "Use phone book on notification", true);
                ShowUnknownCaller = xmlreader.GetValueAsBool(PLUGIN_NAME, "Show unknown caller on notification", true);
                ShowPhoneTypeOnNotification = xmlreader.GetValueAsBool(PLUGIN_NAME, "Show phone type on notification", true);
                ShowPhoneNumberOnNotification = xmlreader.GetValueAsBool(PLUGIN_NAME, "Show phone number on notification", true);

                // miscellaneous settings
                UpdateInterval = xmlreader.GetValueAsInt(PLUGIN_NAME, "Update interval", 300);
                if (UpdateInterval < 30) UpdateInterval = 30; // ensure that update timer interval is not smaller than 30 seconds

                SynchronizePhoneBook = xmlreader.GetValueAsBool(PLUGIN_NAME, "Synchronize phone book", true);

                ExtensiveLogging = xmlreader.GetValueAsBool(PLUGIN_NAME, "Extensive logging", false);

                ManualContactImagePathEntry = xmlreader.GetValueAsBool(PLUGIN_NAME, "Manual contact image path entry", false);

                // FRITZ!Box information
                FritzBoxName = xmlreader.GetValueAsString(PLUGIN_NAME, "FRITZ!Box name", String.Empty);
                FritzBoxFirmwareMainVersion = xmlreader.GetValueAsInt(PLUGIN_NAME, "FRITZ!Box firmware main version", 0);
                FritzBoxFirmwareSubVersion = xmlreader.GetValueAsInt(PLUGIN_NAME, "FRITZ!Box firmware sub version", 0);

                // GUI settings
                CurrentMode = (GUIMode)xmlreader.GetValueAsInt(PLUGIN_NAME, "Current mode", 0);
                CurrentFilter = (CallListFilter)xmlreader.GetValueAsInt(PLUGIN_NAME, "Current filter", 0);
                
                // current skin setting
                MediaPortalSkin = xmlreader.GetValueAsString("skin", "name", "DefaultWide");

                SkinMediaFolderPath = Path.Combine(Config.GetSubFolder(Config.Dir.Skin, MediaPortalSkin), "Media");

                ContactImagesFolderPath = Config.GetSubFolder(Config.Dir.Thumbs, "FRITZ!Box Manager") + "\\Contact images";

                // country and area codes
                getCountryAndAreaCode();

                // convert and delete old settings
                convertAndDeleteOldSettings();
            }
        }

        public static void Save()
        {
            Log.Info("Saving settings");

            using (MediaPortal.Profile.Settings xmlwriter = new MediaPortal.Profile.Settings(Config.GetFile(Config.Dir.Config, "MediaPortal.xml")))
            {
                // connection settings
                xmlwriter.SetValue(PLUGIN_NAME, "FRITZ!Box address", FritzBoxClient.Address);
                xmlwriter.SetValue(PLUGIN_NAME, "FRITZ!Box port", FritzBoxClient.Port);

                xmlwriter.SetValue(PLUGIN_NAME, "User name", UserName);
                xmlwriter.SetValue(PLUGIN_NAME, "FRITZ!Box password", StringEncryption.EncryptString(Password, encryptionPassphrase));

                xmlwriter.SetValueAsBool(PLUGIN_NAME, "NAS share is enabled", NASShareIsEnabled);
                xmlwriter.SetValue(PLUGIN_NAME, "Voice box path", VBPath);
                xmlwriter.SetValue(PLUGIN_NAME, "Phone dial port", DialPort);

                xmlwriter.SetValue(PLUGIN_NAME, "NAS share name", NASShareName);

                // call notification settings
                xmlwriter.SetValueAsBool(PLUGIN_NAME, "Show notification on incoming call", ShowNotificationOnIncomingCall);
                xmlwriter.SetValueAsBool(PLUGIN_NAME, "Show notification on outgoing call", ShowNotificationOnOutgoingCall);

                xmlwriter.SetValue(PLUGIN_NAME, "Maximum notifications", MaximumNotifications);
                xmlwriter.SetValueAsBool(PLUGIN_NAME, "Close notification on timeout", CloseNotificationOnTimeout);
                xmlwriter.SetValue(PLUGIN_NAME, "Notification timeout", NotificationTimeout);
                xmlwriter.SetValueAsBool(PLUGIN_NAME, "Close notification on connection closed", CloseNotificationOnConnectionClosed);

                xmlwriter.SetValueAsBool(PLUGIN_NAME, "Filter MSNs", FilterMSNs);

                string strMSNs = String.Empty;
                
                foreach (string mSN in MSNList)
                {
                    strMSNs += mSN + ";";
                }

                xmlwriter.SetValue(PLUGIN_NAME, "MSNs", strMSNs);

                xmlwriter.SetValueAsBool(PLUGIN_NAME, "Filter call extensions", FilterExtensions);

                string strExtensions = String.Empty;

                foreach (string extension in ExtensionList)
                {
                    strExtensions += extension + ";";
                }

                xmlwriter.SetValue(PLUGIN_NAME, "Call extensions", strExtensions);

                xmlwriter.SetValue(PLUGIN_NAME, "Incoming call sound path", IncomingSoundPath);

                xmlwriter.SetValueAsBool(PLUGIN_NAME, "Pause media on incoming call", PauseMediaOnIncomingCall);
                xmlwriter.SetValueAsBool(PLUGIN_NAME, "Resume media on incoming call", ResumeMediaOnIncomingCall);
                xmlwriter.SetValueAsBool(PLUGIN_NAME, "Pause media on outgoing call", PauseMediaOnOutgoingCall);
                xmlwriter.SetValueAsBool(PLUGIN_NAME, "Resume media on outgoing call", ResumeMediaOnOutgoingCall);

                xmlwriter.SetValueAsBool(PLUGIN_NAME, "Use phone book on notification", PhoneBookEnabled);
                xmlwriter.SetValueAsBool(PLUGIN_NAME, "Show unknown caller on notification", ShowUnknownCaller);
                xmlwriter.SetValueAsBool(PLUGIN_NAME, "Show phone type on notification", ShowPhoneTypeOnNotification);
                xmlwriter.SetValueAsBool(PLUGIN_NAME, "Show phone number on notification", ShowPhoneNumberOnNotification);

                // miscellaneous settings
                xmlwriter.SetValue(PLUGIN_NAME, "Update interval", UpdateInterval);
                
                xmlwriter.SetValueAsBool(PLUGIN_NAME, "Extensive logging", ExtensiveLogging);

                xmlwriter.SetValueAsBool(PLUGIN_NAME, "Synchronize phone book", SynchronizePhoneBook);

                xmlwriter.SetValueAsBool(PLUGIN_NAME, "Manual contact image path entry", ManualContactImagePathEntry);

                // FRITZ!Box information
                xmlwriter.SetValue(PLUGIN_NAME, "FRITZ!Box name", FritzBoxName);
                xmlwriter.SetValue(PLUGIN_NAME, "FRITZ!Box firmware main version", FritzBoxFirmwareMainVersion);
                xmlwriter.SetValue(PLUGIN_NAME, "FRITZ!Box firmware sub version", FritzBoxFirmwareSubVersion);

                // GUI settings
                xmlwriter.SetValue(PLUGIN_NAME, "Current mode", (int)CurrentMode);
                xmlwriter.SetValue(PLUGIN_NAME, "Current filter", (int)CurrentFilter);
            }
        }

        private static void getCountryAndAreaCode()
        {
            RegistryKey regKeyTelephoneLocations;

            try
            {
                regKeyTelephoneLocations = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Telephony\Locations");

                int currentID = (int)regKeyTelephoneLocations.GetValue("CurrentID");

                CountryCode = regKeyTelephoneLocations.OpenSubKey("Location" + currentID).GetValue("Country").ToString();
                AreaCode = regKeyTelephoneLocations.OpenSubKey("Location" + currentID).GetValue("AreaCode").ToString();
            }
            catch
            {
                Log.Info("Country and area code could not be queried from Windows. MSN detection works limited only");
            }
        }

        private static void convertAndDeleteOldSettings()
        {
            using (MediaPortal.Profile.Settings xmlwriter = new MediaPortal.Profile.Settings(Config.GetFile(Config.Dir.Config, "MediaPortal.xml")))
            {
                // no more existing/renamed settings
                xmlwriter.RemoveEntry(PLUGIN_NAME, "showMsnOnHeading");

                if (!String.IsNullOrEmpty(xmlwriter.GetValue(PLUGIN_NAME, "abpath")))
                {
                    VBPath = xmlwriter.GetValue(PLUGIN_NAME, "abpath");
                    xmlwriter.RemoveEntry(PLUGIN_NAME, "abpath");
                }

                xmlwriter.RemoveEntry(PLUGIN_NAME, "stopMedia");
                xmlwriter.RemoveEntry(PLUGIN_NAME, "resumeMedia");

                xmlwriter.RemoveEntry(PLUGIN_NAME, "suffixHome");
                xmlwriter.RemoveEntry(PLUGIN_NAME, "suffixWork");
                xmlwriter.RemoveEntry(PLUGIN_NAME, "suffixMobile");

                xmlwriter.RemoveEntry(PLUGIN_NAME, "useInversSearch");
                xmlwriter.RemoveEntry(PLUGIN_NAME, "defaultAreacode");

                xmlwriter.RemoveEntry(PLUGIN_NAME, "saveUnknownCaller");

                xmlwriter.RemoveEntry(PLUGIN_NAME, "showMSNOnNotify");

                xmlwriter.RemoveEntry(PLUGIN_NAME, "timeout");

                xmlwriter.RemoveEntry(PLUGIN_NAME, "showPhoneNumberOnNotify");

                xmlwriter.RemoveEntry(PLUGIN_NAME, "maxNotifies");

                // consolidated settings from "fritzbox" & "FritzManager" to "FRITZ!Box Manager"
                string sectionName, entryName;

                sectionName = "fritzbox";
                entryName = "address";

                if (xmlwriter.GetValueAsString(sectionName, entryName, null) != null)
                {
                    FritzBoxClient.Address = xmlwriter.GetValueAsString(sectionName, entryName, null);
                    xmlwriter.RemoveEntry(sectionName, entryName);
                }

                entryName = "port";

                if (xmlwriter.GetValueAsString(sectionName, entryName, null) != null)
                {
                    FritzBoxClient.Port = xmlwriter.GetValueAsInt(sectionName, entryName, 0);
                    xmlwriter.RemoveEntry(sectionName, entryName);
                }

                entryName = "showNotificationOnIncomingCall";

                if (xmlwriter.GetValueAsString(sectionName, entryName, null) != null)
                {
                    ShowNotificationOnIncomingCall = xmlwriter.GetValueAsBool(sectionName, entryName, false);
                    xmlwriter.RemoveEntry(sectionName, entryName);
                }

                entryName = "showNotificationOnOutgoingCall";

                if (xmlwriter.GetValueAsString(sectionName, entryName, null) != null)
                {
                    ShowNotificationOnOutgoingCall = xmlwriter.GetValueAsBool(sectionName, entryName, false);
                    xmlwriter.RemoveEntry(sectionName, entryName);
                }

                entryName = "maximumNotifications";

                if (xmlwriter.GetValueAsString(sectionName, entryName, null) != null)
                {
                    MaximumNotifications = xmlwriter.GetValueAsInt(sectionName, entryName, 0);
                    xmlwriter.RemoveEntry(sectionName, entryName);
                }

                entryName = "closeOnTimeout";

                if (xmlwriter.GetValueAsString(sectionName, entryName, null) != null)
                {
                    CloseNotificationOnTimeout = xmlwriter.GetValueAsBool(sectionName, entryName, false);
                    xmlwriter.RemoveEntry(sectionName, entryName);
                }

                entryName = "notificationTimeout";

                if (xmlwriter.GetValueAsString(sectionName, entryName, null) != null)
                {
                    NotificationTimeout = xmlwriter.GetValueAsInt(sectionName, entryName, 0);
                    xmlwriter.RemoveEntry(sectionName, entryName);
                }

                entryName = "closeOnConnectionClosed";

                if (xmlwriter.GetValueAsString(sectionName, entryName, null) != null)
                {
                    CloseNotificationOnConnectionClosed = xmlwriter.GetValueAsBool(sectionName, entryName, false);
                    xmlwriter.RemoveEntry(sectionName, entryName);
                }

                entryName = "filterMSNs";

                if (xmlwriter.GetValueAsString(sectionName, entryName, null) != null)
                {
                    FilterMSNs = xmlwriter.GetValueAsBool(sectionName, entryName, false);
                    xmlwriter.RemoveEntry(sectionName, entryName);
                }

                entryName = "MSN";

                if (xmlwriter.GetValueAsString(sectionName, entryName, null) != null)
                {
                    string strMSNs = xmlwriter.GetValueAsString(sectionName, entryName, String.Empty);
                    char[] charSeparators = new[] { ';' };
                    MSNList.Clear(); // necessary to avoid multiple entries when FRITZ!Box Manager configuration window is closed and re-opened without closing the MediaPortal Configuration window

                    foreach (string mSN in strMSNs.Split(charSeparators, StringSplitOptions.RemoveEmptyEntries))
                    {
                        if (!MSNList.Contains(mSN)) MSNList.Add(mSN);
                    }

                    xmlwriter.RemoveEntry(sectionName, entryName);
                }

                entryName = "filterExtensions";

                if (xmlwriter.GetValueAsString(sectionName, entryName, null) != null)
                {
                    FilterExtensions = xmlwriter.GetValueAsBool(sectionName, entryName, false);
                    xmlwriter.RemoveEntry(sectionName, entryName);
                }

                entryName = "pauseMediaOnIncomingCall";

                if (xmlwriter.GetValueAsString(sectionName, entryName, null) != null)
                {
                    PauseMediaOnIncomingCall = xmlwriter.GetValueAsBool(sectionName, entryName, true);
                    xmlwriter.RemoveEntry(sectionName, entryName);
                }

                entryName = "resumeMediaOnIncomingCall";

                if (xmlwriter.GetValueAsString(sectionName, entryName, null) != null)
                {
                    ResumeMediaOnIncomingCall = xmlwriter.GetValueAsBool(sectionName, entryName, true);
                    xmlwriter.RemoveEntry(sectionName, entryName);
                }

                entryName = "pauseMediaOnOutgoingCall";

                if (xmlwriter.GetValueAsString(sectionName, entryName, null) != null)
                {
                    PauseMediaOnOutgoingCall = xmlwriter.GetValueAsBool(sectionName, entryName, false);
                    xmlwriter.RemoveEntry(sectionName, entryName);
                }

                entryName = "resumeMediaOnOutgoingCall";

                if (xmlwriter.GetValueAsString(sectionName, entryName, null) != null)
                {
                    ResumeMediaOnOutgoingCall = xmlwriter.GetValueAsBool(sectionName, entryName, false);
                    xmlwriter.RemoveEntry(sectionName, entryName);
                }

                entryName = "incomingSound";

                if (xmlwriter.GetValueAsString(sectionName, entryName, null) != null)
                {
                    IncomingSoundPath = xmlwriter.GetValueAsString(sectionName, entryName, null);
                    xmlwriter.RemoveEntry(sectionName, entryName);
                }

                entryName = "usePhonebook";

                if (xmlwriter.GetValueAsString(sectionName, entryName, null) != null)
                {
                    PhoneBookEnabled = xmlwriter.GetValueAsBool(sectionName, entryName, false);
                    xmlwriter.RemoveEntry(sectionName, entryName);
                }

                entryName = "showUnknownCaller";

                if (xmlwriter.GetValueAsString(sectionName, entryName, null) != null)
                {
                    ShowUnknownCaller = xmlwriter.GetValueAsBool(sectionName, entryName, false);
                    xmlwriter.RemoveEntry(sectionName, entryName);
                }

                entryName = "showPhoneTypeOnNotification";

                if (xmlwriter.GetValueAsString(sectionName, entryName, null) != null)
                {
                    ShowPhoneTypeOnNotification = xmlwriter.GetValueAsBool(sectionName, entryName, false);
                    xmlwriter.RemoveEntry(sectionName, entryName);
                }

                entryName = "showPhoneNumberOnNotification";

                if (xmlwriter.GetValueAsString(sectionName, entryName, null) != null)
                {
                    ShowPhoneNumberOnNotification = xmlwriter.GetValueAsBool(sectionName, entryName, false);
                    xmlwriter.RemoveEntry(sectionName, entryName);
                }

                entryName = "extensiveLogging";

                if (xmlwriter.GetValueAsString(sectionName, entryName, null) != null)
                {
                    ExtensiveLogging = xmlwriter.GetValueAsBool(sectionName, entryName, false);
                    xmlwriter.RemoveEntry(sectionName, entryName);
                }

                sectionName = "FritzManager";
                entryName = "passwd";

                if (xmlwriter.GetValueAsString(sectionName, entryName, null) != null)
                {
                    Password = StringEncryption.DecryptString(xmlwriter.GetValueAsString(sectionName, entryName, null), encryptionPassphrase);
                    if (Password == null) Password = xmlwriter.GetValue(sectionName, entryName);  // if the password was not encrypted read it in clear text (for older FRITZ!Box Manager versions)
                    xmlwriter.RemoveEntry(sectionName, entryName);
                }

                entryName = "dialport";

                if (xmlwriter.GetValueAsString(sectionName, entryName, null) != null)
                {
                    DialPort = xmlwriter.GetValueAsString(sectionName, entryName, null);
                    xmlwriter.RemoveEntry(sectionName, entryName);
                }
                entryName = "vBPath";

                if (xmlwriter.GetValueAsString(sectionName, entryName, null) != null)
                {
                    VBPath = xmlwriter.GetValueAsString(sectionName, entryName, null);
                    xmlwriter.RemoveEntry(sectionName, entryName);
                }

                entryName = "nASShareName";

                if (xmlwriter.GetValueAsString(sectionName, entryName, null) != null)
                {
                    NASShareName = xmlwriter.GetValueAsString(sectionName, entryName, null);
                    xmlwriter.RemoveEntry(sectionName, entryName);
                }

                entryName = "currentMode";

                if (xmlwriter.GetValueAsString(sectionName, entryName, null) != null)
                {
                    CurrentMode = (GUIMode)xmlwriter.GetValueAsInt(sectionName, entryName, 0);
                    xmlwriter.RemoveEntry(sectionName, entryName);
                }

                entryName = "currentFilter";

                if (xmlwriter.GetValueAsString(sectionName, entryName, null) != null)
                {
                    CurrentFilter = (CallListFilter)xmlwriter.GetValueAsInt(sectionName, entryName, 0);
                    xmlwriter.RemoveEntry(sectionName, entryName);
                }

                entryName = "updateInterval";

                if (xmlwriter.GetValueAsString(sectionName, entryName, null) != null)
                {
                    UpdateInterval = xmlwriter.GetValueAsInt(sectionName, entryName, 0);
                    xmlwriter.RemoveEntry(sectionName, entryName);
                }
            }
        }
    }
}
