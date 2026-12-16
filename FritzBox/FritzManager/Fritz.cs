using System;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using System.Xml.Linq;

namespace FritzManager
{
    /// <summary>
    /// class for communication with FRITZ!Box
    /// </summary>
    public class Fritz
    {
        #region Delegates

        public delegate void LoggedInEventHandler();
        public delegate void LoggedOffEventHandler();

        #endregion Delegates

        private string hostname;
        private string baseurl;
        private string baseurl2;
        private bool loggedIn;
        private string passwd;
        private string cacheDir;
        private string cacheFileName;
        private string sid;
        private string dialport;
        private System.Object cacheSync = new System.Object();
        private static Logger Log = LoggerFactory.getLogger("Fritz");

        public Fritz(string passwd, string cacheDir, string host, string dialport)
        {
            this.hostname = host;
            this.baseurl = "http://" + host + "/cgi-bin/webcm";
            this.baseurl2 = "http://" + host;
            this.passwd = passwd;
            this.cacheDir = cacheDir;
            this.cacheFileName = cacheDir + "\\FritzBox-CallList.csv";
            this.dialport = dialport;
            
            // start monitoring connection state changes
            FritzBox.FritzBoxClient.ConnectedEvent += new FritzBox.FritzBoxClient.ConnectedEventHandler(OnConnectedEvent);
            FritzBox.FritzBoxClient.DisconnectedEvent += new FritzBox.FritzBoxClient.DisconnectedEventHandler(OnDisconnectedEvent);
        }

        public static event LoggedInEventHandler LoggedInEvent;
        public static event LoggedOffEventHandler LoggedOffEvent;

        public bool LoggedIn
        {
            get
            {
                return loggedIn;
            }
        }

        public void Login()
        {
            if (!loggedIn && FritzBox.FritzBoxClient.Connected)
            {
                try
                {
                    string challenge = getChallenge();

                    if (challenge != null)
                    {
                        string md5in = challenge + "-" + passwd;
                        MD5 md5 = new MD5CryptoServiceProvider();
                        byte[] hash = md5.ComputeHash(Encoding.GetEncoding("UTF-16LE").GetBytes(md5in));
                        string response = challenge + "-" + BitConverter.ToString(hash).Replace("-", String.Empty).ToLower();

                        if (FritzBox.Settings.FritzBoxFirmwareMainVersion > 5 || (FritzBox.Settings.FritzBoxFirmwareMainVersion == 5 && FritzBox.Settings.FritzBoxFirmwareSubVersion >= 50))
                        {
                            // new login procedure since FRITZ!OS 5.50
                            XDocument doc = XDocument.Load(baseurl2 + "/login_sid.lua?username=&response=" + response);
                            sid = getXMLValue(doc, "SID");
                        }
                        else
                        {
                            // login procedure before FRITZ!OS 5.50
                            sid = PostRequest(baseurl, "login:command/response=" + response + "&getpage=../html/de/menus/menu2.html");

                            if (sid != String.Empty)
                            {
                                Regex exp = new Regex("name=\"sid\" value=\"([0-9a-z]*)\"", RegexOptions.Multiline);
                                MatchCollection matchList = exp.Matches(sid);
                                sid = matchList[0].Groups[1].Value;
                            }
                        }
                    }
                }
                catch { }

                if (sid != null && sid != "0000000000000000")
                {
                    loggedIn = true;
                    Log.Info("Successfully logged in to FRITZ!Box");
                    LoggedInEvent(); // raise event
                }
                else Log.Error("Login to FRITZ!Box failed");
            }
        }

        public void LogOff()
        {
            loggedIn = false;
            if (LoggedOffEvent != null) LoggedOffEvent(); // the Configuration tool doesn't use this event
        }

        public void KeepAlive()
        {
            if (!loggedIn) Login();

            if (loggedIn)
            {
                string refreshUrl = baseurl + "?sid=" + sid + "&getpage=../html/de/menus/menu2.html";
                WebClient client = new WebClient();

                try
                {
                    Log.Debug("Keep alive heartbeat has been sent");
                    client.DownloadData(refreshUrl);
                }
                catch (WebException)
                {
                    Log.Debug("Keep alive heartbeat could not be sent");

                    Log.Debug("Trying to re-login");
                    loggedIn = false;
                    Login();
                }
            }
        }

