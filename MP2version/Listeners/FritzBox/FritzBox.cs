using System;
using System.IO;
using System.IO.Ports;
using System.Net;
using System.Net.Sockets;
using System.Text;

using MediaPortal.Core;
using MediaPortal.Core.Logging;
using MediaPortal.Core.Messaging;
using MediaPortal.Core.PluginManager;

using CallMonitor;

using MediaPortal.Core.Threading;
using System.Threading;


namespace CallMonitor.Listeners
{
  public class FritzBox : IPlugin, IListener
  {
    #region class StateObject
    // State object for receiving data from remote device.
    public class StateObject
    {
      // Client socket.
      public Socket workSocket = null;
      // Size of receive buffer.
      public const int BufferSize = 256;
      // Receive buffer.
      public byte[] buffer = new byte[BufferSize];
      // Received data string.
      public StringBuilder sb = new StringBuilder();
    }
    #endregion

    #region Private Fields

    public static string address = "fritz.box";
    public static int port = 1012;

    static TimeSpan minConnectWaitTime = new TimeSpan(0, 10, 0);
    static DateTime connectionFailed;

    static Socket _client;

    private ILogger Logger;

    #endregion

    #region Constructors and Destructors

    public FritzBox()
    {
      Logger = ServiceScope.Get<ILogger>();
      Logger.Info("FritzBox: FritzBoxListener: FritzBox()");

      //ReceivedData += new ReceivedDataEventHandler(FritzBox_ReceivedData);
      
      //fritzBoxAddress = "fritz.box";
      //fritzBoxPort = 1012;

      //// To get the calling informations, the port 1012 on the FRITZBox have to be opened.
      ////    You can open the port with you phone by calling: #96*5*
      ////    To close the port you can call: #96*4*
      //// create a new connection to the FritzBox and listen to the TCP port
      //TcpClient tcpClient = new TcpClient(fritzBoxAddress, fritzBoxPort);
      //networkStream = tcpClient.GetStream();
    }

    #endregion

    //#region Public Events and Delegates

    ///// <summary>
    ///// This represents the method that will be raised when data is detected
    ///// on the NetworkStream.
    ///// </summary>
    ///// <param name="sender">The sender of this event.</param>
    ///// <param name="e">EventArgs object containing information about the 
    ///// event.</param>
    //public delegate void ReceivedDataEventHandler(object sender, EventArgs e);

    ///// <summary>
    ///// This event will be raised when incoming data is detected on the 
    ///// NetworkStream (to be sent to the port).
    ///// </summary>
    //public event ReceivedDataEventHandler ReceivedData;

    //#endregion

    //#region Private Functions/Methods

    ///// <summary>
    ///// Helps the serialCommEventThread to listen to the NetworkStream.
    ///// If data is available, it raises a DataDetectedFromRemoteDevice 
    ///// event.
    ///// </summary>
    //private void ReceiveThread()
    //{
    //  while (!stopThread)
    //  {
    //    System.Threading.Thread.Sleep(100);
    //    if (this.networkStream.DataAvailable)
    //      if (ReceivedData != null)
    //        ReceivedData(this, new EventArgs());
    //  }
    //}

    //void FritzBox_ReceivedData(object sender, EventArgs e)
    //{
    //  byte[] myReadBuffer = new byte[1024];
    //  StringBuilder myCompleteMessage = new StringBuilder();
    //  int numberOfBytesRead = 0;

    //  // Incoming message may be larger than the buffer size.
    //  do
    //  {
    //    numberOfBytesRead = networkStream.Read(myReadBuffer, 0, myReadBuffer.Length);

    //    myCompleteMessage.AppendFormat("{0}", Encoding.ASCII.GetString(myReadBuffer, 0, numberOfBytesRead));
    //  }
    //  while (networkStream.DataAvailable);


    //  Logger.Info(myCompleteMessage.ToString());
    //  CallAction callAction = ParseAction(myCompleteMessage.ToString());

    //  QueueMessage msg = new QueueMessage();
    //  msg.MessageData["action"] = callAction;
    //  ServiceScope.Get<IMessageBroker>().GetOrCreate("callmonitor").Send(msg);
    //}

    //bool TestConnection()
    //{
    //  TcpClient TcpClient;

    //  try
    //  {
    //    TcpClient = new TcpClient(fritzBoxAddress, fritzBoxPort);
    //  }
    //  catch (Exception)
    //  {
    //    return false;
    //  }

    //  TcpClient.Close();
    //  return true;
    //}

