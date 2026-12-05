using System.Globalization;
using System.Text;

namespace MeinaForge;

internal static class MfConfigMigration
{

	internal static string Transform(string legacy, float heightBonus)
	{
		StringBuilder stringBuilder = new StringBuilder(legacy.Length + 256);
		string text = null;
		string[] array = legacy.Replace("\r\n", "\n").Split('\n');
		foreach (string text2 in array)
		{
			string text3 = text2.Trim();
			if (text3.Length > 1 && text3[0] == '[' && text3[text3.Length - 1] == ']')
			{
				text = text3.Substring(1, text3.Length - 2).Trim();
				stringBuilder.Append('[').Append((text == "UI") ? text : ("SoftBody - " + text)).Append("]\n");
				continue;
			}
			if (text == "UI" && heightBonus != 0f && !text3.StartsWith("#"))
			{
				int num = text3.IndexOf('=');
				if (num > 0 && text3.Substring(0, num).Trim() == "WindowHeight" && float.TryParse(text3.Substring(num + 1).Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
				{
					stringBuilder.Append("WindowHeight = ").Append((result + heightBonus).ToString(CultureInfo.InvariantCulture)).Append('\n');
					continue;
				}
			}
			stringBuilder.Append(text2).Append('\n');
		}
		return stringBuilder.ToString();
	}
}
