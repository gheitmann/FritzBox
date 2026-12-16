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
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Threading;
using FritzManager;
using MediaPortal.Configuration;
using MediaPortal.Dialogs;
using MediaPortal.GUI.Library;
using MediaPortal.Player;
using MediaPortal.Util;
using Microsoft.Win32;

namespace FritzBox
{
    public enum GUIMode
    {
        CallList = 0,
        VoiceBox = 1,
        PhoneBook = 2
    }

    internal enum CallListFilter
    {
        All = 0,
        Incoming = 1,
        Outgoing = 2,
        Unanswered = 3
    }

    [PluginIcons("FritzBox.FritzBox.png", "FritzBox.FritzBoxDisabled.png")]
    public class FritzBox : GUIWindow, ISetupForm, IPlugin
    {
        static Logger Log = LoggerFactory.getLogger("FritzBox");

        #region CallMonitor

        #region Variables

        private readonly List<CallAction> _actionList = new List<CallAction>();
        private readonly List<CallAction> _notificationQueue = new List<CallAction>();
        private bool _showNotification = true;
        private GUIDialogNotify _tempNotification;
        private int notificationCount = 0;
        private CallAction.CallType lastCallActionType; // necessary to avoid that notification window isn't closed on quick sequent call actions
        private string currentConnectionID;
        private UNCAccessWithCredentials nASShareConnection;

        #endregion Variables

        #region Private Functions/Methods

        private void OnStartExternal(Process proc, bool waitForExit)
        {
            if (waitForExit) _showNotification = false;
            else _showNotification = true;
        }

        private void OnStopExternal(Process proc, bool waitForExit)
        {
            _showNotification = true;
            _notificationQueue.Clear();
        }

        private void OnCallAction(CallAction callAction)
        {
            callAction.WriteToLog();

            // verify that the call action is the same as the current handled call (if there is one)
            if (currentConnectionID == null) currentConnectionID = callAction.ConnectionID;
            else if (currentConnectionID != callAction.ConnectionID)
            {
                Log.Debug("Another call action is running (connection ID " + currentConnectionID + " is running. Call action is beeing ignored");
                return;
            }

            lastCallActionType = callAction.Type;           

            if (!_showNotification)
            {
                Log.Info("External process is running. Notification is queued and will be shown later");
                _notificationQueue.Add(callAction);
                return;
            }

            switch (callAction.Type)
            {
                case CallAction.CallType.Incoming:
                    OnCall(callAction);
                    break;
                case CallAction.CallType.Outgoing:
                    OnCall(callAction);
                    break;
                case CallAction.CallType.ConnectionStarted:
                    if (!isExtensionEnabled(callAction.Extension))
                    {
                        Log.Info("Extension isn't enabled for notification. If notification window is opened it will be closed");
                        closeNotificationWindow();
                    }
                    break;
                case CallAction.CallType.ConnectionClosed:
                    if (Settings.CloseNotificationOnConnectionClosed)
                    {
                        Log.Info("\"Auto-close after connection is closed\" setting is enabled");
                        closeNotificationWindow();
                    }

                    currentConnectionID = null;                    

                    // update call list
                    worker.EnqueueTask(new Task(Task.TaskAction.LoadCallListItems, null));
                    break;
                default:
                    Log.Error("Incorrect call type");
                    break;
            }
        }

        private void OnLogAction(FritzBoxClient.LogLevel logLevel, string logMessage)
        {
            switch (logLevel)
            {
                case FritzBoxClient.LogLevel.Debug:
                    Log.Debug(logMessage);
                    break;
                case FritzBoxClient.LogLevel.Error:
                    Log.Error(logMessage);
                    break;
                case FritzBoxClient.LogLevel.Warning:
                    Log.Warn(logMessage);
                    break;
                case FritzBoxClient.LogLevel.Info:
                    Log.Info(logMessage);
                    break;
                default:
                    break;
            }
        }

        private void OnConnectedAction()
        {
            updateTimer.Start();

            string nASSharePath = @"\\" + FritzBoxClient.Address + "\\" + Settings.NASShareName;
            if (!Directory.Exists(nASSharePath) && Settings.NASShareIsEnabled)
            {
                Log.Debug("Connecting with FRITZ!Box NAS share");

                nASShareConnection = new UNCAccessWithCredentials();                

                if (nASShareConnection.NetUseWithCredentials(nASSharePath, Settings.UserName, "", Settings.Password))
                {
                    Log.Info("Connected with FRITZ!Box NAS share");
                }
                else
                {
                    Log.Error("Failed to connect with FRITZ!Box NAS share");
                }
            }
        }

        private void OnDisconnectedAction()
        {
            updateTimer.Stop();
            if (_tempNotification != null && isNotificationWindowOpened()) closeNotificationWindow();
            currentConnectionID = null;

            if (nASShareConnection != null)
            {
                Log.Debug("Disconnecting from FRITZ!Box NAS share");
                nASShareConnection.NetUseDelete(); // disconnecting is done asynchronously and takes about 15 seconds
            }
        }

        private void OnLoggedInAction()
        {
            sessionTimer.Start();

            Log.Debug("Forcing data load after login");
            loadDataInBackground();
        }

        private void OnLoggedOffAction()
        {
            sessionTimer.Stop();
        }