    //CallAction ParseAction(string dataStream)
    //{
    //  // data-stream can be in following format:
    //  // incoming calls:     DateTime;RING;ConnectionID;CallerID;MSN;??POTS??;
    //  // outgoing calls:     DateTime;CALL;ConnectionID;??Nebenstelle??;MSN;CallerID;??POTS??;
    //  // connection started: DateTime;CONNECT;ConnectionID;??Nebenstelle??;CallerID;
    //  // connection closed:  DateTime;DISCONNECT;ConnectionID;ConnectedTime;

    //  // DateTime format:
    //  // 12.12.06 12:12:12
    //  // dd.MM.yy hh:mm:ss

    //  string[] strList = dataStream.Trim().Split(';');
    //  CallAction callAction = new CallAction();

    //  // time when action happens
    //  callAction.time = DateTime.Parse(strList[0]);

    //  // set the type of the callAction
    //  switch (strList[1])
    //  {
    //    case "RING":
    //      callAction.type = CallAction.CallType.Incoming;
    //      // sets the callerID
    //      callAction.caller.ID = strList[3];
    //      callAction.msn = strList[4];
    //      break;
    //    case "CALL":
    //      callAction.type = CallAction.CallType.Outgoing;
    //      // sets the callerID
    //      callAction.caller.ID = strList[5];
    //      callAction.msn = strList[4];
    //      break;
    //    case "CONNECT":
    //      callAction.type = CallAction.CallType.ConnectionStarted;
    //      // sets the callerID
    //      callAction.caller.ID = strList[4];
    //      break;
    //    case "DISCONNECT":
    //      callAction.type = CallAction.CallType.ConnectionClosed;
    //      break;
    //  }

    //  return callAction;
    //}

    //#endregion







    #region Private methods

    private void ReConnect()
    {
      Logger.Debug("ReConnect");
      connectionFailed = DateTime.Now;

      ServiceScope.Get<IThreadPool>().Add(new DoWorkHandler(Connect));
      //Thread thread = new Thread(new ThreadStart(Connect));
      //thread.Start();
    }

    private void Connect()
    {
      Logger.Debug("Connect");

      // Enforce a minimum wait time between connects.
      DateTime nextconnect = connectionFailed.Add(minConnectWaitTime);
      if (DateTime.Now < nextconnect)
      {
        TimeSpan waittime = nextconnect - DateTime.Now;
        Logger.Debug("Avoiding too much reconnects, sleeping until {0}.", nextconnect.ToString());
        Thread.Sleep(waittime);
      }

      try
      {
        //Establish the remote endpoint for the socket.
        //The name of the 
        //remote device is "host.contoso.com".
        IPHostEntry ipHostInfo = Dns.GetHostEntry(address);
        IPAddress ipAddress = ipHostInfo.AddressList[0];
        IPEndPoint remoteEP = new IPEndPoint(ipAddress, port);

        // Create a TCP/IP socket.
        _client = new Socket(AddressFamily.InterNetwork,
            SocketType.Stream, ProtocolType.Tcp);

        // Connect to the remote endpoint.
        _client.BeginConnect(address, port, new AsyncCallback(ConnectCallback), _client);
      }
      catch (SocketException)
      {
        Logger.Debug("Connect: SocketException");
        Logger.Info("FRITZ!BOX connection failed, trying again in {0} minutes.", minConnectWaitTime.TotalMinutes);
        ReConnect();
      }
      catch (Exception e)
      {
        Logger.Error(e.ToString());
      }
    }

    private void ConnectCallback(IAsyncResult ar)
    {
      Logger.Debug("ConnectCallback");
      try
      {
        // Retrieve the socket from the state object.
        Socket client = (Socket)ar.AsyncState;

        // Complete the connection.
        client.EndConnect(ar);

        Logger.Debug("Socket connected to {0}",
            client.RemoteEndPoint.ToString());

        Receive(client);
      }
      catch (Exception e)
      {
        Logger.Error(e.ToString());
      }
    }


    private void Receive(Socket client)
    {
      Logger.Debug("Receive");
      try
      {
        // Create the state object.
        StateObject state = new StateObject();
        state.workSocket = client;

        // Begin receiving the data from the remote device.
        client.BeginReceive(state.buffer, 0, StateObject.BufferSize, 0,
            new AsyncCallback(ReceiveCallback), state);
      }
      catch (Exception e)
      {
        Logger.Error(e.ToString());
      }
    }

