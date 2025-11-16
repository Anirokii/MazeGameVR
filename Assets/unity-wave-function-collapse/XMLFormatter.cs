using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

#if UNITY_EDITOR
public class XMLFormatter : EditorWindow
{
    private TextAsset selectedXML;
    private string filePath = "";
    private string statusMessage = "";
    private MessageType statusType = MessageType.Info;

    [MenuItem("Tools/WFC/Format XML File")]
    public static void ShowWindow()
    {
        GetWindow<XMLFormatter>("XML Formatter");
    }

    [MenuItem("Assets/WFC/Format XML File", false, 1)]
    public static void FormatXMLFromContext()
    {
        TextAsset xmlAsset = Selection.activeObject as TextAsset;
        if (xmlAsset != null)
        {
            string path = AssetDatabase.GetAssetPath(xmlAsset);
            FormatXMLFileStatic(path);
        }
        else
        {
            EditorUtility.DisplayDialog("Error", "Please select an XML file first!", "OK");
        }
    }

    [MenuItem("Assets/WFC/Format XML File", true)]
    public static bool ValidateFormatXMLFromContext()
    {
        return Selection.activeObject is TextAsset;
    }

    public static void FormatXMLFileStatic(string path)
    {
        try
        {
            // Get absolute path - handle both relative (Assets/...) and absolute paths
            string absolutePath;
            if (Path.IsPathRooted(path))
            {
                absolutePath = path;
            }
            else
            {
                // Remove "Assets/" prefix if present
                string relativePath = path.Replace("Assets/", "").Replace("Assets\\", "");
                absolutePath = Path.Combine(Application.dataPath, relativePath);
            }
            
            if (!File.Exists(absolutePath))
            {
                EditorUtility.DisplayDialog("Error", $"File not found: {absolutePath}", "OK");
                return;
            }

            // Read the XML file
            XmlDocument doc = new XmlDocument();
            doc.PreserveWhitespace = false;
            
            using (StreamReader reader = new StreamReader(absolutePath, Encoding.UTF8))
            {
                doc.Load(reader);
            }

            // Normalize numeric attributes
            NormalizeNumericAttributesStatic(doc);

            // Create formatted XML with proper indentation
            StringBuilder sb = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings
            {
                Indent = true,
                IndentChars = "  ",
                NewLineChars = "\n",
                NewLineHandling = NewLineHandling.Replace,
                Encoding = Encoding.UTF8,
                OmitXmlDeclaration = false
            };

            using (StringWriter stringWriter = new StringWriter(sb))
            using (XmlWriter xmlWriter = XmlWriter.Create(stringWriter, settings))
            {
                doc.Save(xmlWriter);
            }

            // Write back to file
            File.WriteAllText(absolutePath, sb.ToString(), Encoding.UTF8);

            // Refresh Unity's asset database
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog("Success", $"Successfully formatted: {path}", "OK");
            Debug.Log($"XML file formatted successfully: {path}");
        }
        catch (Exception ex)
        {
            EditorUtility.DisplayDialog("Error", $"Error formatting XML: {ex.Message}", "OK");
            Debug.LogError($"Error formatting XML file: {ex}");
        }
    }

