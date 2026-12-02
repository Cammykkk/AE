using System.IO;
using UnityEditor;
using UnityEngine;

public class AutoAsignadorMateriales : EditorWindow
{
    private DefaultAsset carpetaTexturas;
    private DefaultAsset carpetaMateriales;

    [MenuItem("Herramientas/Auto-Asignar Texturas a Materiales (URP)")]
    public static void MostrarVentana()
    {
        GetWindow<AutoAsignadorMateriales>("Auto-Asignar Materiales");
    }

    void OnGUI()
    {
        GUILayout.Label("Vincular Texturas a Materiales por Nombre", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        carpetaTexturas = (DefaultAsset)EditorGUILayout.ObjectField("Carpeta de Texturas", carpetaTexturas, typeof(DefaultAsset), false);
        carpetaMateriales = (DefaultAsset)EditorGUILayout.ObjectField("Carpeta de Materiales", carpetaMateriales, typeof(DefaultAsset), false);

        EditorGUILayout.Space();

        if (GUILayout.Button("Ligar Materiales Automáticamente", GUILayout.Height(35)))
        {
            if (carpetaTexturas == null || carpetaMateriales == null)
            {
                EditorUtility.DisplayDialog("Faltan carpetas", "Arrastra primero la carpeta de Texturas y la de Materiales.", "OK");
                return;
            }
            AsignarTexturas();
        }
    }

    void AsignarTexturas()
    {
        string rutaTexturas = AssetDatabase.GetAssetPath(carpetaTexturas);
        string rutaMateriales = AssetDatabase.GetAssetPath(carpetaMateriales);

        string[] guidsMateriales = AssetDatabase.FindAssets("t:Material", new[] { rutaMateriales });
        string[] guidsTexturas = AssetDatabase.FindAssets("t:Texture2D", new[] { rutaTexturas });

        int materialesActualizados = 0;

        foreach (string guidMat in guidsMateriales)
        {
            string pathMat = AssetDatabase.GUIDToAssetPath(guidMat);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(pathMat);
            if (mat == null) continue;

            // Limpia prefijos comunes como "M_" o "Mat_" para buscar el nombre base
            string nombreBase = mat.name.Replace("Mat_", "").Replace("M_", "").ToLower();
            bool modificado = false;

            foreach (string guidTex in guidsTexturas)
            {
                string pathTex = AssetDatabase.GUIDToAssetPath(guidTex);
                string nombreTex = Path.GetFileNameWithoutExtension(pathTex).ToLower();

                if (!nombreTex.Contains(nombreBase)) continue;

                Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(pathTex);
                if (tex == null) continue;

                // 1. Base Map / Albedo / Diffuse
                if (nombreTex.Contains("albedo") || nombreTex.Contains("basecolor") || nombreTex.Contains("base_color") || nombreTex.Contains("diffuse") || nombreTex.Contains("_d"))
                {
                    mat.SetTexture("_BaseMap", tex);
                    modificado = true;
                }
                // 2. Normal Map (y configura su TextureImporter automáticamente)
                else if (nombreTex.Contains("normal") || nombreTex.Contains("_n") || nombreTex.Contains("nrm"))
                {
                    ConfigurarComoNormalMap(pathTex);
                    mat.SetTexture("_BumpMap", tex);
                    mat.EnableKeyword("_NORMALMAP");
                    modificado = true;
                }
                // 3. Metallic / Roughness
                else if (nombreTex.Contains("metallic") || nombreTex.Contains("metal") || nombreTex.Contains("_m"))
                {
                    mat.SetTexture("_MetallicGlossMap", tex);
                    mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                    modificado = true;
                }
                // 4. Ambient Occlusion
                else if (nombreTex.Contains("ao") || nombreTex.Contains("occlusion"))
                {
                    mat.SetTexture("_OcclusionMap", tex);
                    modificado = true;
                }
                // 5. Emission
                else if (nombreTex.Contains("emissive") || nombreTex.Contains("emission"))
                {
                    mat.SetTexture("_EmissionMap", tex);
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", Color.white);
                    modificado = true;
                }
            }

            if (modificado)
            {
                EditorUtility.SetDirty(mat);
                materialesActualizados++;
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("Proceso terminado", $"Se ligaron texturas en {materialesActualizados} materiales URP.", "Listo");
    }

    void ConfigurarComoNormalMap(string pathTex)
    {
        TextureImporter importer = AssetImporter.GetAtPath(pathTex) as TextureImporter;
        if (importer != null && importer.textureType != TextureImporterType.NormalMap)
        {
            importer.textureType = TextureImporterType.NormalMap;
            importer.convertToNormalmap = false; // Evita el bug de Create from Grayscale
            importer.SaveAndReimport();
        }
    }
}