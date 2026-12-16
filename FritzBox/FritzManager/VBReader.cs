using System;
using System.Collections.Generic;
using System.IO;

namespace FritzManager
{
    internal class VBReader
    {
        static Logger Log = LoggerFactory.getLogger("VBReader");

        public static List<VoiceBoxItem> loadVoiceBoxDir(string basePath)
        {
            List<VoiceBoxItem> result = new List<VoiceBoxItem>();

            if (!String.IsNullOrEmpty(basePath))
            {
                if (Directory.Exists(basePath))
                {
                    try
                    {
                        for (int i = 0; i < 5; i++)
                        {
                            string meta = String.Format("{0}\\meta{1}", basePath, i);

                            if (File.Exists(meta))                            
                            {
                                Log.Debug("Loading voice box items from {0}", meta);

                                FileStream stream = File.OpenRead(meta);
                                MyBinaryReader r = new MyBinaryReader(stream);

                                int p = 0;

                                while (stream.Position < stream.Length)
                                {
                                    stream.Position = p * 348;
                                    int len = r.ReadInt32();

                                    // check if meta file is encoded in BigEndian format
                                    if (len == 1543569408) // 348 = LittleEndian format, 1543569408 = BigEndian format (FRITZ!Box 7390)
                                    {
                                        r.BigEndianFormat = true;
                                        stream.Position = p * 348; // reset stream read position
                                        len = r.ReadInt32();
                                    }

                                    if (len == 348)
                                    {
                                        VoiceBoxItem item = new VoiceBoxItem();
                                        item.voicebox = i; // which voice box

                                        if (r.BigEndianFormat) // the sequence value is always encoded in LittleEndian format
                                        {
                                            r.BigEndianFormat = false;
                                            item.seq = r.ReadInt32();
                                            r.BigEndianFormat = true;
                                        }
                                        else item.seq = r.ReadInt32();

                                        item.type = r.ReadInt32();
                                        r.ReadInt32();
                                        item.filelen = r.ReadInt32();
                                        item.lenInSec = r.ReadInt32();
                                        item.isNew = r.ReadInt32();
                                        // 24 bytes
                                        stream.Position += 24;
                                        long pos = stream.Position + 18 * 4;
                                        item.callerId = r.ReadCString();
                                        stream.Position = pos;
                                        pos += 32;
                                        item.filename = r.ReadCString();
                                        stream.Position = pos;
                                        pos += 32 * 4;
                                        item.pathname = r.ReadCString();
                                        stream.Position = pos;
                                        pos += 9 * 4;
                                        // read date
                                        int Day = r.ReadByte();
                                        int Month = r.ReadByte();
                                        int Year = r.ReadByte() + 2000;
                                        int Hour = r.ReadByte();
                                        int Minute = r.ReadByte();
                                        int Second = r.ReadByte();
                                        item.time = new DateTime(Year, Month, Day, Hour, Minute, Second);

                                        stream.Position = pos;
                                        pos += 32;
                                        item.mynumber = r.ReadCString();
                                        stream.Position = pos;
                                        result.Add(item);
                                        Log.Debug("Found voice box item {0}", item);
                                    }
                                    else Log.Debug("Bad length inidcator: {0}", len);

                                    p++;
                                }

                                stream.Close();
                            }
                            else break;
                        }
                    }
                    catch (Exception e)
                    {
                        Log.Debug("Voice box items could not be loaded: {0}", e.Message);
                    }
                }
            }
            else Log.Error("Voice box directory could not be opened. Please check the voice box path setting!");

            return result;
        }
    }
}