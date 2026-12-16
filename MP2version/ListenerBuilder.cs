
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using MediaPortal.Core;
using MediaPortal.Core.Logging;
using MediaPortal.Core.PluginManager;

namespace CallMonitor
{
  class ListenerBuilder : IPluginItemBuilder
  {
    #region variables
    string _type;
    string _extensions;
    IPluginRegisteredItem _item;
    IListener _listenerInstance;
    #endregion

    #region IPluginItemBuilder Member
    public object BuildItem(IPluginRegisteredItem item)
    {
      ListenerBuilder builder = new ListenerBuilder();
      builder._item = item;

      //if (item.Contains("extensions"))
      //{
      //  builder._extensions = item["extensions"];
      //}

      //if (item.Contains("type"))
      //{
      //  builder._type = item["type"];
      //}

      return builder;
    }
    #endregion

    #region IListenerBuilder
    /// <summary>
    /// Gets the importer name.
    /// </summary>
    /// <value>The importer name.</value>
    public string Name
    {
      get { return _item.Id; }
    }

    /// <summary>
    /// Gets the Listener
    /// </summary>
    /// <value>The Listener instance.</value>
    public IListener Listener
    {
      get
      {
        Build();
        return _listenerInstance;
      }
    }

    /// <summary>
    /// Called by the importer manager when a full-import needs to be done from the folder
    /// </summary>
    /// <param name="folder">The folder.</param>
    //public void ImportFolder(string folder, DateTime since)
    //{
    //  List<string> availableFiles = new List<string>();
    //  Import(folder, ref availableFiles, since);

    //  if (availableFiles.Count > 0)
    //  {
    //    Build();
    //    foreach (string filename in availableFiles)
    //    {
    //      _importerInstance.FileImport(filename);
    //    }
    //  }
    //}

    /// <summary>
    /// Called by the importer manager after it detected that a file was deleted
    /// This gives the importer a change to update the database
    /// </summary>
    /// <param name="file">The filename of the deleted file.</param>
    //public void FileDeleted(string filename)
    //{
    //  if (_extensions.Contains(Path.GetExtension(filename).ToLower()))
    //  {
    //    Build();
    //    _importerInstance.FileDeleted(filename);
    //  }
    //}

    /// <summary>
    /// Called by the importer manager after it detected that a file was created
    /// This gives the importer a change to update the database
    /// </summary>
    /// <param name="file">The filename of the new file.</param>
    //public void FileCreated(string filename)
    //{
    //  if (_extensions.Contains(Path.GetExtension(filename).ToLower()))
    //  {
    //    Build();
    //    _importerInstance.FileCreated(filename);
    //  }
    //}

    /// <summary>
    /// Called by the importer manager after it detected that a file was changed
    /// This gives the importer a change to update the database
    /// </summary>
    /// <param name="file">The filename of the changed file.</param>
    //public void FileChanged(string filename)
    //{
    //  if (_extensions.Contains(Path.GetExtension(filename).ToLower()))
    //  {
    //    Build();
    //    _importerInstance.FileChanged(filename);
    //  }
    //}
    #endregion

    #region Private
    private void Build()
    {
      if (_listenerInstance == null)
      {
        try
        {
          _listenerInstance = (IListener)_item.Plugin.CreateObject(_item["class"]);
        }
        catch (Exception e)
        {
          ServiceScope.Get<ILogger>().Error(e.ToString() + "Can't create importer : " + _item.Id);
        }
      }
    }
    #endregion
  }
}
