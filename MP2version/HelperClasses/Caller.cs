#region Copyright (C) 2005-2007 Team MediaPortal

/* 
 *	Copyright (C) 2005-2007 Team MediaPortal
 *	http://www.team-mediaportal.com
 *
 *  This Program is free software; you can redistribute it and/or modify
 *  it under the terms of the GNU General Public License as published by
 *  the Free Software Foundation; either version 2, or (at your option)
 *  any later version.
 *   
 *  This Program is distributed in the hope that it will be useful,
 *  but WITHOUT ANY WARRANTY; without even the implied warranty of
 *  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
 *  GNU General Public License for more details.
 *   
 *  You should have received a copy of the GNU General Public License
 *  along with GNU Make; see the file COPYING.  If not, write to
 *  the Free Software Foundation, 675 Mass Ave, Cambridge, MA 02139, USA. 
 *  http://www.gnu.org/copyleft/gpl.html
 *
 */

#endregion

using System;
using System.Collections.Generic;
using System.Text;

namespace CallMonitor
{
  public class Caller
  {
    string _id;
    string _name;
    bool _show;

    public Caller()
    {
      this._id = "";
      this._name = "";
      this._show = true;
    }

    public Caller(string id, string name, bool show)
    {
      this._id = id;
      this._name = name;
      this._show = show;
    }

    public string ID
    {
      get
      {
        return _id;
      }
      set
      {
        _id = value;
      }
    }

    public string Name
    {
      get
      {
        return _name;
      }
      set
      {
        _name = value;
      }
    }

    public bool Show
    {
      get
      {
        return _show;
      }
      set
      {
        _show = value;
      }
    }

  }
}