    private static void NormalizeNumericAttributesStatic(XmlDocument doc)
    {
        // Find all elements that might have numeric attributes (like weight)
        XmlNodeList tileNodes = doc.SelectNodes("//tile");
        if (tileNodes != null)
        {
            foreach (XmlElement tile in tileNodes)
            {
                // Normalize weight attribute
                if (tile.HasAttribute("weight"))
                {
                    string weightValue = tile.GetAttribute("weight");
                    if (!string.IsNullOrEmpty(weightValue))
                    {
                        // Remove any whitespace or hidden characters
                        weightValue = weightValue.Trim();
                        
                        // Parse using invariant culture and reformat
                        if (float.TryParse(weightValue, NumberStyles.Float, CultureInfo.InvariantCulture, out float weight))
                        {
                            tile.SetAttribute("weight", weight.ToString("G", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            // Try parsing with current culture and convert to invariant
                            if (float.TryParse(weightValue, NumberStyles.Float, CultureInfo.CurrentCulture, out float weightParsed))
                            {
                                tile.SetAttribute("weight", weightParsed.ToString("G", CultureInfo.InvariantCulture));
                            }
                            else
                            {
                                // Try to remove any non-numeric characters except decimal point and minus
                                string cleaned = Regex.Replace(weightValue, @"[^\d\.\-]", "");
                                if (float.TryParse(cleaned, NumberStyles.Float, CultureInfo.InvariantCulture, out float weightCleaned))
                                {
                                    tile.SetAttribute("weight", weightCleaned.ToString("G", CultureInfo.InvariantCulture));
                                    Debug.LogWarning($"Cleaned weight value: {weightValue} -> {weightCleaned} in tile {tile.GetAttribute("name")}");
                                }
                                else
                                {
                                    Debug.LogError($"Could not parse weight value: '{weightValue}' (hex: {BitConverter.ToString(Encoding.UTF8.GetBytes(weightValue))}) in tile {tile.GetAttribute("name")}");
                                }
                            }
                        }
                    }
                }
            }
        }

        // Check for any other numeric attributes that might need normalization
        XmlNodeList allNodes = doc.SelectNodes("//*[@*]");
        if (allNodes != null)
        {
            foreach (XmlElement node in allNodes)
            {
                foreach (XmlAttribute attr in node.Attributes)
                {
                    // Check if attribute value looks like a number
                    string value = attr.Value.Trim();
                    if (!string.IsNullOrEmpty(value))
                    {
                        // Try to parse as float to see if it's a numeric value
                        if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out _))
                        {
                            // Already in correct format, skip
                            continue;
                        }
                        else if (float.TryParse(value, NumberStyles.Float, CultureInfo.CurrentCulture, out float numValue))
                        {
                            // Parse succeeded with current culture, so it's a number but in wrong format
                            attr.Value = numValue.ToString("G", CultureInfo.InvariantCulture);
                        }
                    }
                }
            }
        }
    }

    private void OnGUI()
    {
        GUILayout.Label("XML File Formatter", EditorStyles.boldLabel);
        GUILayout.Space(10);

        selectedXML = (TextAsset)EditorGUILayout.ObjectField("XML File", selectedXML, typeof(TextAsset), false);

        if (selectedXML != null)
        {
            filePath = AssetDatabase.GetAssetPath(selectedXML);
            GUILayout.Label($"File: {filePath}", EditorStyles.wordWrappedLabel);
        }

        GUILayout.Space(10);

        if (GUILayout.Button("Format XML File", GUILayout.Height(30)))
        {
            if (selectedXML != null)
            {
                FormatXMLFile(filePath);
            }
            else
            {
                statusMessage = "Please select an XML file first!";
                statusType = MessageType.Warning;
            }
        }

        GUILayout.Space(10);

        // File path input for direct formatting
        GUILayout.Label("Or enter file path directly:", EditorStyles.boldLabel);
        filePath = EditorGUILayout.TextField("File Path", filePath);
        
        if (GUILayout.Button("Format by Path", GUILayout.Height(30)))
        {
            if (!string.IsNullOrEmpty(filePath))
            {
                FormatXMLFile(filePath);
            }
            else
            {
                statusMessage = "Please enter a file path!";
                statusType = MessageType.Warning;
            }
        }

        GUILayout.Space(10);

        if (!string.IsNullOrEmpty(statusMessage))
        {
            EditorGUILayout.HelpBox(statusMessage, statusType);
        }
    }

    private void FormatXMLFile(string path)
    {
        FormatXMLFileStatic(path);
        
        // Update status message for UI
        if (File.Exists(path) || File.Exists(Path.Combine(Application.dataPath, path.Replace("Assets/", "").Replace("Assets\\", ""))))
        {
            statusMessage = $"Successfully formatted: {path}";
            statusType = MessageType.Info;
        }
    }
}
#endif

