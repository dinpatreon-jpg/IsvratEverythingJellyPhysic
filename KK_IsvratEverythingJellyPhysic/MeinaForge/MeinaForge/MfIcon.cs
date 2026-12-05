using UnityEngine;

namespace MeinaForge;

/// <summary>
/// The plugin's mark: a jelly drop (teal at the top, coral at the bottom),
/// drawn in code. Toolbar(): on the dark toolbar tile; Mark(): the drop alone,
/// for the module icons and the empty state.
/// </summary>
internal static class MfIcon
{

	internal static Texture2D Mark(int size)
	{
		return Drop(size, tile: false);
	}

	private static Texture2D Drop(int size, bool tile)
	{
		Texture2D texture2D = new Texture2D(size, size, TextureFormat.RGBA32, mipmap: false)
		{
			filterMode = FilterMode.Bilinear,
			wrapMode = TextureWrapMode.Clamp,
			hideFlags = HideFlags.HideAndDontSave
		};
		Color32[] array = new Color32[size * size];
		float num = (float)size / 32f;
		Color tileTop = new Color(0.22f, 0.28f, 0.34f, 1f);
		Color tileBottom = new Color(0.09f, 0.12f, 0.16f, 1f);
		Color tileEdge = new Color(0.33f, 0.47f, 0.52f, 1f);
		Color top = new Color(0.18f, 0.86f, 0.77f, 1f);
		Color bottom = new Color(1f, 0.52f, 0.42f, 1f);
		for (int k = 0; k < size; k++)
		{
			for (int l = 0; l < size; l++)
			{
				float x = ((float)l + 0.5f) / num;
				float y = 32f - ((float)k + 0.5f) / num;
				Color color = new Color(0f, 0f, 0f, 0f);
				if (tile)
				{
					float edge = Mathf.Min(Mathf.Min(x - 1f, 31f - x), Mathf.Min(y - 1f, 31f - y));
					if (edge > 0f)
					{
						color = ((edge < 1f) ? tileEdge : Color.Lerp(tileBottom, tileTop, y / 32f));
					}
				}
				float body = 9f - Mathf.Sqrt((x - 16f) * (x - 16f) + (y - 19f) * (y - 19f));
				float cone = -1f;
				if (y > 4f && y < 19f)
				{
					cone = 9f * Mathf.Sqrt((y - 4f) / 15f) - Mathf.Abs(x - 16f);
				}
				float fill = Mathf.Clamp01(Mathf.Max(body, cone) + 0.5f);
				if (fill > 0f)
				{
					color = Color.Lerp(color, Color.Lerp(bottom, top, Mathf.Clamp01((y - 5f) / 22f)), fill);
				}
				float shine = Mathf.Clamp01(2.4f - Mathf.Sqrt((x - 12.3f) * (x - 12.3f) * 1.6f + (y - 17.5f) * (y - 17.5f)));
				if (shine > 0f && fill > 0f)
				{
					color = Color.Lerp(color, Color.white, shine * 0.85f);
				}
				array[k * size + l] = color;
			}
		}
		texture2D.SetPixels32(array);
		texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: false);
		return texture2D;
	}
}
