using System;
using System.Diagnostics;
using System.Text.Json;

namespace TextToSpeech.Utility
{
	/// <summary>
	/// Outcome of loading a settings payload: empty means first run, failed
	/// means the stored payload could not be used.
	/// </summary>
	public enum SettingsLoadStatus
	{
		Loaded,
		Empty,
		Failed,
	}

	public sealed class SettingsLoadResult<T> where T : class
	{
		public SettingsLoadStatus Status { get; }
		/// <summary>The loaded value, or the fallback for Empty/Failed results.</summary>
		public T Value { get; }
		/// <summary>Non-null when Status is Failed.</summary>
		public Exception Error { get; }
		/// <summary>True when the payload loaded but was written in an older format.</summary>
		public bool RequiresMigration { get; }

		public SettingsLoadResult(SettingsLoadStatus status, T value, Exception error = null, bool requiresMigration = false)
		{
			Status = status;
			Value = value;
			Error = error;
			RequiresMigration = requiresMigration;
		}
	}

	public static class JsonUtility
	{
		/// <summary>
		/// Deserialises or returns the fallback, hiding whether the payload
		/// was empty or broken. Prefer <see cref="LoadSettings{T}"/> for
		/// persisted settings.
		/// </summary>
		public static T DeserializeOrDefault<T>(string json, T defaultValue)
		{
			try
			{
				return JsonSerializer.Deserialize<T>(json, SettingsJson.Options);
			}
			catch
			{
				return defaultValue;
			}
		}

		public static bool TryDeserialize<T>(string json, out T result)
		{
			try
			{
				result = JsonSerializer.Deserialize<T>(json, SettingsJson.Options);
				return result != null;
			}
			catch
			{
				result = default;
				return false;
			}
		}

		/// <summary>
		/// Loads a versioned settings payload. First run is reported as Empty,
		/// unreadable payloads as Failed. Legacy payloads are stamped with the
		/// current version and flagged for migration.
		/// </summary>
		public static SettingsLoadResult<T> LoadSettings<T>(string json, T fallback) where T : class, ISchemaVersioned
		{
			if (string.IsNullOrWhiteSpace(json))
			{
				return new SettingsLoadResult<T>(SettingsLoadStatus.Empty, fallback);
			}

			try
			{
				// The stored version is read from the raw payload: model
				// constructors may default the version, so the deserialised
				// property cannot detect a legacy payload.
				int storedVersion = 0;
				using (JsonDocument document = JsonDocument.Parse(json))
				{
					if (document.RootElement.ValueKind == JsonValueKind.Object &&
						document.RootElement.TryGetProperty("SchemaVersion", out JsonElement versionElement) &&
						versionElement.TryGetInt32(out int parsedVersion))
					{
						storedVersion = parsedVersion;
					}
				}

				if (storedVersion > SettingsJson.CurrentSchemaVersion)
				{
					return new SettingsLoadResult<T>(SettingsLoadStatus.Failed, fallback,
						new InvalidOperationException(
							$"Settings were written by a newer version of the app (schema {storedVersion} > {SettingsJson.CurrentSchemaVersion})."));
				}

				T value = JsonSerializer.Deserialize<T>(json, SettingsJson.Options);
				if (value == null)
				{
					return new SettingsLoadResult<T>(SettingsLoadStatus.Failed, fallback,
						new JsonException("Settings payload deserialised to null."));
				}

				bool requiresMigration = storedVersion < SettingsJson.CurrentSchemaVersion;
				value.SchemaVersion = SettingsJson.CurrentSchemaVersion;
				return new SettingsLoadResult<T>(SettingsLoadStatus.Loaded, value, null, requiresMigration);
			}
			catch (Exception ex)
			{
				Trace.TraceError("Failed to load settings of type {0}: {1}", typeof(T).Name, ex.Message);
				return new SettingsLoadResult<T>(SettingsLoadStatus.Failed, fallback, ex);
			}
		}
	}
}
