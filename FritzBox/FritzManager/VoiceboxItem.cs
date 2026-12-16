using System;

namespace FritzManager
{
    /// <summary>
    /// Description of VoiceBoxItem.
    /// </summary>
    public class VoiceBoxItem : System.IEquatable<VoiceBoxItem>
    {
        public string callerId;
        public int filelen;
        public string filename;
        public int isNew;
        public int lenInSec;
        public string mynumber;
        public string pathname;
        public int seq;
        public DateTime time;
        public int type;
        public int voicebox;

        public static int CompareByDate(VoiceBoxItem i1, VoiceBoxItem i2)
        {
            return i2.time.CompareTo(i1.time);
        }

        public override string ToString()
        {
            return String.Format("voice box item: {0} type: {1}, new: {2}, caller: {3}, mynumber {4}, sec: {5}, time: {6}", seq, type, isNew, callerId, mynumber, lenInSec, time);
        }

        public bool Equals(VoiceBoxItem voiceBoxItem)
        {
            if (time == voiceBoxItem.time) return true;
            else return false;
        }
    }
}
