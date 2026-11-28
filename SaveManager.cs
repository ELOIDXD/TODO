using System;
using System.IO;
using System.Text.Json;

namespace TODO
{
    internal sealed class SaveManager
    {
        private readonly string saveFilePath;

        public string BackupFilePath => saveFilePath + ".bak";

        public SaveManager(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentNullException("save file path cannot be empty.",
                    nameof(filePath));
            }
            saveFilePath = filePath;

        }

        public TODO Load()
        {
            if (!File.Exists(saveFilePath))
            {
                return new TODO();
            }

            string json = File.ReadAllText(saveFilePath);

            TODO? loadedData = JsonSerializer.Deserialize<TODO>(json);

            if (loadedData == null)
            {
                throw new InvalidDataException(
                    "The save file does not contain valid TODO data.");
            }
            return loadedData;

        }

        public void Save(TODO data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            string? directory = Path.GetDirectoryName(saveFilePath);

            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string json = JsonSerializer.Serialize(data,
                new JsonSerializerOptions
                {
                    WriteIndented = true,
                });

            string temporaryFilePath = saveFilePath + ".tmp";

            try
            {
                File.WriteAllText(temporaryFilePath, json);

                if (File.Exists(saveFilePath))
                {
                    File.Copy(
                        saveFilePath,
                        BackupFilePath,
                        true);

                    File.Replace(
                        temporaryFilePath,
                        saveFilePath,
                        null);
                }
                else
                {
                    File.Move(
                        temporaryFilePath,
                        saveFilePath);
                }
            }
            finally
            {
                if (File.Exists(temporaryFilePath))
                {
                    try
                    {
                        File.Delete(temporaryFilePath);
                    }
                    catch
                    {

                    }
                }
            }
        }
    }
}
