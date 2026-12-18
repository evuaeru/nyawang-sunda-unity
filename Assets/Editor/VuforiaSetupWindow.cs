using System.IO;
using UnityEditor;
using UnityEngine;
using Vuforia;

namespace NyawangSunda.Editor
{
    /// <summary>
    /// Helper Editor window so Master Zay can paste a free Vuforia Basic License Key
    /// after logging into developer.vuforia.com and open the 12 printable AR card markers.
    /// </summary>
    public sealed class VuforiaSetupWindow : EditorWindow
    {
        private string _licenseInput = string.Empty;
        private string _statusMessage = string.Empty;

        [MenuItem("Nyawang Sunda/Pengaturan Vuforia & Marker AR")]
        public static void OpenWindow()
        {
            VuforiaSetupWindow win = GetWindow<VuforiaSetupWindow>("Vuforia & Marker AR");
            win.minSize = new Vector2(460f, 360f);
            win.LoadCurrentConfig();
            win.Show();
        }

        private void OnEnable()
        {
            LoadCurrentConfig();
        }

        private void LoadCurrentConfig()
        {
            VuforiaConfiguration config = LoadOrFindConfig();
            if (config != null)
            {
                _licenseInput = config.Vuforia.LicenseKey ?? string.Empty;
            }
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("Nyawang Sunda AR - Vuforia Engine Setup", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "1. Login akun Vuforia gratis (Basic Plan) di developer.vuforia.com -> Develop -> License Manager -> Get Basic.\n" +
                "2. Salin App License Key lalu tempel di kolom bawah ini dan klik 'Simpan License Key'.\n" +
                "3. Cetak atau tampilkan kartu marker dari folder Assets/Markers_Printable/ untuk scan AR!",
                MessageType.Info);

            VuforiaConfiguration config = LoadOrFindConfig();
            if (config == null)
            {
                EditorGUILayout.HelpBox("VuforiaConfiguration.asset belum dibuat. Jalankan menu 'Nyawang Sunda/Build MainApp UI Scene' terlebih dahulu.", MessageType.Warning);
                return;
            }

            bool hasKey = !string.IsNullOrEmpty((config.Vuforia.LicenseKey ?? string.Empty).Trim());
            EditorGUILayout.LabelField(
                "Status License Key:",
                hasKey ? $"Terpasang ({config.Vuforia.LicenseKey.Trim().Length} karakter)" : "Kosong (menunggu paste dari akun Vuforia)",
                hasKey ? EditorStyles.boldLabel : EditorStyles.label);

            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("App License Key (developer.vuforia.com):");
            _licenseInput = EditorGUILayout.TextArea(_licenseInput, GUILayout.Height(78f));

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("1. Buka License Manager (Browser)", GUILayout.Height(28f)))
            {
                Application.OpenURL("https://developer.vuforia.com/vui/develop/licenses");
            }
            if (GUILayout.Button("2. Simpan License Key", GUILayout.Height(28f)))
            {
                Undo.RecordObject(config, "Update Vuforia License Key");
                config.Vuforia.LicenseKey = (_licenseInput ?? string.Empty).Trim();
                config.Vuforia.DelayedInitialization = true;
                EditorUtility.SetDirty(config);
                AssetDatabase.SaveAssets();
                _statusMessage = string.IsNullOrEmpty(config.Vuforia.LicenseKey)
                    ? "License Key dikosongkan."
                    : "License Key tersimpan ke Assets/Resources/VuforiaConfiguration.asset!";
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(10f);
            EditorGUILayout.LabelField("Editor PlayMode Camera:", EditorStyles.boldLabel);
            PlayModeType newPlayMode = (PlayModeType)EditorGUILayout.EnumPopup("PlayMode Type", config.PlayMode.PlayModeType);
            if (newPlayMode != config.PlayMode.PlayModeType)
            {
                Undo.RecordObject(config, "Change Vuforia PlayMode");
                config.PlayMode.PlayModeType = newPlayMode;
                EditorUtility.SetDirty(config);
                AssetDatabase.SaveAssets();
            }

            EditorGUILayout.Space(10f);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Buka Lembar Print 12 Kartu Marker", GUILayout.Height(28f)))
            {
                string sheetPath = Path.GetFullPath("Assets/Markers_Printable/PrintSheet_All_12_Cards.png");
                if (File.Exists(sheetPath))
                {
                    EditorUtility.RevealInFinder(sheetPath);
                }
            }
            if (GUILayout.Button("Pilih VuforiaConfiguration", GUILayout.Height(28f)))
            {
                Selection.activeObject = config;
                EditorGUIUtility.PingObject(config);
            }
            EditorGUILayout.EndHorizontal();

            if (!string.IsNullOrEmpty(_statusMessage))
            {
                EditorGUILayout.Space(6f);
                EditorGUILayout.HelpBox(_statusMessage, MessageType.None);
            }
        }

        private static VuforiaConfiguration LoadOrFindConfig()
        {
            VuforiaConfiguration cfg = AssetDatabase.LoadAssetAtPath<VuforiaConfiguration>("Assets/Resources/VuforiaConfiguration.asset");
            if (cfg == null)
            {
                cfg = VuforiaConfiguration.Instance;
            }
            return cfg;
        }
    }
}