        private void OnCall(CallAction callAction)
        {
            Log.Info("New call");

            // check for queued actions
            if (_tempNotification != null)
            {
                Log.Info("Yet another dialog is active. Action is sent to queue");

                if (_actionList.Count < Settings.MaximumNotifications - 1) _actionList.Add(callAction);

                return;
            }

            if (isMSNEnabled(callAction.MSN)) // check if MSN is enabled
            {
                // find contact in phone book
                if (Settings.PhoneBookEnabled) callAction.Caller = phoneBook.FindContactEntries(callAction.Caller);
                PhoneBookItem[] phoneBookItems = callAction.Caller.MatchedPhoneBookItems;

                // play sound
                string incomingSoundPath = null;

                if (callAction.Type == CallAction.CallType.Incoming)
                {
                    if (phoneBookItems != null && phoneBookItems[0] != null && !String.IsNullOrEmpty(phoneBookItems[0].RingTonePath)) incomingSoundPath = phoneBookItems[0].RingTonePath;
                    else if (!String.IsNullOrEmpty(Settings.IncomingSoundPath)) incomingSoundPath = Settings.IncomingSoundPath;

                    if (!String.IsNullOrEmpty(incomingSoundPath) && File.Exists(incomingSoundPath))
                    {
                        Log.Debug("Playing sound on incoming call: {0}", incomingSoundPath);
                        Utils.PlaySound(incomingSoundPath, false, true);
                    }
                }

                // check if call notification shall be shown
                bool showNotification = false;

                switch (callAction.Type)
                {
                    case CallAction.CallType.Incoming:
                        showNotification = Settings.ShowNotificationOnIncomingCall;
                        break;
                    case CallAction.CallType.Outgoing:
                        showNotification = Settings.ShowNotificationOnOutgoingCall && isExtensionEnabled(callAction.Extension);
                        break;
                }

                if (showNotification)
                {
                    if (!Settings.PhoneBookEnabled)
                    {
                        Log.Info("Phone book is disabled. Notification will be shown");
                        showNotification = true;
                    }
                    else
                    {
                        if (phoneBookItems != null)
                        {
                            if (Settings.ExtensiveLogging) Log.Info("Caller is identified by phone book as {0}", callAction.Caller.MatchedPhoneBookEntryNamesAndPhoneTypes);

                            if (phoneBookItems[0] != null && phoneBookItems[0].ShowCallNotification) showNotification = true;
                        }
                        else if (Settings.ShowUnknownCaller) showNotification = true; // unknown caller
                    }

                    // configure call notificaton
                    if (showNotification)
                    {

                        string strHeading = string.Empty;
                        string strImage = string.Empty;
                        string strText = string.Empty;

                        // ...heading 
                        switch (callAction.Type)
                        {
                            case CallAction.CallType.Incoming:
                                strHeading = LocalizeStrings.Get(1); // 1 = Incoming call
                                break;
                            case CallAction.CallType.Outgoing:
                                strHeading = LocalizeStrings.Get(2); // 2 = Outgoing call
                                break;
                        }

                        // ..image
                        strImage = phoneBook.GetCallerImagePath(callAction.Caller);

                        // ...message text
                        //strText = Environment.NewLine;

                        if (callAction.Caller.PhoneNumber != String.Empty)
                        {
                            if (phoneBookItems != null)
                            {
                                strText += callAction.Caller.MatchedPhoneBookEntryNames + Environment.NewLine;
                                if (Settings.ShowPhoneTypeOnNotification) strText += callAction.Caller.MatchedPhoneBookEntryPhoneTypes + Environment.NewLine;
                            }

                            if (Settings.ShowPhoneNumberOnNotification) strText += callAction.Caller.PhoneNumber + Environment.NewLine;
                        }
                        //else strText += LocalizeStrings.Get(3) + Environment.NewLine; // 3 = Unknown. The new line on string end avoids that the first number of the message box text gets cropped
                        else strText += LocalizeStrings.Get(3); // 3 = Unknown

                        // show call notification
                        showNotificationWindow(callAction.Type, strHeading, strImage, strText);
                    }
                }
            }
        }

        #endregion Private Functions/Methods

        #region Helper Methods

        private bool isMSNEnabled(string mSN)
        {
            if (!Settings.FilterMSNs)
            {
                Log.Info("MSN filter is disabled");
                return true;
            }
            else
            {
                if (mSN != String.Empty)
                {
                    if (Settings.MSNList.Contains(mSN))
                    {
                        Log.Info("MSN is on the filter list");
                        return true;
                    }
                    else
                    {
                        Log.Info("MSN is not on the list. Notification won't be shown");
                        return false;
                    }
                }
                else
                {
                    Log.Info("Unknown MSN. Filtering is disabled");
                    return true;
                }
            }
        }

        private bool isExtensionEnabled(string extension)
        {
            if (!Settings.FilterExtensions)
            {
                Log.Info("Extension filter is disabled");
                return true;
            }
            else
            {
                if (extension != String.Empty)
                {
                    if (Settings.ExtensionList.Contains(extension))
                    {
                        Log.Info("Extension is on the filter list");
                        return true;
                    }
                    else
                    {
                        Log.Info("Extension is not on the list. Notification will be automatically closed");
                        return false;
                    }
                }
                else
                {
                    Log.Info("Missing extension. Filtering is disabled");
                    return true;
                }
            }
        }

        private void showNotificationWindow(CallAction.CallType callType, string strHeading, string strImage, string strText)
        {
            bool resumePlayer = false;

            if (notificationCount >= Settings.MaximumNotifications) return;

            if (!isMovingPicturesOrMPTVSeriesDialogOpened()) // this check avoids that the current movie starts when dialog asking if the movie shall be continued on the last position is opened
            {
                // pause player
                if (g_Player.Playing && !g_Player.Paused)
                {
                    switch (callType)
                    {
                        case CallAction.CallType.Incoming:
                            if (Settings.PauseMediaOnIncomingCall)
                            {
                                g_Player.Pause();
                                resumePlayer = true;
                            }
                            break;
                        case CallAction.CallType.Outgoing:
                            if (Settings.PauseMediaOnOutgoingCall)
                            {
                                g_Player.Pause();
                                resumePlayer = true;
                            }
                            break;
                    }
                }

                // show dialog
                GUIDialogNotify dlgNotification = (GUIDialogNotify)GUIWindowManager.GetWindow((int)GUIWindow.Window.WINDOW_DIALOG_NOTIFY);
                if (dlgNotification == null) return;

                dlgNotification.Reset();
                dlgNotification.ClearAll();
                dlgNotification.SetHeading(strHeading);
                dlgNotification.SetImage(strImage);
                dlgNotification.SetText(strText);
                if (Settings.CloseNotificationOnTimeout) dlgNotification.TimeOut = Settings.NotificationTimeout;
                else dlgNotification.TimeOut = -1;

                _tempNotification = dlgNotification;

                if (lastCallActionType != CallAction.CallType.ConnectionClosed) // this check avoids that the notification window isn't closed on quick sequent call actions (e. g. incoming FAX messages)
                {
                    Log.Debug("Showing notification window");
                    dlgNotification.DoModal(GUIWindowManager.ActiveWindow);
                }

                // resume player
                if (resumePlayer && g_Player.Playing && g_Player.Paused)
                {
                    switch (callType)
                    {
                        case CallAction.CallType.Incoming:
                            if (Settings.ResumeMediaOnIncomingCall) g_Player.Pause();
                            break;
                        case CallAction.CallType.Outgoing:
                            if (Settings.ResumeMediaOnOutgoingCall) g_Player.Pause();
                            break;
                    }
                }

                _tempNotification = null;

                if (_actionList.Count > 0)
                {
                    CallAction tmpAction = _actionList[0];
                    _actionList.RemoveAt(0);
                    OnCallAction(tmpAction);
                }
            }
            else Log.Info("Moving Pictures or MP-TV Series dialog is opened, call notification won't be shown");
        }

