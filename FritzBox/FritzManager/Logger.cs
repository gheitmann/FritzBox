using System;

namespace FritzManager
{
	/// <summary>
	/// Description of Logger.
	/// </summary>
	public interface Logger
	{
		void Debug( string msg, params object[] args );
		void Info( string msg, params object[] args );
		void Warn( string msg, params object[] args );
		void Error( string msg, params object[] args );
	}
}
