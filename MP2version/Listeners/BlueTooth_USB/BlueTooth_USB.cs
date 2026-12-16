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

using C4F.DevKit.Bluetooth.SerialPortProfile;
using System.Net.Sockets;
using System.Threading;


namespace CallMonitor.Listeners
{
  public class BlueTooth_USB : IPlugin, IListener
  {
    #region variables

    BluetoothSPPManager spp;

    public event phoneMessageHandler message;
    public delegate void phoneMessageHandler(string message);

    public delegate void signalStrengthHandler(string message);
    public delegate void callerIdHandler(string message);
    public delegate void modeHandler(string message);
    public delegate void batteryStatusHandler(string message);
    public delegate void volumeHandler(string message);


    #region Public Events and Delegates

    /// <summary>
    /// This represents the method that will be raised when data is detected
    /// on the port.
    /// </summary>
    /// <param name="sender">The sender of this event.</param>
    /// <param name="e">EventArgs object containing information about the 
    /// event.</param>
    public delegate void DataDetectedOnSerialPortEventHandler(
        object sender, EventArgs e);

    /// <summary>
    /// This represents the method that will be raised when data is detected
    /// on the NetworkStream.
    /// </summary>
    /// <param name="sender">The sender of this event.</param>
    /// <param name="e">EventArgs object containing information about the 
    /// event.</param>
    public delegate void DataDetectedFromRemoteDeviceEventHandler(
        object sender, EventArgs e);

    /// <summary>
    /// This event will be raised when incoming data is detected on the port
    /// (to be sent to the NetworkStream).
    /// </summary>
    public event DataDetectedOnSerialPortEventHandler
        DataDetectedOnSerialPort;

    /// <summary>
    /// This event will be raised when incoming data is detected on the 
    /// NetworkStream (to be sent to the port).
    /// </summary>
    public event DataDetectedFromRemoteDeviceEventHandler
        DataDetectedFromRemoteDevice;

    #endregion

    ILogger Logger;




    List<string> _ports = new List<string>();






    int _selectedPort = -1;
    int _signalStrength = int.MinValue;
    string _PhoneNumber = string.Empty;
    string _name = string.Empty;
    int _volumeLevel = -1;
    int _powerLevel = -1;



    int _mode = -1;


    int maxNotifies = 20;
    int notifyCount = 0;

    bool stopThread = false;


    #endregion

    #region Private Fields
    /// <summary>
    /// Name of the port which will be used for communication.
    /// </summary>
    private string portName;

    /// <summary>
    /// SerialPort object representing the port which will be used for 
    /// communication.
    /// </summary>
    private SerialPort serialPort;

    /// <summary>
    /// NetworkStream which will be used for communication.
    /// </summary>
    private NetworkStream networkStream;

    /// <summary>
    /// Thread which will listen for DataDetectedFromRemoteDevice event.
    /// </summary>
    private Thread serialCommEventThread;




    #region Serial Port Settings

    /// <summary>
    /// Serial baud rate.
    /// </summary>
    private int baudRate = DEFAULT_BAUD_RATE;

    /// <summary>
    /// Standard length of data bits per byte.
    /// </summary>
    private int dataBits = DEFAULT_DATA_BITS;

    /// <summary>
    /// Parity-checking protocol. 
    /// </summary>
    private Parity parity = DEFAULT_PARITY;

    /// <summary>
    /// A byte that replaces invalid bytes in a data stream when a parity
    /// error occurs. 
    /// </summary>
    private byte parityReplace = DEFAULT_PARITY_REPLACE;

    /// <summary>
    /// The standard number of stopbits per byte. 
    /// </summary>
    private StopBits stopBits = DEFAULT_STOP_BITS;

    /// <summary>
    /// The size of the SerialPort input buffer. 
    /// </summary>
    private int readBufferSize = DEFAULT_READBUFFER_SIZE;

    /// <summary>
    /// The number of milliseconds before a time-out occurs when a read
    /// operation does not finish. 
    /// </summary>
    private int readTimeout = DEFAULT_READ_TIMEOUT;

