using System;
using System.IO;

namespace FritzManager
{
    /// <summary>
    /// Description of MyBinaryReader.
    /// </summary>
    public class MyBinaryReader : BinaryReader
    {
        public MyBinaryReader(Stream s) : base(s)
        {
        }

        public bool BigEndianFormat;

        public string ReadCString()
        {
            string res = String.Empty;

            while (true)
            {
                char ch = this.ReadChar();
                if (ch == '\0') break;
                res += ch;
            }

            return res;
        }

        public override int ReadInt32()
        {
            if (!BigEndianFormat) return base.ReadInt32();
            else
            {
                byte[] bytes = base.ReadBytes(4);

                return (int)(((bytes[3] | (bytes[2] << 8)) | (bytes[1] << 0x10)) | (bytes[0] << 0x18));
            }
        }
    }
}
