using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;

namespace FritzManager
{
    public class InternalPhoneBook
    {
        static Logger Log = LoggerFactory.getLogger("InternalPhoneBook");
        public List<PhoneBookItem> items = new List<PhoneBookItem>();

        public static Dictionary<string, PhoneBookItem> loadPhoneBook(string fileName)
        {
            Dictionary<string, PhoneBookItem> result = new Dictionary<string, PhoneBookItem>();

            if (File.Exists(fileName))
            {
                Log.Debug("Loading phone book from {0}", fileName);

                XmlSerializer xmlSerializer = new XmlSerializer(typeof(InternalPhoneBook));
                TextReader textReader = new StreamReader(fileName);
                InternalPhoneBook internalPhoneBook = (InternalPhoneBook)xmlSerializer.Deserialize(textReader);
                textReader.Close();

                foreach (PhoneBookItem phoneBookItem in internalPhoneBook.items)
                {
                    result[phoneBookItem.UniqueID] = phoneBookItem;
                }
            }
            else Log.Debug("Could not load phone book. File {0} cannot be found", fileName);

            return result;
        }
    }

    /// <summary>
    /// Description of PhoneBookItem.
    /// </summary>
    public class PhoneBookItem : IComparable
    {
        public bool ShowCallNotification;
        public string Name, UniqueID, ImageURL, RingTonePath;
        public PhoneNumber[] PhoneNumbers;

        public PhoneBookItem()
        {
            ShowCallNotification = true;
        }

        public PhoneBookItem(string _name, PhoneNumber[] _phoneNumbers)
        {
            Name = _name;
            PhoneNumbers = _phoneNumbers;
            ShowCallNotification = true;
        }

        public PhoneBookItem(string _name)
        {
            Name = _name;
            ShowCallNotification = true;
        }

        public int CompareTo(object obj)
        {
            if (obj is PhoneBookItem)
            {
                PhoneBookItem phoneBookItem = (PhoneBookItem)obj;

                return Name.CompareTo(phoneBookItem.Name);
            }
            else throw new ArgumentException("Object type is not PhoneBookItem");
        }
    }
}