    /// <summary>
    /// The size of the SerialPort output buffer. 
    /// </summary>
    private int writeBufferSize = DEFAULT_WRITEBUFFER_SIZE;

    /// <summary>
    /// The number of milliseconds before a time-out occurs when a write
    /// operation does not finish.
    /// </summary>
    private int writeTimeout = DEFAULT_WRITE_TIMEOUT;

    /// <summary>
    /// The byte encoding for pre- and post-transmission conversion of text.
    /// </summary>
    private Encoding encoding = ASCIIEncoding.ASCII;

    #endregion

    #endregion

    #region Private Constants

    /// <summary>
    /// The maximum length of data bits per byte.
    /// </summary>
    private const int MAX_DATA_BITS = 8;

    /// <summary>
    /// The minimum length of data bits per byte.
    /// </summary>
    private const int MIN_DATA_BITS = 5;

    #endregion

    #region Public Constants

    //Default values.

    /// <summary>
    /// The default value for serial baud rate is 9600 bits per second (bps).
    /// </summary>
    public const int DEFAULT_BAUD_RATE = 0x2580;

    /// <summary>
    /// The default value for standard length of data bits per byte is 8.
    /// </summary>
    public const int DEFAULT_DATA_BITS = 8;

    /// <summary>
    /// The default value for Parity-checking protocol is None.
    /// </summary>
    public const Parity DEFAULT_PARITY = Parity.None;

    /// <summary>
    /// The default value for the byte that replaces invalid bytes in a
    /// data stream when a parity error occurs is 0x3f.
    /// </summary>
    public const byte DEFAULT_PARITY_REPLACE = 0x3f;

    /// <summary>
    /// The default value for the standard number of stopbits per byte is 1.
    /// </summary>
    public const StopBits DEFAULT_STOP_BITS = StopBits.One;

    /// <summary>
    /// The default value for the size of the SerialPort input buffer is 
    /// 4096.
    /// </summary>
    public const int DEFAULT_READBUFFER_SIZE = 0x1000;

    /// <summary>
    /// The default value for the number of milliseconds before a time-out 
    /// occurs when a read operation does not finish is InfiniteTimeout.
    /// </summary>
    public const int DEFAULT_READ_TIMEOUT = -1;

    /// <summary>
    /// The default value for the size of the SerialPort output buffer is
    /// 2048.
    /// </summary>
    public const int DEFAULT_WRITEBUFFER_SIZE = 0x800;

    /// <summary>
    /// The default value for the number of milliseconds before a time-out
    /// occurs when a write operation does not finish is InfiniteTimeout.
    /// </summary>
    public const int DEFAULT_WRITE_TIMEOUT = -1;

    /// <summary>
    /// The value for InfiniteTimeout. 
    /// </summary>
    public const int INFINITE_TIMEOUT = -1;

    #endregion

    #region Public Properties

    /// <summary>
    /// Gets or sets the name of the port.
    /// </summary>
    //[Category(SPPConstants.Category_SerialPortSettings)]
    //[Description(SPPConstants.Desc_PortName)]
    public string PortName
    {
      get { return this.portName; }
      set
      {
        if (this.serialPort != null)
          throw new InvalidOperationException("SPPResources.Error_SP_PortSet");
        else { this.portName = value; }
      }
    }

    /// <summary>
    /// Gets the status of the port (Opened/Closed).
    /// </summary>
    [Browsable(false)]
    public bool IsPortOpen
    {
      get
      {
        if (this.serialPort == null)
          return false;
        else return this.serialPort.IsOpen;
      }
    }

    /// <summary>
    /// Gets or sets the NetworkStream used for communicating with a remote device.
    /// </summary>
    [Browsable(false)]
    public NetworkStream NetworkStream
    {
      get
      { return this.networkStream; }
      set
      {
        this.networkStream = value;
        if (this.networkStream != null)
        {
          this.networkStream.WriteTimeout = this.readTimeout;
          this.networkStream.ReadTimeout = this.writeTimeout;
        }
      }
    }