        public byte[] LoadCallListData(bool forceReload)
        {
            byte[] result = { 0 };

            if (loggedIn && forceReload)
            {
                // direct download from FRITZ!Box
                Log.Debug("Loading call list items directly from FRITZ!Box");

                result = loadCallListDataFromFritzBox();
            }
            else
            {
                // download from local cache
                Log.Debug("Loading call list items from local cache");

                result = loadCachedCallListData();
            }

            return result;
        }

        public string LoadPhoneBookFromFritzBox()
        {
            string returnData;

            try
            {
                string postdata =
                    "-----------------------------88612920297\r\n" +
                    "Content-Disposition: form-data; name=\"sid\"\r\n" +
                    "\r\n" +
                    sid + "\r\n" +
                    "-----------------------------88612920297\r\n" +
                    "Content-Disposition: form-data; name=\"PhonebookId\"\r\n" +
                    "\r\n" +
                    "0\r\n" +
                    "-----------------------------88612920297\r\n" +
                    "Content-Disposition: form-data; name=\"PhonebookExportName\"\r\n" +
                    "\r\n" +
                    "Telefonbuch\r\n" +
                    "-----------------------------88612920297\r\n" +
                    "Content-Disposition: form-data; name=\"PhonebookExport\"\r\n" +
                    "\r\n" +
                    "\r\n" +
                    "-----------------------------88612920297--\r\n" +
                    "\r\n";

                returnData = PostRequest("http://" + hostname + "/cgi-bin/firmwarecfg", postdata, "multipart/form-data; boundary=---------------------------88612920297", "UTF-8");

                if (!returnData.StartsWith("<!DOCTYPE html")) return returnData;
            }
            catch {}

            Log.Debug("Error on loading phone book from FRITZ!Box");
            return null;
        }

        /// <summary>
        /// dial a number on FRITZ!Box
        /// </summary>
        /// <param name="number">number to dial</param>
        public void Dial(string number)
        {
            if (loggedIn)
            {
                string postdata = String.Format("getpage=../html/de/menus/menu2.html&var:lang=de&sid={0}&telcfg:settings/UseClickToDial=1&telcfg:command/Dial={1}&telcfg:settings/DialPort={2}", this.sid, number, dialport);
                PostRequest(baseurl, postdata);
            }
        }

        /// <summary>
        /// load internally (really remote) and put result to cache
        /// </summary>
        /// <returns></returns>
        private byte[] loadCallListDataFromFritzBox()
        {
            byte[] result = { 0 };

            if (loggedIn)
            {
                WebClient client = new WebClient();

                // update call list (CSV file) of FRITZ!Box since it is not immediatelly updated
                try
                {
                    client.Headers.Add("Cache-Control", "max-age=0");
                    client.DownloadData(baseurl + "?sid=" + sid + "&getpage=..%2Fhtml%2Fde%2Fmenus%2Fmenu2.html&errorpage=..%2Fhtml%2Fde%2Fmenus%2Fmenu2.html&var%3Apagename=foncalls&var%3Aerrorpagename=foncalls&var%3Amenu=fon&var%3Apagemaster=&time%3Asettings%2Ftime=1352638087%2C-60&var%3AshowDialing=&var%3Atype=0&var%3AvonFoncalls=&var%3AcurrFonbookID=&var%3APhonebookEntryNew=&var%3APhonebookEntryXCount=&var%3APhonebookEntryNumber=&telcfg%3Asettings%2FUseJournal=1&pagemaster=foncalls&number=&numbername=&var%3AWaehlhilfeVon=");
                }
                catch
                {
                    Log.Debug("Could not update call list data of FRITZ!Box");
                }

                // download CSV file
                try
                {
                    if (FritzBox.Settings.FritzBoxFirmwareMainVersion > 5 || (FritzBox.Settings.FritzBoxFirmwareMainVersion == 5 && FritzBox.Settings.FritzBoxFirmwareSubVersion >= 50))
                    {
                        // new procedure since FRITZ!OS 5.50
                        result = client.DownloadData(baseurl2 + "/fon_num/foncalls_list.lua?sid=" + sid + "&csv=");
                    }
                    else
                    {
                        // old procedure before FRITZ!OS 5.50
                        result = client.DownloadData(baseurl + "?sid=" + sid + "&getpage=../html/de/FRITZ%21Box_Anrufliste.csv");
                    }
                }
                catch {}

                if (result.Length > 0)
                {
                    try
                    {
                        lock (cacheSync)
                        {
                            // put data to file
                            File.WriteAllBytes(cacheFileName, result);
                        }
                    }
                    catch
                    {
                        Log.Debug("Could not save call list data from FRITZ!Box");
                    }
                }
                else Log.Debug("Could not load call list data from FRITZ!Box");
            }

            return result;
        }