        private bool isMovingPicturesOrMPTVSeriesDialogOpened()
        {
            if (GUIWindowManager.IsRouted)
            {
                if (GUIWindowManager.ActiveWindow == 96742 || GUIWindowManager.ActiveWindow == 9811) // 96742 = window ID of "Moving Pictures", 9811 = window ID of "MP-TV Series"
                {
                    if (GUIWindowManager.ActiveWindowEx == (int)GUIWindow.Window.WINDOW_DIALOG_YES_NO) return true;
                }
            }

            return false;
        }

        private bool isNotificationWindowOpened()
        {
            if (GUIWindowManager.IsRouted)
            {
                if (GUIWindowManager.ActiveWindowEx == (int)GUIWindow.Window.WINDOW_DIALOG_NOTIFY) return true;
            }

            return false;
        }

        private void closeNotificationWindow()
        {
            if (_tempNotification != null && isNotificationWindowOpened())
            {
                Log.Debug("Closing notification window");

                MediaPortal.GUI.Library.Action act = new MediaPortal.GUI.Library.Action();
                act.wID = MediaPortal.GUI.Library.Action.ActionType.ACTION_CLOSE_DIALOG;

                _tempNotification.OnAction(act);

                if (!isNotificationWindowOpened()) Log.Debug("Notification window has been closed");
                else
                {
                    Log.Debug("Notification couldn't be closed yet. Trying to close it again in one second");

                    // set session timer interval and start the timer
                    notificationWindowCloseTimer.Interval = 1000;
                    notificationWindowCloseTimer.AutoReset = false;
                    notificationWindowCloseTimer.Elapsed += OnCloseNotificationWindowTimerEvent;
                    notificationWindowCloseTimer.Start();
                }
            }
            else Log.Debug("Notification window wasn't opened");
        }

        #endregion Helper Methods

        #endregion CallMonitor

        #region <Interface> Implementations

        #region IPlugin Interface

        /// <summary>
        /// This method will be called by MediaPortal to start your process plugin
        /// </summary>
        public void Start()
        {
            Log.Info("FRITZ!Box Manager {0} plugin is starting", Assembly.GetExecutingAssembly().GetName().Version);

            thePlugin = this;

            LocalizeStrings.LoadLocalization();

            Settings.Load();

            // register events
            Utils.OnStartExternal += OnStartExternal;
            Utils.OnStopExternal += OnStopExternal;

            FritzBoxClient.LogEvent += OnLogAction;
            FritzBoxClient.ConnectedEvent += OnConnectedAction;
            FritzBoxClient.DisconnectedEvent += OnDisconnectedAction;
            FritzBoxClient.CallEvent += OnCallAction;

            Fritz.LoggedInEvent += OnLoggedInAction;
            Fritz.LoggedOffEvent += OnLoggedOffAction;

            FritzBoxClient.StartClient();
            
            startBackGroundWorker();

            // open FRITZ!Box connection
            fritz = new Fritz(Settings.Password, Config.GetFolder(Config.Dir.Config), FritzBoxClient.Address, Settings.DialPort);
            
            // load phone book from XML file
            phoneBook = new PhoneBook(fritz);
            phoneBook.LoadPhoneBookFromXMLFile();

            // set session timer interval
            sessionTimer.Interval = 590000;
            sessionTimer.Elapsed += OnSessionTimerEvent;

            // set update timer interval and start the timer
            int updateInterval = Settings.UpdateInterval;

            if (updateInterval != 0)
            {
                updateTimer.Interval = updateInterval * 1000; // interval is in seconds
                updateTimer.Elapsed += OnUpdateTimerEvent;
                updateTimer.Start();
            }

            loadDataInBackground();
        }

        /// <summary>
        /// this method will be called by MediaPortal to stop your process plugin
        /// </summary>
        public void Stop()
        {
            Log.Info("FRITZ!Box Manager {0} plugin is stopping", Assembly.GetExecutingAssembly().GetName().Version);

            FritzBoxClient.StopClient();

            // unregister events
            FritzBoxClient.LogEvent -= OnLogAction;
            FritzBoxClient.ConnectedEvent -= OnConnectedAction;
            FritzBoxClient.CallEvent -= OnCallAction;

            Utils.OnStartExternal -= OnStartExternal;
            Utils.OnStopExternal -= OnStopExternal;

            Fritz.LoggedInEvent += OnLoggedInAction;
        }

        #endregion IPlugin Interface

        #region ISetupForm Member

        /// <summary>
        /// With GetID it will be an window-plugin / otherwise a process-plugin
        /// Enter the id number here again
        /// </summary>
        public override int GetID
        {
            get { return GetWindowId(); }
            set { }
        }

        public string PluginName()
        {
            return "FRITZ!Box Manager";
        }

        public string Author()
        {
            return "Horned_Reaper, Steve, chefkoch";
        }

        public string Description()
        {
            return "Displays FRITZ!Box caller lists and voice box infos and notifies on incoming calls";
        }

        public void ShowPlugin()
        {
            try
            {
                FritzBoxConfig config = new FritzBoxConfig();
                config.ShowDialog();
            }
            catch (Exception ex)
            {
                Log.Error(ex.ToString());
            }
        }

        public bool CanEnable()
        {
            return true;
        }

        public int GetWindowId()
        {
            return 464554871;
        }

        public bool DefaultEnabled()
        {
            return true;
        }

        public bool HasSetup()
        {
            return true;
        }

        public bool GetHome(out string strButtonText, out string strButtonImage, out string strButtonImageFocus, out string strPictureImage)
        {
            strButtonText = LocalizeStrings.Get(28); // 28 = phone
            strButtonImage = String.Empty;
            strButtonImageFocus = String.Empty;
            strPictureImage = "hover_FritzBox.png";

            return true;
        }

        #endregion ISetupForm Member

        #endregion IPlugin Interface

        #region FritzManager

        #region enums

        #region Nested type: Filter

        #region Nested type: View

        private enum View
        {
            List = 0,
            Icons = 1,
            LargeIcons = 2,
        }

        #endregion Nested type: View

