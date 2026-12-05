namespace MeinaForge;

/// <summary>Read by ConfigurationManager by its type name: an entry tagged
/// with Browsable = false is left out of its window (a service entry,
/// not a setting).</summary>
internal sealed class ConfigurationManagerAttributes
{
	public bool? Browsable;
}
