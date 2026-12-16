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
using System.IO;
using System.Text;
using MediaPortal.Configuration;
using MediaPortal.GUI.Library;
using FritzManager;
using System.Xml.Serialization;
using MediaPortal.Util;
using System.Linq;

namespace FritzBox
{
    public class PhoneBook
    {
        #region variables

        private static Logger Log = LoggerFactory.getLogger("PhoneBook");
        private Dictionary<string, PhoneBookItem> phoneBook;
        private Object sync = new Object();
        private volatile bool phoneBookSaveIsRequired;
        private static Fritz fritz;
        private string contactImagesPathRemote;

        #endregion variables

        #region constructors

        public PhoneBook(Fritz _fritz)
        {
            fritz = _fritz;
        }

        public PhoneBook()
        {
        }

        #endregion constructors

        #region public properties

        public int Count
        {
            get
            {
                if (phoneBook != null) return phoneBook.Count;
                else return 0;
            }
        }

        public Dictionary<string, PhoneBookItem> Items
        {
            get { return phoneBook; }
        }
                
        #endregion public properties

        #region public methods

        public Caller FindContactEntries(Caller caller)
        {
            if (caller.PhoneNumber != String.Empty && phoneBook.Count > 0)
            {
                int i = 0;

                foreach (PhoneBookItem phoneBookItem in phoneBook.Values)
                {
                    foreach (PhoneNumber phoneNumber in phoneBookItem.PhoneNumbers)
                    {
                        if (normalizePhoneNumber(phoneNumber.Value) == normalizePhoneNumber(caller.PhoneNumber))
                        {
                            caller.MatchedPhoneBookItems = new PhoneBookItem[phoneBook.Count];
                            caller.MatchedPhoneBookItems[i] = phoneBookItem;

                            caller.PhoneTypes = new String[phoneBook.Count];
                            caller.PhoneTypes[i] = phoneNumber.type;

                            if (caller.MatchedPhoneBookEntryNames != null) caller.MatchedPhoneBookEntryNames += " " + LocalizeStrings.Get(32) + " "; // 32 = or
                            caller.MatchedPhoneBookEntryNames += phoneBookItem.Name;

                            if (caller.MatchedPhoneBookEntryPhoneTypes != null) caller.MatchedPhoneBookEntryPhoneTypes += " " + LocalizeStrings.Get(32) + " "; // 32 = or
                            caller.MatchedPhoneBookEntryPhoneTypes += GetPhoneNumberTypeLabel(phoneNumber.type);

                            if (caller.MatchedPhoneBookEntryNamesAndPhoneTypes != null) caller.MatchedPhoneBookEntryNamesAndPhoneTypes += " " + LocalizeStrings.Get(32) + " "; // 32 = or
                            caller.MatchedPhoneBookEntryNamesAndPhoneTypes += phoneBookItem.Name + " (" + GetPhoneNumberTypeLabel(phoneNumber.type).ToLower() + ")";

                            i++;
                        }
                    }
                }
            }

            return caller;
        }

        public Caller FindContactEntries(string _phoneNumber)
        {
            return FindContactEntries(new Caller(_phoneNumber));
        }

        public void LoadPhoneBookFromXMLFile()
        {
            lock (sync)
            {
                try
                {
                    phoneBook = InternalPhoneBook.loadPhoneBook(Settings.PhoneBookFilePath);
                }
                catch (Exception e)
                {
                    Log.Error("An error occured during phone book load: {0}", e.Message);
                }
            }

            if (phoneBook.Count != 0) Log.Info("Loaded " + phoneBook.Count + " contacts");
        }