        #endregion Nested type: Filter
        
        #endregion enums

        #region skin

        [SkinControl(3)]
        protected GUISortButtonControl btnFilter;
        [SkinControl(4)]
        protected GUIButtonControl btnMode;
        [SkinControl(9)]
        protected GUIButtonControl btnUpdate;
        [SkinControl(2)]
        protected GUIButtonControl btnViewAs;
        [SkinControl(50)]
        protected GUIFacadeControl facadeView;
        [SkinControl(4711)]
        protected GUIFadeLabel headerLabel;

        #endregion skin

        #region fields

        // update timer for background thread
        private static System.Timers.Timer updateTimer = new System.Timers.Timer();
        // session timer for login thread
        private static System.Timers.Timer sessionTimer = new System.Timers.Timer();
        // timer to close remaining notification windows
        private static System.Timers.Timer notificationWindowCloseTimer = new System.Timers.Timer();
        // list of call items (callers)
        private List<CallItem> callItemList;
        // state of facade view
        private View currentView = View.List;
        // list of temporary files to delete
        private List<string> filesToDelete = new List<string>();
        // FritzBox WebGUI Client
        private static Fritz fritz;
        // stores mapped MSNs
        private Dictionary<string, string> mSNs = new Dictionary<string, string>();
        // phone book
        private PhoneBook phoneBook;
        // list of voice box messages
        private List<VoiceBoxItem> voiceBoxItemList;
        // worker for task
        private BackGroundWorker worker;
        // and the thread
        private Thread workerThread;
        // sync the access to call list
        private System.Object sync = new System.Object();
        // last selected phone book item in phone book list; used for phone book browsing
        private int selectedPhoneBookItemIndex = -1;

        #endregion fields

        // the instance
        private static FritzBox thePlugin;

        public override bool Init()
        {
            Log.Debug("Init called");

            Start();

            return Load(GUIGraphicsContext.Skin + @"\FritzManager.xml");
        }
       
        #region properties
 
        private static bool windowIsDisplayed
        {
            get
            {
                if (GUIWindowManager.ActiveWindow == thePlugin.GetWindowId()) return true;
                else return false;
            }
        }
        
        #endregion properties

        private void startBackGroundWorker()
        {
            if (worker == null || !worker.Running)
            {
                worker = new BackGroundWorker(this);
                workerThread = new Thread(worker.Run);
                workerThread.Start();
            }
        }
        
        private void stopBackGroundWorker()
        {
            if (worker != null)
            {
                worker.Stop();
                workerThread.Abort();
            }
        }

        public override void DeInit()
        {
            Log.Debug("DeInit called");

            CleanupTempFiles();

            stopBackGroundWorker();

            Stop();

            Settings.Save();

            base.DeInit();
        }

        /// <summary>
        /// deletes temporary files (decoded voice box messages)
        /// </summary>
        public void CleanupTempFiles()
        {
            // cleanup temporary files
            foreach (string file in filesToDelete)
            {
                File.Delete(file);
            }

            filesToDelete.Clear();
        }

        protected override void OnPageLoad()
        {
            showThumbPanel();

            // display error on missing FRITZ!Box settings
            if (String.IsNullOrEmpty(Settings.Password) && String.IsNullOrEmpty(Settings.VBPath)) showError(LocalizeStrings.Get(24)); // 24 = FRITZ!Box password and voice box path are missing in settings!
            
            btnUpdate.Label = LocalizeStrings.Get(25); // 25 = Update

            RefreshView(Settings.CurrentMode);

            loadDataInBackground();
        }

        private static void loadDataInBackground()
        {
            BackGroundWorker worker = thePlugin.worker;

            worker.EnqueueTask(new Task(Task.TaskAction.LoadCallListItems, null));
            if (Settings.NASShareIsEnabled && !String.IsNullOrEmpty(Settings.VBPath)) worker.EnqueueTask(new Task(Task.TaskAction.LoadVoiceBoxItems, null));
            if (Settings.SynchronizePhoneBook) worker.EnqueueTask(new Task(Task.TaskAction.SynchronizePhoneBook, null));
            if (Settings.NASShareIsEnabled && !Settings.ManualContactImagePathEntry && !String.IsNullOrEmpty(Settings.NASShareName)) worker.EnqueueTask(new Task(Task.TaskAction.SynchronizeContactImages, null));
            worker.EnqueueTask(new Task(Task.TaskAction.UpdateGUIProperties, null));

            // reset update timer to get the timer countdown reset
            updateTimer.Stop();
            updateTimer.Start();
        }

        private static void OnSessionTimerEvent(object source, System.Timers.ElapsedEventArgs e)
        {
            fritz.KeepAlive();
        }

        private static void OnUpdateTimerEvent(object source, System.Timers.ElapsedEventArgs e)
        {
            Log.Debug("Processing update timer event");
            loadDataInBackground();
        }

        private static void OnCloseNotificationWindowTimerEvent(object source, System.Timers.ElapsedEventArgs e)
        {
            thePlugin.closeNotificationWindow();
        }

        protected override void OnPageDestroy(int new_windowId)
        {
            CleanupTempFiles();
            base.OnPageDestroy(new_windowId);
        }

        /// <summary>
        /// update data for the views and show the wait cursor. Practical for user-initiated view updates
        /// </summary>
        /// <param name="forceReload">if set the data is loaded during the update in any case</param>
        protected void updateGUI(bool forceReload)
        {
            GUIWaitCursor.Show();

            if (forceReload)
            {
                if (Settings.CurrentMode == GUIMode.CallList) LoadCallListData();
                else if (Settings.CurrentMode == GUIMode.VoiceBox && !String.IsNullOrEmpty(Settings.VBPath)) LoadVoiceBoxItems();
                else if (Settings.CurrentMode == GUIMode.PhoneBook && forceReload) SynchronizePhoneBook();
            }

            RefreshView(Settings.CurrentMode);

            updateButtonStates();

            GUIWaitCursor.Hide();
        }

