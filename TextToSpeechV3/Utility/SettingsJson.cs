using System.Text.Json;
using System.Text.Json.Serialization;

namespace TextToSpeech.Utility
{
	/// <summary>
	/// Shared JSON options for persisted settings. Enums are serialised by
	/// name so renumbering an enum cannot remap saved values.
	/// </summary>
	public static class SettingsJson
	{
		/// <summary>
		/// Bump when the shape of a persisted settings class changes and add a
		/// migration step.
		/// </summary>
		public const int CurrentSchemaVersion = 1;

		public static JsonSerializerOptions Options { get; } = new JsonSerializerOptions
		{
			Converters =
			{
				new JsonStringEnumConverter(),
			},
		};
	}

	/// <summary>
	/// Implemented by models persisted as JSON so the stored schema version
	/// can be checked on load.
	/// </summary>
	public interface ISchemaVersioned
	{
		/// <summary>0 or missing means a payload written before versioning existed.</summary>
		int SchemaVersion { get; set; }
	}
}