        public bool SynchronizePhoneBook()
        {
            bool phoneBookChanges = false; // indicates if GUI phone book update is required
            bool phoneBookSortIsRequired = false;

            if (fritz != null && fritz.LoggedIn)
            {
                Log.Debug("Synchronizing phone book with FRITZ!Box");

                try
                {
                    // load FRITZ!Box phone book
                    FritzPhoneBooks fritzPhoneBooks = new FritzPhoneBooks();

                    string fritzPhoneBooksSerialized = fritz.LoadPhoneBookFromFritzBox();

                    if (fritzPhoneBooksSerialized != null)
                    {
                        XmlSerializer xmlSerializer = new XmlSerializer(typeof(FritzPhoneBooks));
                        fritzPhoneBooks = (FritzPhoneBooks)xmlSerializer.Deserialize(new StringReader(fritzPhoneBooksSerialized));
                        FritzManager.PhoneBook fritzPhoneBook = fritzPhoneBooks.Items[0]; // always choose first phone book
                        PhoneBookItem newPhoneBookItem;
                        bool updateRequired, contactFound;
                        string name, uniqueID = null, imageURL, lastContactName = String.Empty;

                        // check if FRITZ!Box phone book has unique ID field. Older FRITZ!Box models e. g. 7170 and 7320 doesn't have an unique ID field in it's address book
                        if (fritzPhoneBook.contact[0].uniqueid == null) Log.Debug("FRITZ!Box phone book doesn't have an unique ID field. Synchronizing contacts in compatibility mode. Multiple contacts with the same name won't be synchronized!");

                        lock (sync)
                        {
                            // update/add entries from FRITZ!Box phone book to local phone book
                            foreach (Contact contact in fritzPhoneBook.contact)
                            {
                                name = contact.person[0].realName;
                                imageURL = contact.person[0].imageURL;

                                if (fritzPhoneBook.contact[0].uniqueid != null) uniqueID = contact.uniqueid;
                                else uniqueID = name; // in compatibility mode the name is used as unique ID

                                updateRequired = false;

                                // search if FRITZ!Box contact already exists in phone book
                                if (phoneBook.ContainsKey(uniqueID))
                                {
                                    // check for differences
                                    // ...on name and image URL fields
                                    if (phoneBook[uniqueID].Name != name) updateRequired = true;
                                    if (!Settings.ManualContactImagePathEntry && imageURL != phoneBook[uniqueID].ImageURL) updateRequired = true;

                                    // ...on phone numbers
                                    for (int i = 0; i < contact.telephony.Length; i++)
                                    {
                                        try
                                        {
                                            if (!contact.telephony[i].Equals(phoneBook[uniqueID].PhoneNumbers[i])) updateRequired = true;
                                        }
                                        catch
                                        {
                                            // on property changes the differences check may fail
                                            Log.Debug("Phone book difference check failed. Forcing contact update");
                                            updateRequired = true;
                                            break;
                                        }
                                    }

                                    if (updateRequired)
                                    {
                                        if (uniqueID != lastContactName)
                                        {
                                            if (Settings.ExtensiveLogging) Log.Info("Updating contact " + phoneBook[uniqueID].Name);
                                            else Log.Info("Updating contact");

                                            phoneBook[uniqueID].Name = name;
                                            phoneBook[uniqueID].PhoneNumbers = contact.telephony;
                                            if (!Settings.ManualContactImagePathEntry) phoneBook[uniqueID].ImageURL = imageURL;

                                            phoneBookChanges = true;
                                        }
                                        else
                                        {
                                            // avoid double synchronization on multiple contacts with the same name in compatibility mode 
                                            if (Settings.ExtensiveLogging) Log.Info("Contact " + phoneBook[uniqueID].Name + " is skipped because there are multiple contacts with the same name");
                                            else Log.Info("One contact is skipped because there are multiple contacts with the same name");
                                        }
                                    }
                                }
                                else
                                {
                                    if (Settings.ExtensiveLogging) Log.Info("Adding contact " + name);
                                    else Log.Info("Adding contact");

                                    newPhoneBookItem = new PhoneBookItem();
                                    newPhoneBookItem.UniqueID = uniqueID;
                                    newPhoneBookItem.Name = name;
                                    newPhoneBookItem.PhoneNumbers = contact.telephony;
                                    newPhoneBookItem.ImageURL = imageURL;

                                    phoneBook.Add(uniqueID, newPhoneBookItem);

                                    phoneBookSortIsRequired = true;
                                    phoneBookChanges = true;
                                }

                                lastContactName = name; // remember last contact name to avoid double synchronization on multiple contacts with the same name in compatibility mode 
                            }

                            // check for obsolete entries in local phone book (not existing in FRITZ!Box phone book anymore)
                            string[] contactsToDelete = new string[phoneBook.Count];
                            int k = 0;
                            string uniqueIDOnFritzBox;

                            foreach (PhoneBookItem phoneBookItem in phoneBook.Values)
                            {
                                contactFound = false;

                                foreach (Contact contact in fritzPhoneBook.contact)
                                {
                                    name = contact.person[0].realName;

                                    if (contact.uniqueid != null)
                                    {
                                        uniqueID = phoneBookItem.UniqueID;
                                        uniqueIDOnFritzBox = contact.uniqueid;
                                    }
                                    else
                                    {
                                        // in compatibility mode the name is used as unique ID
                                        uniqueID = phoneBookItem.Name;
                                        uniqueIDOnFritzBox = name;
                                    }

                                    if (uniqueID == uniqueIDOnFritzBox)
                                    {
                                        contactFound = true;
                                        break;
                                    }
                                }

                                if (!contactFound)
                                {
                                    contactsToDelete[k] = uniqueID;
                                    k++;
                                }
                            }

                            foreach (string _uniqueID in contactsToDelete) // contacts cannot be deleted in above foreach loop, a second loop is required
                            {
                                if (_uniqueID != null)
                                {
                                    if (Settings.ExtensiveLogging) Log.Info("Removing contact " + phoneBook[_uniqueID].Name);
                                    else Log.Info("Removing contact");

                                    phoneBook.Remove(_uniqueID);

                                    phoneBookChanges = true;
                                }
                                else break;
                            }
                        }
                        Log.Info("Synchronized " + phoneBook.Count + " contacts with FRITZ!Box");
                    }
                }
                catch (Exception e)
                {
                    Log.Error("An error occured during phone book synchronisation with the FRITZ!Box: {0}", e.Message);
                }
            }
            else Log.Debug("Phone book synchronization couldn't be started");

            if (phoneBookSortIsRequired) SortPhoneBook();

            if (phoneBookChanges)
            {
                phoneBookSaveIsRequired = true;

                SavePhoneBookToXMLFile();
                
                return true;
            }
            else return false;
        }