        public void LoadVoiceBoxItems()
        {
            if (FritzBoxClient.Connected)
            {
                List<VoiceBoxItem> newVoiceBoxItemList = VBReader.loadVoiceBoxDir(Settings.VBPath);

                int i = 0;
                bool voiceBoxItemListChanged = false;

                // check if call list update is required in GUI
                if (newVoiceBoxItemList != null)
                {
                    if (voiceBoxItemList == null || voiceBoxItemList.Count != newVoiceBoxItemList.Count) voiceBoxItemListChanged = true;
                    else
                    {
                        foreach (VoiceBoxItem voiceBoxItem in voiceBoxItemList)
                        {
                            if (!voiceBoxItem.Equals(newVoiceBoxItemList[i]))
                            {
                                voiceBoxItemListChanged = true;
                                break;
                            }

                            i++;
                        }
                    }

                    if (voiceBoxItemListChanged)
                    {
                        Log.Info("Loaded {0} voice box item(s)", newVoiceBoxItemList.Count);

                        lock (sync)
                        {
                            voiceBoxItemList = newVoiceBoxItemList;
                            worker.EnqueueTask(new Task(Task.TaskAction.RefreshView, null));
                        }
                    }
                    else Log.Debug("No voice box item list changes");
                }
            }
            else Log.Debug("Voice box items couldn't be loaded");
        }

        public void SynchronizePhoneBook()
        {
            if (phoneBook.SynchronizePhoneBook()) worker.EnqueueTask(new Task(Task.TaskAction.RefreshView, null));
        }

        public void SynchronizeContactImages()
        {
            phoneBook.SynchronizeContactImages();
        }

        /// <summary>
        /// refreshes a particular view. Practical for automatic view updates
        /// </summary>
        /// <param name="forceReload">the view to be updated</param>
        public void RefreshView(GUIMode gUIMode)
        {
            if (Settings.CurrentMode == gUIMode && windowIsDisplayed)
            {
                Log.Debug("Refreshing view");

                // remember selected list item position
                int selectedListItemIndex = facadeView.SelectedListItemIndex;

                if (Settings.CurrentMode == GUIMode.CallList) populateCallListItems();

                else if (Settings.CurrentMode == GUIMode.VoiceBox) populateVoiceBoxItems();
                else if (Settings.CurrentMode == GUIMode.PhoneBook)
                {
                    if (facadeView.Count > 0)
                    {
                        if (!facadeView[0].IsFolder && facadeView[0].Label == "..")
                        {
                            if (phoneBook.Items.ContainsKey(facadeView[0].Path)) populatePhoneBookItemNumbers(phoneBook.Items[facadeView[0].Path]); // when phone number list is opened update phone number list
                        }
                        else populatePhoneBookItems();
                    }
                    else populatePhoneBookItems();
                }

                // set focus to the item as before the list update, if none item is selected select the first one
                // the GUIFacadeControl control does not support to have none list item selected. The first item is always marked but not really selected (e. g. the picture is not shown)
                if (selectedListItemIndex != -1)
                {
                    if (selectedListItemIndex < facadeView.Count) facadeView.SelectedListItemIndex = selectedListItemIndex;
                    else facadeView.SelectedListItemIndex = facadeView.Count;
                }
                else if (facadeView.Count > 0) facadeView.SelectedListItemIndex = 0; // select the first item
            }
        }

        public void LoadCallListData()
        {
            byte[] data = fritz.LoadCallListData(true);

            refreshCallListData(data);
        }

        /// <summary>
        /// load internal callers list from CSV contained in data
        /// </summary>
        /// <param name="data">holds CSV list</param>
        protected void refreshCallListData(byte[] data)
        {
            List<CallItem> newCallItemList = CallItem.Load(new MemoryStream(data));

            int i = 0;
            bool callItemListChanged = false;

            // check if call list update is required in GUI
            if (newCallItemList != null)
            {
                if (callItemList == null || callItemList.Count != newCallItemList.Count) callItemListChanged = true;
                else
                {
                    foreach (CallItem callItem in callItemList)
                    {
                        if (!callItem.Equals(newCallItemList[i]))
                        {
                            callItemListChanged = true;
                            break;
                        }

                        i++;
                    }
                }

                if (callItemListChanged)
                {
                    Log.Info("Loaded {0} call list item(s)", newCallItemList.Count);

                    lock (sync)
                    {
                        callItemList = newCallItemList;
                        worker.EnqueueTask(new Task(Task.TaskAction.RefreshView, null));
                    }
                }
                else Log.Debug("No call list changes");
            }
        }

        protected string decode(VoiceBoxItem item)
        {
            System.Diagnostics.Process proc = new System.Diagnostics.Process();
            proc.EnableRaisingEvents = false;
            proc.StartInfo.FileName = "speexdec.exe";
            string target = Path.GetTempPath() + item.seq + ".wav";
            proc.StartInfo.Arguments = "\"" + Settings.VBPath + "\\rec\\" + item.filename + "\" \"" + target + "\"";
            proc.StartInfo.WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden;

            proc.Start();
            proc.WaitForExit();
            proc.Close();

            filesToDelete.Add(target);

            return target;
        }

        protected void populatePhoneBookItems()
        {
            if (phoneBook.Count > 0)
            {
                GUIListItem elem;
                string contactImagePath;

                facadeView.Clear();

                // add contacts to list view
                foreach (PhoneBookItem phoneBookItem in phoneBook.Items.Values)
                {
                    elem = new GUIListItem();
                    elem.IsFolder = true;
                    elem.Path = phoneBookItem.UniqueID;
                    elem.Label = phoneBookItem.Name;

                    contactImagePath = phoneBook.GetContactImagePath(phoneBookItem);
                    elem.ThumbnailImage = contactImagePath;
                    if (contactImagePath != Settings.SkinMediaFolderPath + @"\FritzBox\CallMonitor.Missing.png") elem.IconImage = contactImagePath;

                    facadeView.Add(elem);
                }

                if (selectedPhoneBookItemIndex < facadeView.Count) facadeView.SelectedListItemIndex = selectedPhoneBookItemIndex;
                else facadeView.SelectedItem = facadeView.Count - 1; // select last phone book item
            }
        }

        protected void populatePhoneBookItemNumbers(PhoneBookItem phoneBookItem)
        {
            GUIListItem elem;
            selectedPhoneBookItemIndex = facadeView.SelectedListItemIndex;

            facadeView.Clear();
            
            // add up folder item
            elem = new GUIListItem("..");

            elem.IconImage = "defaultFolderBack.png";
            elem.IconImageBig = "defaultFolderBackBig.png";

            facadeView.Add(elem);

            foreach (PhoneNumber phoneNumber in phoneBookItem.PhoneNumbers)
            {
                elem = new GUIListItem();

                elem.IconImage = phoneBook.GetPhoneNumberIconName(phoneNumber.type);
                elem.Label = phoneBook.GetPhoneNumberTypeLabel(phoneNumber.type);
                elem.Label2 = phoneNumber.Value;

                if (elem.Label2.Length > 0)
                {
                    elem.ThumbnailImage = phoneBook.GetContactImagePath(phoneBookItem);

                    facadeView.Add(elem);
                }
            }
        }

