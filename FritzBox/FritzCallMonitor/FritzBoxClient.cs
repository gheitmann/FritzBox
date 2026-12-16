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
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace FritzBox
{
    public static class FritzBoxClient
    {
        #region class StateObject

        public enum LogLevel
        {
            Info,
            Warning,
            Error,
            Debug,
            HeavyDebug,
        }

        /// <summary>
        /// State object for receiving data from remote device
        /// </summary>
        private class StateObject
        {
            /// <summary>
            /// Size of receive buffer
            /// </summary>
            public const int BufferSize = 256;

            /// <summary>
            /// Receive buffer.
            /// </summary>
            public readonly byte[] buffer = new byte[BufferSize];

            /// <summary>
            /// Received data string
            /// </summary>
            public StringBuilder sb = new StringBuilder();

            /// <summary>
            /// Client socket
            /// </summary>
            public Socket workSocket;
        }

        #endregion class StateObject

        #region Delegates

        public delegate void CallEventHandler(CallAction callAction);
        public delegate void LogEventHandler(LogLevel logLevel, string logMessage);
        public delegate void ConnectedEventHandler();
        public delegate void DisconnectedEventHandler();

        #endregion Delegates

        private static readonly TimeSpan minConnectWaitTime = new TimeSpan(0, 0, 30);
        private static Socket _client;
        private static DateTime _connectionFailed;
        private static bool _disconnectIsInProgress;
        private static Thread thread;
        private static ManualResetEvent connectDone = new ManualResetEvent(false); // ensures that the thread doesn't end before the socket is connected (avoids error message "A request to send or receive data was disallowed because the socket is not connected and (when sending on a datagram  socket using a sendto call) no address was supplied")
        private static System.Timers.Timer connectionCheckTimer = new System.Timers.Timer();
        private static IPEndPoint remoteEP;
        #region Properties

        static FritzBoxClient()
        {
            connectionCheckTimer.Interval = 30000;
            connectionCheckTimer.Elapsed += OnConnectionCheckTimerEvent;
        }

        public static string Address { get; set; }
        public static int Port { get; set; }
        public static bool Connected { get; private set; }

        #endregion Properties

        public static event CallEventHandler CallEvent;
        public static event LogEventHandler LogEvent;
        public static event ConnectedEventHandler ConnectedEvent;
        public static event DisconnectedEventHandler DisconnectedEvent;

        #region Public methods

        public static void StartClient()
        {
            if (_client == null)
            {
                // start monitoring Windows power mode changes (Standby & Hibernate)
                SystemEvents.PowerModeChanged += new PowerModeChangedEventHandler(OnPowerModeChanged);

                Log(LogLevel.Debug, "Starting call monitor");

                try
                {
                    _connectionFailed = DateTime.MinValue;
                    thread = new Thread(Connect);
                    thread.Start();
                }
                catch (Exception ex)
                {
                    Log(LogLevel.Debug, "Thread could not be started: {0}", ex.Message);
                }
            }
        }

        public static void StopClient()
        {
            Disconnect();

            // stop monitoring Windows power mode changes (Standby & Hibernate)
            SystemEvents.PowerModeChanged -= new PowerModeChangedEventHandler(OnPowerModeChanged);

            _client = null; // necessary to check if call monitor is already started
        }

        public static bool TestConnection()
        {
            try
            {
                Log(LogLevel.Info, "Testing address ({0}) and port ({1})", Address, Port);

                TcpClient tcpClient;

                try
                {
                    tcpClient = new TcpClient(Address, Port);
                }
                catch (Exception)
                {
                    Log(LogLevel.Error,
                        "Address & port test failed! :(" + Environment.NewLine +
                        "   Did you enter correct connection information?" + Environment.NewLine +
                        "   Are you using the latest FRITZ!Box firmware?" + Environment.NewLine +
                        "   Did you open the port on your FRITZ!Box? If not call #96*5* from your phone");

                    return false;
                }

                tcpClient.Close();

                Log(LogLevel.Info, "Testing address & port succeeded");

                return true;
            }
            catch (Exception ex)
            {
                Log(ex);
                return false;
            }
        }

        #endregion Public methods

        #region Private methods

        private static void ReConnect()
        {
            Disconnect();

            try
            {
                _connectionFailed = DateTime.Now;

                thread = new Thread(Connect);
                thread.Start();
            }
            catch (Exception ex)
            {
                Log(LogLevel.Debug, "Thread could not be started: {0}", ex.Message);
            }
        }

        private static void Connect()
        {
            _disconnectIsInProgress = false;

            if (!Connected)
            {
                // enforce a minimum wait time between connects
                DateTime nextConnect = _connectionFailed.Add(minConnectWaitTime);

                if (DateTime.Now < nextConnect)
                {
                    TimeSpan waitTime = nextConnect - DateTime.Now;
                    Log(LogLevel.Info, "Waiting {0} seconds before reconnecting", waitTime.Seconds);

                    try
                    {
                        Thread.Sleep(waitTime);
                    }
                    catch (ThreadInterruptedException) { } // allow sleep interruption through stop method
                }

                Log(LogLevel.Info, "Connecting");

                // establish the remote endpoint for the socket
                IPHostEntry ipHostInfo = null;

                try
                {
                    ipHostInfo = Dns.GetHostEntry(Address);
                }
                catch
                {
                    Log(LogLevel.Error, "Connecting failed: FRITZ!Box DNS name could not be resolved");
                    ReConnect();
                    return;
                }

                IPAddress ipAddress = ipHostInfo.AddressList[0];
                remoteEP = new IPEndPoint(ipAddress, Port);

                // create a TCP/IP socket
                _client = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

                // connect to the remote endpoint
                if (!_disconnectIsInProgress)
                {
                    _client.BeginConnect(Address, Port, ConnectCallback, _client);
                    connectDone.WaitOne();
                }
            }
        }

        private static void Disconnect()
        {
            if (Connected)
            {
                Log(LogLevel.Debug, "Disconnecting call monitor");

                _disconnectIsInProgress = true;

                connectionCheckTimer.Stop(); // avoids reconnecting through connection check timer

                if (_client != null || thread != null)
                {
                    if (thread != null && thread.ThreadState == ThreadState.WaitSleepJoin) thread.Interrupt();

                    try
                    {
                        // release the socket
                        _client.Shutdown(SocketShutdown.Both);
                        _client.Close();
                    }
                    catch (Exception ex)
                    {
                        Log(LogLevel.Error, "Error on disconnecting call monitor: {0}", ex.Message);
                    }
                }

                Log(LogLevel.Info, "Call monitor is disconnected");

                Connected = false;
                connectDone.Reset();

                // raise event
                if (DisconnectedEvent != null) DisconnectedEvent(); // the Configuration tool doesn't use this event
            }
        }

        private static void ConnectCallback(IAsyncResult ar)
        {
            try
            {
                // retrieve the socket from the state object
                Socket client = (Socket)ar.AsyncState;

                // complete the connection
                client.EndConnect(ar);

                // signal that the connection has been made
                connectDone.Set();

                Log(LogLevel.Info, "Call monitor is connected with {0}", client.RemoteEndPoint.ToString());

                Receive(client);

                Connected = true;

                // raise event
                ConnectedEvent();

                // start connection monitoring. Since the socket does not detect connection interruptions it's necessary to monitor it by another thread
                connectionCheckTimer.Start();
            }
            catch (SocketException)
            {
                Log(LogLevel.Error, "Connecting failed: Socket Exception");
                ReConnect();
            }
            catch (Exception ex)
            {
                Log(LogLevel.Debug, "Connecting failed: {0}", ex.Message);
            }
        }

        private static void Receive(Socket client)
        {
            try
            {
                // create the state object
                StateObject state = new StateObject();
                state.workSocket = client;

                // begin receiving the data from the remote device
                client.BeginReceive(state.buffer, 0, StateObject.BufferSize, 0, new AsyncCallback(ReceiveCallback), state);
            }
            catch (SocketException ex)
            {
                Log(LogLevel.HeavyDebug, "{0}", ex.NativeErrorCode);
                Log(LogLevel.HeavyDebug, "{0}", ex.SocketErrorCode);
                Log(LogLevel.HeavyDebug, "{0}", ex.Data);
                Log(LogLevel.HeavyDebug, "{0}", ex.ErrorCode);
                Log(LogLevel.HeavyDebug, "{0}", ex.InnerException);
                Log(LogLevel.HeavyDebug, ex.Message);
                Log(LogLevel.HeavyDebug, ex.Source);
                Log(LogLevel.HeavyDebug, ex.StackTrace);
                Log(LogLevel.Error, "Receiving failed: Socket Exception");

                ReConnect();
            }
            catch (Exception ex)
            {
                Log(LogLevel.Debug, "Receiving failed: {0}", ex.Message);
                ReConnect();
            }
        }

        private static void ReceiveCallback(IAsyncResult ar)
        {
            try
            {
                // retrieve the state object and the client socket from the asynchronous state object
                StateObject state = (StateObject)ar.AsyncState;
                Socket client = state.workSocket;

                // read data from the remote device
                int bytesRead = 0;

                if (!_disconnectIsInProgress) bytesRead = client.EndReceive(ar);
                else return;

                if (bytesRead > 0)
                {
                    // there might be more data, so store the data received so far
                    string data = Encoding.ASCII.GetString(state.buffer, 0, bytesRead);

                    // continue to listen to the FRITZ!Box
                    client.BeginReceive(state.buffer, 0, StateObject.BufferSize, 0, new AsyncCallback(ReceiveCallback), state);

                    Log(LogLevel.HeavyDebug, "ReceiveCallback: Received data: {0}", data);

                    // read data (splitted by lines) to string array
                    string newLine = Environment.NewLine;
                    char[] newLineChar = newLine.ToCharArray();

                    string[] strList = data.Split(newLineChar);

                    string[] propertiesList;
                    CallAction callAction;

                    // read call action properties (splitted by ;) to string array
                    foreach (string line in strList)
                    {
                        if (line.Contains(";"))
                        {
                            propertiesList = line.Trim().Split(';');

                            callAction = new CallAction();
                            callAction.Time = DateTime.Parse(propertiesList[0], new CultureInfo("de-DE", false)); // time when action happens

                            switch (propertiesList[1])
                            {
                                case "RING":
                                    callAction.Type = CallAction.CallType.Incoming;
                                    callAction.ConnectionID = propertiesList[2];
                                    callAction.Caller.PhoneNumber = propertiesList[3];
                                    callAction.MSN = propertiesList[4];
                                    break;
                                case "CALL":
                                    callAction.Type = CallAction.CallType.Outgoing;
                                    callAction.ConnectionID = propertiesList[2];
                                    callAction.Caller.PhoneNumber = propertiesList[5];
                                    callAction.MSN = propertiesList[4];
                                    callAction.Extension = propertiesList[3]; // Nebenstelle
                                    break;
                                case "CONNECT":
                                    callAction.Type = CallAction.CallType.ConnectionStarted;
                                    callAction.ConnectionID = propertiesList[2];
                                    callAction.Caller.PhoneNumber = propertiesList[4];
                                    callAction.Extension = propertiesList[3]; // Nebenstelle
                                    break;
                                case "DISCONNECT":
                                    callAction.Type = CallAction.CallType.ConnectionClosed;
                                    callAction.ConnectionID = propertiesList[2];
                                    break;
                                default:
                                    callAction = null;
                                    break;
                            }

                            if (CallEvent != null && callAction != null) CallEvent(callAction);
                        }
                    }
                }
                else
                {
                    Log(LogLevel.Error, "Receiving callback failed: No bytes to read");
                    ReConnect();
                }
            }
            catch (ObjectDisposedException)
            {
                Log(LogLevel.Error, "Receiving callback failed: Object Disposed Exeption");
                ReConnect();
            }
            catch (SocketException)
            {
                Log(LogLevel.Error, "Receiving callback failed: Socket Exception");
                ReConnect();
            }
            catch (Exception ex)
            {
                Log(LogLevel.Debug, "Receiving failed: {0}", ex.Message);
                ReConnect();
            }
        }

        private static void Log(LogLevel logLevel, string format, params object[] arg)
        {
            if (LogEvent != null) LogEvent(logLevel, String.Format(format, arg));
        }

        private static void Log(Exception ex)
        {
            if (LogEvent != null) LogEvent(LogLevel.Error, ex.ToString());
        }

        private static void OnConnectionCheckTimerEvent(object source, System.Timers.ElapsedEventArgs e)
        {
            Socket socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

            try
            {
                connectionCheckTimer.Stop(); // avoid that the connection check is run multiple

                // check connection
                Log(LogLevel.Debug, "Checking connection");
                socket.Connect(remoteEP);
                Log(LogLevel.Debug, "Connection is OK");

                connectionCheckTimer.Start();
            }
            catch
            {
                Log(LogLevel.Debug, "Connection has been lost");
                ReConnect();
            }
        }

        private static void OnPowerModeChanged(object sender, Microsoft.Win32.PowerModeChangedEventArgs e)
        {
            switch (e.Mode)
            {
                case PowerModes.Suspend:
                    Log(LogLevel.Debug, "Windows is suspending to standby/hibernate");
                    Disconnect();
                    break;

                case PowerModes.Resume:
                    Log(LogLevel.Debug, "Windows has been resumed from standby/hibernate");
                    Connect();
                    break;
            }
        }

        #endregion Private methods
    }
}