    #region Serial Port Settings

    /// <summary>
    /// Gets or sets the serial baud rate. The default value is 9600 bits
    /// per second (bps).
    /// </summary>
    [Category("SPPConstants.Category_SerialPortSettings")]
    [Description("SPPConstants.Desc_BaudRate")]
    public int BaudRate
    {
      get
      { return this.baudRate; }
      set
      {
        if (value <= 0)
          throw new ArgumentOutOfRangeException("BaudRate",
              "SPPResources.Error_SP_InvalidBaudRate");

        this.baudRate = value;
        if (this.serialPort != null)
          this.serialPort.BaudRate = value;
      }
    }

    /// <summary>
    /// Gets or sets the standard length of data bits per byte. 
    /// The range of values for this field is from 5 through 8. 
    /// The default value is 8.
    /// </summary>
    [Category("SPPConstants.Category_SerialPortSettings")]
    [Description("SPPConstants.Desc_DataBits")]
    public int DataBits
    {
      get
      { return this.dataBits; }
      set
      {
        if ((value < MIN_DATA_BITS) || (value > MAX_DATA_BITS))
          throw new ArgumentOutOfRangeException("DataBits",
              "SPPResources.Error_SP_DataBitsRange");

        this.dataBits = value;
        if (this.serialPort != null)
          this.serialPort.DataBits = value;
      }
    }

    /// <summary>
    /// Gets or sets the byte encoding for pre- and post-transmission
    /// conversion of text. 
    /// The default is ASCIIEncoding.
    /// </summary>
    [Browsable(false)]
    public Encoding Encoding
    {
      get
      { return this.encoding; }
      set
      {
        if (value == null)
          this.encoding = ASCIIEncoding.ASCII;
        else
        {
          if (((!(value is ASCIIEncoding) &&
              !(value is UTF8Encoding)) &&
              (!(value is UnicodeEncoding) &&
              !(value is UTF32Encoding))) &&
              (((value.CodePage >= 0xc350)
                  && (value.CodePage != 0xd698))
                || (value.GetType().Assembly !=
                      typeof(string).Assembly)))
            throw new ArgumentException(
                "SPPResources.Error_SP_EncodingNotSupported", "Encoding");

          this.encoding = value;
          if (this.serialPort != null)
            this.serialPort.Encoding = value;
        }
      }
    }

    /// <summary>
    /// Gets or sets the Parity-checking protocol. The default value is 
    /// None.
    /// </summary>
    //[Category(SPPConstants.Category_SerialPortSettings)]
    //[Description(SPPConstants.Desc_Parity)]
    public Parity Parity
    {
      get
      { return this.parity; }
      set
      {
        if (!Enum.IsDefined(typeof(Parity), value))
          throw new ArgumentOutOfRangeException("Parity");

        this.parity = value;
        if (this.serialPort != null)
          this.serialPort.Parity = value;
      }
    }

    /// <summary>
    /// Gets or sets the byte that replaces invalid bytes in a data stream 
    /// when a parity error occurs. 
    /// The default value is 0x3f.
    /// </summary>
    //[Category(SPPConstants.Category_SerialPortSettings)]
    //[Description(SPPConstants.Desc_ParityReplace)]
    public byte ParityReplace
    {
      get
      { return this.parityReplace; }
      set
      {
        this.parityReplace = value;
        if (this.serialPort != null)
          this.serialPort.ParityReplace = value;
      }
    }