        public string GetContactImagePath(PhoneBookItem contact)
        {
            if (contact != null)
            {
                string picturePath = contact.ImageURL;

                if (picturePath != null && picturePath.Contains("/"))
                {
                    // convert remote to local path 
                    int lastSlashPosition = picturePath.LastIndexOf("/");
                    picturePath = Settings.ContactImagesFolderPath + "\\" + picturePath.Substring(lastSlashPosition);
                }

                if (File.Exists(picturePath))
                {
                    return picturePath;
                }
            }

            return Settings.SkinMediaFolderPath + @"\FritzBox\CallMonitor.Missing.png";
        }

        public string GetCallerImagePath(Caller caller)
        {
            if (caller.PhoneNumber != String.Empty)
            {
                // if ONE matched phone book item was found return contact image path
                if (caller.MatchedPhoneBookItems != null && caller.MatchedPhoneBookItems[0] != null && caller.MatchedPhoneBookItems[1] == null) return GetContactImagePath(caller.MatchedPhoneBookItems[0]);
            }

            // unknown caller
            return Settings.SkinMediaFolderPath + @"\FritzBox\CallMonitor.Unknown.png";
        }
        
        public void AddItem(PhoneBookItem contact)
        {
            phoneBook.Add(contact.UniqueID, contact);
        }

        public void EditItem(PhoneBookItem contact)
        {
            phoneBook[contact.UniqueID] = contact;
            phoneBookSaveIsRequired = true;
        }

        public void DeleteItem(string contactID)
        {
            phoneBook.Remove(contactID);
            phoneBookSaveIsRequired = true;
        }

