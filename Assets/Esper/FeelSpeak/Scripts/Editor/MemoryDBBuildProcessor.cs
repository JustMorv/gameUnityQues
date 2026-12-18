//***************************************************************************************
// Writer: Esper
// Contact: https://www.espergames.com/contact
//***************************************************************************************

#if UNITY_EDITOR
using Esper.FeelSpeak.Database;
using Esper.MemoryDB;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Esper.FeelSpeak.Editor
{
    public class MemoryDBBuildProcessor : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            var settings = FeelSpeak.Settings;
            if (!settings)
                settings = FeelSpeakSettingsEditorWindow.GetOrCreateSettings();
            if (!settings)
                throw new BuildFailedException("Feel Speak settings could not be loaded or created.");

            FeelSpeakDatabase.isBuilding = true;

            if (report.summary.platform == BuildTarget.WebGL && settings.databaseType == Settings.FeelSpeakSettings.DatabaseType.SQLite)
            {
                if (EditorUtility.DisplayDialog("Feel Speak Warning", "You're building for WebGL, but the database is set to SQLite. " +
                    "WebGL does not support SQLite. Switch to MDB?", "Yes", "No"))
                {
                    settings.databaseType = Settings.FeelSpeakSettings.DatabaseType.MDB;
                    EditorUtility.SetDirty(settings);
                }
            }
            else if (settings.databaseType != Settings.FeelSpeakSettings.DatabaseType.MDB)
            {
                FeelSpeakDatabase.isBuilding = false;
                return;
            }

            Debug.Log("Feel Speak: preparing MemoryDB before build...");

            var existing = Resources.LoadAll<MemoryDatabase>("FeelSpeak");

            foreach (var item in existing)
            {
                AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(item));
            }

            var path = Path.Combine(AssetSearch.FolderOf<TextAsset>("FeelSpeakIdentifier"), "Resources", "FeelSpeakResources", $"{settings.databaseName}.asset");
            var db = MemoryDatabase.CreateIfNotExists(path);

            FeelSpeakDatabase.PopulateMemoryDatabase(db);
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            FeelSpeakDatabase.isBuilding = false;

            Debug.Log("MemoryDB updated successfully before build.");
        }
    }
}
#endif