        /// <summary>
        /// fill in voice box items in facadeView
        /// </summary>
        protected void populateVoiceBoxItems()
        {
            facadeView.Clear();

            if (voiceBoxItemList != null)
            {
                CultureInfo ci = CultureInfo.InvariantCulture;
                string format = "dd.MM.yy HH:mm";
                voiceBoxItemList.Sort(VoiceBoxItem.CompareByDate);
                int i = 0;
                Caller caller;
                string callerName;

                foreach (VoiceBoxItem voiceBoxItem in voiceBoxItemList)
                {
                    if (voiceBoxItem.type == 3)
                    {
                        GUIListItem elem = new GUIListItem();
                        caller = phoneBook.FindContactEntries(voiceBoxItem.callerId);

                        string mSNName = voiceBoxItem.mynumber;

                        if (mSNs.ContainsValue(voiceBoxItem.mynumber)) mSNName = mSNs[voiceBoxItem.mynumber];

                        elem.Label = (voiceBoxItem.isNew == 1 ? "* " : "  ") + voiceBoxItem.time.ToString(format, ci);
                        
                        // add caller name/phone number and MSN
                        if (caller.MatchedPhoneBookItems != null) callerName = caller.MatchedPhoneBookEntryNamesAndPhoneTypes;
                        else
                        {
                            if (caller.PhoneNumber != String.Empty) callerName = caller.PhoneNumber;
                            else callerName = LocalizeStrings.Get(3); // 3 = Unknown
                        }
                        
                        elem.Label2 = callerName + " " + LocalizeStrings.Get(26) + " " + mSNName; // 26 = to
                                                
                        elem.Path = Convert.ToString(i);
                        
                        elem.IconImageBig = "defaultAudioBig.png";
                        elem.IconImage = "defaultAudio.png";

                        // add contact picture
                        elem.ThumbnailImage = phoneBook.GetCallerImagePath(caller);

                        facadeView.Add(elem);
                    }

                    i++;
                }
            }
        }

        public void UpdateGUIProperties()
        {
            Caller caller = new Caller();
            string lastNewCallerName = String.Empty;
            int newVoiceBoxItemsCount = 0, voiceBoxItemsCount = 0;

            Log.Debug("Updating GUI properties");

            try
            {
                if (voiceBoxItemList != null)
                {
                    voiceBoxItemsCount = voiceBoxItemList.Count;

                    foreach (VoiceBoxItem voiceBoxItem in voiceBoxItemList)
                    {
                        if (voiceBoxItem.type == 3)
                        {
                            caller = phoneBook.FindContactEntries(voiceBoxItem.callerId);

                            if (voiceBoxItem.isNew > 0)
                            {
                                if (lastNewCallerName == String.Empty && caller.MatchedPhoneBookItems != null) lastNewCallerName = caller.MatchedPhoneBookEntryNamesAndPhoneTypes;

                                newVoiceBoxItemsCount++;
                            }
                        }
                    }
                }

                if (newVoiceBoxItemsCount == 0)
                {
                    GUIPropertyManager.SetProperty("#FritzManager.NewMessages", " ");
                    GUIPropertyManager.SetProperty("#FritzManager.Caller", " ");
                    GUIPropertyManager.SetProperty("#FritzManager.NewMessageCount", string.Empty);
                    GUIPropertyManager.SetProperty("#FritzManager.NewMessagesAvail", "false");
                }
                else
                {
                    if (newVoiceBoxItemsCount > 1) GUIPropertyManager.SetProperty("#FritzManager.NewMessages", newVoiceBoxItemsCount + " " + LocalizeStrings.Get(19) + " "  + LocalizeStrings.Get(7)); // 7 = Messages
                    else GUIPropertyManager.SetProperty("#FritzManager.NewMessages", newVoiceBoxItemsCount + " " + LocalizeStrings.Get(19) + " " + LocalizeStrings.Get(27)); // 27 = Message

                    GUIPropertyManager.SetProperty("#FritzManager.Caller", lastNewCallerName);
                    GUIPropertyManager.SetProperty("#FritzManager.NewMessageCount", newVoiceBoxItemsCount.ToString());
                    GUIPropertyManager.SetProperty("#FritzManager.NewMessagesAvail", "true");
                }

                if (voiceBoxItemsCount == 0)
                {
                    GUIPropertyManager.SetProperty("#FritzManager.TotalMessages", " ");
                    GUIPropertyManager.SetProperty("#FritzManager.TotalMessageCount", string.Empty);
                }
                else
                {
                    if (voiceBoxItemsCount > 1) GUIPropertyManager.SetProperty("#FritzManager.TotalMessages", voiceBoxItemsCount + " " + LocalizeStrings.Get(7)); // 7 = Messages
                    else GUIPropertyManager.SetProperty("#FritzManager.TotalMessages", voiceBoxItemsCount + " " + LocalizeStrings.Get(27)); // 27 = Message

                    GUIPropertyManager.SetProperty("#FritzManager.TotalMessageCount", voiceBoxItemsCount.ToString());
                }
            }
            catch (Exception e)
            {
                Log.Error("An error occured during GUI properties update: {0}", e.Message);
            }
        }

