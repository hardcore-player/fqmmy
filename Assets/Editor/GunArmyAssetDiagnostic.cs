using UnityEngine;
using UnityEditor;

public static class GunArmyAssetDiagnostic
{
    [MenuItem("GunArmy/Check Missing Asset")]
    public static void Check()
    {
        string folder = "Assets/GunArmy/Resources/GunArmyArt/子弹发光优化_50x50_20261204";
        string path = folder + "/01_原造型优化_50x50/1_青蓝扇形.png";
        string key = "GunArmyArt/子弹发光优化_50x50_20261204/01_原造型优化_50x50/1_青蓝扇形";

        Debug.Log("Folder valid: " + AssetDatabase.IsValidFolder(folder));
        Debug.Log("Asset GUID: " + AssetDatabase.AssetPathToGUID(path));
        Debug.Log("Asset type: " + AssetDatabase.GetMainAssetTypeAtPath(path));
        Debug.Log("Texture loaded: " + (AssetDatabase.LoadAssetAtPath<Texture2D>(path) != null));
        Debug.Log("Sprite loaded: " + (AssetDatabase.LoadAssetAtPath<Sprite>(path) != null));
        Debug.Log("Chinese Texture: " + (Resources.Load<Texture2D>(key) != null));
        Debug.Log("Chinese Sprite: " + (Resources.Load<Sprite>(key) != null));
        Debug.Log("English Texture: " + (Resources.Load<Texture2D>("TestBullet") != null));
        Debug.Log("English Sprite: " + (Resources.Load<Sprite>("TestBullet") != null));
    }
}
