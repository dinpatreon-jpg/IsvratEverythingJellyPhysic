using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using BepInEx.Logging;

namespace HS2Studio.SoftBody;

internal static class SbLiveLog
{
	private static StreamWriter _w;

	private static bool _disabled = true;

	private static bool _warned;

	private static int _mainThreadId;

	private static readonly object _lock = new object();

	private static readonly List<string> _queue = new List<string>(64);

	private static readonly StringBuilder _sb = new StringBuilder(512);

	private static float _lastFlushRealtime;

	private static string _path;

	private static ManualLogSource _src;

	private static bool _opened;

	internal static bool Enabled => !_disabled;

	internal static string Path => _path;

	internal static void Init(ManualLogSource src, string path)
	{
		_mainThreadId = Thread.CurrentThread.ManagedThreadId;
		_src = src;
		if (string.IsNullOrEmpty(path))
		{
			_disabled = true;
			return;
		}
		_path = path;
		_disabled = false;
		if (src != null)
		{
			src.LogEvent += OnLog;
		}
	}

	private static bool Open()
	{
		if (_opened)
		{
			return _w != null;
		}
		_opened = true;
		string path = _path;
		try
		{
			string directoryName = System.IO.Path.GetDirectoryName(path);
			if (!string.IsNullOrEmpty(directoryName) && !Directory.Exists(directoryName))
			{
				Directory.CreateDirectory(directoryName);
			}
			if (File.Exists(path))
			{
				string text = System.IO.Path.Combine(directoryName ?? "", System.IO.Path.GetFileNameWithoutExtension(path) + ".prev" + System.IO.Path.GetExtension(path));
				if (File.Exists(text))
				{
					File.Delete(text);
				}
				File.Move(path, text);
			}
			_w = new StreamWriter(path, append: false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			_w.AutoFlush = false;
			WriteLine("[SoftBody][LiveLog] start path=" + path + " (the previous log was rotated to .prev.log)");
			_w.Flush();
			return true;
		}
		catch (Exception ex)
		{
			_disabled = true;
			if (!_warned && _src != null)
			{
				_warned = true;
				if (MeinaForge.MfLog.On)
				{
					_src.LogInfo("[SoftBody] Cannot open the live log file (disabled from now on): " + ex.Message);
				}
			}
			return false;
		}
	}

	private static void OnLog(object sender, LogEventArgs e)
	{
		if (_disabled || e == null || !SbMain.DiagnosticLogEnabled)
		{
			return;
		}
		string text = ((e.Data != null) ? e.Data.ToString() : null);
		if (text == null)
		{
			return;
		}
		if (Thread.CurrentThread.ManagedThreadId == _mainThreadId)
		{
			if (Open())
			{
				WriteLine(text);
			}
			return;
		}
		lock (_lock)
		{
			_queue.Add(text);
		}
	}

	private static void WriteLine(string line)
	{
		if (_disabled || _w == null)
		{
			return;
		}
		try
		{
			_sb.Length = 0;
			_sb.Append(DateTime.Now.ToString("HH:mm:ss.fff")).Append(' ').Append(line);
			_w.WriteLine(_sb.ToString());
		}
		catch (Exception ex)
		{
			_disabled = true;
			if (!_warned && _src != null)
			{
				_warned = true;
				if (MeinaForge.MfLog.On)
				{
					_src.LogInfo("[SoftBody] Exception while writing the live log (disabled from now on): " + ex.Message);
				}
			}
		}
	}

	internal static void Tick(float realtime)
	{
		if (_disabled)
		{
			return;
		}
		if (_queue.Count > 0)
		{
			lock (_lock)
			{
				if (Open())
				{
					for (int i = 0; i < _queue.Count; i++)
					{
						WriteLine(_queue[i]);
					}
				}
				_queue.Clear();
			}
		}
		if (_w == null || !(realtime - _lastFlushRealtime >= 1f))
		{
			return;
		}
		_lastFlushRealtime = realtime;
		try
		{
			_w.Flush();
		}
		catch (Exception ex)
		{
			_disabled = true;
			if (!_warned && _src != null)
			{
				_warned = true;
				if (MeinaForge.MfLog.On)
				{
					_src.LogInfo("[SoftBody] Exception in live log Flush (disabled from now on): " + ex.Message);
				}
			}
		}
	}

	internal static void Close()
	{
		try
		{
			if (_src != null)
			{
				_src.LogEvent -= OnLog;
			}
			if (_w != null)
			{
				_w.Flush();
				_w.Close();
			}
		}
		catch
		{
		}
		_w = null;
		_disabled = true;
	}
}