    /// <summary>
    /// Gets or sets the size of the SerialPort input buffer. The default
    /// value is 4096. If the port is open, ReadBufferSize will not be set.
    /// </summary>
    //[Category(SPPConstants.Category_SerialPortSettings)]
    //[Description(SPPConstants.Desc_ReadBufferSize)]
    public int ReadBufferSize
    {
      get
      { return this.readBufferSize; }
      set
      {
        if (value <= 0)
          throw new ArgumentOutOfRangeException("ReadBufferSize");

        if (this.serialPort != null)
          if (IsPortOpen)
            // If the port is open, ReadBufferSize cannot be set. 
            // So set the portsetting values to the current port settings.
            this.readBufferSize = this.serialPort.ReadBufferSize;
          else
          {  // If the port is closed, ReadBufferSize can be set.
            this.readBufferSize = value;
            this.serialPort.ReadBufferSize = this.readBufferSize;
          }
        else this.readBufferSize = value;
      }
    }

    /// <summary>
    /// Gets or sets the number of milliseconds before a time-out occurs
    /// when a read operation does not finish. 
    /// InfiniteTimeout is the default value.
    /// </summary>
    //[Category(SPPConstants.Category_SerialPortSettings)]
    //[Description(SPPConstants.Desc_ReadTimeout)]
    public int ReadTimeout
    {
      get
      { return this.readTimeout; }
      set
      {
        if ((value < 0) && (value != -1))
          throw new ArgumentOutOfRangeException("ReadTimeout");

        this.readTimeout = value;
        if (this.serialPort != null)
          this.serialPort.ReadTimeout = value;
        if (networkStream != null)
          networkStream.WriteTimeout = this.readTimeout;
      }
    }

    /// <summary>
    /// Gets or sets the standard number of stopbits per byte. The default 
    /// value is 1.
    /// </summary>
    //[Category(SPPConstants.Category_SerialPortSettings)]
    //[Description(SPPConstants.Desc_StopBits)]
    public StopBits StopBits
    {
      get
      { return this.stopBits; }
      set
      {
        if (!Enum.IsDefined(typeof(StopBits), value))
          throw new ArgumentOutOfRangeException("StopBits");

        this.stopBits = value;
        if (this.serialPort != null)
          this.serialPort.StopBits = value;
      }
    }

    /// <summary>
    /// Gets or sets the size of the SerialPort output buffer. The default
    /// value is 2048. If the port is open, WriteBufferSize will not be set.
    /// </summary>
    //[Category(SPPConstants.Category_SerialPortSettings)]
    //[Description(SPPConstants.Desc_WriteBufferSize)]
    public int WriteBufferSize
    {
      get
      { return this.writeBufferSize; }
      set
      {
        if (value <= 0)
          throw new ArgumentOutOfRangeException("WriteBufferSize");

        if (this.serialPort != null)
          if (IsPortOpen)
            // If the port is open, WriteBufferSize cannot be set. 
            // So set the portsetting values to the current port settings.
            this.writeBufferSize = this.serialPort.WriteBufferSize;
          else
          {  // If the port is closed, WriteBufferSize can be set.
            this.writeBufferSize = value;
            this.serialPort.WriteBufferSize = this.writeBufferSize;
          }
        else this.writeBufferSize = value;
      }
    }

    /// <summary>
    /// Gets or sets the number of milliseconds before a time-out occurs
    /// when a write operation does not finish. 
    /// InfiniteTimeout is the default value.
    /// </summary>
    //[Category(SPPConstants.Category_SerialPortSettings)]
    //[Description(SPPConstants.Desc_WriteTimeout)]
    public int WriteTimeout
    {
      get
      { return this.writeTimeout; }
      set
      {
        if ((value <= 0) && (value != -1))
          throw new ArgumentOutOfRangeException("WriteTimeout");

        this.writeTimeout = value;
        if (this.serialPort != null)
          this.serialPort.WriteTimeout = value;
        if (networkStream != null)
          networkStream.ReadTimeout = this.writeTimeout;
      }
    }

    #endregion

    #endregion


    public void Initialize(string id) { }

    public void Dispose()
    {
      //timer1.Enabled = false;
      serialPort.Close();
      message("Closed connection");
      //btnConnect.Enabled = true;
      //cbPorts.Enabled = true;
    }


    public BlueTooth_USB()
    {
      Logger = ServiceScope.Get<ILogger>();
    }

