using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using MediaPortal.GUI.Library;

namespace FritzManager
{
    /// <summary>
    /// Model of one call item record. Read from FRITZ CSV exports
    /// </summary>
    public class CallItem : System.IEquatable<CallItem>
    {
        public DateTime Duration;
        public string Extension; // in German "Nebenstelle"
        public string MyNumber;
        public string Name;
        public string Number;
        public DateTime TimeStamp;
        public int type;
        private static Logger Log = LoggerFactory.getLogger("CallItem");

        public static List<CallItem> loadFromFile(string filename)
        {
            Stream s = new FileStream(filename, FileMode.Open);
            List<CallItem> r = Load(s);
            s.Close();
            return r;
        }

        public static List<CallItem> Load(Stream s)
        {
            List<CallItem> result = new List<CallItem>();

            try
            {
                StreamReader reader = new StreamReader(s, System.Text.Encoding.GetEncoding(1252));
                CultureInfo provider = CultureInfo.InvariantCulture;
                string formatTimeStamp = "dd.MM.yy HH:mm";
                string formatDuration = "H:mm";
                string cutOffPrefix = "49";
                string line;

                if (FritzBox.Settings.FritzBoxFirmwareMainVersion > 5 || (FritzBox.Settings.FritzBoxFirmwareMainVersion == 5 && FritzBox.Settings.FritzBoxFirmwareSubVersion >= 50))
                {
                    for (int i = 0; i < 2; i++) reader.ReadLine(); // skip first two lines on firmware version 5.50 or higher
                }
                else for (int i = 0; i < 3; i++) reader.ReadLine(); // skip first three lines

                while (reader.Peek() >= 0)
                {
                    line = reader.ReadLine();
                    string[] f = line.Split(';');

                    CallItem item = new CallItem();
                    item.type = Convert.ToInt16(f[0]);
                    item.TimeStamp = DateTime.ParseExact(f[1], formatTimeStamp, provider);
                    item.Name = f[2];

                    if (f[3].StartsWith(cutOffPrefix)) item.Number = "0" + f[3].Substring(cutOffPrefix.Length);
                    else item.Number = f[3];

                    item.Extension = f[4];
                    item.MyNumber = f[5];
                    item.Duration = DateTime.ParseExact(f[6], formatDuration, provider);
                    result.Add(item);
                }

                reader.Close();

                s.Close();
            }
            catch (Exception e)
            {
                Log.Debug("Error loading call list items: {0}", e.Message);
            }

            return result;
        }

        public bool Equals(CallItem callItem)
        {
            if (TimeStamp == callItem.TimeStamp) return true;
            else return false;
        }
    }
}