        public void SynchronizeContactImages()
        {
            if (fritz != null && fritz.LoggedIn)
            {
                // search contact images folder on the FRITZ!Box
                if (contactImagesPathRemote == null)
                {
                    Log.Debug("Searching contact images folder on the FRITZ!Box");

                    string contactImagePathRemote;

                    foreach (PhoneBookItem phoneBookItem in phoneBook.Values)
                    {
                        if (!String.IsNullOrEmpty(phoneBookItem.ImageURL))
                        {
                            contactImagePathRemote = convertImageURL(phoneBookItem.ImageURL);

                            // check if folder exists and put it to the variable
                            if (File.Exists(contactImagePathRemote))
                            {
                                FileInfo contactImage = new FileInfo(contactImagePathRemote);
                                contactImagesPathRemote = contactImage.Directory.ToString(); // parent folder

                                Log.Debug("Found contact images folder \"{0}\"", contactImagesPathRemote);

                                break;
                            }
                            else Log.Debug("Contact images folder could not be found. File \"{0}\" does not exist", contactImagePathRemote);
                        }
                    }
                }

                if (Directory.Exists(contactImagesPathRemote))
                {
                    string filePathLocal;
                    DirectoryInfo contactImagesFolderRemote = new DirectoryInfo(contactImagesPathRemote);
                    DirectoryInfo contactImagesFolderLocal;

                    Log.Debug("Synchronizing contact images");

                    Log.Debug("Checking for obsolete contact images");

                    // delete obsolete image files in remote directory
                    bool found;

                    foreach (FileInfo contactImageRemote in contactImagesFolderRemote.GetFiles())
                    {
                        found = false;
                                                
                        foreach (PhoneBookItem phoneBookItem in phoneBook.Values)
                        {
                            if (!String.IsNullOrEmpty(phoneBookItem.ImageURL) && convertImageURL(phoneBookItem.ImageURL) == contactImageRemote.FullName)
                            {
                                found = true;
                                break;
                            }
                        }

                        // if contact image was not found in phone book delete it
                        if (!found)
                        {
                            Log.Info("Deleting obsolete remote contact image \"{0}\"", contactImageRemote.FullName);

                            try
                            {
                                File.Delete(contactImageRemote.FullName);
                            }
                            catch
                            {
                                Log.Error("Could not delete file \"{0}\"", contactImageRemote.FullName);
                            }
                        }
                    }

                    contactImagesFolderLocal = new DirectoryInfo(Settings.ContactImagesFolderPath);

                    // create directory if not existing
                    if (!Directory.Exists(Settings.ContactImagesFolderPath))
                    {
                        Directory.CreateDirectory(Settings.ContactImagesFolderPath);
                        Log.Debug("Creating contact images folder \"{0}\"", Settings.ContactImagesFolderPath);
                    }

                    // delete obsolete image files in local directory
                    foreach (FileInfo contactImageLocal in contactImagesFolderLocal.GetFiles())
                    {
                        if (!File.Exists(contactImagesPathRemote + "\\" + contactImageLocal.Name))
                        {
                            Log.Info("Deleting obsolete local contact image \"{0}\"", contactImageLocal.FullName);

                            try
                            {
                                File.Delete(contactImageLocal.FullName);
                            }
                            catch(Exception e)
                            {
                                Log.Error("Could not delete file \"{0}\"", contactImageLocal.FullName + ". " + e.Message);
                            }
                        }
                    }

                    contactImagesFolderRemote = new DirectoryInfo(contactImagesPathRemote);

                    // copy images to local images folder

                    foreach (FileInfo contactImageRemote in contactImagesFolderRemote.GetFiles())
                    {
                        filePathLocal = Settings.ContactImagesFolderPath + "\\" + contactImageRemote.Name;

                        if (!File.Exists(filePathLocal))
                        {
                            Log.Info("Copying contact image \"{0}\" to local folder \"{1}\"", contactImageRemote.Name, Settings.ContactImagesFolderPath);

                            try
                            {
                                File.Copy(contactImageRemote.FullName, filePathLocal);
                            }
                            catch (Exception e)
                            {
                                Log.Error("Could not copy file \"{0}\"", filePathLocal + ". " + e.Message);
                            }
                        }
                        else if (contactImageRemote.LastWriteTime > File.GetLastWriteTime(filePathLocal))
                        {
                            Log.Info("Overwriting older contact image with newer image \"{0}\"", contactImageRemote.FullName);

                            try
                            {
                                File.Copy(contactImageRemote.FullName, filePathLocal, true);
                            }
                            catch (Exception e)
                            {
                                Log.Error("Could not copy file \"{0}\"", filePathLocal + ". " + e.Message);
                            }
                        }
                    }
                }
            }
        }

        public void SortPhoneBook()
        {
            Log.Debug("Sorting phone book");

            var sortedPhoneBook = (from d in phoneBook orderby d.Value select d);

            lock (sync)
            {
                phoneBook = sortedPhoneBook.ToDictionary(k => k.Key, v => v.Value);
            }

            phoneBookSaveIsRequired = true;
        }

        public void SavePhoneBookToXMLFile()
        {
            if (phoneBookSaveIsRequired)
            {
                InternalPhoneBook internalPhoneBook = new InternalPhoneBook();

                foreach (PhoneBookItem phoneBookItem in phoneBook.Values)
                {
                    internalPhoneBook.items.Add(phoneBookItem);
                }

                if (internalPhoneBook.items.Count > 0)
                {
                    XmlSerializer xmlSerializer = new XmlSerializer(typeof(InternalPhoneBook));
                    TextWriter textWriter = new StreamWriter(Settings.PhoneBookFilePath);
                    xmlSerializer.Serialize(textWriter, internalPhoneBook);
                    textWriter.Close();

                    Log.Info("Saved " + internalPhoneBook.items.Count + " contacts to {0}", Settings.PhoneBookFilePath);
                }
                else Log.Info("No changes, no contacts saved");
            }

            phoneBookSaveIsRequired = false;
        }