    #region IListener Member

    public void Start()
    {
      spp = new BluetoothSPPManager();
      spp.PortName = "COM 3";

      spp.OpenPort();
      return;

      //GetPorts();

      //event to handle messages recieved from the phone
      //message += new phoneMessageHandler(ParseMessage);

      portName = "COM 3";

      OpenPort();


      //_selectedPort = 2;
      //ServiceScope.Get<IThreadPool>().Add(new DoWorkHandler(connect));
    }

    #endregion








    void OpenPort()
    {
      if (string.IsNullOrEmpty(this.portName) || string.IsNullOrEmpty(this.portName.Trim()))
        throw new InvalidOperationException("portname not set");

      // Set up the port.
      this.serialPort = new SerialPort(this.portName);
      this.serialPort.DataReceived +=
          new SerialDataReceivedEventHandler(serialPort_DataReceived);
      this.serialPort.ErrorReceived +=
          new SerialErrorReceivedEventHandler(serialPort_ErrorReceived);
    }














    void GetPorts()
    {
      //add the list of port names to select from
      _ports.AddRange(SerialPort.GetPortNames());
      Logger.Debug("BlueTooth_USB: found {0} serial ports", _ports.Count);

      foreach (string port in _ports)
      {
        Logger.Debug("BlueTooth_USB: found serial port: {0}", port);
        TestPort(port);
      }
    }


    bool TestPort(string portname)
    {
      try
      {
        Logger.Debug("Bluetooth_USB: Starting TestPort for {0}.", portname);

        serialPort = new SerialPort(portname);
        serialPort.Open();



        Logger.Error("Bluetooth_USB: TestPort for {0} succeeded.", portname);
        return true;
      }
      catch (Exception ex)
      {
        Logger.Error("Bluetooth_USB: TestPort for {0} failed.", portname);
        Logger.Error(ex);
        return false;
      }
      finally
      {
        serialPort.Close();
      }
    }






    void Form1_volume(string message)
    {
      //decode caller id
      string[] sep = { "," };
      string[] volume = message.Remove(0, 6).Split(sep, StringSplitOptions.None);

      //if it is the ringer
      if (volume[0].Trim() == "1")
        _volumeLevel = int.Parse(volume[1]);
    }

    void Form1_battery(string message)
    {
      //decode caller id
      string[] sep = { "," };
      string[] battery = message.Remove(0, 5).Split(sep, StringSplitOptions.None);
      //txtPhoneNumber.Text = caller[0];
      _powerLevel = int.Parse(battery[1]);
    }

    void ParseMode(string message)
    {
      switch (message)
      {
        case "+MODE: 0":
          Logger.Info("Bluetooth_USB: Using mode 0");
          _mode = 0;
          break;
        case "+MODE: 2":
          Logger.Info("Bluetooth_USB: Using mode 2");
          _mode = 2;
          break;
        default:
          Logger.Error("Bluetooth_USB: Unknown Mode");
          _mode = -1;
          break;
      }
    }

    void decode_caller_id(string message)
    {



      //decode caller id
      string[] sep = { "," };
      string[] caller = message.Remove(0, 6).Split(sep, StringSplitOptions.None);
      _PhoneNumber = caller[0].Remove(0, 1);
      if (caller.Length > 4)
        _name = caller[4];


      //CallAction callAction = ParseAction(strLine);
      //Logger.Info(strLine);
      //callAction.WriteToLog();



    }

    void decode_signal_strength(string message)
    {
      //decode_signal_strength
      switch (message)
      {
        case "+MSSI: 0":

          _signalStrength = 0;
          Logger.Error("Bluetooth_USB: No signal found");
          break;
        case "+MSSI: 1":
          _signalStrength = 1;
          break;
        case "+MSSI: 25":
          _signalStrength = 2;
          break;
        case "+MSSI: 56":
          _signalStrength = 3;
          break;
        case "+MSSI: 75":
          _signalStrength = 4;
          break;
        case "+MSSI: 90":
          _signalStrength = 5;
          break;
        default:
          Logger.Error("Bluetooth_USB: Signal strenght not recognized: " + message);
          break;
      }
    }