        /// <summary>
        /// fill in call list items in facadeView
        /// </summary>
        protected void populateCallListItems()
        {
            if (callItemList != null)
            {
                CultureInfo ci = CultureInfo.InvariantCulture;
                string format = "dd.MM.yy HH:mm";
                facadeView.Clear();
                int i = -1;

                foreach (CallItem item in callItemList)
                {
                    GUIListItem elem = new GUIListItem();
                    Caller caller = phoneBook.FindContactEntries(item.Number); ;

                    i++;

                    // apply call type filter
                    if (Settings.CurrentFilter == CallListFilter.Incoming) if (item.type != 1) continue;
                    if (Settings.CurrentFilter == CallListFilter.Unanswered) if (item.type != 2) continue;
                    if (Settings.CurrentFilter == CallListFilter.Outgoing) if (item.type != 4 && item.type != 3) continue; // since FRITZ!OS 5.50 this type number is 4

                    elem.Label = item.TimeStamp.ToString(format, ci) + " - " + item.Duration.ToString("HH:mm", ci);

                    // add caller name/phone number
                    if (caller.MatchedPhoneBookItems != null) elem.Label2 = caller.MatchedPhoneBookEntryNamesAndPhoneTypes;
                    else
                    {
                        if (caller.PhoneNumber != String.Empty) elem.Label2 = caller.PhoneNumber;
                        else elem.Label2 = LocalizeStrings.Get(3); // 3 = Unknown
                    }

                    elem.DVDLabel = item.MyNumber + item.Extension;

                    elem.Path = Convert.ToString(i);

                    // add contact picture
                    elem.ThumbnailImage = phoneBook.GetCallerImagePath(caller);

                    // add call type icon
                    string prefix = "FritzBox\\";
                    string icon = "defaultAudioBig.png";

                    if (item.type == 1) icon = prefix + "Call_in.png";
                    else if (item.type == 4 || item.type == 3) icon = prefix + "Call_out.png"; // since FRITZ!OS 5.50 this type number is 4
                    else if (item.type == 2) icon = prefix + "Call_unanswered.png";

                    elem.IconImageBig = icon;
                    elem.IconImage = icon;

                    // add call item to list
                    facadeView.Add(elem);
                }
            }
            else Log.Debug("Call item list is not initialized");
        }

        private void showThumbPanel()
        {
            int itemIndex = facadeView.SelectedListItemIndex;

            if (currentView == View.LargeIcons) facadeView.CurrentLayout = GUIFacadeControl.Layout.LargeIcons;
            else if (currentView == View.Icons) facadeView.CurrentLayout = GUIFacadeControl.Layout.SmallIcons;
            else if (currentView == View.List) facadeView.CurrentLayout = GUIFacadeControl.Layout.List;

            if (itemIndex > -1) GUIControl.SelectItemControl(GetID, facadeView.GetID, itemIndex);

            updateButtonStates();
        }

        protected override void OnShowContextMenu()
        {
            string phoneNumber;

            base.OnShowContextMenu();

            switch (Settings.CurrentMode)
            {
                case GUIMode.VoiceBox:
                    int result = showVoiceBoxContextMenu();

                    switch (result)
                    {
                        case 0: // play
                            g_Player.Play(decode(voiceBoxItemList[Convert.ToInt16(facadeView.SelectedListItem.Path)]));
                            break;
                        case 1: // call
                            phoneNumber = facadeView.SelectedListItem.Label2;
                            fritz.Dial(phoneNumber);
                            break;
                    }
                    break;
                case GUIMode.CallList:
                    result = showCallListContextMenu();

                    switch (result)
                    {
                        case 0: // call
                            phoneNumber = facadeView.SelectedListItem.Label2;
                            fritz.Dial(phoneNumber);
                            break;
                    }
                    break;
                case GUIMode.PhoneBook:
                    result = showPhoneBookContextMenu();

                    switch (result)
                    {
                        case 0: // call
                            if (facadeView.SelectedListItem.IsFolder) populatePhoneBookItemNumbers(phoneBook.Items[facadeView.SelectedListItem.Path]);
                            else
                            {
                                phoneNumber = facadeView.SelectedListItem.Label2;
                                fritz.Dial(phoneNumber);
                            }
                            break;
                    }
                    break;
            }
        }

        protected override void OnClicked(int controlId, GUIControl control, MediaPortal.GUI.Library.Action.ActionType actionType)
        {
            base.OnClicked(controlId, control, actionType);

            if (actionType == MediaPortal.GUI.Library.Action.ActionType.ACTION_SHOW_INFO)
            {
                OnShowContextMenu();
                return;
            }

            if (control == facadeView)
            {
                GUIMessage msg = new GUIMessage(GUIMessage.MessageType.GUI_MSG_ITEM_SELECTED, GetID, 0, controlId, 0, 0, null);
                OnMessage(msg);
                int itemIndex = msg.Param1;

                if (actionType == MediaPortal.GUI.Library.Action.ActionType.ACTION_SELECT_ITEM)
                {
                    GUIListItem actual = facadeView.SelectedListItem;

                    switch (Settings.CurrentMode)
                    {
                        case GUIMode.VoiceBox:
                            string tmp = decode(voiceBoxItemList[Convert.ToInt16(actual.Path)]);
                            g_Player.Play(tmp);
                            break;
                        case GUIMode.PhoneBook:
                            if (facadeView.SelectedListItem.IsFolder) populatePhoneBookItemNumbers(phoneBook.Items[facadeView.SelectedListItem.Path]);
                            else
                            {
                                if (facadeView.SelectedListItem.Label != "..") OnShowContextMenu();
                                else
                                {
                                    facadeView.Clear(); // indicates that the phone number list is being left; necessary to avoid that the phone number list is updated only
                                    populatePhoneBookItems();
                                }
                            }
                            break;
                    }
                }
            }

            if (control == btnViewAs)
            {
                bool shouldContinue = false;

                do
                {
                    shouldContinue = false;

                    switch (currentView)
                    {
                        case View.List:
                            currentView = View.Icons;

                            if (facadeView.ThumbnailLayout == null)
                                shouldContinue = true;
                            else
                                facadeView.CurrentLayout = GUIFacadeControl.Layout.SmallIcons;

                            break;

                        case View.Icons:
                            currentView = View.LargeIcons;

                            if (facadeView.ThumbnailLayout == null)
                                shouldContinue = true;
                            else
                                facadeView.CurrentLayout = GUIFacadeControl.Layout.LargeIcons;

                            break;

                        case View.LargeIcons:
                            currentView = View.List;

                            if (facadeView.ListLayout == null) shouldContinue = true;

                            else facadeView.CurrentLayout = GUIFacadeControl.Layout.List;

                            break;
                    }
                }
                while (shouldContinue);

                updateButtonStates();

                GUIControl.FocusControl(GetID, controlId);

                return;
            }

            if (control == btnFilter)
            {
                Settings.CurrentMode = GUIMode.CallList;

                switch (Settings.CurrentFilter)
                {
                    case CallListFilter.All:
                        Settings.CurrentFilter = CallListFilter.Incoming;
                        break;
                    case CallListFilter.Incoming:
                        Settings.CurrentFilter = CallListFilter.Outgoing;
                        break;
                    case CallListFilter.Outgoing:
                        Settings.CurrentFilter = CallListFilter.Unanswered;
                        break;
                    case CallListFilter.Unanswered:
                        Settings.CurrentFilter = CallListFilter.All;
                        break;
                }

                RefreshView(Settings.CurrentMode);

                updateButtonStates();

                GUIControl.FocusControl(GetID, controlId);
            }

            // mode button (voice box messages -> call list -> phone book)
            if (control == btnMode)
            {
                switch (Settings.CurrentMode)
                {
                    case GUIMode.VoiceBox:
                        Settings.CurrentMode = GUIMode.CallList;
                        break;
                    case GUIMode.CallList:
                        Settings.CurrentMode = GUIMode.PhoneBook;
                        break;
                    case GUIMode.PhoneBook:
                        Settings.CurrentMode = GUIMode.VoiceBox;
                        break;
                }

                updateGUI(false);
            }

            // update button
            if (control == btnUpdate) updateGUI(true);
        }