        private byte[] loadCachedCallListData()
        {
            byte[] result = { 0 };

            lock (cacheSync)
            {
                try
                {
                    if (File.Exists(cacheFileName)) result = File.ReadAllBytes(cacheFileName);
                }
                catch
                {
                    Log.Debug("Locally cached call list data could not be loaded");
                }
            }

            return result;
        }

        private string getChallenge()
        {
            string challenge = null;

            try
            {
                XDocument doc = XDocument.Load(baseurl2 + "/login_sid.lua");
                return getXMLValue(doc, "Challenge");
            }
            catch {}

            if (challenge == null) Log.Debug("Could not get challenge");

            return challenge;
        }

        protected string PostRequest(string url, string postdata)
        {
            return PostRequest(url, postdata, "application/x-www-form-urlencoded", "UTF-8");
        }

        protected string PostRequest(string url, string postdata, string contentType, string enc)
        {
            HttpWebRequest req1 = (HttpWebRequest)WebRequest.Create(url);
            req1.Method = "POST";
            req1.ContentType = contentType;
            byte[] buf = Encoding.ASCII.GetBytes(postdata);
            req1.ContentLength = buf.Length;
            req1.ProtocolVersion = HttpVersion.Version10;
            req1.KeepAlive = false;
            req1.Accept = "*/*";
            try
            {
                Stream stream = req1.GetRequestStream();
                stream.Write(buf, 0, buf.Length);
                stream.Close();
                HttpWebResponse res1 = (HttpWebResponse)req1.GetResponse();
                stream = res1.GetResponseStream();
                StreamReader reader = new StreamReader(stream, System.Text.Encoding.GetEncoding(enc));
                string result = reader.ReadToEnd();
                reader.Close();
                stream.Close();
                res1.Close();
                return result;
            }
            catch (Exception e)
            {
                Log.Debug("Could not post request: {0}", e.Message);
                return String.Empty;
            }
        }

        private string getXMLValue(XDocument doc, string name)
        {
            XElement info = doc.FirstNode as XElement;
            return info.Element(name).Value;
        }

        private string getXMLValue(XDocument doc, string name, XNamespace nameSpace)
        {
            XElement info = doc.FirstNode as XElement;
            return info.Element(nameSpace + name).Value;
        }

        private void getFritzBoxInfo()
        {
            try
            {
                XDocument doc = XDocument.Load(baseurl2 + "/jason_boxinfo.xml");

                // get FRITZ!Box firmware version
                string fritzBoxFirmwareVersion = getXMLValue(doc, "Version", "http://jason.avm.de/updatecheck/");
                string[] fritzBoxFirmwareVersionArray = fritzBoxFirmwareVersion.Split(new char[] { '.' });

                FritzBox.Settings.FritzBoxFirmwareMainVersion = Convert.ToInt32(fritzBoxFirmwareVersionArray[1]);
                FritzBox.Settings.FritzBoxFirmwareSubVersion = Convert.ToInt32(fritzBoxFirmwareVersionArray[2]);

                // get FRITZ!Box name
                FritzBox.Settings.FritzBoxName = getXMLValue(doc, "Name", "http://jason.avm.de/updatecheck/");

                Log.Debug("FRITZ!Box firmware version is " + string.Format("{0:00}", FritzBox.Settings.FritzBoxFirmwareMainVersion) + "." + string.Format("{0:00}", FritzBox.Settings.FritzBoxFirmwareSubVersion) + " on " + FritzBox.Settings.FritzBoxName);
            }
            catch
            {
                Log.Debug("Could not query FRITZ!Box firmware version");
            }
        }

        private void OnConnectedEvent()
        {
            getFritzBoxInfo();
            Login();
        }

        private void OnDisconnectedEvent()
        {
            LogOff();
        }
    }
}