    private void connect()
    {
      SendData(ATcommand.GetManufacturer);
      SendData(ATcommand.GetModel);


      System.Threading.Thread.Sleep(5000);



      setMode(2);

      //get the signal strength
      SendData("AT+MSSI?");
      System.Threading.Thread.Sleep(1000);

      //get the battery level
      SendData("AT+CBC");
      System.Threading.Thread.Sleep(1000);

      //get the ring volumne level
      SendData("AT+MAVL?");
      System.Threading.Thread.Sleep(1000);

      //set the calling line identification to enabled
      SendData("AT+CLIP=1");
      System.Threading.Thread.Sleep(1000);
    }






    void port_ErrorReceived(object sender, SerialErrorReceivedEventArgs e)
    {
      //error = _currentPort.ReadExisting();
      //this.Invoke(new EventHandler(SetErrorText));
    }







    void port_DataReceived(object sender, SerialDataReceivedEventArgs e)
    {
      //displayString = _currentPort.ReadExisting();
      //this.Invoke(new EventHandler(DisplayReceiveData));
      Logger.Debug("Bluetooth_USB: ATcommand: {0}", serialPort.ReadExisting());

      return;

      string buffer = ReadBuffer();

      switch (buffer)
      {
        case ATcommand.GetManufacturer:
          {
            Logger.Debug("Bluetooth_USB: mobile phone manufacturer: {0}", ReadBuffer());
            Logger.Debug("Bluetooth_USB: mobile phone result: {0}", ReadBuffer());
            break;
          }
        case ATcommand.GetModel:
          {
            Logger.Debug("Bluetooth_USB: mobile phone model: {0}", ReadBuffer());
            Logger.Debug("Bluetooth_USB: mobile phone result: {0}", ReadBuffer());
            break;
          }
        default:
          Logger.Debug("Bluetooth_USB: Unknown ATcommand: {0}", buffer);
          break;
      }




    }





    void ParseMessage(string message)
    {
      if (message.Length < 1) return;
      Logger.Debug("Bluetooth_USB: received DATA: {0}", message);

      //signal strength
      if (message.StartsWith("+MSSI"))
      {
        signalStrengthHandler s = new signalStrengthHandler(decode_signal_strength);
        //this.Invoke(s, new object[] { message });
        return;
      }

      //Caller ID
      if (message.StartsWith("+CLIP"))
      {
        callerIdHandler c = new callerIdHandler(decode_caller_id);
        //this.Invoke(c, new object[] { message });
        return;
      }

      //mode
      if (message.StartsWith("+MODE"))
      {
        modeHandler m = new modeHandler(ParseMode);
        //this.Invoke(m, new object[] { message });
        return;
      }

      //battery status
      if (message.StartsWith("+CBC"))
      {
        batteryStatusHandler b = new batteryStatusHandler(Form1_battery);
        //this.Invoke(b, new object[] { message });
        return;
      }

      //volume level
      if (message.StartsWith("+MAVL"))
      {
        volumeHandler v = new volumeHandler(Form1_volume);
        //this.Invoke(v, new object[] { message });
        //return;
      }
    }