        public string GetPhoneNumberTypeLabel(string phoneNumberType)
        {
            switch (phoneNumberType.ToLower())
            {
                case "home":
                    return LocalizeStrings.Get(29);
                case "mobile":
                    return LocalizeStrings.Get(30);
                case "work":
                    return LocalizeStrings.Get(31);
                default:
                    return String.Empty;
            }
        }

        public string GetPhoneNumberIconName(string phoneNumberType)
        {
            switch (phoneNumberType)
            {
                case "home":
                    return Settings.SkinMediaFolderPath + @"\FritzBox\Phone_Icon_Home.png";
                case "mobile":
                    return Settings.SkinMediaFolderPath + @"\FritzBox\Phone_Icon_Mobile.png";
                case "work":
                    return Settings.SkinMediaFolderPath + @"\FritzBox\Phone_Icon_Work.png";
                default:
                    return String.Empty;
            }
        }

        #endregion public methods

        #region private methods

        private string normalizePhoneNumber(string inputPhoneNumber)
        {
            string outputPhoneNumber = inputPhoneNumber;

            if (inputPhoneNumber != null && inputPhoneNumber.Length > 0)
            {
                // remove special characters
                outputPhoneNumber = outputPhoneNumber.Replace(" ", String.Empty);
                outputPhoneNumber = outputPhoneNumber.Replace("/", String.Empty);
                outputPhoneNumber = outputPhoneNumber.Replace("(", String.Empty);
                outputPhoneNumber = outputPhoneNumber.Replace(")", String.Empty);
                outputPhoneNumber = outputPhoneNumber.Replace("-", String.Empty);
                outputPhoneNumber = outputPhoneNumber.Replace(":", String.Empty);
                outputPhoneNumber = outputPhoneNumber.Replace(".", String.Empty);

                if (!outputPhoneNumber.StartsWith("+") && Settings.CountryCode != null && Settings.AreaCode != null)
                {
                    // normalize
                    // ...phone numbers without country and area codes
                    if (outputPhoneNumber.Substring(0, 1) != "0") outputPhoneNumber = outputPhoneNumber.Insert(0, "+" + Settings.CountryCode + Settings.AreaCode);
                    // ...phone numbers beginning with 00[country code] instead of +[country code]
                    else if (outputPhoneNumber.StartsWith("00") && outputPhoneNumber.Substring(2, 1) != "0")
                    {
                        outputPhoneNumber = outputPhoneNumber.Remove(0, 2);
                        outputPhoneNumber = outputPhoneNumber.Insert(0, "+");
                    }
                    // ...phone numbers beginning with 000 instead of +[country code]
                    else if (outputPhoneNumber.StartsWith("000"))
                    {
                        outputPhoneNumber = outputPhoneNumber.Remove(0, 3);
                        outputPhoneNumber = outputPhoneNumber.Insert(0, "+" + Settings.CountryCode);
                    }
                    // ...phone numbers beginning with area code instead of country code
                    else if (outputPhoneNumber.Substring(0, 1) == "0" && outputPhoneNumber.Substring(1, 1) != "0")
                    {
                        outputPhoneNumber = outputPhoneNumber.Remove(0, 1);
                        outputPhoneNumber = outputPhoneNumber.Insert(0, "+" + Settings.CountryCode);
                    }
                }
            }

            return outputPhoneNumber;
        }

        private string convertImageURL(string imageURL)
        {
            string contactImagePathRemote;

            // convert to UNC format
            contactImagePathRemote = imageURL.Replace("file:///var/media/ftp", @"\\" + FritzBoxClient.Address + "\\" + Settings.NASShareName);
            contactImagePathRemote = contactImagePathRemote.Replace("file:///var/InternerSpeicher", @"\\" + FritzBoxClient.Address + "\\" + Settings.NASShareName);
            contactImagePathRemote = contactImagePathRemote.Replace("/", "\\");

            return contactImagePathRemote;
        }

        #endregion private methods
    }
}