        private int showCallListContextMenu()
        {
            bool callActionEnabled = false;

            if (callItemList[Convert.ToInt16(facadeView.SelectedListItem.Path)].Number != String.Empty) callActionEnabled = true;

            GUIDialogMenu dlgMenu = (GUIDialogMenu)GUIWindowManager.GetWindow((int)GUIWindow.Window.WINDOW_DIALOG_MENU);
            
            if (dlgMenu != null)
            {
                dlgMenu.Reset();
                dlgMenu.SetHeading(LocalizeStrings.Get(4)); // 4 = Caller
                if (fritz.LoggedIn && callActionEnabled) dlgMenu.Add(LocalizeStrings.Get(5)); // 5 = Call
                dlgMenu.DoModal(GetID);

                if (dlgMenu.SelectedLabel == -1) return -1; // nothing was selected

                return dlgMenu.SelectedLabel;
            }

            return -1;
        }

        private int showVoiceBoxContextMenu()
        {
            bool callActionEnabled = false;

            if (voiceBoxItemList[Convert.ToInt16(facadeView.SelectedListItem.Path)].callerId != String.Empty) callActionEnabled = true;
            
            GUIDialogMenu dlgMenu = (GUIDialogMenu)GUIWindowManager.GetWindow((int)GUIWindow.Window.WINDOW_DIALOG_MENU);

            if (dlgMenu != null)
            {
                dlgMenu.Reset();
                dlgMenu.SetHeading(LocalizeStrings.Get(7)); // 7 = Message
                dlgMenu.Add(LocalizeStrings.Get(8)); // 8 = Play message
                //dlgMenu.Add(LocalizeStrings.Get(9)); // 9 = Mark message as heard
                //dlgMenu.Add(LocalizeStrings.Get(10)); // 10 = Delete message
                if (fritz.LoggedIn && callActionEnabled) dlgMenu.Add(LocalizeStrings.Get(5)); // 8 = Call
                dlgMenu.DoModal(GetID);

                if (dlgMenu.SelectedLabel == -1) return -1; // nothing was selected          

                return dlgMenu.SelectedLabel;
            }

            return -1;
        }

        private int showPhoneBookContextMenu()
        {
            GUIDialogMenu dlgMenu = (GUIDialogMenu)GUIWindowManager.GetWindow((int)GUIWindow.Window.WINDOW_DIALOG_MENU);

            if (dlgMenu != null)
            {
                dlgMenu.Reset();
                dlgMenu.SetHeading(LocalizeStrings.Get(6)); // 4 = Contact
                if (fritz.LoggedIn && facadeView.SelectedListItem.Label != "..") dlgMenu.Add(LocalizeStrings.Get(5)); // 5 = Call
                dlgMenu.DoModal(GetID);

                if (dlgMenu.SelectedLabel == -1) return -1; // nothing was selected

                return dlgMenu.SelectedLabel;
            }

            return -1;
        }

        private void updateButtonStates()
        {
            GUIControl.FocusControl(GetID, facadeView.GetID);

            string strLine = string.Empty;
            View view = currentView;

            switch (view)
            {
                case View.List:
                    strLine = LocalizeStrings.Get(11); // 11 = View: List
                    break;
                case View.Icons:
                    strLine = LocalizeStrings.Get(12); // 12 = View: Small icons
                    break;
                case View.LargeIcons:
                    strLine = LocalizeStrings.Get(13); // 13 = View: Large icons
                    break;
            }

            if (btnViewAs != null) btnViewAs.Label = strLine;

            switch (Settings.CurrentFilter)
            {
                case CallListFilter.All:
                    strLine = LocalizeStrings.Get(14); // 14 = All
                    break;
                case CallListFilter.Incoming:
                    strLine = LocalizeStrings.Get(15); // 15 = Incoming
                    break;
                case CallListFilter.Outgoing:
                    strLine = LocalizeStrings.Get(16); // 16 = Outgoing
                    break;
                case CallListFilter.Unanswered:
                    strLine = LocalizeStrings.Get(17); // 17 = Unanswered
                    break;
            }

            if (btnFilter != null)
            {
                btnFilter.Label = strLine;
                btnFilter.IsAscending = true;
            }

            // Messages -> Call list -> Phone book
            switch (Settings.CurrentMode)
            {
                case GUIMode.VoiceBox:
                    if (headerLabel != null) headerLabel.Label = LocalizeStrings.Get(7); // 7 = Messages
                    btnMode.Label = LocalizeStrings.Get(18); // 18 = Call list
                    break;
                case GUIMode.CallList:
                    if (headerLabel != null) headerLabel.Label = LocalizeStrings.Get(18); // 18 = Call list
                    btnMode.Label = LocalizeStrings.Get(20); // 20 = Phone book
                    break;
                case GUIMode.PhoneBook:
                    if (headerLabel != null) headerLabel.Label = LocalizeStrings.Get(20); // // 20 = Phone book
                    btnMode.Label = LocalizeStrings.Get(7); // 7 = Messages
                    break;
            }
        }

        private void showError(string msg)
        {
            GUIDialogOK dlg = (GUIDialogOK)GUIWindowManager.GetWindow((int)GUIWindow.Window.WINDOW_DIALOG_OK);
            dlg.SetHeading(LocalizeStrings.Get(23)); // 23 = Error
            dlg.SetLine(1, msg); // the text must be added to the first line, otherwise scrolling is not enabled
            dlg.SetLine(2, String.Empty);
            dlg.SetLine(3, String.Empty);
            dlg.DoModal(GUIWindowManager.ActiveWindow);
        }

        #endregion FritzManager
    }
}