    string ReadBuffer()
    {
      Logger.Debug("ReadBuffer");
      //Logger.Debug(strBuffer);


      ////this does not work, because i am not able to remove the \n at the end
      //string strBuffer = _currentPort.ReadLine();
      //if (cToRem == char.MinValue)
      //  cToRem = strBuffer[strBuffer.Length - 1];
      //strBuffer.Trim(cToRem);
      //Logger.Debug(strBuffer);
      //return strBuffer;


      int buffersize = serialPort.BytesToRead;
      StringBuilder line = new StringBuilder();
      int Bval;
      for (int i = 0; i < buffersize; i++)
      {
        //data is received read the message
        Bval = serialPort.ReadByte();
        switch (Bval)
        {
          case 10: //new line
            return line.ToString();
            break;
          case 13: //carriage return - ignore
            break;
          default: //build string message
            line.Append(char.ConvertFromUtf32(Bval));
            break;
        }
      }
      return line.ToString();


      //Logger.Debug(strBuffer);

      //int buffersize = _currentPort.BytesToRead;
      //StringBuilder line = new StringBuilder();
      //int Bval;
      //for (int i = 0; i < buffersize; i++)
      //{
      //  //data is received read the message
      //  Bval = _currentPort.ReadByte();
      //  Logger.Debug("alter string '{0}' ::: neues byte '{1}' zeichen '{2}'", line.ToString(), Bval, char.ConvertFromUtf32(Bval));
      //  switch (Bval)
      //  {
      //    case 10: //new line
      //      message(line.ToString());
      //      line = new StringBuilder();
      //      break;
      //    case 13: //carriage return - ignore
      //      break;
      //    default: //build string message
      //      line.Append(char.ConvertFromUtf32(Bval));
      //      break;
      //  }
      //}
      ////send string message for processing.
      //message(line.ToString());
    }

    void SendData(string value)
    {
      Logger.Debug("Bluetooth_USB: Data SEND: {0}", value);

      //convert the string data to
      //byte values to send to the phone
      StringBuilder sb = new StringBuilder(value);
      int size = sb.Length;
      byte[] data = new byte[size + 1];
      for (int i = 0; i < sb.Length; i++)
      {
        data[i] = (byte)sb[i];
      }
      data[size] = (byte)Convert.ToChar(13);

      //send the data
      if (serialPort.IsOpen)
        serialPort.Write(data, 0, size + 1);
      else
      {
        //timer1.Enabled = false;
        Logger.Error("Bluetooth port not opend");
        message("Port not opened");
      }
      System.Threading.Thread.Sleep(1000);
    }




    private void timer1_Tick(object sender, EventArgs e)
    {
      //request cellular signal strength
      SendData("AT+MSSI?");
    }

    private void checkSignal()
    {
      //enable the timer which checks
      //the signal strength every two minutes.
      //timer1.Enabled = true;

      //set the mode to 2
      setMode(2);

      //get the signal strength
      SendData("AT+MSSI?");
      System.Threading.Thread.Sleep(1000);

      //get the battery level
      SendData("AT+CBC");
      System.Threading.Thread.Sleep(1000);

      //get the ring volumne level
      SendData("AT+MAVL?");
    }

    private void volumeLevel_Scroll(object sender, EventArgs e)
    {
      setMode(2);
      SendData("AT+MAVL=1," + _volumeLevel.ToString());
    }




    #region Private Functions/Methods

    /// <summary>
    /// Sets up the serial port.
    /// </summary>
    /// <exception cref="InvalidOperationException">PortName is not set.</exception>
    private void SetupSerialPort()
    {
      if (string.IsNullOrEmpty(this.portName) || string.IsNullOrEmpty(this.portName.Trim()))
        throw new InvalidOperationException("portname not set");

      // Set up the port.
      this.serialPort = new SerialPort(this.portName);
      this.serialPort.DataReceived +=
          new SerialDataReceivedEventHandler(serialPort_DataReceived);
      this.serialPort.ErrorReceived +=
          new SerialErrorReceivedEventHandler(serialPort_ErrorReceived);

      // Configure the port.
      ConfigurePort();
    }

