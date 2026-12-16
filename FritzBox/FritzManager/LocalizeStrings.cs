using System;
using System.Collections.Generic;
using System.Text;
using System.Xml;
using System.IO;
using MediaPortal.Configuration;
using MediaPortal.Localisation;
using MediaPortal.GUI.Library;
using FritzManager;

namespace FritzBox
{
    static class LocalizeStrings
    {
        private static Logger Log = LoggerFactory.getLogger("LocalizeStrings");
        private static LocalisationProvider localizationStrings;
        private static bool localizationIsLoaded;

        public static void LoadLocalization()
        {            
            string localizationDirectory = Config.GetSubFolder(Config.Dir.Language, "FritzBox Manager");

            if (Directory.Exists(localizationDirectory))
            {
                Log.Debug("Checking user language...");
                string mediaPortalLanguage = new MediaPortal.Profile.Settings(Config.GetFile(Config.Dir.Config, "MediaPortal.xml")).GetValueAsString("gui", "language", "English");

                string localizationCultureName;
                string localizationFilePath;

                if (!string.IsNullOrEmpty(mediaPortalLanguage))
                {
                    Log.Debug("User language is " + mediaPortalLanguage + ". Loading localization...");

                    localizationCultureName = GUILocalizeStrings.GetCultureName(mediaPortalLanguage);
                    localizationFilePath = localizationDirectory + @"\strings_" + localizationCultureName + ".xml";

                    if (File.Exists(localizationFilePath))
                    {
                        localizationStrings = new LocalisationProvider(localizationDirectory, localizationCultureName);
                        localizationIsLoaded = true;
                    }
                    else Log.Error("Couldn't find user language " + localizationFilePath);
                }
                else Log.Error("Couldn't get the user language of MediaPortal");
            }
            else Log.Error("Localization file doesn't exist. Folder " + localizationDirectory + " doesn't exist");
        }

        public static string Get(int labelID)
        {
            if (!localizationIsLoaded) LoadLocalization();

            return localizationIsLoaded ? localizationStrings.GetString("unmapped", labelID) : "[missing label]";
        }
    }
}