    private void ReceiveCallback(IAsyncResult ar)
    {
      Logger.Debug("ReceiveCallback");
      try
      {
        // Retrieve the state object and the client socket 
        // from the asynchronous state object.
        StateObject state = (StateObject)ar.AsyncState;
        Socket client = state.workSocket;

        // Read data from the remote device.
        int bytesRead = client.EndReceive(ar);

        if (bytesRead > 0)
        {
          // There might be more data, so store the data received so far.
          string data = Encoding.ASCII.GetString(state.buffer, 0, bytesRead);
          //Logger.Debug("ReceiveCallback : received data: {0}", data);

          // data-stream can be in following format:
          // incoming calls:     DateTime;RING;ConnectionID;CallerID;MSN;??POTS??;
          // outgoing calls:     DateTime;CALL;ConnectionID;??Nebenstelle??;MSN;CallerID;??POTS??;
          // connection started: DateTime;CONNECT;ConnectionID;??Nebenstelle??;CallerID;
          // connection closed:  DateTime;DISCONNECT;ConnectionID;ConnectedTime;

          // DateTime format:
          // 12.12.06 12:12:12
          // dd.MM.yy hh:mm:ss

          string[] strList = data.Trim().Split(';');
          CallAction callAction = new CallAction();

          // time when action happens
          callAction.time = DateTime.Parse(strList[0], new System.Globalization.CultureInfo("de-DE", false));

          // set the type of the callAction
          switch (strList[1])
          {
            case "RING":
              callAction.type = CallAction.CallType.Incoming;
              // sets the callerID
              callAction.caller.ID = strList[3];
              callAction.msn = strList[4];
              break;
            case "CALL":
              callAction.type = CallAction.CallType.Outgoing;
              // sets the callerID
              callAction.caller.ID = strList[5];
              callAction.msn = strList[4];
              break;
            case "CONNECT":
              callAction.type = CallAction.CallType.ConnectionStarted;
              // sets the callerID
              callAction.caller.ID = strList[4];
              break;
            case "DISCONNECT":
              callAction.type = CallAction.CallType.ConnectionClosed;
              break;
            default:
              callAction = null;
              break;
          }

          // continue to listen to the fb
          client.BeginReceive(state.buffer, 0, StateObject.BufferSize, 0,
              new AsyncCallback(ReceiveCallback), state);

          QueueMessage msg = new QueueMessage();
          msg.MessageData["action"] = callAction;
          ServiceScope.Get<IMessageBroker>().GetOrCreate("callmonitor").Send(msg);
        }
        else
        {
          Logger.Debug("ReceiveCallback: no bytes to read");
          Logger.Info("FRITZ!BOX connection lost, trying to reconnect.");
          ReConnect();
        }
      }
      catch (ObjectDisposedException)
      {
        Logger.Debug("ReceiveCallback: ObjectDisposedException");
        Logger.Info("FRITZ!BOX connection shut down.");
      }
      catch (SocketException)
      {
        Logger.Debug("ReceiveCallback: SocketException");
        Logger.Info("FRITZ!BOX connection lost, trying to reconnect.");
        ReConnect();
      }
      catch (Exception e)
      {
        Logger.Error(e.ToString());
      }
    }

    #endregion




    #region IPlugin Member

    public void Initialise()
    {
      throw new Exception("The method or operation is not implemented.");
    }

    #endregion

    #region IDisposable Member

    public void Dispose()
    {
      throw new Exception("The method or operation is not implemented.");
    }

    #endregion


    #region IListener Member

    public void Start()
    {
      Logger.Info("FritzBox: FritzBoxListener: Start()");

      Logger.Debug("StartClient");
      connectionFailed = DateTime.MinValue;

      ServiceScope.Get<IThreadPool>().Add(new DoWorkHandler(Connect));
      //Thread thread = new Thread(new ThreadStart(Connect));
      //thread.Start();
    }

    public void Stop()
    {
      Logger.Info("FritzBox: FritzBoxListener: Stop()");

      Logger.Debug("StopClient");
      try
      {
        // Release the socket.
        _client.Shutdown(SocketShutdown.Both);
        _client.Close();
      }
      catch (Exception e)
      {
        Logger.Error(e.ToString());
      }
    }

    public bool IsActive()
    {
      Logger.Info("FritzBox: FritzBoxListener: IsActive()");

      return true;
    }

    #endregion

    #region IPluginItemBuilder Member

    public object BuildItem(IPluginRegisteredItem item)
    {
      throw new Exception("The method or operation is not implemented.");
    }

    #endregion
  }
}