    /// <summary>
    /// Configures the serial port settings. 
    /// Note that ReadBufferSize and WriteBufferSize will not be set if the
    /// port is open.
    /// </summary>
    /// <exception cref="ArgumentNullException">PortSettings property has 
    /// not been set.</exception>
    private void ConfigurePort()
    {
      serialPort.BaudRate = this.baudRate;
      serialPort.DataBits = this.dataBits;
      if (this.encoding != null)
        serialPort.Encoding = this.encoding;
      serialPort.Parity = this.parity;
      serialPort.ParityReplace = this.parityReplace;
      serialPort.StopBits = this.stopBits;
      serialPort.ReadTimeout = this.readTimeout;
      if (networkStream != null)
      {
        networkStream.WriteTimeout = this.readTimeout;
        networkStream.ReadTimeout = this.writeTimeout;
      }
      serialPort.WriteTimeout = this.writeTimeout;

      if (IsPortOpen)
      {
        // If the port is open, ReadBufferSize and WriteBufferSize 
        // cannot be set. So set the portsetting values to the 
        // current port settings.
        this.readBufferSize = serialPort.ReadBufferSize;
        this.writeBufferSize = serialPort.WriteBufferSize;
      }
      else
      {
        // If the port is closed, ReadBufferSize and WriteBufferSize
        // can be set.
        serialPort.ReadBufferSize = this.readBufferSize;
        serialPort.WriteBufferSize = this.writeBufferSize;
      }
    }

    /// <summary>
    /// Helps the serialCommEventThread to listen to the NetworkStream.
    /// If data is available, it raises a DataDetectedFromRemoteDevice 
    /// event.
    /// </summary>
    private void ReceiveThread()
    {
      while (this.IsPortOpen)
      {
        Thread.Sleep(100);
        // Raise an event that data is detected on the Network stream.
        if (this.networkStream.DataAvailable)
          if (DataDetectedFromRemoteDevice != null)
            DataDetectedFromRemoteDevice(this, new EventArgs());
      }
    }

    /// <summary>
    /// This is the handler method for the serial port when an error is
    /// received on the port. It raises an ErrorReceived event.
    /// </summary>
    /// <param name="sender">The sender of the event.</param>
    /// <param name="e">Provides data for the serial port's ErrorReceived
    /// event.</param>
    private void serialPort_ErrorReceived(
        object sender, SerialErrorReceivedEventArgs e)
    {
      string errorMessage = string.Empty;
      switch (e.EventType)
      {
        case SerialError.Frame:
          errorMessage = "SPPResources.Error_SP_Frame";
          break;

        case SerialError.Overrun:
          errorMessage = "SPPResources.Error_SP_Overrun";
          break;

        case SerialError.RXOver:
          errorMessage = "SPPResources.Error_SP_RXOver";
          break;

        case SerialError.RXParity:
          errorMessage = "SPPResources.Error_SP_RXParity";
          break;

        case SerialError.TXFull:
          errorMessage = "SPPResources.Error_SP_TXFull";
          break;
      }
      throw new SPPException(
          SerialCommErrorType.SerialPortError, errorMessage);
    }

    /// <summary>
    /// This is the handler method for the serial port when data is received
    /// on the port. It raises a DataDetectedOnSerialPort event.
    /// </summary>
    /// <param name="sender">The sender of the event.</param>
    /// <param name="e">Provides data for the serial port's DataReceived
    /// event.</param>
    private void serialPort_DataReceived(
        object sender, SerialDataReceivedEventArgs e)
    {
      // Since data is detected on the serial port, raise an event.
      if (DataDetectedOnSerialPort != null)
        DataDetectedOnSerialPort(sender, new EventArgs());
    }

    #endregion


    #region Commands


    private void setMode(int val)
    {
      if (_mode == val)
        return;
      switch (val)
      {
        case 0:
          //set the mode to 0
          SendData("AT+MODE=0");
          break;

        case 2:
          //set the mode to 2
          SendData("AT+MODE=2");
          break;
        default:
          Logger.Error("Mode: " + val.ToString() + " not recognized.");
          break;
      }
      System.Threading.Thread.Sleep(1000);
      SendData("AT+MODE?");
    }

    #endregion


    #region IListener Member


    public void Stop()
    {
      throw new Exception("The method or operation is not implemented.");
    }

    public bool IsActive()
    {
      throw new Exception("The method or operation is not implemented.");
    }

    #endregion
  }
}
