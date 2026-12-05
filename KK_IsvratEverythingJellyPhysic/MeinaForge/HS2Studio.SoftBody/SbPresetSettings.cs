using System;
using System.Collections.Generic;
using System.Globalization;

namespace HS2Studio.SoftBody;

internal static class SbPresetSettings
{
	internal static readonly string[] ShapeKeys = new string[3] { "p.Shape Lift", "p.Shape Outward", "p.Shape Depth" };

	internal static Dictionary<string, object> Capture(SbGroupSettings settings)
	{
		Dictionary<string, object> dictionary = new Dictionary<string, object>(StringComparer.Ordinal);
		SbChara.WriteGroup(dictionary, "p", settings);
		dictionary.Remove("p.Enabled");
		string[] shapeKeys = ShapeKeys;
		foreach (string key in shapeKeys)
		{
			dictionary.Remove(key);
		}
		return dictionary;
	}

	internal static void Apply(Dictionary<string, object> data, SbGroupSettings target)
	{
		bool enabled = target.Enabled;
		bool lastEnabled = target.LastEnabled;
		float shapeLiftDeg = target.ShapeLiftDeg;
		float shapeOutDeg = target.ShapeOutDeg;
		float shapeDepthPct = target.ShapeDepthPct;
		SbChara.ReadGroup(data, "p", target);
		target.Enabled = enabled;
		target.LastEnabled = lastEnabled;
		target.ShapeLiftDeg = shapeLiftDeg;
		target.ShapeOutDeg = shapeOutDeg;
		target.ShapeDepthPct = shapeDepthPct;
	}

	internal static int DifferenceCount(Dictionary<string, object> a, Dictionary<string, object> b, Func<string, float> tolerance = null)
	{
		int num = 0;
		foreach (KeyValuePair<string, object> item in a)
		{
			if (!b.TryGetValue(item.Key, out var value) || !Same(item.Key, item.Value, value, tolerance))
			{
				num++;
			}
		}
		return num;
	}

	private static bool Same(string key, object x, object y, Func<string, float> tolerance)
	{
		if (x.Equals(y))
		{
			return true;
		}
		if (tolerance == null || !Number(x) || !Number(y))
		{
			return false;
		}
		float num = tolerance(key);
		if (num > 0f)
		{
			return Math.Abs(Convert.ToDouble(x, CultureInfo.InvariantCulture) - Convert.ToDouble(y, CultureInfo.InvariantCulture)) < (double)num;
		}
		return false;
	}

	private static bool Number(object v)
	{
		if (!(v is float) && !(v is double))
		{
			return v is int;
		}
		return true;
	}
}
