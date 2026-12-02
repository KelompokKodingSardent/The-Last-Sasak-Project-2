namespace TheLastSasak.Systems.Save
{
    public static class SaveValidator
    {
        public const int CurrentVersion = TLS_SaveData.LatestSaveVersion;

        public static bool IsValid(TLS_SaveData data)
        {
            if (data == null)
                return false;

            if (data.SaveVersion <= 0 || data.SaveVersion > TLS_SaveData.LatestSaveVersion)
                return false;

            if (data.CurrencyData == null)
                return false;

            if (data.CurrencyData.Souls < 0 || data.CurrencyData.Dinar < 0)
                return false;

            if (data.PermanentUnlockData != null && data.PermanentUnlockData.BenangTakdir < 0)
                return false;

            if (data.LoomProgressionData != null &&
                (data.LoomProgressionData.LoomLevel < 0 || data.LoomProgressionData.LoomExperience < 0))
                return false;

            if (data.RunMetadata != null && data.RunMetadata.GeneratorVersion < 1)
                return false;

            return true;
        }

        /// <summary>Corruption / schema failure recovery — never returns null.</summary>
        public static TLS_SaveData CreateSafeDefault()
        {
            var data = new TLS_SaveData
            {
                SaveVersion = TLS_SaveData.LatestSaveVersion
            };
            data.EnsureValidStructure();
            return data;
        }
    }
}
